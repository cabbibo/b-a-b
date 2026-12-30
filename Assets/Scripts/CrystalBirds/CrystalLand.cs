using System;
using System.Collections.Generic;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// What somebody can say is there , with a Crystal Bird Mark. The rest the land says itself
public enum MarkOf { River , Forest , Flowers , Ruins , Shelter , Nest , ShinyThing , Perch , Food , RisingAir }

public class LandMark { public MarkOf what; public double x , z , r; public bool quiet; }     // quiet: it is part of the land , but nobody goes looking for this one

// something that can be looked for
public class LandThing { public Thing what; public double x , z , r; }

// The land as a bird sees it from far away: 96 squares by 96 , and for each of them how much there is of everything a bird can like.
// Read once. In meters from its own corner , with the sea at 0. The Gemstone birds page has the very same.
public class CrystalLand
{
    public const int N = 96 , RIDGES = 0 , FORESTS = 1 , RIVERS = 2 , SEA = 3 , CLIFFS = 4 , FLOWERS = 5 , FIELDS = 6 , RUINS = 7 , WIND = 8;
    public readonly double[]   y , steep , wet;
    public readonly double[][] F = new double[9][];
    public readonly bool[]     sea = new bool[N * N];       // water that reaches the edge. What doesn't is a lake
    public readonly double     size , cell , peak = 1;
    public readonly List<LandMark>  marks;
    public readonly List<LandThing> things = new List<LandThing>();

    // y: meters over the sea for each square , row after row. size: how wide all of it is
    public CrystalLand( double[] y , double size , List<LandMark> marks )
    {
        const int n = N * N;
        this.y = y; this.size = size; cell = size / N; this.marks = marks ?? new List<LandMark>();
        for ( int i = 0; i < n; i++ ) peak = Max( peak , y[i] );
        for ( int k = 0; k < 9; k++ ) F[k] = new double[n];
        steep = new double[n];
        double[] wide = Soft( y , 5 );
        Sea();
        wet = new double[n]; double[] salt = new double[n] , calm = new double[n];
        for ( int i = 0; i < n; i++ ) { salt[i] = sea[i] ? 1 : 0; wet[i] = y[i] < 0 && !sea[i] ? 1 : 0; }
        Put( MarkOf.River , wet );
        // no fresh water anywhere: then the lowest lines of the valleys are where it would run
        double any = 0; for ( int i = 0; i < n; i++ ) any = Max( any , wet[i] );
        if ( any < .5 ) Runs();
        double[] near = Soft( wet , 1 ) , far = Soft( salt , 3 );
        double big = 1e-6; for ( int i = 0; i < n; i++ ) big = Max( big , near[i] );
        Put( MarkOf.Forest , F[FORESTS] ); Put( MarkOf.Flowers , F[FLOWERS] ); Put( MarkOf.Ruins , F[RUINS] ); Put( MarkOf.Shelter , calm );
        for ( int z = 0; z < N; z++ ) for ( int x = 0; x < N; x++ ) {
            int i = z * N + x;
            double s = steep[i] = Hyp( Y( x + 1 , z ) - Y( x - 1 , z ) , Y( x , z + 1 ) - Y( x , z - 1 ) ) / ( 2 * cell ) , h = Max( 0 , y[i] ) / peak;
            F[RIDGES][i] = Cl( ( y[i] - wide[i] ) / ( .09 * peak ) , -1 , 1 ) * ( y[i] > 0 ? 1 : .15 );
            F[RIVERS][i] = Cl( Max( wet[i] , near[i] / big * 1.1 ) );
            F[SEA][i]    = Cl( far[i] * 1.15 );
            F[CLIFFS][i] = Sm( .55 , 1.15 , s );
            F[FIELDS][i] = y[i] > 0 ? Cl( 1 - Max( Max( F[FORESTS][i] , Sm( .25 , .7 , s ) ) , Max( F[RUINS][i] , far[i] * .8 ) ) ) : 0;
            F[WIND][i]   = Cl( .55 * F[RIDGES][i] + .6 * h + .35 * far[i] + .3 * F[CLIFFS][i] - .6 * F[FORESTS][i] - calm[i] - .12 , -1 , 1 );
        }
        Find();
    }

    double Y( int i , int j ) { return y[Math.Max( 0 , Math.Min( N - 1 , j ) ) * N + Math.Max( 0 , Math.Min( N - 1 , i ) )]; }
    public int  At( double x , double z ) { return Math.Max( 0 , Math.Min( N - 1 , (int)Floor( z / cell ) ) ) * N + Math.Max( 0 , Math.Min( N - 1 , (int)Floor( x / cell ) ) ); }
    public bool Inside( double x , double z ) { return x >= 0 && z >= 0 && x < size && z < size; }

    void Sea()
    {
        var q = new List<int>();
        Action<int> go = i => { if ( !sea[i] && y[i] < 0 ) { sea[i] = true; q.Add( i ); } };
        for ( int k = 0; k < N; k++ ) { go( k ); go( ( N - 1 ) * N + k ); go( k * N ); go( k * N + N - 1 ); }
        for ( int k = 0; k < q.Count; k++ ) { int i = q[k] , x = i % N , z = i / N; if ( x > 0 ) go( i - 1 ); if ( x < N - 1 ) go( i + 1 ); if ( z > 0 ) go( i - N ); if ( z < N - 1 ) go( i + N ); }
    }

