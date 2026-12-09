using UnityEditor;
using UnityEngine;

/*

    Tools > Animation > Break Single Frame Tangents ( or right click an Animation Clip > Break Single Frame Tangents )

    For the clip open in the Animation window ( or the selected clips ) : anywhere a value changes across a single
    frame ( or less ), that's a cut, not a move, so the curve shouldn't try to smooth across it :

        across the cut      - a step ( holds, then jumps )
        the key before it   - comes in heading for the key before that, ignoring the jump
        the key after it    - goes out heading for the key after that, ignoring the jump

    Everything else is left as it was. Undoable.

*/
public static class BreakSingleFrameTangents
{
    [MenuItem( "Tools/Animation/Break Single Frame Tangents" )]
    static void FromWindow()
    {
        var clips = Clips();
        if ( clips.Length == 0 ) {
            Debug.LogWarning( "[Break Single Frame Tangents] Open a clip in the Animation window ( or select one ) first" );
            return;
        }

        foreach ( var clip in clips ) Break( clip );
    }

    [MenuItem( "Assets/Break Single Frame Tangents" )]
    static void FromAssets()
    {
        foreach ( var clip in Selection.GetFiltered<AnimationClip>( SelectionMode.Assets ) ) Break( clip );
    }

    [MenuItem( "Assets/Break Single Frame Tangents" , true )]
    static bool CanFromAssets() => Selection.GetFiltered<AnimationClip>( SelectionMode.Assets ).Length > 0;

    // the Animation window's clip, else the selected ones
    static AnimationClip[] Clips()
    {
        if ( EditorWindow.HasOpenInstances<AnimationWindow>() ) {
            var clip = EditorWindow.GetWindow<AnimationWindow>( null , false ).animationClip;
            if ( clip != null ) return new[] { clip };
        }

        return Selection.GetFiltered<AnimationClip>( SelectionMode.Assets );
    }

    public static void Break( AnimationClip clip )
    {
        Undo.RegisterCompleteObjectUndo( clip , "Break Single Frame Tangents" );

        // ( a hair over a frame, for rounding )
        float frame = 1.01f / Mathf.Max( clip.frameRate , 1 );
        int   cuts  = 0;

        foreach ( var binding in AnimationUtility.GetCurveBindings( clip ) ) {
            var  curve   = AnimationUtility.GetEditorCurve( clip , binding );
            bool changed = false;
            bool lastCut = false; // ( the pair before was a cut too : leave this key's left as that step )

            for ( int i = 0; i + 1 < curve.length; i++ ) {
                Keyframe a = curve[i] , b = curve[i + 1];
                if ( b.time - a.time > frame || Mathf.Approximately( a.value , b.value ) ) {
                    lastCut = false;
                    continue;
                }

                // the key before the cut : in from the one before it, then a step
                AnimationUtility.SetKeyBroken( curve , i , true );
                if ( !lastCut ) AnimationUtility.SetKeyLeftTangentMode( curve , i , AnimationUtility.TangentMode.Free );
                AnimationUtility.SetKeyRightTangentMode( curve , i , AnimationUtility.TangentMode.Constant );
                a = curve[i];
                if ( !lastCut ) a.inTangent = i > 0 ? Slope( curve[i - 1] , a ) : 0;
                curve.MoveKey( i , a );
                lastCut = true;

                // the key after the cut : out to the one after it
                AnimationUtility.SetKeyBroken( curve , i + 1 , true );
                AnimationUtility.SetKeyLeftTangentMode( curve , i + 1 , AnimationUtility.TangentMode.Constant );
                AnimationUtility.SetKeyRightTangentMode( curve , i + 1 , AnimationUtility.TangentMode.Free );
                b = curve[i + 1];
                b.outTangent = i + 2 < curve.length ? Slope( b , curve[i + 2] ) : 0;
                curve.MoveKey( i + 1 , b );

                changed = true;
                cuts++;
            }

            if ( changed ) AnimationUtility.SetEditorCurve( clip , binding , curve );
        }

        Debug.Log( $"[Break Single Frame Tangents] {clip.name} : {cuts} cut{( cuts == 1 ? "" : "s" )} broken" , clip );
    }

    static float Slope( Keyframe a , Keyframe b ) => ( b.value - a.value ) / Mathf.Max( b.time - a.time , .00001f );
}
