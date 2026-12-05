using System.Collections.Generic;
using UnityEngine;

// The cover over the middle of a CrystalDropGenerator's central crystal : a prism whose corners point along each
// radial arm ( angles, in its x / y ), Depth thick to the front and the back, each side rising to a point in its
// centre Height further out. Built every time it's turned on ( nothing saved : the generator's settings make it )
[ExecuteAlways]
[RequireComponent( typeof(MeshFilter) )]
public class CrystalCover : MonoBehaviour
{
    [Tooltip( "Radians round its x / y, one per corner ( the radial arms' angles )" )]
    public float[] angles = new float[0];
    public float   radius = 1.6f;
    public float   height = 1;   // how far each point rises past the prism
    public float   depth  = .3f; // the prism, this thick each side of the middle
    [Range( 0 , 1 ), Tooltip( "Less perfect : each corner its own distance out + thickness, the points their own height, a bit off centre" )]
    public float   randomness = 0;
    public int     seed = 1;

    Mesh mesh;

    void OnEnable() => Build();

    // ( a moment later : setting the mesh straight from OnValidate makes Unity complain )
    void OnValidate()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall -= BuildIfAlive;
        UnityEditor.EditorApplication.delayCall += BuildIfAlive;
#endif
    }

    void BuildIfAlive()
    {
        if ( this != null && isActiveAndEnabled ) Build();
    }

    void OnDestroy()
    {
        if ( mesh == null ) return;
        if ( Application.isPlaying ) Destroy( mesh ); else DestroyImmediate( mesh );
    }

    public void Build()
    {
        var corners = new List<float>( angles != null && angles.Length >= 3 ? angles : EvenAngles( 6 ) );
        corners.Sort();

        var verts = new List<Vector3>();
        var tris = new List<int>();

        void Tri( Vector3 a , Vector3 b , Vector3 c )
        {
            // ( flat shaded : each its own corners, facing outward )
            Vector3 n = Vector3.Cross( b - a , c - a );
            if ( Vector3.Dot( n , ( a + b + c ) / 3 ) < 0 ) { var t = b; b = c; c = t; }

            int i = verts.Count;
            verts.Add( a ); verts.Add( b ); verts.Add( c );
            tris.Add( i ); tris.Add( i + 1 ); tris.Add( i + 2 );
        }

        int n = corners.Count;

        // ( Randomness : each corner's own distance out, thickness front + back ; the points' own height + drift. Seeded,
        // so it's the same every build )
        var random = new System.Random( seed );
        float Wobble( float amount ) => 1 + ( (float)random.NextDouble() * 2 - 1 ) * amount * randomness;

        var cornerRadius = new float[n];
        var frontDepth = new float[n];
        var backDepth = new float[n];

        for ( int k = 0; k < n; k++ ) {
            cornerRadius[k] = radius * Wobble( .35f );
            frontDepth[k] = depth * Wobble( .6f );
            backDepth[k] = depth * Wobble( .6f );
        }

        Vector3 Corner( int k , float z ) => new Vector3( Mathf.Cos( corners[k % n] ) * cornerRadius[k % n] , Mathf.Sin( corners[k % n] ) * cornerRadius[k % n] , z );

        Vector3 Drift() => new Vector3( (float)random.NextDouble() * 2 - 1 , (float)random.NextDouble() * 2 - 1 , 0 ) * radius * .25f * randomness;

        Vector3 front = Drift() + new Vector3( 0 , 0 , depth + height * Wobble( .5f ) );
        Vector3 back = Drift() + new Vector3( 0 , 0 , -( depth + height * Wobble( .5f ) ) );

        for ( int k = 0; k < n; k++ ) {
            Vector3 f0 = Corner( k , frontDepth[k] ) , f1 = Corner( k + 1 , frontDepth[( k + 1 ) % n] );
            Vector3 b0 = Corner( k , -backDepth[k] ) , b1 = Corner( k + 1 , -backDepth[( k + 1 ) % n] );

            Tri( front , f0 , f1 );          // the front point
            Tri( back , b1 , b0 );           // the back point

            if ( depth > 0 ) {               // the prism's sides
                Tri( f0 , b0 , b1 );
                Tri( f0 , b1 , f1 );
            }
        }

        if ( mesh == null ) {
            mesh = new Mesh { name = "Crystal Cover" , hideFlags = HideFlags.DontSave };
        }

        mesh.Clear();
        mesh.SetVertices( verts );
        mesh.SetTriangles( tris , 0 );
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    static float[] EvenAngles( int n )
    {
        var a = new float[n];
        for ( int i = 0; i < n; i++ ) a[i] = (float)i / n * Mathf.PI * 2;
        return a;
    }
}
