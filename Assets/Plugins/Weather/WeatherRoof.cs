using System;
using UnityEngine;

// How high the highest thing is over each bit of ground round you , so it doesn't rain under anything , and so it lands on things .
//
// 64 x 64 spots , 2 meters apart , looked at from above a few a frame : first any it's never seen ( the closest first ) , then
// round and round the rest . Only things with colliders count .
public class WeatherRoof
{
    const int   N       = 64;
    const float Cell    = 2;
    const int   AFrame  = 72;
    const float Unknown = -100000;

    // everything but : see through , the ones raycasts ignore , water , UI , the bird , the ocean
    public static LayerMask layers = ~( ( 1 << 1 ) | ( 1 << 2 ) | ( 1 << 4 ) | ( 1 << 5 ) | ( 1 << 10 ) | ( 1 << 20 ) );

    readonly float[] height = new float[N * N];
    readonly long[]  whose  = new long[N * N];
    readonly int[]   order  = new int[N * N]; // closest first
    Texture2D        tex;
    int              round;
    bool             changed = true;

    static readonly int TexId = Shader.PropertyToID( "_WeatherRoof" );
    static readonly int AtId  = Shader.PropertyToID( "_WeatherRoofAt" );

    public Func<Vector3 , float , float> cast = Cast; // ( swapped in the test )

    public WeatherRoof()
    {
        var far = new float[N * N];
        for ( int i = 0; i < order.Length; i++ ) {
            order[i]  = i;
            float x   = i % N - N / 2 + .5f , z = i / N - N / 2 + .5f;
            far[i]    = x * x + z * z;
            height[i] = Unknown;
            whose[i]  = long.MinValue;
        }
        Array.Sort( far , order );
    }

    static float Cast( Vector3 from , float down ) =>
        Physics.Raycast( from , Vector3.down , out var hit , down , layers , QueryTriggerInteraction.Ignore ) ? hit.point.y : Unknown;

    // which spot of the picture a spot of the world is . It wraps , so going along only changes the edge you're going to
    public static int Wrap( int x ) => ( x % N + N ) % N;

    public void Look( Vector3 cam , float ceiling )
    {
        int   cx   = Mathf.FloorToInt( cam.x / Cell ) , cz = Mathf.FloorToInt( cam.z / Cell );
        float top  = Mathf.Max( cam.y + 40 , Mathf.Min( ceiling , cam.y + 300 ) );
        int   left = AFrame;

        // the new ones
        for ( int k = 0; k < order.Length; k++ ) {
            Spot( order[k] , cx , cz , out int x , out int z , out int i , out long id );
            if ( whose[i] == id ) continue;

            if ( left > 0 ) {
                left--;
                Set( i , id , x , z , top );
            } else if ( height[i] != Unknown ) {
                height[i] = Unknown; // was somewhere else : as if there's nothing there , till it's been looked at
                changed   = true;
            }
        }

        // and round again , things move
        for ( ; left > 0; left-- ) {
            Spot( round , cx , cz , out int x , out int z , out int i , out long id );
            Set( i , id , x , z , top );
            round = ( round + 1 ) % order.Length;
        }

        if ( tex == null ) {
            tex     = new Texture2D( N , N , TextureFormat.RFloat , false , true ) { name = "Weather Roof" , filterMode = FilterMode.Point , wrapMode = TextureWrapMode.Repeat , hideFlags = HideFlags.HideAndDontSave };
            changed = true;
        }
        if ( changed ) {
            tex.SetPixelData( height , 0 );
            tex.Apply( false );
            changed = false;
        }
        Shader.SetGlobalTexture( TexId , tex );
        Shader.SetGlobalVector( AtId , new Vector4( cx , cz , Cell , N ) );
    }

    void Spot( int k , int cx , int cz , out int x , out int z , out int i , out long id )
    {
        x  = cx + k % N - N / 2;
        z  = cz + k / N - N / 2;
        i  = Wrap( z ) * N + Wrap( x );
        id = ( (long)x << 32 ) ^ (uint)z;
    }

    void Set( int i , long id , int x , int z , float top )
    {
        float h  = cast( new Vector3( ( x + .5f ) * Cell , top , ( z + .5f ) * Cell ) , 3000 );
        whose[i] = id;
        if ( height[i] == h ) return;
        height[i] = h;
        changed   = true;
    }

    // for anything else that wants to know if it's under something ( a sound )
    public bool Under( Vector3 p )
    {
        int  x  = Mathf.FloorToInt( p.x / Cell ) , z = Mathf.FloorToInt( p.z / Cell );
        int  i  = Wrap( z ) * N + Wrap( x );
        long id = ( (long)x << 32 ) ^ (uint)z;
        return whose[i] == id && height[i] > p.y + 1;
    }

    public void Release()
    {
        if ( tex != null ) UnityEngine.Object.Destroy( tex );
        tex = null;
    }
}
