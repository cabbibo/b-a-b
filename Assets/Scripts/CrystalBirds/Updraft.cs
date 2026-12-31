using System.Collections.Generic;
using UnityEngine;
using WrenUtils;

namespace CrystalBirds
{
// Air that goes up. It takes you with it , and every bird that knows about rising air comes to it: the soaring ones ( CrystalThermal ) go from one of these to the
// next , the giants turn in one when they pass it , and the crystal birds on the ground and the older birds circle in it.
//
// Drag the prefab "Updraft" into any scene. Put it on the ground , and say how wide and how high.
//
// Menu: Bird Island > Birds > Put an updraft here
public class Updraft : CrystalSky
{
    [Header( "The air" )]
    [Tooltip( "In meters." )] public float radius = 24f;
    [Tooltip( "How high it goes , over this object." )] public float height = 120f;
    [Tooltip( "How fast it goes up , in meters a second." )] public float rises = 11f;
    [Tooltip( "How hard it takes you along. 0: only the birds." )] public float lifts = 1.5f;
    [Tooltip( "Slivers that show where it is." )] [Range( 0 , 240 )] public int slivers = 90;

    static readonly List<Updraft> here = new List<Updraft>();
    public static IReadOnlyList<Updraft> All { get { return here; } }
    public float Bottom { get { return transform.position.y; } }
    public float Top    { get { return transform.position.y + height; } }

    protected override Vector3 Middle { get { return transform.position + Vector3.up * height * .5f; } }
    protected override float Reach { get { return height * .5f; } }
    protected override void Make() { }
    protected override void Fly( float dt ) { }
    protected override void OnEnable()  { base.OnEnable(); here.Remove( this ); here.Add( this ); Same(); }
    protected override void OnDisable() { base.OnDisable(); here.Remove( this ); }
    void OnValidate() { Same(); }
    // the older birds look for this one
    void Same() { UpdraftZone z = GetComponent<UpdraftZone>(); if ( z != null ) z.radius = radius; }

    // how much of it there is somewhere , 0 to 1
    public float At( Vector3 p )
    {
        Vector3 d = p - transform.position; float high = d.y; d.y = 0f;
        return Mathf.Clamp01( ( 1f - d.magnitude / ( radius * 1.35f ) ) * 2.2f ) * Mathf.Clamp01( ( height + 8f - high ) / 18f ) * Mathf.Clamp01( ( high + 6f ) / 6f );
    }
    void FixedUpdate()
    {
        if ( !Application.isPlaying || lifts <= 0f || God.instance == null || God.wren == null || God.wren.physics == null || God.wren.physics.rb == null || God.wren.state.onGround ) return;
        float k = At( God.wren.transform.position ); if ( k <= 0f ) return;
        Rigidbody rb = God.wren.physics.rb; God.wren.physics.AddForce( Vector3.up * Mathf.Clamp( ( rises - rb.velocity.y ) * lifts , 0f , 30f ) * k * rb.mass );
    }

    protected override void Also( CrystalBirdDraw d , float dt )
    {
        float t = (float)clock;
        for ( int i = 0; i < slivers; i++ ) {
            float l = Mathf.Repeat( i * .618034f , 1f ) , l2 = Mathf.Repeat( i * .7548777f , 1f ) , k = Mathf.Repeat( l + t * rises * .55f * ( .7f + .6f * l2 ) / Mathf.Max( 1f , height ) , 1f ) , a = i * 2.39996f + t * .5f * ( .6f + l2 ) , r = radius * ( .25f + .95f * Mathf.Sqrt( l2 ) ) * ( .75f + .45f * k );
            float s = ( .5f + .8f * l2 ) * Mathf.Sin( Mathf.PI * k ); if ( s < .05f ) continue; Vector3 o = new Vector3( Mathf.Cos( a ) , 0f , Mathf.Sin( a ) );
            d.Chip( transform.position + o * r + Vector3.up * k * height , Vector3.up + new Vector3( -o.z , 0f , o.x ) * .3f , o , s , AIR , LINE );
        }
    }

    void OnDrawGizmos() { Gizmos.color = new Color( .3f , .8f , 1f , .5f ); Rings( 2 ); }
    void OnDrawGizmosSelected() { Gizmos.color = new Color( .3f , .8f , 1f ); Rings( 5 ); }
    void Rings( int n )
    {
        for ( int k = 0; k < n; k++ ) for ( int i = 0; i < 40; i++ ) { float y = height * k / ( n - 1f ) , a = i * Mathf.PI / 20f , b = a + Mathf.PI / 20f; Gizmos.DrawLine( transform.position + new Vector3( Mathf.Cos( a ) * radius , y , Mathf.Sin( a ) * radius ) , transform.position + new Vector3( Mathf.Cos( b ) * radius , y , Mathf.Sin( b ) * radius ) ); }
    }
}
}
