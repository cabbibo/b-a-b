using UnityEngine;

namespace LivingBirds
{
// One bird in the scene. It has no Update: Birdscape moves all of them in one loop.
// The mind says where it is and what it's doing , the body draws it.
public class LivingBird : MonoBehaviour
{
    public LivingBirdSO bird;

    public BirdMind mind;
    public BirdBody body;

    [System.NonSerialized] public float waited;     // time since it last thought
    [System.NonSerialized] public float grown;      // 0 just arrived .. 1
    [System.NonSerialized] public bool  toldHome;
    [System.NonSerialized] public bool  painted;    // out of a painted flock that's close to you , and goes back to it
    [System.NonSerialized] public BirdRespawn keeper;       // the place it comes back to , if it has one

    BirdLanding landing;                            // each kind's own way down , onto a branch , running it off on the ground , or skiing on the water
    BirdLaunch  launch;                             // and up again
    bool sat;                                       // it was sitting a moment ago
    BirdPlace satAt;
    float ran;                                      // seconds since the feet touched

    // The swoop goes under the perch , so there has to be room for it all the way in. If not , it lands the simple way.
    bool AirBelow()
    {
        float low = mind.spot.y - bird.body.landing.dip * mind.kind.wingspan * .5f;
        for ( int i = 0; i < 6; i++ ) {
            Vector3 p = mind.spot + ( mind.pos - mind.spot ) * ( i / 5f );
            if ( Mathf.Min( low , p.y ) < mind.land.Surface( p.x , p.z ) + mind.kind.wingspan * .25f ) return false;
        }
        return true;
    }

    // Open ground it can come down on , with nothing in the way of the slope in.
    bool Runway()
    {
        Offer o = mind.place.offer;
        if ( mind.place.radius <= 0f ) return false;
        for ( int i = 1; i < 6; i++ ) {
            Vector3 p = mind.spot + ( mind.pos - mind.spot ) * ( i / 5f );
            if ( p.y < ( o == Offer.Water ? mind.land.Surface( p.x , p.z ) : mind.land.Ground( p.x , p.z ) ) + .05f * i * mind.kind.wingspan ) return false;
        }
        // on the water it slides on past the spot it aims for , and before it
        if ( o == Offer.Water ) for ( int i = 0; i < 8; i++ ) {
            float a = i * .785f , r = mind.kind.wingspan * 3f;
            if ( mind.land.Ground( mind.spot.x + Mathf.Sin( a ) * r , mind.spot.z + Mathf.Cos( a ) * r ) > mind.land.water - .1f ) return false;
        }
        return true;
    }

    // Not while it's still flying the other way: the mind brings it round first.
    bool Turned()
    {
        Vector3 to = mind.spot - mind.pos , v = mind.vel; to.y = v.y = 0f;
        return v.magnitude < mind.kind.wingspan || Vector3.Dot( to , v ) > .35f * to.magnitude * v.magnitude;
    }

    float Scale() => mind.kind.wingspan / Mathf.Max( .01f , bird.body.wingspan );

