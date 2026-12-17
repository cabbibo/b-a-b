using System.Collections.Generic;
using TMPro;
using UnityEngine;
using MagicCurve;

/*
    Cut scene helper : animate one value ( progress, 0 -> 1 ) on a Timeline instead of keying the camera and the new
    truth by hand. The truth rides the path from Truth Start Distance. The camera starts further along ( Portal Away
    Start Distance ) looking back at it coming, and they both get to Portal Away Truth Cross Distance at the same time
    ( the truth passing beside the camera ). Then the camera's held there till the truth's Camera Lag ahead, and
    follows. Noise on both. Text Chunks along the way : the camera turns to each as it fades in, and back after.

    Everything's worked out from progress alone ( noise too ), so scrubbing the Timeline always gives the same shot.
    Take the truth's / camera's own position + rotation keys out of the timeline's clip, or they fight this.
*/
[ExecuteAlways]
public class CutScenePathFollow : MonoBehaviour
{
    [Tooltip( "Animate this ( 0 = start of the path, 1 = end )" )]
    [Range( 0 , 1 )] public float progress;

    [Header( "Path" )]
    public Curve path;

    [Tooltip( "Ride the path from its end to its start" )]
    public bool reverse;

    [Header( "Truth" )]
    [Tooltip( "What rides the path ( NewTruth/NewTruthAdder )" )]
    public Transform truth;

    [Tooltip( "Where along the path ( 0 = start, 1 = end ) the truth starts" )]
    [Range( 0 , 1 )] public float truthStartDistance = 0;

    [Tooltip( "Where along the path the camera starts ( looking back at the truth coming out of the portal )" )]
    [Range( 0 , 1 )] public float portalAwayStartDistance = .1f;

    [Tooltip( "Where along the path the truth passes the camera : both get here at the same time ( the truth faster ), " +
              "and from here on it's the normal follow. Keep Camera Height / Side off 0 so it passes beside the camera, " +
              "not through it" )]
    [Range( 0 , 1 )] public float portalAwayTruthCrossDistance = .2f;

    [Tooltip( "Optional : where the truth should end up. Over the last End Blend of the way it's eased onto this" )]
    public Transform truthEnd;

    [Tooltip( "The last bit of the way : the truth eases onto Truth End, and the camera catches up to the end of the path " +
              "and goes on with the truth to Truth End ( keeping its height / side off it, looking at it )" )]
    [Range( 0 , 1 )] public float endBlend = .15f;

    [Tooltip( "Over the End Blend the camera goes on this far past the truth's end spot ( the way it was going ), " +
              "turning to look back at it and where it came from. 0 = it stops beside it" )]
    public float newTruthFinalOffset = 0;

    [Tooltip( "Over the End Blend the camera also turns towards where the truth started, to get both in : 0 = only " +
              "the truth, .5 = halfway between them, 1 = only the start" )]
    [Range( 0 , 1 )] public float finalLookAtStart = .5f;

    public float truthNoise = 1.5f;

    [Header( "New Truth Glow" )]
    [Tooltip( "How strong the new truth's glow / push is ( its NewTruthAdderGlobals' Strength, times the curve below ). " +
              "This sets it, so don't key Strength on the timeline as well" )]
    [Range( 0 , 1 )] public float newTruthStrength = 1;

    [Tooltip( "The glow's strength over the progress : 0 at the start and end, up to 1 quickly" )]
    public AnimationCurve newTruthStrengthCurve = new AnimationCurve(
        new Keyframe( 0 , 0 ) , new Keyframe( .1f , 1 ) , new Keyframe( .9f , 1 ) , new Keyframe( 1 , 0 ) );

    [Header( "Joining The Truth" )]
    [Tooltip( "Optional : the new truth. Between Join Start and Join End ( in progress ) the crystals riding the path " +
              "leave it one by one and become part of the truth" )]
    public BindNewTruthData newTruth;

    [Range( 0 , 1 )] public float joinStart = .85f;
    [Range( 0 , 1 )] public float joinEnd   = 1f;

    [Header( "Camera" )]
    [Tooltip( "What the camera follows ( the cut scene's camera target, e.g. CameraAnimator )" )]
    public Transform cameraTarget;

    [Tooltip( "How far back along the path the camera is ( world units ). It waits at the start until the truth's this far along" )]
    public float cameraLag = 25;

