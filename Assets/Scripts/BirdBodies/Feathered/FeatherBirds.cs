using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Draws birds made of separate feathers , the way your bird is. BirdBodyRenderer hands them over one by one , so they
// fly , land , sit and take off like every other living bird.
//
//   FeatherBirds.on = false;                       // back to their painted bodies
//   FeatherBirds.Burst( body );                    // its feathers fly off , and come back
//   FeatherBirds.Burst( body , true );             // ... and don't: it has been caught
//
// A species looks like this if there is a FeatherBirdSO of the same name in Resources/DesignConfigs/BirdBodies/Feathered.
// Close up a bird has all its feathers , each with a memory of its own. Further off it has a quarter of them , bigger ,
// in the same places and colours , and they only follow the bones.
public static class FeatherBirds
{
    public static bool on = true;
    // How big a bird is on screen before it gets all of them
    public static float nearSize = .07f;
    // ... and how many of one kind can have them at once. The rest wear the light ones.
    private const int NEAR = 48;

    private const string FOLDER = "DesignConfigs/BirdBodies/Feathered/";
    private const int BIRD = 80 , FAR = 512 , BONES = 27;       // Vector4s for one bird ( FeatherBirds.compute ); far birds in one go , at most; bones of one near bird
    private const float COARSE = 2.2f;                          // how much bigger the far ones' feathers are

    private struct Rest { public Vector4 a , b , c; }
    private struct Part { public Vector4 x , y , z , what , more; }

    // one lot of birds , near or far
    private class Lot
    {
        public int feathers , perWing , rows , n , most;
        public ComputeBuffer rest , state , birds , made;
        public Vector4[] now;
        public readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        public void Free() { if ( rest != null ) rest.Release(); if ( state != null ) state.Release(); if ( birds != null ) birds.Release(); if ( made != null ) made.Release(); rest = state = birds = made = null; }
    }

    private class Kind
    {
        public FeatherBirdSO look;
        public int madeOf = -1;
        public Material material;
        public Lot near , far;
        public readonly Stack<int> slots = new Stack<int>();
        public readonly List<Ghost> ghosts = new List<Ghost>();
        public readonly Vector4[] paint = new Vector4[44] , bare = new Vector4[3];
        // beaks , eyes and bones
        public readonly Part[][] parts = new Part[3][];
        public readonly int[] count = new int[3];
        public readonly ComputeBuffer[] partBuffer = new ComputeBuffer[3];
        public readonly MaterialPropertyBlock[] partBlock = new MaterialPropertyBlock[3];
        public Bounds bounds; public bool any;
    }

    // what one bird remembers
    private class One { public Kind kind; public int slot = -1 , seen; public bool fresh , boom; public float crest , speed , since , off , sat , mood , next , alarm; }
    // a caught one , whose feathers are still in the air
    private class Ghost { public Vector4[] was; public int slot; public float since; public Vector3 at; public bool boom; }

    private static readonly Dictionary<BirdSpeciesSO , Kind> _kinds = new Dictionary<BirdSpeciesSO , Kind>();
    private static readonly Dictionary<BirdBody , One> _ones = new Dictionary<BirdBody , One>();
    private static readonly List<BirdBody> _gone = new List<BirdBody>();
    private static readonly FeatherBirdPose.Bone[] _bones = new FeatherBirdPose.Bone[FeatherBirdPose.COUNT];
    private static readonly ComputeBuffer[] _mesh = new ComputeBuffer[4];       // feather , beak , eye , bone: your bird's own , corner by corner
    private static readonly int[] _corners = new int[4];
    private static ComputeShader _place;
    private static bool _broken;

    private static readonly int _Birds = Shader.PropertyToID( "_Birds" ) , _Rest = Shader.PropertyToID( "_Rest" ) , _State = Shader.PropertyToID( "_State" ) , _Out = Shader.PropertyToID( "_Out" ) ,
                                _Feathers = Shader.PropertyToID( "_Feathers" ) , _Corners = Shader.PropertyToID( "_Corners" );

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    private static void Forget() { Free(); on = true; Application.quitting -= Free; Application.quitting += Free; }

