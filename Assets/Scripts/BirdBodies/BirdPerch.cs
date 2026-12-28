using System.Collections.Generic;
using UnityEngine;

// What a bird comes down on: where there is something for a foot to hold , how the wind blows there , and who is
// on it already. Landing birds look at all of that , and the ones that are sitting there look back.
//
//   open ground , a ledge , a point:   new BirdPerch( spot )
//   a branch:                          new BirdBranch( points along it , how thick it is at each )
//
// Whoever owns a branch calls Step() on it once a frame if it should give under the weight.
public class BirdPerch
{
    public Vector3 at;                              // move this and everyone on it comes along
    public Vector3 up = Vector3.up;                 // which way it leans
    public bool    narrow = false;                  // a branch: feet go side by side along it , and there is an end to it
    public bool    water;                           // it floats on this instead of standing. Move "at" up and down with the waves
    public Vector3 wind;                            // world units per second
    public float   gusts = .4f;                     // how uneven that wind is , and how restless the air is without any

    public readonly List<BirdBody>    sitting = new List<BirdBody>();
    public readonly List<BirdLanding> coming  = new List<BirdLanding>();

    protected Vector3 _home;

    public BirdPerch() {}
    public BirdPerch( Vector3 spot ) { at = _home = spot; }

    // Which way it runs , flat. Zero = no way in particular.
    public virtual Vector3 Along( Vector3 near ) { return Vector3.zero; }

    // The place nearest to here that a foot can hold , with everything at rest.
    public virtual Vector3 Hold( Vector3 near )
    {
        near.y = _home.y - ( up.x * ( near.x - _home.x ) + up.z * ( near.z - _home.z ) ) / Mathf.Max( .3f , up.y );
        return near;
    }

    // The hold this far along from another one , going this way. Off its end it stays at the end.
    public virtual Vector3 Next( Vector3 from , Vector3 way , float far ) { return Hold( from + way * far ); }

    // How far that place has moved from rest by now.
    public virtual Vector3 Moved( Vector3 rest ) { return at - _home; }

    // Which way is up for something this big lying on it here: the slope of the ground , or of the wave passing under it.
    public virtual Vector3 Lies( Vector3 here , float size ) { return Vector3.up; }

    // How many world units are left from here to the end , going this way.
    public virtual float Left( Vector3 from , Vector3 way ) { return 99; }

    public virtual void Step( float dt ) {}

    // How much space there is here for somebody this wide: 1 = plenty , 0 = right on top of somebody.
    public float Space( Vector3 here , float width , BirdBody but )
    {
        float s = 1;
        for ( int i = 0; i < sitting.Count; i++ ) {
            BirdBody b = sitting[i];
            if ( b == but ) continue;
            Vector3 d = b.Stance - here; d.y = 0;
            s = Mathf.Min( s , d.magnitude / Mathf.Max( .01f , ( width + b.Half ) * .72f ) );
        }
        return s;
    }

    // The nearest place to "want" with room for somebody this wide.
    public Vector3 Room( Vector3 want , float width , BirdBody but )
    {
        if ( sitting.Count == 0 ) return want;
        Vector3 best = want; float score = -1e9f;
        for ( int i = 0; i <= 24; i++ ) {
            Vector3 p;
            if ( narrow ) {
                Vector3 way = Along( want ) * ( i % 2 == 0 ? 1 : -1 );
                float far = ( i + 1 ) / 2 * width * .22f;
                if ( far > Left( want , way ) - width * .15f ) continue;
                p = Next( want , way , far );
            } else {
                float a = i * 2.4f , r = Mathf.Sqrt( i / 24f ) * width * 3;
                p = Hold( want + new Vector3( Mathf.Cos( a ) , 0 , Mathf.Sin( a ) ) * r );
            }
            float s = Mathf.Min( Space( p , width , but ) , 1 ) * 3 - Vector3.Distance( p , want ) / width * .5f;
            if ( s > score ) { score = s; best = p; }
        }
        return best;
    }
}

// A branch. The first point is where it leaves the tree , the last is its tip. It can be as crooked as it likes:
// each foot finds its own hold on it. With "give" it dips under a landing and swings on after the bird has gone.
public class BirdBranch : BirdPerch
{
    public Vector3[] line;
    public float[]   thick;
    public float     give = 0;                      // how far the tip dips under one standing bird of wingspan 2
    public float     springy = 2.1f;                // swings per second
    public Vector3   sway;                          // where the tip is now , away from rest
    public float     length;

    private readonly float[] _far;
    private Vector3 _vel;
    private float   _clock;

    public BirdBranch( Vector3[] points , float[] thickness )
    {
        line = points; thick = thickness; narrow = true;
        _far = new float[points.Length];
        for ( int i = 1; i < points.Length; i++ ) _far[i] = _far[i - 1] + Vector3.Distance( points[i] , points[i - 1] );
        length = _far[points.Length - 1];
        at = _home = points[points.Length - 1];
    }

