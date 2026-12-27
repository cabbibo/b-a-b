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

    // Tell the body what the mind is doing. Everything between the two is in here.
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

        transform.position = mind.pos;
        if ( bird.body == null ) return;

        // on the water it floats instead of standing on top
        if ( p.motion == BirdMotion.Perched && mind.place != null && mind.place.offer == Offer.Water )
            p.position.y -= ( bird.body.StandHeight / Mathf.Max( .01f , bird.body.wingspan ) - .03f ) * mind.kind.wingspan;

        body.species = bird.body;
        body.scale   = mind.kind.wingspan / Mathf.Max( .01f , bird.body.wingspan ) * Mathf.SmoothStep( 0f , 1f , grown );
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