    void Put( MarkOf w , double[] to )
    {
        foreach ( LandMark m in marks ) {
            if ( m.what != w ) continue;
            double r = Max( m.r , cell * .7 );
            int a = (int)Floor( ( m.x - r ) / cell ) - 1 , b = (int)Floor( ( m.x + r ) / cell ) + 1 , d = (int)Floor( ( m.z - r ) / cell ) - 1 , e = (int)Floor( ( m.z + r ) / cell ) + 1;
            for ( int z = Math.Max( 0 , d ); z <= Math.Min( N - 1 , e ); z++ ) for ( int x = Math.Max( 0 , a ); x <= Math.Min( N - 1 , b ); x++ )
                to[z * N + x] = Max( to[z * N + x] , Sm( r * 1.25 , r * .7 , Hyp( ( x + .5 ) * cell - m.x , ( z + .5 ) * cell - m.z ) ) );
        }
    }

    // each square the middle of those round it
    static double[] Soft( double[] a , int r )
    {
        double[] s = a;
        for ( int k = 0; k < 2; k++ ) {
            double[] t = new double[N * N];
            for ( int z = 0; z < N; z++ ) for ( int x = 0; x < N; x++ ) {
                double w = 0 , m = 0;
                for ( int d = -r; d <= r; d++ ) {
                    int X = k == 1 ? x : Math.Max( 0 , Math.Min( N - 1 , x + d ) ) , Z = k == 1 ? Math.Max( 0 , Math.Min( N - 1 , z + d ) ) : z , g = r + 1 - Math.Abs( d );
                    w += g; m += g * s[Z * N + X];
                }
                t[z * N + x] = m / w;
            }
            s = t;
        }
        return s;
    }

    // rain falls on every square and runs to the lowest one beside it. Where much of it comes past there is a river
    static readonly int[] DX = { 1 , 1 , 0 , -1 , -1 , -1 , 0 , 1 } , DZ = { 0 , 1 , 1 , 1 , 0 , -1 , -1 , -1 };
    void Runs()
    {
        const int n = N * N;
        int[] o = new int[n]; for ( int i = 0; i < n; i++ ) o[i] = i;
        Array.Sort( o , ( a , b ) => y[a] != y[b] ? y[b].CompareTo( y[a] ) : a.CompareTo( b ) );
        double[] w = new double[n]; for ( int i = 0; i < n; i++ ) w[i] = 1;
        double big = 1;
        foreach ( int i in o ) {
            if ( y[i] <= 0 ) continue;
            int x = i % N , z = i / N , b = -1; double l = 0;
            for ( int d = 0; d < 8; d++ ) {
                int X = x + DX[d] , Z = z + DZ[d];
                if ( X < 0 || Z < 0 || X >= N || Z >= N ) continue;
                double e = ( y[i] - y[Z * N + X] ) / ( d % 2 == 1 ? 1.41421356 : 1 );
                if ( e > l ) { l = e; b = Z * N + X; }
            }
            if ( b >= 0 ) { w[b] += w[i]; if ( y[b] > 0 ) big = Max( big , w[b] ); }
        }
        for ( int i = 0; i < n; i++ ) if ( y[i] > 0 ) wet[i] = .8 * Sm( .10 , .35 , w[i] / big );
    }

    // the things that can be looked for
    static readonly int[] IS = { (int)Thing.Water , (int)Thing.Shelter , (int)Thing.Flowers , -1 , (int)Thing.Shelter , (int)Thing.ANest , (int)Thing.ShinyThings , (int)Thing.APerch , (int)Thing.Food , (int)Thing.RisingAir };
    void Find()
    {
        foreach ( LandMark m in marks ) if ( !m.quiet && IS[(int)m.what] >= 0 ) things.Add( new LandThing { what = (Thing)IS[(int)m.what] , x = m.x , z = m.z , r = m.r } );
        for ( int z = 1; z < N - 1; z += 3 ) for ( int x = 1; x < N - 1; x += 3 ) {
            int a = -1 , b = -1 , d = -1;
            for ( int k = 0; k < 9; k++ ) {
                int i = ( z + k / 3 ) * N + Math.Min( N - 1 , x + k % 3 );
                if ( i >= N * N ) continue;
                if ( wet[i] > .5 && ( a < 0 || wet[i] > wet[a] ) ) a = i;
                double u = F[CLIFFS][i] * .5 + F[WIND][i];
                if ( y[i] > 0 && u > .95 && ( b < 0 || u > F[CLIFFS][b] * .5 + F[WIND][b] ) ) b = i;
                if ( y[i] > 0 && F[WIND][i] < -.42 && ( d < 0 || F[WIND][i] < F[WIND][d] ) ) d = i;
            }
            if ( a >= 0 ) Add( Thing.Water , a , cell );
            if ( b >= 0 ) Add( Thing.RisingAir , b , cell * 1.5 );
            if ( d >= 0 ) Add( Thing.Shelter , d , cell );
        }
    }
    void Add( Thing w , int i , double r ) { things.Add( new LandThing { what = w , x = ( i % N + .5 ) * cell , z = ( i / N + .5 ) * cell , r = r } ); }
}
}
