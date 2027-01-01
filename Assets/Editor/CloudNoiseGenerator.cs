using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

/*
    Bakes the two tiling 3d noises CloudsEffect marches through ( the Horizon Zero Dawn layout , Schneider 2015 ) into
    Resources/postProcessing/Clouds , which is where CloudsEffect loads them from :

        CloudShape  128^3 RGBA : r = Perlin-Worley ( perlin fbm dilated by inverted worley , connected but billowy ) ,
                                 gba = worley fbm at 3 rising frequencies . The cloud's base shape
        CloudDetail  32^3 RGB  : worley fbm at 3 rising frequencies . Eats the base shape's edges

    Everything wraps , so the textures tile. Run Bird Island/Misc/Generate Cloud Noise once ( takes a few seconds ).
*/
public static class CloudNoiseGenerator
{
    const string Folder = "Assets/Resources/postProcessing/Clouds";

    [MenuItem( "Bird Island/Misc/Generate Cloud Noise" )]
    public static void Generate()
    {
        Directory.CreateDirectory( Folder );

        Save( Bake( 128 , true ) , Folder + "/CloudShape.asset" );
        Save( Bake( 32 , false ) , Folder + "/CloudDetail.asset" );

        Debug.Log( "CloudNoiseGenerator : cloud noise written to " + Folder );
    }


    static Texture3D Bake( int size , bool shape )
    {
        var pixels = new Color32[ size * size * size ];

        Parallel.For( 0 , size , z => {
            for ( int y = 0; y < size; y++ )
            for ( int x = 0; x < size; x++ ) {
                var p = new Vector3( x , y , z ) / size; // 0 - 1 , wraps

                float r , g , b , a;
                if ( shape ) {
                    float perlin = PerlinFbm( p , 4 , 7 );
                    float worley = WorleyFbm( p , 4 );
                    r = Remap( perlin , 0 , 1 , worley , 1 ); // perlin-worley
                    g = WorleyFbm( p , 4 );
                    b = WorleyFbm( p , 8 );
                    a = WorleyFbm( p , 16 );
                } else {
                    r = WorleyFbm( p , 2 );
                    g = WorleyFbm( p , 4 );
                    b = WorleyFbm( p , 8 );
                    a = 1;
                }

                pixels[ x + y * size + z * size * size ] = new Color32( Byte( r ) , Byte( g ) , Byte( b ) , Byte( a ) );
            }
        } );

        var tex = new Texture3D( size , size , size , TextureFormat.RGBA32 , true );
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Trilinear;
        tex.SetPixels32( pixels );
        tex.Apply( true );
        return tex;
    }

    static void Save( Texture3D tex , string path )
    {
        var old = AssetDatabase.LoadAssetAtPath<Texture3D>( path );
        if ( old != null ) {
            EditorUtility.CopySerialized( tex , old );
            Object.DestroyImmediate( tex );
            EditorUtility.SetDirty( old );
            AssetDatabase.SaveAssets();
        } else {
            AssetDatabase.CreateAsset( tex , path );
        }
    }

    static byte Byte( float v ) => (byte)Mathf.RoundToInt( Mathf.Clamp01( v ) * 255f );

    static float Remap( float v , float lo , float hi , float newLo , float newHi )
    {
        return newLo + ( v - lo ) / ( hi - lo ) * ( newHi - newLo );
    }


    // ---- worley : 1 - distance to the nearest feature point , one point per cell , cells wrap at freq

    static float WorleyFbm( Vector3 p , int freq )
    {
        return Worley( p , freq ) * .625f + Worley( p , freq * 2 ) * .25f + Worley( p , freq * 4 ) * .125f;
    }

    static float Worley( Vector3 p , int freq )
    {
        Vector3 q = p * freq;
        int cx = Mathf.FloorToInt( q.x ) , cy = Mathf.FloorToInt( q.y ) , cz = Mathf.FloorToInt( q.z );

        float best = 1e9f;
        for ( int k = -1; k <= 1; k++ )
        for ( int j = -1; j <= 1; j++ )
        for ( int i = -1; i <= 1; i++ ) {
            int x = cx + i , y = cy + j , z = cz + k;
            Vector3 cell = new Vector3( x , y , z ) + Hash3( Wrap( x , freq ) , Wrap( y , freq ) , Wrap( z , freq ) , freq );
            best = Mathf.Min( best , ( cell - q ).sqrMagnitude );
        }

        return 1f - Mathf.Clamp01( Mathf.Sqrt( best ) );
    }


    // ---- perlin : gradient noise , lattice wraps at freq

    static float PerlinFbm( Vector3 p , int freq , int octaves )
    {
        float sum = 0 , amp = .5f , norm = 0;
        for ( int o = 0; o < octaves; o++ ) {
            sum += Perlin( p , freq ) * amp;
            norm += amp;
            amp *= .5f;
            freq *= 2;
        }
        return sum / norm * .5f + .5f;
    }

    static float Perlin( Vector3 p , int freq )
    {
        Vector3 q = p * freq;
        int x0 = Mathf.FloorToInt( q.x ) , y0 = Mathf.FloorToInt( q.y ) , z0 = Mathf.FloorToInt( q.z );
        Vector3 f = q - new Vector3( x0 , y0 , z0 );
        Vector3 u = new Vector3( Fade( f.x ) , Fade( f.y ) , Fade( f.z ) );

        float Corner( int i , int j , int k )
        {
            Vector3 g = Hash3( Wrap( x0 + i , freq ) , Wrap( y0 + j , freq ) , Wrap( z0 + k , freq ) , freq + 17 ) * 2f - Vector3.one;
            return Vector3.Dot( g.normalized , f - new Vector3( i , j , k ) );
        }

        float x00 = Mathf.Lerp( Corner( 0 , 0 , 0 ) , Corner( 1 , 0 , 0 ) , u.x );
        float x10 = Mathf.Lerp( Corner( 0 , 1 , 0 ) , Corner( 1 , 1 , 0 ) , u.x );
        float x01 = Mathf.Lerp( Corner( 0 , 0 , 1 ) , Corner( 1 , 0 , 1 ) , u.x );
        float x11 = Mathf.Lerp( Corner( 0 , 1 , 1 ) , Corner( 1 , 1 , 1 ) , u.x );
        return Mathf.Lerp( Mathf.Lerp( x00 , x10 , u.y ) , Mathf.Lerp( x01 , x11 , u.y ) , u.z ) * 1.4f;
    }

    static float Fade( float t ) => t * t * t * ( t * ( t * 6 - 15 ) + 10 );

    static int Wrap( int v , int n ) => ( ( v % n ) + n ) % n;

    static Vector3 Hash3( int x , int y , int z , int seed )
    {
        uint h = (uint)( x * 73856093 ^ y * 19349663 ^ z * 83492791 ^ seed * 2654435761 );
        h = h * 747796405u + 2891336453u; // ( xorshift sticks at 0 )
        return new Vector3( Rand( ref h ) , Rand( ref h ) , Rand( ref h ) );
    }

    static float Rand( ref uint s )
    {
        s ^= s << 13;
        s ^= s >> 17;
        s ^= s << 5;
        return ( s & 0xFFFFFF ) / (float)0x1000000;
    }
}
