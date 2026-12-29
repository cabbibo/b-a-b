using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// One bird's mind.
//
// It has five wants: hunger, tiredness, loneliness, boredom and fear. The first four fill up on their
// own ( how fast is what makes a hummingbird a hummingbird ), fear comes from you. Whichever is loudest
// picks a place in the land that answers it, and the bird goes there. Takeoffs, landings, squabbles and
// chases come out of that; none of them is scripted.
//
// Everything is in seconds and units per second, so it flies the same at any frame rate.

public enum Want { Wander , Eat , Rest , Company , Play , Safety }

// What its body should be showing. BirdMind doesn't know what the body is made of.
public enum BirdMove
{
    Perched , // sitting still, wings folded
    Ground ,  // on the ground or in the shallows, walking or hopping, wings folded
    Flap ,
    Glide ,
    Hover ,
    Land ,    // braking. ToPerch() says how far is left
    TakeOff
}

public enum Act { Fly , Land , Sit , TakeOff , Sip , Hunt , Circle , Flee , Visit , ChaseFriend , Hop , Plunge , Stoop }

public class BirdMind
{
    public BirdKind  kind;
    public BirdLand  land;
    public BirdFlock flock;      // null for birds that decide for themselves
    public Dice      dice;

    // wants, 0..1
    public float hunger;
    public float tired;
    public float lonely;
    public float bored;
    public float fear;

    // about you
    public float trust;          // grows when you fly gently alongside
    public float breath = 1f;    // what it has left to run on
    public bool  spent;          // out of breath: heading home, and you can follow
    public bool  ledYouHome;     // got home with you right behind it
    public bool  joined;         // flying with you
    public float distance = 999f;

    public Want want = Want.Wander;
    public Act  act  = Act.Fly;
    public BirdPlace place;
    public BirdPlace lastPlace;
    public Vector3   spot;       // exactly where in that place
    public Vector3   home;
    public BirdMind  friend;
    public List<BirdMind> friends = new List<BirdMind>();

    public Vector3  pos;
    public Vector3  vel;
    public Vector3  facing = new Vector3( 0f , 0f , 1f );
    public float    bank;
    public float    effort;
    public BirdMove move = BirdMove.Flap;

    // Sitting birds are never still. The body shows these however it can, all 0..1 unless it says so.
    public float peck;           // head down to the ground
    public float preen;          // head turned round into its feathers ( which side: preenSide )
    public float preenSide = 1f;
    public float stretch;        // wings eased open
    public float shake;          // the whole bird, a quick ruffle
    public float flick;          // tail
    public float lean;           // -1..1. How it happens to be standing: no two the same, and it changes
    public float show;           // dancing, or fanning its tail
    public bool  tucked;         // wings shut in the air: between bounds, or falling on something
    public float splash;         // 1 the moment it hits the water
    public float walking;        // how fast it's going on foot

    // true while the body flies the landing itself ( LivingBird does that for birds that know how )
    public bool    flownIn;
    // The same on the way out: the body crouches , runs or springs , and says when it is flying ( Airborne ).
    public bool    flownOut;
    public Vector3 offTo = new Vector3( 0f , 0f , 1f );     // the way it wants to leave , flat
    public bool    Startled() => startled;

    // what's ahead, if anything solid is ( the scene fills this in )
    public float   ahead = 999f;
    public Vector3 aheadNormal = new Vector3( 0f , 1f , 0f );

    float clock;                 // how long it's been doing this
    float thinkIn;
    float lookIn;
    float alarmIn = -1f;
    float alarmBy;
    float dodgeIn;
    float roll;
    float spin;                  // roll on its way
    float round;                 // which way it's swinging round , -1 or 1
    float swingWay;
    Vector3 swing = new Vector3( 0f , 0f , 0f );       // how fast it's turning
    Vector3 kick  = new Vector3( 0f , 0f , 0f );       // speed on its way
    float side = 1f;
    float luck;                  // 0..1, fixed: small differences between birds of a kind
    float beatFor;
    float glideFor;
    float heading;
    float height;
    float stayFor;
    bool  startled;
    float hopIn;
    public bool hopping;
    bool  pushed;                                               // told to go , this moment
    public BirdSlider slide;                                    // the ones that can't fly
    float lying;
    public bool  sailing;                                       // on its belly , down the slope
    public bool  gone;                                          // in the sea , and done: it comes back at the top when you do
    int   visits;
    float tossed;                // caught in your wind
    float nothing;               // looked for food and there wasn't any: don't fret about it for a while
    float jerkIn;                // frenetic ones: until the next dart
    Vector3 jerkTo;
    float hang;                  // hovering over its food for this much longer
    float hunted;                // a falcon came through
    Vector3 scary;
    bool  running;
    float fussIn;                // sitting: until it does something about it
    int   fuss;
    float fussFor;
    float stayAt;                // when it started that
    float leanTo;
    float showIn = 5f;
    float showFor;
    float near = 999f;           // how far the closest of its own kind is

    public BirdMind( BirdKind k , BirdLand l , Vector3 at , uint seed )
    {
        kind    = k;
        land    = l;
        pos     = at;
        home    = at;
        dice    = new Dice( seed + 1u );
        luck    = dice.Next();
        hunger  = kind.eats == 0 ? 0f : dice.Next() * .9f;
        showIn  = dice.Range( 2f , 14f );
        leanTo  = dice.Range( -1f , 1f );
        lean    = leanTo;
        tired   = dice.Next() * .7f;
        lonely  = dice.Next() * .5f;
        bored   = dice.Next() * .9f;
        side    = dice.Next() < .5f ? -1f : 1f;
        heading = dice.Next() * 6.28f;
        height  = CruiseHeight() * dice.Range( .6f , 1.3f );
        thinkIn = dice.Next();
        facing  = new Vector3( Mathf.Sin( heading ) , 0f , Mathf.Cos( heading ) );
        vel     = facing * kind.speed;
    }

    // ── Small helpers ────────────────────────────────────────────────────────────────────────────
    static float Lerp( float a , float b , float t ) => a + ( b - a ) * Mathf.Clamp01( t );
    static Vector3 Flat( Vector3 v ) => new Vector3( v.x , 0f , v.z );
    static Vector3 Unit( Vector3 v , Vector3 otherwise )
    {
        float m = v.magnitude;
        return m > .001f ? v / m : otherwise;
    }
    static Vector3 RightOf( Vector3 f ) => Unit( new Vector3( f.z , 0f , -f.x ) , new Vector3( 1f , 0f , 0f ) );

    bool Has( Food f )   => ( (int)kind.eats & (int)f ) != 0;
    bool Rests( RestOn r ) => ( (int)kind.restsOn & (int)r ) != 0;
    bool Sitting()       => act == Act.Sit || act == Act.Hop;
    bool Hopper()        => kind.flight == FlightStyle.Hop;
    public bool Hops()   => kind.weight < .2f && kind.walks < .1f;       // on foot: both feet at once
    public bool OnFoot() => act == Act.Sit && hopping;                   // going somewhere on the ground

    // How far from its waking hours it is: 0 wide awake, 1 should be asleep.
    float Sleepy()
    {
        if ( kind.awake == Awake.Day )  return Mathf.Clamp01( ( land.dusk - .55f ) * 3f );
        if ( kind.awake == Awake.Dusk ) return Mathf.Clamp01( ( .35f - land.dusk ) * 3f );
        return 0f;
    }

    float CruiseHeight()
    {
        if ( kind.cruise > 0f )                   return kind.cruise;
        if ( kind.flight == FlightStyle.Flutter ) return 2.2f;
        if ( kind.flight == FlightStyle.Hover )   return 5f;
        if ( kind.flight == FlightStyle.Soar )    return 45f;
        return Lerp( 6f , 24f , kind.weight );
    }

    // The loudest want, for settling who gets the branch.
    public float Need() => Mathf.Max( hunger , tired );

    void Go( Act a ) { act = a; clock = 0f; flownIn = flownOut = false; }

    public void Leave()
    {
        if ( place == null ) return;
        place.here.Remove( this );
        lastPlace = place;
        place = null;
    }

    // Somebody hungrier wants this branch.
    public void Shoo()
    {
        Leave();
        want = Want.Wander;
        thinkIn = dice.Range( 1.5f , 3f );
        if ( Sitting() ) TakeOff( false ); else Go( Act.Fly );
    }

    // A neighbour has taken fright. It reaches us a moment later.
    public void Hear( float delay , float how )
    {
        if ( alarmIn > 0f ) return;
        alarmIn = delay + .03f + .1f * luck;
        alarmBy = how;
    }

    // Something with talons came past.
    public void Hunted( BirdMind by , float delay )
    {
        scary  = by.pos;
        hunted = 2.5f;
        if ( Hopper() ) return;
        Hear( delay , .9f );
    }

    void TakeOff( bool scared )
    {
        running = false;
        startled = scared;
        hopping  = false;
        lookIn   = 0f;
        Go( Act.TakeOff );
    }