    // Live for a moment , then show it.
    public void Step( float dt )
    {
        mind.Step( dt );
        if ( mind.gone ) grown = 0f;                    // in the sea: it grows again when it's back at the top

        // The body flies its own landing: up onto a branch or a ledge with air under it , or down onto the ground ,
        // running off what speed is left. Take fright halfway and the mind has it back at once.
        if ( bird.body != null && bird.body.landing.full && mind.act == Act.Land && mind.place != null && !mind.flownIn && mind.place.offer != Offer.Trunk ) {
            bool ground = Runway();
            if ( Turned() && ( ground || ( mind.place.radius <= 0f && AirBelow() ) ) ) {
                if ( landing == null ) landing = new BirdLanding();
                landing.Habits = body.Habits;           // it has its own ways , and keeps them
                mind.pos -= mind.vel * dt;              // this moment is flown by the body
                landing.Begin( bird.body , mind.pos , mind.vel , BirdHolds.At( mind.place , mind.spot , ground , mind.land ) , mind.spot , Scale() , ground );
                mind.flownIn = true;
                ran = 0f;
            }
        }
        if ( mind.flownIn ) {
            BirdBodyPose p = landing.Step( dt );
            // on its way round for another go with something in front of it: it looks for another place instead
            if ( landing.GaveUp || ( landing.Rounding && mind.ahead < mind.kind.wingspan + mind.vel.magnitude * .5f ) ) { mind.Shoo(); Show(); return; }           // somebody is in the way and there is no room beside them
            mind.vel    = p.velocity;
            mind.facing = p.facing.normalized;
            mind.effort = p.effort;
            if ( !landing.Touched ) {
                if ( landing.Rounding ) landing.Raise( mind.land.Top( landing.Position.x , landing.Position.z ) + mind.kind.wingspan * .5f , dt );
                p.position = mind.pos = landing.Position;
            }
            else {
                mind.pos = p.position;
                // to the mind the sea is flat. The body goes up and down on it
                if ( landing.On.water ) mind.pos.y = mind.land.water;
                else {
                    if ( landing.RunSeconds > 0f ) mind.pos.y = Mathf.Max( mind.land.Ground( mind.pos.x , mind.pos.z ) , mind.spot.y - 2f );
                    p.position = mind.pos;
                }
                if ( p.motion == BirdMotion.Perched && ran >= landing.RunSeconds ) { mind.spot = mind.pos; mind.Touchdown(); }     // where it really stands
                ran += dt;
            }
            Draw( p );
        }
        else if ( Leaving( dt ) ) {}
        else {
            if ( landing != null && ( landing.Coming || landing.Rounding ) ) landing.Cancel();       // took fright halfway
            Show();
        }
        sat = mind.act == Act.Sit;
        if ( sat && mind.place != null ) satAt = mind.place;
    }

    // The body does its own take-off too: gets down , then leaps , springs , drops off the branch or runs for it ,
    // whichever is its way ( BirdSpeciesSO.takeOff ). true = it has been drawn.
    bool Leaving( float dt )
    {
        if ( mind.act != Act.TakeOff || bird.body == null || !bird.body.landing.full ) return false;
        float half = mind.kind.wingspan * .5f;
        if ( !mind.flownOut ) {
            if ( !sat || grown < 1f || satAt == null || satAt.offer == Offer.Trunk ) return false;
            if ( launch == null ) launch = new BirdLaunch();
            Vector3 from = body.On != null ? body.Stance : mind.pos;
            if ( body.On == null ) body.On = BirdHolds.At( satAt , from , satAt.radius > 0f , mind.land );
            BirdTakeOffKind kind = bird.body.takeOff.kind;
            if ( body.On.water ) from.y = mind.land.water;
            // dropping off needs air to drop into , running needs somewhere to run
            Vector3 there = from + mind.offTo * ( half * 5f );
            if ( kind == BirdTakeOffKind.Drop && from.y - Mathf.Max( mind.land.Surface( from.x , from.z ) , mind.land.Surface( there.x , there.z ) ) < 2f + half * 2f ) kind = BirdTakeOffKind.Leap;
            if ( kind == BirdTakeOffKind.Run && body.On.water && mind.land.Ground( there.x , there.z ) > mind.land.water - .1f ) kind = BirdTakeOffKind.Leap;
            if ( kind == BirdTakeOffKind.Run && Mathf.Abs( mind.land.Surface( there.x , there.z ) - from.y ) > half * 2.5f ) kind = BirdTakeOffKind.Leap;
            launch.Begin( body , mind.offTo , mind.Startled() ? 1f : Random.Range( .05f , .5f ) , kind );
            mind.flownOut = true;
        }
        BirdBodyPose p = launch.Step( dt );
        if ( launch.Air > 0f ) launch.Raise( mind.land.Top( launch.Position.x , launch.Position.z ) + Mathf.Min( half * .35f , bird.body.StandHeight * Scale() * .7f + half * launch.Air ) , dt );
        p.position  = launch.Position;
        mind.pos    = launch.Position;
        mind.vel    = launch.Velocity;
        mind.facing = p.facing.normalized;
        mind.effort = p.effort;
        // from here the mind steers: when it's properly up , or sooner if there's a tree in the way
        if ( launch.Away || ( launch.Air > .3f && mind.ahead < half * 2f + mind.vel.magnitude * .8f ) ) mind.Airborne();
        Draw( p );
        return true;
    }

