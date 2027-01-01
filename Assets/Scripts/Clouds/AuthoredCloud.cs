using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using WrenUtils;

/*

    A cloud you make by hand , that looks like the heaven clouds and that the bird can push through.

    Put blobs ( AuthoredCloudBlob ) under it and move / scale them about. They get baked , with the heaven clouds' own noise ,
    into a grid of voxels ( AuthoredCloud.compute ) , and that's all the drawing ever looks at , so any number of blobs costs
    the same to draw. Pushing moves what's in the voxels , not the blobs , and the light is worked out per voxel too.
    It only does any of that while the bird's in it or it's settling , then it sleeps.

    AuthoredCloudRenderer draws them. GameObject/Clouds/Authored Cloud makes one to start from.

*/
[ExecuteAlways]
public class AuthoredCloud : MonoBehaviour
{
    [Header( "Shape" )]
    [Range( .5f , 8f ) , Tooltip( "Metres across a voxel. Smaller = finer lumps and holes , but 8x the voxels each time you halve it" )]
    public float voxelSize = 2;

    [Range( .5f , 10f ) , Tooltip( "How dense the blobs fill in. Low = the puffs break them up" )]
    public float fullness = 3.5f;

    [Tooltip( "Metres across the puffs' noise ( the heaven clouds' shape noise )" )]
    public float puffSize = 120;

    [Range( 0f , 3f ) , Tooltip( "0 = smooth metaballs , 1 = puffy , higher = ragged" )]
    public float puffs = 1.2f;

    [Tooltip( "Somewhere else in the noise , so two clouds aren't the same" )]
    public float seed;

    [Tooltip( "Metres across the fine detail that eats the edges" )]
    public float detailSize = 40;

    [Range( 0f , .9f )]
    public float detailStrength = .35f;

    [Tooltip( "Metres a second the detail drifts" )]
    public Vector3 detailDrift = new Vector3( 1.5f , .5f , .5f );

    [Header( "Substance" )]
    [Tooltip( "How thick it is ( per metre )" )]
    public float density = .1f;

    [Tooltip( "How fast it goes thick past its edge. 1 = misty , higher = solid" )]
    public float solidity = 2;

    [Range( 0f , .9f )]
    public float clearAir = .1f;

    [Tooltip( "Metres : it fades in over this far from the camera , so being in it isn't a blank screen" )]
    public float nearFade = 6;

    [Header( "Look" )]
    [Tooltip( "Take the colours and rim from this scene's post ( MountainPost = heaven ) . Empty = the ones below" )]
    public PostParameters lookFrom;

    // ( these are MountainPost's )
    public Color shadeLow  = new Color( .30060592f , .24630652f , .4245283f );
    public Color shadeHigh = new Color( 1f , .8443396f , .8990927f );
    public Color rimColor  = new Color( 1f , .42904854f , .3443396f );
    public float rimStrength = 2;

    [Range( 0f , 1f ) , Tooltip( "Rainbow in the rim and on the thin edges" )]
    public float zucconi = 1;
    public float zucconiScale = 1;

    [Tooltip( "Bands in the light. 0 = smooth" )]
    public float shadeSteps = 0;
    public float brightness = 1;

    [Tooltip( "How dark it gets away from the sun ( these are a lot smaller than the heaven clouds , so they need more )" )]
    public float shadows = 2.5f;

    [Range( 0f , 4f ) , Tooltip( "How dark the creases in the fine detail are" )]
    public float creases = 1.2f;

    [Header( "Pushing" )]
    public bool pushable = true;

    [Tooltip( "Metres round the bird that get pushed" )]
    public float pushRadius = 14;

    [Range( 0f , .9f ) , Tooltip( "How much of that is left empty , the rest piles up round the hole" )]
    public float holeSize = .55f;

    [Tooltip( "How hard. Low = the hole only opens if you're slow" )]
    public float pushStrength = 30;

    [Range( 0f , 1f ) , Tooltip( "How much gets dragged along behind the bird" )]
    public float drag = .15f;

    [Range( 0f , 1f ) , Tooltip( "How much it curls round the bird's path" )]
    public float swirl = .25f;

