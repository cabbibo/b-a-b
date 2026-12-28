using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

namespace LivingBirds
{
// A flock that flies along a curve you draw. The curve is the same SplineContainer your PreyManager follows ,
// so you can put this on one you already have.
//
// Closed curve: round and round. Open curve: they come in at one end , cross the sky and are gone at the other.
// They never land. Fly up to them and they scatter , then close up again behind you. Any of them can be eaten.
//
// Menu: Bird Island > Birds > New flock on a curve
[RequireComponent( typeof( SplineContainer ) )]
public class BirdRoute : MonoBehaviour , ICrowdPath
{
    public static readonly List<BirdRoute> All = new List<BirdRoute>();

    public LivingBirdSO bird;
    [Tooltip( "V = geese. Cloud = a murmuration. Line = one behind the other." )]
    public CrowdShape shape = CrowdShape.V;
    [Range( 1 , 512 )]
    [Tooltip( "Birds in each flock." )]
    public int howMany = 15;
    [Range( 1 , 40 )]
    [Tooltip( "Flocks , spread evenly along the curve." )]
    public int flocks = 1;
    [Range( .3f , 4f )]
    [Tooltip( "Room between the birds. 1 = wing tip to wing tip." )]
    public float room = 1f;
    [Range( .2f , 4f )]
    [Tooltip( "1 = this bird's own cruising speed." )]
    public float speed = 1f;
    [Tooltip( "Open curves: seconds of empty sky before the next flock comes." )]
    public float pause = 6f;
    [Tooltip( "They get out of your way when you fly up to them." )]
    public bool runsFromYou = true;

    SplineContainer curve;
    Vector3[] at;               // evenly spaced along the curve , in the world
    float     total;
    bool      closed;
    Vector3   middle;
    float     radius;

    public Vector3 Middle => middle;
    public float   Radius => radius;

    private void OnEnable()  { All.Add( this ); Bake(); Spline.Changed += Changed; BirdCrowds.Wake(); }
    private void OnDisable() { All.Remove( this ); Spline.Changed -= Changed; }
    private void OnValidate() { version++; }

    [System.NonSerialized] public int version;      // goes up when the flocks need making again

    void Changed( Spline s , int knot , SplineModification what ) { if ( curve != null && s == curve.Spline ) Bake(); }

    [ContextMenu( "Read the curve again" )]
    public void Bake()
    {
        at = null;
        if ( curve == null ) curve = GetComponent<SplineContainer>();
        if ( curve == null || curve.Splines.Count == 0 || curve.Spline.Count < 2 ) return;
        Spline s = curve.Spline;
        closed = s.Closed;

        // walk it finely , then lay points out at even steps , so the flock keeps its speed through tight bends
        const int FINE = 1024 , EVEN = 384;
        var fine = new Vector3[FINE + 1];
        var far  = new float[FINE + 1];
        for ( int i = 0; i <= FINE; i++ ) {
            fine[i] = transform.TransformPoint( (Vector3)SplineUtility.EvaluatePosition( s , i / (float)FINE ) );
            far[i]  = i == 0 ? 0f : far[i - 1] + ( fine[i] - fine[i - 1] ).magnitude;
        }
        total = far[FINE];
        if ( total < .1f ) return;
        at = new Vector3[EVEN + 1];
        int j = 0;
        middle = Vector3.zero;
        for ( int i = 0; i <= EVEN; i++ ) {
            float want = total * i / EVEN;
            while ( j < FINE - 1 && far[j + 1] < want ) j++;
            at[i]   = Vector3.Lerp( fine[j] , fine[j + 1] , ( want - far[j] ) / Mathf.Max( 1e-5f , far[j + 1] - far[j] ) );
            middle += at[i] / ( EVEN + 1 );
        }
        radius = 0f;
        foreach ( Vector3 p in at ) radius = Mathf.Max( radius , ( p - middle ).magnitude );
    }

    public bool Ready => at != null;