    [Tooltip( "Averages the path over this distance round the camera's spot, so it doesn't swing through every bend" )]
    public float cameraSmoothing = 15;

    public float cameraHeight = 6;

    [Tooltip( "Sideways off the path ( its right )" )]
    public float cameraSide = 0;

    [Tooltip( "Added to the truth's position for where the camera looks" )]
    public Vector3 lookOffset = Vector3.zero;

    public float cameraNoise = 1;

    [Header( "Noise" )]
    [Tooltip( "How many wobbles over the whole path" )]
    public float noiseCycles = 6;

    public int seed = 0;

    [Tooltip( "How much of the progress the noise takes to fade in at the start, and out at the end ( none at 0 and 1 )" )]
    [Range( 0 , .5f )] public float noiseFade = .1f;

    [System.Serializable]
    public class TextChunk
    {
        [Tooltip( "Where along the path it is ( 0 = start, 1 = end )" )]
        [Range( 0 , 1 )] public float positionAlongCurve;

        [TextArea] public string text;
    }

    [Header( "Text Chunks" )]
    [Tooltip( "Bits of text along the path. As the camera gets near one it fades in and the camera turns from the " +
              "truth to it, then it fades out and the camera looks back at the truth" )]
    public List<TextChunk> textChunks = new List<TextChunk>();

    [Tooltip( "Optional : what each one's made from ( its font, size, colour ). Else the game's font ( Texturina ), size 36" )]
    public TextMeshPro textPrefab;

    [Tooltip( "Each one's put this much off the path, in a random way ( noise )" )]
    public float textNoise = 6;

    [Tooltip( "And this high off it" )]
    public float textHeight = 4;

    [Tooltip( "How far before / after one ( along the path, 0 - 1 ) the camera is when it starts / stops turning to it" )]
    [Range( 0.001f , .5f )] public float textWindow = .05f;

    [Tooltip( "How far before / after one the camera is when it starts fading in / is all faded out ( wider than Text " +
              "Window, so it's there before the camera turns to it and stays after )" )]
    [Range( 0.001f , .5f )] public float textFadeWindow = .1f;

    [Tooltip( "How tall a line of it looks, from where the camera is when it's showing it most ( fraction of the screen's " +
              "height )" )]
    [Range( 0.005f , .5f )] public float textScreenSize = .08f;

    [Tooltip( "How far back along the path ( world units ) the camera is from one when it's showing it most. Further = " +
              "the text's bigger ( to look the same size ) and moves about less on screen" )]
    public float textCameraDistance = 40;

    [Tooltip( "How much of the progress the truth and camera ( almost ) stop at each one for, to hold on it. 0 = no stop" )]
    [Range( 0 , .5f )] public float curveHoldAmount = .1f;

    [Tooltip( "How much the camera's noise calms down while one's showing ( 0 = not at all, 1 = none at all )" )]
    [Range( 0 , 1 )] public float textCalmsCamera = .8f;

    [Tooltip( "How far the camera turns from the truth to one at most ( 0 = not at all, 1 = right at it )" )]
    [Range( 0 , 1 )] public float textLook = .8f;

    // the labels, one a chunk : made here, not saved with the scene
    readonly List<TextMeshPro> labels = new List<TextMeshPro>();

    void OnEnable()
    {
        enabledCount++;
        all.Add( this );
        MakeLabels();
        Apply();
    }

    void OnDisable()
    {
        enabledCount--;
        all.Remove( this );
        if ( current == this ) current = null;

        foreach (var l in labels) if ( l != null ) DestroyLabel( l );
        labels.Clear();
    }

    void LateUpdate()
    {
        MakeLabels();
        Apply();
    }

#if UNITY_EDITOR
    // does this cut scene's timeline have keys on one of these, that's us? ( its animation tracks' clips, looked
    // through their bound Animator ) Worked out once per Edit In Timeline press
    PlayCutScene checkedCut;
    int checkedVersion;
    bool checkedResult;

