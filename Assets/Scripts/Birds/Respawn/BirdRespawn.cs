using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using WrenUtils;

namespace LivingBirds
{
// A place birds come back to. Something takes a bird away: you ate it , you left it too far behind , it slid into the
// sea , or anything else says so. Then nothing happens until you come close to this place again , and there it is.
//
//   Penguins that slide to the sea do this without one of these: they get their own when you press Play.
//   Put one in yourself to choose the place , the distances , or to do it for any other bird.
//
//   In code , when something happens:
//     BirdRespawn.Take( bird )            this one is gone , until you're close to its place again
//     land.Finish( mind )                 the same , said by a bird's own mind ( BirdMind ) when it's done
//     spot.TakeAll()   spot.BringBack()   everybody here. Both can go straight on a UnityEvent
//     BirdRespawn.BringEveryoneBack()     the whole island , now
//
// A bird that's away is switched off and kept , not destroyed. Nothing runs for it.
//
// Menu: Bird Island > Birds > New place birds come back to
public class BirdRespawn : MonoBehaviour
{
    public enum Where { WhereItLived , InThisCircle , OnPaintedGround }
    public enum Why   { Eaten , TooFar , Finished , Told }

    [Header( "Who" )]
    [Tooltip( "Empty = every kind of bird that lives in the circle." )]
    public LivingBirdSO bird;
    [Tooltip( "Birds this brings by itself. They aren't there until you come close. 0 = it looks after the ones that already live in the circle." )]
    [Range( 0 , 200 )] public int howMany = 0;
    [Tooltip( "Yellow in the Scene view." )]
    public float circle = 25f;
    [Tooltip( "Anything else in the scene to do this for , like a bird you placed by hand. It's switched off and on again." )]
    public List<GameObject> alsoThese = new List<GameObject>();

    [Header( "What takes one away" )]
    public bool whenEaten = true;
    [Tooltip( "Birds that can't fly , when they end up in the sea. Birds that swim are fine there." )]
    public bool whenItReachesTheSea = true;
    [Tooltip( "When it's further from you than this. 0 = never. Red in the Scene view." )]
    public float whenFurtherThan = 400f;

    [Header( "Where and when it comes back" )]
    public Where comesBack = Where.WhereItLived;
    [Tooltip( "Which paint , when it comes back on painted ground." )]
    public PaintedOn paintedOn = PaintedOn.Birds1;
    [Tooltip( "Only when you're this close to where it comes back. Green in the Scene view." )]
    public float whenYouAreWithin = 120f;
    [Tooltip( "Seconds it stays away at least." )]
    public float waitAtLeast = 5f;

    [Header( "When it happens" )]
    [Tooltip( "Says where it was." )]
    public UnityEvent<Vector3> onGone = new UnityEvent<Vector3>();
    public UnityEvent<Vector3> onBack = new UnityEvent<Vector3>();

    // Made by itself for birds that can't fly.
    [NonSerialized] public bool byItself;

    public int Here => here.Count;
    public int Away => away.Count;

    // One bird , here or away. What it is: a living bird , or something placed by hand.
    class One
    {
        public LivingBird   b;
        public GameObject   thing;
        public Quaternion   turned;
        public BirdFlock    flock;
        public Vector3      home;
        public float        ready;      // not before this
        public float        since;      // when it came back
        public float        seen;       // how long you've been looking at the spot it wants
        public bool         now;        // somebody asked for it , so don't wait for anything
    }

    readonly List<One> here = new List<One>();
    readonly List<One> away = new List<One>();
    Birdscape    scape;
    BirdFlock    ours;
    bool         begun , complained;
    int          nextAway , madeFlock;
    float        wait;
    float[]      paint;
    IslandData   island;
    Terrain      ground;

    static readonly List<BirdRespawn> spots = new List<BirdRespawn>();
    static Loop loop;

    // Never away closer than it comes back , whatever the numbers say , or it would flicker at the edge.
    public float Far => whenFurtherThan <= 0f ? float.MaxValue : Mathf.Max( whenFurtherThan , ( whenYouAreWithin + circle ) * 1.3f );

