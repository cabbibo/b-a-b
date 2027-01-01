using System.IO;
using UnityEditor;
using UnityEngine;

/*
    Writes a strip LUT ( 1024 x 32 ) for every PostParameters.LutPreset but Custom , into
    Resources/postProcessing/LUTs/<preset>.png , which is where PostParameters loads them from.

    Each look is just a function of the colour ( in display / gamma space , 0 - 1 ) below. To add one : add it
    to the enum , give it a case here , run Bird Island/Misc/Generate LUTs.
*/
public static class LutGenerator
{
    const int    Size   = 32;
    const string Folder = "Assets/Resources/postProcessing/LUTs";

    [MenuItem( "Bird Island/Misc/Generate LUTs" )]
    public static void Generate()
    {
        Directory.CreateDirectory( Folder );

        foreach (PostParameters.LutPreset preset in System.Enum.GetValues( typeof( PostParameters.LutPreset ) )) {
            if ( preset == PostParameters.LutPreset.Custom ) continue;

            var tex = new Texture2D( Size * Size , Size , TextureFormat.RGB24 , false , true );

            for ( int b = 0; b < Size; b++ )
            for ( int g = 0; g < Size; g++ )
            for ( int r = 0; r < Size; r++ ) {
                var c = new Vector3( r , g , b ) / ( Size - 1f );
                c = Grade( preset , c );
                tex.SetPixel( b * Size + r , g , new Color( Mathf.Clamp01( c.x ) , Mathf.Clamp01( c.y ) , Mathf.Clamp01( c.z ) ) );
            }

            string path = Folder + "/" + preset + ".png";
            File.WriteAllBytes( path , tex.EncodeToPNG() );
            Object.DestroyImmediate( tex );

            AssetDatabase.ImportAsset( path );
            var ti = (TextureImporter)AssetImporter.GetAtPath( path );
            ti.sRGBTexture = false;
            ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.filterMode = FilterMode.Bilinear;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.SaveAndReimport();
        }

        Debug.Log( "LutGenerator : LUTs written to " + Folder );
    }


    static Vector3 Grade( PostParameters.LutPreset preset , Vector3 c )
    {
        float l = Lum( c );

        switch ( preset ) {
            case PostParameters.LutPreset.Warm:
                return Mul( c , 1.06f , 1f , .86f ) + new Vector3( .02f , .01f , 0 );

            case PostParameters.LutPreset.Cool:
                return Mul( c , .9f , .98f , 1.08f ) + new Vector3( 0 , .01f , .03f );

            case PostParameters.LutPreset.GoldenHour:
                // orange lifted into the shadows , warm creamy highlights
                c = Contrast( Mul( c , 1.08f , .98f , .8f ) , 1.1f );
                return c + Vector3.Scale( new Vector3( .08f , .04f , 0 ) , Vector3.one * ( 1 - l ) );

            case PostParameters.LutPreset.TealOrange:
                c = Saturate( c , 1.2f );
                return Vector3.Lerp( c + new Vector3( -.06f , .03f , .08f ) * ( 1 - l ) , c + new Vector3( .08f , .02f , -.08f ) , l );

            case PostParameters.LutPreset.FadedFilm:
                c = Saturate( c , .75f );
                c = c * .82f + Vector3.one * .08f;                    // lifted blacks , soft whites
                return c + new Vector3( 0 , .02f , .01f ) * ( 1 - l ); // a little green in the shadows

            case PostParameters.LutPreset.BleachBypass:
                return Contrast( Vector3.Lerp( c , Vector3.one * SCurve( l ) , .6f ) , 1.25f );

            case PostParameters.LutPreset.Noir:
                return Vector3.one * SCurve( SCurve( l ) );

            case PostParameters.LutPreset.Sepia:
                l = SCurve( l );
                return Vector3.Lerp( new Vector3( .12f , .07f , .04f ) , new Vector3( 1f , .92f , .76f ) , l );

            case PostParameters.LutPreset.CrossProcess:
                return new Vector3( SCurve( SCurve( c.x ) ) , SCurve( c.y ) * 1.04f , c.z * .7f + .15f );

            case PostParameters.LutPreset.Pastel:
                c = Saturate( c , .65f );
                return c * .75f + new Vector3( .24f , .2f , .22f );

            case PostParameters.LutPreset.Moonlight:
                c = Saturate( c , .5f );
                return Mul( c , .75f , .88f , 1.1f ) + new Vector3( 0 , .01f , .04f );

            case PostParameters.LutPreset.Vivid:
                return Contrast( Saturate( c , 1.45f ) , 1.12f );

            default: // Neutral
                return c;
        }
    }

    static float   Lum( Vector3 c )                          => .2126f * c.x + .7152f * c.y + .0722f * c.z;
    static float   SCurve( float x )                         => x * x * ( 3 - 2 * x );
    static Vector3 Mul( Vector3 c , float r , float g , float b ) => new( c.x * r , c.y * g , c.z * b );
    static Vector3 Saturate( Vector3 c , float s )           => Vector3.LerpUnclamped( Vector3.one * Lum( c ) , c , s );
    static Vector3 Contrast( Vector3 c , float k )           => ( c - Vector3.one * .5f ) * k + Vector3.one * .5f;
}
