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

    BirdLanding landing;                            // the swoop up onto a branch , for bodies that have it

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

    float Scale() => mind.kind.wingspan / Mathf.Max( .01f , bird.body.wingspan );

    // Live for a moment , then show it.
    public void Step( float dt )
    {
        mind.Step( dt );

        // Onto a branch or a ledge with air under it the body flies its own landing. Take fright halfway and
        // the mind has it back at once.
        if ( bird.body != null && bird.body.landing.full && mind.act == Act.Land && mind.place != null && mind.place.radius <= 0f ) {
            if ( !mind.flownIn && AirBelow() ) {
                if ( landing == null ) landing = new BirdLanding();
                landing.Begin( bird.body , mind.pos , mind.vel , mind.spot , Scale() );
                mind.flownIn = true;
            }
        }
        if ( mind.flownIn ) {
            BirdBodyPose p = landing.Step( dt , mind.spot );
            mind.pos    = landing.Touched ? mind.spot : landing.Position;
            mind.vel    = p.velocity;
            mind.facing = p.facing.normalized;
            mind.effort = p.effort;
            if ( landing.Touched ) mind.Touchdown();
            Draw( p );
        } else Show();
    }

    // Tell the body what the mind is doing.
    void Show()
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

        // on the water it floats instead of standing on top
        if ( p.motion == BirdMotion.Perched && mind.place != null && mind.place.offer == Offer.Water )
            p.position.y -= ( bird.body.StandHeight / Mathf.Max( .01f , bird.body.wingspan ) - .03f ) * mind.kind.wingspan;

        Draw( p );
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
