using System;
using UnityEngine;

/*

    The paint on one wind layer : width x width arrows , stretched over the whole island

    It's its own little file ( Assets/Terrains/Data ) so it doesn't sit in the scene. 64 x 64 is 48 KB.
    Painting happens right here on the CPU , it's small enough , with the same brushes and the same sums
    as the ground wind ( PaintTerrainTool.compute , PaintWind )

*/
[PreferBinarySerialization]
public class WindLayerMap : ScriptableObject, ISerializationCallbackReceiver
{
    public const int Smallest = 8;
    public const int Biggest  = 512;

    [SerializeField , HideInInspector] int    width = 64;
    [SerializeField , HideInInspector] byte[] saved;

    [NonSerialized] float[] cells; // x y z , a row at a time from the island's corner
    [NonSerialized] bool    changed;

    // goes up every time the paint changes , so the ones using it know to look again
    [NonSerialized] public int version;

    public int     Width => width;
    public float[] Cells => cells ??= new float[width * width * 3];


    public Vector3 Get( int x , int z )
    {
        var c = Cells;
        int i = ( Mathf.Clamp( z , 0 , width - 1 ) * width + Mathf.Clamp( x , 0 , width - 1 ) ) * 3;
        return new Vector3( c[i] , c[i + 1] , c[i + 2] );
    }

    public void Set( int x , int z , Vector3 wind )
    {
        var c = Cells;
        int i = ( z * width + x ) * 3;
        c[i] = wind.x; c[i + 1] = wind.y; c[i + 2] = wind.z;
        Changed();
    }

    public void Changed()
    {
        changed = true;
        version++;
    }

    // smooth between the 4 closest arrows ( same as sampleWindLayer in WindLayers.cginc )
    public Vector3 Sample( float u , float v )
    {
        float x  = Mathf.Clamp( u * width - .5f , 0 , width - 1 );
        float z  = Mathf.Clamp( v * width - .5f , 0 , width - 1 );
        int   x0 = (int)x;
        int   z0 = (int)z;

        Vector3 a = Vector3.Lerp( Get( x0 , z0 ) , Get( x0 + 1 , z0 ) , x - x0 );
        Vector3 b = Vector3.Lerp( Get( x0 , z0 + 1 ) , Get( x0 + 1 , z0 + 1 ) , x - x0 );
        return Vector3.Lerp( a , b , z - z0 );
    }


    // same order as the ground wind's brushes
    public enum Brush { Direction , UpDown , Calm , Strengthen }

    // one bit of a stroke. at : where on the layer , in metres from the island's corner
    // drag : how far the brush just went ( metres ) , screenUp : and how far up the screen ( pixels )
    // amount : opacity , minus to go the other way
    public void Paint( Vector2 mapSize , Vector2 at , float size , Brush brush , Vector3 drag , float screenUp , float amount )
    {
        float cellX = mapSize.x / width;
        float cellZ = mapSize.y / width;
        size = BrushSize( mapSize , size );

        int x0 = Mathf.Max( Mathf.FloorToInt( ( at.x - size ) / cellX ) , 0 );
        int x1 = Mathf.Min( Mathf.CeilToInt( ( at.x + size ) / cellX ) , width - 1 );
        int z0 = Mathf.Max( Mathf.FloorToInt( ( at.y - size ) / cellZ ) , 0 );
        int z1 = Mathf.Min( Mathf.CeilToInt( ( at.y + size ) / cellZ ) , width - 1 );

        var c = Cells;

        for ( int z = z0; z <= z1; z++ ) {
            for ( int x = x0; x <= x1; x++ ) {
                float dx   = ( x + .5f ) * cellX - at.x;
                float dz   = ( z + .5f ) * cellZ - at.y;
                float edge = Mathf.Clamp01( Mathf.Sqrt( dx * dx + dz * dz ) / size );
                if ( edge >= 1 ) continue;

                int     i    = ( z * width + x ) * 3;
                Vector3 wind = new Vector3( c[i] , c[i + 1] , c[i + 2] );
                Vector3 add  = brush switch {
                    Brush.Direction => drag * amount ,
                    Brush.UpDown    => new Vector3( wind.x * -4 , screenUp * amount , wind.z * -4 ) ,
                    Brush.Calm      => wind * -4 ,
                    _               => wind
                };

                wind += add * ( ( 1 - edge ) * .01f );
                c[i] = wind.x; c[i + 1] = wind.y; c[i + 2] = wind.z;
            }
        }

        Changed();
    }

    // never smaller than the gap between two arrows , or a small brush could miss them all
    public float BrushSize( Vector2 mapSize , float size ) => Mathf.Max( size , Mathf.Max( mapSize.x , mapSize.y ) / width );

    public void Clear()
    {
        Array.Clear( Cells , 0 , Cells.Length );
        Changed();
    }

    // a new resolution , keeping what's painted
    public void Resize( int to )
    {
        to = Mathf.Clamp( to , Smallest , Biggest );
        if ( to == width ) return;

        var next   = new float[to * to * 3];
        int look   = Mathf.Max( 1 , Mathf.CeilToInt( width / (float)to ) ); // going smaller : the average of the ones it covers

        for ( int z = 0; z < to; z++ ) {
            for ( int x = 0; x < to; x++ ) {
                Vector3 sum = Vector3.zero;
                for ( int b = 0; b < look; b++ ) {
                    for ( int a = 0; a < look; a++ ) {
                        sum += Sample( ( x + ( a + .5f ) / look ) / to , ( z + ( b + .5f ) / look ) / to );
                    }
                }

                sum /= look * look;
                int i = ( z * to + x ) * 3;
                next[i] = sum.x; next[i + 1] = sum.y; next[i + 2] = sum.z;
            }
        }

        width = to;
        cells = next;
        Changed();
    }

    public void CopyFrom( WindLayerMap other )
    {
        width = other.width;
        cells = (float[])other.Cells.Clone();
        Changed();
    }


    // saved as plain bytes : a list of numbers would be 10 x the size , and slow
    // ( Unity's undo goes through here too , so Ctrl+Z puts the paint back )
    public void OnBeforeSerialize()
    {
        if ( !changed || cells == null ) return;
        saved = new byte[cells.Length * sizeof( float )];
        Buffer.BlockCopy( cells , 0 , saved , 0 , saved.Length );
        changed = false;
    }

    public void OnAfterDeserialize()
    {
        cells = new float[width * width * 3];
        if ( saved != null && saved.Length == cells.Length * sizeof( float ) ) Buffer.BlockCopy( saved , 0 , cells , 0 , saved.Length );
        changed = false;
        version++;
    }
}
