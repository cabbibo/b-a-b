using System.Collections.Generic;
using System.Linq;
using LivingBirds;
using UnityEngine;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// A crystal bird for the big painted flocks , where there are thousands and none of them can be thought about one by one.
// One of its kind flies for a moment where nobody sees it , and where each of its crystals was is written down: 24 times through one beat , once gliding , once sitting.
// The graphics card has all of them do that , each at its own point in the beat ( GemCrowd.shader ). So they beat the way that kind beats , and every crystal stays one solid stone.
public class CrystalCrowdShape
{
    public const int BEAT = 24 , GLIDE = 24 , SIT = 25 , FRAMES = 26;

    public readonly CrystalBirdSO so; public readonly int version;
    public readonly Mesh[] levels = new Mesh[3];            // the one you're next to , the bird itself , and the few biggest of its crystals , cut as simply as can be
    public readonly float squeeze = 1f;                     // from afar it has to fit a square picture: a long tail is that much shorter there
    readonly ComputeBuffer[] poses = new ComputeBuffer[2]; readonly int[] many = new int[2];
    public ComputeBuffer Poses( int level ) { return poses[level == 0 ? 0 : 1]; }
    public int Many( int level ) { return many[level == 0 ? 0 : 1]; }

    struct Put { public V3 o , d , u; }                     // from the middle of the bird , in half wingspans
    class Bit { public Cut cut; public Piece piece; public Color color; public bool fine; public double Big { get { return cut != null ? cut.L * ( cut.lx + cut.rx ) * cut.L : piece.L * piece.W; } } }

    public CrystalCrowdShape( CrystalBirdSO q )
    {
        so = q; version = q.changed;
        for ( int i = 0; i < 2; i++ ) {
            List<Bit> bits; Put[][] at = Fly( q , 2 - i , out bits ); int n = many[i] = bits.Count;
            var data = new Vector4[FRAMES * n * 3];
            for ( int f = 0; f < FRAMES; f++ ) for ( int j = 0; j < n; j++ ) { Put p = at[f][j]; int k = ( f * n + j ) * 3; data[k] = p.o.ToUnity; data[k + 1] = p.d.ToUnity; data[k + 2] = p.u.ToUnity; }
            if ( i == 1 ) { double far = 1.12; for ( int j = 0; j < n; j++ ) { Put p = at[GLIDE][j]; far = Max( far , Max( Abs( p.o.z ) , Abs( p.o.z + p.d.z * ( bits[j].cut != null ? bits[j].cut.L : bits[j].piece.L ) / Max( .4 , q.halfWide ) ) ) ); } squeeze = (float)( 1.12 / far ); }
            poses[i] = new ComputeBuffer( data.Length , 16 ); poses[i].SetData( data );
            levels[i] = Make( q , bits , Enumerable.Range( 0 , n ) , false );
            if ( i == 1 ) levels[2] = Make( q , bits , Enumerable.Range( 0 , n ).OrderByDescending( j => bits[j].Big ).Take( 14 ) , true );
        }
    }
    public void Destroy() { foreach ( ComputeBuffer b in poses ) if ( b != null ) b.Release(); foreach ( Mesh m in levels ) if ( m != null ) CrowdDrawer.Away( m ); }

    static Put[][] Fly( CrystalBirdSO q , int level , out List<Bit> bits )
    {
        CrystalBird b = CrystalBird.Lent( q , new CrystalFlock( 1 ) , 7 ); b.level = level;
        var a = new CrystalBird.Pose { at = new V3( 0 , 1000 , 0 ) , turned = M3.one , beat = 1 };
        double s = 1 / Max( .4 , q.halfWide ) , go = Max( 3 , q.flight.speed * .7 ); int ticks = (int)Max( 8 , Round( 60 / Max( .4 , q.beat.perSecond ) ) ) , warm = 60 / ticks + 3;
        var at = new Put[FRAMES][]; bits = new List<Bit>(); int n = 0;
        // through the beat a few times , and the last time counts
        var last = new List<Put[]>();
        for ( int i = 0; i <= warm * ticks; i++ ) { a.at.z += go * H; a.phase = (double)i / ticks; b.Follows( a ); if ( i < ( warm - 1 ) * ticks ) continue; if ( n == 0 ) { Read( b , level , s , bits ); n = bits.Count; } last.Add( Read( b , level , s , null , n ) ); }
        for ( int f = 0; f < BEAT; f++ ) { double t = (double)f / BEAT * ticks; int i = (int)Floor( t ); at[f] = Between( last[i] , last[i + 1] , t - i ); }
        a.beat = 0; for ( int i = 0; i < 90; i++ ) { a.at.z += go * H; b.Follows( a ); } at[GLIDE] = Read( b , level , s , null , n );
        // and one that never went anywhere sits , where there is ground
        b = CrystalBird.Lent( q , new CrystalFlock( 1 ) , 7 , q.ground.height ); b.level = level; a.at = new V3( 0 , q.ground.height , 0 );
        a.rests = a.shutL = a.shutR = 1; for ( int i = 0; i < 260; i++ ) b.Follows( a ); at[SIT] = Read( b , level , s , null , n );
        // sitting , it stands on the ground
        double low = 9; for ( int j = 0; j < n; j++ ) { Put p = at[SIT][j]; double L = ( bits[j].cut != null ? bits[j].cut.L : bits[j].piece.L ) * s; low = Min( low , Min( p.o.y , p.o.y + p.d.y * L ) ); }
        for ( int j = 0; j < n; j++ ) at[SIT][j].o.y += .02 - low;
        return at;
    }
    static Put[] Between( Put[] a , Put[] b , double k ) { var o = new Put[a.Length]; for ( int i = 0; i < o.Length; i++ ) { V3 d = Nrm( Mix( a[i].d , b[i].d , k ) ); o[i] = new Put { o = Mix( a[i].o , b[i].o , k ) , d = d , u = Square( Mix( a[i].u , b[i].u , k ) , d ) }; } return o; }

