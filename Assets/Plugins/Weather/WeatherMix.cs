using UnityEngine;

// So much of each kind of weather , and what that comes to . Going from one to another is only ever these moving ,
// so it can be told to change again half way through and nothing jumps .
public class WeatherMix
{
    public readonly float[] much = new float[WeatherBook.Kinds];

    // what the shaders get
    public Vector4 sky;    // clouds , shade , thickness of the air per meter , lumpiness
    public Vector4 fall;   // rain , snow , sand , fog
    public Color   air;
    public Color   cloud;
    public float   wind;
    public float   speedOfRain = 19;

    public void Snap( WeatherKind kind )
    {
        for ( int i = 0; i < much.Length; i++ ) much[i] = i == (int)kind ? 1 : 0;
    }

    public void Toward( WeatherKind kind , float step )
    {
        int   k   = (int)kind;
        float was = much[k];
        if ( was >= 1 ) return;

        float now  = Mathf.Min( 1 , was + step );
        float rest = ( 1 - now ) / ( 1 - was );
        for ( int i = 0; i < much.Length; i++ ) much[i] = i == k ? now : much[i] * rest;
    }

    // fogElsewhere : something else is drawing the fog ( Heaven's clouds ) , leave it out
    public void Add( WeatherBook book , bool fogElsewhere )
    {
        sky  = new Vector4( 0 , 0 , 0 , 1 );
        wind = 0;
        Vector4 a  = Vector4.zero , c = Vector4.zero;
        float   aw = 0 , cw = 0;

        for ( int i = 0; i < much.Length; i++ ) {
            float m = much[i];
            if ( m <= 0 ) continue;
            var look = book[i];
            wind += look.wind * m;
            if ( fogElsewhere && i == (int)WeatherKind.Fog ) continue;

            sky.x += look.clouds * m;
            sky.y += look.shade * m;
            sky.z += look.seeFor > 0 ? 3 / look.seeFor * m : 0;

            // colours only count for what there is of them , or clear would wash out the rest
            float x = m * ( look.seeFor > 0 ? 1 : .0001f );
            float y = m * ( look.clouds > 0 ? 1 : .0001f );
            a  += (Vector4)look.air.linear * x;
            c  += (Vector4)look.cloud.linear * y;
            aw += x;
            cw += y;
        }

        air   = aw > 0 ? a / aw : Vector4.one;
        cloud = cw > 0 ? c / cw : Vector4.one;

        // the clouds come over first , then it starts . And it stops before they go
        fall = new Vector4( Falling( book , WeatherKind.Rain , .42f ) , Falling( book , WeatherKind.Snow , .42f ) , Falling( book , WeatherKind.Sandstorm , 0 ) ,
                            fogElsewhere ? 0 : Falling( book , WeatherKind.Fog , 0 ) );
    }

    float Falling( WeatherBook book , WeatherKind kind , float from )
    {
        float x = Mathf.Clamp01( ( much[(int)kind] - from ) / ( 1 - from ) );
        return book[(int)kind].amount * x * x * ( 3 - 2 * x );
    }

    public bool Anything => sky.x > .001f || sky.z > 0 || fall.x > 0 || fall.y > 0 || fall.z > 0 || fall.w > 0;

    // WeatherFallMix in WeatherCore.cginc : the rain goes before the clouds open , and the clouds come before it starts
    public static float FallMix( float a , float b , float t ) => a > b ? Mathf.Lerp( a , b , t * 1.9f ) : Mathf.Lerp( a , b , t * 1.9f - .9f );
}