    // ── From anywhere ────────────────────────────────────────────────────────────────────────────

    // This bird is gone until you're close to its place again. False if nobody is looking after it.
    public static bool Take( LivingBird b , Why why = Why.Told )
    {
        BirdRespawn r = b != null ? b.keeper : null;
        if ( r == null || !r.isActiveAndEnabled || ( why == Why.Eaten && !r.whenEaten ) || ( why == Why.TooFar && r.whenFurtherThan <= 0f ) ) return false;
        int i = r.here.FindIndex( o => o.b == b );
        if ( i < 0 ) return false;
        r.Send( i , why );
        return true;
    }

    public static bool Take( GameObject thing )
    {
        LivingBird b = thing != null ? thing.GetComponentInParent<LivingBird>() : null;
        if ( b != null ) return Take( b );
        foreach ( BirdRespawn r in spots ) {
            int i = r.here.FindIndex( o => o.thing == thing && thing != null );
            if ( i >= 0 ) { r.Send( i , Why.Told ); return true; }
        }
        return false;
    }

    public static bool BringBack( LivingBird b )
    {
        if ( b == null || b.keeper == null ) return false;
        One o = b.keeper.away.Find( q => q.b == b );
        if ( o != null ) o.now = true;
        return o != null;
    }

    public static void BringBack( LivingBirdSO kind )
    {
        foreach ( BirdRespawn r in spots ) foreach ( One o in r.away ) if ( o.b != null ? o.b.bird == kind : r.bird == kind && o.thing == null ) o.now = true;
    }

    // Everybody , now: these , the painted flocks you've eaten from , and the bats and bees.
    public static void BringEveryoneBack()
    {
        foreach ( BirdRespawn r in spots ) r.BringBack();
        BirdCrowds.BringBack();
        WingedThings.BringBack( null );
    }

    // ── For the ones here. These work from a UnityEvent ──────────────────────────────────────────
    public void TakeAll()
    {
        for ( int i = here.Count - 1; i >= 0; i-- ) Send( i , Why.Told );
        WingedHome w = GetComponent<WingedHome>();
        if ( w != null ) WingedThings.Take( w );
    }

    public void BringBack()
    {
        foreach ( One o in away ) o.now = true;
        WingedHome w = GetComponent<WingedHome>();
        if ( w != null ) WingedThings.BringBack( w );
    }

    public void BringOneBack()
    {
        foreach ( One o in away ) if ( !o.now ) { o.now = true; return; }
    }

    // ── Who belongs here ─────────────────────────────────────────────────────────────────────────

    // Birdscape says this for each bird it makes.
    internal static void Born( Birdscape s , LivingBird b )
    {
        if ( b.keeper != null || !s.birds.Exists( l => l.bird == b.bird ) ) return;       // painted flocks look after their own
        BirdRespawn best = null;
        foreach ( BirdRespawn r in spots )
            if ( r.Wants( b ) && ( best == null || r.circle < best.circle ) ) best = r;
        if ( best == null && b.mind.kind.flight == FlightStyle.Hop ) best = Own( s , b );
        if ( best != null ) best.Keep( s , b );
    }

    // The mind said it's done , in the sea or anywhere else.
    internal static void Finished( Birdscape s )
    {
        foreach ( BirdMind m in s.Land.finished ) {
            LivingBird b = s.all.Find( q => q.mind == m );
            if ( b != null ) Take( b , Why.Finished );
        }
        s.Land.finished.Clear();
    }

    bool Wants( LivingBird b )
    {
        if ( howMany > 0 || ( bird != null && bird != b.bird ) || GetComponent<WingedHome>() != null ) return false;
        Vector3 d = b.mind.home - transform.position;
        return d.x * d.x + d.z * d.z < circle * circle;
    }

