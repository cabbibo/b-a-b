using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// The bodies, as flat patterns: each point says which part it is and where on that part, and WingedCore.cginc
// bends it into place. Nothing here moves. One unit is wing tip to wing tip.

public enum WingedKind { Bat , Swallow , Fish , Manta , Bee }

public class WingedShape
{
    // twelve numbers a point: part , side , along , across | x , y , z , extra | normal , paint
    public List<float> points = new List<float>();
    public List<int>   tris   = new List<int>();
    public int count;

    int Add( float part , float side , float s , float c , float x , float y , float z , float w , float nx , float ny , float nz , float paint )
    {
        points.Add( part ); points.Add( side ); points.Add( s );  points.Add( c );
        points.Add( x );    points.Add( y );    points.Add( z );  points.Add( w );
        points.Add( nx );   points.Add( ny );   points.Add( nz ); points.Add( paint );
        count++;
        return count - 1;
    }

    void Quad( int a , int b , int c , int d )
    {
        tris.Add( a ); tris.Add( b ); tris.Add( c );
        tris.Add( b ); tris.Add( d ); tris.Add( c );
    }

    // Reads a line drawn through a few points: x0 , y0 , x1 , y1 ...
    static float On( float[] line , float x )
    {
        int n = line.Length;
        for ( int i = 0; i + 3 < n; i += 2 ) {
            if ( x > line[i + 2] && i + 5 < n ) continue;
            float t = Mathf.Clamp01( ( x - line[i] ) / Mathf.Max( .0001f , line[i + 2] - line[i] ) );
            t = t * .6f + t * t * ( 3f - 2f * t ) * .4f;
            return line[i + 1] + ( line[i + 3] - line[i + 1] ) * t;
        }
        return line[n - 1];
    }

    static float[] Both( float[] a , float[] b )
    {
        float[] o = new float[a.Length + b.Length];
        for ( int i = 0; i < a.Length; i++ ) o[i] = a[i];
        for ( int i = 0; i < b.Length; i++ ) o[a.Length + i] = b[i];
        return o;
    }

    static float[] Points( float a , float b , float c , float d , float e , float f , float g , float h , float i , float j , float k , float l )
    {
        float[] p = new float[12];
        p[0] = a; p[1] = b; p[2] = c; p[3] = d; p[4] = e; p[5] = f; p[6] = g; p[7] = h; p[8] = i; p[9] = j; p[10] = k; p[11] = l;
        return p;
    }

    // A body: rings along z. fat = radius along it , 0 at the nose .. 1 at the tail
    void Tube( float part , float side , float x , float y , float z0 , float z1 , float[] fat , float wide , float high , int rings , int sides , float paint )
    {
        int first = count;
        for ( int i = 0; i <= rings; i++ ) {
            float t = (float)i / rings;
            float r = On( fat , t );
            float slope = ( On( fat , Mathf.Min( 1f , t + .03f ) ) - On( fat , Mathf.Max( 0f , t - .03f ) ) ) / ( ( z1 - z0 ) * .06f );
            for ( int j = 0; j <= sides; j++ ) {
                float a = j * 6.2832f / sides;
                float s = Mathf.Sin( a );
                float c = Mathf.Cos( a );
                float m = Mathf.Sqrt( 1f + slope * slope );
                Add( part , side , t , (float)j / sides , x + s * r * wide , y + c * r * high , z0 + ( z1 - z0 ) * t , r , s / m , c / m , -slope / m , paint );
            }
        }
        for ( int i = 0; i < rings; i++ ) for ( int j = 0; j < sides; j++ ) {
            int a = first + i * ( sides + 1 ) + j;
            Quad( a , a + 1 , a + sides + 1 , a + sides + 2 );
        }
    }

    // A wing: s from shoulder to tip , c from the front edge to the back. lead and trail say where those edges are.
    void Wing( float part , float side , float[] lead , float[] trail , float scallop , float w , int along , int across , float paint )
    {
        int first = count;
        for ( int i = 0; i <= along; i++ ) {
            float s = (float)i / along;
            float a = On( lead , s );
            float b = On( trail , s );
            if ( scallop > 0f ) {
                // between the fingers the skin pulls in
                float e = s < .42f ? s / .42f : s < .7f ? ( s - .42f ) / .28f : ( s - .7f ) / .3f;
                b += scallop * Mathf.Sin( 3.1416f * e );
            }
            for ( int j = 0; j <= across; j++ ) {
                float c = (float)j / across;
                Add( part , side , s , c , a , b , a + ( b - a ) * c , w , 0f , 1f , 0f , paint );
            }
        }
        for ( int i = 0; i < along; i++ ) for ( int j = 0; j < across; j++ ) {
            int a = first + i * ( across + 1 ) + j;
            Quad( a , a + 1 , a + across + 1 , a + across + 2 );
        }
    }

