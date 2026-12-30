using System;
using UnityEngine;

namespace CrystalBirds
{
// The birds are worked out in doubles , in a small world of their own: the ground is at 0 , a wing is about 2 long , and time goes in
// sixtieths of a second. That is what makes them the same bird here as on the Gemstone birds page. Only drawing turns it into Unity's numbers.
public struct V3
{
    public double x , y , z;
    public V3( double x , double y , double z ) { this.x = x; this.y = y; this.z = z; }
    public V3( Vector3 v ) { x = v.x; y = v.y; z = v.z; }
    public static readonly V3 zero = new V3() , up = new V3( 0 , 1 , 0 );

    public static V3 operator +( V3 a , V3 b ) { return new V3( a.x + b.x , a.y + b.y , a.z + b.z ); }
    public static V3 operator -( V3 a , V3 b ) { return new V3( a.x - b.x , a.y - b.y , a.z - b.z ); }
    public static V3 operator -( V3 a )        { return new V3( -a.x , -a.y , -a.z ); }
    public static V3 operator *( V3 a , double k ) { return new V3( a.x * k , a.y * k , a.z * k ); }

    public double Length { get { return Math.Sqrt( x * x + y * y + z * z ); } }
    public double Flat   { get { return Math.Sqrt( x * x + z * z ); } }               // how long it is seen from above
    public V3 OnGround   { get { return new V3( x , 0 , z ); } }
    public Vector3 ToUnity { get { return new Vector3( (float)x , (float)y , (float)z ); } }
}

// three directions: x , y and z of something , as the world sees them
public struct M3
{
    public V3 x , y , z;
    public M3( V3 x , V3 y , V3 z ) { this.x = x; this.y = y; this.z = z; }
    public static readonly M3 one = new M3( new V3( 1 , 0 , 0 ) , new V3( 0 , 1 , 0 ) , new V3( 0 , 0 , 1 ) );

    public static V3 operator *( M3 m , V3 v )
    {
        return new V3( m.x.x * v.x + m.y.x * v.y + m.z.x * v.z , m.x.y * v.x + m.y.y * v.y + m.z.y * v.z , m.x.z * v.x + m.y.z * v.y + m.z.z * v.z );
    }
    public static M3 operator *( M3 a , M3 b ) { return new M3( a * b.x , a * b.y , a * b.z ); }

    // the other way round: from the world back into it
    public M3 Back { get { return new M3( new V3( x.x , y.x , z.x ) , new V3( x.y , y.y , z.y ) , new V3( x.z , y.z , z.z ) ); } }
    public M3 Mirror { get { return new M3( new V3( x.x , -x.y , -x.z ) , new V3( -y.x , y.y , y.z ) , new V3( -z.x , z.y , z.z ) ); } }
}

public static class CM
{
    public const double H = 1.0 / 60 , PI = Math.PI , TAU = Math.PI * 2 , RAD = Math.PI / 180;

    public static double Sin( double a ) { return Math.Sin( a ); }
    public static double Cos( double a ) { return Math.Cos( a ); }
    public static double Exp( double a ) { return Math.Exp( a ); }
    public static double Abs( double a ) { return a < 0 ? -a : a; }
    public static double Min( double a , double b ) { return a < b ? a : b; }
    public static double Max( double a , double b ) { return a > b ? a : b; }
    public static double Sqrt( double a ) { return Math.Sqrt( a ); }
    public static double Floor( double a ) { return Math.Floor( a ); }
    public static double Round( double a ) { return Math.Floor( a + .5 ); }
    public static double Hyp( double a , double b ) { return Math.Sqrt( a * a + b * b ); }
    public static int    Sign( double a ) { return a > 0 ? 1 : a < 0 ? -1 : 0; }
    public static double Mix( double a , double b , double k ) { return a + ( b - a ) * k; }
    public static double Cl( double x ) { return x < 0 ? 0 : x > 1 ? 1 : x; }
    public static double Cl( double x , double a , double b ) { return x < a ? a : x > b ? b : x; }
    // from 0 at a to 1 at b , softly at both ends. a may be the bigger one
    public static double Sm( double a , double b , double x ) { x = Cl( ( x - a ) / ( b - a ) ); return x * x * ( 3 - 2 * x ); }
    // how much of the way it gets in one step , when it goes there this fast
    public static double Ease( double r ) { return 1 - Math.Exp( -H * r ); }
    // the short way round , in degrees
    public static double Wrap( double d ) { d = ( ( d + 180 ) % 360 + 360 ) % 360 - 180; return d; }

    public static double Dot( V3 a , V3 b ) { return a.x * b.x + a.y * b.y + a.z * b.z; }
    public static V3 Cross( V3 a , V3 b ) { return new V3( a.y * b.z - a.z * b.y , a.z * b.x - a.x * b.z , a.x * b.y - a.y * b.x ); }
    public static V3 Nrm( V3 a ) { double l = a.Length; if ( l == 0 ) l = 1; return new V3( a.x / l , a.y / l , a.z / l ); }
    public static V3 Mix( V3 a , V3 b , double k ) { return new V3( a.x + ( b.x - a.x ) * k , a.y + ( b.y - a.y ) * k , a.z + ( b.z - a.z ) * k ); }
    public static V3 Add( V3 a , V3 b , double k ) { return new V3( a.x + b.x * k , a.y + b.y * k , a.z + b.z * k ); }
    // u , square to d
    public static V3 Square( V3 u , V3 d ) { return Nrm( Add( u , d , -Dot( u , d ) ) ); }

