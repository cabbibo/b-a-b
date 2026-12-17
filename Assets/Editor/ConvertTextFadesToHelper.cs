using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/*

    Tools / Timeline / Convert Text Fades To AnimatedTextHelper

    Select the parent of the texts ( StartAnimation, Second Cut Scene ... ) and run it. For every timeline in the
    open scenes that fades those texts in and out ( m_fontColor.a and m_IsActive keys on each text ) it :

        - puts an AnimatedTextHelper on the parent ( if there isn't one ) , activeID -1 so none show by default
        - turns all those per-text keys into one activeID curve on the helper : whichever text is most visible
          ( over half ) at each moment, -1 when none are
        - deletes the old alpha / active keys
        - everything else keyed on the texts ( positions, rotations, scales, colors ... ) is baked onto the texts
          in the scene ( its value from when that text is showing ) and those keys deleted too
        - turns the texts ( and anything between them and the parent ) on, since the helper hides them now

    The helper does the fading ( its fadeTime ). Undoable.

*/
public static class ConvertTextFadesToHelper
{
    const string Menu = "Tools/Timeline/Convert Text Fades To AnimatedTextHelper";

    [MenuItem( Menu )]
    static void Convert()
    {
        var parent = Selection.activeGameObject;
        if ( parent == null ) {
            Debug.LogWarning( "[ConvertTextFades] Select the parent of the texts first" );
            return;
        }

        var helper = parent.GetComponent<AnimatedTextHelper>();
        if ( helper == null ) {
            helper = Undo.AddComponent<AnimatedTextHelper>( parent );
            helper.activeID = -1;
        }

        Undo.RecordObject( helper , "Convert Text Fades" );
        // keep the list if it's already set up ( it may leave some texts out on purpose )
        if ( helper.texts == null || helper.texts.Length == 0 ) {
            helper.texts = parent.GetComponentsInChildren<TMP_Text>( true );
        }

        int converted = 0;
        var eulers = new Dictionary<Transform, Vector3>();

        foreach (var (clip, root) in Clips()) {
            if ( ConvertClip( clip , root , helper , eulers ) ) {
                converted++;
            }
        }

        foreach (var e in eulers) {
            Undo.RecordObject( e.Key , "Convert Text Fades" );
            e.Key.localEulerAngles = e.Value;
        }

        if ( converted > 0 ) {
            helper.activeID = -1; // ( none showing when the timeline isn't playing )
        }

        // the helper turns them on and off now ( enabled ), so the objects themselves stay on
        foreach (var text in helper.texts) {
            for ( var t = text.transform; t != null && t != parent.transform; t = t.parent ) {
                if ( !t.gameObject.activeSelf ) {
                    Undo.RecordObject( t.gameObject , "Convert Text Fades" );
                    t.gameObject.SetActive( true );
                }
            }
        }

        EditorUtility.SetDirty( helper );
        TimelineEditor.Refresh( RefreshReason.ContentsModified );
        Debug.Log( $"[ConvertTextFades] {parent.name} : {converted} clips converted to activeID , {helper.texts.Length} texts" , helper );
    }

    [MenuItem( Menu , true )]
    static bool CanConvert() => Selection.activeGameObject != null;

    // every animation clip in every timeline in the open scenes, with the object its track animates
    static IEnumerable<(AnimationClip, Transform)> Clips()
    {
        var done = new HashSet<AnimationClip>();

        foreach (var director in Object.FindObjectsOfType<PlayableDirector>( true )) {
            if ( !( director.playableAsset is TimelineAsset timeline ) ) continue;

            foreach (var track in timeline.GetOutputTracks().OfType<AnimationTrack>()) {
                var bound = director.GetGenericBinding( track );
                var root = bound is Component c ? c.transform : ( bound as GameObject )?.transform;
                if ( root == null ) continue;

                var clips = track.GetClips().Select( x => x.animationClip ).ToList();
                clips.Add( track.infiniteClip ); // ( recorded straight onto the track )

                foreach (var clip in clips) {
                    if ( clip != null && done.Add( clip ) ) yield return (clip, root);
                }
            }
        }
    }