    // ── A moment in its life ─────────────────────────────────────────────────────────────────────
    public void Step( float dt )
    {
        clock += dt;
        tucked = false;
        splash = Mathf.Max( 0f , splash - dt * 2f );
        hunted  = Mathf.Max( 0f , hunted - dt );
        nothing = Mathf.Max( 0f , nothing - dt );
        FillUp( dt );
        NoticeYou( dt );

        Vector3 before = pos;
        thinkIn -= dt;
        if ( fear > .5f ) TakeFright();
        else if ( thinkIn <= 0f ) { thinkIn = dice.Range( .5f , .9f ); Think(); }

        if      ( act == Act.Sit )         DoSit( dt );
        else if ( act == Act.Hop )         DoHop( dt );
        else if ( act == Act.Land )        DoLand( dt );
        else if ( act == Act.TakeOff )     DoTakeOff( dt );
        else if ( act == Act.Sip )         DoSip( dt );
        else if ( act == Act.Hunt )        DoHunt( dt );
        else if ( act == Act.Circle )      DoCircle( dt );
        else if ( act == Act.Flee )        DoFlee( dt );
        else if ( act == Act.Visit )       DoVisit( dt );
        else if ( act == Act.ChaseFriend ) DoChaseFriend( dt );
        else if ( act == Act.Plunge )      DoPlunge( dt );
        else if ( act == Act.Stoop )       DoStoop( dt );
        else                               DoFly( dt );
        // changing its mind takes no time: it flies on meanwhile
        if ( ( pos - before ).sqrMagnitude < 1e-10f && !Sitting() && !flownIn && !flownOut && act != Act.Hop ) pos += vel * dt;
        Fidget( dt );
    }

    void FillUp( float dt )
    {
        float asleep = Sleepy();
        if ( kind.eats != 0 ) hunger = Mathf.Min( 1f , hunger + dt / kind.hungryAfter * ( 1f - asleep ) );
        // flapping is work, gliding hardly any: that's why vultures stay up and sparrows don't
        if ( !Sitting() ) tired = Mathf.Min( 1f , tired + dt / kind.tiredAfter * ( .25f + 1.1f * effort ) + dt * asleep * .15f );
        else if ( asleep > .5f ) tired = Mathf.Max( tired , .6f );
        if ( kind.restsOn == 0 ) tired = 0f;                    // never comes down
        bored = Mathf.Min( 1f , bored + dt / kind.boredAfter * ( 1f - asleep ) );
        if ( kind.company != Company.Alone ) {
            bool among = kind.company == Company.Loose ? friends.Count > 0 || near < 22f + kind.wingspan * 5f : friends.Count > 1;
            if ( among ) lonely = Mathf.Max( 0f , lonely - dt * .2f );
            else         lonely = Mathf.Min( 1f , lonely + dt / kind.lonelyAfter );
        }
    }

    // ── You ──────────────────────────────────────────────────────────────────────────────────────
    void NoticeYou( float dt )
    {
        if ( alarmIn > 0f ) {
            alarmIn -= dt;
            if ( alarmIn <= 0f ) fear = Mathf.Max( fear , alarmBy );
        }

        dodgeIn -= dt;

        if ( !land.youAreHere ) {
            distance = 999f;
            fear     = Mathf.Max( 0f , fear - dt * .4f );
            trust    = Mathf.Max( 0f , trust - dt * .1f );
            breath   = Mathf.Min( 1f , breath + dt / ( kind.breath * 2f ) );
            if ( breath > .6f ) spent = false;
            joined   = false;
            return;
        }

        Vector3 from    = pos - land.you;
        float   d       = Mathf.Max( .01f , from.magnitude );
        Vector3 yv      = land.yourVelocity;
        float   ys      = yv.magnitude;
        float   closing = Vector3.Dot( yv , from ) / d;     // + when you're coming at me
        distance = d;

        // Come in slowly and you get much closer. A hungry bird dares more, a drinking one hardly looks
        // up, and one that trusts you lets you right in.
        float reach = kind.nerve * ( .3f + .7f * Mathf.Clamp01( closing / 25f ) )
                    * ( 1f - .6f * trust ) * ( 1f - .3f * hunger ) * ( act == Act.Sip ? .7f : 1f );
        if ( act == Act.Visit ) reach *= .35f;              // it came to you, so it isn't scared of you

        if ( d < reach ) fear = Mathf.Min( 1.4f , fear + dt * ( 3f + 26f * ( 1f - d / reach ) ) );
        else             fear = Mathf.Max( 0f , fear - dt * .45f );

        // The air you drag along. Come at a butterfly fast and you blow it out of your own way;
        // a vulture doesn't notice. Slow down and there's no wind at all.
        float wash  = 7f + kind.wingspan;
        float light = ( 1f - kind.weight ) * ( 1f - kind.weight ) * ( 1f - kind.weight );
        tossed = Mathf.Max( 0f , tossed - dt * 1.4f );
        if ( d < wash && ys > 9f && closing > 0f && light > .1f ) {
            float   w    = light * ( 1f - d / wash ) * Mathf.Clamp01( ( ys - 9f ) / 8f );
            Vector3 over = from / d + new Vector3( 0f , .5f , 0f );
            vel   += ( over * .8f + yv * ( .6f / ys ) ) * ( ys * w * dt * 11f );
            roll  += side * w * dt * 22f;
            tossed = Mathf.Min( 1f , tossed + w * dt * 9f );
            if ( Sitting() && w > .15f ) { Leave(); TakeOff( false ); }
        }

        // Fly beside a bird, at its speed, and it starts to count you as one of its own.
        float friendly = kind.company == Company.Alone ? kind.nosy : kind.company == Company.Loose ? .3f + .7f * kind.nosy : 1f;
        bool  alongside = d < 16f + kind.wingspan * 3f && !Sitting() && act != Act.Flee
                          && ( yv - vel ).magnitude < Mathf.Max( 5f , ys * .45f );
        bool  sittingBy = Sitting() && d < kind.nerve && ys < 5f;
        if ( alongside || sittingBy ) trust = Mathf.Min( 1f , trust + dt * .16f * friendly );
        else                          trust = Mathf.Max( 0f , trust - dt * ( fear > .5f ? .25f : .03f ) );
        if ( joined ? trust < .3f || d > 90f : trust > .55f ) joined = !joined;

        if ( act == Act.Flee && d < kind.nerve * 1.5f + 10f ) breath = Mathf.Max( 0f , breath - dt / kind.breath );
        else                                                  breath = Mathf.Min( 1f , breath + dt / ( kind.breath * 2f ) );
        if ( breath <= 0f ) spent = true;
        if ( breath > .6f ) spent = false;

        // Just as you're about to touch it: a jink. It costs breath, so it can't do it forever.
        if ( !Sitting() && act != Act.TakeOff && !spent && dodgeIn <= 0f && kind.dodge > 0f && closing > 6f && d / closing < .34f ) {
            fear = Mathf.Max( fear , .7f );
            Vector3 right = RightOf( Unit( yv , facing ) );
            if ( Vector3.Dot( right , from ) < 0f ) right = -right;
            kick   += right * Lerp( 5f , 19f , kind.dodge ) + new Vector3( 0f , Lerp( 1f , 6f , kind.dodge ) , 0f );
            float over1 = Vector3.Dot( right , RightOf( facing ) ) > 0f ? 1f : -1f;
            if ( kind.dodge > .5f ) roll += over1 * 6.283f;                 // all the way round
            else                    spin += over1 * 1.1f;
            breath  = Mathf.Max( .01f , breath - .12f );
            dodgeIn = Lerp( 4f , .6f , kind.dodge );
        }
    }

    void TakeFright()
    {
        if ( act == Act.Flee || act == Act.TakeOff || ( Hopper() && Sitting() ) ) {
            if ( want != Want.Safety ) { want = Want.Safety; land.Alarm( this ); }
            return;
        }
        // walkers leg it first, and only go up when you're nearly on them
        if ( kind.walks > .5f && act == Act.Sit && place != null && place.radius > 0f && place.offer != Offer.Water
             && land.youAreHere && distance > kind.nerve * .4f && hunted <= 0f ) {
            if ( running && hopping ) return;
            Vector3 off = Unit( Flat( pos - land.you ) , facing );
            off  = Unit( off + RightOf( off ) * dice.Range( -.9f , .9f ) , off );
            Vector3 to = pos + off * dice.Range( 3f , 6f );
            to.y = land.Ground( to.x , to.z );
            if ( to.y > land.water + .2f ) {
                if ( !running ) land.Alarm( this );
                spot    = to;
                running = true;
                hopping = true;
                return;
            }
        }
        want       = Want.Safety;
        ledYouHome = false;
        land.Alarm( this );
        bool sat = Sitting();
        Leave();
        if ( Hopper() ) { Go( Act.Hop ); return; }
        if ( sat ) TakeOff( true ); else { side = dice.Next() < .5f ? -1f : 1f; Go( Act.Flee ); }
    }

    // ── Choosing ─────────────────────────────────────────────────────────────────────────────────
    void Think()
    {
        if ( act == Act.TakeOff || act == Act.Flee || act == Act.Land || act == Act.Plunge || act == Act.Stoop ) return;
        if ( act == Act.Sit && show > .3f ) return;

        // busy with something that isn't finished
        if ( want == Want.Eat  && hunger > .08f && place != null && place.food > .05f && hunger > tired - .4f ) return;
        if ( want == Want.Rest && place != null && ( tired > .06f || Sleepy() > .3f ) && ( hunger < .95f || nothing > 0f ) ) return;
        if ( act == Act.Visit || act == Act.ChaseFriend || ( act == Act.Circle && clock < 5f ) ) return;

        if ( flock != null && flock.Leads( this ) ) { FollowFlock(); return; }

        if ( joined ) { want = Want.Company; Leave(); if ( Sitting() ) TakeOff( false ); else Go( Act.Fly ); return; }

        // Wants get loud slowly and then all at once.
        float eat    = hunger * hunger;
        float rest   = tired * tired * 1.05f + Sleepy() * 2f;
        float lone   = lonely * lonely * .8f;
        float play   = bored * bored * .6f * ( 1f - Sleepy() );
        float reach  = 40f + kind.speed * 9f;

        if ( nothing > 0f ) eat = 0f;
        if ( eat > .2f && eat >= rest && eat >= lone && FindFood( reach ) )  return;
        if ( rest > .25f && rest >= lone && FindRest( reach ) )             return;
        if ( lone > .3f && FindCompany() )                                  return;
        if ( play > .3f && Play() )                                          return;
        if ( eat > .2f && FindFood( reach ) )                                return;

        // nothing pressing. Birds don't stay up for the sake of it: sit a while, look about, go again
        if ( Sitting() ) { if ( clock < stayFor * ( 1f + 5f * kind.still + 9f * kind.walks ) || Hopper() ) return; }
        else if ( kind.flight != FlightStyle.Soar && act == Act.Fly && clock > 5f + 9f * luck && FindRest( reach * .6f ) ) { tired = Mathf.Max( tired , .25f ); return; }
        want = Want.Wander;
        if ( kind.flight == FlightStyle.Soar && act != Act.Circle && Settle( Offer.RisingAir , 260f ) ) return;
        Up();
    }

