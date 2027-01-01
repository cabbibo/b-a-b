using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// Put one where something with wings lives: in the middle of a cave , in a hall , out at sea , on a hive.
// Everything else finds itself: ceilings to hang from , walls to build nests on , flowers to visit.
//
// Menu: Bird Island > Birds > Winged
public class WingedHome : MonoBehaviour
{
    public enum Lives { Bats , CliffSwallows , FlyingFish , MantaRays , Bees , BeeSwarm }

    public Lives lives = Lives.Bats;
    [Range( 1 , 200 )] public int howMany = 30;
    [Tooltip( "How far from here they go. For bats: how far from here to look for ceilings." )]
    public float roam = 30f;
    public int   seed = 1;
    [Tooltip( "Which crystal bird they look like. Empty: the one made for them. Say on Winged things or the Birdscape if you want the older painted ones." )]
    public CrystalBirds.CrystalBirdSO crystal;

    [Header( "If you want to say where" )]
    [Tooltip( "Bats: a point just outside the cave. Empty = the nearest way out it can find." )]
    public Transform wayOut;
    [Tooltip( "Bats and swallows: where they go to feed. Empty = just outside." )]
    public Transform feeding;
    [Tooltip( "Swallows: where the nests are , facing out. Swarm: branches to hang from. Empty = it finds some." )]
    public List<Transform> places = new List<Transform>();
    [Tooltip( "Draws simple nests and a hive , and grows flowers if there are none about." )]
    public bool standIns = true;

    [Header( "Manta rays" )]
    [Range( 0f , 12f )]
    [Tooltip( "How often one of them decides to jump out of the water: 2 = about every half minute , 0 = never. Others nearby sometimes join in , so you'll see a few more than this. They need about 7 units of water , and jump highest over 13 or more." )]
    public float leapsAMinute = 2f;

    [Header( "When you catch one" )]
    [Tooltip( "Off = you only touch it. Mantas are off to begin with." )]
    public bool eaten = true;
    public int  crystals = 1;
    [Range( 0f , 1f )] public float crystalType = .5f;
    public float backAfter = 20f;

    [System.NonSerialized] public readonly List<Winged> mine = new List<Winged>();
    [System.NonSerialized] public int caught;
    [System.NonSerialized] public BirdRespawn back;        // put one on the same object to say when they come back

    Wilds     wild;
    BatCave   cave;
    FishShoal shoal;
    BeeHive   hive;
    MantaPod  pod;
    BeeSwarm  swarm;
    readonly List<GameObject> props = new List<GameObject>();      // the nests and flowers it made

    public WingedKind Kind => lives == Lives.Bats ? WingedKind.Bat : lives == Lives.CliffSwallows ? WingedKind.Swallow : lives == Lives.FlyingFish ? WingedKind.Fish
                            : lives == Lives.MantaRays ? WingedKind.Manta : WingedKind.Bee;

    private void OnEnable()  { WingedThings.Join( this ); }
    private void OnDisable() { WingedThings.Leave( this ); }

    public void Settle( Wilds w )
    {
        wild = w;
        back = GetComponent<BirdRespawn>();
        uint s     = (uint)Mathf.Max( 1 , seed ) * 977u;
        int  first = w.all.Count;
        // switched off and on again: it starts afresh , so not a second set of nests
        foreach ( GameObject g in props ) if ( g != null ) Destroy( g );
        props.Clear();
        int kids = transform.childCount;
        switch ( lives ) {
            case Lives.Bats:          Bats( s );     break;
            case Lives.CliffSwallows: Swallows( s ); break;
            case Lives.FlyingFish:    shoal = new FishShoal( w , transform.position , roam * .6f , s ); shoal.Settle( howMany , s + 1u ); break;
            case Lives.MantaRays:     Mantas( s );   break;
            case Lives.Bees:          Bees( s );     break;
            case Lives.BeeSwarm:      Swarm( s );    break;
        }
        for ( int i = first; i < w.all.Count; i++ ) mine.Add( w.all[i] );
        for ( int i = kids; i < transform.childCount; i++ ) props.Add( transform.GetChild( i ).gameObject );
    }

    // What the whole group does , before each of them does anything.
    public void Step( float dt )
    {
        if ( shoal != null ) shoal.Step( dt );
        if ( hive  != null ) hive.Step( dt );
        if ( swarm != null ) swarm.Step( dt );
        if ( pod   != null ) { pod.leapsAMinute = leapsAMinute; pod.Step( dt ); }
        for ( int i = 0; i < mine.Count; i++ ) if ( !BirdManager.IsPaused( mine[i] ) ) mine[i].Step( dt );
    }

