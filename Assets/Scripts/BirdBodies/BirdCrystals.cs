using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public enum CrystalLook { Off , Light , Heavy }

// Draws birds as crystals instead of their painted bodies. BirdBodyRenderer hands them over one by one.
//
//   BirdCrystals.look = CrystalLook.Heavy;      // everybody , from now on
//
// A species looks like this if there is a BirdCrystalsSO of the same name in Resources/DesignConfigs/BirdBodies/Crystals.
// Heavy birds turn into light ones when they are far away , so a full sky costs about the same either way.
public static class BirdCrystals
{
    public static CrystalLook look = CrystalLook.Off;
    // How big a bird is on screen before it gets all its feathers , and before its long tail streams.
    public static float heavySize = .05f , trailSize = .012f;

    private const int BATCH = 400 , LINKS = 14;
    private const string FOLDER = "DesignConfigs/BirdBodies/Crystals/";

    private class Set           // one species , light or heavy
    {
        public Mesh mesh;
        public Material material;
        public int n;
        public readonly Matrix4x4[] matrix = new Matrix4x4[BATCH];
        public readonly Vector4[] beat = new Vector4[BATCH] , body = new Vector4[BATCH] , stand = new Vector4[BATCH] , more = new Vector4[BATCH] , land = new Vector4[BATCH] , step = new Vector4[BATCH] , odd = new Vector4[BATCH] , feet = new Vector4[BATCH];
    }

    private class Kind
    {
        public BirdSpeciesSO  species;
        public BirdCrystalsSO look;
        public Set light , heavy;
        public int madeOf = -1 , bones = -1;
    }

    private class Rope { public Vector3[] at; public float clock; public int seen; }

    private static readonly Dictionary<BirdSpeciesSO , Kind> _kinds = new Dictionary<BirdSpeciesSO , Kind>();
    private static readonly Dictionary<BirdBody , Rope[]> _ropes = new Dictionary<BirdBody , Rope[]>();
    private static readonly List<BirdBody> _gone = new List<BirdBody>();
    private static BirdCrystalShapesSO _shapes;
    internal static BirdCrystalShapesSO Shapes { get { if ( _shapes == null ) _shapes = Resources.Load<BirdCrystalShapesSO>( FOLDER + "_Shapes" ); return _shapes; } }
    private static MaterialPropertyBlock _block;

    // the strings of crystals behind a quetzal: every one of them its own copy
    private static Material _bit;
    private static readonly Matrix4x4[] _bitAt = new Matrix4x4[1023];
    private static readonly Vector4[]   _bitColour = new Vector4[1023];
    private static int _bits;

    private static readonly int _Beat  = Shader.PropertyToID( "_BirdBeat" )  , _Body = Shader.PropertyToID( "_BirdBody" ) , _Stand = Shader.PropertyToID( "_BirdStand" ) , _More = Shader.PropertyToID( "_BirdMore" ) ,
                                _Land  = Shader.PropertyToID( "_BirdLand" )  , _Step = Shader.PropertyToID( "_BirdStep" ) , _Odd   = Shader.PropertyToID( "_BirdOdd" )   , _Feet = Shader.PropertyToID( "_BirdFeet" ) ,
                                _Colour = Shader.PropertyToID( "_BitColour" );

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    private static void Forget() { _kinds.Clear(); _ropes.Clear(); _shapes = null; _block = null; _bit = null; _bits = 0; look = CrystalLook.Off; }

    // true: drawn as crystals , so nobody else should draw it
    internal static bool Take( BirdBody b , float seen , float dt )
    {
        Kind k = Get( b.species );
        if ( k == null ) return false;
        Set s = look == CrystalLook.Heavy && seen > heavySize ? k.heavy : k.light;
        if ( s.mesh == null ) return false;
        if ( s.n == BATCH ) Send( s );
        int n = s.n++;
        s.matrix[n] = b.matrix; s.beat[n] = b.beat; s.body[n] = b.body; s.stand[n] = b.stand; s.more[n] = b.more; s.land[n] = b.land; s.step[n] = b.step; s.odd[n] = b.odd; s.feet[n] = b.feet;
        if ( k.look.trails.Count > 0 && seen > trailSize ) Trail( b , k.look , dt );
        return true;
    }