    // Get into the air, or carry on in it.
    void Up()
    {
        Leave();
        if ( Hopper() )     { if ( !Sitting() ) Go( Act.Hop ); return; }
        if ( Sitting() )    TakeOff( false );
        else if ( act != Act.Fly ) Go( Act.Fly );
    }

    // Near enough to go on foot , and it's standing on the ground to begin with.
    bool CanWalk( BirdPlace p ) => p.radius > 0f && p.offer != Offer.Water && ( spot - pos ).magnitude < 5f + 45f * kind.walks
                                   && pos.y < land.Surface( pos.x , pos.z ) + .4f;

    // Pick a place that offers this and head for it.
    bool Settle( Offer o , float reach )
    {
        BirdPlace p = land.Find( o , pos , reach , this , want == Want.Eat );
        if ( p == null && want == Want.Eat && hunger > .6f && kind.flight != FlightStyle.Hop ) {
            p = land.FindFar( o , pos , this );
            if ( p != null ) home = p.pos;        // it lives where the food is from now on
        }
        if ( p == null || !p.Take( this ) ) return false;
        if ( place != null && place != p ) Leave();
        place = p;
        spot  = SpotIn( p );
        if ( Sitting() ) {
            // it's right here: walk
            if ( CanWalk( p ) ) { hopping = true; return true; }
            if ( Hopper() ) return true;
            TakeOff( false );
        } else {
            Go( Act.Fly );
        }
        return true;
    }

    Vector3 SpotIn( BirdPlace p )
    {
        if ( p.radius <= 0f ) return p.pos;
        Vector3 best = p.pos;
        for ( int i = 0; i < 6; i++ ) {
            float a = dice.Next() * 6.28f;
            float r = Mathf.Sqrt( dice.Next() ) * p.radius;
            Vector3 s = new Vector3( p.pos.x + Mathf.Sin( a ) * r , 0f , p.pos.z + Mathf.Cos( a ) * r );
            float g = land.Ground( s.x , s.z );
            if ( p.offer == Offer.Shallows ) {
                float deep = land.water - g;
                if ( i < 5 && ( deep < .05f || deep > kind.wingspan * .2f ) ) continue;
                s.y = Mathf.Max( g , land.water - kind.wingspan * .2f );
            } else if ( p.offer == Offer.Water ) {
                s.y = Mathf.Max( g , land.water );
            } else {
                if ( i < 5 && g < land.water + .1f ) continue;
                s.y = Mathf.Max( g , land.water );
            }
            best = s;
            bool crowded = false;
            foreach ( BirdMind b in p.here ) if ( b != this && ( b.spot - s ).sqrMagnitude < kind.wingspan * kind.wingspan ) crowded = true;
            if ( !crowded ) break;
        }
        return best;
    }

    bool FindFood( float reach )
    {
        want = Want.Eat;
        // carrion first if there is any: nobody passes up a feast
        if ( Has( Food.ScavengeCarrion ) && Settle( Offer.Carrion  , reach * 1.6f ) ) return true;
        if ( Has( Food.SipFlowers )      && Settle( Offer.Flower   , reach ) )        return true;
        if ( Has( Food.CatchInsects )    && Settle( Offer.Insects  , reach ) )        return true;
        if ( Has( Food.WadeShallows )    && Settle( Offer.Shallows , reach ) )        return true;
        if ( Has( Food.PounceOnMeadow )  && Settle( Offer.Ground   , reach ) )        return true;
        if ( Has( Food.PickTrees ) && ( !Has( Food.PeckGround ) || dice.Next() < .5f ) && Settle( Offer.Branch , reach ) ) return true;
        if ( Has( Food.PeckGround )      && Settle( Offer.Ground   , reach ) )        return true;
        if ( Has( Food.ClimbTrunks )     && Settle( Offer.Trunk    , reach ) )        return true;
        if ( Has( Food.DiveForFish )     && Settle( Offer.Water    , reach * 1.5f ) ) return true;
        if ( Has( Food.DabbleWater )     && Settle( Offer.Water    , reach * 1.5f ) ) return true;
        if ( Has( Food.HuntBirds ) ) {
            friend = land.Prey( this , 320f );
            if ( friend != null ) { hang = 0f; Up(); if ( act == Act.Fly ) Go( Act.Stoop ); return true; }
        }
        want    = Want.Wander;
        nothing = 12f;
        return false;
    }

    bool FindRest( float reach )
    {
        want = Want.Rest;
        if ( Rests( RestOn.Branch ) && Settle( Offer.Branch , reach ) )  return true;
        if ( Rests( RestOn.Cliff )  && Settle( Offer.Cliff , reach ) )   return true;
        if ( Rests( RestOn.Flower ) && Settle( Offer.Flower , reach ) )  return true;
        if ( Rests( RestOn.Water )  && Settle( Offer.Water , reach ) )   return true;
        if ( Rests( RestOn.Shallows ) && Settle( Offer.Shallows , reach * 1.5f ) ) return true;
        if ( Rests( RestOn.Trunk ) && Settle( Offer.Trunk , reach ) )    return true;
        if ( Rests( RestOn.Ground ) && Settle( Offer.Ground , reach ) )  return true;
        want = Want.Wander;
        return false;
    }

    // Bored: go and see what you're up to, or chase one of its own.
    bool Play()
    {
        if ( Hopper() ) return false;
        if ( land.youAreHere && distance < 170f && dice.Next() < kind.nosy ) {
            want   = Want.Play;
            friend = null;
            visits = 0;
            Up();
            if ( act == Act.Fly ) Go( Act.Visit );
            return true;
        }
        if ( friends.Count > 0 && kind.flight != FlightStyle.Soar && dice.Next() < .6f ) {
            friend = friends[0];
            if ( friend.Sitting() || friend.want == Want.Safety ) return false;
            want = Want.Play;
            Up();
            if ( act == Act.Fly ) Go( Act.ChaseFriend );
            return true;
        }
        bored *= .5f;
        return false;
    }

    // Go and find one of its own.
    bool FindCompany()
    {
        friend = land.Nearest( this , 400f );
        if ( friend == null ) { lonely = 0f; return false; }
        want = Want.Company;
        Up();
        return true;
    }

    void FollowFlock()
    {
        if ( flock.want == Want.Wander ) {
            if ( kind.walks > .5f && act == Act.Sit && place != null ) return;      // happy where it is
            want = Want.Company;
            Up();
            return;
        }
        if ( want == flock.want && place != null ) return;
        want = flock.want;
        // the flock picks the field or the tree, each bird picks its own spot in it
        if ( flock.place == null ) return;
        if ( flock.place.room > 1 && flock.place.Take( this ) ) {
            if ( place != null && place != flock.place ) Leave();
            place = flock.place;
            spot  = SpotIn( place );
        } else {
            BirdPlace p = land.Find( flock.place.offer , flock.place.pos , 90f , this , flock.want == Want.Eat );
            if ( p == null || !p.Take( this ) ) return;
            if ( place != null && place != p ) Leave();
            place = p;
            spot  = SpotIn( p );
        }
        if ( Hopper() ) return;
        if ( Sitting() ) {
            if ( CanWalk( place ) ) hopping = true;
            else if ( ( spot - pos ).magnitude > 5f ) TakeOff( false );
        }
        else Go( Act.Fly );
    }

    // ── Flying ───────────────────────────────────────────────────────────────────────────────────