    // Right-click the component while playing. It goes down for its run-up first, so give it three seconds
    [ContextMenu( "Mantas: make one leap" )]
    public void LeapNow()
    {
        Manta m = pod != null ? pod.Somebody() : null;
        if ( m != null ) m.LeapNow(); else if ( Application.isPlaying ) Debug.Log( "[Winged] no manta can leap just now: they need about 7 units of water, and a few seconds between leaps." );
    }

    // T in the test scene
    public void TakeOff( Vector3 from , float within )
    {
        if ( pod   != null && ( transform.position - from ).magnitude < within + roam ) { Manta m = pod.Somebody(); if ( m != null ) m.LeapNow(); }
        if ( shoal != null && ( shoal.lead - from ).magnitude < within + 20f ) shoal.Spook( from , 1f );
        for ( int i = 0; i < mine.Count; i++ ) {
            float d = ( mine[i].pos - from ).magnitude;
            if ( d > within ) continue;
            if ( mine[i] is Bat b ) { if ( i % 3 != 0 || !b.RiseNow() ) b.LeaveNow( true ); }
            else if ( mine[i] is CliffSwallow s && s.act == SwallowAct.Nest ) s.Hear( d / 60f , .9f );
        }
    }

    public void Alarm( Winged from )
    {
        if ( cave  != null ) cave.Alarm( (Bat)from , 9f );
        if ( shoal != null ) shoal.Spook( from.pos , .6f );
    }

    // ── A place with walls ───────────────────────────────────────────────────────────────────────
    AirSpace Space( out Vector3 middle , out Vector3 size )
    {
        ClosedSpace best = null;
        foreach ( ClosedSpace c in ClosedSpace.all ) if ( new Bounds( c.transform.position , c.size ).Contains( transform.position ) ) { best = c; break; }
        if ( best == null ) {
            best = gameObject.AddComponent<ClosedSpace>();
            best.size = new Vector3( roam * 2.4f , roam * 1.4f , roam * 2.4f );
            Debug.Log( "[Winged] " + name + " had no Closed space round it , so it made one its own size. Add one yourself to say how big the place is." , this );
        }
        AirSpace a = best.Air ?? best.Feel();
        if ( wild.air == null ) wild.air = a;
        else if ( wild.air != a && !wild.more.Contains( a ) ) wild.more.Add( a );
        middle = best.transform.position;
        size   = best.size;
        return a;
    }

    void Bats( uint s )
    {
        AirSpace a = Space( out Vector3 middle , out Vector3 size );
        Dice dice  = new Dice( s );
        cave        = new BatCave();
        cave.wild   = wild;
        cave.middle = transform.position;
        cave.round  = Mathf.Clamp( a.Room( transform.position ) * .9f , 2.5f , 12f );
        foreach ( ClosedSpace c in ClosedSpace.all ) if ( c.Air == a ) stone = c.solid;
        cave.gripAt  = Grip;
        cave.floorAt = Floor;
        cave.spots  = Sticking( a.Ceilings( 3f , 1.1f , transform.position , roam , dice , ( howMany + howMany / 2 + 4 ) * 3 ) , howMany + howMany / 2 + 4 );
        if ( cave.spots.Count < howMany ) Debug.LogWarning( "[Winged] only found ceiling for " + cave.spots.Count + " bats. Is " + name + " in open air under a roof , inside its Closed space?" , this );
        cave.wayIn  = new AirWay( a , .9f , 2 );
        cave.wayIn.To( cave.middle );
        cave.wayIn.Flood();
        Vector3 door = wayOut != null ? wayOut.position : FindOut( a , cave.wayIn , dice );
        cave.door   = door;
        cave.field  = feeding != null ? feeding.position : door + Vec.Unit( Vec.Flat( door - cave.middle ) , Vec.up ) * 22f + Vec.up * 8f;
        cave.wayOut = new AirWay( a , .9f , 2 );
        cave.wayOut.To( door );
        cave.wayOut.Flood();
        cave.Settle( howMany , s + 1u );
    }

    // ── What a bat's foot finds ──────────────────────────────────────────────────────────────────
    LayerMask stone = ~0;