    // Penguins get a place of their own , at the top where they started.
    static BirdRespawn Own( Birdscape s , LivingBird b )
    {
        var go = new GameObject( b.bird.kind.name + "s come back here" );
        go.SetActive( false );
        go.transform.SetParent( s.transform , true );
        go.transform.position = b.mind.home;
        BirdRespawn r = go.AddComponent<BirdRespawn>();
        r.bird     = b.bird;
        r.byItself = true;
        go.SetActive( true );
        return r;
    }

    void Keep( Birdscape s , LivingBird b )
    {
        scape    = s;
        b.keeper = this;
        here.Add( new One { b = b , flock = b.mind.flock , home = b.mind.pos , since = Time.time } );
    }

    private void OnEnable()
    {
        if ( !Application.isPlaying ) return;
        spots.Add( this );
        wait = ( spots.Count % 5 ) * .04f;                      // not all in the same frame
        if ( loop == null ) loop = new GameObject( "Birds that come back" ) { hideFlags = HideFlags.HideInHierarchy }.AddComponent<Loop>();
    }

    private void OnDisable() { spots.Remove( this ); }

    private void OnDestroy()
    {
        foreach ( One o in here ) if ( o.b != null ) o.b.keeper = null;
        foreach ( One o in away ) if ( o.b != null ) Destroy( o.b.gameObject );
    }

    bool Begin()
    {
        if ( scape == null ) scape = FindObjectOfType<Birdscape>();
        bool land = scape != null && scape.Land != null;
        if ( howMany > 0 && bird != null && !land ) {
            if ( !complained ) Debug.LogWarning( "[BirdRespawn] " + name + " needs a Birdscape in the scene for its birds: Bird Island > Birds > Put living birds in this scene." , this );
            complained = true;
            wait = 2f;
            return false;
        }
        begun = true;
        foreach ( GameObject g in alsoThese )
            if ( g != null ) here.Add( new One { thing = g , home = g.transform.position , turned = g.transform.rotation , since = Time.time } );
        if ( land ) {
            if ( howMany == 0 ) foreach ( LivingBird b in scape.all.ToArray() ) if ( ( b.keeper == null || b.keeper.byItself ) && scape.birds.Exists( l => l.bird == b.bird ) && Wants( b ) ) {
                if ( b.keeper != null ) b.keeper.here.RemoveAll( o => o.b == b );
                Keep( scape , b );
            }
            // its own aren't anywhere yet
            if ( bird != null ) for ( int i = 0; i < howMany; i++ ) {
                Vector3 p;
                for ( int t = 0; !Spot( bird.kind , transform.position , circle , out p ) && t < 40; t++ ) {}
                away.Add( new One { home = p } );
            }
        }
        return true;
    }

    // ── Gone ─────────────────────────────────────────────────────────────────────────────────────
    void Send( int i , Why why )
    {
        One o = here[i];
        here[i] = here[here.Count - 1];
        here.RemoveAt( here.Count - 1 );
        Vector3 at = o.b != null ? o.b.mind.pos : o.thing != null ? o.thing.transform.position : o.home;
        if ( o.b != null ) {
            // into the water while you watch: it goes under , it doesn't blink out
            bool under = why == Why.Finished && Seen( at , o.b.mind.kind.wingspan );
            scape.PutAway( o.b , under );
            if ( under ) loop.under.Add( o.b );
        } else if ( o.thing != null ) o.thing.SetActive( false );
        else return;                                            // somebody destroyed it
        o.ready = Time.time + waitAtLeast;
        o.seen  = 0f;
        o.now   = false;
        away.Add( o );
        onGone.Invoke( at );
    }

    // ── Back ─────────────────────────────────────────────────────────────────────────────────────

    // Somewhere it can stand , or fly , near here.
    bool Spot( BirdKind k , Vector3 round , float r , out Vector3 p )
    {
        float a = UnityEngine.Random.value * 6.2832f , d = Mathf.Sqrt( UnityEngine.Random.value ) * r;
        p = round + new Vector3( Mathf.Sin( a ) * d , 0f , Mathf.Cos( a ) * d );
        BirdLand land = scape.Land;
        bool  hop = k.flight == FlightStyle.Hop , sea = ( k.restsOn & RestOn.Water ) != 0 || ( k.eats & ( Food.DiveForFish | Food.DabbleWater ) ) != 0;
        float g   = land.Ground( p.x , p.z );
        p.y = Mathf.Max( g , land.water ) + ( hop ? 0f : UnityEngine.Random.Range( 5f , 12f ) );
        if ( sea ) return g < land.water;
        return g > land.water + 1f && ( !hop || Mathf.Abs( land.Ground( p.x + 1f , p.z ) - g ) + Mathf.Abs( land.Ground( p.x , p.z + 1f ) - g ) < 1.2f );
    }