    [Tooltip( "How soon the drag and curl die out" )]
    public float damping = 1.2f;

    [Tooltip( "Seconds for a hole to close to about a third" )]
    public float returnTime = 6;

    [Range( 0f , 2f ) , Tooltip( "How much thicker it gets where it's squashed" )]
    public float rim = .8f;

    [Tooltip( "Pushes it too. Drag one through the cloud in the scene view to try the pushing without playing" )]
    public Transform testBird;

    [Header( "Particles" )]
    [Tooltip( "Every particle's a blob as well ( up to 512 ) . Rebakes every frame , so it costs more" )]
    public ParticleSystem particles;

    [Tooltip( "Times the particles' own size" )]
    public float particleSize = 1;

    [Tooltip( "The blobs move while playing ( animated ) . Rebakes every frame. In the editor they always do" )]
    public bool liveBlobs = false;

    [Header( "Quality" )]
    [Range( 16 , 128 ) , Tooltip( "Steps a ray takes to get across" )]
    public int steps = 64;

    [Tooltip( "Metres per step" )]
    public float stepSize = 4;

    [Tooltip( "Metres : not drawn past this ( thins out over the last fifth )" )]
    public float maxDistance = 5000;


    const int MaxBlobs     = 512;
    const int MaxAcross    = 192;
    const int LightSlices  = 4;
    const string ShaderPath = "Shaders/Clouds/AuthoredCloud";

    [StructLayout( LayoutKind.Sequential )]
    struct Blob
    {
        public Vector4 row0;
        public Vector4 row1;
        public Vector4 row2;
        public Vector4 info;
    }

    public static readonly List<AuthoredCloud> all = new();

    static ComputeShader compute;
    static Texture3D     shapeTex , detailTex;
    static ComputeBuffer noAir; // ( something to have there when a cloud's asleep )
    static int           bakeKernel , pushKernel , densityKernel , lightKernel , clearKernel;

    RenderTexture         rest , densityTex , lightTex;
    ComputeBuffer         blobBuffer , air;
    MaterialPropertyBlock mpb;

    readonly List<Blob> blobs = new();
    AuthoredCloudBlob[] children;
    ParticleSystem.Particle[] particleData;

    Vector3Int res;
    Vector3    boxMin , boxSize;
    float      voxel;

    int     bakedHash;
    bool    dirty = true;
    float   settle;     // seconds till it can sleep
    int     lightSlice; // slices left to light
    int     phase;      // which one's next
    bool    lit;        // it's been all the way round once
    Vector3 lightDir;
    Vector3 lastBird , lastTest;
    bool    hasBird , hasTest;
    float   lastTime;
    Vector3 detailOffset;

    public bool Ready   => densityTex != null && lightTex != null;
    public bool Moving  => air != null;
    public int  Voxels  => res.x * res.y * res.z;
    public Vector3Int Resolution => res;

    // where it is and how it's turned ( its scale only goes to the blobs , the voxels stay square )
    Matrix4x4 CloudToWorld => Matrix4x4.TRS( transform.position , transform.rotation , Vector3.one );

    public Bounds WorldBounds
    {
        get
        {
            var     m = CloudToWorld;
            Vector3 h = boxSize * .5f;
            Vector3 e = new Vector3(
                Mathf.Abs( m.m00 ) * h.x + Mathf.Abs( m.m01 ) * h.y + Mathf.Abs( m.m02 ) * h.z ,
                Mathf.Abs( m.m10 ) * h.x + Mathf.Abs( m.m11 ) * h.y + Mathf.Abs( m.m12 ) * h.z ,
                Mathf.Abs( m.m20 ) * h.x + Mathf.Abs( m.m21 ) * h.y + Mathf.Abs( m.m22 ) * h.z );
            return new Bounds( m.MultiplyPoint3x4( boxMin + h ) , e * 2 );
        }
    }


    void OnEnable()
    {
        dirty = true;
        children = null;
        hasBird = hasTest = false;
        lastTime = Time.realtimeSinceStartup;
        all.Add( this );
        AuthoredCloudRenderer.Refresh();
    }