    // which way is forward for somebody turned this far
    public static V3 Fwd( double yaw ) { return new V3( Sin( yaw * RAD ) , 0 , Cos( yaw * RAD ) ); }
    public static double YawTo( V3 v ) { return Math.Atan2( v.x , v.z ) / RAD; }

    // along d , with this side up
    public static M3 Frame( V3 d , V3 u ) { V3 x = Nrm( Cross( u , d ) ); return new M3( x , Cross( d , x ) , d ); }

    // nose up is + , right wing down is + , turning right is +
    public static M3 Rot( double yaw , double pitch , double roll )
    {
        double y = yaw * RAD , p = -pitch * RAD , r = -roll * RAD;
        M3 Y = new M3( new V3( Cos( y ) , 0 , -Sin( y ) ) , new V3( 0 , 1 , 0 ) , new V3( Sin( y ) , 0 , Cos( y ) ) );
        M3 P = new M3( new V3( 1 , 0 , 0 ) , new V3( 0 , Cos( p ) , Sin( p ) ) , new V3( 0 , -Sin( p ) , Cos( p ) ) );
        M3 R = new M3( new V3( Cos( r ) , Sin( r ) , 0 ) , new V3( -Sin( r ) , Cos( r ) , 0 ) , new V3( 0 , 0 , 1 ) );
        return Y * P * R;
    }

    // out to one side ( s: 1 right , -1 left ) , swung back by a , lifted by up
    public static V3 Dir( double s , double a , double up ) { a *= RAD; up *= RAD; return new V3( s * Cos( a ) * Cos( up ) , Sin( up ) , -Sin( a ) * Cos( up ) ); }

    // and which way the top of a feather looks there , turned about itself by roll
    public static V3 Face( double s , double a , double up , double roll )
    {
        V3 d = Dir( s , a , up ) , f = Nrm( Cross( d , V3.up ) );
        if ( s < 0 ) f = -f;
        V3 u = Nrm( Cross( f , d ) );
        if ( u.y < 0 ) u = -u;
        double r = roll * RAD;
        return Add( u * Cos( r ) , f , -Sin( r ) );
    }

    // a : turned in its own plane , b : lifted out of it , c : rolled
    public static M3 Turn( double a , double b , double c )
    {
        a *= RAD; b *= RAD; c *= RAD;
        V3 d = new V3( Sin( a ) * Cos( b ) , Sin( b ) , Cos( a ) * Cos( b ) ) , t = new V3( Sin( c ) * Cos( a ) , Cos( c ) , -Sin( c ) * Sin( a ) );
        return Frame( d , Nrm( Add( t , d , -Dot( t , d ) ) ) );
    }

    // ── one beat , from film and flight studies: down with the wing long , up with the wrist bent and the hand trailing
    const double DOWN = .47;
    static double TurnOf( double p ) { p -= Floor( p ); return p < DOWN ? p / DOWN * PI : PI + ( p - DOWN ) / ( 1 - DOWN ) * PI; }
    public static double Lift( double p ) { return Cos( TurnOf( p ) ); }
    public static double Push( double p ) { return Sin( TurnOf( p ) ); }
    public static double Flex( double p ) { p -= Floor( p ); return Sm( .38 , .62 , p ) * ( 1 - Sm( .72 , .98 , p ) ); }
}

// a weight on a spring: it gets there late , goes past , and comes back
public class Spring
{
    public double w , z , x , v;
    public readonly double w0;                  // as it was made. w follows how quick the bird is
    public Spring( double w , double z ) { this.w = w0 = w; this.z = z; }

    public double To( double t )
    {
        const double h = CM.H / 2;
        for ( int i = 0; i < 2; i++ ) { v += ( ( t - x ) * w * w - 2 * z * w * v ) * h; x += v * h; }
        return x;
    }
    // held where it is put , over whatever else is asked of it
    public void Pin( double to , double k ) { if ( k > 0 ) { k = CM.Cl( k ); x = CM.Mix( x , to , k ); v *= 1 - k; } }
}

// chance that can be had again: the same number in , the same bird out
public class Chance
{
    uint s;
    public Chance( int seed ) { s = (uint)( (ulong)(uint)seed * 2654435761UL ); if ( s == 0 ) s = 1; }
    public double Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s / 4294967296.0; }
    public double Next( double a , double b ) { return a + ( b - a ) * Next(); }
}

// the same for cutting stones
public class Dice
{
    uint s;
    public Dice( int seed ) { s = (uint)seed; }
    public double Next()
    {
        s += 0x6D2B79F5;
        uint t = ( s ^ s >> 15 ) * ( 1 | s );
        t = t + ( t ^ t >> 7 ) * ( 61 | t ) ^ t;
        return ( t ^ t >> 14 ) / 4294967296.0;
    }
    public double Next( double a , double b ) { return a + ( b - a ) * Next(); }
}
}