    bool AnimatedBy( PlayCutScene cut )
    {
        if ( cut == null ) return false;
        if ( cut == checkedCut && checkedVersion == PlayCutScene.EditingVersion ) return checkedResult;

        // ( looked at again each time Edit In Timeline's pressed )
        checkedCut = cut;
        checkedVersion = PlayCutScene.EditingVersion;
        checkedResult = false;

        var d = cut.director != null ? cut.director : cut.GetComponent<UnityEngine.Playables.PlayableDirector>();
        var timeline = cut.timeline != null ? cut.timeline : d != null ? d.playableAsset as UnityEngine.Timeline.TimelineAsset : null;
        if ( d == null || timeline == null ) return false;

        foreach (var track in timeline.GetOutputTracks()) {
            if ( !( track is UnityEngine.Timeline.AnimationTrack anim ) ) continue;
            var animator = d.GetGenericBinding( track ) as Animator;
            if ( animator == null ) continue;

            var clips = new List<AnimationClip>();
            if ( anim.infiniteClip != null ) clips.Add( anim.infiniteClip );
            foreach (var c in anim.GetClips()) if ( c.animationClip != null ) clips.Add( c.animationClip );

            foreach (var clip in clips) {
                foreach (var b in UnityEditor.AnimationUtility.GetCurveBindings( clip )) {
                    var on = string.IsNullOrEmpty( b.path ) ? animator.transform : animator.transform.Find( b.path );
                    if ( b.type == typeof( CutScenePathFollow ) && on == transform ) {
                        return checkedResult = true;
                    }
                }
            }
        }

        return false;
    }
#endif

    // ( in play mode this can be from a timeline evaluating, where DestroyImmediate isn't allowed )
    static void DestroyLabel( TextMeshPro l )
    {
        if ( Application.isPlaying ) Destroy( l.gameObject );
        else DestroyImmediate( l.gameObject );
    }

    // one label a chunk ( not in OnValidate / Apply : Unity won't make objects in there )
    void MakeLabels()
    {
        if ( labels.Count == textChunks.Count && !labels.Contains( null ) ) return;

        foreach (var l in labels) if ( l != null ) DestroyLabel( l );
        labels.Clear();

        foreach (var chunk in textChunks) {
            TextMeshPro l;
            if ( textPrefab != null ) {
                l = Instantiate( textPrefab , transform );
            } else {
                l = new GameObject( "Text" ).AddComponent<TextMeshPro>();
                l.transform.SetParent( transform , false );
                l.alignment = TextAlignmentOptions.Center;
                l.fontSize = 36;

                // the game's text font ( Texturina, like everything else )
                var font = Resources.Load<TMP_FontAsset>( "XTRAS/Texturina-VariableFont_opsz,wght SDF" );
                if ( font != null ) l.font = font;
            }

            l.gameObject.hideFlags = HideFlags.DontSave;
            l.alpha = 0;
            labels.Add( l );
        }
    }
    void OnValidate()
    {
        // the truth passes the camera at the cross : with no offset the camera's on the path, so it'd go straight through
        if ( Mathf.Abs( cameraHeight ) < .5f && Mathf.Abs( cameraSide ) < .5f )
            Debug.LogWarning( "[CutScenePathFollow] Camera Height and Side are ~0 : the truth will fly through the camera where they cross" , this );

        Apply();
    }

    // the Timeline / Animator just wrote progress ( edit mode preview too )
    void OnDidApplyAnimationProperties()
    {
        current = this; // ( a timeline's animating it : this one )
        Apply();
    }

    float Length => path != null ? Mathf.Max( .001f , path.totalCurveLength ) : 1;

    Vector3 At( float distance )
    {
        float v = Mathf.Clamp01( distance / Length );
        return path.GetPositionFromValueAlongCurve( reverse ? 1 - v : v );
    }

    Vector3 RightAt( float distance )
    {
        float v = Mathf.Clamp01( distance / Length );
        Vector3 r = path.GetRightFromValueAlongCurve( reverse ? 1 - v : v );
        return reverse ? -r : r;
    }

    Vector3 Noise( float t , float offset , bool fadeAtEnds = true )
    {
        float x = t * noiseCycles;
        float s = seed * 13.37f + offset;

        // none at the very start and end, faded in / out over Noise Fade
        float fade = noiseFade > 0 && fadeAtEnds ? Mathf.SmoothStep( 0 , 1 , Mathf.Min( t , 1 - t ) / noiseFade ) : 1;

        return fade * new Vector3(
            Mathf.PerlinNoise( x , s ) - .5f ,
            Mathf.PerlinNoise( x + 31.7f , s + 5.1f ) - .5f ,
            Mathf.PerlinNoise( x + 77.3f , s + 9.4f ) - .5f ) * 2;
    }

