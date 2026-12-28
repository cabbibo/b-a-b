using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// What the water does. One recipe for the phone page and for Unity: a mark goes in, blobs of water come out, each with
// a place, a speed and a size, and then they only fall.
//
// Big flat things don't make a round splash. From film of rays landing: the water goes out in two sheets, one each side,
// leaning outward and torn into fingers at the top, with a gap where the body was. When the gap shuts, a column stands
// up in the middle. Coming out, the water is dragged up behind and falls back off the wings.

public struct WaterBit
{
    public Vector3 pos;
    public Vector3 vel;
    public float   size;
    public bool    soft;                        // white water: big and see-through. Otherwise a drop
}

public class WingedSplash
{
    public List<WaterBit> blobs = new List<WaterBit>();
    Dice dice = new Dice( 4242 );

    float R()      => dice.Next();
    float Spread() => dice.Next() - .5f;

    void Add( Vector3 pos , Vector3 vel , float size , bool soft )
    {
        WaterBit b = new WaterBit();
        b.pos  = pos;
        b.vel  = vel;
        b.size = size;
        b.soft = soft;
        blobs.Add( b );
    }

    // mostly small, a few big
    float Small( float most ) { float r = R(); return .028f + most * r * r * r; }

    public static bool Mine( Mark kind ) => kind == Mark.Slap || kind == Mark.Jet || kind == Mark.Burst || kind == Mark.Drip;

    // much: 1 = all of it, less for a slower machine
    public void Make( WingMark m , float much )
    {
        blobs.Clear();
        float   s = m.size;
        Vector3 f = Vec.Unit( Vec.Flat( m.vel ) , new Vector3( 0f , 0f , 1f ) );
        Vector3 r = Vec.Cross( Vec.up , f );
        float   k = Mathf.Sqrt( s / 4f );

        if ( m.kind == Mark.Drip ) {
            for ( int i = 0; i < 3; i++ ) Add( m.pos + new Vector3( Spread() , Spread() , Spread() ) * .7f , m.vel * ( .85f + .15f * R() ) + new Vector3( Spread() , Spread() , Spread() ) , .025f + .045f * R() * Mathf.Min( 1f , s ) , false );
            return;
        }

        if ( m.kind == Mark.Slap ) {
            float along = Mathf.Min( 6f , Vec.Flat( m.vel ).magnitude );
            int   n     = (int)( 860f * much * Mathf.Min( 1.2f , .25f + s * .19f ) );
            for ( int i = 0; i < n; i++ ) {
                float side   = i % 2 == 0 ? 1f : -1f;
                float strand = Mathf.Floor( R() * 12f ) / 11f;                       // 0 at the back , 1 at the front
                float u      = Mathf.Sqrt( R() );                                    // up the finger
                float tall   = .62f + .38f * Mathf.Sin( strand * 19f + side * 2f + s * 7f );
                float arch   = .55f + .45f * Mathf.Sin( strand * 3.1416f );
                Vector3 at   = m.pos + r * ( side * s * ( .28f + .34f * arch + .06f * R() ) ) + f * ( ( strand - .42f ) * s * .95f + Spread() * .12f * s );
                Vector3 v    = r * ( side * k * ( .9f + 3.7f * u ) * ( .6f + .5f * arch ) ) + Vec.up * ( k * ( .8f + 9.2f * u * tall * ( .55f + .5f * arch ) ) ) + f * ( ( strand - .2f ) * 2.2f * k + along * .28f * u );
                Add( at , v + new Vector3( Spread() , Spread() , Spread() ) * ( .35f * k ) , Small( .13f * ( 1.15f - u * .8f ) ) * ( .6f + .4f * k ) , false );
            }
            n = (int)( 170f * much );
            for ( int i = 0; i < n; i++ ) {
                float side   = i % 2 == 0 ? 1f : -1f;
                float strand = R();
                float u      = R();
                float arch   = .55f + .45f * Mathf.Sin( strand * 3.1416f );
                Add( m.pos + r * ( side * s * ( .3f + .3f * R() ) ) + f * ( ( strand - .42f ) * s * .9f ) , r * ( side * k * ( .9f + 3.2f * u ) ) + Vec.up * ( k * ( .5f + 7.6f * u * u ) * arch ) + f * ( ( strand - .2f ) * 2f * k + along * .2f ) , ( .5f + .7f * R() * ( 1.15f - u ) ) * Mathf.Min( 1f , .4f + .16f * s ) , true );
            }
            return;
        }

        if ( m.kind == Mark.Jet ) {
            int n = (int)( 260f * much );
            for ( int i = 0; i < n; i++ ) {
                float u = R();
                Add( m.pos + new Vector3( Spread() , 0f , Spread() ) * ( s * .22f * ( 1.2f - u ) ) , new Vector3( Spread() * 1.1f , k * ( 1.4f + 8.2f * u ) , Spread() * 1.1f ) , Small( .15f * ( 1.1f - u ) ) * ( .6f + .4f * k ) , false );
            }
            n = (int)( 50f * much );
            for ( int i = 0; i < n; i++ ) { float u = R(); Add( m.pos + new Vector3( Spread() , 0f , Spread() ) * ( s * .2f ) , new Vector3( Spread() * .7f , k * ( 1f + 6.8f * u ) , Spread() * .7f ) , ( .75f - .4f * u ) * Mathf.Min( 1f , .4f + .16f * s ) , true ); }
            return;
        }

        // Burst: coming out. Most of it is pulled up behind , close to the body , and gives up early
        int c = (int)( 420f * much );
        for ( int i = 0; i < c; i++ ) {
            float u     = R();
            float a     = R() * 6.283f;
            Vector3 d   = r * Mathf.Cos( a ) + f * ( Mathf.Sin( a ) * .6f );
            Add( m.pos + d * ( s * ( .35f + .55f * R() ) ) , m.vel * ( .12f + .62f * u * u ) + d * ( k * ( .4f + 1.5f * R() ) ) + Vec.up * ( k * 1.4f * R() ) , Small( .12f * ( 1.1f - u ) ) * ( .6f + .4f * k ) , false );
        }
        c = (int)( 60f * much );
        for ( int i = 0; i < c; i++ ) { float u = R(); Add( m.pos + ( r * Spread() + f * Spread() ) * ( s * 1.1f ) , m.vel * ( .1f + .4f * u ) , ( .8f - .4f * u ) * Mathf.Min( 1f , .4f + .16f * s ) , true ); }
    }
}
}
