using System.Collections.Generic;
using UnityEngine;

namespace CrystalBirds
{
// A long tail of spines behind something big. It is pulled along by its front end , the way the lyre's is , so it goes where the bird went: a turn or a
// dive runs down it to the end , and the end gets there last. In the real world's meters.
public class CrystalTail
{
    public float length = 40f , sways = 1.6f , stiff = .045f , apart;       // sways: how much it plays about by itself , meters a second. apart: how fast it drifts out to its own side
    public float spineLong = 3f , seed;
    public int   points = 30 , spines = 22;
    public float flares;                                                    // 0 to 1: it is feeling something , and they all stand up

    Vector3[] P , V , U; float flare; double clock;
    static readonly Cut BACK = new Cut( 1 , .30 , .17 , .30 , .17 , .20 ) , SPINE = new Cut( 1 , .16 , .085 , .20 , .11 , .10 ) , BARB = new Cut( 1 , .22 , .06 , .24 , .07 , .07 );

    public bool Has { get { return P != null; } }
    public void Again() { P = null; }

    // one sixtieth of a second. root: where it starts , back: which way it leaves , up: the back of whoever has it
    public void Step( Vector3 root , Vector3 back , Vector3 up , float dt )
    {
        int n = points; float l = length / n; clock += dt; float t = (float)clock + seed * 13f; Vector3 side = Vector3.Cross( up , back ).normalized;
        if ( P == null || P.Length != n + 1 || ( P[0] - root ).sqrMagnitude > length * length * .2f ) {
            P = new Vector3[n + 1]; V = new Vector3[n + 1]; U = new Vector3[n + 1]; for ( int i = 0; i <= n; i++ ) { P[i] = root + back * ( l * i ); U[i] = up; }
        }
        flare += ( flares - flare ) * Mathf.Min( 1f , dt * 2f ); float ease = 1f - Mathf.Exp( -dt * 2.6f );
        P[0] = root; U[0] = up;
        for ( int i = 1; i <= n; i++ ) {
            float u = (float)i / n , f = sways * u * ( 1f + flare );
            Vector3 w = side * ( f * Mathf.Sin( t * 1.05f - u * 5.2f ) - apart * ( 1f - .7f * u ) ) + Vector3.up * ( f * .7f * Mathf.Sin( t * .77f - u * 4.1f + 1f ) - .25f * u );
            V[i] = Vector3.Lerp( V[i] , w , ease ); P[i] += V[i] * dt;
        }
        for ( int i = 1; i <= n; i++ ) {
            Vector3 a = P[i - 1] , b = i > 1 ? P[i - 2] : root - back * l; float u = (float)i / n;
            P[i] = Vector3.Lerp( P[i] , a + ( a - b ) , stiff * ( 1f - .75f * u ) );
            Vector3 d = P[i] - a; float m = d.magnitude; P[i] = m > 1e-4f ? a + d * ( l / m ) : a + back * l;
            // when the bird rolls over , that runs down it as well
            U[i] = Vector3.Slerp( U[i] , U[i - 1] , 1f - Mathf.Exp( -dt * 9f ) ).normalized;
        }
    }

    // where it is , 0 to 1 along it
    public Vector3 At( float u , out Vector3 along , out Vector3 up )
    {
        float k = Mathf.Clamp( u , 0f , .9999f ) * points; int i = (int)k; float f = k - i; int n = points;
        Vector3 a = P[Mathf.Max( 0 , i - 1 )] , b = P[i] , c = P[i + 1] , d = P[Mathf.Min( n , i + 2 )];
        along = ( .5f * ( ( c - a ) + ( 2f * a - 5f * b + 4f * c - d ) * ( 2f * f ) + ( 3f * b - a - 3f * c + d ) * ( 3f * f * f ) ) ).normalized; if ( along == Vector3.zero ) along = ( c - b ).normalized;
        up = Vector3.Lerp( U[i] , U[i + 1] , f ); up = ( up - along * Vector3.Dot( up , along ) ).normalized; if ( up == Vector3.zero ) up = Vector3.up;
        return .5f * ( 2f * b + ( c - a ) * f + ( 2f * a - 5f * b + 4f * c - d ) * ( f * f ) + ( 3f * b - a - 3f * c + d ) * ( f * f * f ) );
    }

    // a backbone of long crystals , and from every joint a pair of spines out to the sides and one standing up. Long near the bird , needles at the end
    public void Draw( CrystalBirdDraw d , List<Color> colors , Color ink , float grown , bool close )
    {
        if ( P == null || grown < .02f || colors.Count == 0 ) return; float t = (float)clock + seed * 13f;
        for ( int j = 0; j < spines; j++ ) {
            float u = ( j + .3f ) / spines; u = u * ( .72f + .28f * u ); Vector3 z , y , p = At( u , out z , out y ) , x = Vector3.Cross( y , z );
            float big = Mathf.SmoothStep( .45f , 1f , u * 7f ) * Mathf.Pow( 1f - u * .93f , .8f ) * grown; if ( big < .03f ) continue;
            // it breathes: a wave of opening goes down it all the time , and a big one when it feels like it
            float open = .5f + .5f * Mathf.Sin( t * 1.5f - u * 9f ) , stands = Mathf.Lerp( 20f , 40f , open * .6f + flare * .6f ) * Mathf.Deg2Rad , s = spineLong * big;
            Color a = colors[j % colors.Count] , b = colors[( j + 1 ) % colors.Count];
            d.Shard( close , p - z * s * .25f , z , y , s * 1.15f , BACK , a , ink );
            for ( int k = -1; k <= 1; k += 2 ) {
                float e = stands * ( 1f + .12f * Mathf.Sin( t * 2.1f + j * 1.7f + k ) ); Vector3 o = ( x * k + y * .22f ).normalized , q = z * Mathf.Cos( e ) + o * Mathf.Sin( e );
                d.Shard( close , p + o * s * .06f , q , y , s * ( 1.25f + .25f * ( j % 3 == 0 ? 1f : 0f ) ) , SPINE , b , ink );
            }
            if ( j % 2 == 0 ) { float e = stands * 1.15f; d.Shard( close , p + y * s * .06f , z * Mathf.Cos( e ) + y * Mathf.Sin( e ) , x , s * .95f , BARB , a , ink ); }
        }
        // the very end is one long needle
        Vector3 z1 , y1 , end = At( .985f , out z1 , out y1 ); d.Shard( close , end , z1 , y1 , spineLong * .75f * grown , BARB , colors[0] , ink );
    }

    // the colors of a bird , the most of them it has first
    public static List<Color> Of( CrystalBirdSO q )
    {
        var l = new List<Color>(); System.Action<Color> add = c => { if ( c.a > 0f && l.Count < 4 && !l.Exists( o => Mathf.Abs( o.r - c.r ) + Mathf.Abs( o.g - c.g ) + Mathf.Abs( o.b - c.b ) < .12f ) ) l.Add( c ); };
        if ( q.figure.stones.Length > 0 ) foreach ( FigureStone s in q.figure.stones ) add( s.color ); else { add( q.body.color ); foreach ( TailFeather f in q.tail ) add( f.color ); }
        if ( l.Count == 0 ) l.Add( new Color( .8f , .9f , 1f ) ); return l;
    }
}
}