    // A fan of rays from one point: c is which ray , s is how far along it
    void Fan( float part , float side , float x , float y , float z , float first1 , float last , float long1 , float short1 , int rays , int along , float paint )
    {
        int first = count;
        for ( int i = 0; i <= rays; i++ ) {
            float c = (float)i / rays;
            float l = long1 * ( 1f - .32f * ( 1f - c ) * ( 1f - c ) * ( 1f - c ) * ( 1f - c ) ) + ( short1 - long1 ) * Mathf.Pow( c , 1.35f );
            for ( int j = 0; j <= along; j++ ) Add( part , side , (float)j / along , c , x , y , z , l , first1 + ( last - first1 ) * c , 0f , 0f , paint );
        }
        for ( int i = 0; i < rays; i++ ) for ( int j = 0; j < along; j++ ) {
            int a = first + i * ( along + 1 ) + j;
            Quad( a , a + 1 , a + along + 1 , a + along + 2 );
        }
    }

    void Leaf( float part , float side , Vector3 root , Vector3 mid , Vector3 tip , Vector3 wide , float w , float paint )
    {
        Vector3 n = Vec.Unit( Vec.Cross( tip - root , wide ) , Vec.up );
        int a = Add( part , side , 0f , 0f , root.x - wide.x * .5f , root.y - wide.y * .5f , root.z - wide.z * .5f , w , n.x , n.y , n.z , paint );
        Add( part , side , 0f , 1f , root.x + wide.x * .5f , root.y + wide.y * .5f , root.z + wide.z * .5f , w , n.x , n.y , n.z , paint );
        Add( part , side , .5f , 0f , mid.x - wide.x , mid.y - wide.y , mid.z - wide.z , w , n.x , n.y , n.z , paint );
        Add( part , side , .5f , 1f , mid.x + wide.x , mid.y + wide.y , mid.z + wide.z , w , n.x , n.y , n.z , paint );
        Add( part , side , 1f , .5f , tip.x , tip.y , tip.z , w , n.x , n.y , n.z , paint );
        Quad( a , a + 1 , a + 2 , a + 3 );
        tris.Add( a + 2 ); tris.Add( a + 3 ); tris.Add( a + 4 );
    }

    public static WingedShape Make( WingedKind k , bool small )
    {
        WingedShape o = new WingedShape();
        if      ( k == WingedKind.Bat )     o.Bat( small );
        else if ( k == WingedKind.Swallow ) o.Swallow( small );
        else if ( k == WingedKind.Fish )    o.Fish( small );
        else if ( k == WingedKind.Manta )   o.Manta( small );
        else                                o.Bee( small );
        return o;
    }

    // An arm , a leg or a toe: only the thickness is here. Where it goes is worked out from the bones , so they can't stretch.
    void Limb( float part , float side , float bit , float across , float[] fat , int rings , int sides )
    {
        int first = count;
        for ( int i = 0; i <= rings; i++ ) {
            float t = (float)i / rings;
            float r = On( fat , t );
            for ( int j = 0; j <= sides; j++ ) {
                float a = j * 6.2832f / sides;
                Add( part , side , t , across , Mathf.Sin( a ) , Mathf.Cos( a ) , 0f , r , Mathf.Sin( a ) , Mathf.Cos( a ) , 0f , bit );
            }
        }
        for ( int i = 0; i < rings; i++ ) for ( int j = 0; j < sides; j++ ) {
            int a = first + i * ( sides + 1 ) + j;
            Quad( a , a + 1 , a + sides + 1 , a + sides + 2 );
        }
    }

