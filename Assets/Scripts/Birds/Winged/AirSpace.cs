using System;
using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// The air in a place with walls: a cave, a hall full of columns, a canyon, an arch.
//
// It's a box of small cells, and each cell knows how far it is to the nearest solid thing. That one number is
// enough to fly by: it says how much room there is, which way is away from the wall, and ( by stepping along a
// line ) how far you can go before you hit something. No raycasts, so asking is the same price for a flat wall
// or a million triangles, and any bird can use it, in air or under water.

public class AirSpace
{
    public Vector3 min;
    public float   cell = 1f;
    public int     nx;
    public int     ny;
    public int     nz;
    public float[] far;          // units to the nearest solid. Under 0 = inside it

    public AirSpace( Vector3 from , Vector3 size , float cellSize )
    {
        min  = from;
        cell = cellSize;
        nx   = Mathf.CeilToInt( size.x / cellSize ) + 1;
        ny   = Mathf.CeilToInt( size.y / cellSize ) + 1;
        nz   = Mathf.CeilToInt( size.z / cellSize ) + 1;
        far  = new float[nx * ny * nz];
    }

    public int     At( int i , int j , int k )    => ( k * ny + j ) * nx + i;
    public Vector3 Point( int i , int j , int k ) => new Vector3( min.x + i * cell , min.y + j * cell , min.z + k * cell );

    public bool Holds( Vector3 p )
    {
        return p.x >= min.x && p.y >= min.y && p.z >= min.z
            && p.x <= min.x + ( nx - 1 ) * cell && p.y <= min.y + ( ny - 1 ) * cell && p.z <= min.z + ( nz - 1 ) * cell;
    }

    // From a formula that already knows distances.
    public void Fill( Func<Vector3 , float> solid )
    {
        for ( int k = 0; k < nz; k++ ) for ( int j = 0; j < ny; j++ ) for ( int i = 0; i < nx; i++ ) far[At( i , j , k )] = solid( Point( i , j , k ) );
    }

    // From cells that are only marked solid ( 1 ) or open ( 0 ), which is all a scene's colliders can say.
    // Turns the marks into distances, exactly, one direction at a time.
    public void FromMarks( float[] solid )
    {
        const float BIG = 1e7f;
        int     n    = nx * ny * nz;
        float[] to   = new float[n];     // squared cells to the nearest solid
        float[] from = new float[n];     // squared cells to the nearest open
        for ( int i = 0; i < n; i++ ) { to[i] = solid[i] > .5f ? 0f : BIG; from[i] = solid[i] > .5f ? BIG : 0f; }
        Sweep( to );
        Sweep( from );
        for ( int i = 0; i < n; i++ ) far[i] = ( Mathf.Sqrt( to[i] ) - Mathf.Sqrt( from[i] ) + ( solid[i] > .5f ? .5f : -.5f ) ) * cell;
    }

    void Sweep( float[] d )
    {
        for ( int k = 0; k < nz; k++ ) for ( int j = 0; j < ny; j++ ) Line( d , At( 0 , j , k ) , 1 , nx );
        for ( int k = 0; k < nz; k++ ) for ( int i = 0; i < nx; i++ ) Line( d , At( i , 0 , k ) , nx , ny );
        for ( int j = 0; j < ny; j++ ) for ( int i = 0; i < nx; i++ ) Line( d , At( i , j , 0 ) , nx * ny , nz );
    }

    // Lower envelope of parabolas ( Felzenszwalb and Huttenlocher ).
    void Line( float[] d , int start , int step , int n )
    {
        float[] f = new float[n];
        int[]   v = new int[n];
        float[] z = new float[n + 1];
        for ( int q = 0; q < n; q++ ) f[q] = d[start + q * step];
        int a = 0;
        v[0] = 0; z[0] = -1e9f; z[1] = 1e9f;
        for ( int q = 1; q < n; q++ ) {
            float s = Meet( f , q , v[a] );
            while ( s <= z[a] ) { a--; s = Meet( f , q , v[a] ); }
            a++;
            v[a] = q; z[a] = s; z[a + 1] = 1e9f;
        }
        a = 0;
        for ( int q = 0; q < n; q++ ) {
            while ( z[a + 1] < q ) a++;
            d[start + q * step] = ( q - v[a] ) * ( q - v[a] ) + f[v[a]];
        }
    }

    static float Meet( float[] f , int q , int p ) => ( f[q] + q * q - f[p] - p * p ) / ( 2f * q - 2f * p );

