using System.Collections.Generic;
using Crest;
using UnityEngine;

/*

    Wind up in the air : flat layers you paint , mixed with the detailed wind painted on the ground

    How the wind somewhere gets decided :

        on the ground          all ground wind
        going up               the ground lets go as you get closer to the next layer than to the ground
                               ( or by Ground Reach , if the next layer's further than that )
        between two layers     from the one below to the one above , by how close you are to each ( Between says how )
        under the lowest       that one's wind ( once the ground's let go )
        over the highest       that one's wind , fading out over Fade Above

    Where a layer runs into a mountain the ground wind takes over , bit by bit , so there's never an edge to fly through.
    With no layers on it's just the ground wind , at any height , like it always was.

    The bird , the ping's arrows , the wind particles and the weather all get it from here
    ( IslandData.WindAt , or Chunks/WindLayers.cginc in a shader : the two have to stay the same )

*/
[ExecuteAlways]
public class WindLayers : MonoBehaviour
{
    [Tooltip( "How high the ground wind goes , if there isn't a layer closer than that" )]
    public float groundReach = 200;

    [Tooltip( "How far over the highest layer its wind goes" )]
    public float fadeAbove = 400;

    public enum Blend { Slerp , Lerp }

    [Tooltip( "Slerp : turns from one layer's direction to the next and stays strong. Lerp : the old way , opposite winds cancel out half way" )]
    public Blend blend = Blend.Slerp;

    [Tooltip( "How hard the layers push the bird , same scale as the ground wind : that one is Painted Wind Force Multiplier in Resources/Parameters/Physics/wrenTutorialIsland" )]
    public float push = 2.5f;


    const float melt    = 60; // a layer closer to the ground than this starts letting the ground wind through
    const float thinnest = 10; // two layers closer together than this still take this long to swap
    const float mapEdge = 60; // the wind dies down over this much at the island's edge


    // same as WindLayerData in WindLayers.cginc
    struct GPUData
    {
        public float height;
        public float strength;
        public float up;     // how far til the next one up , 0 : it's the highest
        public float down;   // and down , 0 : it's the lowest
        public int   start;  // where its arrows are in the big list of all of them
        public int   width;
        public Vector2 nothing;

        public bool Same( GPUData o ) => height == o.height && strength == o.strength && up == o.up && down == o.down && start == o.start && width == o.width;
    }

    readonly List<WindLayer> layers = new List<WindLayer>(); // the ones that are on , lowest first
    readonly List<int>       versions = new List<int>();

    // the ones in the mix right now
    GPUData[]   data = new GPUData[0];
    WindLayer[] used = new WindLayer[0];

    ComputeBuffer dataBuffer;
    ComputeBuffer cellBuffer;
    IslandData    island;

    public IslandData Island => island;
    public int        Count  { get; private set; }

    // the ones being mixed , lowest first
    public WindLayer InMix( int i ) => used[i];


    public void Add( WindLayer layer ) { if ( !layers.Contains( layer ) ) layers.Add( layer ); }
    public void Remove( WindLayer layer ) => layers.Remove( layer );

    void OnEnable()
    {
        island = GetComponentInParent<IslandData>( true );
        if ( island != null ) island.windLayers = this;

        foreach ( var l in GetComponentsInChildren<WindLayer>() ) Add( l );
        Refresh();
    }

    void OnDisable()
    {
        if ( island != null && island.windLayers == this ) island.windLayers = null;
        Count = 0;
        Release();
    }

    void Update() => Refresh();


    // picks up anything that's moved , been painted or been turned on and off
    public void Refresh()
    {
        layers.RemoveAll( l => l == null );

        // lowest first ( a few of them , nearly always in order already )
        for ( int i = 1; i < layers.Count; i++ ) {
            for ( int j = i; j > 0 && layers[j].Height < layers[j - 1].Height; j-- ) {
                ( layers[j] , layers[j - 1] ) = ( layers[j - 1] , layers[j] );
            }
        }

        if ( data.Length < layers.Count ) {
            data = new GPUData[layers.Count];
            used = new WindLayer[layers.Count];
        }

        int  n     = 0;
        int  start = 0;
        bool moved = false;
        bool paint = false;

        for ( int i = 0; i < layers.Count; i++ ) {
            var map = layers[i].map;
            if ( map == null ) continue;

            WindLayer below = Next( i , -1 );
            WindLayer above = Next( i , 1 );

            var d = new GPUData {
                height   = layers[i].Height ,
                strength = layers[i].strength ,
                up       = above != null ? Mathf.Max( above.Height - layers[i].Height , thinnest ) : 0 ,
                down     = below != null ? Mathf.Max( layers[i].Height - below.Height , thinnest ) : 0 ,
                start    = start ,
                width    = map.Width
            };

            // ( the map and its version together : a different map in the same place counts as new paint )
            int version = map.GetInstanceID() * 397 ^ map.version;
            if ( n >= versions.Count ) { versions.Add( version ); paint = true; }
            if ( versions[n] != version ) { versions[n] = version; paint = true; }

            moved |= !data[n].Same( d );
            data[n] = d;
            used[n] = layers[i];
            start  += map.Width * map.Width;
            n++;
        }

        moved |= n != Count;
        Count  = n;

        if ( n == 0 ) return;

        if ( Fit( ref dataBuffer , n , 8 * sizeof( float ) ) || moved ) dataBuffer.SetData( data , 0 , 0 , n );

        if ( Fit( ref cellBuffer , start , 3 * sizeof( float ) ) || moved || paint ) {
            int at = 0;
            for ( int i = 0; i < n; i++ ) {
                cellBuffer.SetData( used[i].map.Cells , 0 , at , used[i].map.Cells.Length );
                at += used[i].map.Cells.Length;
            }
        }
    }