    // Lean the real velocity toward the wanted one. Light birds change their mind in a blink.
    void Steer( Vector3 to , float dt , float nimble )
    {
        // Frenetic ones never finish a turn. They dart, stop, and dart again.
        if ( kind.jerk > 0f && ( act == Act.Fly || act == Act.Flee || act == Act.ChaseFriend || act == Act.Visit || act == Act.Hunt ) ) {
            jerkIn -= dt;
            if ( jerkIn <= 0f ) {
                bool pause = dice.Next() < .2f;
                jerkIn = dice.Range( .08f , .34f ) * ( 1.7f - kind.jerk );
                float way  = dice.Next() * 6.28f;
                float push = pause ? 0f : kind.speed * kind.jerk * dice.Range( .8f , 3f );
                jerkTo = new Vector3( Mathf.Sin( way ) , dice.Range( -.8f , .9f ) , Mathf.Cos( way ) ) * push;
                if ( pause ) jerkTo = -to * ( .9f * kind.jerk );
            }
            to     += jerkTo;
            nimble *= 1f + 2.2f * kind.jerk;
        }

        // don't fly into things
        float look = kind.speed * .9f + 3f;
        if ( ahead < look && act != Act.Land && act != Act.Sip && act != Act.Plunge ) {
            float k = Mathf.Min( 1f , 1f - ahead / look );
            to += ( aheadNormal + RightOf( facing ) * side * .6f + new Vector3( 0f , .5f , 0f ) ) * ( kind.speed * 1.6f * k );
        }

        // nor into the ground
        if ( act != Act.Land && act != Act.Plunge ) {
            float room  = kind.cruise > 0f && kind.cruise < 4f ? .4f + kind.wingspan * .12f : act == Act.Hunt || act == Act.TakeOff ? .6f
                        : 1f + kind.wingspan * .5f;
            float floor = Mathf.Max( land.Top( pos.x , pos.z ) , land.Top( pos.x + vel.x * .7f , pos.z + vel.z * .7f ) ) + room;
            if ( pos.y < floor ) to.y = Mathf.Max( to.y , ( floor - pos.y ) * 3f );
        }

        // nobody stops dead in the air to go the other way: they swing round through it , and keep their speed
        if ( act != Act.Land && act != Act.Sip && act != Act.Plunge && act != Act.TakeOff && kind.jerk <= 0f ) {
            Vector3 going = Flat( vel );
            Vector3 there = Flat( to );
            float   s     = going.magnitude;
            float   t     = there.magnitude;
            if ( s > kind.speed * .3f && t > .5f ) {
                Vector3 g0  = going / s;
                float   dot = Vector3.Dot( g0 , there ) / t;
                if ( dot < .1f ) {
                    Vector3 r = RightOf( g0 );
                    float   q = Vector3.Dot( r , there ) / t;
                    if ( Mathf.Abs( q ) > .25f || round == 0f ) round = q > 0f ? 1f : -1f;      // which way round , and it sticks to it
                    Vector3 arc = ( r * round + g0 * .1f ) * t;
                    to.x = arc.x;
                    to.z = arc.z;
                } else round = 0f;
            }
        }
        // a shove or a dodge takes a moment to get going
        Vector3 give = kick * ( 1f - Mathf.Exp( -dt * 10f ) );
        kick -= give;
        vel  += give;
        float roll1 = spin * ( 1f - Mathf.Exp( -dt * 12f ) );
        spin -= roll1;
        roll += roll1;

        float grip = Lerp( 6f , 1.5f , kind.weight ) * nimble * ( 1f - .8f * tossed );
        Vector3 acc = ( to - vel ) * grip;
        float   max = Mathf.Max( kind.speed , vel.magnitude ) * grip * .9f;
        float   a   = acc.magnitude;
        if ( a > max ) acc = acc * ( max / a );
        acc = acc * ( ( 1f - Mathf.Exp( -grip * dt ) ) / ( grip * dt ) );
        vel += acc * dt;
        pos += vel * dt;

        float g = land.Top( pos.x , pos.z ) + .08f;
        if ( pos.y < g ) { pos.y = g; if ( vel.y < 0f ) vel.y = 0f; }

        // lean into the turn, plus whatever roll is left in it from a trick
        float lean = Mathf.Atan( Vector3.Dot( acc , RightOf( facing ) ) / 10f ) * Lerp( .8f , 1f , kind.weight );
        roll -= roll * ( 1f - Mathf.Exp( -dt * 3.2f ) );
        bank += ( lean - bank ) * ( 1f - Mathf.Exp( -dt * Lerp( 9f , 3f , kind.weight ) ) );
    }

    // Turning has weight: it takes a moment to get going , and a moment to stop
    void Face( Vector3 dir , float dt , float quick )
    {
        Vector3 to = Unit( dir , facing );
        if ( Vector3.Dot( to , facing ) < -.2f ) {
            Vector3 r = RightOf( facing );
            float   q = Vector3.Dot( to , r );
            if ( Mathf.Abs( q ) > .2f || swingWay == 0f ) swingWay = q > 0f ? 1f : -1f;
            to = Unit( r * swingWay + facing * .3f , to );
        } else swingWay = 0f;
        float k = Mathf.Min( quick * 1.7f , .7f / Mathf.Max( .001f , dt ) );
        swing += ( ( to - facing ) * ( k * k ) - swing * ( 2f * k ) ) * dt;
        swing -= facing * Vector3.Dot( swing , facing );
        float most = Lerp( 9f , 3.6f , kind.weight ) * ( 1f + .6f * kind.jerk );                           // small ones whip round , big ones can't
        float fast = swing.magnitude;
        if ( fast > most ) swing = swing * ( most / fast );
        facing = Unit( facing + swing * dt , to );
    }

    // Coming in to land: how far the feet still have to go, in units. The speed is vel.
    public float ToPerch() => act == Act.Land ? ( spot - pos ).magnitude : act == Act.Sit ? 0f : 999f;

    // Full lean, including a roll that's still unwinding.
    public float Lean() => bank + roll;

    // When to beat and when to hold still. It has to flap to climb or to hurry; otherwise each style
    // has its own rhythm, and the body does the rest.
    void Wings( Vector3 to , float dt )
    {
        float climb = to.y / ( kind.speed * .45f );
        float hurry = ( to.magnitude - vel.magnitude ) / kind.speed;
        float work  = Mathf.Clamp01( .38f + .55f * climb + .8f * hurry );
        bool  rests = kind.flight != FlightStyle.Hover;

        if ( beatFor > 0f ) {
            beatFor -= dt;
            if ( beatFor <= 0f && rests ) {
                float g = kind.flight == FlightStyle.Soar ? dice.Range( 25f , 70f )      // condors beat their wings about one second in a hundred
                        : kind.flight == FlightStyle.Row ? dice.Range( .8f , 2.2f )
                        : kind.flight == FlightStyle.Flutter ? dice.Range( .1f , .5f )
                        : dice.Range( .35f , 1.3f );
                if ( kind.bounce > 0f ) g = Lerp( g , dice.Range( .28f , .5f ) , kind.bounce );
                glideFor = g * ( 1f + 7f * kind.glide );
            }
        } else {
            glideFor -= dt;
        }

        bool must = kind.bounce < .6f && ( kind.flight != FlightStyle.Soar || pos.y - land.Surface( pos.x , pos.z ) < 9f ) && work > ( kind.flight == FlightStyle.Soar ? .97f : .62f + .3f * Mathf.Max( kind.glide , kind.bounce ) );
        if ( must || glideFor <= 0f ) {
            if ( beatFor <= 0f ) {
                beatFor = kind.flight == FlightStyle.Row ? dice.Range( 2.5f , 6f )
                        : kind.flight == FlightStyle.Soar ? dice.Range( .6f , 1.2f )
                        : dice.Range( .5f , 1.6f );
                if ( kind.bounce > 0f ) beatFor = Lerp( beatFor , dice.Range( .22f , .36f ) , kind.bounce );
            }
            glideFor = 0f;
        }

        bool flap = beatFor > 0f;
        move   = flap ? BirdMove.Flap : BirdMove.Glide;
        float e = flap ? Mathf.Max( .3f , work ) : 0f;
        effort += ( e - effort ) * ( 1f - Mathf.Exp( -dt * 7f ) );
        if ( !flap && kind.bounce > .3f ) { tucked = true; vel.y -= dt * 11f * kind.bounce; }
        else if ( flap && kind.bounce > .3f && act == Act.Fly ) vel.y += dt * 12f * kind.bounce;
        if ( !flap && act == Act.Fly ) vel.y -= dt * Lerp( 2.4f , .5f , kind.weight );
    }

    // The way to go so as to end up at the height it likes, following the land.
    float ClimbTo( float y )
    {
        float up = Mathf.Clamp( ( y - pos.y ) * .9f , -kind.speed * .55f , kind.speed * .5f );
        // a soaring bird doesn't climb by flapping. It slides down until it finds warm air again.
        if ( kind.flight == FlightStyle.Soar && up > 0f && pos.y - land.Surface( pos.x , pos.z ) > 9f ) return -.4f;
        return up;
    }

    float CruiseY()
    {
        float g = Mathf.Max( land.Surface( pos.x , pos.z ) , land.Surface( pos.x + vel.x * 1.5f , pos.z + vel.z * 1.5f ) );
        return g + height * ( 1f + ( .25f + .65f * kind.glide ) * Mathf.Sin( land.time * ( .37f + .6f * kind.glide ) + luck * 9f ) );
    }

    Vector3 WanderWay( float dt )
    {
        // light things change direction all the time, heavy ones sweep round
        float t = land.time * Lerp( 1.6f , .22f , kind.weight ) + luck * 40f;
        heading += ( Mathf.Sin( t ) + .6f * Mathf.Sin( t * 2.3f + 1.7f ) ) * dt * Lerp( 2.6f , .35f , kind.weight );
        Vector3 w    = new Vector3( Mathf.Sin( heading ) , 0f , Mathf.Cos( heading ) );
        Vector3 back = Flat( home - pos );
        float   far  = back.magnitude;
        float   leash = 30f + kind.speed * 6f;
        if ( far > leash ) {
            w = Unit( w + back * ( Mathf.Min( 2f , far / leash - 1f ) * 1.4f / far ) , w );
            heading = Mathf.Atan2( w.x , w.z );
        }
        return w;
    }

    // Keep apart, go the same way, stay together. Weighted by how much its kind cares.
    Vector3 WithFriends( float tight )
    {
        if ( friends.Count == 0 ) return new Vector3( 0f , 0f , 0f );
        float   gap   = kind.wingspan * 1.5f + .6f;
        Vector3 apart = new Vector3( 0f , 0f , 0f );
        Vector3 same  = new Vector3( 0f , 0f , 0f );
        Vector3 mid   = new Vector3( 0f , 0f , 0f );
        foreach ( BirdMind b in friends ) {
            Vector3 d = pos - b.pos;
            float   l = Mathf.Max( .05f , d.magnitude );
            if ( l < gap ) apart += d * ( ( gap / l - 1f ) / l );
            same += b.vel;
            mid  += b.pos;
        }
        float n = friends.Count;
        return apart * ( kind.speed * 1.5f ) + ( same / n - vel ) * ( .8f * tight ) + ( mid / n - pos ) * ( kind.speed * .07f * tight );
    }

