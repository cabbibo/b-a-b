using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// Draws every crystal of every bird: one mesh of 24 points , a few hundred at a time. What is thrown up when they land is crystals too.
public class CrystalBirdDraw
{
    const int MOST = 400;
    static readonly int SHAPE = Shader.PropertyToID( "_GemShape" ) , PAINT = Shader.PropertyToID( "_GemPaint" ) , LINE = Shader.PropertyToID( "_GemLine" );

    class Batch
    {
        public readonly Matrix4x4[] at    = new Matrix4x4[MOST];
        public readonly Vector4[]   shape = new Vector4[MOST] , paint = new Vector4[MOST] , line = new Vector4[MOST];
        public int count;
    }

    readonly List<Batch> near = new List<Batch>() , far = new List<Batch>();        // the near ones have shadows
    int nears , fars;
    Mesh     mesh;
    Material paper;
    readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
    public int drawn;                               // how many crystals the last time

    static readonly int[] SIDES = { 0,2,3 , 1,3,2 , 0,3,4 , 1,4,3 , 0,4,5 , 1,5,4 , 0,5,2 , 1,2,5 };
    static Mesh Make()
    {
        var v = new Vector3[24]; var b = new List<Vector3>( 24 ); var t = new int[24];
        for ( int i = 0; i < 24; i++ ) { v[i] = new Vector3( SIDES[i] , 0f , 0f ); b.Add( new Vector3( i % 3 == 0 ? 1f : 0f , i % 3 == 1 ? 1f : 0f , i % 3 == 2 ? 1f : 0f ) ); t[i] = i; }
        Mesh m = new Mesh { name = "One crystal" , hideFlags = HideFlags.DontSave };
        m.vertices = v;
        m.SetUVs( 0 , b );
        m.SetTriangles( t , 0 );
        m.bounds = new Bounds( new Vector3( 0f , 0f , .5f ) , Vector3.one * 1.6f );
        return m;
    }

    public bool Ready()
    {
        if ( mesh == null ) mesh = Make();
        if ( paper == null ) {
            Shader s = Resources.Load<Shader>( "Shaders/GemBirds/GemBird" );        // from Resources , so builds keep it
            if ( s == null ) return false;
            paper = new Material( s ) { enableInstancing = true , hideFlags = HideFlags.DontSave };
        }
        return true;
    }

    public void Dispose()
    {
        if ( mesh != null )  Object.Destroy( mesh );
        if ( paper != null ) Object.Destroy( paper );
    }

    public void Begin() { for ( int i = 0; i < near.Count; i++ ) near[i].count = 0; for ( int i = 0; i < far.Count; i++ ) far[i].count = 0; nears = fars = 0; drawn = 0; }

    Batch Room( bool close )
    {
        List<Batch> l = close ? near : far;
        int i = close ? nears : fars;
        if ( i < l.Count && l[i].count == MOST ) { i++; if ( close ) nears++; else fars++; }
        if ( i >= l.Count ) l.Add( new Batch() );
        return l[i];
    }

    // o: its root in the world , d and u: which way it points and which way is its top , s: how long it is there
    void Put( bool close , float ox , float oy , float oz , V3 x , V3 u , V3 d , float s , Cut c , Color color , Color ink , float style )
    {
        Batch b = Room( close );
        int i = b.count++;
        Matrix4x4 m = new Matrix4x4();
        m.m00 = (float)x.x * s; m.m01 = (float)u.x * s; m.m02 = (float)d.x * s; m.m03 = ox;
        m.m10 = (float)x.y * s; m.m11 = (float)u.y * s; m.m12 = (float)d.y * s; m.m13 = oy;
        m.m20 = (float)x.z * s; m.m21 = (float)u.z * s; m.m22 = (float)d.z * s; m.m23 = oz;
        m.m33 = 1f;
        b.at[i]    = m;
        b.shape[i] = new Vector4( (float)c.lz , (float)c.lx , (float)c.rz , (float)c.rx );
        b.paint[i] = new Vector4( color.r , color.g , color.b , (float)( c.T / c.L ) );
        b.line[i]  = new Vector4( ink.r , ink.g , ink.b , style );
        drawn++;
    }

