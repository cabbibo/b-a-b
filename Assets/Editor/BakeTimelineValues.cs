using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Timeline;

/*

    Bake Animation At Playhead
        Hierarchy right click ( with the objects selected ) , or Tools / Timeline / Bake Values At Playhead

    Takes whatever the animation has the selected objects ( and everything under them ) at the playhead :
    positions, rotations, scales, colors, on / off ... puts those values on the objects in the scene, then
    deletes those curves so they're not animated any more. Undoable.

    Where from :
        - the Animation window, if it's open on a clip that animates the selection ( its clip, its playhead ).
          its preview gets turned off for you
        - else the timeline open in the Timeline window ( every clip on its tracks ) . turn the Timeline
          preview OFF first ( else stopping it puts the old values back )

        - only that clip / timeline's curves go. others animating the same things still do
        - object reference curves ( sprites, materials ) are left alone

*/
public static class BakeTimelineValues
{
    const string Menu          = "Tools/Timeline/Bake Values At Playhead";
    const string HierarchyMenu = "GameObject/Bake Animation At Playhead";

    // a clip to take values from : what it animates from , and the time in it
    struct Source
    {
        public GameObject    root;
        public AnimationClip clip;
        public float         time;
        public AnimationClip[] strip; // the clips to take the curves out of
    }

    [MenuItem( Menu )]
    [MenuItem( HierarchyMenu , false , 23 )]
    static void Bake( MenuCommand command )
    {
        // right click : called once for each selected object, only go once
        if ( command.context != null && Selection.gameObjects.Length > 1 && command.context != Selection.gameObjects[0] ) return;

        var selected = Selection.transforms;
        var sources = FromAnimationWindow( selected , out string from );

        if ( sources.Count == 0 ) {
            if ( TimelineEditor.inspectedDirector != null && AnimationMode.InAnimationMode() ) {
                Debug.LogWarning( "[BakeTimelineValues] Turn the Timeline preview off first ( the playhead time is kept )" );
                return;
            }

            sources = FromTimeline( out from );
        }

        if ( sources.Count == 0 ) {
            Debug.LogWarning( "[BakeTimelineValues] Open the clip in the Animation window, or the timeline in the Timeline window" );
            return;
        }

        int baked = 0 , removed = 0;

        // euler rotations go on together at the end ( x, y and z are separate curves )
        var eulers = new Dictionary<Transform, Vector3>();
        var failed = new HashSet<string>(); // couldn't set : stay animated

        // bake from the clip under the playhead ...
        foreach (var s in sources) {
            foreach (var b in AnimationUtility.GetCurveBindings( s.clip )) {
                var target = AnimationUtility.GetAnimatedObject( s.root , b );
                if ( !IsSelected( target , selected ) ) continue;

                float v = AnimationUtility.GetEditorCurve( s.clip , b ).Evaluate( s.time );
                if ( Apply( target , b , v , eulers ) ) baked++; else failed.Add( b.path + b.propertyName );
            }
        }

        // ... then take them out
        foreach (var s in sources) {
            foreach (var clip in s.strip) {
                foreach (var b in AnimationUtility.GetCurveBindings( clip )) {
                    if ( !IsSelected( AnimationUtility.GetAnimatedObject( s.root , b ) , selected ) ) continue;
                    if ( failed.Contains( b.path + b.propertyName ) ) continue;

                    Undo.RegisterCompleteObjectUndo( clip , "Bake Animation Values" );
                    AnimationUtility.SetEditorCurve( clip , b , null );
                    EditorUtility.SetDirty( clip );
                    removed++;
                }
            }
        }

        foreach (var e in eulers) {
            Undo.RecordObject( e.Key , "Bake Animation Values" );
            e.Key.localEulerAngles = e.Value;
        }

        TimelineEditor.Refresh( RefreshReason.ContentsModified );
        Debug.Log( $"[BakeTimelineValues] {from} : {baked} values put on the objects , {removed} curves removed" );
    }

    [MenuItem( Menu , true )]
    [MenuItem( HierarchyMenu , true )]
    static bool CanBake() => Selection.transforms.Length > 0;