    void Bat( bool small )
    {
        // fur: a small face , a deep chest , a narrow behind
        Tube( 0f , 0f , 0f , 0f , .172f , -.125f , Both( Points( 0f , .002f , .03f , .011f , .11f , .018f , .17f , .028f , .24f , .0335f , .31f , .030f ) , Points( .37f , .030f , .5f , .046f , .64f , .052f , .78f , .043f , .94f , .023f , 1f , .002f ) ) , 1f , 1f , small ? 10 : 28 , small ? 6 : 14 , 0f );
        for ( int e = -1; e <= 1; e += 2 ) {
            Leaf( 0f , e , new Vector3( e * .016f , .018f , .102f ) , new Vector3( e * .034f , .050f , .112f ) , new Vector3( e * .046f , .080f , .100f ) , new Vector3( .020f , -e * .012f , .006f ) , 0f , 1f );
            Leaf( 0f , e , new Vector3( e * .014f , .018f , .096f ) , new Vector3( e * .032f , .046f , .098f ) , new Vector3( e * .046f , .080f , .100f ) , new Vector3( .018f , -e * .010f , -.012f ) , 0f , 1f );
            Wing( 1f , e , Points( 0f , .062f , .2f , .035f , .42f , .118f , .62f , .1f , .82f , .055f , 1f , -.035f ) ,
                           Points( 0f , -.125f , .2f , -.15f , .42f , -.185f , .7f , -.165f , .86f , -.11f , 1f , -.045f ) , .05f , 0f , small ? 12 : 26 , small ? 4 : 9 , 0f );
            // the skin between the legs
            Wing( 2f , e , Points( 0f , -.09f , .2f , -.1f , .4f , -.105f , .6f , -.11f , .8f , -.115f , 1f , -.12f ) , Points( 0f , -.215f , .2f , -.2f , .4f , -.18f , .6f , -.17f , .8f , -.175f , 1f , -.18f ) , 0f , 0f , small ? 3 : 6 , small ? 3 : 5 , 0f );
            Limb( 3f , e , 3f , 0f , Points( 0f , .012f , .3f , .0085f , .4f , .0085f , .62f , .0055f , .7f , .006f , 1f , .0008f ) , small ? 6 : 15 , small ? 3 : 6 );
            Limb( 3f , e , 4f , 0f , Points( 0f , .015f , .28f , .0085f , .36f , .0085f , .62f , .0045f , .7f , .0052f , 1f , .0055f ) , small ? 6 : 15 , small ? 3 : 6 );
            for ( int i = -2; i <= 2; i += small ? 2 : 1 ) Limb( 4f , e , 5f , i , Points( 0f , .0034f , .3f , .0032f , .6f , .0028f , .75f , .0026f , .9f , .002f , 1f , .0008f ) , small ? 2 : 6 , 3 );
        }
    }

    void Swallow( bool small )
    {
        Tube( 0f , 0f , 0f , 0f , .185f , -.16f , Points( 0f , .002f , .07f , .012f , .2f , .042f , .36f , .044f , .62f , .05f , 1f , .012f ) , 1f , 1f , small ? 8 : 16 , small ? 6 : 12 , 0f );
        for ( int e = -1; e <= 1; e += 2 ) {
            Wing( 1f , e , Points( 0f , .07f , .2f , .085f , .4f , .1f , .62f , .055f , .84f , -.025f , 1f , -.115f ) ,
                           Points( 0f , -.085f , .2f , -.07f , .4f , -.055f , .62f , -.075f , .84f , -.105f , 1f , -.135f ) , 0f , 0f , small ? 8 : 20 , small ? 2 : 6 , 0f );
            Fan( 3f , e , .004f , .004f , -.13f , 1.571f , 1.571f , .135f , .115f , small ? 2 : 5 , 3 , 0f );
        }
    }

    void Fish( bool small )
    {
        Tube( 0f , 0f , 0f , 0f , .36f , -.38f , Points( 0f , .006f , .1f , .04f , .28f , .062f , .5f , .062f , .8f , .032f , 1f , .014f ) , .8f , 1.08f , small ? 9 : 18 , small ? 6 : 12 , 0f );
        for ( int e = -1; e <= 1; e += 2 ) {
            Fan( 1f , e , .04f , .018f , .16f , -.12f , 1.12f , .475f , .17f , small ? 6 : 14 , small ? 3 : 7 , 0f );
            Fan( 2f , e , .022f , -.045f , -.12f , .12f , 1.05f , .2f , .1f , small ? 4 : 8 , small ? 2 : 4 , 0f );
            Leaf( 0f , e , new Vector3( e * .032f , .018f , .285f ) , new Vector3( e * .041f , .02f , .272f ) , new Vector3( e * .034f , .02f , .256f ) , new Vector3( 0f , .015f , 0f ) , 0f , 3f );
        }
        // tail: the lower half is the long one , because that's the oar
        for ( int j = -1; j <= 1; j += 2 ) {
            float l = j < 0 ? .27f : .165f;
            float d = j < 0 ? -.19f : .115f;
            Leaf( 3f , j , new Vector3( 0f , 0f , -.365f ) , new Vector3( 0f , d * .55f , -.38f - l * .42f ) , new Vector3( 0f , d , -.38f - l * .85f ) , new Vector3( 0f , .02f , .022f ) , 0f , 0f );
        }
        Leaf( 0f , 0f , new Vector3( 0f , .045f , -.13f ) , new Vector3( 0f , .082f , -.2f ) , new Vector3( 0f , .07f , -.265f ) , new Vector3( 0f , .012f , .03f ) , 0f , 4f );
    }