    void OnDisable()
    {
        all.Remove( this );
        ReleaseAll();
        AuthoredCloudRenderer.Refresh();

        if ( all.Count == 0 ) {
            noAir?.Release();
            noAir = null;
        }
    }

    void OnValidate() => dirty = true;

    void OnTransformChildrenChanged() => Rebake();

    // call it if blobs are added or changed while playing ( in the editor it notices )
    public void Rebake()
    {
        children = null;
        dirty = true;
    }

    void ReleaseAll()
    {
        Release( ref rest );
        Release( ref densityTex );
        Release( ref lightTex );
        blobBuffer?.Release();
        blobBuffer = null;
        air?.Release();
        air = null;
        settle = 0;
    }

    static void Release( ref RenderTexture rt )
    {
        if ( rt == null ) return;
        rt.Release();
        if ( Application.isPlaying ) Destroy( rt );
        else DestroyImmediate( rt );
        rt = null;
    }


    static bool Load()
    {
        if ( !SystemInfo.supportsComputeShaders ) return false;

        if ( compute == null ) {
            compute = Resources.Load<ComputeShader>( ShaderPath );
            if ( compute == null ) return false;
            bakeKernel = compute.FindKernel( "Bake" );
            pushKernel = compute.FindKernel( "Push" );
            densityKernel = compute.FindKernel( "Density" );
            lightKernel = compute.FindKernel( "Light" );
            clearKernel = compute.FindKernel( "Clear" );
        }

        // the heaven clouds' ( Bird Island/Misc/Generate Cloud Noise )
        if ( shapeTex == null ) shapeTex = Resources.Load<Texture3D>( "postProcessing/Clouds/CloudShape" );
        if ( detailTex == null ) detailTex = Resources.Load<Texture3D>( "postProcessing/Clouds/CloudDetail" );
        if ( noAir == null ) noAir = new ComputeBuffer( 1 , sizeof(float) * 6 );

        return shapeTex != null && detailTex != null;
    }


    private static readonly PerfSampler s_perfUpdate = Perf.Sampler( "AuthoredCloud.LateUpdate" , "Rendering" );
    // ( late , so the bird's where it's going to be drawn )
    void LateUpdate()
    {
        using var _perf = s_perfUpdate.Auto();
        if ( !Load() ) return;

        float now = Time.realtimeSinceStartup;
        float dt  = Application.isPlaying ? Time.deltaTime : now - lastTime;
        lastTime = now;
        dt = Mathf.Min( dt , .1f );

        detailOffset -= detailDrift * dt;

        if ( dirty || liveBlobs || particles != null || !Application.isPlaying ) UpdateShape();
        if ( !Ready ) return;

        UpdatePush( dt );
        UpdateLight();

#if UNITY_EDITOR
        // the editor only updates when something changes , keep it going till it's settled
        if ( !Application.isPlaying && ( air != null || lightSlice > 0 ) ) UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
#endif
    }


    // ---- the blobs -> the voxels

    void UpdateShape()
    {
        GatherBlobs();

        int hash = Hash();
        if ( !dirty && hash == bakedHash && Ready ) return;
        dirty = false;
        bakedHash = hash;

        if ( blobs.Count == 0 || !Fit() ) {
            ReleaseAll();
            return;
        }

        if ( blobBuffer == null || blobBuffer.count < blobs.Count ) {
            blobBuffer?.Release();
            blobBuffer = new ComputeBuffer( Mathf.NextPowerOfTwo( blobs.Count ) , Marshal.SizeOf<Blob>() );
        }
        blobBuffer.SetData( blobs );

        SetBox();
        compute.SetInt( "_BlobCount" , blobs.Count );
        compute.SetFloat( "_ShapeSize" , Mathf.Max( 1 , puffSize ) );
        compute.SetVector( "_ShapeOffset" , new Vector3( 13 , 57 , 91 ) + new Vector3( 37.7f , 71.3f , 19.1f ) * seed );
        compute.SetFloat( "_Fullness" , fullness );
        compute.SetFloat( "_Billow" , puffs );
        compute.SetBuffer( bakeKernel , "_Blobs" , blobBuffer );
        compute.SetTexture( bakeKernel , "_ShapeTex" , shapeTex );
        compute.SetTexture( bakeKernel , "_RestOut" , rest );
        Dispatch( bakeKernel );

        Resolve();
        lightSlice = LightSlices;
    }

