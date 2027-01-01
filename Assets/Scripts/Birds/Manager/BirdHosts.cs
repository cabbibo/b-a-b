using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// Anything that has birds. The manager and its window only know this , so a new sort of bird , with its own shapes ,
// its own steps of detail and its own moods , needs one of these and nothing else changes:
//
//   Groups   its flocks , with the name of their kind. The same name as somewhere else = the same kind
//   Birds    who is in one of them
//   Where    where one is and what it's up to ( that's where moods go: any words you like )
//   Filter   stop drawing the kinds BirdManager.Shows( kind ) says no to
//
// and where it picks a shape by size on screen , pass that size through BirdManager.Seen( ) first.
// Then once:  BirdManager.Join( new MyHost() );
//
// ( A bird that is a LivingBird or is painted needs none of this. It's in here already. )
public interface IBirdHost
{
    void Groups( List<BirdGroup> into );
    void Birds( object group , List<BirdPick> into , int most );
    bool Where( BirdPick p , out BirdSpot s );      // p.n == -1: the whole group. False = it isn't there any more
    void Filter();                                  // every frame while some kinds are hidden , and once after
}

// A flock , a home , or a few that live near each other.
public struct BirdGroup
{
    public IBirdHost host;
    public object    what;          // the flock itself
    public string    kind , name;   // "Starling" , "Painted , Birds 1"
    public int       count;
    public Vector3   middle;
    public float     radius;
    public string    state;         // "far" , "near you" , "living"
    public Object    from;          // what to select in the scene
}

// One bird. Either the thing itself or its number in the flock.
public struct BirdPick
{
    public IBirdHost host;
    public object    group , bird;
    public int       n;

    public bool Same( BirdPick o ) => group == o.group && bird == o.bird && n == o.n;
    public static BirdPick Whole( BirdGroup g ) => new BirdPick { host = g.host , group = g.what , n = -1 };
}

public struct BirdSpot
{
    public Vector3 pos , way;
    public float   size;            // wing tip to wing tip. The whole group: how far across
    public string  kind , doing;
}

// ── Living birds ( Birdscape ) ───────────────────────────────────────────────────────────────────
public class LivingHost : IBirdHost
{
    readonly Dictionary<object , List<LivingBird>> flocks = new Dictionary<object , List<LivingBird>>();
    readonly List<object> empty = new List<object>();

    static Birdscape[] scapes = new Birdscape[0];
    static float       looked = -9f;
    internal static Birdscape[] Scapes()
    {
        if ( Time.unscaledTime - looked > 1f || Time.unscaledTime < looked ) { looked = Time.unscaledTime; scapes = Object.FindObjectsOfType<Birdscape>(); }
        return scapes;
    }

    public void Groups( List<BirdGroup> into )
    {
        foreach ( List<LivingBird> l in flocks.Values ) l.Clear();
        foreach ( Birdscape s in Scapes() ) {
            if ( s == null ) continue;
            foreach ( LivingBird b in s.all ) {
                if ( b == null || b.mind == null || b.painted ) continue;       // those are listed with their painted flock
                object key = (object)b.mind.flock ?? b.bird;
                if ( !flocks.TryGetValue( key , out List<LivingBird> l ) ) flocks[key] = l = new List<LivingBird>();
                l.Add( b );
            }
        }
        empty.Clear();
        foreach ( var f in flocks ) {
            if ( f.Value.Count == 0 ) { empty.Add( f.Key ); continue; }
            Round( f.Value , out Vector3 middle , out float radius );
            LivingBird b = f.Value[0];
            into.Add( new BirdGroup { host = this , what = f.Key , kind = b.bird.kind.name , name = f.Key is BirdFlock ? "Living , a flock" : "Living , each on its own" , count = f.Value.Count , middle = middle , radius = radius , state = "living" , from = b.transform.parent != null ? b.transform.parent.gameObject : b.gameObject } );
        }
        foreach ( object k in empty ) flocks.Remove( k );
    }

    static void Round( List<LivingBird> l , out Vector3 middle , out float radius )
    {
        middle = Vector3.zero; radius = 0f;
        int n = 0;
        foreach ( LivingBird b in l ) if ( b != null ) { middle += b.mind.pos; n++; }
        if ( n > 0 ) middle /= n;
        foreach ( LivingBird b in l ) if ( b != null ) radius = Mathf.Max( radius , ( b.mind.pos - middle ).magnitude + b.mind.kind.wingspan );
    }

    public void Birds( object group , List<BirdPick> into , int most )
    {
        if ( !flocks.TryGetValue( group , out List<LivingBird> l ) ) return;
        for ( int i = 0; i < l.Count && i < most; i++ ) if ( l[i] != null ) into.Add( new BirdPick { host = this , group = group , bird = l[i] } );
    }