    private static void Free()
    {
        foreach ( Kind k in _kinds.Values ) if ( k != null ) {
            if ( k.near != null ) k.near.Free(); if ( k.far != null ) k.far.Free();
            for ( int i = 0; i < 3; i++ ) if ( k.partBuffer[i] != null ) k.partBuffer[i].Release();
            if ( k.material != null ) Object.Destroy( k.material );
        }
        for ( int i = 0; i < 4; i++ ) { if ( _mesh[i] != null ) _mesh[i].Release(); _mesh[i] = null; }
        _kinds.Clear(); _ones.Clear(); _place = null; _broken = false;
    }

    // Its feathers fly off. Caught: they stay in the air after it's gone.
    public static void Burst( BirdBody b , bool caught = false )
    {
        One o;
        if ( b == null || !_ones.TryGetValue( b , out o ) || o.slot < 0 ) return;
        if ( !caught ) { o.boom = true; o.alarm = 1.6f; return; }
        Vector4[] was = new Vector4[BIRD];
        System.Array.Copy( o.kind.near.now , o.kind.near.most * BIRD + o.slot * BIRD , was , 0 , BIRD );
        o.kind.ghosts.Add( new Ghost { was = was , slot = o.slot , since = Time.time , at = b.DrawnPosition , boom = true } );
        _ones.Remove( b );              // the feathers keep its slot until they have come down
    }

    // everybody's at once , to look at
    public static void BurstAll() { foreach ( One o in _ones.Values ) if ( o.slot >= 0 ) { o.boom = true; o.alarm = 1.6f; } }

    // true: drawn with feathers , so nobody else should draw it
    internal static bool Take( BirdBody b , float seen , float dt )
    {
        if ( !on ) return false;
        Kind k = Get( b.species );
        if ( k == null ) return false;
        One o;
        if ( !_ones.TryGetValue( b , out o ) ) _ones[b] = o = new One { kind = k , mood = Random.value * 3 };

        bool near = seen > ( o.slot >= 0 ? nearSize * .85f : nearSize );
        if ( near && o.slot < 0 ) { if ( k.slots.Count > 0 ) { o.slot = k.slots.Pop(); o.fresh = true; } else near = false; }
        if ( !near && o.slot >= 0 ) { k.slots.Push( o.slot ); o.slot = -1; }
        if ( near && Time.frameCount - o.seen > 3 ) o.fresh = true;
        o.seen = Time.frameCount;
        Lot lot = near ? k.near : k.far;
        if ( lot.n == lot.most && ( near || !Grow( lot ) ) ) return false;

        BirdPosture p = b.Posture;
        Crest( o , p , dt );
        FeatherBirdPose.Held h = FeatherBirdPose.Bones( k.look , p , _bones );

        int at = lot.n++ * BIRD;
        Vector4[] v = lot.now;
        for ( int i = 0; i < _bones.Length; i++ ) { v[at++] = _bones[i].p; v[at++] = _bones[i].r; v[at++] = _bones[i].u; v[at++] = _bones[i].f; }
        if ( o.boom ) o.since = Time.time;
        v[at++] = new Vector4( h.foldL , h.foldR , o.crest , h.k );
        v[at++] = new Vector4( Time.time , o.since , 0 , 0 );
        v[at++] = new Vector4( o.fresh ? 1 : 0 , Mathf.Max( 0 , o.slot ) , 0 , 0 );
        v[at++] = new Vector4( o.boom ? 1 : 0 , 0 , .4f , 0 );
        if ( near ) System.Array.Copy( v , at - BIRD , v , lot.most * BIRD + o.slot * BIRD , BIRD );      // kept by slot , for Burst
        o.fresh = o.boom = false;

        Bare( k , h , p , near );
        if ( !k.any ) { k.bounds = new Bounds( p.position , Vector3.one * 2 * p.half ); k.any = true; }
        k.bounds.Encapsulate( new Bounds( p.position , Vector3.one * ( Time.time - o.since < 6 && o.since > 0 ? 30 : p.half * 4 ) ) );
        return true;
    }

