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
    [System.NonSerialized] public BirdRespawn keeper;       // the place it comes back to , if it has one

    BirdLanding landing;                            // each kind's own way down , onto a branch or running it off on the ground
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
        if ( mind.place.radius <= 0f || o == Offer.Water ) return false;
        for ( int i = 1; i < 6; i++ ) {
            Vector3 p = mind.spot + ( mind.pos - mind.spot ) * ( i / 5f );
            if ( p.y < mind.land.Ground( p.x , p.z ) + .05f * i * mind.kind.wingspan ) return false;
        }
        return true;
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
            if ( ground || ( mind.place.radius <= 0f && AirBelow() ) ) {
                if ( landing == null ) landing = new BirdLanding();
                landing.Habits = body.Habits;           // it has its own ways , and keeps them
                landing.Begin( bird.body , mind.pos , mind.vel , BirdHolds.At( mind.place , mind.spot , ground , mind.land ) , mind.spot , Scale() , ground );
                mind.flownIn = true;
                ran = 0f;
            }
        }
        if ( mind.flownIn ) {
            BirdBodyPose p = landing.Step( dt );
            if ( landing.GaveUp ) { mind.Shoo(); Show(); return; }           // somebody is in the way and there is no room beside them
            mind.vel    = p.velocity;
            mind.facing = p.facing.normalized;
            mind.effort = p.effort;
            if ( !landing.Touched ) mind.pos = landing.Position;
            else {
                mind.pos = p.position;
                if ( landing.RunSeconds > 0f ) mind.pos.y = Mathf.Max( mind.land.Ground( mind.pos.x , mind.pos.z ) , mind.spot.y - 2f );
                p.position = mind.pos;
                if ( ran >= landing.RunSeconds ) { mind.spot = mind.pos; mind.Touchdown(); }     // where it really stands
                ran += dt;
            }
            Draw( p );
        } else {
            if ( landing != null && landing.Coming ) landing.Cancel();       // took fright halfway
            Show();
        }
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

        // on the water it floats instead of standing on top
        if ( p.motion == BirdMotion.Perched && mind.place != null && mind.place.offer == Offer.Water )
            p.position.y -= ( bird.body.StandHeight / Mathf.Max( .01f , bird.body.wingspan ) - .03f ) * mind.kind.wingspan;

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