    // at: where the middle of its little world is , size: how big that is , back: how much of the last step to take back , so that it moves smoothly at any frame rate. shown: how many crystals , 1 to 4 , the next ones growing in
    public void Bird( CrystalBird b , Vector3 at , float size , double back , float shown , bool close )
    {
        V3     off   = ( b.before - b.p ) * back;
        double lift0 = b.floor;
        CrystalKind k = b.kind;
        Color  ink   = k.so.lines;
        float  style = (int)k.so.drawn;
        for ( int i = 0; i < b.B.Length; i++ ) {
            CrystalBird.Now n = b.B[i]; Cut c = k.stones[i].cut; V3 o = n.o + off;
            Put( close , at.x + (float)( o.x * size ) , (float)( lift0 + o.y * size ) , at.z + (float)( o.z * size ) , Cross( n.u , n.d ) , n.u , n.d , (float)c.L * size , c , k.stones[i].color , ink , style );
        }
        CrystalBird.Hanging h = b.hang;
        if ( h == null || shown <= 1f ) return;
        for ( int i = 0; i < k.gems.Count && i < h.on.Length; i++ ) {
            if ( !h.on[i] ) continue;
            Gem g = k.gems[i];
            float grown = Mathf.Clamp01( shown - ( g.tier - 1 ) );
            if ( grown < .02f ) continue;
            grown = grown * grown * ( 3f - 2f * grown );
            V3 o = h.p[i] + off; M3 m = h.M[i];
            Put( close , at.x + (float)( o.x * size ) , (float)( lift0 + o.y * size ) , at.z + (float)( o.z * size ) , m.x , m.y , m.z , (float)g.cut.L * size * grown , g.cut , g.color , ink , style + .5f );
        }
    }

    // one loose crystal
    static readonly Cut CHIP = new Cut( 1 , .5 , .28 , .5 , .28 , .34 ) , SLIVER = new Cut( 1 , .46 , .07 , .54 , .05 , .06 );
    public void Chip( Vector3 p , Vector3 d , Vector3 u , float s , Color c , Color ink ) { V3 D = Nrm( new V3( d ) ) , U = Square( new V3( u ) , D ); Put( false , p.x , p.y , p.z , Cross( U , D ) , U , D , s , CHIP , c , ink , 0f ); }

    // a ring on the ground or the water: slivers of crystal that run outward and get thinner
    public void Ring( Vector3 p , float r , float left , Color c , Color ink )
    {
        int n = Mathf.Clamp( Mathf.RoundToInt( 7f + r * 7f ) , 8 , 18 );
        float turn = r * .7f , s = 6.2832f * r / n * .74f * Mathf.Lerp( .25f , 1f , left );
        for ( int i = 0; i < n; i++ ) {
            float a = turn + i * 6.2832f / n , a1 = a + s / Mathf.Max( .05f , r ) * .5f;
            V3 d = new V3( Mathf.Cos( a1 ) , 0 , -Mathf.Sin( a1 ) );
            Put( false , p.x + Mathf.Sin( a ) * r , p.y , p.z + Mathf.Cos( a ) * r , Cross( V3.up , d ) , V3.up , d , s , SLIVER , c , ink , 0f );
        }
    }

    public void Draw( int layer )
    {
        for ( int k = 0; k < 2; k++ ) foreach ( Batch b in k == 0 ? near : far ) {
            if ( b.count == 0 ) continue;
            block.SetVectorArray( SHAPE , b.shape );
            block.SetVectorArray( PAINT , b.paint );
            block.SetVectorArray( LINE , b.line );
            Graphics.DrawMeshInstanced( mesh , 0 , paper , b.at , b.count , block , k == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off , true , layer );
        }
    }
}
}