    // Painted ground that's close to you but not on top of you.
    bool Painted( BirdKind k , Vector3 you , out Vector3 p )
    {
        p = you;
        if ( paint == null ) {
            island = PaintedBirds.It != null && PaintedBirds.It.island != null ? PaintedBirds.It.island : FindObjectOfType<IslandData>();
            ground = island != null && island.terrain != null ? island.terrain : scape.terrain;
            Texture2D map = PaintedBirds.Map( island , paintedOn , out int channel );
            bool any = map != null && map.isReadable;
            if ( !any && !complained ) { complained = true; Debug.LogWarning( "[BirdRespawn] " + name + ": nothing is painted there yet , so its birds can't come back." , this ); }
            paint = any ? PaintedBirds.Read( map , channel ) : new float[CrowdPaint.N * CrowdPaint.N];
        }
        for ( int i = 0; i < 12; i++ ) {
            if ( !Spot( k , you , whenYouAreWithin , out p ) || Flat( p - you ) < whenYouAreWithin * .4f ) continue;
            if ( CrowdPaint.At( paint , p.x , p.z , island != null ? island.transform.position : ground.transform.position , ground.terrainData.size ) > .1f + .6f * UnityEngine.Random.value ) return true;
        }
        return false;
    }

    static float Flat( Vector3 v ) => Mathf.Sqrt( v.x * v.x + v.z * v.z );

    // Tries to come back. Out of your sight if there's anywhere like that , and if you just keep looking it makes an entrance.
    bool Return( One o , Vector3 you )
    {
        bool     living = o.thing == null;
        BirdKind k      = o.b != null ? o.b.mind.kind : bird != null ? bird.kind : null;
        Vector3  home   = o.home;
        if ( living && ( k == null || scape == null || scape.Land == null ) ) return false;
        if ( living && comesBack == Where.InThisCircle && o.seen == 0f ) for ( int t = 0; !Spot( k , transform.position , circle , out home ) && t < 12; t++ ) {}
        if ( living && comesBack == Where.OnPaintedGround && !Painted( k , you , out home ) ) return false;
        if ( !o.now && comesBack != Where.WhereItLived ) o.home = home;
        if ( !living && comesBack == Where.InThisCircle ) home = transform.position + ( o.home - transform.position ) * Mathf.Min( 1f , circle / Mathf.Max( .1f , Flat( o.home - transform.position ) ) );

        float   size = living ? k.wingspan : 1f;
        Vector3 at   = home;
        bool    seen = Seen( at , size );
        for ( int i = 0; living && seen && i < 4; i++ ) {
            if ( Spot( k , home , Mathf.Max( 8f , circle * .6f ) , out Vector3 p ) && !Seen( p , size ) ) { at = p; seen = false; }
        }
        if ( seen && !o.now ) {
            o.seen += .2f;
            if ( o.seen < 4f ) return false;
        }

        if ( !living ) {
            o.thing.transform.SetPositionAndRotation( at , o.turned );
            Rigidbody rb = o.thing.GetComponent<Rigidbody>();
            if ( rb != null ) { rb.position = at; rb.rotation = o.turned; if ( !rb.isKinematic ) { rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero; } }
            o.thing.SetActive( true );
        } else {
            bool hop = k.flight == FlightStyle.Hop;
            if ( seen && !hop ) {
                // it flies in from behind where you're looking
                Vector3 off = Flat( home - you ) > 1f ? ( home - you ).normalized : Vector3.forward;
                at   = home + new Vector3( off.x , 0f , off.z ) * Mathf.Clamp( k.speed * 7f , 50f , 160f );
                at.y = scape.Land.Surface( at.x , at.z ) + 30f;
            }
            if ( o.flock == null || !scape.Land.flocks.Contains( o.flock ) ) o.flock = o.b != null && o.b.mind.flock == null ? null : FlockFor( k , home );
            if ( o.flock != null && o.flock.birds.Count == 0 ) { o.flock.middle = o.flock.lead = at; if ( comesBack != Where.WhereItLived ) o.flock.home = home; }

            BirdMind m = new BirdMind( k , scape.Land , at , (uint)UnityEngine.Random.Range( 1 , 1000000 ) );
            m.flock = o.flock;
            m.home  = comesBack == Where.WhereItLived && o.flock != null && hop ? o.flock.home : home;
            if ( hop ) {
                m.act     = Act.Hop;
                m.vel     = seen ? new Vector3( 0f , 5f , 0f ) : Vector3.zero;      // up out of the snow with a hop
                m.hopping = seen;
            } else if ( seen ) { m.facing = ( home - at ).normalized; m.vel = m.facing * k.speed; }
            o.b = scape.BringBack( o.b , bird , m , seen );
            o.b.keeper = this;
        }
        o.since = Time.time;
        o.now   = false;
        onBack.Invoke( at );
        return true;
    }