    // up as it lands , then down; up again when it's startled , and now and then when something catches its eye
    private static void Crest( One o , BirdPosture p , float dt )
    {
        bool sits = p.sit > .6f && ( p.holdsRight || p.holdsLeft );
        o.sat = sits ? o.sat + dt : 0;
        if ( ( o.mood -= dt ) < 0 ) { o.mood = Random.Range( 1.2f , 2.8f ); o.next = Random.value < .38f ? 1 : Random.value < .3f ? .35f : 0; }
        o.alarm = Mathf.Max( 0 , o.alarm - dt );
        float want = o.alarm > 0 ? 1 : sits ? ( o.sat < 1.5f ? 1 : o.next ) : p.tailSpread > .75f && p.sit < .5f ? .75f : 0;
        for ( float left = Mathf.Min( dt , .1f ); left > 0; left -= .02f ) { float d = Mathf.Min( left , .02f ); o.speed += ( ( want - o.crest ) * 150 - o.speed * 15 ) * d; o.crest += o.speed * d; }
    }

    // ─── beak , eyes , legs , and the bones that only show when the feathers are off ───

    private static void Bare( Kind k , FeatherBirdPose.Held h , BirdPosture p , bool near )
    {
        FeatherBirdSO P = k.look;
        FeatherBirdPose.Bone[] o = _bones;
        Vector3 head = o[FeatherBirdPose.HEAD].p , x = h.head * Vector3.right , y = h.head * Vector3.up , z = h.head * Vector3.forward;
        float s = h.size;
        // the long way of the beak is -x in its file
        Add( k , 0 , z * ( -3.8f * s * P.beak.x ) , y * ( 3.8f * s * P.beak.y ) , x * ( 3.8f * s * P.beak.z ) , head + h.head * P.beakAt * s , 7 , P.beakBend );
        float eye = 1.3f * s * P.eyeSize;
        for ( int i = -1; i < 2; i += 2 ) Add( k , 1 , x * eye , y * eye , z * eye , head + h.head * new Vector3( i * P.eyeAt.x , P.eyeAt.y , P.eyeAt.z ) * s , 8 , 0 );

        float thick = .16f * h.k , arm = thick * .8f * ( 1 - .97f * p.sit );
        if ( near ) {
            Stick( k , o[5].p , o[4].p , thick ); Stick( k , o[4].p , o[3].p , thick ); Stick( k , o[3].p , o[2].p , thick ); Stick( k , o[2].p , o[1].p , thick ); Stick( k , o[1].p , o[0].p , thick );
            for ( int w = 9; w < 17; w += 4 ) { Stick( k , o[2].p , o[w].p , arm ); for ( int i = 0; i < 3; i++ ) Stick( k , o[w + i].p , o[w + i + 1].p , arm ); }
        }
        if ( p.legs <= .05f && p.sit <= .05f ) return;
        Vector3 way = p.rotation * Vector3.forward; way.y = 0; way = way.sqrMagnitude > 1e-6f ? way.normalized : Vector3.forward;
        Leg( k , p.kneeRight , p.ankleRight , p.footRight , p.holdsRight , way , h.k , near );
        Leg( k , p.kneeLeft  , p.ankleLeft  , p.footLeft  , p.holdsLeft  , way , h.k , near );
    }