    static bool ConvertClip( AnimationClip clip , Transform root , AnimatedTextHelper helper , Dictionary<Transform, Vector3> eulers )
    {
        if ( !helper.transform.IsChildOf( root ) ) return false;

        var bindings = AnimationUtility.GetCurveBindings( clip );
        var alphas  = new AnimationCurve[helper.texts.Length];
        var actives = new AnimationCurve[helper.texts.Length];
        var remove  = new List<EditorCurveBinding>();
        var times   = new SortedSet<float>();
        var others  = new List<(int, EditorCurveBinding)>(); // the rest keyed on each text : baked into the scene

        for ( int i = 0; i < helper.texts.Length; i++ ) {
            string path = AnimationUtility.CalculateTransformPath( helper.texts[i].transform , root );

            foreach (var b in bindings) {
                if ( b.path != path ) continue;

                bool alpha  = b.propertyName == "m_fontColor.a";
                bool active = b.propertyName == "m_IsActive";
                if ( !alpha && !active ) {
                    others.Add( (i, b) );
                    continue;
                }

                var curve = AnimationUtility.GetEditorCurve( clip , b );
                if ( alpha ) alphas[i] = curve; else actives[i] = curve;

                foreach (var k in curve.keys) times.Add( k.time );
                remove.Add( b );
            }
        }

        if ( remove.Count == 0 ) return false;

        // walk it at 60 a second, a key each time the most visible text changes
        float start = times.Min , end = times.Max;
        var keys = new List<Keyframe> { new Keyframe( 0 , -1 ) }; // none before the first one comes on
        int last = -1;
        var shownFrom = Enumerable.Repeat( -1f , helper.texts.Length ).ToArray(); // when each first shows ...
        var shownTo   = new float[helper.texts.Length];                         // ... and stops
        var closed    = new bool[helper.texts.Length];

        for ( float t = start; t <= end + .0001f; t += 1 / 60f ) {
            int id = -1;
            float best = .5f;

            for ( int i = 0; i < helper.texts.Length; i++ ) {
                if ( alphas[i] == null && actives[i] == null ) continue;

                bool on = actives[i] == null || actives[i].Evaluate( t ) > .5f;
                float a = on ? ( alphas[i] != null ? alphas[i].Evaluate( t ) : 1 ) : 0;

                if ( a > best ) {
                    best = a;
                    id = i;
                }
            }

            if ( id != last ) {
                keys.Add( new Keyframe( t , id ) );
                last = id;
            }

            // its first time on : from when it comes on till it goes off
            if ( id >= 0 && shownFrom[id] < 0 ) shownFrom[id] = t;
            for ( int i = 0; i < helper.texts.Length; i++ ) {
                if ( shownFrom[i] < 0 || closed[i] ) continue;
                if ( id == i ) shownTo[i] = t; else closed[i] = true;
            }
        }

        Undo.RegisterCompleteObjectUndo( clip , "Convert Text Fades" );

        foreach (var b in remove) AnimationUtility.SetEditorCurve( clip , b , null );

        // positions, rotations ... : what they are halfway through it showing ( its first key if it never does )
        int baked = 0;
        foreach (var (i, b) in others) {
            var curve = AnimationUtility.GetEditorCurve( clip , b );
            if ( curve == null || curve.length == 0 ) continue;
            float at = shownFrom[i] >= 0 ? ( shownFrom[i] + shownTo[i] ) * .5f : curve.keys[0].time;

            // m_LocalEulerAngles is only the editor's copy of the rotation ( localEulerAnglesRaw is baked ) : just goes
            if ( !b.propertyName.StartsWith( "m_LocalEulerAngles" ) ) {
                var target = AnimationUtility.GetAnimatedObject( root.gameObject , b );
                if ( target == null || !BakeTimelineValues.Apply( target , b , curve.Evaluate( at ) , eulers ) ) continue;
            }

            AnimationUtility.SetEditorCurve( clip , b , null );
            baked++;
        }

        // stepped : it jumps between IDs, the helper does the fading
        var idCurve = new AnimationCurve( keys.ToArray() );
        for ( int k = 0; k < idCurve.length; k++ ) {
            AnimationUtility.SetKeyLeftTangentMode( idCurve , k , AnimationUtility.TangentMode.Constant );
            AnimationUtility.SetKeyRightTangentMode( idCurve , k , AnimationUtility.TangentMode.Constant );
        }

        string helperPath = AnimationUtility.CalculateTransformPath( helper.transform , root );
        AnimationUtility.SetEditorCurve( clip , EditorCurveBinding.FloatCurve( helperPath , typeof( AnimatedTextHelper ) , "activeID" ) , idCurve );

        EditorUtility.SetDirty( clip );
        Debug.Log( $"[ConvertTextFades] {clip.name} : {remove.Count} text curves -> {idCurve.length} activeID keys , {baked} other curves baked into the scene" , clip );
        return true;
    }
}