    internal static void SendAll()
    {
        foreach ( Kind k in _kinds.Values ) if ( k != null ) { Send( k.light ); Send( k.heavy ); }
        SendBits();
        if ( Time.frameCount % 240 == 0 ) {
            _gone.Clear();
            foreach ( var r in _ropes ) if ( r.Key == null || r.Value.Length == 0 || Time.frameCount - r.Value[0].seen > 240 ) _gone.Add( r.Key );
            foreach ( BirdBody b in _gone ) _ropes.Remove( b );
        }
    }

    private static Kind Get( BirdSpeciesSO s )
    {
        Kind k;
        if ( !_kinds.TryGetValue( s , out k ) ) {
            BirdCrystalsSO l = Resources.Load<BirdCrystalsSO>( FOLDER + s.name );
            Shader shader = Shader.Find( "Birds/BirdCrystal" );
            if ( Shapes != null && l != null && shader != null )
                k = new Kind { species = s , look = l , light = new Set { material = new Material( shader ) { enableInstancing = true } } , heavy = new Set { material = new Material( shader ) { enableInstancing = true } } };
            _kinds[s] = k;                      // remembered even when there is none
        }
        if ( k == null ) return null;
        if ( k.madeOf != k.look.version ) {
            k.madeOf = k.look.version; k.bones = -1;
            Make( k , k.light , k.look.light , false ); Make( k , k.heavy , k.look.heavy , true );
        }
        if ( k.bones != s.version ) { k.bones = s.version; Bones( k , k.light.material ); Bones( k , k.heavy.material ); }
        return k;
    }

    private static void Make( Kind k , Set s , List<CrystalPiece> pieces , bool heavy )
    {
        if ( s.mesh != null ) Object.Destroy( s.mesh );
        s.mesh = null;
        if ( pieces.Count == 0 ) return;
        Vector4 place;
        s.mesh = BirdCrystalMesh.Make( k.species.name + ( heavy ? " heavy crystals" : " light crystals" ) , pieces , _shapes , out place );
        place.w = k.look.glass;
        Material m = s.material;
        m.SetVector( "_Place" , place );
        m.SetFloat( "_Shut" , heavy ? .12f : .38f );            // shut feathers slide under each other
        m.SetFloat( "_SitLower" , heavy ? 0 : k.look.sitLower );
        m.SetFloat( "_Glint" , k.look.glint );
        Color c = k.look.sheen.linear;
        m.SetVector( "_Sheen" , new Vector4( c.r , c.g , c.b , 0 ) );
        m.SetVectorArray( "_Gem" , Read( k.look.gem , k.look.glint ) );
        m.SetVectorArray( "_Quill" , Read( _shapes.feather , 1 ) );
    }

    private static void Bones( Kind k , Material m )
    {
        k.species.Apply( m );
        m.SetVector( "_Flow" , Vector4.zero );                  // these feathers are made for the plain bones
        BirdCrystalsSO l = k.look;
        if ( !l.ownShoulder ) return;
        const float D = Mathf.Deg2Rad;
        Vector4 w = m.GetVector( "_WingL" ); w.w = l.shoulderOut; m.SetVector( "_WingL" , w );
        w = m.GetVector( "_WingOpen" ); w.w = l.shoulderUp; m.SetVector( "_WingOpen" , w );
        w = m.GetVector( "_SitWing" ); m.SetVector( "_SitWing" , new Vector4( l.shutAngle * D , l.shutWrap * D , l.shutClose , w.w ) );
    }

