using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// Draws every crystal of every bird , a few hundred at a time: one mesh of 24 points for the feathers , and one for each way a stone can be cut.
// The trees they sit in are drawn here too , and what is thrown up when they land.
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

    const int PLAIN = 14;                           // 0: feathers. Then the cuts
    static readonly int KINDS = PLAIN + CrystalShapes.COUNT;                // and then the finer ones ( CrystalShapes )
    CrystalShape look; int nth;                     // of the bird that is being drawn , and which of its stones this is
    bool Finer( bool close ) { return look != CrystalShape.LowPoly && ( close || into != null ); }
    // the mesh that is most like it , of those in Corners
    public static int Plainly( int mesh ) { return mesh < PLAIN ? mesh : 1 + (int)CrystalShapes.Like( mesh - PLAIN ); }

    readonly List<Batch>[] near = new List<Batch>[KINDS] , far = new List<Batch>[KINDS];        // the near ones have shadows
    readonly int[] nears = new int[KINDS] , fars = new int[KINDS];
    readonly Mesh[] meshes = new Mesh[KINDS];
    readonly List<Piece> pieces = new List<Piece>( 256 );
    Material paper;
    readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
    public int drawn;                               // how many crystals the last time

    static readonly int[] SIDES = { 0,2,3 , 1,3,2 , 0,3,4 , 1,4,3 , 0,4,5 , 1,5,4 , 0,5,2 , 1,2,5 };
    public const int CORNERS = 144;                 // the most any of them has: a petal
    // every mesh there is , one after the other , for whoever draws them without one ( ShardTrail ). where it is and which corner of its side , 6 floats each
    public static float[] Corners( out int kinds )
    {
        kinds = PLAIN; var to = new float[PLAIN * CORNERS * 6]; var at = new List<Vector3>(); var where = new List<Vector3>();
        for ( int k = 0; k < PLAIN; k++ ) {
            at.Clear(); where.Clear();
            if ( k == 0 ) for ( int i = 0; i < 24; i++ ) { at.Add( new Vector3( SIDES[i] , 0f , 0f ) ); where.Add( new Vector3( i % 3 == 0 ? 1f : 0f , i % 3 == 1 ? 1f : 0f , i % 3 == 2 ? 1f : 0f ) ); }
            else CrystalCuts.Sides( (Cutting)( k - 1 ) , at , where );
            if ( at.Count > CORNERS ) Debug.LogError( "[Crystal birds] " + (Cutting)( k - 1 ) + " has " + at.Count + " corners , more than fit." );
            for ( int i = 0; i < CORNERS && i < at.Count; i++ ) { int j = ( k * CORNERS + i ) * 6; to[j] = at[i].x; to[j + 1] = at[i].y; to[j + 2] = at[i].z; to[j + 3] = where[i].x; to[j + 4] = where[i].y; to[j + 5] = where[i].z; }
        }
        return to;
    }

    static Mesh Make()
    {
        var v = new Vector3[24]; var b = new List<Vector3>( 24 ); var t = new int[24];
        for ( int i = 0; i < 24; i++ ) { v[i] = new Vector3( SIDES[i] , 0f , 0f ); b.Add( new Vector3( i % 3 == 0 ? 1f : 0f , i % 3 == 1 ? 1f : 0f , i % 3 == 2 ? 1f : 0f ) ); t[i] = i; }
        Mesh m = new Mesh { name = "One crystal" , hideFlags = HideFlags.DontSave };
        m.vertices = v;
        m.SetUVs( 0 , b );
        m.SetUVs( 1 , new List<Vector2>( new Vector2[24] ) );       // 0: the corners come with each one
        m.SetTriangles( t , 0 );
        m.bounds = new Bounds( new Vector3( 0f , 0f , .5f ) , Vector3.one * 1.6f );
        return m;
    }

    public CrystalBirdDraw() { for ( int i = 0; i < KINDS; i++ ) { near[i] = new List<Batch>(); far[i] = new List<Batch>(); } }

    public bool Ready()
    {
        for ( int i = 0; i < KINDS; i++ ) if ( meshes[i] == null ) meshes[i] = i == 0 ? Make() : i < PLAIN ? CrystalCuts.Make( (Cutting)( i - 1 ) ) : CrystalShapes.Make( i - PLAIN );
        if ( paper == null ) {
            Shader s = Resources.Load<Shader>( "Shaders/GemBirds/GemBird" );        // from Resources , so builds keep it
            if ( s == null ) return false;
            paper = new Material( s ) { enableInstancing = true , hideFlags = HideFlags.DontSave };
        }
        return true;
    }

    public void Dispose()
    {
        for ( int i = 0; i < PLAIN; i++ ) if ( meshes[i] != null ) Gone( meshes[i] );         // the others are everybody's
        if ( paper != null ) Gone( paper );
    }
    static void Gone( Object o ) { if ( Application.isPlaying ) Object.Destroy( o ); else Object.DestroyImmediate( o ); }

    public void Begin() { for ( int k = 0; k < KINDS; k++ ) { foreach ( Batch b in near[k] ) b.count = 0; foreach ( Batch b in far[k] ) b.count = 0; nears[k] = fars[k] = 0; } drawn = 0; }

    Batch Room( bool close , int k )
    {
        List<Batch> l = ( close ? near : far )[k];
        int i = ( close ? nears : fars )[k];
        if ( i < l.Count && l[i].count == MOST ) { i++; ( close ? nears : fars )[k]++; }
        if ( i >= l.Count ) l.Add( new Batch() );
        return l[i];
    }

    // One crystal by itself , after its bird came apart ( CrystalBurst )
    public struct Loose { public Matrix4x4 at; public Vector4 shape , paint , line; public int mesh; }
    public List<Loose> into;                        // while there is a list here , whatever is drawn goes in there and not on the screen
    public void Put( ref Loose l , Matrix4x4 at ) { Batch b = Room( true , l.mesh ); int i = b.count++; b.at[i] = at; b.shape[i] = l.shape; b.paint[i] = l.paint; b.line[i] = l.line; drawn++; }

    // o: its root in the world , d and u: which way it points and which way is its top , s: how long it is there
    void Put( bool close , float ox , float oy , float oz , V3 x , V3 u , V3 d , float s , Cut c , Color color , Color ink , float style )
    {
        if ( Finer( close ) ) { Fine( close , ox , oy , oz , x , u , d , s , c , color , ink , style ); return; }
        Matrix4x4 m = new Matrix4x4();
        m.m00 = (float)x.x * s; m.m01 = (float)u.x * s; m.m02 = (float)d.x * s; m.m03 = ox;
        m.m10 = (float)x.y * s; m.m11 = (float)u.y * s; m.m12 = (float)d.y * s; m.m13 = oy;
        m.m20 = (float)x.z * s; m.m21 = (float)u.z * s; m.m22 = (float)d.z * s; m.m23 = oz;
        m.m33 = 1f;
        Vector4 shape = new Vector4( (float)c.lz , (float)c.lx , (float)c.rz , (float)c.rx );
        Vector4 paint = new Vector4( color.r , color.g , color.b , (float)( c.T / c.L ) ) , line = new Vector4( ink.r , ink.g , ink.b , style );
        if ( into != null ) { into.Add( new Loose { at = m , shape = shape , paint = paint , line = line , mesh = 0 } ); return; }
        Batch b = Room( close , 0 ); int i = b.count++;
        b.at[i] = m; b.shape[i] = shape; b.paint[i] = paint; b.line[i] = line;
        drawn++;
    }

    // the same feather , finer: the corners it has on the left and on the right lie where they did , and it is as thick
    void Fine( bool close , float ox , float oy , float oz , V3 x , V3 u , V3 d , float s , Cut c , Color color , Color ink , float style )
    {
        V3 a = Add( x * ( c.lx + c.rx ) , d , c.rz - c.lz ) * s , h = u * ( c.T / c.L * .5 * s ) , l = d * s; double up = .12 * c.T / c.L * s;
        Matrix4x4 m = new Matrix4x4();
        m.m00 = (float)a.x; m.m01 = (float)h.x; m.m02 = (float)l.x; m.m03 = ox + (float)( u.x * up );
        m.m10 = (float)a.y; m.m11 = (float)h.y; m.m12 = (float)l.y; m.m13 = oy + (float)( u.y * up );
        m.m20 = (float)a.z; m.m21 = (float)h.z; m.m22 = (float)l.z; m.m23 = oz + (float)( u.z * up );
        m.m33 = 1f;
        Fill( close , PLAIN + CrystalShapes.Feather( look , (float)( c.lz + c.rz ) * .5f , nth ) , m , new Vector4( color.r , color.g , color.b , 0f ) , new Vector4( ink.r , ink.g , ink.b , style ) );
    }
    void Fill( bool close , int mesh , Matrix4x4 m , Vector4 paint , Vector4 line )
    {
        if ( into != null ) { into.Add( new Loose { at = m , paint = paint , line = line , mesh = mesh } ); return; }
        Batch b = Room( close , mesh ); int i = b.count++;
        b.at[i] = m; b.paint[i] = paint; b.line[i] = line;
        drawn++;
    }

    // one of any cut. size: how big its little world is
    void Put( bool close , float ox , float oy , float oz , ref Piece s , float size , Color ink , float style )
    {
        if ( s.L <= 0 ) return;
        V3 x = Nrm( Cross( s.u , s.d ) ) , u = Cross( s.d , x ); double w = s.W * size , h = s.H * size , l = s.L * size;
        Matrix4x4 m = new Matrix4x4();
        m.m00 = (float)( x.x * w ); m.m01 = (float)( u.x * h ); m.m02 = (float)( s.d.x * l ); m.m03 = ox;
        m.m10 = (float)( x.y * w ); m.m11 = (float)( u.y * h ); m.m12 = (float)( s.d.y * l ); m.m13 = oy;
        m.m20 = (float)( x.z * w ); m.m21 = (float)( u.z * h ); m.m22 = (float)( s.d.z * l ); m.m23 = oz;
        m.m33 = 1f;
        Vector4 paint = new Vector4( s.c.r , s.c.g , s.c.b , 0f ) , line = new Vector4( ink.r , ink.g , ink.b , style + ( s.fine ? .5f : 0f ) );
        Fill( close , Finer( close ) ? PLAIN + CrystalShapes.Of( look , s.cut , nth ) : 1 + (int)s.cut , m , paint , line );
    }

    // one crystal that belongs to nobody. big: how wide , how high and how long , way: along it , turn: round that
    public void Stone( bool close , Vector3 at , Vector3 way , float turn , Vector3 big , Cutting cut , CrystalShape cutLike , int which , Color c , Color ink )
    {
        Matrix4x4 m = Matrix4x4.TRS( at , Quaternion.AngleAxis( turn * Mathf.Rad2Deg , way ) * Quaternion.LookRotation( way , Mathf.Abs( way.y ) > .99f ? Vector3.forward : Vector3.up ) , big );
        Fill( close , cutLike == CrystalShape.LowPoly ? 1 + (int)cut : PLAIN + CrystalShapes.Of( cutLike , cut , which ) , m , new Vector4( c.r , c.g , c.b , 0f ) , new Vector4( ink.r , ink.g , ink.b , 0f ) );
    }

    // floor: how high the ground of its birds is there
    public void Tree( CrystalTree t , Vector3 at , float size , Color ink , float style , bool close )
    {
        foreach ( CrystalTree.Limb x in t.limbs ) { Piece s = x.s; Put( close , at.x + (float)( s.p.x * size ) , (float)( t.floor + s.p.y * size ) , at.z + (float)( s.p.z * size ) , ref s , size , ink , style ); }
    }

    // one that is only just there is small about its own middle
    static V3 Small( V3 o , V3 p , float g ) { return g >= 1f ? o : Add( p , o - p , g ); }

    // at: where the middle of its little world is , size: how big that is , back: how much of the last step to take back , so that it moves smoothly at any frame rate. shown: how many crystals , 1 to 4 , the next ones growing in
    public void Bird( CrystalBird b , Vector3 at , float size , double back , float shown , bool close )
    {
        look = b.kind.so.shape; Stones( b , at , size , back , shown , close ); look = CrystalShape.LowPoly;
    }
    void Stones( CrystalBird b , Vector3 at , float size , double back , float shown , bool close )
    {
        float g = (float)b.grown; if ( g <= .01f ) return;
        V3     off   = ( b.before - b.p ) * back;
        double lift0 = b.floor + ( b.floorWas - b.floor ) * back + b.aloft + b.swell;
        CrystalKind k = b.kind;
        Color  ink   = k.so.lines;
        float  style = (int)k.so.drawn;
        for ( int i = 0; i < b.B.Length; i++ ) {
            nth = i; CrystalBird.Now n = b.B[i]; Cut c = k.stones[i].cut; V3 o = Small( n.o , b.p , g ) + off;
            Put( close , at.x + (float)( o.x * size ) , (float)( lift0 + o.y * size ) , at.z + (float)( o.z * size ) , Cross( n.u , n.d ) , n.u , n.d , (float)c.L * size * g , c , k.stones[i].color , ink , style );
        }
        if ( k.figure != null ) {
            pieces.Clear(); b.Pieces( pieces , shown );
            for ( int i = 0; i < pieces.Count; i++ ) { Piece s = pieces[i]; nth = s.nth; V3 o = Small( s.p , b.p , g ) + off; Put( close , at.x + (float)( o.x * size ) , (float)( lift0 + o.y * size ) , at.z + (float)( o.z * size ) , ref s , size * g , ink , style ); }
            return;
        }
        CrystalBird.Hanging h = b.hang;
        if ( h == null || shown <= 1f ) return;
        for ( int i = 0; i < k.gems.Count && i < h.on.Length; i++ ) {
            if ( !h.on[i] ) continue;
            Gem gem = k.gems[i]; nth = i;
            float grown = Mathf.Clamp01( shown - ( gem.tier - 1 ) );
            if ( grown < .02f ) continue;
            grown = grown * grown * ( 3f - 2f * grown );
            V3 o = Small( h.p[i] , b.p , g ) + off; M3 m = h.M[i];
            Put( close , at.x + (float)( o.x * size ) , (float)( lift0 + o.y * size ) , at.z + (float)( o.z * size ) , m.x , m.y , m.z , (float)gem.cut.L * size * grown * g , gem.cut , gem.color , ink , style + .5f );
        }
    }

    // one loose crystal
    static readonly Cut CHIP = new Cut( 1 , .5 , .28 , .5 , .28 , .34 ) , SLIVER = new Cut( 1 , .46 , .07 , .54 , .05 , .06 );
    public void Chip( Vector3 p , Vector3 d , Vector3 u , float s , Color c , Color ink ) { V3 D = Nrm( new V3( d ) ) , U = Square( new V3( u ) , D ); Put( false , p.x , p.y , p.z , Cross( U , D ) , U , D , s , CHIP , c , ink , 0f ); }

    // one of any cut you made yourself , s times as long as that
    public void Shard( bool close , Vector3 p , Vector3 d , Vector3 u , float s , Cut cut , Color c , Color ink ) { V3 D = Nrm( new V3( d ) ) , U = Square( new V3( u ) , D ); Put( close , p.x , p.y , p.z , Cross( U , D ) , U , D , s , cut , c , ink , 0f ); }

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

    // only: just for that camera. Nothing: for all of them
    public void Draw( int layer , Camera only = null )
    {
        for ( int j = 0; j < KINDS; j++ ) for ( int k = 0; k < 2; k++ ) foreach ( Batch b in ( k == 0 ? near : far )[j] ) {
            if ( b.count == 0 ) continue;
            block.SetVectorArray( SHAPE , b.shape );
            block.SetVectorArray( PAINT , b.paint );
            block.SetVectorArray( LINE , b.line );
            Graphics.DrawMeshInstanced( meshes[j] , 0 , paper , b.at , b.count , block , k == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off , true , layer , only );
        }
    }
}
}