    // A foot feels about a little and takes whatever sticks out furthest.
    Vector3 Grip( Vector3 near )
    {
        Vector3 best = near;
        float   low  = 1e9f;
        for ( int i = 0; i < 6; i++ ) {
            float   r = i == 0 ? 0f : i % 2 == 1 ? .045f : .09f;
            Vector3 p = near + new Vector3( Mathf.Sin( i * 2.4f ) * r , 0f , Mathf.Cos( i * 2.4f ) * r );
            if ( !Roof( p , out float y ) || y + r * .7f >= low ) continue;
            low  = y + r * .7f;
            best = new Vector3( p.x , y + .012f , p.z );
        }
        return low < 1e8f ? best : cave.FeelUp( near );
    }

    bool Roof( Vector3 near , out float y )
    {
        bool any = Physics.Raycast( near - Vec.up * .9f , Vec.up , out RaycastHit hit , 2.4f , stone , QueryTriggerInteraction.Ignore );
        y = any ? hit.point.y : near.y;
        return any && hit.normal.y < -.05f;
    }

    Vector3 Floor( Vector3 under )
    {
        return Physics.Raycast( under + Vec.up * .2f , -Vec.up , out RaycastHit hit , 20f , stone , QueryTriggerInteraction.Ignore ) ? hit.point : cave.FeelDown( under );
    }

    // Slide each place down to where the ceiling sticks out , and keep the ones where a body hangs clear of the rock beside it.
    List<Vector3> Sticking( List<Vector3> rough , int most )
    {
        List<Vector3> good = new List<Vector3>();
        foreach ( Vector3 start in rough ) {
            if ( good.Count >= most ) break;
            if ( !Roof( start , out float y ) ) continue;
            Vector3 p = new Vector3( start.x , y , start.z );
            for ( int k = 0; k < 12; k++ ) {
                Vector3 b = p;
                for ( int i = 0; i < 8; i++ ) {
                    Vector3 q = p + new Vector3( Mathf.Sin( i * .785f ) , 0f , Mathf.Cos( i * .785f ) ) * .12f;
                    if ( Roof( q , out y ) && y < b.y - .004f && Vec.Flat( q - start ).magnitude < 1.3f ) b = new Vector3( q.x , y , q.z );
                }
                if ( b == p ) break;
                p = b;
            }
            bool clear = true;
            for ( int i = 0; i < 16 && clear; i++ ) {
                float r = i % 2 == 0 ? .22f : .45f;
                if ( Roof( p + new Vector3( Mathf.Sin( i * .393f ) , 0f , Mathf.Cos( i * .393f ) ) * r , out y ) && y < p.y - .14f - r * .42f ) clear = false;
            }
            foreach ( Vector3 o in good ) if ( Vec.Flat( o - p ).sqrMagnitude < .67f && Mathf.Abs( o.y - p.y ) < 1.5f ) clear = false;
            if ( clear ) good.Add( p );
        }
        if ( good.Count >= most / 3 ) return good;
        return rough.Count > most ? rough.GetRange( 0 , most ) : rough;         // no colliders to speak of: go by feel
    }

    // The nearest place on the edge of the box that you can fly to from inside.
    Vector3 FindOut( AirSpace a , AirWay from , Dice dice )
    {
        Vector3 best = transform.position;
        float   near = 1e9f;
        float   x1   = ( a.nx - 1 ) * a.cell , y1 = ( a.ny - 1 ) * a.cell , z1 = ( a.nz - 1 ) * a.cell , e = a.cell * 2.5f;
        for ( int i = 0; i < 3000; i++ ) {
            Vector3 p = a.min + new Vector3( dice.Range( e , x1 - e ) , dice.Range( e , y1 - e ) , dice.Range( e , z1 - e ) );
            int     f = i % 5;                                  // four sides and the top , never the floor
            if ( f == 0 ) p.x = a.min.x + e; else if ( f == 1 ) p.x = a.min.x + x1 - e; else if ( f == 2 ) p.z = a.min.z + e; else if ( f == 3 ) p.z = a.min.z + z1 - e; else p.y = a.min.y + y1 - e;
            if ( a.Room( p ) < 1.2f ) continue;
            float d = from.Left( p );
            if ( d > 0f && d < near ) { near = d; best = p; }
        }
        if ( near > 1e8f ) Debug.LogWarning( "[Winged] couldn't find a way out of the cave at " + name + ". Make its Closed space bigger , or set Way Out." , this );
        return best;
    }