    private static readonly float[] TOE = { -.5f , 0 , .5f , Mathf.PI } , LONG = { .9f , 1.1f , .9f , .8f };
    private static void Leg( Kind k , Vector3 knee , Vector3 ankle , Vector3 foot , bool holds , Vector3 way , float unit , bool near )
    {
        float t = k.look.legThick * unit , grip = holds ? .7f : 0 , toe = k.look.toes * unit;
        Stick( k , knee , ankle , t * 1.3f ); Stick( k , ankle , foot , t );
        if ( !near ) return;
        Vector3 side = Vector3.Cross( Vector3.up , way );
        for ( int i = 0; i < 4; i++ ) Stick( k , foot , foot + ( way * Mathf.Cos( TOE[i] ) + side * Mathf.Sin( TOE[i] ) ) * ( toe * LONG[i] * ( 1 - .25f * grip ) ) + Vector3.up * ( -toe * LONG[i] * .55f * grip ) , t * .8f );
    }

    // your bird's bone , .234 long along x , .028 by .054
    private static void Stick( Kind k , Vector3 a , Vector3 b , float thick )
    {
        Vector3 d = b - a; float l = Mathf.Max( 1e-6f , d.magnitude );
        Vector3 x = d * ( 1 / l ) , z = Vector3.Cross( x , Mathf.Abs( x.y ) > .9f ? Vector3.forward : Vector3.up ).normalized , y = Vector3.Cross( z , x );
        Add( k , 2 , x * ( l / .234f ) , y * ( thick / .028f ) , z * ( thick / .054f ) , ( a + b ) * .5f , 9 , 0 );
    }

    private static void Add( Kind k , int what , Vector3 x , Vector3 y , Vector3 z , Vector3 at , float group , float bend )
    {
        Part[] l = k.parts[what];
        if ( k.count[what] == l.Length ) return;
        l[k.count[what]++] = new Part { x = new Vector4( x.x , y.x , z.x , at.x ) , y = new Vector4( x.y , y.y , z.y , at.y ) , z = new Vector4( x.z , y.z , z.z , at.z ) , what = new Vector4( group , 0 , 0 , 0 ) , more = new Vector4( bend , 1 , 0 , 0 ) };
    }

    // ─── once a frame , when everybody has been handed over ───

    internal static void SendAll( float dt )
    {
        foreach ( Kind k in _kinds.Values ) {
            if ( k == null ) continue;
            Ghosts( k );
            if ( k.any ) {
                Move( k , k.near , 0 , dt ); Move( k , k.far , 1 , dt );
                Draw( k , k.near ); Draw( k , k.far );
                for ( int i = 0; i < 3; i++ ) {
                    if ( k.count[i] == 0 ) continue;
                    k.partBuffer[i].SetData( k.parts[i] , 0 , 0 , k.count[i] );
                    k.partBlock[i].SetBuffer( _Corners , _mesh[i + 1] ); k.partBlock[i].SetBuffer( _Feathers , k.partBuffer[i] );
                    Graphics.DrawProcedural( k.material , k.bounds , MeshTopology.Triangles , _corners[i + 1] , k.count[i] , null , k.partBlock[i] , ShadowCastingMode.On , true , 0 );
                }
            }
            k.near.n = k.far.n = 0; k.count[0] = k.count[1] = k.count[2] = 0; k.any = false;
        }
        if ( Time.frameCount % 90 != 0 ) return;
        _gone.Clear();
        foreach ( var o in _ones ) if ( o.Key == null || Time.frameCount - o.Value.seen > 90 ) _gone.Add( o.Key );
        foreach ( BirdBody b in _gone ) { One o = _ones[b]; if ( o.slot >= 0 ) o.kind.slots.Push( o.slot ); _ones.Remove( b ); }
    }

    private static void Ghosts( Kind k )
    {
        for ( int i = k.ghosts.Count - 1; i >= 0; i-- ) {
            Ghost g = k.ghosts[i];
            if ( Time.time - g.since > 3 ) { k.slots.Push( g.slot ); k.ghosts.RemoveAt( i ); continue; }
            if ( k.near.n == k.near.most ) continue;
            int at = k.near.n++ * BIRD;
            System.Array.Copy( g.was , 0 , k.near.now , at , BIRD );
            k.near.now[at + 77] = new Vector4( Time.time , g.since , 0 , 0 );
            k.near.now[at + 78] = new Vector4( 0 , g.slot , 0 , 0 );
            k.near.now[at + 79] = new Vector4( g.boom ? 1 : 0 , 1 , .4f , 0 );
            g.boom = false;
            Bounds b = new Bounds( g.at , Vector3.one * 40 );
            if ( k.any ) k.bounds.Encapsulate( b ); else { k.bounds = b; k.any = true; }
        }
    }