    public bool Where( BirdPick p , out BirdSpot s )
    {
        s = new BirdSpot();
        if ( p.n < 0 ) {
            if ( p.group == null || !flocks.TryGetValue( p.group , out List<LivingBird> l ) || l.Count == 0 ) return false;
            Round( l , out s.pos , out float r );
            s.size = r * 2f;
            s.way  = Vector3.forward;
            return true;
        }
        LivingBird b = p.bird as LivingBird;
        if ( b == null || !b.isActiveAndEnabled || b.mind == null ) return false;
        s = Spot( b );
        return true;
    }

    internal static BirdSpot Spot( LivingBird b ) => new BirdSpot { pos = b.transform.position , way = b.mind.facing , size = b.mind.kind.wingspan , kind = b.bird.kind.name , doing = b.mind.Says() };

    public void Filter()
    {
        foreach ( Birdscape s in Scapes() ) if ( s != null )
            foreach ( LivingBird b in s.all ) if ( b != null && b.body != null ) b.body.hidden = !BirdManager.Shows( b.bird.kind.name , b );
    }
}

// ── Painted flocks and flocks on curves ( BirdCrowds ) ───────────────────────────────────────────
public class CrowdHost : IBirdHost
{
    public void Groups( List<BirdGroup> into )
    {
        foreach ( CrowdFlock f in BirdCrowds.Flocks ) {
            if ( f.count == 0 ) continue;
            string kind = BirdCrowds.KindOf( f );
            if ( kind == null ) continue;
            BirdRoute q = f.owner as BirdRoute;
            PaintedBirds.Row r = f.owner as PaintedBirds.Row;
            into.Add( new BirdGroup {
                host = this , what = f , kind = kind , count = f.count , middle = f.middle , radius = f.radius ,
                name  = q != null ? "On a curve , " + q.name : BirdCrowds.IsGuest( r ) ? "Put out to look at" : "Painted , " + PaintedBirds.PaintName( r.paintedOn ) ,
                state = f.living != null ? "living" : f.near != null ? "near" : f.Hidden ? "on its way" : "far" ,
                from  = q != null ? q.gameObject : PaintedBirds.It != null ? PaintedBirds.It.gameObject : null
            } );
        }
    }

    public void Birds( object group , List<BirdPick> into , int most )
    {
        if ( group is CrowdFlock f ) for ( int i = 0; i < f.count && i < most; i++ ) into.Add( new BirdPick { host = this , group = f , n = i } );
    }

    public bool Where( BirdPick p , out BirdSpot s )
    {
        s = new BirdSpot();
        CrowdFlock f = p.group as CrowdFlock;
        if ( f == null || f.count == 0 || !BirdCrowds.Has( f ) ) return false;
        if ( p.n < 0 ) { s.pos = f.middle; s.size = f.radius * 2f; s.way = Vector3.forward; return true; }
        int n = Mathf.Min( p.n , f.count - 1 );                 // eaten ones close up from the end
        string kind = BirdCrowds.KindOf( f );
        if ( f.living != null ) {
            if ( n >= f.living.birds.Count || f.living.birds[n] == null ) return false;
            s = LivingHost.Spot( f.living.birds[n] );
            return true;
        }
        if ( !BirdCrowds.Bird( f , n , out CrowdBird b ) ) return false;
        s = new BirdSpot { pos = b.pos , way = b.facing , size = f.ways.size , kind = kind , doing = b.sit > .5f ? "On the ground with its flock." : f.near != null ? "Near , and ready to run from you." : "Far off , going where its flock goes." };
        return true;
    }

    public void Filter() {}         // BirdCrowds asks as it draws
}

// ── Bats , cliff swallows , bees , fish and mantas ( WingedThings ) ──────────────────────────────
public class WingedHost : IBirdHost
{
    public static string KindOf( WingedHome h )
    {
        switch ( h.lives ) {
            case WingedHome.Lives.Bats:          return "Bat";
            case WingedHome.Lives.CliffSwallows: return "Cliff swallow";
            case WingedHome.Lives.FlyingFish:    return "Flying fish";
            case WingedHome.Lives.MantaRays:     return "Manta ray";
            default:                             return "Bee";
        }
    }

    public void Groups( List<BirdGroup> into )
    {
        foreach ( WingedHome h in WingedThings.Homes ) {
            if ( h == null || h.mine.Count == 0 ) continue;
            Round( h , out Vector3 middle , out float radius );
            into.Add( new BirdGroup { host = this , what = h , kind = KindOf( h ) , name = h.name , count = h.mine.Count , middle = middle , radius = radius , state = WingedThings.IsAwake( h ) ? "living" : "asleep , too far away" , from = h.gameObject } );
        }
    }