    // the end : the truth onto its spot, the camera up to the end of the path and on with it to its spot
    float EndBlendAt( float pathT ) =>
        endBlend > 0 ? Mathf.SmoothStep( 0 , 1 , Mathf.InverseLerp( 1 - endBlend , 1 , pathT ) ) : ( pathT >= 1 ? 1 : 0 );

    // how far along the path ( world units ) the camera is, at this path progress
    float CameraDistance( float pathT )
    {
        float length = Length;
        float s = Mathf.Lerp( truthStartDistance , 1 , pathT ) * length;

        // when it passes the camera ( at Portal Away Truth Cross Distance ). Till then the camera goes from Portal Away
        // Start Distance to there too ( easing in and out, so slower than the truth ), so they get there together
        float crossS = portalAwayTruthCrossDistance * length;
        float crossT = portalAwayTruthCrossDistance > truthStartDistance
            ? Mathf.InverseLerp( truthStartDistance , 1 , portalAwayTruthCrossDistance )
            : 0;

        // before the cross : on its way to the cross spot. After : held there till the truth's Camera Lag on, then
        // following ( the lag closes over the end, so it finishes at the end of the path )
        return pathT < crossT
            ? Mathf.Lerp( portalAwayStartDistance * length , crossS , Mathf.SmoothStep( 0 , 1 , pathT / crossT ) )
            : Mathf.Max( crossS , s - cameraLag * ( 1 - EndBlendAt( pathT ) ) );
    }

    // the camera's spot for being this far along : the path averaged round there, up and to the side ( no noise )
    Vector3 CameraPathPos( float c , float smoothing )
    {
        const int samples = 8;
        Vector3 pos = Vector3.zero;
        Vector3 right = Vector3.zero;
        for ( int i = 0; i < samples; i++ ) {
            float d = c + ( (float)i / ( samples - 1 ) - .5f ) * smoothing;
            d = Mathf.Clamp( d , 0 , Length );
            pos += At( d );
            right += RightAt( d );
        }

        pos /= samples;
        right = right.sqrMagnitude > 0 ? right.normalized : Vector3.right;

        return pos + Vector3.up * cameraHeight + right * cameraSide;
    }

    // the path progress when the camera's showing a chunk most ( Text Camera Distance before it )
    float ChunkPeakPathT( TextChunk chunk )
    {
        float want = chunk.positionAlongCurve * Length - textCameraDistance;
        float lo = 0 , hi = 1;
        for ( int i = 0; i < 24; i++ ) {
            float mid = ( lo + hi ) * .5f;
            if ( CameraDistance( mid ) < want ) lo = mid;
            else hi = mid;
        }

        return ( lo + hi ) * .5f;
    }

    /*
        Curve Hold Amount : progress -> path progress, slowing almost to a stop round each chunk's peak for that much
        of the progress ( eased in and out ). Progress spent at path progress p is 1 + each hold's bump there, so
        progress at p = ( p + the holds' eased steps up to p ) / the same at 1, and we go back the other way
    */
    const float HoldWidth = .03f;

    float PathProgress( float t )
    {
        // the same hold at each ( all of them together kept under 90% of the progress )
        float h = textChunks.Count > 0 ? Mathf.Min( curveHoldAmount , .9f / textChunks.Count ) : 0;
        if ( h <= 0 ) return t;

        float scale = 1 / ( 1 - h * textChunks.Count );

        // each chunk's peak, worked out once
        var peaks = new float[textChunks.Count];
        for ( int i = 0; i < peaks.Length; i++ ) peaks[i] = ChunkPeakPathT( textChunks[i] );

        float Spent( float p )
        {
            float sum = p;
            for ( int i = 0; i < peaks.Length; i++ ) {
                sum += h * scale * Mathf.SmoothStep( 0 , 1 , ( p - peaks[i] ) / HoldWidth + .5f );
            }

            return sum;
        }

        float target = t * Spent( 1 );
        float lo = 0 , hi = 1;
        for ( int i = 0; i < 24; i++ ) {
            float mid = ( lo + hi ) * .5f;
            if ( Spent( mid ) < target ) lo = mid;
            else hi = mid;
        }

        return ( lo + hi ) * .5f;
    }

