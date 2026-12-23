using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

/*
 * Quill GPU Bake : a painting cut up for QuillGPURenderer ( Trello "Quill GPU 1 : Bake" ).
 *
 *   stroke  -> segments of at most maxSegmentPoints painted points , sharing their end points
 *              ( a long stroke culls + LODs in pieces )
 *   segment -> its own bounds , its stroke's size ( a stroke drops out as a whole ) and lodCount sets of
 *              points to draw : LOD 0 keeps every point that's more than lod0Error off the line between its
 *              neighbours , each LOD after doubles that error ( Douglas Peucker : curves keep their points ,
 *              straight runs lose them ). The LODs nest , so they never crack against each other
 *   cluster -> ClusterSize segments next to each other ( morton order ) with their own bounds : one GPU thread
 *              group culls the cluster , then each thread one of its segments
 *   bvh     -> clusters paired up level by level to one root ( drawn by Quill Debug , the GPU only walks
 *              clusters -> segments for now )
 *
 * Only point indices into the QuillStrokes get saved ( small asset ) : QuillGPURenderer makes the
 * triangles from them when it loads.
 */
public class QuillGPUBake : ScriptableObject
{
    public const int ClusterSize = 64; // = numthreads in QuillGPUCull.compute
    public const int Version = 0;      // bump when Build or QuillGPUCollision changes : every .gpstrokes with GPU Bake on bakes again

    // GPU layouts : 32 bytes each
    [StructLayout( LayoutKind.Sequential )]
    public struct Segment
    {
        public Vector3 center;
        public float   strokeSize; // its whole stroke's bounds diagonal
        public Vector3 extents;
        public int     stroke;
    }

    [StructLayout( LayoutKind.Sequential )]
    public struct Cluster
    {
        public Vector3 center;
        public float   maxStrokeSize;
        public Vector3 extents;
        public int     segmentStart; // its segments are [ segmentStart , segmentStart + ClusterSize ) ( the last one fewer )
    }

    [Serializable]
    public struct Node
    {
        public Vector3 center, extents;
    }

    public QuillStrokes source;
    public int    lodCount;
    public float[] lodError;   // meters each LOD may be off by
    public int[]  lodRadial;   // sides around a tube at each LOD
    public float  ellipseFlatten;
    public float  radius;
    public int    strokeCount, segmentCount, clusterCount, keptPoints;
    public Bounds bounds;

    // packed ( one hex line each in the asset )
    public byte[] segmentBytes;      // Segment per segment , cluster ordered
    public byte[] clusterBytes;      // Cluster per cluster
    public byte[] segmentPointBytes; // int x 4 per segment : first , last painted point ( into the QuillStrokes ) , stroke first , stroke last
    public byte[] lodStartBytes;     // int per segment * lodCount + lod : where its points start in kept ( one extra at the end )
    public byte[] keptBytes;         // int painted point indices , every segment's LODs back to back

    public Mesh collisionMesh;   // for a MeshCollider ( QuillGPUCollision ) , kept inside this asset
    public QuillGPUCollision.Settings collisionSettings;

    public Node[] nodes;         // bvh , leaves first ( one per cluster ) then each level up
    public int[]  levelStarts;   // level l = nodes[ levelStarts[l] .. levelStarts[l + 1] )

    public int LevelCount => levelStarts == null ? 0 : levelStarts.Length - 1;

    public Segment[] Segments() => Cast<Segment>( segmentBytes );
    public Cluster[] Clusters() => Cast<Cluster>( clusterBytes );
    public int[] SegmentPoints() => Cast<int>( segmentPointBytes );
    public int[] LodStarts() => Cast<int>( lodStartBytes );
    public int[] Kept() => Cast<int>( keptBytes );

    static T[] Cast<T>( byte[] b ) where T : struct => b == null ? new T[0] : MemoryMarshal.Cast<byte , T>( b ).ToArray();
    static byte[] Bytes<T>( T[] a ) where T : struct => MemoryMarshal.AsBytes( a.AsSpan() ).ToArray();


    /*
        Building
    */

    [Serializable]
    public struct Settings
    {
        public int   maxSegmentPoints, lodCount;
        public float lod0Error;
        public int   nearRadial, farRadial;
        public float radius, ellipseFlatten;
    }