    // How far along the branch the nearest point to p is.
    public float Where( Vector3 p )
    {
        float best = 1e9f , s = 0;
        for ( int i = 0; i < line.Length - 1; i++ ) {
            Vector3 d = line[i + 1] - line[i] , e = p - line[i];
            // seen from above , or a foot would slide along a sloping branch just to be nearer
            float dd = d.x * d.x + d.z * d.z + d.y * d.y * .05f , u = Mathf.Clamp01( ( e.x * d.x + e.z * d.z + e.y * d.y * .05f ) / Mathf.Max( 1e-6f , dd ) );
            Vector3 q = e - d * u;
            float far = q.x * q.x + q.z * q.z + q.y * q.y * .05f;
            if ( far < best ) { best = far; s = Mathf.Lerp( _far[i] , _far[i + 1] , u ); }
        }
        return s;
    }
    private int   Part( float s ) { int i = 0; while ( i < line.Length - 2 && _far[i + 1] < s ) i++; return i; }
    public Vector3 Point( float s ) { int i = Part( s ); return Vector3.Lerp( line[i] , line[i + 1] , Mathf.InverseLerp( _far[i] , _far[i + 1] , s ) ); }
    public float  Thick( float s ) { int i = Part( s ); return Mathf.Lerp( thick[i] , thick[i + 1] , Mathf.InverseLerp( _far[i] , _far[i + 1] , s ) ); }
    public Vector3 Way( float s )  { return ( Point( Mathf.Min( length , s + length * .04f ) ) - Point( Mathf.Max( 0 , s - length * .04f ) ) ).normalized; }

    public override Vector3 Along( Vector3 near ) { Vector3 w = Way( Where( near ) ); w.y = 0; return w.normalized; }

    public override Vector3 Hold( Vector3 near )
    {
        float s = Where( near );
        return Top( s , Vector3.Dot( near - Point( s ) , Vector3.Cross( Vector3.up , Way( s ) ).normalized ) );
    }

    // the upper side of it , a little off the middle on a thick one but never round the side
    private Vector3 Top( float s , float off )
    {
        float r = Thick( s ) , d = Mathf.Clamp( off , -.6f * r , .6f * r );
        Vector3 w = Way( s ) , across = Vector3.Cross( Vector3.up , w ).normalized , over = Vector3.Cross( w , across );
        return Point( s ) + across * d + over * Mathf.Sqrt( Mathf.Max( 0 , r * r - d * d ) );
    }

    // counted along the wood , so it can't skip from one side of a kink to the other
    public override Vector3 Next( Vector3 from , Vector3 way , float far )
    {
        float s = Where( from ); Vector3 along = Along( from );
        float on = Vector3.Dot( along , way ) , to = Mathf.Clamp( s + far * on , length * .02f , length * .99f );
        Vector3 top = Top( to , 0 ) , w = Way( to ) , across = Vector3.Cross( Vector3.up , w ).normalized;
        return on * on > .98f ? top : Top( to , Vector3.Dot( way * far , across ) );
    }

    private float Limp( float s ) { float u = Mathf.Clamp01( s / length ); return u * u * ( 1.4f - .4f * u ); }

    public override Vector3 Moved( Vector3 rest ) { return sway * Limp( Where( rest ) ); }

    public override float Left( Vector3 from , Vector3 way )
    {
        float s = Where( from );
        return Vector3.Dot( Along( from ) , way ) > 0 ? length * .96f - s : s - length * .3f;
    }

    public override void Step( float dt )
    {
        Vector3 to = Vector3.zero;
        for ( int i = 0; i < sitting.Count; i++ ) {
            BirdBody b = sitting[i];
            float w = give * b.Weight * Limp( Where( b.Stance ) );
            to += Vector3.down * w * b.PerchLoad + b.PerchPush * w;
        }
        _clock += dt;
        to += wind * ( .012f * length * give / ( give + .05f ) * ( .6f + gusts * ( Mathf.Sin( _clock * 1.7f ) + .6f * Mathf.Sin( _clock * 3.9f + 1 ) ) ) );
        float k = 6.28f * springy; int n = Mathf.Clamp( Mathf.CeilToInt( dt / .004f ) , 1 , 24 ); float h = dt / n;
        for ( int i = 0; i < n; i++ ) { _vel += ( ( to - sway ) * k * k - _vel * k * .22f ) * h; sway += _vel * h; }
    }
}

// What makes one bird different from the next of its kind. Follows from one number , so it stays the same bird.
public class BirdHabits
{
    public float lead = 1;          // the foot it likes to put down first: 1 right , -1 left
    public float neat = .5f;        // 0 = aims late and scrabbles , 1 = lands where it meant to
    public float bold = .5f;        // comes in faster , brakes later , holds its place on the branch
    public float quick = 1;         // how fast it folds up and moves on
    public float grand = 1;         // how big it makes everything

    private static float Hash( float x ) { x = Mathf.Sin( x * 127.1f + 11.7f ) * 43758.5f; return x - Mathf.Floor( x ); }

    public static BirdHabits Of( float seed )
    {
        return new BirdHabits {
            lead  = Hash( seed + .13f ) < .5f ? -1 : 1 ,
            neat  = Hash( seed + 1.7f ) , bold = Hash( seed + 2.9f ) ,
            quick = Mathf.Lerp( .8f , 1.3f , Hash( seed + 4.1f ) ) , grand = Mathf.Lerp( .86f , 1.14f , Hash( seed + 5.3f ) ) ,
        };
    }
}