    // Room to the nearest solid thing. 99 outside the box.
    public float Room( Vector3 p )
    {
        float x = ( p.x - min.x ) / cell;
        float y = ( p.y - min.y ) / cell;
        float z = ( p.z - min.z ) / cell;
        if ( x < 0f || y < 0f || z < 0f || x >= nx - 1 || y >= ny - 1 || z >= nz - 1 ) return 99f;
        int   i = (int)x;
        int   j = (int)y;
        int   k = (int)z;
        float a = x - i;
        float b = y - j;
        float c = z - k;
        int   o = At( i , j , k );
        int   m = nx * ny;
        float e = ( far[o] * ( 1f - a ) + far[o + 1] * a ) * ( 1f - b ) + ( far[o + nx] * ( 1f - a ) + far[o + nx + 1] * a ) * b;
        o += m;
        float g = ( far[o] * ( 1f - a ) + far[o + 1] * a ) * ( 1f - b ) + ( far[o + nx] * ( 1f - a ) + far[o + nx + 1] * a ) * b;
        return e * ( 1f - c ) + g * c;
    }

    // Which way is away from the nearest wall.
    public Vector3 Away( Vector3 p )
    {
        float h = cell * .6f;
        Vector3 g = new Vector3( Room( new Vector3( p.x + h , p.y , p.z ) ) - Room( new Vector3( p.x - h , p.y , p.z ) ) ,
                                 Room( new Vector3( p.x , p.y + h , p.z ) ) - Room( new Vector3( p.x , p.y - h , p.z ) ) ,
                                 Room( new Vector3( p.x , p.y , p.z + h ) ) - Room( new Vector3( p.x , p.y , p.z - h ) ) );
        float m = g.magnitude;
        return m > .0001f && m < 50f ? g / m : new Vector3( 0f , 1f , 0f );
    }

    // How far something this fat can go this way before it touches.
    public float Clear( Vector3 from , Vector3 dir , float fat , float max )
    {
        float t = 0f;
        for ( int i = 0; i < 24; i++ ) {
            float d = Room( from + dir * t ) - fat;
            if ( d < .04f ) return t;
            t += Mathf.Max( d , cell * .35f );
            if ( t >= max ) return max;
        }
        return Mathf.Min( t , max );
    }

    public bool Sees( Vector3 from , Vector3 to , float fat )
    {
        Vector3 d = to - from;
        float   l = d.magnitude;
        return l < .01f || Clear( from , d / l , fat , l ) >= l - .01f;
    }

    // Places to hang: solid right above, open air below, not all next to each other. Works in any cave.
    public List<Vector3> Ceilings( float below , float apart , Vector3 near , float reach , Dice dice , int most )
    {
        List<Vector3> found = new List<Vector3>();
        for ( int tries = 0; tries < most * 60 && found.Count < most; tries++ ) {
            Vector3 p = new Vector3( near.x + ( dice.Next() * 2f - 1f ) * reach , near.y , near.z + ( dice.Next() * 2f - 1f ) * reach );
            if ( Room( p ) < .5f ) continue;
            // up until it touches
            float h = Clear( p , new Vector3( 0f , 1f , 0f ) , .02f , 60f );
            if ( h >= 60f ) continue;
            p.y += h;
            Vector3 n = Away( p );
            if ( n.y > -.45f || Room( p + new Vector3( 0f , -below , 0f ) ) < below * .45f ) continue;
            bool close = false;
            foreach ( Vector3 q in found ) if ( ( q - p ).sqrMagnitude < apart * apart ) close = true;
            if ( !close ) found.Add( p );
        }
        return found;
    }
}

// The way to somewhere from everywhere: out of the cave, back to the nests. Worked out once per destination,
// by flooding the open air outward from it, and then every bird just goes downhill. It keeps to the middle of
// tunnels because tight places count as longer.

public class AirWay
{
    readonly AirSpace air;
    readonly int   step;
    readonly int   mx;
    readonly int   my;
    readonly int   mz;
    readonly float size;
    readonly float fat;
    readonly float[] left;       // how far there still is to go. -1 = can't get there
    readonly int[]   heap;
    readonly float[] cost;
    int count;

    public AirWay( AirSpace space , float fatness , int every )
    {
        air  = space;
        step = every;
        fat  = fatness;
        size = space.cell * every;
        mx   = (int)( ( space.nx - 1f ) / every ) + 1;
        my   = (int)( ( space.ny - 1f ) / every ) + 1;
        mz   = (int)( ( space.nz - 1f ) / every ) + 1;
        left = new float[mx * my * mz];
        heap = new int[mx * my * mz * 4 + 8];
        cost = new float[mx * my * mz * 4 + 8];
        for ( int i = 0; i < left.Length; i++ ) left[i] = -1f;
    }

    int     Cell( int i , int j , int k )   => ( k * my + j ) * mx + i;
    Vector3 Middle( int i , int j , int k ) => new Vector3( air.min.x + i * size , air.min.y + j * size , air.min.z + k * size );
    float   RoomAt( int i , int j , int k ) => air.far[air.At( i * step , j * step , k * step )];