    public void Build( QuillStrokes q , Settings s )
    {
        source = q;
        lodCount = Mathf.Clamp( s.lodCount , 1 , 10 );
        radius = s.radius;
        ellipseFlatten = s.ellipseFlatten;
        lodError = new float[lodCount];
        lodRadial = new int[lodCount];

        for ( int l = 0; l < lodCount; l++ ) {
            lodError[l] = s.lod0Error * ( 1 << l );
            float t = lodCount == 1 ? 0 : (float)l / ( lodCount - 1 );
            lodRadial[l] = Mathf.Max( 3 , Mathf.RoundToInt( Mathf.Lerp( s.nearRadial , s.farRadial , t ) ) );
        }

        var segs = new List<Segment>();
        var points = new List<int>();          // 4 per segment
        var segKept = new List<List<int>[]>(); // per segment , per LOD
        var significance = new float[q.positions.Length];
        int maxSeg = Mathf.Max( 2 , s.maxSegmentPoints );
        strokeCount = 0;

        for ( int st = 0; st < q.StrokeCount; st++ ) {
            int first = q.strokeStarts[st];
            int count = q.strokeCounts[st];
            if ( count < 2 ) continue;
            int last = first + count - 1;
            strokeCount++;

            // the stroke's own box : everything in it drops out together when it gets small on screen
            var sb = new Bounds( q.positions[first] , Vector3.zero );
            float maxW = 0;
            for ( int i = first; i <= last; i++ ) {
                sb.Encapsulate( q.positions[i] );
                maxW = Mathf.Max( maxW , q.widths[i] );
            }
            float strokeSize = sb.size.magnitude + maxW * 2 * radius;

            for ( int a = first; a < last; ) {
                int b = Mathf.Min( a + maxSeg - 1 , last );

                // how far off each point is from the line without it ( nested : never more than its parent's )
                significance[a] = significance[b] = float.MaxValue;
                Significance( q , a , b , float.MaxValue , significance );

                var lods = new List<int>[lodCount];
                for ( int l = 0; l < lodCount; l++ ) {
                    lods[l] = new List<int>();
                    for ( int i = a; i <= b; i++ ) {
                        if ( significance[i] > lodError[l] ) lods[l].Add( i );
                    }
                }

                var bb = new Bounds( q.positions[a] , Vector3.zero );
                float w = 0;
                for ( int i = a; i <= b; i++ ) {
                    bb.Encapsulate( q.positions[i] );
                    w = Mathf.Max( w , q.widths[i] );
                }
                bb.Expand( w * 2 * radius );

                segs.Add( new Segment { center = bb.center , extents = bb.extents , strokeSize = strokeSize , stroke = st } );
                points.Add( a ); points.Add( b ); points.Add( first ); points.Add( last );
                segKept.Add( lods );
                a = b;
            }
        }

        // morton order : segments next to each other in space end up next to each other in the list
        bounds = new Bounds( segs.Count > 0 ? segs[0].center : Vector3.zero , Vector3.zero );
        foreach (var sg in segs) bounds.Encapsulate( new Bounds( sg.center , sg.extents * 2 ) );

        var order = new int[segs.Count];
        var keys = new ulong[segs.Count];
        for ( int i = 0; i < segs.Count; i++ ) {
            order[i] = i;
            keys[i] = Morton( bounds , segs[i].center );
        }
        Array.Sort( keys , order );

        segmentCount = segs.Count;
        var sorted = new Segment[segmentCount];
        var segmentPoints = new int[segmentCount * 4];
        var lodStarts = new int[segmentCount * lodCount + 1];
        var keptList = new List<int>();

        for ( int i = 0; i < segmentCount; i++ ) {
            int o = order[i];
            sorted[i] = segs[o];
            for ( int k = 0; k < 4; k++ ) segmentPoints[i * 4 + k] = points[o * 4 + k];

            for ( int l = 0; l < lodCount; l++ ) {
                lodStarts[i * lodCount + l] = keptList.Count;
                keptList.AddRange( segKept[o][l] );
            }
        }

        lodStarts[segmentCount * lodCount] = keptList.Count;
        keptPoints = keptList.Count;
        segmentPointBytes = Bytes( segmentPoints );
        lodStartBytes = Bytes( lodStarts );
        keptBytes = Bytes( keptList.ToArray() );

        // clusters : every ClusterSize segments
        clusterCount = ( segmentCount + ClusterSize - 1 ) / ClusterSize;
        var clusters = new Cluster[clusterCount];
        var leaves = new Bounds[clusterCount];

        for ( int c = 0; c < clusterCount; c++ ) {
            int from = c * ClusterSize, to = Mathf.Min( from + ClusterSize , segmentCount );
            var cb = new Bounds( sorted[from].center , sorted[from].extents * 2 );
            float maxSize = 0;
            for ( int i = from; i < to; i++ ) {
                cb.Encapsulate( new Bounds( sorted[i].center , sorted[i].extents * 2 ) );
                maxSize = Mathf.Max( maxSize , sorted[i].strokeSize );
            }

            clusters[c] = new Cluster { center = cb.center , extents = cb.extents , maxStrokeSize = maxSize , segmentStart = from };
            leaves[c] = cb;
        }

        segmentBytes = Bytes( sorted );
        clusterBytes = Bytes( clusters );
        BuildBvh( leaves );
    }

