using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace LivingBirds
{
// The closest flocks get minds of their own: each bird becomes a LivingBird in the scene's Birdscape , flying on from
// where it was. When you've gone they fly back to their places and the formula has them again.
public class CrowdLiving
{
    public readonly List<LivingBird> birds = new List<LivingBird>();
    public float age;
    CrowdFlock f;
    Birdscape  scape;
    BirdFlock  flock;
    UnityAction<LivingBird> eaten;

    // Birdscape puts a new bird out for each one you catch , if it has that bird on its list. These have their own way
    // of coming back ( the painted number ) , so they wear a copy it doesn't know.
    static readonly Dictionary<LivingBirdSO , LivingBirdSO> copies = new Dictionary<LivingBirdSO , LivingBirdSO>();
    static LivingBirdSO Copy( LivingBirdSO b )
    {
        if ( !copies.TryGetValue( b , out LivingBirdSO c ) || c == null ) { c = Object.Instantiate( b ); c.name = b.name; c.hideFlags = HideFlags.DontSave; copies[b] = c; }
        c.kind = b.kind;        // still the same numbers , so tuning it while playing works
        return c;
    }

    public static bool Can( CrowdFlock f , Birdscape scape ) => scape != null && scape.Land != null && scape.isActiveAndEnabled && f.near != null && f.near.loose == 0 && f.frame.down * ( f.ways.shape == CrowdShape.Loose ? 0f : 1f ) <= 0f;

    public void Begin( CrowdFlock flockOf , LivingBirdSO bird , Birdscape s , System.Action onEaten )
    {
        f = flockOf; scape = s;
        LivingBirdSO wears = Copy( bird );
        flock = null;
        if ( f.ways.shape != CrowdShape.Loose ) {
            flock = new BirdFlock( bird.kind , f.home , f.seed );
            flock.lead = flock.middle = f.frame.head;
            s.Land.flocks.Add( flock );
        }
        for ( int i = 0; i < f.count; i++ ) {
            CrowdNear.One b = f.near.birds[i];
            BirdMind m = new BirdMind( bird.kind , s.Land , b.pos , unchecked( (uint)( f.seed * 1e6f ) + (uint)i * 13u ) );
            m.vel    = b.vel;
            m.facing = b.facing;
            m.home   = f.home;
            m.flock  = flock;
            if ( bird.kind.flight == FlightStyle.Hop ) { m.act = Act.Hop; m.vel = Vector3.zero; }
            else if ( b.sit > .5f ) m.act = Act.TakeOff;
            s.Land.birds.Add( m );
            flock?.birds.Add( m );

            var go = new GameObject( bird.kind.name );
            go.transform.SetParent( s.transform , false );
            LivingBird l = go.AddComponent<LivingBird>();
            l.bird  = wears;
            l.mind  = m;
            l.body  = go.AddComponent<BirdBody>();
            l.grown = 1f;
            l.painted = true;
            s.all.Add( l );
            birds.Add( l );
        }
        eaten = b => { if ( birds.Remove( b ) ) { f.count--; onEaten(); } };
        s.onCatch.AddListener( eaten );
    }

    // Where they are now , roughly. True once nobody's scared.
    public bool Look()
    {
        if ( birds.Count == 0 ) return true;
        Vector3 sum = Vector3.zero;
        bool calm = true;
        foreach ( LivingBird b in birds ) { sum += b.mind.pos; if ( b.mind.want == Want.Safety ) calm = false; }
        f.middle = sum / birds.Count;
        f.radius = 0f;
        foreach ( LivingBird b in birds ) f.radius = Mathf.Max( f.radius , ( b.mind.pos - f.middle ).magnitude );
        return calm;
    }

    // Whole minds , crystal bodies: the body still works out how it lands , sits and beats , and the flock's crystals do that
    CrowdBird[] worn = new CrowdBird[0];
    public void Wear( bool crystal ) { foreach ( LivingBird b in birds ) if ( b != null && b.body.hidden != crystal ) b.body.hidden = crystal; }
    public CrowdBird[] Drawn( out int count )
    {
        if ( worn.Length < birds.Count ) worn = new CrowdBird[birds.Count + 8];
        count = 0;
        foreach ( LivingBird b in birds ) {
            if ( b == null || b.mind.gone ) continue;
            BirdBody d = b.body; Vector4 beat = d.beat; float sit = d.body.z;
            if ( beat.y + sit + beat.x == 0f && d.DrawnPosition == Vector3.zero ) continue;         // not once drawn yet
            worn[count++] = new CrowdBird { pos = Vector3.Lerp( d.DrawnPosition , b.mind.pos , sit ) , size = b.mind.kind.wingspan * Mathf.SmoothStep( 0f , 1f , b.grown ) , facing = d.DrawnRotation * Vector3.forward ,
                                            phase = beat.x , amp = beat.y * ( 1f - beat.z ) , sit = Mathf.Max( sit , beat.z * .55f ) , bank = d.Pose.bank * Mathf.Deg2Rad / 1.05f , seed = d.body.y };
        }
        return worn;
    }

    // Hand them back , each from where it is.
    public void End( CrowdNear to )
    {
        if ( to != null ) {
            to.Begin( f );
            to.fresh = false;
            to.loose = birds.Count;
            for ( int i = 0; i < birds.Count && i < to.birds.Length; i++ ) {
                BirdMind m = birds[i].mind;
                to.birds[i] = new CrowdNear.One { pos = m.pos , vel = m.vel , facing = m.facing , breath = m.breath , ahead = 999f , wall = Vector3.up , side = 1f , mode = 2 , amp = 1f , sit = m.move == BirdMove.Perched || m.move == BirdMove.Ground ? 1f : 0f };
            }
        }
        if ( scape != null ) {
            scape.onCatch.RemoveListener( eaten );
            if ( flock != null && scape.Land != null ) scape.Land.flocks.Remove( flock );
            foreach ( LivingBird b in birds ) {
                if ( b == null ) continue;
                scape.Land?.Remove( b.mind );
                scape.all.Remove( b );
                Object.Destroy( b.gameObject );
            }
        }
        birds.Clear();
    }
}
}
