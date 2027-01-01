using System;
using System.Collections.Generic;
using UnityEngine;

namespace Plants
{
// A mesh as plain lists , for making a plant out of any model ( PlantMaker ): cut finer , see-through bits cut out , or made of fewer
// triangles. ( Nothing in here needs Unity running , so it can be tested without. )
public class PlantMesh
{
    public List<Vector3> at = new List<Vector3>() , up = new List<Vector3>();
    public List<Vector2> uv = new List<Vector2>();
    public List<Color>   color = new List<Color>();
    public List<int>     tris = new List<int>();
    public int Triangles => tris.Count / 3;

    public void Add( PlantMesh o )
    {
        int n = at.Count;
        at.AddRange( o.at ); up.AddRange( o.up ); uv.AddRange( o.uv ); color.AddRange( o.color );
        foreach ( int i in o.tris ) tris.Add( n + i );
    }

    int Copy( int i ) { at.Add( at[i] ); up.Add( up[i] ); uv.Add( uv[i] ); color.Add( color[i] ); return at.Count - 1; }

    // Every triangle in four , until there are about this many. So a texture has more corners to be kept in
    public void Finer( int most )
    {
        while ( Triangles > 0 && Triangles * 4 <= most ) {
            var mid = new Dictionary<long , int>(); var to = new List<int>( tris.Count * 4 );
            int Mid( int a , int b ) {
                long k = a < b ? ( (long)a << 32 ) | (uint)b : ( (long)b << 32 ) | (uint)a;
                if ( mid.TryGetValue( k , out int m ) ) return m;
                at.Add( ( at[a] + at[b] ) * .5f ); up.Add( ( up[a] + up[b] ).normalized ); uv.Add( ( uv[a] + uv[b] ) * .5f ); color.Add( ( color[a] + color[b] ) * .5f );
                return mid[k] = at.Count - 1;
            }
            for ( int t = 0; t < tris.Count; t += 3 ) {
                int a = tris[t] , b = tris[t + 1] , c = tris[t + 2] , ab = Mid( a , b ) , bc = Mid( b , c ) , ca = Mid( c , a );
                to.AddRange( new[] { a , ab , ca , ab , b , bc , ca , bc , c , ab , bc , ca } );
            }
            tris = to;
        }
    }

    // The colors out of a picture. Each corner looks a little towards the middle of its triangles , so it doesn't catch the color next door.
    // cut: triangles where the picture is see-through go
    public void Paint( Func<Vector2 , Color> picture , bool cut )
    {
        var mid = new Vector2[at.Count]; var n = new int[at.Count];
        for ( int t = 0; t < tris.Count; t += 3 ) {
            Vector2 m = ( uv[tris[t]] + uv[tris[t + 1]] + uv[tris[t + 2]] ) / 3f;
            for ( int k = 0; k < 3; k++ ) { mid[tris[t + k]] += m; n[tris[t + k]]++; }
        }
        for ( int i = 0; i < at.Count; i++ ) if ( n[i] > 0 ) { Color p = picture( Vector2.Lerp( uv[i] , mid[i] / n[i] , .15f ) ) , c = color[i]; color[i] = new Color( c.r * p.r , c.g * p.g , c.b * p.b , 1f ); }
        if ( !cut ) return;
        var to = new List<int>();
        for ( int t = 0; t < tris.Count; t += 3 ) if ( picture( ( uv[tris[t]] + uv[tris[t + 1]] + uv[tris[t + 2]] ) / 3f ).a > .5f ) { to.Add( tris[t] ); to.Add( tris[t + 1] ); to.Add( tris[t + 2] ); }
        if ( to.Count > 0 ) tris = to;
        Tidy();
    }

    // Leaves out the corners nobody uses
    public void Tidy()
    {
        var where = new int[at.Count]; for ( int i = 0; i < where.Length; i++ ) where[i] = -1;
        var o = new PlantMesh();
        foreach ( int i in tris ) {
            if ( where[i] < 0 ) { where[i] = o.at.Count; o.at.Add( at[i] ); o.up.Add( up[i] ); o.uv.Add( uv[i] ); o.color.Add( color[i] ); }
            o.tris.Add( where[i] );
        }
        at = o.at; up = o.up; uv = o.uv; color = o.color; tris = o.tris;
    }

