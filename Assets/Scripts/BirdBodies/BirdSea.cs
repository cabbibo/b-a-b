using UnityEngine;

// The sea. At rest it is flat; how far the surface is from there right now is how far this has moved , at every point
// by itself. So a bird skis over the crests , a floating one goes up and down , and a runner puts its feet on the wave.
public class BirdSea : BirdPerch
{
    public float level;                                             // without waves
    public System.Func<float , float , float> surface;              // where it really is at x , z. null = flat

    public BirdSea( Vector3 spot , float level , System.Func<float , float , float> surface ) : base( spot ) { this.level = level; this.surface = surface; water = true; }

    private float Wave( float x , float z ) { return surface == null ? 0 : surface( x , z ) - level; }
    public override Vector3 Hold( Vector3 near ) { near.y = level; return near; }
    public override Vector3 Moved( Vector3 rest ) { return Vector3.up * Wave( rest.x , rest.z ); }
    // a big bird lies across small waves , a small one goes up and down every one
    public override Vector3 Lies( Vector3 here , float size )
    {
        if ( surface == null ) return Vector3.up;
        float h = Mathf.Max( .25f , size * .55f );
        return new Vector3( Wave( here.x - h , here.z ) - Wave( here.x + h , here.z ) , 2 * h , Wave( here.x , here.z - h ) - Wave( here.x , here.z + h ) ).normalized;
    }
}