    // where they all are now. bits: and what they are
    static Put[] Read( CrystalBird b , int level , double s , List<Bit> bits , int n = 0 )
    {
        var l = new List<Put>(); CrystalKind k = b.kind; V3 p = b.p;
        for ( int i = 0; i < b.B.Length; i++ ) { CrystalBird.Now w = b.B[i]; l.Add( new Put { o = ( w.o - p ) * s , d = w.d , u = w.u } ); if ( bits != null ) bits.Add( new Bit { cut = k.stones[i].cut , color = k.stones[i].color } ); }
        if ( k.figure != null ) { var all = new List<Piece>(); b.Pieces( all , level ); foreach ( Piece x in all ) { l.Add( new Put { o = ( x.p - p ) * s , d = x.d , u = Square( x.u , x.d ) } ); if ( bits != null ) bits.Add( new Bit { piece = x , color = x.c , fine = x.fine } ); } }
        else if ( level > 1 && b.hang != null ) for ( int i = 0; i < k.gems.Count; i++ ) if ( k.gems[i].tier <= level ) { l.Add( new Put { o = ( b.hang.p[i] - p ) * s , d = b.hang.M[i].z , u = b.hang.M[i].y } ); if ( bits != null ) bits.Add( new Bit { cut = k.gems[i].cut , color = k.gems[i].color , fine = true } ); }
        if ( n > 0 ) { while ( l.Count > n ) l.RemoveAt( l.Count - 1 ); while ( l.Count < n ) l.Add( l[l.Count - 1] ); }
        return l.ToArray();
    }

    static readonly int[] SIDES = { 0,2,3 , 1,3,2 , 0,3,4 , 1,4,3 , 0,4,5 , 1,5,4 , 0,5,2 , 1,2,5 };
    static Mesh Make( CrystalBirdSO q , List<Bit> bits , IEnumerable<int> which , bool simply )
    {
        var v = new List<Vector3>(); var w = new List<Vector3>(); var c = new List<Color>(); var n = new List<Vector2>(); float s = 1f / Mathf.Max( .4f , (float)q.halfWide );
        foreach ( int j in which ) {
            Bit b = bits[j]; int from = v.Count;
            if ( b.cut != null ) for ( int i = 0; i < 24; i++ ) { v.Add( b.cut.P[SIDES[i]].ToUnity * s ); w.Add( new Vector3( i % 3 == 0 ? 1f : 0f , i % 3 == 1 ? 1f : 0f , i % 3 == 2 ? 1f : 0f ) ); }
            else {
                CrystalCuts.Sides( simply ? Cutting.Diamond : b.piece.cut , v , w );
                for ( int i = from; i < v.Count; i++ ) v[i] = new Vector3( v[i].x * (float)b.piece.W , v[i].y * (float)b.piece.H , v[i].z * (float)b.piece.L ) * s;
            }
            for ( int i = from; i < v.Count; i++ ) { c.Add( b.color ); n.Add( new Vector2( j , b.fine ? 1f : 0f ) ); }
        }
        var t = new int[v.Count]; for ( int i = 0; i < t.Length; i++ ) t[i] = i;
        Mesh m = new Mesh { name = q.name + " , for flocks" , hideFlags = HideFlags.DontSave }; if ( v.Count > 65000 ) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices( v ); m.SetUVs( 0 , w ); m.SetUVs( 1 , n ); m.SetColors( c ); m.SetTriangles( t , 0 ); m.bounds = new Bounds( Vector3.zero , Vector3.one * 3f );
        return m;
    }
}
}
