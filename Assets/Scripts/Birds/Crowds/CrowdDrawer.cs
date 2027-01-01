using System;
using System.Collections.Generic;
using Crest;
using UnityEngine;
using UnityEngine.Rendering;

namespace LivingBirds
{
// Draws the flocks. Far ones go to the graphics card as one CrowdFrame each and a compute shader puts the birds round it;
// near ones are sent as they are. Both end up in the same draws: one per kind of bird and level of detail.
public class CrowdDrawer
{
    public const int BUNCH = 64;
    // how big on screen ( wingspan over screen height ) before a bird gets a finer shape. Smaller than the last = BirdFar
    static readonly float[] LEVEL = BirdManager.LEVELS;
    const int FAR = 3 , LEVELS = 4;
    // Birds smaller than this are drawn bigger and fewer , so a flock thins into the distance instead of flickering
    const float SMALLEST = .0024f;

    class Kind
    {
        public BirdSpeciesSO species;
        public BirdShape     shape;
        public CrystalBirds.CrystalBirdSO     gem;         // the crystal bird they are now , or none
        public CrystalBirds.CrystalCrowdShape stones;
        public Material      full , far;
        public RenderTexture stamp;
        public int           version = -1;
        public readonly List<uint>[]      bunches = new List<uint>[LEVELS];        // flock , first , count , size
        public readonly List<CrowdBird>[] near    = new List<CrowdBird>[LEVELS];
        public bool Good => shape != null || gem != null;
        public Mesh Level( int i ) => stones != null ? stones.levels[i] : shape.levels[i];
        public int  Levels => stones != null ? stones.levels.Length : shape.levels.Length;
    }

    readonly Dictionary<BirdSpeciesSO , Kind> kinds = new Dictionary<BirdSpeciesSO , Kind>() , gems = new Dictionary<BirdSpeciesSO , Kind>();        // as they were , and as crystals
    readonly List<Kind> everybody = new List<Kind>();
    readonly List<CrowdFrame> frames = new List<CrowdFrame>();
    readonly List<uint>       all    = new List<uint>();
    readonly List<CrowdBird>  close  = new List<CrowdBird>();
    readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

    ComputeShader place , ride;
    int           kernel , rideKernel;
    ComputeBuffer land , frameBuf , bunchBuf , farBuf , nearBuf;
    Mesh          farMesh;
    Shader        fullShader , farShader , stampShader , gemShader , gemStamp;
    readonly Plane[] view = new Plane[6];

    public Camera only;         // draws for this one. None = for all of them
    public int  Drawn    { get; private set; }
    public bool Works    { get; private set; }

    static readonly int _Placed = Shader.PropertyToID( "_Placed" ) , _First = Shader.PropertyToID( "_First" ) , _GemPose = Shader.PropertyToID( "_GemPose" ) , _GemMany = Shader.PropertyToID( "_GemMany" );

    public CrowdDrawer( CrowdLand l )
    {
        place       = Resources.Load<ComputeShader>( "Shaders/BirdCrowd/BirdCrowd" );
        fullShader  = Resources.Load<Shader>( "Shaders/BirdCrowd/BirdCrowd" );
        farShader   = Resources.Load<Shader>( "Shaders/BirdCrowd/BirdFar" );
        stampShader = Resources.Load<Shader>( "Shaders/BirdCrowd/BirdStamp" );
        gemShader   = Resources.Load<Shader>( "Shaders/BirdCrowd/GemCrowd" );
        gemStamp    = Resources.Load<Shader>( "Shaders/BirdCrowd/GemStamp" );
        Works = SystemInfo.supportsComputeShaders && place != null && fullShader != null && farShader != null && stampShader != null;
        if ( !Works ) { Debug.LogWarning( "[BirdCrowds] the flock shaders are missing , or this machine can't run them. Only near birds will show." ); return; }
        kernel = place.FindKernel( "Place" );
        land   = new ComputeBuffer( l.height.Length , 4 );
        land.SetData( l.height );
        place.SetBuffer( kernel , "_CrowdLand" , land );
        place.SetVector( "_CrowdLandAt" , new Vector4( l.origin.x , l.origin.z , l.cellX , l.cellZ ) );
        place.SetInt( "_CrowdLandN" , l.n );
        farMesh = FarMesh();

        ride = Resources.Load<ComputeShader>( "Shaders/BirdCrowd/BirdCrowdSea" );
        if ( ride == null ) return;
        rideKernel = ride.FindKernel( "Ride" );
        ride.SetBuffer( rideKernel , "_CrowdLand" , land );
        ride.SetVector( "_CrowdLandAt" , new Vector4( l.origin.x , l.origin.z , l.cellX , l.cellZ ) );
        ride.SetInt( "_CrowdLandN" , l.n );
    }