    void GatherBlobs()
    {
        blobs.Clear();

        if ( children == null || !Application.isPlaying ) children = GetComponentsInChildren<AuthoredCloudBlob>();

        var toWorld = CloudToWorld;
        foreach ( var b in children ) {
            if ( b == null || !b.isActiveAndEnabled || b.amount == 0 || blobs.Count >= MaxBlobs ) continue;

            var s = b.transform.lossyScale;
            if ( Mathf.Abs( s.x * s.y * s.z ) < 1e-6f ) continue;

            Add( b.transform.worldToLocalMatrix * toWorld , b.amount );
        }

        if ( particles == null ) return;

        if ( particleData == null ) particleData = new ParticleSystem.Particle[ MaxBlobs ];
        int count = particles.GetParticles( particleData );
        var main  = particles.main;

        var space = main.simulationSpace == ParticleSystemSimulationSpace.Local ? particles.transform.localToWorldMatrix
                  : main.simulationSpace == ParticleSystemSimulationSpace.Custom && main.customSimulationSpace != null ? main.customSimulationSpace.localToWorldMatrix
                  : Matrix4x4.identity;

        for ( int i = 0; i < count && blobs.Count < MaxBlobs; i++ ) {
            float r = particleData[ i ].GetCurrentSize( particles ) * .5f * particleSize;
            if ( r < .01f ) continue;
            var ball = Matrix4x4.TRS( space.MultiplyPoint3x4( particleData[ i ].position ) , Quaternion.identity , Vector3.one * r );
            Add( ball.inverse * toWorld , particleData[ i ].GetCurrentColor( particles ).a / 255f );
        }
    }

    void Add( Matrix4x4 toBlob , float amount )
    {
        blobs.Add( new Blob { row0 = toBlob.GetRow( 0 ) , row1 = toBlob.GetRow( 1 ) , row2 = toBlob.GetRow( 2 ) , info = new Vector4( amount , 0 , 0 , 0 ) } );
    }

    int Hash()
    {
        unchecked {
            int h = 17;
            foreach ( var b in blobs ) h = ( ( ( h * 31 + b.row0.GetHashCode() ) * 31 + b.row1.GetHashCode() ) * 31 + b.row2.GetHashCode() ) * 31 + b.info.x.GetHashCode();
            return h;
        }
    }

    // the box round the blobs , and the voxels in it
    bool Fit()
    {
        Vector3 lo = Vector3.one * float.MaxValue , hi = Vector3.one * float.MinValue;
        foreach ( var b in blobs ) {
            if ( b.info.x <= 0 ) continue;

            var m = Matrix4x4.identity;
            m.SetRow( 0 , b.row0 );
            m.SetRow( 1 , b.row1 );
            m.SetRow( 2 , b.row2 );
            m = m.inverse;

            Vector3 c = m.GetColumn( 3 );
            Vector3 e = new Vector3( new Vector3( m.m00 , m.m01 , m.m02 ).magnitude , new Vector3( m.m10 , m.m11 , m.m12 ).magnitude , new Vector3( m.m20 , m.m21 , m.m22 ).magnitude );
            lo = Vector3.Min( lo , c - e );
            hi = Vector3.Max( hi , c + e );
        }
        if ( lo.x > hi.x ) return false;

        // room for it to be pushed out into
        float   v    = Mathf.Max( .25f , voxelSize );
        Vector3 pad  = Vector3.one * ( 2 * v + ( pushable ? pushRadius * holeSize * .5f : 0 ) );
        bool    live = particles != null || liveBlobs;

        // moving ones keep the box they've got while they fit in it ( and get a bit extra ) , so it isn't remade every frame
        if ( live && Ready && Inside( lo , hi ) ) return true;
        if ( live ) pad += ( hi - lo ) * .15f;

        lo -= pad;
        hi += pad;

        Vector3 size = hi - lo;
        v = Mathf.Max( v , Mathf.Max( size.x , Mathf.Max( size.y , size.z ) ) / MaxAcross );

        // ( fours , that's how the compute goes through them )
        var newRes = new Vector3Int( Mathf.CeilToInt( size.x / v / 4 ) * 4 , Mathf.CeilToInt( size.y / v / 4 ) * 4 , Mathf.CeilToInt( size.z / v / 4 ) * 4 );

        voxel = v;
        boxMin = lo;
        boxSize = (Vector3)newRes * v;

        if ( newRes != res || !Ready ) {
            res = newRes;
            Release( ref rest );
            Release( ref densityTex );
            Release( ref lightTex );
            rest = Volume( RenderTextureFormat.RHalf , "Cloud Rest" );
            densityTex = Volume( RenderTextureFormat.RHalf , "Cloud Density" );
            lightTex = Volume( RenderTextureFormat.ARGBHalf , "Cloud Light" );

            lit = false;

            air?.Release(); // whatever was pushed was in the old voxels
            air = null;
        }
        return true;
    }