    // The flock it's in , for kinds that keep company. Its own birds share one , or come in twos.
    BirdFlock FlockFor( BirdKind k , Vector3 at )
    {
        if ( k.company != LivingBirds.Company.Murmuration && k.company != LivingBirds.Company.Line && k.company != LivingBirds.Company.Crowd && k.company != LivingBirds.Company.Pair ) return null;
        if ( ours == null || !scape.Land.flocks.Contains( ours ) || ( k.company == LivingBirds.Company.Pair && madeFlock >= 2 ) ) {
            ours = new BirdFlock( k , at , UnityEngine.Random.value );
            scape.Land.flocks.Add( ours );
            madeFlock = 0;
        }
        madeFlock++;
        return ours;
    }

    // ── Looking ──────────────────────────────────────────────────────────────────────────────────
    static Camera    cam;
    static Transform camAt;

    // Would you see something this big here? Not behind you , not a speck , not behind a hill.
    internal static bool Seen( Vector3 p , float size )
    {
        if ( cam == null ) return false;
        Vector3 v = cam.WorldToViewportPoint( p );
        if ( v.z < -size || v.x < -.08f || v.x > 1.08f || v.y < -.08f || v.y > 1.08f ) return false;
        Vector3 eye = camAt.position , d = p + new Vector3( 0f , size * .5f , 0f ) - eye;
        if ( size < d.magnitude * .003f ) return false;
        BirdLand land = loop != null && loop.scape != null ? loop.scape.Land : null;
        if ( land == null ) return true;
        for ( int i = 1; i < 24; i++ ) {
            Vector3 q = eye + d * ( i / 24f );
            if ( land.Ground( q.x , q.z ) > q.y + .3f ) return false;
        }
        return true;
    }

    // For a WingedHome with one of these on it: can the one you caught come back yet?
    internal bool Lets( Vector3 home , Vector3 you ) => ( home - you ).sqrMagnitude < whenYouAreWithin * whenYouAreWithin;