    private static void Move( Kind k , Lot l , float far , float dt )
    {
        if ( l.n == 0 ) return;
        FeatherBirdSO P = k.look;
        ComputeShader c = _place;
        l.birds.SetData( l.now , 0 , 0 , l.n * BIRD );
        c.SetInt( "_Count" , l.feathers ); c.SetInt( "_PerWing" , l.perWing ); c.SetInt( "_BodyRows" , l.rows ); c.SetInt( "_Total" , l.feathers * l.n );
        c.SetFloat( "_Far" , far ); c.SetFloat( "_DT" , Mathf.Min( dt , .05f ) );
        c.SetVector( "_Shape0" , new Vector4( P.breadth , 0 , P.crestOpen.x , P.crestOpen.y ) );
        c.SetVector( "_Shape1" , new Vector4( P.crestShut.x , P.crestShut.y , P.bodyLift , 0 ) );
        c.SetVector( "_Fat" , new Vector4( P.neck , P.chest , P.belly , P.rump ) );
        c.SetVector( "_Head" , new Vector4( P.head.x , P.head.y , P.head.z , Mathf.Min( 1 , P.shoulderToNeck / 1.89f ) ) );
        c.SetVector( "_Shut" , new Vector4( P.shut.x , P.shut.y , P.shut.z , P.loose ) );
        c.SetBuffer( 0 , _Birds , l.birds ); c.SetBuffer( 0 , _Rest , l.rest ); c.SetBuffer( 0 , _State , l.state ); c.SetBuffer( 0 , _Out , l.made );
        c.Dispatch( 0 , ( l.feathers * l.n + 63 ) / 64 , 1 , 1 );
    }

    private static void Draw( Kind k , Lot l )
    {
        if ( l.n == 0 ) return;
        l.block.SetBuffer( _Corners , _mesh[0] ); l.block.SetBuffer( _Feathers , l.made );
        Graphics.DrawProcedural( k.material , k.bounds , MeshTopology.Triangles , _corners[0] , l.feathers * l.n , null , l.block , l == k.near ? ShadowCastingMode.On : ShadowCastingMode.Off , true , 0 );
    }

    // ─── making a kind ───

    private static Kind Get( BirdSpeciesSO s )
    {
        Kind k;
        if ( !_kinds.TryGetValue( s , out k ) ) {
            FeatherBirdSO look = Resources.Load<FeatherBirdSO>( FOLDER + s.name );
            if ( look != null && Ready() ) {
                k = new Kind { look = look , material = new Material( Shader.Find( "Birds/FeatherBird" ) ) };
                int[] most = { NEAR + FAR , ( NEAR + FAR ) * 2 , NEAR * BONES + FAR * 4 };
                for ( int i = 0; i < 3; i++ ) { k.parts[i] = new Part[most[i]]; k.partBuffer[i] = new ComputeBuffer( most[i] , 80 ); k.partBlock[i] = new MaterialPropertyBlock(); }
            }
            _kinds[s] = k;                      // remembered even when there is none
        }
        if ( k != null && k.madeOf != k.look.version ) {
            k.madeOf = k.look.version;
            Lot near = Make( k.look , 1 , NEAR , true ) , far = Make( k.look , COARSE , k.far != null ? k.far.most : FAR / 16 , false );
            if ( k.near != null ) { near.n = k.near.n; far.n = k.far.n; System.Array.Copy( k.near.now , near.now , Mathf.Min( k.near.now.Length , near.now.Length ) ); System.Array.Copy( k.far.now , far.now , far.now.Length ); k.near.Free(); k.far.Free(); }
            else for ( int i = NEAR - 1; i >= 0; i-- ) k.slots.Push( i );
            k.near = near; k.far = far;
            foreach ( One o in _ones.Values ) if ( o.kind == k ) o.fresh = true;
            k.look.Read( k.paint , k.bare );
            k.material.SetVectorArray( "_Paint" , k.paint ); k.material.SetVectorArray( "_Bare" , k.bare );
            k.material.mainTexture = k.look.drawing;
            k.material.SetFloat( "_Ink" , k.look.ink ); k.material.SetFloat( "_Bright" , k.look.brightness );
        }
        return k;
    }