    bool Inside( Vector3 lo , Vector3 hi )
    {
        Vector3 a = lo - boxMin , b = boxMin + boxSize - hi;
        return Mathf.Min( a.x , Mathf.Min( a.y , a.z ) ) >= 0 && Mathf.Min( b.x , Mathf.Min( b.y , b.z ) ) >= 0;
    }

    RenderTexture Volume( RenderTextureFormat format , string label )
    {
        var rt = new RenderTexture( res.x , res.y , 0 , format , RenderTextureReadWrite.Linear )
        {
            dimension = UnityEngine.Rendering.TextureDimension.Tex3D ,
            volumeDepth = res.z ,
            enableRandomWrite = true ,
            filterMode = FilterMode.Bilinear ,
            wrapMode = TextureWrapMode.Clamp ,
            name = label ,
            hideFlags = HideFlags.HideAndDontSave
        };
        rt.Create();
        return rt;
    }

    void SetBox()
    {
        compute.SetInts( "_Res" , res.x , res.y , res.z );
        compute.SetVector( "_Min" , boxMin );
        compute.SetVector( "_Size" , boxSize );
        compute.SetFloat( "_Voxel" , voxel );
    }

    void Dispatch( int kernel )
    {
        compute.Dispatch( kernel , ( res.x + 3 ) / 4 , ( res.y + 3 ) / 4 , ( res.z + 3 ) / 4 );
    }


    // ---- pushing

    void UpdatePush( float dt )
    {
        // while playing the bird , and Test Bird if there's one ( the editor only has that )
        Transform bird = null;
        if ( Application.isPlaying && God.instance != null && God.wren != null ) bird = God.wren.transform;

        bool touched = false;
        if ( pushable && dt > 1e-5f ) {
            var toCloud = CloudToWorld.inverse;
            touched |= PushBy( bird , ref lastBird , ref hasBird , toCloud , dt , true );
            touched |= PushBy( testBird , ref lastTest , ref hasTest , toCloud , dt , !touched );
        }

        if ( touched ) settle = returnTime * 5;
        if ( air == null || dt <= 1e-5f ) return;

        if ( !touched ) {
            SetPush( Vector3.zero , Vector3.zero , dt , dt , false );
            settle -= dt;
        }

        // settled : back to how it was , and nothing more to do till next time
        if ( settle <= 0 || !pushable ) {
            air.Release();
            air = null;
        }

        Resolve();
        lightSlice = Mathf.Max( lightSlice , LightSlices );
    }