    WindLayer Next( int from , int way )
    {
        for ( int i = from + way; i >= 0 && i < layers.Count; i += way ) if ( layers[i].map != null ) return layers[i];
        return null;
    }

    static bool Fit( ref ComputeBuffer buffer , int count , int stride )
    {
        if ( buffer != null && buffer.count == count ) return false;
        buffer?.Release();
        buffer = new ComputeBuffer( count , stride );
        return true;
    }

    void Release()
    {
        dataBuffer?.Release();
        cellBuffer?.Release();
        dataBuffer = cellBuffer = null;
        versions.Clear();
    }


    /*
        ------------------------------------------------------------
        The mix ( keep the same as WindLayers.cginc )
        ------------------------------------------------------------
    */

    static float Ease( float t )
    {
        t = Mathf.Clamp01( t );
        return t * t * ( 3 - 2 * t );
    }

    // 1 on the island , down to 0 at the edge of its map
    public static float Edge( Vector2 uv , Vector3 size )
    {
        return Ease( Mathf.Min( uv.x , 1 - uv.x ) * size.x / mapEdge ) * Ease( Mathf.Min( uv.y , 1 - uv.y ) * size.z / mapEdge );
    }

    // From one wind to another , t 0 to 1
    //
    // Slerp : turns from one's direction to the other's while the strength goes from one's to the other's ,
    //         so it blows just as hard in the middle ( Lerp goes to nothing there if they're opposite )
    //
    //   the weaker one turns it less , so where nothing's painted it keeps the other one's direction
    //   opposite winds always turn the same way round. That has to swap over to the short way somewhere : it does it
    //   between 115 and 165 degrees the other way , the only place the wind still dips
    //   up and down just go from one to the other
    public static Vector3 Between( Vector3 a , Vector3 b , float t , Blend blend )
    {
        if ( t <= 0 ) return a;
        if ( t >= 1 ) return b;

        Vector3 straight = a + ( b - a ) * t;
        if ( blend == Blend.Lerp ) return straight;

        float la = Mathf.Sqrt( a.x * a.x + a.z * a.z );
        float lb = Mathf.Sqrt( b.x * b.x + b.z * b.z );
        float l  = la + ( lb - la ) * t;

        Vector3 wind = straight;

        if ( la > tiny && lb > tiny ) {
            float turn  = Mathf.Atan2( a.x * b.z - a.z * b.x , a.x * b.x + a.z * b.z );
            float part  = t * lb / l;
            float round = Ease( ( -turn - swapFrom ) / ( swapTo - swapFrom ) ); // how much goes the long way

            float c = Mathf.Cos( turn * part ) * ( 1 - round ) + Mathf.Cos( ( turn + 2 * Mathf.PI ) * part ) * round;
            float s = Mathf.Sin( turn * part ) * ( 1 - round ) + Mathf.Sin( ( turn + 2 * Mathf.PI ) * part ) * round;

            wind.x = ( a.x * c - a.z * s ) / la * l;
            wind.z = ( a.x * s + a.z * c ) / la * l;
        }

        // and the whole strength , with the up and down in it
        float strong = a.magnitude + ( b.magnitude - a.magnitude ) * t;
        return wind * Mathf.Min( strong / Mathf.Max( wind.magnitude , tiny ) , 1.5f );
    }

    const float tiny     = .00001f;
    const float swapFrom = 115 * Mathf.Deg2Rad;
    const float swapTo   = 165 * Mathf.Deg2Rad;


