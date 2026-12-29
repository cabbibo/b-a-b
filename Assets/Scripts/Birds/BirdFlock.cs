using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// Birds that decide together. The flock is as hungry and as tired as its birds are on average, and it
// goes where that points. Each bird still lands on its own spot, flees on its own, and comes back
// because it's lonely.

public class BirdFlock
{
    public BirdKind kind;
    public List<BirdMind> birds = new List<BirdMind>();

    public Want      want = Want.Wander;
    public BirdPlace place;
    public Vector3   middle;
    public Vector3   lead;       // the point the flock is pouring after
    public Vector3   leadVel;
    public Vector3   home;
    public bool      withYou;    // enough of them trust you that they all come

    float thinkIn = 2f;
    float t;
    float clock;
    float heading;

    public BirdFlock( BirdKind k , Vector3 at , float luck )
    {
        kind    = k;
        home    = at;
        middle  = at;
        lead    = at;
        t       = luck * 50f;
        heading = luck * 6.28f;
    }

    // Loose company keeps its own mind. Everybody else listens, unless they're frightened.
    public bool Leads( BirdMind b ) => kind.company != Company.Loose && birds.Count > 1 && b.want != Want.Safety && !( b.joined && !withYou );

    public void Step( BirdLand land , float dt )
    {
        if ( birds.Count == 0 ) return;
        Vector3 sum = new Vector3( 0f , 0f , 0f );
        float hunger = 0f;
        float tired  = 0f;
        float scared = 0f;
        float coming = 0f;
        foreach ( BirdMind b in birds ) {
            sum    += b.pos;
            hunger += b.hunger;
            tired  += b.tired;
            if ( b.fear > .3f ) scared += 1f;
            if ( b.joined )     coming += 1f;
        }
        float n = birds.Count;
        middle  = sum / n;
        hunger /= n;
        tired  /= n;
        withYou = coming / n > .4f;
        clock  += dt;

        thinkIn -= dt;
        if ( thinkIn <= 0f ) {
            thinkIn = 1f;
            bool night   = kind.awake == Awake.Day && land.dusk > .8f || kind.awake == Awake.Dusk && land.dusk < .2f;
            bool dancing = kind.company == Company.Murmuration && land.dusk > .35f && !night;   // the evening dance
            Want was = want;
            if ( scared / n > .3f || withYou )                          want = Want.Wander;
            else if ( dancing )                                         want = Want.Wander;
            else if ( night )                                           want = Want.Rest;
            else if ( want == Want.Eat )  { if ( hunger < .15f || place == null || place.food < .15f ) want = Want.Wander; }
            else if ( want == Want.Rest ) { if ( tired < .12f ) want = Want.Wander; }
            else if ( kind.walks > .5f && clock > 3f )                  want = Want.Eat;      // these belong on the ground
            else if ( clock > 9f && hunger > .6f && hunger >= tired )   want = Want.Eat;
            else if ( clock > 9f && tired > .6f )                       want = Want.Rest;
            if ( want != was || ( want != Want.Wander && place == null ) ) {
                clock = 0f;
                place = null;
                BirdMind asks = birds[0];
                if ( want == Want.Eat )  place = land.Find( FoodPlace() , middle , 220f , asks , true );
                if ( want == Want.Eat && place == null ) {
                    place = land.FindFar( FoodPlace() , middle , asks );
                    if ( place != null ) home = place.pos;        // they live where the food is from now on
                }
                if ( want == Want.Rest ) place = land.Find( RestPlace() , middle , 220f , asks );
                if ( place == null ) want = Want.Wander;
            }
        }

        MoveLead( land , dt );
    }

    Offer FoodPlace()
    {
        int e = (int)kind.eats;
        if ( ( e & (int)Food.WadeShallows ) != 0 ) return Offer.Shallows;
        if ( ( e & (int)Food.CatchInsects ) != 0 ) return Offer.Insects;
        if ( ( e & (int)Food.DiveForFish ) != 0 )  return Offer.Water;
        if ( ( e & (int)Food.DabbleWater ) != 0 )  return Offer.Water;
        if ( ( e & (int)Food.PeckGround ) != 0 )   return Offer.Ground;
        if ( ( e & (int)Food.PickTrees ) != 0 )    return Offer.Branch;
        return Offer.Ground;
    }

