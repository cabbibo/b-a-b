using System.Collections;
using UnityEngine;
using MagicCurve;
using WrenUtils;

// The tube around the walking path in the Ether ( on while WalkingTutorial says "FOLLOW THE PATH" ) . Goes on the
// object with the Curve and its TubeAlongCurve . Drawn with PathSafeZonePulse : a faint shimmer all the time ( the
// material's Shimmer , 0 = only the pulses ) and ripples along the tube from where you hit .
// Walk further from the path ( side to side , how high you are doesn't count ) than the tube's radius there : the
// pulse , a sound , and you're turned back along the path ( the way you were already going )
[ExecuteAlways]
[RequireComponent( typeof(MeshFilter) , typeof(MeshRenderer) )]
public class PathSafeZone : MonoBehaviour
{
    [Tooltip( "Empty = the Curve on this object ( the tube's )" )]
    public Curve path;

    [Tooltip( "Empty = the TubeAlongCurve on this object ( its radius , times the curve's width , is the wall )" )]
    public TubeAlongCurve tube;

    [Tooltip( "Off : just the shimmer , no turning back ( WalkingTutorial turns them on for FOLLOW THE PATH )" )]
    public bool wallsOn = true;

    [Tooltip( "Seconds the shimmer takes to grow in , each time this turns on ( play mode )" )]
    public float shimmerFadeIn = 4;

    [Tooltip( "The wall this much inside the tube ( so you're turned before you'd see through it )" )]
    public float wallInset = 0;

    [Header( "Hit" )]
    public AudioClip hitSound;
    public float hitVolume = 1;

    [Tooltip( "Each hit's pitch : picked between these" )]
    public Vector2 hitPitch = new Vector2( .8f , 1.2f );

    [Tooltip( "Seconds to turn the wren back along the path" )]
    public float turnTime = .6f;

    [Tooltip( "Where the wren's turned to face : 0 = straight at the closest spot on the path , 1 = straight along the " +
              "path ( towards its end )" )]
    [Range( 0 , 1 )] public float lookAlong = .6f;

    [Tooltip( "Facing further than this from the path ( degrees ) : turned round through facing it , even the long way . " +
              "Closer : just the short way in" )]
    [Range( 0 , 180 )] public float turnThroughPathPast = 130;

    [Tooltip( "Speed the wren's pushed back in ( side to side only ) while still outside" )]
    public float pushSpeed = 10;

    [Tooltip( "Seconds the pulse shows for ( match the material's Pulse Life )" )]
    public float pulseLife = 1.5f;

    MeshRenderer meshRenderer;
    MaterialPropertyBlock block;
    float pulseStart = -100;
    float enabledAt;
    Coroutine turning;
    bool beenInside; // ( only once you've been in it : starting outside doesn't pulse forever )
    Camera depthCamera; // ( the camera we turned its depth texture on for : the shader puts the scene's depth back from it )

    // the pulse's clock : the game's , or the editor's ( Test Pulse in edit mode )
    static float Now
    {
        get
        {
#if UNITY_EDITOR
            if ( !Application.isPlaying ) return (float)UnityEditor.EditorApplication.timeSinceStartup;
#endif
            return Time.time;
        }
    }

    static readonly int HitPosID = Shader.PropertyToID( "_HitPos" );
    static readonly int HitUVID = Shader.PropertyToID( "_HitUV" );
    static readonly int TubeSizeID = Shader.PropertyToID( "_TubeSize" );
    static readonly int PulseAgeID = Shader.PropertyToID( "_PulseAge" );
    static readonly int ShimmerID = Shader.PropertyToID( "_Shimmer" );
    static readonly int ShimmerFadeID = Shader.PropertyToID( "_ShimmerFade" );
    static readonly int WrenPosID = Shader.PropertyToID( "_WrenPos" );

    void OnEnable()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        block ??= new MaterialPropertyBlock();

        if ( path == null ) path = GetComponent<Curve>();
        if ( tube == null ) tube = GetComponent<TubeAlongCurve>();

        beenInside = false;
        pulseStart = -100;
        enabledAt = Time.time;
        SetPulse( 1000 ); // ( no ripple till a hit )