    bool PushBy( Transform t , ref Vector3 last , ref bool has , Matrix4x4 toCloud , float dt , bool first )
    {
        if ( t == null || !t.gameObject.activeInHierarchy ) {
            has = false;
            return false;
        }

        Vector3 to   = toCloud.MultiplyPoint3x4( t.position );
        Vector3 from = has ? last : to;
        last = to;
        has = true;
        if ( ( to - from ).magnitude > 60 ) from = to; // it was moved there , it didn't fly

        // not near it
        Vector3 r = Vector3.one * pushRadius;
        Vector3 a = Vector3.Min( from , to ) - r , b = Vector3.Max( from , to ) + r;
        if ( a.x > boxMin.x + boxSize.x || a.y > boxMin.y + boxSize.y || a.z > boxMin.z + boxSize.z ) return false;
        if ( b.x < boxMin.x || b.y < boxMin.y || b.z < boxMin.z ) return false;

        if ( air == null ) {
            air = new ComputeBuffer( Voxels , sizeof(float) * 6 );
            compute.SetBuffer( clearKernel , "_Air" , air );
            compute.SetInts( "_Res" , res.x , res.y , res.z );
            compute.Dispatch( clearKernel , ( res.x + 3 ) / 4 , ( res.y + 3 ) / 4 , ( res.z + 3 ) / 4 );
        }

        // ( two of them pushing : time only goes by for the first )
        SetPush( from , to , first ? dt : 0 , dt , true );
        return true;
    }

    void SetPush( Vector3 from , Vector3 to , float dt , float birdDt , bool on )
    {
        SetBox();
        compute.SetFloat( "_DT" , dt );
        compute.SetFloat( "_BirdDT" , birdDt );
        compute.SetVector( "_BirdFrom" , from );
        compute.SetVector( "_BirdTo" , to );
        compute.SetVector( "_BirdVel" , ( to - from ) / birdDt );
        compute.SetFloat( "_BirdOn" , on ? 1 : 0 );
        compute.SetFloat( "_PushRadius" , Mathf.Max( .1f , pushRadius ) );
        compute.SetFloat( "_HoleSize" , holeSize );
        compute.SetFloat( "_PushStrength" , pushStrength );
        compute.SetFloat( "_Drag" , drag );
        compute.SetFloat( "_Swirl" , swirl );
        compute.SetFloat( "_Damping" , damping );
        compute.SetFloat( "_ReturnTime" , Mathf.Max( .05f , returnTime ) );
        compute.SetBuffer( pushKernel , "_Air" , air );
        Dispatch( pushKernel );
    }

    // how it is at rest + how it's been pushed -> what's drawn
    void Resolve()
    {
        SetBox();
        compute.SetFloat( "_Pushed" , air != null ? 1 : 0 );
        compute.SetFloat( "_Rim" , rim );
        compute.SetBuffer( densityKernel , "_Air" , air ?? noAir );
        compute.SetTexture( densityKernel , "_Rest" , rest );
        compute.SetTexture( densityKernel , "_DensityOut" , densityTex );
        Dispatch( densityKernel );
    }


    // ---- light

    void UpdateLight()
    {
        Vector3 dir = Quaternion.Inverse( transform.rotation ) * AuthoredCloudRenderer.SunDir;
        if ( Vector3.Angle( dir , lightDir ) > .5f ) {
            lightDir = dir;
            lightSlice = Mathf.Max( lightSlice , LightSlices );
        }
        if ( lightSlice <= 0 ) return;

        // a new one all at once , or it'd be a flash of nothing
        bool whole = !lit || !Application.isPlaying;
        lit = true;
        LightSlice( whole ? 0 : phase % LightSlices , whole ? 1 : LightSlices );
        lightSlice = whole ? 0 : lightSlice - 1;
        phase++;
    }

    void LightSlice( int offset , int stride )
    {
        SetBox();
        compute.SetVector( "_SunDir" , lightDir );
        compute.SetFloat( "_LightStep" , 8 );
        compute.SetFloat( "_DensityPerMetre" , density * shadows );
        compute.SetFloat( "_Solidity" , solidity );
        compute.SetInt( "_SliceOffset" , offset );
        compute.SetInt( "_SliceStride" , stride );
        compute.SetTexture( lightKernel , "_DensityIn" , densityTex );
        compute.SetTexture( lightKernel , "_LightOut" , lightTex );
        compute.Dispatch( lightKernel , ( res.x + 7 ) / 8 , ( res.y + 7 ) / 8 , ( res.z + stride - 1 ) / stride );
    }