    void DoFly( float dt )
    {
        Vector3 to;

        if ( place != null ) {
            // travelling to something
            Vector3 d    = spot - pos;
            float   flat = Flat( d ).magnitude;
            float   top  = place.offer == Offer.RisingAir ? 0f : spot.y;
            if ( flat < ArriveAt() ) { Arrive(); return; }
            float y = place.offer == Offer.RisingAir ? Mathf.Max( pos.y - 2f , CruiseY() * .5f )
                                                     : Lerp( top + 2f , Mathf.Max( CruiseY() , top + 3f ) , ( flat - 10f ) / ( height * 2f + 12f ) );
            to   = Unit( Flat( d ) , facing ) * ( kind.speed * 1.1f );
            to  += RightOf( to ) * ( Mathf.Sin( land.time * Lerp( 3f , .8f , kind.weight ) + luck * 20f ) * kind.speed * Lerp( .45f , .08f , kind.weight ) );
            to.y = ClimbTo( y );
            if ( flock != null ) to += WithFriends( .6f );
            if ( clock > 40f ) { Leave(); want = Want.Wander; }
        } else if ( joined && ( flock == null || flock.withYou ) ) {
            to = BesideYou();
        } else if ( flock != null && kind.company != Company.Loose ) {
            to = flock.Lead( this ) + WithFriends( kind.company == Company.Murmuration ? 1f : .25f );
        } else {
            Vector3 way = WanderWay( dt );
            if ( want == Want.Company && friend != null ) {
                Vector3 there = Flat( friend.pos - pos );
                near = there.magnitude;
                way  = Unit( way * .5f + there / Mathf.Max( 8f , near ) , way );
                heading = Mathf.Atan2( way.x , way.z );
                if ( lonely < .1f ) { friend = null; want = Want.Wander; }
            }
            to   = way * kind.speed;
            to.y = ClimbTo( CruiseY() );
            if ( friends.Count > 0 && kind.company != Company.Alone ) to += WithFriends( want == Want.Company ? .8f : .25f );
            if ( kind.flight == FlightStyle.Flutter ) to.y += Mathf.Sin( land.time * 5f + luck * 30f ) * 1.6f;
        }

        Steer( to , dt , 1f );
        Wings( to , dt );
        Face( vel , dt , Lerp( 12f , 4f , kind.weight ) + 12f * kind.jerk );
        Look( dt );
    }

    void Look( float dt )
    {
        lookIn -= dt;
        if ( lookIn > 0f ) return;
        lookIn = .12f + .1f * luck;
        if ( kind.company == Company.Alone ) return;
        land.FindFriends( this );
        near = friends.Count > 0 ? ( friends[0].pos - pos ).magnitude : friend != null ? ( friend.pos - pos ).magnitude : 999f;
    }

    float ArriveAt()
    {
        if ( place.offer == Offer.RisingAir ) return 24f;
        if ( place.offer == Offer.Insects )   return place.radius;
        if ( Fishing() )                      return place.radius;
        if ( place.offer == Offer.Flower && Has( Food.SipFlowers ) && kind.flight == FlightStyle.Hover ) return 2.5f;
        if ( place.offer == Offer.Ground && Has( Food.PounceOnMeadow ) && want == Want.Eat ) return place.radius + 6f;
        return 5f + kind.speed * Lerp( .45f , 1.4f , kind.weight );
    }

    bool Fishing() => place != null && place.offer == Offer.Water && want == Want.Eat && Has( Food.DiveForFish );

    void Arrive()
    {
        if      ( place.offer == Offer.RisingAir ) Go( Act.Circle );
        else if ( place.offer == Offer.Insects )   { spot = InTheAir(); Go( Act.Hunt ); }
        else if ( Fishing() )                      { spot = OverTheField(); hang = 0f; Go( Act.Hunt ); }
        else if ( place.offer == Offer.Flower && want == Want.Eat && kind.flight == FlightStyle.Hover ) Go( Act.Sip );
        else if ( place.offer == Offer.Ground && want == Want.Eat && Has( Food.PounceOnMeadow ) ) { spot = OverTheField(); Go( Act.Hunt ); }
        else if ( place.offer == Offer.Carrion && pos.y - spot.y > 14f ) Go( Act.Circle );
        else Go( Act.Land );
    }

    // ── Landing, sitting, leaving ────────────────────────────────────────────────────────────────
    void DoLand( float dt )
    {
        if ( place == null ) { Go( Act.Fly ); return; }
        Vector3 d = spot - pos;
        float   l = d.magnitude;
        if ( flownIn && clock < 40f ) return;           // the body says when its feet touch
        if ( l < .3f + kind.wingspan * .08f || clock > 12f ) { Touchdown(); return; }

        // Birds come in below a branch and swoop up onto it, so the climb does the braking.
        // Onto the ground they come down in a long slope.
        Vector3 aim = d;
        if ( place.radius <= 0f ) aim.y -= Mathf.Min( 3f , Mathf.Max( 0f , l - 2f ) * .32f );
        else                      aim.y += Mathf.Min( 5f , Mathf.Max( 0f , Flat( d ).magnitude - 1.5f ) * .3f );
        float s = Mathf.Min( kind.speed , .7f + l * Lerp( 2.6f , .95f , kind.weight ) );
        Vector3 to = Unit( aim , d ) * s;
        Steer( to , dt , 1.5f );

        bool flare = l < 2f + kind.wingspan * 2f;
        move    = flare ? BirdMove.Land : BirdMove.Glide;
        effort += ( ( flare ? .95f : .1f ) - effort ) * ( 1f - Mathf.Exp( -dt * 8f ) );
        Face( flare ? Flat( vel ) : vel , dt , 7f );
    }

    // Feet down.
    public void Touchdown()
    {
        pos = spot;
        vel = new Vector3( 0f , 0f , 0f );
        flownIn = false;
        hopping = false;
        hopIn   = dice.Range( .4f , 2f );
        stayFor = dice.Range( 3f , 9f ) + kind.weight * 14f;
        facing  = Unit( Flat( facing ) , new Vector3( 0f , 0f , 1f ) );
        if ( place != null && place.offer == Offer.Trunk ) facing = Unit( place.face , facing );
        running = false;
        fussIn  = dice.Range( .3f , 2.5f );
        Go( Act.Sit );
        if ( spent && distance < 30f ) ledYouHome = true;
    }

    void DoSit( float dt )
    {
        roll    = 0f;
        bank   -= bank * ( 1f - Mathf.Exp( -dt * 6f ) );
        effort -= effort * ( 1f - Mathf.Exp( -dt * 6f ) );
        move    = place != null && place.radius > 0f ? BirdMove.Ground : BirdMove.Perched;
        Look( dt );

        if ( Hopper() ) { Go( Act.Hop ); return; }

        if ( place == null ) { if ( clock > 1f && want != Want.Rest ) TakeOff( false ); return; }

        tired = Mathf.Max( 0f , tired - dt / Mathf.Clamp( kind.tiredAfter * .4f , 4f , 45f ) );

        if ( want == Want.Eat && ( place.offer != Offer.Branch || Has( Food.PickTrees ) ) ) Bite( dt );
        if ( place == null ) return;

        if ( Perform( dt ) ) return;
        // little walks and turns, so a sitting bird is never a statue
        hopIn -= dt;
        if ( hopping ) {
            Vector3 d = spot - pos;
            d.y = 0f;
            float l = d.magnitude;
            // small ones hop , the rest put one foot in front of the other , no faster than their legs allow
            float s = Hops() ? 2.4f : Mathf.Min( Lerp( 2.4f , .9f , kind.weight ) * ( 1f + kind.walks ) , kind.wingspan * 1.1f );
            if ( running ) s = Mathf.Max( s * 1.8f , 4.5f );
            walking = s;
            bool there = l < s * dt * 1.5f;
            if ( there ) { pos.x = spot.x; pos.z = spot.z; } else pos += d * ( s * dt / l );
            float g = place.offer == Offer.Shallows ? Mathf.Max( land.Ground( pos.x , pos.z ) , land.water - kind.wingspan * .2f )
                                                    : land.Surface( pos.x , pos.z );
            if ( !Hops() ) g = Mathf.MoveTowards( pos.y , g , s * dt * 1.5f );       // up and down no quicker than it walks
            if ( there ) { pos.y = spot.y = g; hopping = false; running = false; }
            else {
                pos.y = Hops() ? g + Mathf.Abs( Mathf.Sin( clock * 14f ) ) * .12f : g;
                Face( d , dt , 9f );
            }
        } else if ( hopIn <= 0f && peck < .1f && preen < .1f && place.offer != Offer.Trunk ) {
            bool wade = place.offer == Offer.Shallows;
            hopIn = wade ? dice.Range( 2.5f , 6f ) : want == Want.Eat ? dice.Range( .3f , 1.4f ) * ( 1f + 1.5f * kind.walks ) : dice.Range( 1.5f , 6f ) * ( 1f + 4f * kind.still );
            if ( place.radius > 0f && place.offer != Offer.Water && ( want == Want.Eat || dice.Next() < kind.walks ) ) {
                Vector3 old = spot;
                Vector3 s   = SpotIn( place );
                Vector3 d   = Flat( s - old );
                float   l   = Mathf.Max( .01f , d.magnitude );
                float   go  = Mathf.Min( l , ( wade ? 1.6f : 1.5f ) * ( 1f + 3f * kind.walks ) );
                spot   = old + d * ( go / l );
                spot.y = place.offer == Offer.Shallows ? Mathf.Max( land.Ground( spot.x , spot.z ) , land.water - kind.wingspan * .2f )
                                                       : land.Surface( spot.x , spot.z );
                hopping = true;
            } else {
                float a = dice.Range( -1.2f , 1.2f );
                facing = new Vector3( facing.x * Mathf.Cos( a ) + facing.z * Mathf.Sin( a ) , 0f , facing.z * Mathf.Cos( a ) - facing.x * Mathf.Sin( a ) );
            }
        }
    }