    // Birds low over the sea go up and down with Crest's waves.
    void Ride( ComputeBuffer birds , int count )
    {
        OceanRenderer o = OceanRenderer.Instance;
        if ( ride == null || o == null || o._lodDataAnimWaves == null || o._bufCascadeDataTgt == null ) return;
        RenderTexture waves = o._lodDataAnimWaves.DataTexture;
        if ( waves == null || !waves.IsCreated() ) return;
        ride.SetTexture( rideKernel , "_LD_TexArray_AnimatedWaves" , waves );
        ride.SetBuffer( rideKernel , "_CrestCascadeData" , o._bufCascadeDataTgt );
        ride.SetVector( "_CrowdSeaMiddle" , o.Root.position );
        ride.SetFloat( "_CrowdSeaSlices" , o.CurrentLodCount );
        ride.SetFloat( "_CrowdSea" , o.SeaLevel );
        ride.SetBuffer( rideKernel , "_Placed" , birds );
        const int MOST = 65535 * 64;            // groups one dispatch can have
        for ( int from = 0; from < count; from += MOST ) {
            int n = Mathf.Min( MOST , count - from );
            ride.SetInt( "_CrowdFrom" , from );
            ride.SetInt( "_CrowdCount" , n );
            ride.Dispatch( rideKernel , ( n + 63 ) / 64 , 1 , 1 );
        }
    }

    // ( also while you edit )
    public static void Away( UnityEngine.Object o ) { if ( Application.isPlaying ) UnityEngine.Object.Destroy( o ); else UnityEngine.Object.DestroyImmediate( o ); }

    public void Destroy()
    {
        foreach ( ComputeBuffer b in new[] { land , frameBuf , bunchBuf , farBuf , nearBuf } ) b?.Release();
        foreach ( Kind k in everybody ) {
            k.shape?.Destroy();
            k.stones?.Destroy();
            if ( k.full != null )  Away( k.full );
            if ( k.far != null )   Away( k.far );
            if ( k.stamp != null ) k.stamp.Release();
        }
        kinds.Clear(); gems.Clear(); everybody.Clear();
        if ( farMesh != null ) Away( farMesh );
    }

    // ── what's in it this frame ──────────────────────────────────────────────────────────────────
    float   lens , detail;
    Vector3 eye;

    public void Begin( Camera cam )
    {
        frames.Clear(); all.Clear(); close.Clear();
        Drawn = 0;
        foreach ( Kind k in everybody ) for ( int i = 0; i < LEVELS; i++ ) { k.bunches[i].Clear(); k.near[i].Clear(); }
        eye    = cam.transform.position;
        lens   = 2f * Mathf.Tan( cam.fieldOfView * .5f * Mathf.Deg2Rad );
        detail = Mathf.Lerp( .35f , 1f , PerfController.detail );
        GeometryUtility.CalculateFrustumPlanes( cam , view );
    }

    public bool Sees( Vector3 at , float radius )
    {
        for ( int i = 0; i < 6; i++ ) if ( view[i].GetDistanceToPoint( at ) < -radius - 4f ) return false;
        return true;
    }

    // A whole flock , placed on the graphics card. Its frame has to be worked out already.
    public void Far( BirdSpeciesSO species , CrystalBirds.CrystalBirdSO gem , CrowdFlock f , int most )
    {
        Kind k = Get( species , gem );
        if ( k == null || !k.Good || f.count == 0 || f.frame.show <= .01f ) return;
        float d    = Mathf.Max( 1f , ( f.seenAt - eye ).magnitude - f.seenSize * .5f );
        float seen = f.ways.size * f.frame.show / ( d * lens );
        int   n    = f.count;
        float grow = 1f;
        if ( seen < SMALLEST ) {
            grow = SMALLEST / seen;
            n    = Mathf.CeilToInt( n / Mathf.Pow( grow , 1.5f ) );
        }
        n = Mathf.Min( n , most );
        if ( n <= 0 ) return;
        seen  = BirdManager.Seen( seen * detail , n );
        int level = seen > LEVEL[0] ? 0 : seen > LEVEL[1] ? 1 : seen > LEVEL[2] ? 2 : FAR;
        if ( level < FAR ) level = Mathf.Min( level , k.Levels - 1 );

        uint me = (uint)frames.Count , size = (uint)BitConverter.SingleToInt32Bits( grow );
        frames.Add( f.frame );
        List<uint> into = k.bunches[level];
        for ( int i = 0; i < n; i += BUNCH ) { into.Add( me ); into.Add( (uint)i ); into.Add( (uint)Mathf.Min( BUNCH , n - i ) ); into.Add( size ); }
        Drawn += n;
    }