    void Push( int c , float d )
    {
        int i = count;
        count++;
        while ( i > 0 ) {
            int up = ( i - 1 ) >> 1;
            if ( cost[up] <= d ) break;
            heap[i] = heap[up]; cost[i] = cost[up];
            i = up;
        }
        heap[i] = c; cost[i] = d;
    }

    void Pop()
    {
        count--;
        int   c = heap[count];
        float d = cost[count];
        int   i = 0;
        while ( true ) {
            int a = i * 2 + 1;
            if ( a >= count ) break;
            if ( a + 1 < count && cost[a + 1] < cost[a] ) a++;
            if ( cost[a] >= d ) break;
            heap[i] = heap[a]; cost[i] = cost[a];
            i = a;
        }
        heap[i] = c; cost[i] = d;
    }

    public void To( Vector3 goal )
    {
        int i = Mathf.FloorToInt( ( goal.x - air.min.x ) / size + .5f );
        int j = Mathf.FloorToInt( ( goal.y - air.min.y ) / size + .5f );
        int k = Mathf.FloorToInt( ( goal.z - air.min.z ) / size + .5f );
        if ( i < 0 || j < 0 || k < 0 || i >= mx || j >= my || k >= mz ) return;
        Push( Cell( i , j , k ) , 0f );
    }

    public void Flood()
    {
        while ( count > 0 ) {
            int   c = heap[0];
            float d = cost[0];
            Pop();
            if ( left[c] >= 0f ) continue;
            left[c] = d;
            int i = c % mx;
            int k = (int)( (float)c / ( mx * my ) );
            int j = (int)( (float)( c - k * mx * my ) / mx );
            for ( int z = -1; z <= 1; z++ ) for ( int y = -1; y <= 1; y++ ) for ( int x = -1; x <= 1; x++ ) {
                int a = i + x;
                int b = j + y;
                int e = k + z;
                if ( a < 0 || b < 0 || e < 0 || a >= mx || b >= my || e >= mz ) continue;
                int o = Cell( a , b , e );
                if ( left[o] >= 0f ) continue;
                float r = RoomAt( a , b , e );
                if ( r < fat ) continue;
                Push( o , d + Mathf.Sqrt( x * x + y * y + z * z ) * size * ( 1f + 1.6f * Mathf.Exp( -( r - fat ) / 1.6f ) ) );
            }
        }
    }

    public float Left( Vector3 p )
    {
        int c = Nearest( p );
        return c < 0 ? -1f : left[c];
    }

    int Nearest( Vector3 p )
    {
        int i = Mathf.FloorToInt( ( p.x - air.min.x ) / size );
        int j = Mathf.FloorToInt( ( p.y - air.min.y ) / size );
        int k = Mathf.FloorToInt( ( p.z - air.min.z ) / size );
        int   best  = -1;
        float close = 1e9f;
        for ( int z = 0; z <= 1; z++ ) for ( int y = 0; y <= 1; y++ ) for ( int x = 0; x <= 1; x++ ) {
            int a = i + x;
            int b = j + y;
            int e = k + z;
            if ( a < 0 || b < 0 || e < 0 || a >= mx || b >= my || e >= mz ) continue;
            int o = Cell( a , b , e );
            if ( left[o] < 0f ) continue;
            float d = ( Middle( a , b , e ) - p ).sqrMagnitude;
            if ( d < close ) { close = d; best = o; }
        }
        return best;
    }

    // Somewhere further along the way that you can see from here. Fly at it and you cut the corners like a bird does.
    // Gives back p itself when you've arrived or there is no way.
    public Vector3 Next( Vector3 p , float reach )
    {
        int c = Nearest( p );
        if ( c < 0 ) return p;
        Vector3 good = p;
        for ( int s = 0; s < 14; s++ ) {
            int i = c % mx;
            int k = (int)( (float)c / ( mx * my ) );
            int j = (int)( (float)( c - k * mx * my ) / mx );
            int   to   = -1;
            float best = left[c];
            for ( int z = -1; z <= 1; z++ ) for ( int y = -1; y <= 1; y++ ) for ( int x = -1; x <= 1; x++ ) {
                int a = i + x;
                int b = j + y;
                int e = k + z;
                if ( a < 0 || b < 0 || e < 0 || a >= mx || b >= my || e >= mz ) continue;
                int o = Cell( a , b , e );
                if ( left[o] >= 0f && left[o] < best ) { best = left[o]; to = o; }
            }
            if ( to < 0 ) break;
            c = to;
            i = c % mx;
            k = (int)( (float)c / ( mx * my ) );
            j = (int)( (float)( c - k * mx * my ) / mx );
            Vector3 q = Middle( i , j , k );
            if ( s > 0 && !air.Sees( p , q , fat * .6f ) ) break;
            good = q;
            if ( ( q - p ).magnitude > reach ) break;
        }
        return good;
    }
}
}