    void Bite( float dt )
    {
        float meal = Mathf.Clamp( kind.hungryAfter * .2f , 1.4f , 16f );
        hunger     = Mathf.Max( 0f , hunger - dt / meal );
        place.food = Mathf.Max( 0f , place.food - dt / meal * ( place.room > 1 ? .9f / place.room : .7f ) );
        // the place is eaten out: look somewhere else
        if ( place.food < .05f ) { Leave(); thinkIn = 0f; }
    }

    void DoTakeOff( float dt )
    {
        float   takes = Lerp( .3f , 1f , kind.weight ) * ( startled ? .8f : 1f );
        Vector3 dir   = Flat( facing );
        if ( startled && distance < 200f ) {
            Vector3 from = Flat( pos - land.you );
            dir = Unit( Unit( from , dir ) + RightOf( from ) * ( side * .5f ) , dir );
        } else if ( place != null ) {
            dir = Unit( Flat( spot - pos ) , dir );
        }
        offTo = dir;
        if ( flownOut && clock < 12f ) { move = BirdMove.TakeOff; effort = 1f; return; }      // the body has it
        // Small birds spring up. Heavy ones drop off a branch to get going, or run at it from the ground.
        float up = Lerp( 1.1f , .35f , kind.weight ) * ( 1f + 1.6f * kind.burst );
        bool  high = pos.y - land.Surface( pos.x , pos.z ) > 3f;
        if ( high && kind.weight > .45f && clock < takes * .45f ) up = -.5f;
        Vector3 to = dir * kind.speed * ( startled ? 1.5f : .85f ) + new Vector3( 0f , up * kind.speed * .7f , 0f );
        Steer( to , dt , ( startled ? 2.4f : 1.3f ) * ( 1f + kind.burst ) );
        move    = BirdMove.TakeOff;
        effort += ( 1f - effort ) * ( 1f - Mathf.Exp( -dt * 14f ) );
        Face( vel , dt , 9f );
        if ( clock >= takes ) Airborne();
    }

    // Up. What next?
    public void Airborne()
    {
        beatFor = dice.Range( .8f , 1.8f );
        if      ( want == Want.Safety ) Go( Act.Flee );
        else if ( want == Want.Play ) Go( friend != null ? Act.ChaseFriend : Act.Visit );
        else if ( want == Want.Eat && Has( Food.HuntBirds ) && friend != null ) Go( Act.Stoop );
        else Go( Act.Fly );
    }

    // ── Eating on the wing ───────────────────────────────────────────────────────────────────────

    // Hang in front of the flower, drink, slide round to the other side, drink.
    void DoSip( float dt )
    {
        if ( place == null || want != Want.Eat ) { Go( Act.Fly ); return; }
        float   a  = luck * 6.28f + Mathf.Floor( clock / 1.3f ) * 1.9f;
        float   in_ = Mathf.Repeat( clock , 1.3f ) < .95f ? .42f : .95f;
        Vector3 at = spot + new Vector3( Mathf.Sin( a ) , -.05f , Mathf.Cos( a ) ) * ( in_ + kind.wingspan * .35f );
        Vector3 d  = at - pos;
        Vector3 to = d * 7f;
        float   m  = to.magnitude;
        if ( m > kind.speed ) to = to * ( kind.speed / m );
        Steer( to , dt , 2f );
        Face( Flat( spot - pos ) , dt , 12f );
        move   = BirdMove.Hover;
        effort = .8f;
        if ( ( spot - pos ).magnitude < 1.6f ) Bite( dt );
    }

    Vector3 InTheAir()
    {
        float a = dice.Next() * 6.28f;
        float r = Mathf.Sqrt( dice.Next() ) * place.radius;
        Vector3 s = new Vector3( place.pos.x + Mathf.Sin( a ) * r , 0f , place.pos.z + Mathf.Cos( a ) * r );
        s.y = Mathf.Max( land.Surface( s.x , s.z ) + .9f , place.pos.y + dice.Range( -3f , 6f ) );
        return s;
    }

    Vector3 OverTheField()
    {
        Vector3 s = InTheAir();
        s.y = land.Surface( s.x , s.z ) + ( Fishing() || kind.hovers ? Mathf.Max( 2.5f , height * .8f ) * dice.Range( .8f , 1.2f ) : dice.Range( 2.2f , 3.6f ) );
        return s;
    }

    // Swallows sweep through the insects. Owls work low and slow over the grass, then drop.
    void DoHunt( float dt )
    {
        if ( place == null || want != Want.Eat ) { Go( Act.Fly ); return; }
        bool    fish  = Fishing();
        bool    field = place.offer == Offer.Ground || fish;
        Vector3 d     = spot - pos;
        if ( hang > 0f ) {
            // hanging on the wind, head dead still, making up its mind
            hang -= dt;
            Steer( new Vector3( Mathf.Sin( clock * 1.7f ) * .3f , Mathf.Sin( clock * 2.3f ) * .3f , 0f ) , dt , 1.6f );
            Face( Flat( facing ) , dt , 6f );
            move   = BirdMove.Hover;
            effort = .8f;
            if ( hang <= 0f ) {
                spot   = new Vector3( pos.x + facing.x * .8f , land.Surface( pos.x , pos.z ) , pos.z + facing.z * .8f );
                hunger = Mathf.Max( .1f , hunger - .3f );
                Go( fish ? Act.Plunge : Act.Land );
            }
            return;
        }
        if ( d.magnitude < ( field ? 3f : 2.2f ) || Vector3.Dot( d , vel ) < 0f && d.magnitude < 7f ) spot = field ? OverTheField() : InTheAir();
        float   s  = kind.speed * ( field ? ( fish ? .85f : .62f ) : 1.25f );
        Vector3 to = Unit( d , facing ) * s;
        if ( friends.Count > 0 ) to += WithFriends( 0f ) * .5f;
        Steer( to , dt , field ? 1f : 1.35f );
        Wings( to , dt );
        Face( vel , dt , 7f );
        Look( dt );
        if ( !field ) { Bite( dt * .8f ); return; }
        if ( clock > ( fish ? 2f : 5f ) + luck * 4f ) {
            // there
            if ( kind.hovers ) { hang = dice.Range( .8f , fish ? 1.8f : 4f ); return; }
            spot   = new Vector3( pos.x + vel.x * .8f , 0f , pos.z + vel.z * .8f );
            spot.y = land.Surface( spot.x , spot.z );
            if ( fish ) { Go( Act.Plunge ); return; }
            if ( spot.y > land.water + .1f ) { hunger = Mathf.Max( .3f , hunger - .25f ); Go( Act.Land ); }
        }
    }

    // Wings shut, straight down, in with a splash and out again.
    void DoPlunge( float dt )
    {
        if ( clock < 3f ) {
            Vector3 d = spot - pos;
            Steer( Unit( d , -new Vector3( 0f , 1f , 0f ) ) * ( kind.speed * 1.5f ) , dt , 2.6f );
            Face( vel , dt , 14f );
            move   = BirdMove.Glide;
            tucked = pos.y - land.water > .4f;
            effort = 0f;
            if ( pos.y > land.Top( pos.x , pos.z ) + .25f ) return;
        }
        splash  = 1f;
        hunger  = Mathf.Max( 0f , hunger - .35f );
        vel     = Unit( Flat( vel ) , facing ) * ( kind.speed * .55f ) + new Vector3( 0f , kind.speed * .55f , 0f );
        beatFor = 1.4f;
        if ( place != null ) spot = OverTheField();
        if ( hunger < .12f || place == null ) { Leave(); want = Want.Wander; Go( Act.Fly ); }
        else Go( Act.Hunt );
    }

    // The falcon. Climb above them, pick one, fold up and fall. It nearly always misses, and the whole flock
    // opens like a hand.
    void DoStoop( float dt )
    {
        if ( friend == null || friend.Sitting() || clock > 26f ) { friend = null; hunger = Mathf.Min( hunger , .5f ); want = Want.Wander; Go( Act.Fly ); return; }
        Vector3 d = friend.pos + friend.vel * .35f - pos;
        if ( hang <= 0f ) {
            Vector3 above = d + new Vector3( 0f , 30f , 0f );
            Vector3 to    = Unit( above , facing ) * ( kind.speed * 1.25f );
            Steer( to , dt , 1f );
            Wings( to , dt );
            Face( vel , dt , 6f );
            if ( Flat( d ).magnitude < 26f && d.y < -17f ) hang = 1f;
            return;
        }
        Steer( Unit( d , facing ) * ( kind.speed * 2.5f ) , dt , 2.2f );
        Face( vel , dt , 12f );
        move   = BirdMove.Glide;
        tucked = true;
        effort = 0f;
        land.Scatter( this , 13f );
        if ( d.magnitude > 3f && d.y < -.5f ) return;
        hang    = 0f;
        friend  = null;
        hunger  = Mathf.Max( .15f , hunger - .6f );
        want    = Want.Wander;
        beatFor = 1f;
        thinkIn = 4f;
        Go( Act.Fly );
    }

