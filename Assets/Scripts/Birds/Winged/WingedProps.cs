using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// Plain stand-ins for the things they need: mud nests , a straw hive , flowers. Swap them for real ones whenever.
public static class WingedProps
{
    static readonly Dictionary<Color , Material> paints = new Dictionary<Color , Material>();

    static Material Paint( Color c )
    {
        if ( paints.TryGetValue( c , out Material m ) && m != null ) return m;
        m = new Material( Shader.Find( "Standard" ) ) { color = c };
        m.SetFloat( "_Glossiness" , .05f );
        return paints[c] = m;
    }

    // A shape turned on a wheel: ( radius , height ) pairs.
    static Mesh Turned( float[] line , int sides , float wobble , int seed )
    {
        int rows = line.Length / 2;
        var v = new List<Vector3>(); var t = new List<int>();
        for ( int i = 0; i < rows; i++ ) for ( int j = 0; j <= sides; j++ ) {
            float a = j * 6.2832f / sides;
            float r = line[i * 2] * ( 1f + wobble * ( Mathf.PerlinNoise( ( j % sides ) * .9f + seed * 7.3f , i * .8f ) - .5f ) );
            v.Add( new Vector3( Mathf.Sin( a ) * r , line[i * 2 + 1] , Mathf.Cos( a ) * r ) );
        }
        for ( int i = 0; i < rows - 1; i++ ) for ( int j = 0; j < sides; j++ ) {
            int a = i * ( sides + 1 ) + j;
            t.Add( a ); t.Add( a + sides + 1 ); t.Add( a + 1 );
            t.Add( a + 1 ); t.Add( a + sides + 1 ); t.Add( a + sides + 2 );
        }
        Mesh m = new Mesh();
        m.SetVertices( v );
        m.SetTriangles( t , 0 );
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    static GameObject Thing( string name , Transform under , Mesh m , Color c , Vector3 at , Quaternion turn )
    {
        var go = new GameObject( name );
        go.transform.SetParent( under , true );
        go.transform.SetPositionAndRotation( at , turn );
        go.AddComponent<MeshFilter>().sharedMesh = m;
        go.AddComponent<MeshRenderer>().sharedMaterial = Paint( c );
        return go;
    }

    // A gourd of mud , mouth out.
    public static void Nest( Transform under , Vector3 wall , Vector3 n , int seed )
    {
        Quaternion turn = Quaternion.LookRotation( Vector3.up , n );        // the wheel's axis points out of the wall
        Color mud = Color.Lerp( new Color( .55f , .37f , .25f ) , new Color( .66f , .48f , .34f ) , ( seed * .37f ) % 1f );
        Thing( "Nest" , under , Turned( new[] { .55f , -.12f , .63f , .05f , .66f , .22f , .6f , .4f , .45f , .56f , .28f , .68f , .2f , .78f , .21f , .86f , .17f , .84f } , 12 , .22f , seed ) , mud , wall , turn );
        Thing( "Doorway" , under , Turned( new[] { .19f , .8f , .001f , .74f } , 12 , 0f , 0 ) , new Color( .03f , .02f , .02f ) , wall , turn );
    }

    public static void Hive( Transform under , Vector3 at , Vector3 face )
    {
        var line = new List<float>();
        for ( int i = 0; i <= 40; i++ ) {
            float k = i / 40f;
            line.Add( 1.02f * Mathf.Sqrt( Mathf.Max( .001f , 1f - Mathf.Pow( k , 2.6f ) ) ) + .045f * Mathf.Abs( Mathf.Sin( k * 28.3f ) ) );
            line.Add( -.5f + k * 1.75f );
        }
        Quaternion turn = Quaternion.LookRotation( Vec.Unit( Vec.Flat( face ) , Vector3.forward ) , Vector3.up );
        Thing( "Hive" , under , Turned( line.ToArray() , 24 , 0f , 0 ) , new Color( .82f , .60f , .27f ) , at , turn );
        Thing( "Doorway" , under , Turned( new[] { .2f , 0f , .001f , .02f } , 14 , 0f , 0 ) , new Color( .04f , .02f , .01f ) , at + turn * new Vector3( 0f , 0f , 1.08f ) , turn * Quaternion.Euler( 90f , 0f , 0f ) );
        Thing( "Stand" , under , Turned( new[] { .5f , -1.9f , .55f , -1f , 1.05f , -.6f , 1.05f , -.5f } , 16 , 0f , 0 ) , new Color( .62f , .55f , .46f ) , at , turn );
    }

    static readonly Color[] petals = { new Color( .72f , .5f , .9f ) , new Color( .95f , .5f , .35f ) , new Color( 1f , .92f , .7f ) };
    static Mesh stem , head;

    public static Vector3 Flower( Transform under , Vector3 ground , Dice dice )
    {
        if ( stem == null ) stem = Turned( new[] { .02f , 0f , .012f , 1f } , 5 , 0f , 0 );
        if ( head == null ) {
            // seven petals , both sides
            var v = new List<Vector3>(); var t = new List<int>();
            for ( int i = 0; i < 7; i++ ) {
                float a = i * 6.2832f / 7f;
                int   o = v.Count;
                v.Add( new Vector3( Mathf.Sin( a ) * .04f , 0f , Mathf.Cos( a ) * .04f ) );
                v.Add( new Vector3( Mathf.Sin( a - .36f ) * .24f , .08f , Mathf.Cos( a - .36f ) * .24f ) );
                v.Add( new Vector3( Mathf.Sin( a + .36f ) * .24f , .08f , Mathf.Cos( a + .36f ) * .24f ) );
                v.Add( new Vector3( Mathf.Sin( a ) * .34f , .05f , Mathf.Cos( a ) * .34f ) );
                t.AddRange( new[] { o , o + 1 , o + 2 , o + 1 , o + 3 , o + 2 , o , o + 2 , o + 1 , o + 1 , o + 2 , o + 3 } );
            }
            head = new Mesh();
            head.SetVertices( v );
            head.SetTriangles( t , 0 );
            head.SetNormals( v.ConvertAll( p => Vector3.up ) );
            head.RecalculateBounds();
        }
        float   h   = dice.Range( .55f , 1.1f );
        Vector3 top = ground + new Vector3( dice.Range( -.12f , .12f ) , h , dice.Range( -.12f , .12f ) );
        GameObject s = Thing( "Stem" , under , stem , new Color( .3f , .42f , .15f ) , ground , Quaternion.FromToRotation( Vector3.up , top - ground ) );
        s.transform.localScale = Vector3.Scale( s.transform.localScale , new Vector3( 1f , h , 1f ) );
        Thing( "Flower" , under , head , petals[(int)( dice.Next() * 2.99f )] , top , Quaternion.Euler( 0f , dice.Range( 0f , 360f ) , 0f ) );
        return top + new Vector3( 0f , .05f , 0f );
    }
}
}