    // Birds that are on the CPU.
    public void Near( BirdSpeciesSO species , CrystalBirds.CrystalBirdSO gem , CrowdBird[] birds , int count )
    {
        Kind k = Get( species , gem );
        if ( k == null || !k.Good ) return;
        for ( int i = 0; i < count; i++ ) {
            float d    = Mathf.Max( .1f , ( birds[i].pos - eye ).magnitude );
            float seen = BirdManager.Seen( birds[i].size / ( d * lens ) * detail );
            int level  = seen > LEVEL[0] ? 0 : seen > LEVEL[1] ? 1 : seen > LEVEL[2] ? 2 : FAR;
            if ( level < FAR ) level = Mathf.Min( level , k.Levels - 1 );
            k.near[level].Add( birds[i] );
        }
        Drawn += count;
    }

    public void End()
    {
        if ( !Works ) return;

        // far: one compute dispatch for everybody
        foreach ( Kind k in everybody ) for ( int i = 0; i < LEVELS; i++ ) all.AddRange( k.bunches[i] );
        int bunches = all.Count / 4;
        if ( bunches > 0 ) {
            Fit( ref frameBuf , frames.Count , CrowdFrame.STRIDE );
            Fit( ref bunchBuf , bunches , 16 );
            Fit( ref farBuf , bunches * BUNCH , CrowdBird.STRIDE );
            frameBuf.SetData( frames );
            bunchBuf.SetData( all );
            place.SetBuffer( kernel , "_Frames" , frameBuf );
            place.SetBuffer( kernel , "_Bunches" , bunchBuf );
            place.SetBuffer( kernel , "_Placed" , farBuf );
            place.Dispatch( kernel , bunches , 1 , 1 );
            Ride( farBuf , bunches * BUNCH );
        }
        foreach ( Kind k in everybody ) for ( int i = 0; i < LEVELS; i++ ) close.AddRange( k.near[i] );
        if ( close.Count > 0 ) { Fit( ref nearBuf , close.Count , CrowdBird.STRIDE ); nearBuf.SetData( close ); Ride( nearBuf , close.Count ); }

        int farAt = 0 , nearAt = 0;
        foreach ( Kind k in everybody ) for ( int i = 0; i < LEVELS; i++ ) {
            int b = k.bunches[i].Count / 4 * BUNCH , n = k.near[i].Count;
            if ( b > 0 ) Draw( k , i , farBuf , farAt , b , false );
            if ( n > 0 ) Draw( k , i , nearBuf , nearAt , n , i < 2 );
            farAt += b; nearAt += n;
        }
    }

    static readonly Bounds everywhere = new Bounds( Vector3.zero , Vector3.one * 100000f );

    void Draw( Kind k , int level , ComputeBuffer from , int first , int count , bool shadow )
    {
        block.Clear();
        block.SetBuffer( _Placed , from );
        block.SetInt( _First , first );
        if ( level == FAR ) {
            Graphics.DrawMeshInstancedProcedural( farMesh , 0 , k.far , everywhere , count , block , ShadowCastingMode.Off , false , 0 , only , LightProbeUsage.Off );
            return;
        }
        ShadowCastingMode cast = shadow ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
        if ( k.stones != null ) { block.SetBuffer( _GemPose , k.stones.Poses( level ) ); block.SetInt( _GemMany , k.stones.Many( level ) ); }
        for ( int sub = 0; sub < ( k.stones != null ? 1 : 2 ); sub++ ) Graphics.DrawMeshInstancedProcedural( k.Level( level ) , sub , k.full , everywhere , count , block , cast , true , 0 , only , LightProbeUsage.Off );
    }

    static void Fit( ref ComputeBuffer b , int count , int stride )
    {
        if ( b != null && b.count >= count ) return;
        b?.Release();
        b = new ComputeBuffer( Mathf.NextPowerOfTwo( Mathf.Max( 64 , count ) ) , stride );
    }

