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

    Tools / Timeline / Auto Fix Rotation Spins ( on by default )
        does it by itself to any clip whose rotation keys change ( recording, the Animation window, the Timeline ),
        so going from -350 to 10 turns the 20 degrees, not 340
*/
[InitializeOnLoad]
public static class FixTimelineRotationSpins
{
    const string AutoKey = "BeABird.FixRotationSpins.Auto";
    const string AutoMenu = "Tools/Timeline/Auto Fix Rotation Spins";

    static bool Auto
    {
        get => EditorPrefs.GetBool( AutoKey , true );
        set => EditorPrefs.SetBool( AutoKey , value );
    }

    [MenuItem( AutoMenu )]
    static void ToggleAuto() => Auto = !Auto;

    [MenuItem( AutoMenu , true )]
    static bool ToggleAutoCheck()
    {
        Menu.SetChecked( AutoMenu , Auto );
        return true;
    }

    static FixTimelineRotationSpins() => AnimationUtility.onCurveWasModified += CurveModified;

    // a clip's curves changed : once the change is done ( not inside it ), its rotation keys the short way round
    static readonly HashSet<AnimationClip> toFix = new HashSet<AnimationClip>();

    static void CurveModified( AnimationClip clip , EditorCurveBinding binding , AnimationUtility.CurveModifiedType type )
    {
        if ( !Auto || clip == null ) return;
        if ( type == AnimationUtility.CurveModifiedType.CurveModified && !IsRotation( binding ) ) return;

        if ( toFix.Count == 0 ) EditorApplication.delayCall += FixPending;
        toFix.Add( clip );
    }

    static void FixPending()
    {
        int curves = 0 , moved = 0;
        foreach (var clip in toFix) if ( clip != null ) moved += FixClip( clip , ref curves );
        toFix.Clear();

        if ( moved > 0 ) {
            TimelineEditor.Refresh( RefreshReason.ContentsModified );
            Debug.Log( $"[FixRotationSpins] Auto : {moved} rotation keys moved by whole turns, so they go the short way ( Tools / Timeline / Auto Fix Rotation Spins to turn off )" );
        }
    }

    static bool IsRotation( EditorCurveBinding binding ) =>
        binding.propertyName.StartsWith( "localEulerAngles" ) || binding.propertyName.StartsWith( "m_LocalEulerAngles" );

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
            if ( !IsRotation( binding ) ) continue;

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