    // ---- what the drawing needs ( AuthoredCloudRenderer )

    public MaterialPropertyBlock Block( Camera cam )
    {
        if ( mpb == null ) mpb = new MaterialPropertyBlock();

        var   look  = lookFrom;
        var   toRot = Quaternion.Inverse( transform.rotation );
        var   proj  = cam.projectionMatrix;
        float away  = Vector3.Distance( cam.transform.position , WorldBounds.ClosestPoint( cam.transform.position ) );
        float fade  = 1 - Mathf.InverseLerp( maxDistance * .8f , maxDistance , away );

        mpb.SetMatrix( "_ACCamToCloud" , Matrix4x4.Rotate( toRot * cam.transform.rotation ) * Matrix4x4.Scale( new Vector3( 1 , 1 , -1 ) ) );
        mpb.SetVector( "_ACFrustum" , new Vector4( proj.m00 , proj.m11 , proj.m02 , proj.m12 ) );
        mpb.SetVector( "_ACCamPos" , toRot * ( cam.transform.position - transform.position ) );

        mpb.SetTexture( "_ACDensityTex" , densityTex );
        mpb.SetTexture( "_ACLightTex" , lightTex );
        mpb.SetTexture( "_ACDetailTex" , detailTex );
        mpb.SetVector( "_ACMin" , boxMin );
        mpb.SetVector( "_ACSize" , boxSize );
        mpb.SetFloat( "_ACVoxel" , voxel );

        mpb.SetFloat( "_ACDensity" , Mathf.Max( 0 , density ) * fade );
        mpb.SetFloat( "_ACSolidity" , Mathf.Max( .01f , solidity ) );
        mpb.SetFloat( "_ACClearAir" , clearAir );
        mpb.SetFloat( "_ACDetailSize" , Mathf.Max( 1 , detailSize ) );
        mpb.SetFloat( "_ACDetailStrength" , detailStrength );
        mpb.SetVector( "_ACDetailOffset" , detailOffset );
        mpb.SetFloat( "_ACNearFade" , nearFade );
        mpb.SetFloat( "_ACSteps" , steps );
        mpb.SetFloat( "_ACStepSize" , Mathf.Max( .25f , stepSize ) );

        mpb.SetVector( "_ACSunDir" , toRot * AuthoredCloudRenderer.SunDir );
        mpb.SetFloat( "_ACSunIntensity" , look != null ? look.cloudsSunIntensity * brightness : brightness );
        mpb.SetVector( "_ACShadeLow" , ( look != null ? look.cloudsShadeLow : shadeLow ).linear );
        mpb.SetVector( "_ACShadeHigh" , ( look != null ? look.cloudsShadeHigh : shadeHigh ).linear );
        mpb.SetVector( "_ACRimColor" , ( look != null ? look.cloudsRimColor : rimColor ).linear );
        mpb.SetFloat( "_ACRimStrength" , look != null ? look.cloudsRimStrength : rimStrength );
        mpb.SetFloat( "_ACZucconi" , look != null ? look.cloudsZucconi : zucconi );
        mpb.SetFloat( "_ACZucconiScale" , look != null ? look.cloudsZucconiScale : zucconiScale );
        mpb.SetFloat( "_ACShadeSteps" , Mathf.Max( 0 , look != null ? look.cloudsShadeSteps : shadeSteps ) );
        mpb.SetFloat( "_ACShadeStepsDistance" , look != null ? look.cloudsShadeStepsDistance : 2000 );
        mpb.SetFloat( "_ACCreases" , creases );
        return mpb;
    }


    void OnDrawGizmosSelected()
    {
        if ( !Ready ) return;
        Gizmos.matrix = CloudToWorld;
        Gizmos.color = new Color( 1 , 1 , 1 , .2f );
        Gizmos.DrawWireCube( boxMin + boxSize * .5f , boxSize );

        if ( testBird != null ) {
            Gizmos.matrix = Matrix4x4.identity;
            Gizmos.color = new Color( 1 , .5f , 0 , .5f );
            Gizmos.DrawWireSphere( testBird.position , pushRadius );
        }
    }
}
