using UnityEngine;

namespace CrystalBirds
{
// Geese on their way: one V after another , high over everything , in at one end and out at the other , and then in again. They fly the way
// this object points , and this object is where the middle of it is.
//
// Menu: Bird Island > Birds > Put geese in the sky here
public class CrystalSkein : CrystalSky
{
    [Header( "Who" )]
    public CrystalBirdSO kind;
    [Range( .1f , 4f )] public float size = .8f;
    [Range( 1 , 8 )] [Tooltip( "How many Vs there are at a time." )] public int flocks = 3;
    [Range( 3 , 41 )] [Tooltip( "In each. An odd number has a leader and two even arms." )] public int inEach = 21;

    [Header( "The way" )]
    [Tooltip( "From where they come in to where they are gone , in meters." )] public float length = 1300f;
    [Tooltip( "How far to the left and right of here they may pass." )] public float wide = 420f;
    [Tooltip( "How much higher and lower than here." )] public float heights = 22f;
    public float speed = 17f;
    [Range( 0f , 1f )] [Tooltip( "How much of the way there is between one V and the next that nobody can count on." )] public float uneven = .5f;

    [Header( "The V" )]
    [Tooltip( "From one to the next in the arm: back and out , in wingspans." )] public Vector2 step = new Vector2( 1.1f , 1.05f );
    [Tooltip( "Wingbeats a second." )] public float beats = 1.9f;

    float Lap { get { return length * 1.12f; } }            // a little time with nobody before the next
    protected override float Reach { get { return length * .5f; } }
    protected override int Says() { unchecked { return ( ( kind != null ? kind.GetInstanceID() : 0 ) * 31 + flocks ) * 31 + inEach + (int)( size * 1000f ) * 977; } }
    protected override void Make() { if ( kind != null ) for ( int i = 0; i < flocks * inEach; i++ ) Add( kind , size ).there = 0f; }

    // on the way of flock f , the lap'th time it comes , s meters after where it came in. A little to the left and right and up and down , all of them after each other
    Vector3 Way( int f , int lap , float s )
    {
        float a = Mathf.Repeat( Mathf.Sin( f * 12.99f + lap * 78.23f ) * 437.585f , 1f ) , h = Mathf.Repeat( Mathf.Sin( f * 39.35f + lap * 11.14f ) * 271.43f , 1f );
        return new Vector3( ( a * 2f - 1f ) * wide + 16f * Wave( s / 95f , f + lap * .37f ) , ( h * 2f - 1f ) * heights + 5f * Wave( s / 120f , f * .7f + lap ) , s - length * .5f );
    }

    protected override void Fly( float dt )
    {
        Vector3 at = transform.position; Quaternion q = Quaternion.Euler( 0f , transform.eulerAngles.y , 0f ); float gap = Lap / Mathf.Max( 1 , flocks );
        for ( int i = 0; i < all.Count; i++ ) {
            One o = all[i]; int f = i / inEach , n = i % inEach , row = ( n + 1 ) / 2 , side = n % 2 == 0 ? 1 : -1; float w = o.Wide , off = f * gap + uneven * gap * .5f * Mathf.Sin( f * 5.3f );
            double gone = clock * speed + off + Lap * .3f; int lap = (int)( gone / Lap ); float s = (float)( gone - lap * (double)Lap ) - row * step.x * w;
            // nobody holds it exactly
            float sway = Wave( (float)clock * .5f , o.luck ) , bob = Wave( (float)clock * .7f , o.luck + .5f );
            Vector3 p = Way( f , lap , s ) , fwd = ( Way( f , lap , s + 2f ) - p ).normalized , right = Vector3.Cross( Vector3.up , fwd ).normalized;
            p += right * ( side * row * step.y * w + sway * .22f * w ) + Vector3.up * bob * .18f * w + fwd * sway * .15f * w;
            float was = o.there; o.there = Mathf.Clamp01( Mathf.Min( s , length - s ) / 45f ); if ( was <= 0f && o.there > 0f ) Jump( o );
            o.pos = at + q * p; float turn = Vector3.SignedAngle( fwd , Way( f , lap , s + 14f ) - Way( f , lap , s + 12f ) , Vector3.up );
            o.fwd = q * fwd; o.up = q * ( Quaternion.AngleAxis( -Mathf.Clamp( turn * 3f + sway * 4f , -30f , 30f ) , fwd ) * Vector3.up );
            // the beat runs down the arms , and now and then one of them rests its wings
            o.phase = (float)( clock * beats ) - row * .13f + o.luck * .12f; o.beat = Mathf.Lerp( 1f , .25f , Mathf.Clamp01( ( Wave( (float)clock * .33f , o.luck * 3f ) - .55f ) * 4f ) );
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.matrix = Matrix4x4.TRS( transform.position , Quaternion.Euler( 0f , transform.eulerAngles.y , 0f ) , Vector3.one ); Gizmos.color = new Color( .85f , .95f , 1f );
        Gizmos.DrawWireCube( Vector3.zero , new Vector3( wide * 2f , heights * 2f , length ) ); Gizmos.DrawLine( Vector3.back * length * .5f , Vector3.forward * length * .5f );
    }
}
}