    // ── Sitting, but never still ─────────────────────────────────────────────────────────────────
    // Watch any perched bird: it eats in quick stabs with its head up in between, tidies a wing, shakes,
    // stretches, flicks its tail. Long gaps for a heron, hardly any for a finch.
    void Fidget( float dt )
    {
        float pk = 0f;
        float pr = 0f;
        float st = 0f;
        float sh = 0f;
        float fl = 0f;
        float quick = Lerp( 22f , 11f , kind.weight );
        if ( act == Act.Sit && place != null && !hopping ) {
            bool asleep = Sleepy() > .5f;
            fussIn -= dt;
            if ( fussIn <= 0f && fuss == 0 ) {
                float r = dice.Next();
                if ( asleep || kind.flight == FlightStyle.Flutter ) fuss = 0;
                else if ( want == Want.Eat ) fuss = r < .92f ? 1 : 4;
                else if ( r < .40f ) { fuss = 2; preenSide = dice.Next() < .5f ? -1f : 1f; }
                else if ( r < .52f ) fuss = 3;
                else if ( r < .68f ) fuss = 4;
                else fuss = 5;
                bool wades = place.offer == Offer.Shallows;
                bool drums = place.offer == Offer.Trunk;
                fussFor = fuss == 1 ? ( wades ? dice.Range( .5f , .9f ) : drums ? dice.Range( .8f , 1.6f ) : dice.Range( .35f , 1.5f ) )
                        : fuss == 2 ? dice.Range( 1.8f , 5f ) : fuss == 3 ? dice.Range( 1.1f , 1.9f ) : fuss == 4 ? .55f : .4f;
                stayAt  = clock;
                fussIn  = want == Want.Eat ? ( wades ? dice.Range( 3f , 8f ) : drums ? dice.Range( .7f , 2f ) : dice.Range( .25f , 1.1f ) + .6f * kind.weight )
                                           : dice.Range( .8f , 3.5f ) * ( 1f + 5f * kind.still + .8f * kind.weight );
                if ( dice.Next() < .6f ) leanTo = dice.Range( -1f , 1f );
            }
            if ( fuss != 0 ) {
                float t = clock - stayAt;
                float k = Mathf.Clamp01( t / fussFor );
                float s = Mathf.Sin( k * 3.14159f );
                if ( t >= fussFor || t < 0f ) fuss = 0;
                else if ( fuss == 1 ) pk = place.offer == Offer.Shallows ? ( k < .5f ? 1.15f : .8f )
                                         : place.offer == Offer.Trunk ? .5f + .5f * Mathf.Sin( t * 70f )
                                         : .72f + .28f * Mathf.Sin( t * Lerp( 17f , 9f , kind.weight ) );
                else if ( fuss == 2 ) pr = Mathf.Clamp01( s * 3f ) * ( .85f + .15f * Mathf.Sin( t * 13f ) );
                else if ( fuss == 3 ) st = Mathf.Clamp01( s * 1.5f );
                else if ( fuss == 4 ) sh = s;
                else fl = Mathf.Abs( Mathf.Sin( k * 6.28f ) );
            }
        } else if ( act == Act.Sit ) {
            // a pigeon walk: the head goes in stops
        } else {
            fuss = 0;
        }
        // a drumming woodpecker's head can't be eased
        peck    += ( pk - peck ) * ( 1f - Mathf.Exp( -dt * ( place != null && place.offer == Offer.Trunk ? 60f : place != null && place.offer == Offer.Shallows && pk > peck ? 34f : quick ) ) );
        preen   += ( pr - preen ) * ( 1f - Mathf.Exp( -dt * 9f ) );
        stretch += ( st - stretch ) * ( 1f - Mathf.Exp( -dt * 8f ) );
        shake    = sh;
        flick   += ( fl - flick ) * ( 1f - Mathf.Exp( -dt * 25f ) );
        lean    += ( ( Sitting() ? leanTo : 0f ) - lean ) * ( 1f - Mathf.Exp( -dt * 5f ) );
        if ( act != Act.Sit ) show = Mathf.Max( 0f , show - dt * 3f );
    }

    // Cranes leap about in front of each other. A peacock turns round slowly with everything up.
    bool Perform( float dt )
    {
        if ( kind.dance <= 0f && kind.fan <= 0f ) return false;
        bool may = place != null && place.radius > 0f && place.offer != Offer.Water && fear < .2f && !running && Sleepy() < .5f;
        if ( showFor > 0f && may ) {
            showFor -= dt;
            show += ( ( showFor > .6f ? 1f : 0f ) - show ) * ( 1f - Mathf.Exp( -dt * 4f ) );
            float g = Mathf.Max( land.Surface( pos.x , pos.z ) , pos.y - 99f );
            if ( kind.dance > 0f ) {
                float b = Mathf.Repeat( clock * .8f + luck , 1f );
                pos.y = g + show * kind.dance * kind.wingspan * .30f * Mathf.Max( 0f , Mathf.Sin( b * 9.4f ) ) * ( b < .67f ? 1f : 0f );
                peck  = Mathf.Max( peck , b > .72f ? .6f * show : 0f );
                if ( friends.Count > 0 ) Face( Flat( friends[0].pos - pos ) , dt , 3f );
            } else {
                Face( Flat( facing + RightOf( facing ) * ( .6f * side ) ) , dt , .8f );
                shake = Mathf.Max( shake , .35f * show );
            }
            if ( showFor <= 0f ) { pos.y = g; showIn = dice.Range( 9f , 26f ); }
            return true;
        }
        show    = Mathf.Max( 0f , show - dt * 2f );
        showFor = 0f;
        showIn -= dt;
        if ( may && showIn <= 0f && !hopping ) {
            showFor = dice.Range( 5f , 10f );
            // it's catching
            foreach ( BirdMind b in friends ) if ( b.act == Act.Sit && b.showIn > 1.5f && dice.Next() < .6f ) b.showIn = dice.Range( .2f , 1.4f );
        }
        return false;
    }

    // Round and round a column of warm air, hardly moving a feather.
    void DoCircle( float dt )
    {
        if ( place == null ) { Go( Act.Fly ); return; }
        Vector3 out_  = Flat( pos - place.pos );
        float   r     = Mathf.Max( .1f , out_.magnitude );
        bool    warm  = place.offer == Offer.RisingAir;
        float   ring  = warm ? 11f + kind.wingspan + luck * 7f : 9f;
        Vector3 n     = out_ / r;
        Vector3 to    = RightOf( n ) * ( kind.speed * .9f ) - n * ( ( r - ring ) * .7f );
        float   over  = pos.y - land.Surface( pos.x , pos.z );
        to.y = warm ? ( over < place.high * ( .7f + .3f * luck ) ? 2.6f : 0f ) : -2.2f;
        Steer( to , dt , 1f );
        move    = BirdMove.Glide;
        effort -= effort * ( 1f - Mathf.Exp( -dt * 4f ) );
        Face( vel , dt , 4f );
        Look( dt );
        if ( warm ) {
            tired = Mathf.Max( 0f , tired - dt / 60f );
            bored = Mathf.Max( 0f , bored - dt / 30f );
            if ( clock > 26f + luck * 20f ) { Leave(); want = Want.Wander; Go( Act.Fly ); thinkIn = 6f; }
        } else if ( pos.y - spot.y < 10f || clock > 14f ) {
            Go( Act.Land );
        }
    }

    // ── With you ─────────────────────────────────────────────────────────────────────────────────

    void DoFlee( float dt )
    {
        bool    bird = hunted > 0f;
        Vector3 from = pos - ( bird ? scary : land.you );
        float   d    = Mathf.Max( .01f , from.magnitude );
        Vector3 yv   = bird ? new Vector3( 0f , 0f , 0f ) : land.yourVelocity;
        float   ys   = bird ? kind.speed * 1.3f : yv.magnitude;
        Vector3 away = from / d;
        Vector3 fwd  = ys > 2f && !bird ? yv / ys : away;
        Vector3 across = away - fwd * Vector3.Dot( away , fwd );
        if ( across.magnitude < .12f ) across = RightOf( fwd ) * side;
        across = Unit( across , RightOf( fwd ) );

        // Ahead of you and off to one side, on a curve you can follow.
        float   t     = land.time * Lerp( 2.3f , .7f , kind.weight ) + luck * 30f;
        float   weave = Mathf.Sin( t ) + .5f * Mathf.Sin( t * 1.7f + 2f );
        Vector3 dir   = away * .8f + fwd * .55f + across * .4f + RightOf( fwd ) * ( weave * Lerp( .75f , .3f , kind.weight ) );
        dir.y = dir.y * .45f + .28f * Mathf.Sin( t * .8f + 4f );

        // It sprints when you're on its tail and eases off when you drop back, so you're never just left behind.
        float room = Mathf.Clamp01( ( d - 5f ) / ( kind.nerve + 12f ) );
        float s    = Mathf.Max( ys , 7f ) * kind.pace * Lerp( 1.18f , .7f , room );

        if ( spent ) {
            // it gives in, and makes for home
            Vector3 h = home + new Vector3( 0f , 1f , 0f ) - pos;
            s  *= .62f;
            dir = Unit( h , dir ) + dir * .25f;
            if ( Flat( h ).magnitude < 14f && Settle( RestsAt() , 40f ) ) { fear = .3f; want = Want.Rest; return; }
        }

        s = Mathf.Clamp( s , kind.speed * .9f , kind.speed * 3f );
        Vector3 to = Unit( dir , away ) * s;
        float   over = pos.y - land.Surface( pos.x , pos.z );
        if ( over > height * 2f + 14f ) to.y -= s * .3f;
        if ( flock != null ) to += WithFriends( .7f );
        Steer( to , dt , clock < 1.2f ? 2.4f : 1.4f );       // the first beats are the hard ones
        beatFor = Mathf.Max( beatFor , .2f );
        Wings( to , dt );
        effort += ( Lerp( 1f , .6f , room ) - effort ) * ( 1f - Mathf.Exp( -dt * 9f ) );
        Face( vel , dt , 10f );
        Look( dt );

        if ( fear < .12f && clock > 1.4f ) {
            want   = Want.Wander;
            lonely = Mathf.Max( lonely , .75f );
            Go( Act.Fly );
        }
    }

    Offer RestsAt()
    {
        if ( Rests( RestOn.Branch ) ) return Offer.Branch;
        if ( Rests( RestOn.Cliff ) )  return Offer.Cliff;
        if ( Rests( RestOn.Flower ) ) return Offer.Flower;
        return Offer.Ground;
    }