    // Douglas Peucker , but every point gets the error it would leave behind instead of being kept / dropped
    static void Significance( QuillStrokes q , int a , int b , float parent , float[] sig )
    {
        if ( b - a < 2 ) return;

        Vector3 pa = q.positions[a], pb = q.positions[b];
        float wa = q.widths[a], wb = q.widths[b];
        Vector3 ab = pb - pa;
        float len2 = Mathf.Max( 1e-12f , ab.sqrMagnitude );
        int worst = a + 1;
        float worstD = -1;

        for ( int i = a + 1; i < b; i++ ) {
            float t = Mathf.Clamp01( Vector3.Dot( q.positions[i] - pa , ab ) / len2 );
            float d = Vector3.Distance( q.positions[i] , pa + ab * t ) + Mathf.Abs( q.widths[i] - Mathf.Lerp( wa , wb , t ) );
            if ( d > worstD ) { worstD = d; worst = i; }
        }

        float s = Mathf.Min( worstD , parent );
        sig[worst] = s;
        Significance( q , a , worst , s , sig );
        Significance( q , worst , b , s , sig );
    }

    static ulong Morton( Bounds b , Vector3 p )
    {
        Vector3 n = b.size;
        uint x = (uint)( Mathf.Clamp01( ( p.x - b.min.x ) / Mathf.Max( 1e-6f , n.x ) ) * 1023 );
        uint y = (uint)( Mathf.Clamp01( ( p.y - b.min.y ) / Mathf.Max( 1e-6f , n.y ) ) * 1023 );
        uint z = (uint)( Mathf.Clamp01( ( p.z - b.min.z ) / Mathf.Max( 1e-6f , n.z ) ) * 1023 );
        return Spread( x ) | ( Spread( y ) << 1 ) | ( Spread( z ) << 2 );
    }

    static ulong Spread( uint v )
    {
        ulong x = v & 0x3ff;
        x = ( x | ( x << 16 ) ) & 0x30000ff;
        x = ( x | ( x << 8 ) ) & 0x300f00f;
        x = ( x | ( x << 4 ) ) & 0x30c30c3;
        x = ( x | ( x << 2 ) ) & 0x9249249;
        return x;
    }

    // clusters are already in morton order : pairing neighbours up gives a tree that follows space
    void BuildBvh( Bounds[] leaves )
    {
        var all = new List<Node>();
        var starts = new List<int>();
        var level = new List<Bounds>( leaves );

        while ( true ) {
            starts.Add( all.Count );
            foreach (var b in level) all.Add( new Node { center = b.center , extents = b.extents } );
            if ( level.Count <= 1 ) break;

            var up = new List<Bounds>();
            for ( int i = 0; i < level.Count; i += 2 ) {
                var b = level[i];
                if ( i + 1 < level.Count ) b.Encapsulate( level[i + 1] );
                up.Add( b );
            }
            level = up;
        }

        starts.Add( all.Count );
        nodes = all.ToArray();
        levelStarts = starts.ToArray();
    }
}