    static void Round( WingedHome h , out Vector3 middle , out float radius )
    {
        middle = Vector3.zero; radius = 0f;
        foreach ( Winged w in h.mine ) middle += w.pos / h.mine.Count;
        foreach ( Winged w in h.mine ) radius = Mathf.Max( radius , ( w.pos - middle ).magnitude + w.span );
    }

    public void Birds( object group , List<BirdPick> into , int most )
    {
        if ( group is WingedHome h && h != null ) for ( int i = 0; i < h.mine.Count && i < most; i++ ) if ( !h.mine[i].Hidden() ) into.Add( new BirdPick { host = this , group = h , bird = h.mine[i] } );
    }

    public bool Where( BirdPick p , out BirdSpot s )
    {
        s = new BirdSpot();
        WingedHome h = p.group as WingedHome;
        if ( h == null || h.mine.Count == 0 ) return false;
        if ( p.n < 0 ) { Round( h , out s.pos , out float r ); s.size = r * 2f; s.way = Vector3.forward; return true; }
        Winged w = p.bird as Winged;
        if ( w == null || !h.mine.Contains( w ) ) return false;
        s = new BirdSpot { pos = w.pos , way = w.fwd , size = w.span * w.size , kind = KindOf( h ) , doing = w.Says() };
        return true;
    }

    public void Filter() {}         // WingedThings asks as it draws
}

// ── The older birds ( PreyManager ) ──────────────────────────────────────────────────────────────
public class PreyHost : IBirdHost
{
    PreyManager[] managers = new PreyManager[0];
    float looked = -9f;
    readonly List<Renderer> looks = new List<Renderer>();

    PreyManager[] Managers()
    {
        if ( Time.unscaledTime - looked > 1f || Time.unscaledTime < looked ) { looked = Time.unscaledTime; managers = Object.FindObjectsOfType<PreyManager>(); }
        return managers;
    }

    public static string KindOf( PreyManager m ) => m.preyConfig != null ? m.preyConfig.name : m.name;

    public void Groups( List<BirdGroup> into )
    {
        foreach ( PreyManager m in Managers() ) {
            if ( m == null || m.Birds.Count == 0 ) continue;
            Round( m , out Vector3 middle , out float radius );
            into.Add( new BirdGroup { host = this , what = m , kind = KindOf( m ) , name = "PreyManager , " + m.name , count = m.Birds.Count , middle = middle , radius = radius , state = "living" , from = m.gameObject } );
        }
    }

    static void Round( PreyManager m , out Vector3 middle , out float radius )
    {
        middle = Vector3.zero; radius = 1f;
        int n = 0;
        foreach ( PreyController b in m.Birds ) if ( b != null ) { middle += b.transform.position; n++; }
        if ( n > 0 ) middle /= n;
        foreach ( PreyController b in m.Birds ) if ( b != null ) radius = Mathf.Max( radius , ( b.transform.position - middle ).magnitude + 1f );
    }

    public void Birds( object group , List<BirdPick> into , int most )
    {
        PreyManager m = group as PreyManager;
        if ( m != null ) for ( int i = 0; i < m.Birds.Count && i < most; i++ ) if ( m.Birds[i] != null ) into.Add( new BirdPick { host = this , group = m , bird = m.Birds[i] } );
    }

    public bool Where( BirdPick p , out BirdSpot s )
    {
        s = new BirdSpot();
        if ( p.n < 0 ) {
            PreyManager m = p.group as PreyManager;
            if ( m == null || m.Birds.Count == 0 ) return false;
            Round( m , out s.pos , out float r );
            s.size = r * 2f; s.way = Vector3.forward;
            return true;
        }
        PreyController b = p.bird as PreyController;
        if ( b == null || !b.isActiveAndEnabled ) return false;
        s = new BirdSpot { pos = b.transform.position , way = b.transform.forward , size = 1.2f , kind = p.group as PreyManager != null ? KindOf( (PreyManager)p.group ) : b.name , doing = b.state.ToString() };
        return true;
    }

    public void Filter()
    {
        foreach ( PreyManager m in Managers() ) {
            if ( m == null ) continue;
            foreach ( PreyController b in m.Birds ) {
                if ( b == null ) continue;
                bool hide = !BirdManager.Shows( KindOf( m ) , b );
                b.GetComponentsInChildren( true , looks );
                foreach ( Renderer r in looks ) r.forceRenderingOff = hide;
                foreach ( BirdBody body in b.GetComponentsInChildren<BirdBody>() ) body.hidden = hide;
            }
        }
    }
}
}