    // It comes to you. Swings in ahead, shows off, peels away. Chase it and the game is on.
    void DoVisit( float dt )
    {
        if ( !land.youAreHere || distance > 220f ) { bored = 0f; want = Want.Wander; Go( Act.Fly ); return; }
        Vector3 yv  = land.yourVelocity;
        Vector3 fwd = Unit( yv , facing );
        float   ys  = yv.magnitude;
        float   arc = clock * 1.1f + luck * 6f;
        Vector3 at  = land.you + yv * .35f + fwd * ( 5f + kind.nerve * .35f )
                    + RightOf( fwd ) * ( Mathf.Sin( arc ) * ( 5f + kind.nerve * .3f ) ) + new Vector3( 0f , 1.6f + 1.8f * Mathf.Cos( arc * .7f ) , 0f );
        Vector3 d   = at - pos;
        Vector3 to  = yv + d * 1.4f;
        float   top = Mathf.Max( ys * 1.35f , kind.speed * 1.5f );
        float   m   = to.magnitude;
        if ( m > top ) to = to * ( top / m );
        if ( m < kind.speed * .7f ) to = Unit( to , facing ) * ( kind.speed * .7f );
        Steer( to , dt , 1.5f );
        Wings( to , dt );
        Face( vel , dt , 8f );
        if ( d.magnitude > 12f ) { if ( clock > 22f ) { bored = .2f; want = Want.Wander; Go( Act.Fly ); } return; }
        // it's made it: enjoy it, and roll now and then
        bored = Mathf.Max( 0f , bored - dt * .11f );
        trust = Mathf.Min( 1f , trust + dt * .05f );
        if ( Mathf.FloorToInt( clock / 2.6f ) > visits ) { visits = Mathf.FloorToInt( clock / 2.6f ); if ( dice.Next() < .6f ) roll += side * 6.28f; side = -side; }
        if ( bored < .05f ) { want = Want.Wander; kick += RightOf( fwd ) * ( side * kind.speed ); Go( Act.Fly ); }
    }

    // Its place in the formation on your wing.
    Vector3 BesideYou()
    {
        Vector3 yv   = land.yourVelocity;
        Vector3 fwd  = Unit( Flat( yv ) , facing );
        float   rank = flock != null ? flock.birds.IndexOf( this ) : 0f;
        float   row  = 1f + Mathf.Floor( rank / 2f );
        float   lr   = rank % 2f < 1f ? 1f : -1f;
        float   gap  = kind.wingspan * 1.1f + 1.2f;
        Vector3 at   = land.you + RightOf( fwd ) * ( lr * row * gap ) - fwd * ( row * gap * .7f )
                     + new Vector3( 0f , .5f * Mathf.Sin( land.time * 1.3f + luck * 9f ) , 0f );
        Vector3 to   = yv + ( at - pos ) * 1.6f;
        float   top  = Mathf.Max( yv.magnitude * 1.3f , kind.speed * 1.4f );
        float   m    = to.magnitude;
        return m > top ? to * ( top / m ) : to;
    }

    void DoChaseFriend( float dt )
    {
        bored = Mathf.Max( 0f , bored - dt * .14f );
        if ( friend == null || friend.Sitting() || friend.want == Want.Safety || bored < .05f || clock > 9f ) {
            friend = null;
            want   = Want.Wander;
            Go( Act.Fly );
            return;
        }
        Vector3 d  = friend.pos - friend.vel * .15f - pos;
        Vector3 to = friend.vel + d * 2f;
        to.y += Mathf.Min( 0f , CruiseY() + height + 4f - pos.y ) * .8f;      // round each other, not off into space
        float   m  = to.magnitude;
        float   top = kind.speed * 1.7f;
        if ( m > top ) to = to * ( top / m );
        Steer( to , dt , 1.4f );
        Wings( to , dt );
        Face( vel , dt , 10f );
        // tag. Now it's the other one's turn
        if ( d.magnitude < 1.2f + kind.wingspan * .5f ) {
            friend.kick += RightOf( friend.facing ) * ( side * kind.speed * .9f ) + new Vector3( 0f , 3f , 0f );
            friend.spin += side * 1.4f;
            if ( friend.act == Act.Fly && friend.place == null ) { friend.friend = this; friend.bored = .6f; friend.want = Want.Play; friend.Go( Act.ChaseFriend ); }
            friend = null;
            bored  = 0f;
            want   = Want.Wander;
            Go( Act.Fly );
        }
    }

    // ── Hoppers ──────────────────────────────────────────────────────────────────────────────────
    // The penguins. The answer to you is instant and everybody does it at once: that's what made them
    // good. They pop up , and bounce and slide all the way down to the sea. See BirdSlope.cs.
    void DoHop( float dt )
    {
        if ( slide == null ) {
            slide      = new BirdSlider( land , land.Slope( home ) , pos , luck , dice );
            slide.size = kind.wingspan;
            if ( Flat( pos - slide.slope.top ).magnitude > 4f + 7f * kind.wingspan ) { slide.pos = slide.Spot(); slide.pos.y = land.Ground( slide.pos.x , slide.pos.z ); }
        }
        SlideAct was = slide.act;
        Look( dt );
        if ( slide.act == SlideAct.Top && ( pushed || fear > .3f ) ) slide.Go( pushed ? 1.15f : 1f );
        pushed = false;
        slide.Step( dt );
        // one goes and the ones beside it can't help it
        if ( was != SlideAct.Down && slide.act == SlideAct.Down )
            foreach ( BirdMind b in friends )
                if ( b.slide != null && b.slide.act == SlideAct.Top && ( b.pos - pos ).magnitude < 7f && dice.Next() < .5f ) b.slide.wait = Mathf.Min( b.slide.wait , b.dice.Range( .3f , 2f ) );

        if ( was == SlideAct.Down && slide.act != SlideAct.Down ) land.Finish( this );                     // done , at the sea

        pos     = slide.pos;
        vel     = slide.vel;
        facing  = slide.Nose();
        lying  += ( ( slide.onBelly ? 1f : 0f ) - lying ) * ( 1f - Mathf.Exp( -dt * 9f ) );
        pos.y  += lying * kind.wingspan * .13f;                                                             // its middle , not its feet
        gone    = slide.act == SlideAct.Gone;
        sailing = slide.onBelly || slide.act == SlideAct.Swim;
        hopping = slide.air;
        if ( slide.splash > splash ) splash = slide.splash;
        move    = sailing ? BirdMove.Glide : BirdMove.Ground;
        effort  = sailing ? .1f : Mathf.Clamp01( vel.y * .15f );
        roll    = 0f;
        bank    = slide.Tip();
        hunger  = 0f;
        tired   = 0f;
        if ( gone ) { fear = 0f; startled = false; }
    }

    // Somebody asks it to go up , now
    public void GoUp()
    {
        if ( kind.flight == FlightStyle.Hop ) { pushed = true; return; }
        if ( act == Act.Sit || act == Act.Land || act == Act.Sip ) TakeOff( false );
        else if ( act != Act.TakeOff ) vel += new Vector3( 0f , kind.speed * .5f , 0f );
        nothing = Mathf.Max( nothing , 5f + 4f * luck );                                                    // and stays up a while
        thinkIn = 1.5f + luck;
    }

    // ── What it would tell you ───────────────────────────────────────────────────────────────────
    public string Says()
    {
        if ( running )             return "Legging it.";
        if ( show > .3f )          return kind.fan > 0f ? "Showing off." : "Dancing.";
        if ( want == Want.Safety && hunted > 0f ) return "Falcon!";
        if ( want == Want.Safety ) return spent ? "Out of breath. Going home, and you can follow." : breath < .5f ? "Running from you, and tiring." : "Getting away from you.";
        if ( ledYouHome )          return "You followed it home.";
        if ( joined && !Sitting() ) return "Flying with you.";
        if ( act == Act.Visit )    return "Bored. Came to play with you.";
        if ( act == Act.ChaseFriend ) return "Bored. Chasing a friend.";
        if ( want == Want.Eat ) {
            string what = place == null ? "food" : place.offer == Offer.Flower ? "a flower" : place.offer == Offer.Shallows ? "the shallows"
                        : place.offer == Offer.Insects ? "insects" : place.offer == Offer.Carrion ? "something dead" : place.offer == Offer.Water ? ( Has( Food.DiveForFish ) ? "fish" : "the water" ) : place.offer == Offer.Branch ? "fruit" : place.offer == Offer.Trunk ? "grubs" : Has( Food.PounceOnMeadow ) ? "mice" : "the ground";
            if ( act == Act.Sip )      return "Drinking.";
            if ( act == Act.Plunge )   return "Diving.";
            if ( act == Act.Stoop )    return tucked ? "Falling on them." : "Hunting. Getting above the flock.";
            if ( hang > 0f )           return "Hanging there, looking down.";
            if ( place != null && place.offer == Offer.Trunk && Sitting() ) return "Hammering for grubs.";
            if ( act == Act.Hunt )     return "Hungry. Hunting " + what + ".";
            if ( Sitting() )           return "Eating.";
            if ( act == Act.Circle )   return "Hungry. Circling " + what + ".";
            return "Hungry. Off to " + what + ".";
        }
        if ( want == Want.Rest )   return Sitting() ? ( Sleepy() > .5f ? "Asleep." : "Tired. Resting." ) : "Tired. Looking for a place to sit.";
        if ( act == Act.Circle )   return "Riding the warm air up.";
        if ( want == Want.Company ) return flock != null ? "With its flock." : "Lonely. Looking for its own kind.";
        return Sitting() ? "Content. Looking around." : "Content. Out for a fly.";
    }
}
}