    // ── Fewer triangles ──────────────────────────────────────────────────────────────────────────
    // Something made of many loose bits , like brush strokes and leaves , loses its smallest ones and the rest get a bit bigger to make
    // up for it. Something in one piece gets coarser.
    public PlantMesh Fewer( int most )
    {
        if ( Triangles <= most ) return this;
        PlantMesh m = this;
        int[] bit = Bits( out int bits );
        if ( bits >= 24 ) m = Drop( bit , bits , most );
        // ( the big bits can be too fine all by themselves )
        return m.Triangles > most * 1.15f ? m.Coarser( most ) : m;
    }

    // which loose bit every corner belongs to. Corners in the same place are the same corner
    int[] Bits( out int bits )
    {
        var of = new int[at.Count]; for ( int i = 0; i < of.Length; i++ ) of[i] = i;
        int Top( int i ) { while ( of[i] != i ) i = of[i] = of[of[i]]; return i; }
        var same = new Dictionary<Vector3 , int>();
        for ( int i = 0; i < of.Length; i++ ) if ( same.TryGetValue( at[i] , out int f ) ) of[Top( i )] = Top( f ); else same[at[i]] = i;
        for ( int t = 0; t < tris.Count; t += 3 ) { of[Top( tris[t] )] = Top( tris[t + 1] ); of[Top( tris[t + 1] )] = Top( tris[t + 2] ); }
        var name = new Dictionary<int , int>(); var to = new int[of.Length];
        foreach ( int i in tris ) { int r = Top( i ); if ( !name.TryGetValue( r , out int k ) ) name[r] = k = name.Count; to[i] = k; }
        bits = name.Count;
        return to;
    }

    PlantMesh Drop( int[] bit , int bits , int most )
    {
        var area = new float[bits]; var count = new int[bits]; var mid = new Vector3[bits]; float all = 0f , kept = 0f;
        for ( int t = 0; t < tris.Count; t += 3 ) {
            int b = bit[tris[t]]; Vector3 p = at[tris[t]] , q = at[tris[t + 1]] , r = at[tris[t + 2]];
            float a = Vector3.Cross( q - p , r - p ).magnitude * .5f + 1e-12f;
            area[b] += a; count[b]++; mid[b] += ( p + q + r ) / 3f * a; all += a;
        }
        var order = new int[bits]; for ( int i = 0; i < bits; i++ ) order[i] = i;
        Array.Sort( order , ( a , b ) => area[b].CompareTo( area[a] ) );
        var keep = new bool[bits]; int n = 0;
        foreach ( int b in order ) if ( n + count[b] <= most || n == 0 ) { keep[b] = true; n += count[b]; kept += area[b]; }
        float grow = Mathf.Min( 1.5f , Mathf.Sqrt( all / kept ) ) , widest = 0f;
        foreach ( int b in order ) widest = Mathf.Max( widest , area[b] );
        var m = new PlantMesh();
        for ( int i = 0; i < at.Count; i++ ) {
            int b = bit[i];
            // the trunk and other big bits stay as they are
            Vector3 c = mid[b] / Mathf.Max( area[b] , 1e-12f ); float g = Mathf.Lerp( grow , 1f , Mathf.Sqrt( area[b] / widest ) );
            m.at.Add( area[b] > 0f ? c + ( at[i] - c ) * g : at[i] ); m.up.Add( up[i] ); m.uv.Add( uv[i] ); m.color.Add( color[i] );
        }
        for ( int t = 0; t < tris.Count; t += 3 ) if ( keep[bit[tris[t]]] ) { m.tris.Add( tris[t] ); m.tris.Add( tris[t + 1] ); m.tris.Add( tris[t + 2] ); }
        m.Tidy();
        return m;
    }