    private static bool Ready()
    {
        if ( _place != null ) return true;
        if ( _broken ) return false;
        _broken = true;
        if ( !SystemInfo.supportsComputeShaders ) return false;
        ComputeShader place = Resources.Load<ComputeShader>( "Shaders/FeatherBird/FeatherBirds" );
        TextAsset parts = Resources.Load<TextAsset>( FOLDER + "_Parts" );
        Shader shader = Shader.Find( "Birds/FeatherBird" );
        if ( place == null || parts == null || shader == null || !shader.isSupported ) { Debug.LogWarning( "[FeatherBirds] something is missing , so these birds wear their painted bodies." ); return false; }
        // four little meshes in a row: how many corners , then place , normal and paper for each
        byte[] d = parts.bytes;
        for ( int i = 0 , at = 0; i < 4; i++ ) {
            _corners[i] = System.BitConverter.ToInt32( d , at ); at += 4;
            var f = new float[_corners[i] * 8];
            System.Buffer.BlockCopy( d , at , f , 0 , f.Length * 4 ); at += f.Length * 4;
            _mesh[i] = new ComputeBuffer( _corners[i] , 32 ); _mesh[i].SetData( f );
        }
        _place = place; _broken = false;
        return true;
    }

    // room for twice as many far ones. They remember nothing , so there is nothing to carry over but this frame's birds
    private static bool Grow( Lot l )
    {
        if ( l.most >= FAR ) return false;
        l.most *= 2;
        System.Array.Resize( ref l.now , l.most * BIRD );
        l.birds.Release(); l.made.Release();
        l.birds = new ComputeBuffer( l.most * BIRD , 16 );
        l.made  = new ComputeBuffer( l.feathers * l.most , 80 );
        return true;
    }

    private static Lot Make( FeatherBirdSO P , float coarse , int most , bool remembers )
    {
        var r = new List<Rest>(); int perWing , rows;
        Feathers( P , coarse , r , out perWing , out rows );
        var l = new Lot { feathers = r.Count , perWing = perWing , rows = rows , most = most , now = new Vector4[most * BIRD * ( remembers ? 2 : 1 )] };
        l.rest  = new ComputeBuffer( l.feathers , 48 ); l.rest.SetData( r.ToArray() );
        l.state = new ComputeBuffer( remembers ? l.feathers * most : 1 , 80 );
        l.birds = new ComputeBuffer( most * BIRD , 16 );
        l.made  = new ComputeBuffer( l.feathers * most , 80 );
        return l;
    }

    // everything that only depends on which feather it is: FullBird's numbers , and hash() as the shader has it
    private static float Hash( float n ) { float s = Mathf.Sin( n ) * 43758.5453f; return s - Mathf.Floor( s ); }
    private static float Along( float at , Vector4 v )
    {
        float x = Mathf.Clamp01( at ) * 3; int u = (int)Mathf.Floor( x ) , d = (int)Mathf.Ceil( x ); if ( u == d ) return v[u];
        float t = x - u , s = 1 - t , a = v[u] , b = v[d] , before = u > 0 ? .5f * ( b - v[u - 1] ) : 0 , after = u == 0 || d < 3 ? .5f * ( v[d + 1] - a ) : 0;
        return s * s * s * a + 3 * s * s * t * ( a + before / 3 ) + 3 * s * t * t * ( b - after / 3 ) + t * t * t * b;
    }

