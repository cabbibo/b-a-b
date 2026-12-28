using UnityEngine;

// The one little noise all the weather's made out of : 32 x 32 x 32 , four smooth ones that repeat .
// ( the phone page makes the same one the same way )
public static class WeatherNoise
{
    const int N = 32;

    public static Texture3D Make()
    {
        var tex = new Texture3D( N , N , N , TextureFormat.RGBA32 , false ) { name = "Weather Noise" , wrapMode = TextureWrapMode.Repeat , filterMode = FilterMode.Bilinear , hideFlags = HideFlags.HideAndDontSave };
        tex.SetPixelData( Bytes() , 0 );
        tex.Apply( false , true );
        return tex;
    }

    public static byte[] Bytes()
    {
        var bytes = new byte[N * N * N * 4];
        var v     = new float[N * N * N];

        for ( int c = 0; c < 4; c++ ) {
            System.Array.Clear( v , 0 , v.Length );
            Octave( v , c , 4 , .62f );
            Octave( v , c , 8 , .38f );

            float lo = 9 , hi = -9;
            foreach (float x in v) {
                if ( x < lo ) lo = x;
                if ( x > hi ) hi = x;
            }
            for ( int i = 0; i < v.Length; i++ ) bytes[i * 4 + c] = (byte)Mathf.Clamp( Mathf.FloorToInt( ( v[i] - lo ) / ( hi - lo ) * 255 + .5f ) , 0 , 255 );
        }

        return bytes;
    }

    // corners every N / per , smoothly in between
    static void Octave( float[] v , int c , int per , float much )
    {
        var corner = new float[per * per * per];
        for ( int z = 0 , i = 0; z < per; z++ )
        for ( int y = 0; y < per; y++ )
        for ( int x = 0; x < per; x++ , i++ ) corner[i] = Hash( x , y , z , c + per * 7 );

        int cell = N / per;
        for ( int z = 0 , i = 0; z < N; z++ ) {
            int   z0 = z / cell , z1 = ( z0 + 1 ) % per;
            float fz = Smooth( z % cell / (float)cell );
            for ( int y = 0; y < N; y++ ) {
                int   y0 = y / cell , y1 = ( y0 + 1 ) % per;
                float fy = Smooth( y % cell / (float)cell );
                for ( int x = 0; x < N; x++ , i++ ) {
                    int   x0 = x / cell , x1 = ( x0 + 1 ) % per;
                    float fx = Smooth( x % cell / (float)cell );
                    float a  = Mathf.Lerp( Mathf.Lerp( At( x0 , y0 , z0 ) , At( x1 , y0 , z0 ) , fx ) , Mathf.Lerp( At( x0 , y1 , z0 ) , At( x1 , y1 , z0 ) , fx ) , fy );
                    float b  = Mathf.Lerp( Mathf.Lerp( At( x0 , y0 , z1 ) , At( x1 , y0 , z1 ) , fx ) , Mathf.Lerp( At( x0 , y1 , z1 ) , At( x1 , y1 , z1 ) , fx ) , fy );
                    v[i] += much * Mathf.Lerp( a , b , fz );
                }
            }
        }

        float At( int x , int y , int z ) => corner[( z * per + y ) * per + x];
    }

    static float Smooth( float t ) => t * t * ( 3 - 2 * t );

    static float Hash( int x , int y , int z , int c )
    {
        unchecked {
            int h = x * 374761393 + y * 668265263 + z * 1274126177 + c * 1103515245;
            h = ( h ^ (int)( (uint)h >> 13 ) ) * 1274126177;
            return ( (uint)( h ^ (int)( (uint)h >> 16 ) ) & 0xffff ) / 65535f;
        }
    }
}