    // ── kinds ────────────────────────────────────────────────────────────────────────────────────
    Kind Get( BirdSpeciesSO s , CrystalBirds.CrystalBirdSO gem )
    {
        if ( s == null || !Works ) return null;
        if ( gemShader == null || gemStamp == null ) gem = null;
        var into = gem != null ? gems : kinds;
        if ( !into.TryGetValue( s , out Kind k ) ) {
            k = into[s] = new Kind { species = s , gem = gem , shape = gem != null ? null : BirdShape.Load( s ) };
            everybody.Add( k );
            for ( int i = 0; i < LEVELS; i++ ) { k.bunches[i] = new List<uint>(); k.near[i] = new List<CrowdBird>(); }
            if ( !k.Good ) { Debug.LogWarning( "[BirdCrowds] " + s.name + " needs a shape ( or My Mesh )." , s ); return k; }
            k.full = new Material( gem != null ? gemShader : fullShader );
            k.far  = new Material( farShader );
        }
        // the crystal bird was changed , or it is another one now
        if ( gem != null && ( k.gem != gem || k.stones == null || k.stones.version != gem.changed ) ) { k.stones?.Destroy(); k.gem = gem; k.stones = new CrystalBirds.CrystalCrowdShape( gem ); k.version = -1; }
        if ( k.Good && ( k.version != s.version || !k.stamp.IsCreated() ) ) {
            k.version = s.version;
            s.Apply( k.far );
            if ( gem != null ) { k.full.SetColor( "_Ink" , gem.lines ); k.full.SetFloat( "_Drawn" , (int)gem.drawn ); Stamp( k ); return k; }
            s.Apply( k.full );
            Vector3 stand = s.StandOffset( s.standing.upright );
            k.full.SetVector( "_CrowdStand" , new Vector4( stand.y , stand.z , s.standing.upright * Mathf.Deg2Rad , s.flap.lift ) );
            Stamp( k );
        }
        return k;
    }

    // One picture from above and one from below , side by side.
    void Stamp( Kind k )
    {
        if ( k.stamp == null ) k.stamp = new RenderTexture( 256 , 128 , 16 , RenderTextureFormat.ARGBHalf ) { useMipMap = true , autoGenerateMips = false , filterMode = FilterMode.Trilinear , wrapMode = TextureWrapMode.Clamp , name = k.species.name + " from afar" };
        var m = new Material( k.stones != null ? gemStamp : stampShader );
        if ( k.stones != null ) { m.SetBuffer( _GemPose , k.stones.Poses( 1 ) ); m.SetInt( _GemMany , k.stones.Many( 1 ) ); m.SetColor( "_Ink" , k.gem.lines ); m.SetFloat( "_Squeeze" , k.stones.squeeze ); }
        else k.species.Apply( m );
        var c = new CommandBuffer { name = "Bird stamp" };
        c.SetRenderTarget( k.stamp );
        c.ClearRenderTarget( true , true , Color.clear );
        Mesh mesh = k.Level( Mathf.Min( 1 , k.Levels - 1 ) );
        for ( int side = 0; side < 2; side++ ) {
            c.SetGlobalFloat( "_Side" , side );
            for ( int sub = 0; sub < mesh.subMeshCount; sub++ ) c.DrawMesh( mesh , Matrix4x4.identity , m , sub , 0 );
        }
        c.GenerateMips( k.stamp );
        Graphics.ExecuteCommandBuffer( c );
        c.Release();
        Away( m );
        k.far.SetTexture( "_Stamp" , k.stamp );
    }

    // six strips across: two for each wing on each side of the wrist and one each side of the spine
    static Mesh FarMesh()
    {
        float[] x = { -1.15f , -.5f , -.08f , 0f , .08f , .5f , 1.15f };
        var v = new Vector3[x.Length * 2];
        var t = new int[( x.Length - 1 ) * 6];
        for ( int i = 0; i < x.Length; i++ ) {
            float z0 = Mathf.Abs( x[i] ) > .3f ? -.55f : -1.1f , z1 = Mathf.Abs( x[i] ) > .3f ? .45f : 1.1f;
            v[i * 2] = new Vector3( x[i] , 0f , z0 ); v[i * 2 + 1] = new Vector3( x[i] , 0f , z1 );
            if ( i == x.Length - 1 ) break;
            int a = i * 2 , k = i * 6;
            t[k] = a; t[k + 1] = a + 1; t[k + 2] = a + 2; t[k + 3] = a + 2; t[k + 4] = a + 1; t[k + 5] = a + 3;
        }
        var m = new Mesh { name = "Far bird" , hideFlags = HideFlags.DontSave , vertices = v , triangles = t };
        m.bounds = new Bounds( Vector3.zero , Vector3.one * 3f );
        m.UploadMeshData( true );
        return m;
    }
}
}