    PlantMesh Coarser( int most )
    {
        Vector3 lo = at[0] , hi = at[0]; foreach ( Vector3 p in at ) { lo = Vector3.Min( lo , p ); hi = Vector3.Max( hi , p ); }
        float big = Mathf.Max( ( hi - lo ).magnitude , 1e-6f ) , few = 2f , many = 512f; PlantMesh best = null;
        for ( int i = 0; i < 11; i++ ) {
            float n = Mathf.Sqrt( few * many ); PlantMesh m = Boxes( lo , big / n );
            if ( m.Triangles > most ) many = n; else { few = n; if ( m.Triangles > 0 ) best = m; }
        }
        return best ?? this;
    }

    // all corners in one little box become one. Two sides of something thin stay two
    PlantMesh Boxes( Vector3 lo , float side )
    {
        var box = new Dictionary<( int , int , int , int ) , int>(); var to = new int[at.Count]; var n = new List<int>(); var m = new PlantMesh();
        for ( int i = 0; i < at.Count; i++ ) {
            Vector3 p = ( at[i] - lo ) / side , u = up[i]; float ax = Mathf.Abs( u.x ) , ay = Mathf.Abs( u.y ) , az = Mathf.Abs( u.z );
            int way = ay >= ax && ay >= az ? u.y > 0f ? 0 : 1 : ax >= az ? u.x > 0f ? 2 : 3 : u.z > 0f ? 4 : 5;
            var k = ( Mathf.FloorToInt( p.x ) , Mathf.FloorToInt( p.y ) , Mathf.FloorToInt( p.z ) , way );
            if ( !box.TryGetValue( k , out int b ) ) { box[k] = b = n.Count; n.Add( 0 ); m.at.Add( Vector3.zero ); m.up.Add( Vector3.zero ); m.uv.Add( uv[i] ); m.color.Add( new Color( 0f , 0f , 0f , 0f ) ); }
            to[i] = b; n[b]++; m.at[b] += at[i]; m.up[b] += u; m.color[b] += color[i];
        }
        for ( int b = 0; b < n.Count; b++ ) { m.at[b] /= n[b]; m.up[b] = m.up[b].normalized; m.color[b] /= n[b]; }
        // the sides of one box meet , or there'd be cracks between them
        var meet = new Dictionary<( int , int , int ) , ( Vector3 sum , int n )>(); var of = new ( int , int , int )[n.Count];
        foreach ( var k in box ) { var c = ( k.Key.Item1 , k.Key.Item2 , k.Key.Item3 ); of[k.Value] = c; meet.TryGetValue( c , out var s ); meet[c] = ( s.sum + m.at[k.Value] * n[k.Value] , s.n + n[k.Value] ); }
        for ( int b = 0; b < n.Count; b++ ) { var s = meet[of[b]]; m.at[b] = s.sum / s.n; }
        var had = new HashSet<( Vector3 , Vector3 , Vector3 )>();
        for ( int t = 0; t < tris.Count; t += 3 ) {
            int a = to[tris[t]] , b = to[tris[t + 1]] , c = to[tris[t + 2]]; Vector3 p = m.at[a] , q = m.at[b] , r = m.at[c];
            if ( p == q || q == r || r == p ) continue;
            if ( !had.Add( ( p , q , r ) ) || had.Contains( ( q , r , p ) ) || had.Contains( ( r , p , q ) ) ) continue;
            m.tris.Add( a ); m.tris.Add( b ); m.tris.Add( c );
        }
        m.Tidy();
        return m;
    }

    // Stands it on its foot and makes it this many units tall. foot: from below , where its zero is
    public void Stand( Vector3 foot , float scale )
    {
        for ( int i = 0; i < at.Count; i++ ) at[i] = ( at[i] - foot ) * scale;
    }

    public void Box( out Vector3 lo , out Vector3 hi )
    {
        lo = Vector3.one * 1e9f; hi = -lo;
        foreach ( int i in tris ) { lo = Vector3.Min( lo , at[i] ); hi = Vector3.Max( hi , at[i] ); }
    }
}
}