    /*
        More than one of these ( one a cut scene ) all move the same truth, camera and glow, so only one goes. In edit
        mode : the one the cut scene being edited ( its Edit In Timeline pressed ) animates. Else ( in game, or nothing
        being edited ) : the one a timeline last animated. With only one about, it always goes
    */
    static CutScenePathFollow current;
    static int enabledCount;

    // a new cut scene's starting : the one a timeline last animated lets go ( else it keeps holding the camera / truth
    // at its end, over a cut scene that doesn't use one ). The new one's timeline takes it again if it animates one
    public static void ClearCurrent() => current = null;
    static readonly List<CutScenePathFollow> all = new List<CutScenePathFollow>();

    bool InCharge()
    {
#if UNITY_EDITOR
        // in edit mode, the cut scene being edited ( its Edit In Timeline pressed ) wins over what a timeline last
        // animated : the one its timeline animates
        if ( !Application.isPlaying && PlayCutScene.Editing != null ) {
            foreach (var f in all) if ( f != null && f.AnimatedBy( PlayCutScene.Editing ) ) return f == this;
        }
#endif
        // the only one about goes by itself , but not while another cut scene's on : that one just switched us on
        // ( the Second Cut Scene turns the gates on one by one : the first on took the camera till the next came on )
        return current == this || ( current == null && enabledCount <= 1 && !AnyCutSceneRunning() );
    }

    // a cut scene playing ( in game ) , or being previewed / edited on its timeline ( edit mode )
    static bool AnyCutSceneRunning()
    {
        if ( Application.isPlaying ) return WrenUtils.God.instance != null && WrenUtils.God.instance.inCutScene;

#if UNITY_EDITOR
        if ( PlayCutScene.Editing != null ) return true;

        foreach (var d in FindObjectsOfType<UnityEngine.Playables.PlayableDirector>()) {
            if ( d.playableGraph.IsValid() ) return true; // ( the Timeline window's previewing it )
        }
#endif
        return false;
    }