    // ── Nests ────────────────────────────────────────────────────────────────────────────────────
    void Swallows( uint s )
    {
        AirSpace a = Space( out Vector3 middle , out Vector3 size );
        Dice dice  = new Dice( s );
        SwallowTown town = new SwallowTown();
        town.wild    = wild;
        town.middle  = transform.position;
        town.half    = size * .38f;
        town.outside = feeding != null ? feeding.position : transform.position;
        town.roam    = Mathf.Max( roam , size.x * .6f );
        foreach ( Transform t in places ) if ( t != null ) Nest( town , t.position - t.forward * .86f + Vec.up * .12f , t.forward );
        if ( town.nests.Count == 0 ) FindWalls( town , a , dice );
        if ( town.nests.Count == 0 ) Debug.LogWarning( "[Winged] no wall with a roof over it near " + name + " to build a nest on. Add empty objects to Places , facing out from the wall." , this );
        town.home = new AirWay( a , 1f , 2 );
        town.home.To( transform.position );
        town.home.Flood();
        town.Settle( s + 1u );
    }

    // Cliff swallows build high on a wall , tight up under something , next to each other.
    void FindWalls( SwallowTown town , AirSpace a , Dice dice )
    {
        LayerMask solid = ~0;
        foreach ( ClosedSpace c in ClosedSpace.all ) if ( c.Air == a ) solid = c.solid;
        for ( int i = 0; i < 9000 && town.nests.Count < howMany; i++ ) {
            Vector3 p;
            if ( town.nests.Count > 0 && dice.Next() < .75f ) p = town.nests[(int)( dice.Next() * town.nests.Count )].door + new Vector3( dice.Range( -2.4f , 2.4f ) , dice.Range( -.6f , .6f ) , dice.Range( -2.4f , 2.4f ) );
            else p = transform.position + new Vector3( dice.Range( -roam , roam ) , dice.Range( -.4f , .6f ) * roam , dice.Range( -roam , roam ) );
            if ( !a.Holds( p ) || a.Room( p ) < .5f ) continue;
            float   an = dice.Range( 0f , 6.283f );
            RaycastHit wall , roof;
            if ( !Physics.Raycast( p , new Vector3( Mathf.Sin( an ) , 0f , Mathf.Cos( an ) ) , out wall , 7f , solid , QueryTriggerInteraction.Ignore ) || Mathf.Abs( wall.normal.y ) > .35f ) continue;
            Vector3 n = Vec.Unit( Vec.Flat( wall.normal ) , Vec.up );
            if ( !Physics.Raycast( wall.point + n * .45f , Vec.up , out roof , 5f , solid , QueryTriggerInteraction.Ignore ) || roof.normal.y > -.3f ) continue;
            Vector3 q = new Vector3( wall.point.x , roof.point.y - .72f - dice.Next() * .3f , wall.point.z ) + n * 1.2f;
            if ( !Physics.Raycast( q , -n , out wall , 1.8f , solid , QueryTriggerInteraction.Ignore ) ) continue;
            Vector3 door = wall.point + n * .86f;
            if ( wild.Clear( door + n * .8f , n , .4f , 4f ) < 2.2f || wild.Clear( door + n * .8f , -Vec.up , .4f , 3f ) < 2.4f ) continue;
            bool close = false;
            foreach ( SwallowNest o in town.nests ) if ( ( o.door - door ).sqrMagnitude < .95f ) close = true;
            if ( !close ) Nest( town , wall.point , n );
        }
    }

    void Nest( SwallowTown town , Vector3 wall , Vector3 n )
    {
        SwallowNest o = new SwallowNest();
        o.door = wall + n * .86f - Vec.up * .12f;
        o.face = Vec.Unit( n + new Vector3( 0f , -.08f , 0f ) , n );
        town.nests.Add( o );
        if ( standIns ) WingedProps.Nest( transform , wall , n , town.nests.Count );
    }

    // ── Water ────────────────────────────────────────────────────────────────────────────────────
    void Mantas( uint s )
    {
        pod = new MantaPod( wild , s );
        for ( int i = 0; i < howMany; i++ ) {
            Manta m = new Manta( wild , transform.position + new Vector3( ( i % 5 ) * 7f - 12f , -( i % 4 ) , i * 3f ) , roam , s + (uint)i * 17u );
            m.home = transform.position;
            pod.Add( m );
            if ( i % 4 == 1 || i % 4 == 2 ) m.ahead = (Manta)wild.all[wild.all.Count - 1];      // threes swim in a train
            wild.all.Add( m );
        }
    }