    // It has gone into the sea and nobody is thinking for it any more. False when it's out of sight.
    public bool GoUnder( float dt )
    {
        mind.pos  += new Vector3( mind.vel.x * .3f , -mind.kind.wingspan * 1.6f - .5f , mind.vel.z * .3f ) * dt;
        if ( ( grown -= dt * 1.1f ) <= 0f ) { gameObject.SetActive( false ); return false; }
        Show();
        return true;
    }

    // Tell the body what the mind is doing.
    public void Show()
    {
        BirdBodyPose p = new BirdBodyPose();
        p.position = mind.pos;
        p.velocity = mind.vel;
        p.facing   = mind.facing;
        p.effort   = mind.effort;
        p.bank     = mind.Lean() * Mathf.Rad2Deg;

        switch ( mind.move ) {
            case BirdMove.Glide:   p.motion = BirdMotion.Gliding;  break;
            case BirdMove.Hover:   p.motion = BirdMotion.Hovering; break;
            case BirdMove.Land:    p.motion = BirdMotion.Landing;  break;       // mind.ToPerch() is how far is left
            case BirdMove.TakeOff: p.motion = BirdMotion.Flapping; p.effort = 1f; break;
            case BirdMove.Perched:
            case BirdMove.Ground:  p.motion = BirdMotion.Perched;  p.velocity = Vector3.zero; break;
            default:               p.motion = BirdMotion.Flapping; break;
        }

        if ( bird.body == null ) { transform.position = mind.pos; return; }

        p.mood = Mood();

        // on the water it goes up and down with the waves , and floats instead of standing on top. Once it has landed there
        // itself the body knows how deep
        if ( p.motion == BirdMotion.Perched && mind.place != null && mind.place.offer == Offer.Water ) {
            p.position.y += mind.land.Sea( p.position.x , p.position.z ) - mind.land.water;
            if ( !( body.Settling && body.On != null && body.On.water ) )
                p.position.y -= ( bird.body.StandHeight / Mathf.Max( .01f , bird.body.wingspan ) - .03f ) * mind.kind.wingspan;
        }

        Draw( p );
    }

    // What it's up to while it sits , and wings shut in the air. The mind decides , the body knows how that looks.
    BirdBodyMood Mood()
    {
        BirdBodyMood m = new BirdBodyMood();
        m.peck    = mind.peck;
        m.tips    = mind.place != null && mind.place.offer == Offer.Water && mind.kind.wingspan < 4f && ( mind.kind.eats & Food.DabbleWater ) != 0;
        m.preen   = mind.preen * mind.preenSide;
        m.stretch = mind.stretch;
        m.shake   = mind.shake;
        m.flick   = mind.flick;
        m.lean    = mind.lean * ( mind.place != null && mind.place.offer == Offer.Trunk ? .2f : 1f );
        m.dance   = mind.kind.dance > 0f ? mind.show : 0f;
        m.fan     = mind.kind.fan > 0f ? mind.show : 0f;
        m.tuck    = mind.tucked && mind.kind.flight != FlightStyle.Flutter ? 1f : mind.sailing ? .6f : 0f;
        if ( mind.OnFoot() && !mind.Hops() ) m.walk = mind.walking;
        return m;
    }

    void Draw( BirdBodyPose p )
    {
        transform.position = mind.pos;
        body.species = bird.body;
        body.scale   = Scale() * Mathf.SmoothStep( 0f , 1f , grown );
        body.SetPose( p );
    }

    private void OnDrawGizmosSelected()
    {
        if ( mind == null ) return;
        Gizmos.color = Color.yellow;
        if ( mind.place != null ) { Gizmos.DrawLine( mind.pos , mind.spot ); Gizmos.DrawWireSphere( mind.spot , .4f ); }
        Gizmos.color = new Color( 1f , .4f , .3f , .5f );
        Gizmos.DrawWireSphere( mind.pos , mind.kind.nerve );
    }
}
}