        // the camera's depth texture on ( the shader puts the scene's depth back from it after drawing the tube )
        var cam = God.instance != null && God.camera != null ? God.camera : Camera.main;
        if ( cam != null && ( cam.depthTextureMode & DepthTextureMode.Depth ) == 0 ) {
            cam.depthTextureMode |= DepthTextureMode.Depth;
            depthCamera = cam;
        }
    }

    void OnDisable()
    {
        turning = null;

        if ( depthCamera != null ) depthCamera.depthTextureMode &= ~DepthTextureMode.Depth; // ( only if it was us )
        depthCamera = null;
    }

    void Update()
    {
        float age = Now - pulseStart;
        bool pulsing = age < pulseLife;

#if UNITY_EDITOR
        // a Test Pulse in edit mode : keep it going
        if ( pulsing && !Application.isPlaying ) {
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
            UnityEditor.SceneView.RepaintAll();
        }
#endif

        // the shimmer on : always drawn , otherwise only while a pulse runs ( the grab pass isn't free )
        var mat = meshRenderer.sharedMaterial;
        bool shimmer = mat != null && mat.HasProperty( ShimmerID ) && mat.GetFloat( ShimmerID ) > 0;
        bool on = pulsing || shimmer;
        if ( meshRenderer.enabled != on ) meshRenderer.enabled = on;

        SetPulse( pulsing ? age : 1000 );

        if ( !Application.isPlaying || God.wren == null ) return;
        if ( !Across( God.wren.physics.rb.position , out var c ) ) return;

        // where the wren is ( the shimmer's Proximity ) , and the tube's size there ( what the ripples and that are measured in )
        meshRenderer.GetPropertyBlock( block );
        block.SetVector( WrenPosID , God.wren.physics.rb.position );
        block.SetVector( TubeSizeID , new Vector4( path.totalCurveLength , c.radius , 0 , 0 ) );
        meshRenderer.SetPropertyBlock( block );

        if ( wallsOn ) CheckWren( c );
    }

    void SetPulse( float age )
    {
        if ( meshRenderer == null ) return;
        // growing in since turned on ( always all there in edit mode )
        float fade = Application.isPlaying ? Mathf.SmoothStep( 0 , 1 , ( Time.time - enabledAt ) / Mathf.Max( shimmerFadeIn , .0001f ) ) : 1;

        meshRenderer.GetPropertyBlock( block );
        block.SetFloat( PulseAgeID , age );
        block.SetFloat( ShimmerFadeID , fade );
        meshRenderer.SetPropertyBlock( block );
    }


    // where the wren is in the tube's cross section , the same way TubeAlongCurve builds it : x along the curve's right ,
    // y along its up , in tube radii ( times the curve's width there ) . Inside = inside the tube's polygon ( Radial
    // Segments - 1 flat sides ) . How high doesn't count past Height Ignored Above : up there the wall's taken as
    // straight up ( so the top / bottom never turn you , only the sides )
    struct Cross
    {
        public float v;          // along the path
        public Vector3 center;   // on the path
        public Vector3 outward;  // flat , out the side you're nearest
        public float around;     // 0 - 1 round the tube ( its uv y )
        public float radius;     // the tube's , here ( world )
        public bool outside;
    }

    [Tooltip( "Past this much of the way up ( or down ) the tube , height's ignored : the wall's taken as straight up there" )]
    [Range( 0 , 1 )] public float heightIgnoredAbove = .7f;

    bool Across( Vector3 pos , out Cross c )
    {
        c = new Cross();

        if ( path == null || tube == null || path.bakedPoints == null || path.bakedPoints.Length < 2 ) return false;

        var data = path.GetClosestPointData( pos );
        c.v = Mathf.Lerp( data.x , data.y , data.z ) / ( path.bakedPoints.Length - 1 );
        c.center = path.GetPositionFromValueAlongCurve( c.v );

        // TubeAlongCurve : p + t * x - cross( d , t ) * y , x = sin( angle ) * w * r , y = cos( angle ) * w * r
        var t = path.GetRightFromValueAlongCurve( c.v );
        var d = path.GetForwardFromValueAlongCurve( c.v );
        var u = -Vector3.Cross( d , t );

        c.radius = tube.radius * path.GetWidthFromValueAlongCurve( c.v );
        float r = Mathf.Max( c.radius - wallInset , .0001f );

        // how much t and u , over the ( inset ) radius
        var local = pos - c.center;
        float x = Vector3.Dot( local , t ) / Mathf.Max( t.sqrMagnitude , 1e-8f ) / r;
        float y = Vector3.Dot( local , u ) / Mathf.Max( u.sqrMagnitude , 1e-8f ) / r;

        c.around = Mathf.Repeat( Mathf.Atan2( x , y ) / ( Mathf.PI * 2 ) , 1 );

        var flatRight = t;
        flatRight.y = 0;
        c.outward = flatRight.normalized * Mathf.Sign( x );

        // height past the cut off : as if at the cut off
        float yc = Mathf.Clamp( y , -heightIgnoredAbove , heightIgnoredAbove );
        float dist = Mathf.Sqrt( x * x + yc * yc );
        float angle = Mathf.Atan2( x , yc );

        // the polygon's edge that way ( TubeAlongCurve's rings : Radial Segments - 1 sides , a corner at angle 0 )
        int sides = Mathf.Max( 3 , tube.radialSegments - 1 );
        float sector = Mathf.PI * 2 / sides;
        float inSector = Mathf.Repeat( angle , sector ) - sector * .5f;
        float edge = Mathf.Cos( sector * .5f ) / Mathf.Cos( inSector );

        c.outside = dist > edge;
        return true;
    }

    void CheckWren( Cross c )
    {
        if ( !c.outside ) {
            beenInside = true;
            return;
        }

        if ( !beenInside || turning != null ) return;

        Hit( c );
    }

    void Hit( Cross c )
    {
        // on the wall , round from where you went out
        Pulse( c.v , c.around , c.radius );

        if ( hitSound != null ) God.audio.Play( hitSound , Random.Range( hitPitch.x , hitPitch.y ) , hitVolume );

        turning = StartCoroutine( TurnBack() );
    }

    // a ripple from v along the tube , around round it ( 0 - 1 , its uv )
    void Pulse( float v , float around , float radius )
    {
        float a = around * Mathf.PI * 2;
        var point = path.GetOffsetPositionFromValueAlongCurve( v , Mathf.Sin( a ) * radius , Mathf.Cos( a ) * radius );

        pulseStart = Now;
        meshRenderer.GetPropertyBlock( block );
        block.SetVector( HitPosID , point );
        block.SetVector( HitUVID , new Vector4( v , around , 0 , 0 ) );
        block.SetVector( TubeSizeID , new Vector4( path.totalCurveLength , radius , 0 , 0 ) );
        block.SetFloat( PulseAgeID , 0 );
        meshRenderer.SetPropertyBlock( block );
        meshRenderer.enabled = true;
    }

    // a ripple from a random spot on the tube ( edit mode too ) , no turning
    [EasyButtons.Button( "Test Pulse" )]
    public void TestPulse()
    {
        if ( path == null ) path = GetComponent<Curve>();
        if ( tube == null ) tube = GetComponent<TubeAlongCurve>();
        if ( meshRenderer == null ) meshRenderer = GetComponent<MeshRenderer>();
        block ??= new MaterialPropertyBlock();

        if ( path == null || tube == null ) {
            Debug.LogWarning( "[PathSafeZone] Needs a Curve and a TubeAlongCurve to pulse on" , this );
            return;
        }

        float v = Random.value;
        Pulse( v , Random.value , tube.radius * path.GetWidthFromValueAlongCurve( v ) );
    }

    // the wren : green inside , red outside ( select this , in play mode )
    void OnDrawGizmosSelected()
    {
        if ( !Application.isPlaying || God.wren == null ) return;
        if ( !Across( God.wren.physics.rb.position , out var c ) ) return;

        Gizmos.color = c.outside ? Color.red : Color.green;
        Gizmos.DrawWireSphere( God.wren.physics.rb.position , c.radius * .05f );
        Gizmos.DrawLine( c.center , God.wren.physics.rb.position );
    }

    IEnumerator TurnBack()
    {
        var wren = God.wren;
        var rb = wren.physics.rb;

        var pos = rb.position;
        var goalDir = wren.transform.forward;

        // always towards the path's end ( even looking back along it )
        var data = path.GetClosestPointData( pos );
        int a = (int)data.x;
        int b = (int)data.y;
        var along = Vector3.Lerp( path.bakedDirections[a] , path.bakedDirections[b] , data.z );
        along.y = 0;
        along.Normalize();

        // Look Along : between straight at the closest spot and straight along the path
        var toClosest = Vector3.Lerp( path.bakedPoints[a] , path.bakedPoints[b] , data.z ) - pos;
        toClosest.y = 0;
        toClosest = toClosest.sqrMagnitude > .0001f ? toClosest.normalized : along;

        goalDir = Vector3.Slerp( toClosest , along , lookAlong );
        if ( goalDir.sqrMagnitude < .0001f ) goalDir = along;
        goalDir.Normalize();

        // turned round ( flat ) : facing the path already , the short way in . Facing away ( past Turn Through Path Past ) ,
        // the way that passes facing the path , even if that's the long way round
        var fwd = wren.transform.forward;
        fwd.y = 0;
        float startYaw = Mathf.Atan2( fwd.x , fwd.z ) * Mathf.Rad2Deg;
        float toPathYaw = Mathf.Atan2( toClosest.x , toClosest.z ) * Mathf.Rad2Deg;
        float goalYaw = Mathf.Atan2( goalDir.x , goalDir.z ) * Mathf.Rad2Deg;

        float turn;
        if ( Mathf.Abs( Mathf.DeltaAngle( startYaw , toPathYaw ) ) <= turnThroughPathPast ) {
            turn = Mathf.DeltaAngle( startYaw , goalYaw ); // ( the short way )
        } else {
            turn = Mathf.Repeat( goalYaw - startYaw , 360 ); // ( turning right )
            if ( Mathf.Repeat( toPathYaw - startYaw , 360 ) > turn + .01f ) turn -= 360; // ( right wouldn't pass the path : left )
        }

        float t = 0;
        while (t < 1) {
            t += Time.deltaTime / Mathf.Max( turnTime , .0001f );
            wren.transform.rotation = Quaternion.Euler( 0 , startYaw + turn * Mathf.SmoothStep( 0 , 1 , t ) , 0 );
            rb.angularVelocity = Vector3.zero;

            // still outside : back in , side to side ( up and down left as it is )
            if ( Across( rb.position , out var c ) && c.outside && rb.isKinematic == false ) {
                var vel = rb.velocity;
                rb.velocity = new Vector3( -c.outward.x * pushSpeed , vel.y , -c.outward.z * pushSpeed );
            }

            yield return null;
        }

        turning = null;
    }
}
