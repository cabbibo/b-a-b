using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Timeline;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/*
    Fix Rotation Spins : recorded rotations are three angles ( x, y, z ), so snapping something round ( Align With View
    ... ) can land a key on 350 after one on -10 : the same way round, but the animation goes the long way, a whole
    spin. This moves every rotation key by whole turns ( 360s ) so it's within half a turn of the key before : the
    same rotations, each going the short way. Undoable.

    Tools / Timeline / Fix Rotation Spins
        the timeline open in the Timeline window, else whatever's selected ( a Timeline asset, a PlayableDirector,
        an Animation Clip )
*/
public static class FixTimelineRotationSpins
{
    [MenuItem( "Tools/Timeline/Fix Rotation Spins" )]
    static void Fix()
    {
        var clips = new HashSet<AnimationClip>();

        foreach (var timeline in Timelines()) {
            foreach (var track in timeline.GetOutputTracks().OfType<AnimationTrack>()) {
                if ( track.infiniteClip != null ) clips.Add( track.infiniteClip ); // ( recorded straight onto the track )
                foreach (var c in track.GetClips()) if ( c.animationClip != null ) clips.Add( c.animationClip );
            }
        }

        foreach (var c in Selection.objects.OfType<AnimationClip>()) clips.Add( c );

        if ( clips.Count == 0 ) {
            Debug.LogWarning( "[FixRotationSpins] Open a timeline in the Timeline window ( or select a Timeline, PlayableDirector or Animation Clip )" );
            return;
        }

        int keysMoved = 0 , curvesFixed = 0;
        foreach (var clip in clips) keysMoved += FixClip( clip , ref curvesFixed );

        TimelineEditor.Refresh( RefreshReason.ContentsModified );
        Debug.Log( $"[FixRotationSpins] {clips.Count} clips checked : {keysMoved} keys moved by whole turns, on {curvesFixed} rotation curves" );
    }

    static IEnumerable<TimelineAsset> Timelines()
    {
        var found = new HashSet<TimelineAsset>();
        if ( TimelineEditor.inspectedAsset != null ) found.Add( TimelineEditor.inspectedAsset );

        foreach (var o in Selection.objects) {
            if ( o is TimelineAsset t ) found.Add( t );
            if ( o is GameObject go && go.GetComponent<PlayableDirector>()?.playableAsset is TimelineAsset dt ) found.Add( dt );
        }

        return found;
    }

    static int FixClip( AnimationClip clip , ref int curvesFixed )
    {
        int moved = 0;
        bool recorded = false;

        foreach (var binding in AnimationUtility.GetCurveBindings( clip )) {
            // angle curves : localEulerAnglesRaw.x ( what recording writes ), localEulerAngles.x, ...
            if ( !binding.propertyName.StartsWith( "localEulerAngles" ) && !binding.propertyName.StartsWith( "m_LocalEulerAngles" ) ) continue;

            var curve = AnimationUtility.GetEditorCurve( clip , binding );
            if ( curve == null || curve.length < 2 ) continue;

            var keys = curve.keys;
            int movedHere = 0;

            for ( int i = 1; i < keys.Length; i++ ) {
                float turns = Mathf.Round( ( keys[i - 1].value - keys[i].value ) / 360f );
                if ( turns == 0 ) continue;

                keys[i].value += turns * 360f;
                movedHere++;
            }

            if ( movedHere == 0 ) continue;

            if ( !recorded ) {
                Undo.RecordObject( clip , "Fix Rotation Spins" );
                recorded = true;
            }

            // the same tangent modes again, so the auto ones work out their slopes from the new values
            var modes = Enumerable.Range( 0 , keys.Length )
                .Select( i => (AnimationUtility.GetKeyLeftTangentMode( curve , i ) , AnimationUtility.GetKeyRightTangentMode( curve , i )) )
                .ToArray();

            var fixedCurve = new AnimationCurve( keys ) { preWrapMode = curve.preWrapMode , postWrapMode = curve.postWrapMode };
            for ( int i = 0; i < keys.Length; i++ ) {
                AnimationUtility.SetKeyLeftTangentMode( fixedCurve , i , modes[i].Item1 );
                AnimationUtility.SetKeyRightTangentMode( fixedCurve , i , modes[i].Item2 );
            }

            AnimationUtility.SetEditorCurve( clip , binding , fixedCurve );
            moved += movedHere;
            curvesFixed++;
        }

        if ( recorded ) EditorUtility.SetDirty( clip );
        return moved;
    }
}