    private static void Feathers( FeatherBirdSO P , float g , List<Rest> o , out int perWing , out int rows )
    {
        float w = Mathf.Pow( g , .9f ) , few = Mathf.Pow( g , .6f ) , wide = Mathf.Pow( g , .75f );
        int long_ = Few( P.primaries , few , 6 ) , covert = Few( P.coverts , few , 6 ) , along = Few( P.lesser.x , w , 4 ) , across = Few( P.lesser.y , w , 4 ) , round = Few( P.body.y , w , 8 );
        rows = Few( P.body.x , w , 8 );
        int crest = g > 1 ? P.crest / 2 : P.crest;
        perWing = long_ + covert + along * across;
        for ( int side = 0; side < 2; side++ ) for ( int i = 0; i < perWing; i++ ) {
            float t , c = 0 , size , length = 1 , width , group;
            if ( i < long_ ) { group = 0; t = i / (float)long_; size = Middle( t , P.primarySize ); length = Along( t , P.outline ); width = P.widths.x * wide; }
            else if ( i < long_ + covert ) { group = 1; t = ( i - long_ ) / (float)covert; size = Middle( t , P.covertSize ) * Mathf.Pow( g , .25f ); length = Along( t , P.covertOutline ); width = P.widths.y * wide; }
            else {
                int b = i - long_ - covert; float a = b % along / (float)along; c = b / along / (float)across;
                a = ( a + c * .5f ) % 1; t = a * .95f + .025f; c = c * .5f + .025f; group = 2;
                size = Middle( t , P.lesserSize ) * g; width = P.widths.z;
            }
            Put( o , P , i , group , t , c , size , length , width , 0 , true );
        }
        for ( int i = 0; i < rows * round; i++ ) {
            int line = i / rows , row = i % rows; float t = row / (float)rows , a = ( line / (float)round + row * .001f ) % 1;
            Put( o , P , i , 4 , t , a , Middle( t , P.bodySize ) * g , P.bodyLength , P.widths.w , row , true );
        }
        for ( int i = 0; i < P.tail; i++ ) { float t = i / (float)Mathf.Max( 1 , P.tail - 1 ); Put( o , P , i , 5 , t , 0 , Middle( t , P.tailSize ) * Mathf.Lerp( 1 , P.tailEdge , Mathf.Pow( Mathf.Abs( t * 2 - 1 ) , P.tailCurve ) ) , 1 , P.tailWidth , 0 , false ); }
        for ( int i = 0; i < crest; i++ ) {
            float t = i / 2 / (float)Mathf.Max( 1 , Mathf.CeilToInt( crest * .5f ) - 1 );
            Put( o , P , i , 6 , t , i % 2 == 1 ? 1 : -1 , P.crestLength * ( .62f + .38f * Mathf.Sin( Mathf.PI * Mathf.Min( 1 , t * 1.25f + .08f ) ) ) , 1 , P.crestWidth * ( g > 1 ? 1.8f : 1 ) , 0 , false );
        }
    }
    private static int   Few( int n , float by , int least ) { return Mathf.Max( Mathf.Min( n , least ) , Mathf.RoundToInt( n / by ) ); }
    private static float Middle( float t , Vector2 size ) { return ( .5f - Mathf.Abs( t - .5f ) ) * size.y + size.x; }

    private static void Put( List<Rest> o , FeatherBirdSO P , int i , float group , float t , float c , float size , float length , float width , float row , bool uneven )
    {
        float sideways = 0 , up = 0;
        if ( uneven ) { size += P.uneven.x * ( Hash( i * 50 ) - .5f ); sideways = P.uneven.y * ( Hash( i * 10 ) - .5f ); up = P.uneven.z * ( Hash( i * 30 ) - .5f ) - .02f; }
        o.Add( new Rest { a = new Vector4( group , t , c , o.Count * 7919 % 1009 ) , b = new Vector4( size , length , width , sideways ) , c = new Vector4( up , row , 0 , 0 ) } );
    }
}