    // The wind somewhere. groundWind : what's painted on the ground there , fromGround : how much of it's from that
    public Vector3 Mix( Vector3 p , float groundHeight , Vector3 groundWind , out float fromGround )
    {
        fromGround = 1;
        if ( Count == 0 || island == null ) return groundWind;

        groundHeight = Mathf.Max( groundHeight , Sea );

        Vector3 size = island.terrain.terrainData.size;
        Vector3 from = p - island.transform.position;
        float   u    = from.x / size.x;
        float   v    = from.z / size.z;

        float up = Mathf.Max( p.y - groundHeight , 0 );
        float y  = groundHeight + up;

        Vector3 wind    = Vector3.zero;
        float   all     = 0;
        float   closest = 0; // 0 on the ground , 1 at the next layer up

        for ( int i = 0; i < Count; i++ ) {
            var d = data[i];

            float off = d.height - groundHeight;
            if ( off > 0 ) closest = Mathf.Max( closest , Ease( off / melt ) * Mathf.Clamp01( up / off ) );

            float over = y - d.height;
            float next = over > 0 ? d.up : d.down;
            float w    = next > 0 ? 1 - Ease( Mathf.Abs( over ) / next ) : 1;
            if ( w <= 0 ) continue;

            Vector3 layer = used[i] != null && used[i].map != null ? used[i].map.Sample( u , v ) * d.strength : Vector3.zero;
            all += w;
            wind = Between( wind , layer , w / all , blend );
        }

        fromGround = 1 - Ease( Mathf.Max( closest , up / Mathf.Max( groundReach , .001f ) ) );

        float top = data[Count - 1].height;
        wind *= ( 1 - Ease( ( y - top ) / Mathf.Max( fadeAbove , .001f ) ) ) * Edge( new Vector2( u , v ) , size );
        return Between( groundWind , wind , 1 - fromGround , blend );
    }

    // over the sea it's the water that counts as the ground
    public static float Sea => OceanRenderer.Instance != null ? OceanRenderer.Instance.SeaLevel : -1e6f;


    /*
        ------------------------------------------------------------
        For shaders
        ------------------------------------------------------------
    */

    // a shader always needs something there , even with no layers
    static ComputeBuffer noData;
    static ComputeBuffer noCells;

    static ComputeBuffer Nothing( ref ComputeBuffer buffer , int stride )
    {
        if ( buffer == null ) {
            buffer = new ComputeBuffer( 1 , stride );
            Application.quitting += ReleaseNothing;
#if UNITY_EDITOR
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += ReleaseNothing;
#endif
        }

        return buffer;
    }

    static void ReleaseNothing()
    {
        noData?.Release();
        noCells?.Release();
        noData = noCells = null;
    }

    static bool On( WindLayers l ) => l != null && l.Count > 0 && l.dataBuffer != null && l.cellBuffer != null;

    public static int           GPUCount( WindLayers l )  => On( l ) ? l.Count : 0;
    public static ComputeBuffer GPULayers( WindLayers l ) => On( l ) ? l.dataBuffer : Nothing( ref noData , 8 * sizeof( float ) );
    public static ComputeBuffer GPUCells( WindLayers l )  => On( l ) ? l.cellBuffer : Nothing( ref noCells , 3 * sizeof( float ) );

    public static Vector4 GPUMap( WindLayers l )
    {
        if ( !On( l ) || l.island == null ) return new Vector4( 0 , 0 , 1 , 1 );
        Vector3 at   = l.island.transform.position;
        Vector3 size = l.island.terrain.terrainData.size;
        return new Vector4( at.x , at.z , size.x , size.z );
    }

    public static Vector4 GPUGround( WindLayers l )
    {
        return On( l ) ? new Vector4( l.groundReach , l.fadeAbove , Sea , l.blend == Blend.Lerp ? 1 : 0 ) : Vector4.zero;
    }

    public static void Bind( ComputeShader shader , int kernel , WindLayers l )
    {
        shader.SetInt( "_WindLayerCount" , GPUCount( l ) );
        shader.SetBuffer( kernel , "_WindLayers" , GPULayers( l ) );
        shader.SetBuffer( kernel , "_WindLayerCells" , GPUCells( l ) );
        shader.SetVector( "_WindLayersMap" , GPUMap( l ) );
        shader.SetVector( "_WindLayersGround" , GPUGround( l ) );
    }

    public static void Bind( MaterialPropertyBlock block , WindLayers l )
    {
        block.SetInt( "_WindLayerCount" , GPUCount( l ) );
        block.SetBuffer( "_WindLayers" , GPULayers( l ) );
        block.SetBuffer( "_WindLayerCells" , GPUCells( l ) );
        block.SetVector( "_WindLayersMap" , GPUMap( l ) );
        block.SetVector( "_WindLayersGround" , GPUGround( l ) );
    }
}