    // ── The one loop ─────────────────────────────────────────────────────────────────────────────
    int Look( Vector3 you , bool anyone , float dt , int most )
    {
        wait -= dt;
        if ( wait > 0f ) return 0;
        wait = .2f;                                             // five times a second is plenty
        if ( !begun && !Begin() ) return 0;
        if ( !anyone ) return 0;

        float far = Far;
        float sea = scape != null && scape.Land != null ? scape.Land.water : float.MinValue;
        for ( int i = here.Count - 1; i >= 0; i-- ) {
            One     o = here[i];
            if ( o.b == null && o.thing == null ) { here.RemoveAt( i ); continue; }          // gone for good
            Vector3 p = o.b != null ? o.b.mind.pos : o.thing.transform.position;
            float   d = ( p - you ).magnitude;
            if ( d > far && Time.time - o.since > 3f && ( d > far * 1.5f || !Seen( p , o.b != null ? o.b.mind.kind.wingspan : 1f ) ) ) { Send( i , Why.TooFar ); continue; }
            if ( !whenItReachesTheSea || p.y > sea + .5f ) continue;
            if ( o.b == null || ( o.b.mind.kind.flight == FlightStyle.Hop && scape.Land.Ground( p.x , p.z ) < sea - .15f ) ) Send( i , Why.Finished );
        }

        // Everybody who's away , a few hundred at a time. From far off that's one distance for all of them.
        if ( away.Count == 0 ) return 0;
        bool close = comesBack == Where.OnPaintedGround || ( transform.position - you ).magnitude < whenYouAreWithin + circle + 5f;
        int  back  = 0;
        for ( int n = Mathf.Min( away.Count , 300 ); n > 0 && back < most && away.Count > 0; n-- ) {
            nextAway = nextAway > 0 && nextAway <= away.Count ? nextAway - 1 : away.Count - 1;
            One o = away[nextAway];
            if ( !o.now ) {
                if ( !close || Time.time < o.ready ) continue;
                if ( comesBack == Where.WhereItLived && ( o.home - you ).sqrMagnitude > whenYouAreWithin * whenYouAreWithin ) continue;
            }
            if ( o.b != null && o.b.gameObject.activeSelf ) continue;       // still going under
            if ( !Return( o , you ) ) { if ( comesBack == Where.OnPaintedGround ) break; continue; }
            away[nextAway] = away[away.Count - 1];
            away.RemoveAt( away.Count - 1 );
            here.Add( o );
            back++;
        }
        return back;
    }

    class Loop : MonoBehaviour
    {
        internal readonly List<LivingBird> under = new List<LivingBird>();
        internal Birdscape scape;
        float askAgain;

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if ( dt <= 0f ) return;
            cam   = Camera.main;
            camAt = cam != null ? cam.transform : null;
            if ( scape == null && Time.unscaledTime > askAgain ) { scape = FindObjectOfType<Birdscape>(); askAgain = Time.unscaledTime + 1f; }

            Wren wren = God.instance != null ? God.wren : null;
            Transform t = wren != null ? wren.transform : scape != null && scape.standIn != null ? scape.standIn : camAt;
            Vector3 you = t != null ? t.position : Vector3.zero;

            int most = 8;                                       // coming back in one frame , over the whole island
            for ( int i = spots.Count - 1; i >= 0; i-- ) most -= spots[i].Look( you , t != null , dt , most );

            for ( int i = under.Count - 1; i >= 0; i-- )
                if ( under[i] == null || !under[i].GoUnder( dt ) ) under.RemoveAt( i );
        }
    }

    // ── Seeing ───────────────────────────────────────────────────────────────────────────────────
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color( 1f , .85f , .2f );
        Gizmos.DrawSphere( transform.position , .6f );
        Ring( circle );
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color( .3f , 1f , .4f );
        Ring( whenYouAreWithin );
        Gizmos.color = new Color( 1f , .3f , .25f );
        if ( whenFurtherThan > 0f ) Ring( Far );
        if ( !Application.isPlaying ) return;
        Gizmos.color = new Color( 1f , .85f , .2f );
        foreach ( One o in here ) if ( o.b != null ) Gizmos.DrawLine( o.b.mind.pos , o.home );
        foreach ( One o in away ) Gizmos.DrawWireSphere( o.home , .5f );
    }

    void Ring( float r )
    {
        Vector3 was = transform.position + new Vector3( 0f , 0f , r );
        for ( int i = 1; i <= 64; i++ ) {
            float   a = i / 64f * 6.2832f;
            Vector3 p = transform.position + new Vector3( Mathf.Sin( a ) * r , 0f , Mathf.Cos( a ) * r );
            Gizmos.DrawLine( was , p );
            was = p;
        }
    }
}
}