    // ── Bees ─────────────────────────────────────────────────────────────────────────────────────
    void Bees( uint s )
    {
        hive      = new BeeHive();
        hive.wild = wild;
        hive.face = transform.forward;
        hive.door = transform.position + hive.face * 1.1f;
        foreach ( BirdOffers o in FindObjectsOfType<BirdOffers>() ) if ( o.offer == Offer.Flower ) Flower( o.transform.position );
        foreach ( Birdscape b in FindObjectsOfType<Birdscape>() ) {
            if ( b.Land == null ) continue;
            foreach ( BirdPlace p in b.Land.places ) if ( p.offer == Offer.Flower ) Flower( p.pos );
        }
        foreach ( Vector3 p in Plants.PaintedPlants.Blossoms( transform.position , roam , 200 ) ) Flower( p );      // the painted ones
        if ( hive.flowers.Count < 5 && standIns ) {
            Dice dice = new Dice( s + 5u );
            for ( int i = 0; i < 300 && hive.flowers.Count < 60; i++ ) {
                float a = dice.Range( 0f , 6.283f ) , r = dice.Range( 2.5f , Mathf.Min( roam , 18f ) );
                Vector3 p = transform.position + new Vector3( Mathf.Sin( a ) * r , 0f , Mathf.Cos( a ) * r );
                if ( !Ground( p , out Vector3 g ) || g.y < wild.Sea( g.x , g.z ) + .5f ) continue;
                Flower( WingedProps.Flower( transform , g , dice ) );
            }
        }
        if ( hive.flowers.Count == 0 ) { Debug.LogWarning( "[Winged] no flowers near " + name + " for the bees." , this ); hive.flowers.Add( new BeeFlower { pos = transform.position + hive.face * 6f } ); }
        if ( standIns ) WingedProps.Hive( transform , transform.position , hive.face );
        hive.Settle( howMany , s + 1u );
    }

    void Flower( Vector3 at )
    {
        if ( ( at - transform.position ).sqrMagnitude > roam * roam || hive.flowers.Count > 400 ) return;
        hive.flowers.Add( new BeeFlower { pos = at } );
    }

    bool Ground( Vector3 p , out Vector3 g )
    {
        bool any = Physics.Raycast( p + Vec.up * 12f , -Vec.up , out RaycastHit hit , 40f , ~0 , QueryTriggerInteraction.Ignore );
        g = any ? hit.point : p;
        return any && hit.normal.y > .7f;
    }

    static readonly AirSpace nowhere = new AirSpace( new Vector3( 0f , -99999f , 0f ) , Vector3.one * 2f , 1f );

    void Swarm( uint s )
    {
        swarm = new BeeSwarm( wild , s );
        foreach ( Transform t in places ) if ( t != null ) swarm.boughs.Add( t.position );
        if ( swarm.boughs.Count == 0 ) {
            swarm.boughs.Add( transform.position );
            foreach ( BirdOffers o in FindObjectsOfType<BirdOffers>() )
                if ( o.offer == Offer.Branch && ( o.transform.position - transform.position ).magnitude < roam ) swarm.boughs.Add( o.transform.position - Vec.up * .2f );
        }
        foreach ( Vector3 b in swarm.boughs ) {
            AirSpace a = null;
            foreach ( ClosedSpace c in ClosedSpace.all ) if ( new Bounds( c.transform.position , c.size ).Contains( b ) ) a = c.Air ?? c.Feel();
            AirWay way = new AirWay( a ?? nowhere , 1.2f , 2 );
            if ( a != null ) { way.To( b - Vec.up * 1.6f ); way.Flood(); }
            swarm.ways.Add( way );
        }
        swarm.Settle( howMany , s + 1u );
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = lives == Lives.Bats ? new Color( .7f , .35f , .3f ) : lives == Lives.CliffSwallows ? new Color( .3f , .45f , 1f ) : Kind == WingedKind.Bee ? new Color( 1f , .8f , .2f ) : new Color( .3f , .9f , .9f );
        Gizmos.DrawSphere( transform.position , .5f );
        if ( Kind == WingedKind.Bee || lives == Lives.CliffSwallows ) Gizmos.DrawRay( transform.position , transform.forward * 2f );
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.DrawWireSphere( transform.position , roam );
    }
}
}