    void Manta( bool small )
    {
        for ( int e = -1; e <= 1; e += 2 ) for ( int f = 1; f <= 2; f++ )
            Wing( f , e , Points( 0f , .17f , .1f , .2f , .3f , .155f , .6f , .05f , .85f , -.075f , 1f , -.2f ) ,
                          Points( 0f , -.235f , .1f , -.215f , .3f , -.14f , .6f , -.115f , .85f , -.15f , 1f , -.215f ) , 0f , 0f , small ? 14 : 34 , small ? 6 : 14 , 0f );
        Tube( 3f , 0f , 0f , 0f , -.2f , -.66f , Points( 0f , .013f , .1f , .008f , .3f , .005f , .5f , .004f , .8f , .003f , 1f , .001f ) , 1f , 1f , small ? 6 : 14 , 4 , 0f );
        for ( int e = -1; e <= 1; e += 2 ) Wing( 4f , e , Points( 0f , 0f , .2f , 0f , .4f , 0f , .6f , 0f , .8f , 0f , 1f , 0f ) , Points( 0f , 1f , .2f , 1f , .4f , 1f , .6f , 1f , .8f , 1f , 1f , 1f ) , 0f , 0f , small ? 4 : 9 , small ? 2 : 5 , 0f );
        Leaf( 0f , 0f , new Vector3( 0f , .02f , -.165f ) , new Vector3( 0f , .05f , -.2f ) , new Vector3( 0f , .058f , -.235f ) , new Vector3( 0f , .004f , .018f ) , 0f , 0f );
    }

    void Bee( bool small )
    {
        int q = small ? 6 : 12;
        Tube( 0f , 0f , 0f , -.03f , -.06f , -.6f , Points( 0f , .03f , .12f , .13f , .4f , .17f , .7f , .135f , .9f , .06f , 1f , .008f ) , 1f , .95f , small ? 6 : 14 , q , 0f );
        Tube( 0f , 0f , 0f , .02f , .22f , -.12f , Points( 0f , .03f , .15f , .11f , .4f , .16f , .65f , .155f , .88f , .09f , 1f , .02f ) , 1f , 1f , small ? 5 : 9 , q , 1f );
        Tube( 0f , 0f , 0f , -.01f , .38f , .18f , Points( 0f , .02f , .15f , .075f , .4f , .11f , .65f , .11f , .88f , .06f , 1f , .02f ) , 1.15f , 1f , small ? 4 : 8 , q , 2f );
        for ( int e = -1; e <= 1; e += 2 ) {
            Wing( 1f , e , Points( 0f , .02f , .2f , .035f , .4f , .05f , .7f , .055f , .9f , .035f , 1f , -.02f ) , Points( 0f , -.03f , .2f , -.1f , .4f , -.17f , .7f , -.19f , .9f , -.13f , 1f , -.05f ) , 0f , 0f , small ? 4 : 10 , small ? 2 : 4 , 0f );
            Wing( 2f , e , Points( 0f , 0f , .2f , 0f , .4f , 0f , .6f , 0f , .8f , 0f , 1f , 0f ) , Points( 0f , 1f , .2f , 1f , .4f , 1f , .6f , 1f , .8f , 1f , 1f , 1f ) , 0f , 0f , 3 , small ? 5 : 9 , 0f );
            if ( small ) continue;
            for ( int l = 0; l < 3; l++ ) Leaf( 3f , e , new Vector3( e * .07f , -.09f , .13f - l * .1f ) , new Vector3( e * .16f , -.2f , .15f - l * .13f ) , new Vector3( e * .12f , -.4f , .1f - l * .17f ) , new Vector3( 0f , 0f , .012f + .006f * l ) , l , 0f );
        }
    }
}
}