    // Along the curve by distance. Before the start and after the end it carries straight on.
    Vector3 Along( float d )
    {
        int n = at.Length - 1;
        float k = d / total * n;
        if ( closed ) k -= Mathf.Floor( k / n ) * n;
        if ( k <= 0f ) return at[0] + ( at[1] - at[0] ) * k;
        if ( k >= n )  return at[n] + ( at[n] - at[n - 1] ) * ( k - n );
        int   i = Mathf.Min( (int)k , n - 1 );
        float f = k - i;
        // a little rounder than straight lines between the points
        Vector3 a = at[i] , b = at[i + 1];
        Vector3 ta = ( b - ( i > 0 ? at[i - 1] : closed ? at[n - 1] : a ) ) * .5f , tb = ( ( i + 2 <= n ? at[i + 2] : closed ? at[1] : b ) - a ) * .5f;
        float f2 = f * f , f3 = f2 * f;
        return a * ( 2f * f3 - 3f * f2 + 1f ) + ta * ( f3 - 2f * f2 + f ) + b * ( 3f * f2 - 2f * f3 ) + tb * ( f3 - f2 );
    }

    public Vector3 At( float seconds , float back , float start , float pace , float length , out float show )
    {
        show = 1f;
        if ( at == null ) { show = 0f; return transform.position; }
        float d = seconds * pace;
        if ( closed ) return Along( d + start * total - back * pace );

        float fade  = Mathf.Max( 20f , total * .06f );
        float whole = total + length + pause * pace;        // the next one comes when the last bird is out
        d += start * whole;
        d -= Mathf.Floor( d / whole ) * whole;
        show = CrowdMath.Smooth( d / fade ) * CrowdMath.Smooth( ( total + length - d ) / fade );
        return Along( d - back * pace );
    }

    public CrowdWays Ways()
    {
        CrowdWays w = CrowdWays.Of( bird.kind , bird.body , howMany );
        w.shape = shape == CrowdShape.Loose ? CrowdShape.Cloud : shape;
        w.speed = bird.kind.speed * speed;
        w.gap   = ( w.shape == CrowdShape.Cloud ? w.size * .95f * Mathf.Pow( howMany , 1f / 3f ) : w.size * .95f ) * room;
        w.clear = Mathf.Max( 1.5f , w.size * 1.2f );
        w.rest  = 0f;
        return w;
    }

    public List<CrowdFlock> Flocks()
    {
        var list = new List<CrowdFlock>();
        if ( bird == null || !Ready ) return list;
        CrowdWays w = Ways();
        for ( int i = 0; i < flocks; i++ ) {
            var f = new CrowdFlock { ways = w , mind = bird.kind , path = this , runs = runsFromYou , owner = this };
            f.start = i / (float)flocks;
            f.seed  = CrowdMath.Luck( unchecked( (uint)GetInstanceID() * 31u + (uint)i ) );
            f.born  = f.count = howMany;
            f.Roughly();
            list.Add( f );
        }
        return list;
    }

#if UNITY_EDITOR
    // The flocks as they'd be spread out , so you can see their size before you press Play.
    private void OnDrawGizmos()
    {
        if ( Application.isPlaying || bird == null ) return;
        if ( at == null ) Bake();
        if ( at == null ) return;
        Gizmos.color = new Color( 1f , .85f , .3f , .9f );
        var flat = new CrowdLand { height = new[] { -1e6f , -1e6f , -1e6f , -1e6f } , n = 2 , origin = Vector3.zero , cellX = 1f , cellZ = 1f };
        foreach ( CrowdFlock f in Flocks() ) {
            f.clock = closed ? 0f : ( f.start == 0f ? total * .5f / f.ways.speed : 0f );
            f.Work( flat , null );
            for ( int i = 0; i < f.count; i++ ) {
                CrowdBird b = CrowdMath.Bird( f.frame , i , flat , out _ );
                Vector3 side = Vector3.Cross( Vector3.up , b.facing ).normalized * f.ways.size * .5f , back = b.facing * f.ways.size * .22f;
                Gizmos.DrawLine( b.pos , b.pos + side - back + Vector3.up * f.ways.size * .12f );
                Gizmos.DrawLine( b.pos , b.pos - side - back + Vector3.up * f.ways.size * .12f );
            }
        }
    }
#endif
}
}