    Offer RestPlace()
    {
        int r = (int)kind.restsOn;
        if ( ( r & (int)RestOn.Branch ) != 0 ) return Offer.Branch;
        if ( ( r & (int)RestOn.Water ) != 0 )  return Offer.Water;
        if ( ( r & (int)RestOn.Cliff ) != 0 )  return Offer.Cliff;
        if ( ( r & (int)RestOn.Shallows ) != 0 ) return Offer.Shallows;
        return Offer.Ground;
    }

    float High() => kind.cruise > 0f ? kind.cruise : 24f;

    // The shape in the air. A murmuration chases a point that never stops folding back on itself;
    // geese chase one that hardly turns.
    void MoveLead( BirdLand land , float dt )
    {
        Vector3 old = lead;
        if ( withYou ) {
            lead = land.you + land.yourVelocity * .5f;
        } else if ( kind.company == Company.Line || kind.company == Company.Pair ) {
            bool  two   = kind.company == Company.Pair;
            float leash = two ? 80f : 200f;
            t += dt;
            heading += Mathf.Sin( t * ( two ? .5f : .13f ) ) * ( two ? .7f : .22f ) * dt;
            float bx = home.x - lead.x;
            float bz = home.z - lead.z;
            if ( bx * bx + bz * bz > leash * leash ) {
                float turn = Mathf.DeltaAngle( heading * 57.29578f , Mathf.Atan2( bx , bz ) * 57.29578f );
                heading += Mathf.Clamp( turn , -1f , 1f ) * ( two ? .8f : .3f ) * dt;
            }
            lead.x += Mathf.Sin( heading ) * kind.speed * dt;
            lead.z += Mathf.Cos( heading ) * kind.speed * dt;
            // wait for them if they've fallen behind
            if ( ( lead - middle ).magnitude > 40f ) lead += ( middle - lead ) * ( 1f - Mathf.Exp( -dt ) );
            float y = land.Surface( lead.x , lead.z ) + High();
            lead.y += ( y - lead.y ) * ( 1f - Mathf.Exp( -dt * .8f ) );
        } else {
            float r = 14f + 1.4f * Mathf.Sqrt( birds.Count );
            t += dt * kind.speed / ( r * 1.9f );
            Vector3 c = home;
            Vector3 p = new Vector3( c.x + r * ( 1.5f * Mathf.Sin( t ) + .7f * Mathf.Sin( t * 2.3f + 1f ) ) , 0f ,
                                     c.z + r * ( 1.3f * Mathf.Cos( t * 1.2f + .6f ) + .5f * Mathf.Sin( t * 2.7f ) ) );
            float hi = High();
            p.y = land.Surface( c.x , c.z ) + hi + Mathf.Min( r , hi * .7f ) * ( .6f * Mathf.Sin( t * 1.7f ) + .25f * Mathf.Sin( t * 3.1f + 2f ) );
            p.y = Mathf.Max( p.y , land.Surface( p.x , p.z ) + Mathf.Min( 7f , hi * .5f ) );
            lead += ( p - lead ) * ( 1f - Mathf.Exp( -dt * 3f ) );
        }
        if ( dt > 0f ) leadVel = ( lead - old ) / dt;
    }

    // Where this bird should be heading to stay in the shape.
    public Vector3 Lead( BirdMind b )
    {
        if ( ( kind.company == Company.Line || kind.company == Company.Pair ) && !withYou ) {
            // half the flock on each arm of the V, each off the wingtip in front
            int     i   = birds.IndexOf( b );
            float   row = Mathf.Floor( ( i + 1f ) / 2f );
            float   lr  = i % 2 == 0 ? 1f : -1f;
            Vector3 f   = new Vector3( Mathf.Sin( heading ) , 0f , Mathf.Cos( heading ) );
            Vector3 rt  = new Vector3( f.z , 0f , -f.x );
            float   gap = kind.wingspan * .95f;
            Vector3 at  = lead + rt * ( lr * row * gap ) - f * ( row * gap * .75f );
            Vector3 to  = f * kind.speed + ( at - b.pos ) * .8f;
            float   m   = to.magnitude;
            return m > kind.speed * 1.5f ? to * ( kind.speed * 1.5f / m ) : to;
        }
        Vector3 d = lead - b.pos;
        float   l = Mathf.Max( .01f , d.magnitude );
        float   s = kind.speed * ( 1f + .45f * Mathf.Clamp01( l / 40f ) );
        // keep most of the way it's already going, so the flock bends and doesn't snap
        Vector3 dir = d / l * Mathf.Min( 1f , l / 10f ) + b.vel / Mathf.Max( 1f , kind.speed ) * .9f;
        float   dl  = Mathf.Max( .01f , dir.magnitude );
        return dir * ( s / dl );
    }
}
}