    public void Apply()
    {
        if ( path == null ) return;

        // not our cut scene : leave everything to the one that's on, and keep our text hidden
        if ( !InCharge() ) {
            foreach (var l in labels) if ( l != null ) l.enabled = false;
            return;
        }

        float length = Length;
        float t = Mathf.Clamp01( progress );

        // where along the path things are ( progress, held round the text chunks )
        float pathT = PathProgress( t );

        // the truth : steady along the path from Truth Start Distance to the end
        float s = Mathf.Lerp( truthStartDistance , 1 , pathT ) * length;

        float endB = EndBlendAt( pathT );

        // the truth : on the path, wobbling, onto its end spot at the last
        Vector3 truthPos = At( s );

        truthPos += Noise( t , 0 ) * truthNoise;

        if ( truthEnd != null ) truthPos = Vector3.Lerp( truthPos , truthEnd.position , endB );

        if ( truth != null ) {
            truth.position = truthPos;
            // the glow : its strength over the progress, and following straight away while scrubbing
            if ( truth.TryGetComponent( out NewTruthAdderGlobals glow ) ) {
                glow.strength = newTruthStrength * Mathf.Clamp01( newTruthStrengthCurve.Evaluate( t ) );
                glow.Push();
            }
        }

        // peeling off into the truth
        if ( newTruth != null ) {
            newTruth.addBlend = joinEnd > joinStart
                ? Mathf.SmoothStep( 0 , 1 , Mathf.InverseLerp( joinStart , joinEnd , t ) )
                : ( t >= joinStart ? 1 : 0 );
        }

        // the camera : back along the path ( held at the start till the truth's far enough on ), smoothed, up and
        // to the side, looking at the truth
        if ( cameraTarget != null ) {
            float c = CameraDistance( pathT );

            // how far the camera is from each text chunk's spot ( Text Camera Distance before it ), along the path ( 0 - 1 )
            float FromSpot( TextChunk chunk ) => Mathf.Abs( c - ( chunk.positionAlongCurve * length - textCameraDistance ) ) / length;

            // the noise calms down while a text chunk's showing
            float showing = 0;
            foreach (var chunk in textChunks) showing = Mathf.Max( showing , Mathf.SmoothStep( 0 , 1 , 1 - FromSpot( chunk ) / textFadeWindow ) );

            Vector3 camPos = CameraPathPos( c , cameraSmoothing * ( 1 - endB ) ) +
                             Noise( t , 100 ) * cameraNoise * ( 1 - textCalmsCamera * showing );

            // over the end the truth leaves the path for Truth End : the camera goes with it, as far as it's gone off
            if ( truthEnd != null ) camPos += ( truthEnd.position - At( s ) ) * endB;

            // and on past it by New Truth Final Offset ( the way the truth was going : path end to Truth End, or the
            // path's own way at its end ), so it ends up looking back
            if ( newTruthFinalOffset != 0 ) {
                Vector3 pathEnd = At( length );
                Vector3 on = truthEnd != null ? truthEnd.position - pathEnd : Vector3.zero;
                if ( on.sqrMagnitude < .01f ) on = pathEnd - At( length - 1 );
                camPos += on.normalized * newTruthFinalOffset * endB;
            }

            Vector3 look = ( truthPos + lookOffset - camPos ).normalized;

            // at the end, between the truth and where it started ( so both are in shot )
            Vector3 toStart = ( At( truthStartDistance * length ) - camPos ).normalized;
            look = Vector3.Slerp( look , toStart , finalLookAtStart * endB );

            // the text chunks : each one put by the path ( from its position along it ), set facing where the camera is
            // when it's showing it most, and sized for that distance. It fades in as the camera gets near ( the camera
            // turning to it ), then out again after ( the camera turning back )
            var cut = GetComponentInParent<PlayCutScene>();
            float fov = cut != null ? cut.FOV : Camera.main != null ? Camera.main.fieldOfView : 60;

            for ( int i = 0; i < textChunks.Count && i < labels.Count; i++ ) {
                var chunk = textChunks[i];
                var label = labels[i];
                if ( label == null ) continue;

                float p = chunk.positionAlongCurve;
                Vector3 textPos = At( p * length ) + Vector3.up * textHeight + Noise( p , 200 + i * 17 , false ) * textNoise;

                // where the camera is when it's showing it most ( no noise : the same every time )
                float peakT = ChunkPeakPathT( chunk );
                Vector3 peakCam = CameraPathPos( CameraDistance( peakT ) , cameraSmoothing * ( 1 - EndBlendAt( peakT ) ) );
                Vector3 fromPeak = textPos - peakCam;

                float lineHeight = 2 * fromPeak.magnitude * Mathf.Tan( fov * .5f * Mathf.Deg2Rad ) * textScreenSize;
                float parentScale = Mathf.Max( .0001f , transform.lossyScale.x );

                float fromSpot = FromSpot( chunk );
                float turned = Mathf.SmoothStep( 0 , 1 , 1 - fromSpot / textWindow );
                float faded = Mathf.SmoothStep( 0 , 1 , 1 - fromSpot / textFadeWindow );

                // not started yet : no text ( even one near the start )
                if ( t <= 0 ) faded = 0;

                label.text = chunk.text;
                label.alpha = faded;
                label.enabled = faded > .001f;
                label.transform.position = textPos;
                if ( fromPeak.sqrMagnitude > .0001f ) label.transform.rotation = Quaternion.LookRotation( fromPeak , Vector3.up );
                label.transform.localScale = Vector3.one * lineHeight / ( Mathf.Max( 1 , label.fontSize ) * .1f ) / parentScale;

                look = Vector3.Slerp( look , ( textPos - camPos ).normalized , turned * textLook );
            }

            cameraTarget.position = camPos;
            if ( look.sqrMagnitude > .0001f ) cameraTarget.rotation = Quaternion.LookRotation( look , Vector3.up );
        }
    }

    void OnDrawGizmosSelected()
    {
        if ( path == null ) return;

        if ( truth != null ) {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere( truth.position , 1 );
        }

        if ( cameraTarget != null ) {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere( cameraTarget.position , 1 );
        }

        // where the truth starts ( yellow ), the camera starts ( cyan ), and they cross ( magenta ), on the path
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere( At( truthStartDistance * Length ) , .75f );
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere( At( portalAwayStartDistance * Length ) , .75f );
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere( At( portalAwayTruthCrossDistance * Length ) , .75f );
    }
}