    // your crystal material , as the shader wants it
    internal static Vector4[] Read( Material m , float glint )
    {
        var o = new Vector4[7];
        if ( m == null ) return o;
        o[0] = Four( m , "_BaseColor" , "_NumSteps" );   o[1] = Four( m , "_CenterOrbColor" , "_DeltaStepSize" );
        o[2] = Four( m , "_NoiseColor" , "_StepRefractionMultiplier" ); o[3] = Four( m , "_ReflectionColor" , "_ColorMultiplier" );
        o[4] = new Vector4( F( m , "_CenterOrbImportance" ) , F( m , "_CenterOrbFalloff" ) , F( m , "_CenterOrbFalloffSharpness" ) , F( m , "_IndexOfRefraction" ) );
        o[5] = new Vector4( F( m , "_NoiseSize" ) , F( m , "_NoiseSpeed" ) , F( m , "_NoiseImportance" ) , F( m , "_NoiseSharpness" ) );
        o[6] = new Vector4( F( m , "_ReflectionSharpness" ) , F( m , "_ReflectionMultiplier" ) * glint , F( m , "_Opaqueness" ) , F( m , "_NoiseSubtractor" ) );
        return o;
    }
    private static float F( Material m , string n ) { return m.HasProperty( n ) ? m.GetFloat( n ) : 0; }
    private static Vector4 Four( Material m , string colour , string number ) { Color c = m.HasProperty( colour ) ? m.GetColor( colour ).linear : Color.white; return new Vector4( c.r , c.g , c.b , F( m , number ) ); }

    private static void Send( Set s )
    {
        if ( s.n == 0 ) return;
        if ( _block == null ) _block = new MaterialPropertyBlock();
        _block.Clear();
        _block.SetVectorArray( _Beat  , s.beat );  _block.SetVectorArray( _Body , s.body );
        _block.SetVectorArray( _Stand , s.stand ); _block.SetVectorArray( _More , s.more );
        _block.SetVectorArray( _Land  , s.land );  _block.SetVectorArray( _Step , s.step );
        _block.SetVectorArray( _Odd   , s.odd );   _block.SetVectorArray( _Feet , s.feet );
        Graphics.DrawMeshInstanced( s.mesh , 0 , s.material , s.matrix , s.n , _block , ShadowCastingMode.TwoSided , true , 0 , null , LightProbeUsage.Off );
        s.n = 0;
    }

    // ─── long tails: points on a string that keep their distance , with a crystal between every two ───

