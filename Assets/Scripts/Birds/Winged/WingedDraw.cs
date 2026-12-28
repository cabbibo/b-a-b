using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LivingBirds
{
// Draws them all , in one go per kind , and makes the splashes. The bending and the paint are in WingedCore.cginc.
public class WingedDraw
{
    class Batch
    {
        public Mesh        mesh;
        public Matrix4x4[] at   = new Matrix4x4[MOST];
        public Vector4[]   beat = new Vector4[MOST];       // phase , beat , fold left , fold right
        public Vector4[]   body = new Vector4[MOST];       // lift , pose , turn , luck
        public Vector4[][] limb;                           // hand left , hand right , foot left , foot right
        public int count;
    }

    const int MOST = 400;
    readonly Batch[]    batches   = new Batch[20];         // two of each kind , then light and heavy crystals of each
    readonly Material[] materials = new Material[10];
    readonly WingedCrystalsSO[] crystals = new WingedCrystalsSO[5];
    readonly int[] madeOf = { -1 , -1 , -1 , -1 , -1 };
    readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
    static readonly string[] KIND = { "WINGED_BAT" , "WINGED_SWALLOW" , "WINGED_FISH" , "WINGED_MANTA" , "WINGED_BEE" };
    static readonly int BEAT = Shader.PropertyToID( "_WingBeat" ) , BODY = Shader.PropertyToID( "_WingBody" );
    static readonly int[] LIMB = { Shader.PropertyToID( "_WingHandL" ) , Shader.PropertyToID( "_WingHandR" ) , Shader.PropertyToID( "_WingFootL" ) , Shader.PropertyToID( "_WingFootR" ) };

    ParticleSystem drops , rings , foam;

    public static Mesh MeshOf( WingedKind k , bool small )
    {
        WingedShape s = WingedShape.Make( k , small );
        int n = s.count;
        var v = new Vector3[n]; var a = new List<Vector4>( n ); var b = new List<Vector4>( n ); var c = new List<Vector4>( n );
        for ( int i = 0; i < n; i++ ) {
            int o = i * 12;
            v[i] = new Vector3( s.points[o + 4] , s.points[o + 5] , s.points[o + 6] );
            a.Add( new Vector4( s.points[o]     , s.points[o + 1] , s.points[o + 2]  , s.points[o + 3] ) );
            b.Add( new Vector4( s.points[o + 4] , s.points[o + 5] , s.points[o + 6]  , s.points[o + 7] ) );
            c.Add( new Vector4( s.points[o + 8] , s.points[o + 9] , s.points[o + 10] , s.points[o + 11] ) );
        }
        Mesh m = new Mesh();
        m.name = k + ( small ? " ( far )" : "" );
        m.vertices = v;
        m.SetUVs( 0 , a ); m.SetUVs( 1 , b ); m.SetUVs( 2 , c );
        m.SetTriangles( s.tris , 0 );
        m.bounds = new Bounds( Vector3.zero , Vector3.one * 2f );
        return m;
    }

    public void Begin()
    {
        foreach ( Batch b in batches ) if ( b != null ) b.count = 0;
    }

    public void Add( WingedKind k , Winged w , float turn , Vector3 eye )
    {
        float far  = ( w.pos - eye ).magnitude;
        float seen = w.span * w.size / Mathf.Max( .3f , far );
        if ( seen < .0022f ) return;
        int   i = (int)k * 2 + ( seen < ( k == WingedKind.Bee ? .035f : .05f ) ? 1 : 0 );
        if ( BirdCrystals.look != CrystalLook.Off && Crystals( (int)k ) ) i = 10 + (int)k * 2 + ( BirdCrystals.look == CrystalLook.Heavy && ( i & 1 ) == 0 ? 0 : 1 );
        Batch b = batches[i];
        if ( b == null ) { b = batches[i] = new Batch(); b.mesh = MeshOf( k , ( i & 1 ) == 1 ); }
        if ( b.mesh == null ) return;
        if ( b.count >= MOST ) return;
        int   o = b.count++;
        float s = w.span * w.size;
        b.at[o]   = Matrix4x4.TRS( w.pos , Quaternion.LookRotation( w.fwd , w.up ) , new Vector3( s , s , s ) );
        b.beat[o] = new Vector4( w.phase - Mathf.Floor( w.phase ) , w.beat , w.foldL , w.foldR );
        b.body[o] = new Vector4( w.lift , w.pose , turn , w.luck );
        if ( !w.limbs ) return;
        if ( b.limb == null ) { b.limb = new Vector4[4][]; for ( int j = 0; j < 4; j++ ) b.limb[j] = new Vector4[MOST]; }
        b.limb[0][o] = new Vector4( w.handL.x , w.handL.y , w.handL.z , w.handHoldL );
        b.limb[1][o] = new Vector4( w.handR.x , w.handR.y , w.handR.z , w.handHoldR );
        b.limb[2][o] = new Vector4( w.footL.x , w.footL.y , w.footL.z , w.footHoldL );
        b.limb[3][o] = new Vector4( w.footR.x , w.footR.y , w.footR.z , w.footHoldR );
    }

    public void Draw( int layer )
    {
        for ( int i = 0; i < batches.Length; i++ ) {
            Batch b = batches[i];
            if ( b == null || b.count == 0 ) continue;
            block.SetVectorArray( BEAT , b.beat );
            block.SetVectorArray( BODY , b.body );
            if ( b.limb != null ) for ( int j = 0; j < 4; j++ ) block.SetVectorArray( LIMB[j] , b.limb[j] );
            Graphics.DrawMeshInstanced( b.mesh , 0 , MaterialOf( i / 2 ) , b.at , b.count , block , ( i & 1 ) == 1 ? ShadowCastingMode.Off : ShadowCastingMode.On , true , layer );
        }
    }

    // the same animal made of whole crystals , if somebody has written down how. False: painted , then
    bool Crystals( int k )
    {
        if ( madeOf[k] == -2 ) return false;
        if ( madeOf[k] == -1 ) crystals[k] = Resources.Load<WingedCrystalsSO>( "DesignConfigs/BirdBodies/Crystals/Winged/" + (WingedKind)k );
        WingedCrystalsSO c = crystals[k];
        Shader s = Resources.Load<Shader>( "Shaders/Winged/WingedCrystal" );
        if ( c == null || s == null || BirdCrystals.Shapes == null ) { madeOf[k] = -2; return false; }
        if ( madeOf[k] == c.version ) return true;
        madeOf[k] = c.version;
        for ( int i = 0; i < 2; i++ ) {
            Batch b = batches[10 + k * 2 + i] ?? ( batches[10 + k * 2 + i] = new Batch() );
            if ( b.mesh != null ) Object.Destroy( b.mesh );
            b.mesh = c.Make( i == 0 , BirdCrystals.Shapes );
        }
        Material m = materials[5 + k] ?? ( materials[5 + k] = new Material( s ) { enableInstancing = true } );
        m.EnableKeyword( KIND[k] );
        m.SetFloat( "_Solid" , c.solid );
        m.SetVectorArray( "_Gem" , BirdCrystals.Read( c.gem , 1f ) );
        m.SetVectorArray( "_Quill" , BirdCrystals.Read( BirdCrystals.Shapes.feather , 1f ) );
        return true;
    }

    Material MaterialOf( int k )
    {
        if ( materials[k] != null ) return materials[k];
        // from Resources , so builds keep every kind of it
        Material m = new Material( Resources.Load<Shader>( "Shaders/Winged/Winged" ) );
        m.enableInstancing = true;
        m.EnableKeyword( KIND[k] );
        if ( k == 2 || k == 4 ) {
            // fins and bee wings are see-through
            m.SetFloat( "_SrcBlend" , (float)BlendMode.One );
            m.SetFloat( "_DstBlend" , (float)BlendMode.OneMinusSrcAlpha );
        }
        return materials[k] = m;
    }

    // ── Splashes ─────────────────────────────────────────────────────────────────────────────────
    public void Show( WingMark m , Transform under )
    {
        if ( drops == null ) MakeParticles( under );
        if ( WingedSplash.Mine( m.kind ) ) { Water( m ); return; }
        float s = m.size;
        if ( m.kind == Mark.Ring ) { Ring( m.pos , new Vector3( m.vel.x , 0f , m.vel.z ) , s , .9f + s * .5f ); return; }
        if ( m.kind == Mark.Dust ) {
            for ( int i = 0; i < 5; i++ ) Drop( m.pos + Random.insideUnitSphere * .2f , Random.insideUnitSphere * .4f , Random.Range( .04f , .09f ) , 1.4f , new Color( .55f , .45f , .4f , .8f ) );
            return;
        }
        bool slap = m.kind == Mark.Slap;
        Ring( m.pos , Vector3.zero , s * ( slap ? 1.5f : 1.15f ) , 1.2f + s * .35f );
        int   n = Mathf.Min( 160 , Mathf.RoundToInt( ( slap ? 26f : 18f ) * s ) );
        float r = Mathf.Sqrt( s );
        for ( int i = 0; i < n; i++ ) {
            float   e   = Random.value , a = Random.value * 6.283f;
            float   out1 = slap ? ( 2.2f + 3.2f * e ) * r : ( .6f + 1.3f * e ) * r;
            Vector3 d   = new Vector3( Mathf.Sin( a ) , 0f , Mathf.Cos( a ) );
            Vector3 v   = d * out1 + m.vel * Random.Range( .3f , 1f );
            v.y = ( slap ? 2.2f : 2.6f ) * r * Random.Range( .35f , 1.45f ) + Mathf.Max( 0f , m.vel.y ) * .5f;
            Drop( m.pos + d * ( s * .35f * e ) , v , Random.Range( .05f , .14f ) * Mathf.Min( 2.4f , .7f + .45f * s ) , 1.6f , new Color( 1f , 1f , 1f , .9f ) );
        }
    }

    // A big one: a manta coming out or going in. The drops go to the sea's own splash if there is one ( OceanSplash ) and are
    // little streaks if there isn't. The white water is ours either way.
    public OceanSplash ocean;
    readonly WingedSplash splash = new WingedSplash();

    void Water( WingMark m )
    {
        float s     = m.size;
        int   patch = 0;
        bool  its   = m.kind != Mark.Drip && ocean != null && ocean.Begin( m.pos , out patch );
        splash.Make( m , its ? .7f : 1f );
        if ( m.kind == Mark.Slap ) {
            Vector3 along = new Vector3( m.vel.x , 0f , m.vel.z ) * .12f;
            Ring( m.pos , along , s * 1.5f , 2.2f + s * .3f );
            Ring( m.pos , along , s * 1.1f , 5.5f );
        } else if ( m.kind != Mark.Drip ) Ring( m.pos , Vector3.zero , s , 2.5f );
        for ( int i = 0; i < splash.blobs.Count; i++ ) {
            WaterBit b = splash.blobs[i];
            if ( b.soft ) {
                var e = new ParticleSystem.EmitParams { position = b.pos , velocity = b.vel , startSize = b.size * 1.6f , startLifetime = Random.Range( .8f , 1.5f ) , rotation = Random.Range( 0f , 360f ) , startColor = new Color( 1f , 1f , 1f , .55f ) };
                foam.Emit( e , 1 );
            }
            else if ( its ) ocean.Water( b.pos , b.vel , b.size * ( i % 3 == 0 ? 3f : 1f ) , i % 3 == 0 , patch );
            else            Drop( b.pos , b.vel , b.size , 2f , new Color( 1f , 1f , 1f , .85f ) );
        }
    }

    void Drop( Vector3 at , Vector3 v , float size , float life , Color c )
    {
        var e = new ParticleSystem.EmitParams { position = at , velocity = v , startSize = size , startLifetime = life , startColor = c };
        drops.Emit( e , 1 );
    }

    void Ring( Vector3 at , Vector3 v , float size , float life )
    {
        var e = new ParticleSystem.EmitParams { position = at + new Vector3( 0f , .04f , 0f ) , velocity = v , startSize = size * 3.4f , startLifetime = life , startColor = new Color( 1f , 1f , 1f , .55f ) };
        rings.Emit( e , 1 );
    }

    void MakeParticles( Transform under )
    {
        drops = Particles( "Drops" , under , false , false );
        foam  = Particles( "White water" , under , false , true );
        rings = Particles( "Rings" , under , true , false );
    }

    static ParticleSystem Particles( string name , Transform under , bool ring , bool soft )
    {
        var go = new GameObject( name );
        go.transform.SetParent( under , false );
        ParticleSystem p = go.AddComponent<ParticleSystem>();
        p.Stop();
        var main = p.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles    = ring ? 220 : soft ? 700 : 2600;
        main.gravityModifier = ring ? 0f : soft ? .7f : 1f;
        main.playOnAwake     = false;
        var emission = p.emission; emission.enabled = false;
        var shape    = p.shape;    shape.enabled    = false;
        var fade = p.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys( new[] { new GradientColorKey( Color.white , 0f ) , new GradientColorKey( Color.white , 1f ) } , new[] { new GradientAlphaKey( 1f , 0f ) , new GradientAlphaKey( ring ? .4f : 1f , .5f ) , new GradientAlphaKey( 0f , 1f ) } );
        fade.color = g;
        if ( ring || soft ) {
            var grow = p.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve( 1f , new AnimationCurve( new Keyframe( 0f , soft ? .4f : .2f , 0f , 2f ) , new Keyframe( 1f , 1f , .3f , 0f ) ) );
        }
        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ring ? ParticleSystemRenderMode.HorizontalBillboard : soft ? ParticleSystemRenderMode.Billboard : ParticleSystemRenderMode.Stretch;
        if ( !ring && !soft ) { r.velocityScale = .035f; r.lengthScale = 1f; }      // a falling drop is a streak
        r.shadowCastingMode = ShadowCastingMode.Off;
        const int N = 64;
        var t = new Texture2D( N , N , TextureFormat.RGBA32 , true );
        for ( int y = 0; y < N; y++ ) for ( int x = 0; x < N; x++ ) {
            float d = new Vector2( ( x + .5f ) / N * 2f - 1f , ( y + .5f ) / N * 2f - 1f ).magnitude;
            float a = ring ? Mathf.Clamp01( 1f - Mathf.Abs( d - .82f ) / .13f ) : soft ? Mathf.Clamp01( ( Mathf.PerlinNoise( x * .11f , y * .11f ) * .6f + Mathf.PerlinNoise( x * .27f + 9f , y * .27f ) * .4f ) * ( 1.5f - 1.35f * d ) * 2.2f - .55f ) * Mathf.Clamp01( ( 1f - d ) * 4f )
                          : Mathf.Clamp01( ( 1f - d ) * 3f );
            t.SetPixel( x , y , new Color( 1f , 1f , 1f , a ) );
        }
        t.Apply();
        r.material = new Material( Shader.Find( "Sprites/Default" ) ) { mainTexture = t };
        p.Play();
        return p;
    }
}
}
