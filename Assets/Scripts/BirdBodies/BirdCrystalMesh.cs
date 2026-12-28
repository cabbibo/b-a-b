using System.Collections.Generic;
using UnityEngine;

// Puts the crystals of one bird together into one mesh , so a whole flock of them is a single instanced draw.
// Every corner still knows which crystal it is in and where on the bird that crystal lives ( BirdBodyCore.cginc ).
public static class BirdCrystalMesh
{
    internal struct Cut { public Vector3[] at; public int[] tris; }           // along , across , up
    private static readonly Dictionary<Mesh , Cut> _cuts = new Dictionary<Mesh , Cut>();

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    private static void Forget() { _cuts.Clear(); }

    // the meshes have flat sides , so every corner is in there several times. Once is enough here
    internal static Cut Read( Mesh m )
    {
        Cut c;
        if ( _cuts.TryGetValue( m , out c ) ) return c;
        const float R = BirdCrystalShapesSO.ROUND , TOP = BirdCrystalShapesSO.TOP , LONG = BirdCrystalShapesSO.TOP - BirdCrystalShapesSO.BOTTOM;
        var at = new List<Vector3>(); var known = new Dictionary<Vector3 , int>();
        Vector3[] v = m.vertices; int[] t = m.triangles;
        var to = new int[v.Length];
        for ( int i = 0; i < v.Length; i++ ) {
            int k;
            if ( !known.TryGetValue( v[i] , out k ) ) { k = at.Count; known[v[i]] = k; at.Add( new Vector3( ( TOP - v[i].y ) / LONG , v[i].x / R , v[i].z / R ) ); }
            to[i] = k;
        }
        for ( int i = 0; i < t.Length; i++ ) t[i] = to[t[i]];
        c = new Cut { at = at.ToArray() , tris = t };
        _cuts[m] = c;
        return c;
    }

    // place: where the big crystal is in the bird , so the light inside it can be worked out. half width , length , middle
    public static Mesh Make( string name , List<CrystalPiece> pieces , BirdCrystalShapesSO shapes , out Vector4 place )
    {
        const float R = BirdCrystalShapesSO.ROUND , TOP = BirdCrystalShapesSO.TOP , LONG = BirdCrystalShapesSO.TOP - BirdCrystalShapesSO.BOTTOM;
        var a = new List<Vector4>(); var b = new List<Vector4>(); var c = new List<Vector4>(); var d = new List<Vector4>();
        var rest = new List<Vector3>(); var tint = new List<Color>(); var tris = new List<int>();
        place = new Vector4( 1 , 1 , 0 , 0 );
        int many = 0;

        foreach ( CrystalPiece p in pieces ) {
            Mesh mesh = shapes.Of( p.shape );
            if ( mesh == null ) continue;
            Cut cut = Read( mesh );
            bool back = p.shape == CrystalShape.Blunt , pair = p.part == CrystalPart.Feather || p.part == CrystalPart.Wing || p.part == CrystalPart.Leg;
            if ( p.part == CrystalPart.Gem ) { float l = ( p.from.z - p.to.z ) / LONG; place = new Vector4( p.width / R , l , ( p.from.z + p.to.z ) * .5f - ( TOP + BirdCrystalShapesSO.BOTTOM ) * .5f * l , 0 ); }
            for ( int side = 1; side >= ( pair ? -1 : 1 ); side -= 2 ) {
                int first = a.Count;
                float luck = .17f + .61f * ( many++ % 7 ) / 7f;               // no two glitter alike
                foreach ( Vector3 q in cut.at ) {
                    float v = back ? 1 - q.x : q.x;
                    Vector4 ka , kb , kc;
                    Corner( p , side , v , q.y , q.z , out ka , out kb , out kc );
                    a.Add( ka ); b.Add( kb ); c.Add( kc );
                    d.Add( new Vector4( q.y * R , TOP - v * LONG , q.z * R , luck ) );
                    rest.Add( Vector3.zero ); tint.Add( p.colour );
                }
                foreach ( int t in cut.tris ) tris.Add( first + t );
            }
        }

        var m = new Mesh { name = name , hideFlags = HideFlags.DontSave };
        m.indexFormat = a.Count > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        m.SetVertices( rest );
        m.SetUVs( 0 , a ); m.SetUVs( 1 , b ); m.SetUVs( 2 , c ); m.SetUVs( 3 , d );
        m.SetColors( tint );
        m.SetTriangles( tris , 0 , false );
        m.bounds = new Bounds( Vector3.zero , Vector3.one * 3f );
        m.UploadMeshData( true );
        return m;
    }

    // v: along the crystal , u: across , h: up out of it
    private static void Corner( CrystalPiece p , float side , float v , float u , float h , out Vector4 a , out Vector4 b , out Vector4 c )
    {
        const float D = Mathf.Deg2Rad;
        Vector4 f = p.from , t = p.to;
        switch ( p.part ) {
            case CrystalPart.Feather:
                a = new Vector4( 0 , side , v , u );
                b = new Vector4( f.x , f.y * D , f.z * D , f.w );
                c = new Vector4( p.width , t.x * D , t.y , t.z + h * p.thick );
                return;
            case CrystalPart.Tail:
                a = new Vector4( 4 , 1 , v , u );
                b = new Vector4( f.y * D , f.z * D , f.w , f.x );
                c = new Vector4( p.width , t.x * D , t.y , t.z + h * p.thick );
                return;
            case CrystalPart.Wing: {
                float x = t.x - f.x , y = t.y - f.y , l = Mathf.Max( .0001f , Mathf.Sqrt( x * x + y * y ) );
                a = new Vector4( 1 , side , v , 0 );
                b = new Vector4( f.x + x * v - y / l * u * p.width , f.y + y * v + x / l * u * p.width , f.z + h * p.thick , f.w );
                c = Vector4.zero;
                return;
            }
            default: {
                float x = t.x - f.x , y = t.y - f.y , z = t.z - f.z , l = Mathf.Max( .0001f , Mathf.Sqrt( y * y + z * z ) );
                a = new Vector4( p.part == CrystalPart.Gem ? 8 : p.part == CrystalPart.Leg ? 7 : 2 , side , 0 , 0 );
                b = new Vector4( f.x + x * v + u * p.width , f.y + y * v + z / l * h * p.thick , f.z + z * v - y / l * h * p.thick , p.part == CrystalPart.Gem ? 0 : f.w );
                c = new Vector4( 0 , 1 , 0 , 0 );
                return;
            }
        }
    }
}