    private static void Trail( BirdBody b , BirdCrystalsSO l , float dt )
    {
        float size = b.matrix.GetColumn( 0 ).magnitude , sit = b.body.z;
        Vector3 back = b.DrawnRotation * Vector3.back;
        Rope[] ropes;
        bool fresh = !_ropes.TryGetValue( b , out ropes ) || ropes.Length != l.trails.Count;
        if ( fresh ) {
            ropes = new Rope[l.trails.Count];
            for ( int i = 0; i < ropes.Length; i++ ) ropes[i] = new Rope { at = new Vector3[LINKS] , clock = Random.value * 9 };
            _ropes[b] = ropes;
        }
        float floor = b.On != null && !b.On.narrow && sit > .5f ? b.Stance.y + .03f : -1e9f;
        dt = Mathf.Min( dt , .05f );

        for ( int j = 0; j < ropes.Length; j++ ) {
            Rope r = ropes[j]; CrystalTrail t = l.trails[j]; Vector3[] p = r.at;
            float gap = t.length / ( LINKS - 1 ) * size;
            Vector3 root = b.matrix.MultiplyPoint3x4( t.at ) + Vector3.up * ( b.body.w * .5f * size );
            // new , or it was off screen for a while: straight out behind
            if ( fresh || Time.frameCount - r.seen > 3 || ( p[0] - root ).sqrMagnitude > 100 * size * size ) for ( int n = 0; n < LINKS; n++ ) p[n] = root + back * gap * n;
            r.seen = Time.frameCount; r.clock += dt;
            p[0] = root;
            float fall = ( .9f + 6 * sit ) * dt , wave = ( 1 - sit * .8f ) * size * .55f * dt;
            for ( int n = 1; n < LINKS; n++ ) {
                float u = n / ( LINKS - 1f ) , w = r.clock * 5.2f - n * .72f + j * 2.1f;
                Vector3 q = p[n] , o = p[n - 1];
                q.y -= fall * u * Mathf.Min( 1.6f , size );
                q += new Vector3( Mathf.Sin( w * .71f + 1 ) * 2 , Mathf.Cos( w ) * 2.2f , Mathf.Cos( w * .63f ) * 2 ) * ( wave * u );
                // close to the body it is still part of the tail
                q = Vector3.Lerp( q , o + back * gap , Mathf.Min( 1 , dt * 20 ) * ( 1 - sit * .75f ) * ( 1 - u ) * ( 1 - u ) * ( 1 - u ) );
                Vector3 d = q - o; float m = Mathf.Max( .0001f , d.magnitude );
                q = o + d * ( gap / m );
                if ( q.y < floor ) q.y = floor;
                p[n] = q;
            }
            Color ca = t.colour.linear , cb = t.end.linear;
            for ( int n = 0; n < LINKS - 1; n++ ) {
                float u = ( n + .5f ) / ( LINKS - 1f ) , left = Mathf.Sqrt( 1 - u );
                Bit( ( p[n] + p[n + 1] ) * .5f , p[n + 1] - p[n] , gap * 1.6f * ( .35f + .65f * left ) , t.width * size * 1.15f * left , n * 1.7f + j , Color.Lerp( ca , cb , u ) );
            }
        }
    }

    // one crystal , pointing along the string
    private static void Bit( Vector3 at , Vector3 way , float length , float width , float roll , Color c )
    {
        if ( _bits == _bitAt.Length ) SendBits();
        const float LONG = BirdCrystalShapesSO.TOP - BirdCrystalShapesSO.BOTTOM , MID = ( BirdCrystalShapesSO.TOP + BirdCrystalShapesSO.BOTTOM ) * .5f;
        Vector3 y = -way.normalized , x = Vector3.Cross( y , new Vector3( .13f , 1 , .21f ) ).normalized , z = Vector3.Cross( x , y );
        float s = Mathf.Sin( roll ) , k = Mathf.Cos( roll ) , w = width / BirdCrystalShapesSO.ROUND , l = length / LONG;
        Vector3 x2 = ( x * k + z * s ) * w , z2 = ( z * k - x * s ) * w , y2 = y * l;
        var m = new Matrix4x4( x2 , y2 , z2 , new Vector4( 0 , 0 , 0 , 1 ) );
        Vector3 o = at - y2 * MID;
        m.m03 = o.x; m.m13 = o.y; m.m23 = o.z;
        _bitAt[_bits] = m; _bitColour[_bits++] = new Vector4( c.r , c.g , c.b , 1 );
    }

    private static void SendBits()
    {
        if ( _bits == 0 ) return;
        Mesh mesh = look == CrystalLook.Heavy ? _shapes.yours : _shapes.kite;
        if ( _bit == null ) { Shader s = Shader.Find( "Birds/CrystalBit" ); if ( s != null ) _bit = new Material( s ) { enableInstancing = true }; }
        if ( _bit != null && mesh != null ) {
            if ( _block == null ) _block = new MaterialPropertyBlock();
            _block.Clear();
            _block.SetVectorArray( _Colour , _bitColour );
            Graphics.DrawMeshInstanced( mesh , 0 , _bit , _bitAt , _bits , _block , ShadowCastingMode.Off , true , 0 , null , LightProbeUsage.Off );
        }
        _bits = 0;
    }
}