    // the Animation window's clip and playhead , if it animates something selected
    static List<Source> FromAnimationWindow( Transform[] selected , out string from )
    {
        var sources = new List<Source>();
        from = "";

        var window = Resources.FindObjectsOfTypeAll<AnimationWindow>().FirstOrDefault( w => w.animationClip != null );
        if ( window == null ) return sources;

        var clip = window.animationClip;
        var bindings = AnimationUtility.GetCurveBindings( clip );

        // what it animates from : the Animator ( or Animation ) above each selected object
        foreach (var root in selected.Select( Root ).Where( r => r != null ).Distinct()) {
            if ( !bindings.Any( b => IsSelected( AnimationUtility.GetAnimatedObject( root , b ) , selected ) ) ) continue;
            sources.Add( new Source { root = root , clip = clip , time = window.time , strip = new[] { clip } } );
        }

        if ( sources.Count > 0 && window.previewing ) {
            window.previewing = false; // ( puts the real values back first , so ours go on top )
        }

        from = $"{clip.name} at {window.time:0.##}s";
        return sources;
    }

    static GameObject Root( Transform t )
    {
        var animator = t.GetComponentInParent<Animator>( true );
        if ( animator != null ) return animator.gameObject;

        var animation = t.GetComponentInParent<Animation>( true );
        return animation != null ? animation.gameObject : null;
    }

    // every animation track in the open timeline , at its playhead
    static List<Source> FromTimeline( out string from )
    {
        var sources = new List<Source>();
        var director = TimelineEditor.inspectedDirector;
        var timeline = TimelineEditor.inspectedAsset;
        from = "";

        if ( director == null || timeline == null ) return sources;

        double time = director.time;
        from = $"{timeline.name} at {time:0.##}s";

        foreach (var track in timeline.GetOutputTracks().OfType<AnimationTrack>()) {
            var bound = director.GetGenericBinding( track );
            var root = bound is Component c ? c.gameObject : bound as GameObject;
            if ( root == null ) continue;

            var all = track.GetClips().Select( x => x.animationClip ).Append( track.infiniteClip ).Where( x => x != null ).Distinct().ToArray();

            if ( track.infiniteClip != null ) { // ( recorded straight onto the track )
                sources.Add( new Source { root = root , clip = track.infiniteClip , time = (float)time , strip = all } );
            }

            // the clip under the playhead, else the last one before it
            TimelineClip at = null;
            foreach (var tc in track.GetClips()) {
                if ( tc.animationClip == null ) continue;
                if ( tc.start <= time || at == null ) at = tc;
            }

            if ( at != null ) {
                double local = System.Math.Min( System.Math.Max( time , at.start ) , at.end );
                float t = (float)( ( local - at.start ) * at.timeScale + at.clipIn );
                sources.Add( new Source { root = root , clip = at.animationClip , time = t , strip = all } );
            }
        }

        return sources;
    }

    // on a selected object, or under one
    static bool IsSelected( Object target , Transform[] selected )
    {
        var t = target is Component c ? c.transform : ( target as GameObject )?.transform;
        return t != null && selected.Any( s => t == s || t.IsChildOf( s ) );
    }

    // ( ConvertTextFadesToHelper uses it too )
    internal static bool Apply( Object target , EditorCurveBinding b , float v , Dictionary<Transform, Vector3> eulers )
    {
        // recorded rotations : localEulerAnglesRaw.x ...
        if ( target is Transform tr && b.propertyName.StartsWith( "localEulerAngles" ) ) {
            if ( !eulers.TryGetValue( tr , out var e ) ) e = tr.localEulerAngles;
            char axis = b.propertyName[b.propertyName.Length - 1];
            if ( axis == 'x' ) e.x = v; else if ( axis == 'y' ) e.y = v; else e.z = v;
            eulers[tr] = e;
            return true;
        }

        var so = new SerializedObject( target );
        var p = so.FindProperty( b.propertyName );

        if ( p == null ) {
            Debug.LogWarning( $"[BakeTimelineValues] couldn't set {b.path} {b.propertyName} , left it animated" , target );
            return false;
        }

        switch ( p.propertyType ) {
            case SerializedPropertyType.Boolean: p.boolValue  = v > .5f;            break;
            case SerializedPropertyType.Integer:
            case SerializedPropertyType.Enum:    p.intValue   = Mathf.RoundToInt( v ); break;
            default:                             p.floatValue = v;                  break;
        }

        so.ApplyModifiedProperties(); // ( undoable )
        return true;
    }
}
