using System.Collections;
using System.Collections.Generic;
using Crest;
using UnityEngine;
using WrenUtils;

namespace LivingBirds
{
// Runs every flock: the painted ones ( PaintedBirds ) and the ones on curves ( BirdRoute ). Makes itself when it's needed.
//
// far     a formula of the time. Costs the CPU one flock , whatever its size. The graphics card places the birds.
// near    before you're close enough to scare them , the whole flock moves here , bird for bird where it was.
//         They see you , scatter , close up again , and you can eat them. Then back to far.
// living  a few of the closest get a whole mind ( Birdscape ): hungry , tired , curious , landing in trees.
[DefaultExecutionOrder( 50 )]       // after Birdscape
public partial class BirdCrowds : MonoBehaviour
{
    static BirdCrowds it;
    static bool quitting;

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    static void Forget() { it = null; quitting = false; }

    public static void Wake()
    {
        if ( it != null || quitting || !Application.isPlaying ) return;
        it = new GameObject( "Bird crowds" ).AddComponent<BirdCrowds>();
    }
    private void OnApplicationQuit() => quitting = true;

    readonly List<CrowdFlock> flocks = new List<CrowdFlock>();
    readonly Stack<CrowdNear> spare  = new Stack<CrowdNear>();
    readonly List<CrowdFlock> close  = new List<CrowdFlock>();     // near enough to matter , nearest first
    int tick;
    CrowdLand   land;
    CrowdRoof   roof;
    CrowdDrawer drawer;
    Terrain     madeFor , ground;
    float       water;
    int         paintVersion = -1 , routeVersion = -1;
    bool        busy;

    CrowdYou  you;
    Vector3   youWere;
    Birdscape scape;
    float     lookFor = -1f;
    float     lastBite = -9f;
    int       realNow , livingNow;

    // Everything there is , for whoever wants to count.
    public static IReadOnlyList<CrowdFlock> Flocks => it != null ? it.flocks : (IReadOnlyList<CrowdFlock>)System.Array.Empty<CrowdFlock>();
    public static int Total { get { int n = 0; foreach ( CrowdFlock f in Flocks ) n += f.count; return n; } }
    public static int Real   => it != null ? it.realNow : 0;
    public static int Living => it != null ? it.livingNow : 0;
    public static int Drawn  => it != null && it.drawer != null ? it.drawer.Drawn : 0;

    static string Name( LivingBirdSO b ) => b != null ? b.kind.name : null;
    static bool Paused( CrowdFlock f ) => BirdManager.Pausing && BirdManager.Paused( KindOf( f ) , null );
    public static string KindOf( CrowdFlock f ) => Name( Bird( f ) );
    public static bool Has( CrowdFlock f ) => it != null && it.flocks.Contains( f );

    // Bird n of a flock that isn't living , where it was drawn or would be.
    public static bool Bird( CrowdFlock f , int n , out CrowdBird b )
    {
        b = new CrowdBird();
        if ( it == null || it.land == null || n < 0 || n >= f.count ) return false;
        if ( f.near != null && !f.near.fresh ) { b = f.near.drawn[n]; return true; }
        f.Work( it.land , it.roof );
        b = CrowdMath.Bird( f.frame , n , it.land , out _ );
        return true;
    }

    // ── Some to look at ──────────────────────────────────────────────────────────────────────────
    // For the bird manager's window: this many of one kind , round here , wherever the paint is. Gone when you stop playing.
    struct Guest { public PaintedBirds.Row row; public Vector3 at; public int number; }
    readonly List<Guest> guests = new List<Guest>() , coming = new List<Guest>();
    static int guestsSoFar;

    public static bool IsGuest( PaintedBirds.Row r ) => it != null && r != null && it.guests.Exists( g => g.row == r );
    public static bool AnyGuests => it != null && it.guests.Count > 0;

    public static void PutOut( LivingBirdSO bird , int howMany , Vector3 at )
    {
        Wake();
        if ( it == null || bird == null || howMany <= 0 ) return;
        it.coming.Add( new Guest { row = new PaintedBirds.Row { bird = bird , howMany = howMany , paintedOn = PaintedOn.Everywhere } , at = at , number = ++guestsSoFar } );
    }

    public static void TakeBack()
    {
        if ( it == null ) return;
        it.coming.Clear();
        for ( int k = it.flocks.Count - 1; k >= 0; k-- ) if ( IsGuest( it.flocks[k].owner as PaintedBirds.Row ) ) { it.Release( it.flocks[k] ); it.flocks.RemoveAt( k ); }
        it.guests.Clear();
    }

    // As if you'd painted a round patch there , big enough for them.
    void Seat( Guest g )
    {
        const int N = CrowdPaint.N;
        Vector3 size = new Vector3( land.cellX * ( land.n - 1 ) , 0f , land.cellZ * ( land.n - 1 ) );
        BirdKind k = g.row.bird.kind;
        float round = Mathf.Clamp( Mathf.Sqrt( g.row.howMany ) * ( 1.5f + k.wingspan ) , 12f , size.x * .5f );
        var paint = new float[N * N];
        int ci = Mathf.Clamp( Mathf.FloorToInt( ( g.at.x - land.origin.x ) / size.x * N ) , 0 , N - 1 ) , cj = Mathf.Clamp( Mathf.FloorToInt( ( g.at.z - land.origin.z ) / size.z * N ) , 0 , N - 1 );
        int ri = Mathf.CeilToInt( round / size.x * N ) , rj = Mathf.CeilToInt( round / size.z * N );
        for ( int j = Mathf.Max( 0 , cj - rj ); j <= Mathf.Min( N - 1 , cj + rj ); j++ ) for ( int i = Mathf.Max( 0 , ci - ri ); i <= Mathf.Min( N - 1 , ci + ri ); i++ ) {
            float x = land.origin.x + ( i + .5f ) / N * size.x - g.at.x , z = land.origin.z + ( j + .5f ) / N * size.z - g.at.z;
            if ( x * x + z * z < round * round ) paint[j * N + i] = 1f;
        }
        paint[cj * N + ci] = 1f;
        guests.Add( g );
        foreach ( CrowdFlock f in CrowdPaint.Flocks( paint , k , CrowdWays.Of( k , g.row.bird.body , 0 ) , g.row.howMany , (uint)g.number * 7919u + 5u , land , water , land.origin , size ) ) {
            f.owner = g.row;
            flocks.Add( f );
        }
    }

    // ── Painted areas that switch on and off ( BirdManager ) ─────────────────────────────────────
    readonly HashSet<PaintedBirds.Row> here = new HashSet<PaintedBirds.Row>();      // whose flocks have been made

    static bool Allowed( PaintedBirds p , PaintedBirds.Row r ) => BirdManager.Allows( r.paintedOn , p.gameObject.scene );

    // One kind a frame , and only those: nobody else on the island is disturbed.
    void Areas( PaintedBirds p )
    {
        for ( int i = 0; i < p.birds.Count; i++ ) {
            PaintedBirds.Row r = p.birds[i];
            bool on = Allowed( p , r );
            if ( on == here.Contains( r ) ) continue;
            if ( on ) {
                here.Add( r );
                p.Where( out Terrain t , out IslandData island );
                // whoever was on the way out turns round and is made again
                for ( int k = flocks.Count - 1; k >= 0; k-- ) if ( flocks[k].owner == r ) { Release( flocks[k] ); flocks.RemoveAt( k ); }
                List<CrowdFlock> come = p.Flocks( r , (uint)i + 1u , land , water , island != null ? island.transform.position : t.transform.position , t.terrainData.size );
                if ( come.Count == 0 && r.bird != null ) Debug.LogWarning( "[Birds] \"" + PaintedBirds.PaintName( r.paintedOn ) + "\" is on , but no " + r.bird.kind.name + " came: nothing is painted there , or How Many is 0." , p );
                foreach ( CrowdFlock f in come ) f.Arrive( OutThere( f ) , f.Seed01( 3 ) * 4f );
                flocks.AddRange( come );
            } else {
                here.Remove( r );
                foreach ( CrowdFlock f in flocks ) if ( f.owner == r && f.leavesAt > 1e8f ) {
                    if ( f.living != null ) { f.near = spare.Count > 0 ? spare.Pop() : new CrowdNear(); f.living.End( f.near ); f.living = null; }
                    Release( f );
                    f.Leave( OutThere( f ) );
                }
            }
            return;
        }
    }

    // Over the far side of where they live , seen from you , so they come into view instead of over your shoulder.
    Vector3 OutThere( CrowdFlock f )
    {
        Vector3 d = f.home - you.pos; d.y = 0f;
        float   a = ( f.Seed01( 1 ) - .5f ) * 1.6f + ( you.here && d.sqrMagnitude > 1f ? Mathf.Atan2( d.x , d.z ) : f.Seed01( 2 ) * 6.2831853f );
        float   r = Mathf.Clamp( f.ways.speed * 9f , 70f , 260f );
        return new Vector3( Mathf.Sin( a ) * r , 25f + r * .15f , Mathf.Cos( a ) * r );
    }

    // How far you are from a flock. A bird you're following with the bird manager wakes its flock too , and isn't scared by it.
    float Away( CrowdFlock f )
    {
        float d = you.here ? ( f.middle - you.pos ).magnitude : 1e9f;
        if ( BirdWatch.Wakes( out Vector3 at ) ) d = Mathf.Min( d , ( f.middle - at ).magnitude );
        return d < 1e8f ? d - f.radius : 9999f;
    }

    private void OnDestroy()
    {
        foreach ( CrowdFlock f in flocks ) f.living?.End( null );
        rays.Done();
        drawer?.Destroy();
        if ( it == this ) it = null;
    }

    // ── making the flocks ────────────────────────────────────────────────────────────────────────
    int Routes() { int v = BirdRoute.All.Count * 1000; foreach ( BirdRoute r in BirdRoute.All ) v += r.version; return v; }

    IEnumerator Make( bool paintToo , PaintedBirds p )
    {
        busy = true;
        Terrain t = null; IslandData i = null;
        if ( p != null ) p.Where( out t , out i ); else t = Terrain.activeTerrain;

        if ( land == null || t != madeFor ) {
            yield return ReadLand( t );
            paintToo = true;
        }
        if ( paintToo ) { guests.Clear(); here.Clear(); }
        for ( int k = flocks.Count - 1; k >= 0; k-- ) if ( paintToo || flocks[k].path != null ) { Release( flocks[k] ); flocks.RemoveAt( k ); }

        if ( paintToo && p != null && t != null ) {
            Vector3 size = t.terrainData.size , from = i != null ? i.transform.position : t.transform.position;
            uint n = 0;
            foreach ( PaintedBirds.Row r in p.birds.ToArray() ) {
                n++;
                if ( !Allowed( p , r ) ) continue;          // in an area that's off
                here.Add( r );
                flocks.AddRange( p.Flocks( r , n , land , water , from , size ) );
                yield return null;          // one kind a frame , so an island doesn't stop to fill up with birds
            }
        }
        foreach ( BirdRoute r in BirdRoute.All ) flocks.AddRange( r.Flocks() );
        busy = false;
    }

    // A copy of the island's heights with the sea on top , a few rows a frame.
    IEnumerator ReadLand( Terrain t )
    {
        madeFor = t;
        water   = OceanRenderer.Instance != null ? OceanRenderer.Instance.SeaLevel : scape != null ? scape.water : 0f;
        CrowdLand l;
        if ( t == null ) l = new CrowdLand { height = new[] { water , water , water , water } , n = 2 , origin = new Vector3( -5000f , 0f , -5000f ) , cellX = 10000f , cellZ = 10000f };
        else {
            TerrainData td = t.terrainData;
            int full = td.heightmapResolution , step = 1;
            while ( ( full - 1 ) / step > 1024 ) step *= 2;
            int n = ( full - 1 ) / step + 1;
            l = new CrowdLand { height = new float[n * n] , n = n , origin = t.transform.position , cellX = td.size.x / ( n - 1 ) , cellZ = td.size.z / ( n - 1 ) };
            const int ROWS = 64;
            for ( int j = 0; j < n; j += ROWS ) {
                int rows = Mathf.Min( ROWS , n - j );
                float[,] h = td.GetHeights( 0 , j * step , full , ( rows - 1 ) * step + 1 );
                for ( int b = 0; b < rows; b++ ) for ( int a = 0; a < n; a++ ) l.height[( j + b ) * n + a] = Mathf.Max( water , l.origin.y + h[b * step , a * step] * td.size.y );
                yield return null;
            }
        }
        land = l;
        roof = new CrowdRoof( l );
        drawer?.Destroy();
        drawer = new CrowdDrawer( l );
    }

    // ── every frame ──────────────────────────────────────────────────────────────────────────────
    private void Update()
    {
        float dt = Mathf.Min( Time.deltaTime , .1f );
        if ( dt <= 0f ) return;
        PaintedBirds p = PaintedBirds.It;

        if ( Time.unscaledTime > lookFor ) {
            lookFor = Time.unscaledTime + 1f;
            if ( scape == null ) scape = FindObjectOfType<Birdscape>();
            if ( p != null ) p.Where( out ground , out _ ); else ground = Terrain.activeTerrain;
        }
        if ( !busy ) {
            Terrain t = ground;
            int pv = p != null ? p.version : 0 , rv = Routes();
            if ( pv != paintVersion || rv != routeVersion || t != madeFor || land == null ) {
                bool paintToo = pv != paintVersion || t != madeFor;
                paintVersion = pv; routeVersion = rv;
                StartCoroutine( Make( paintToo , p ) );
            }
        }
        FindYou( dt );
        if ( land == null ) return;
        if ( !busy ) {
            if ( p != null && p.version == paintVersion && ground != null && ground == madeFor ) Areas( p );
            if ( coming.Count > 0 ) { Seat( coming[0] ); coming.RemoveAt( 0 ); }
        }

        rays.Finish();
        int   mostNear = p != null ? p.mostNear : 400;
        float farthest = p != null ? p.farthest : 4000f;
        Camera cam = Camera.main;
        Vector3 eye = cam != null ? cam.transform.position : you.pos;

        // how far you are from each. Cheap: nothing is worked out for a flock that's out of reach and out of sight
        tick++;
        close.Clear();
        for ( int i = flocks.Count - 1; i >= 0; i-- ) if ( flocks[i].Gone ) flocks.RemoveAt( i );
        foreach ( CrowdFlock f in flocks ) {
            if ( !Paused( f ) ) f.clock += dt * ( f.near != null ? f.near.pace : f.living != null ? .5f : 1f );
            bool real = f.near != null || f.living != null;
            if ( !real ) f.Roughly();
            f.away = Away( f );
            if ( real || ( f.away < Notice( f ) && !f.Hidden ) ) close.Add( f );
            else if ( f.count < f.born ) Regrow( f , dt , p );
        }
        close.Sort( ByAway );
        if ( tick % 30 == 0 ) flocks.Sort( ByAway );        // so that if there are too many to draw , it's the furthest that go

        realNow = livingNow = 0;
        int mostLiving = p != null ? p.mostWithWants : guests.Count > 0 ? 80 : 0;
        foreach ( CrowdFlock f in close ) if ( f.living != null ) { livingNow += f.count; realNow += f.count; }
        bool canBite = Time.time - lastBite > .45f;        // one at a time , so flying through a flock isn't forty birds at once
        foreach ( CrowdFlock f in close ) {
            float notice = Notice( f );
            if ( f.living != null ) {
                // back when you've left the place it belongs , wherever its birds have got to: some will follow you for miles
                f.Work( land , roof );
                float gone = Away( f );
                bool  calm = f.living.Look();
                f.living.age += dt;
                if ( f.living.age > 4f && ( calm ? gone > notice * 1.3f : gone > notice * 2f ) || f.count == 0 ) {
                    f.near = spare.Count > 0 ? spare.Pop() : new CrowdNear();
                    f.living.End( f.near );
                    f.living = null;
                }
                continue;
            }
            if ( f.near == null ) {
                if ( f.away > notice || f.count == 0 ) { Regrow( f , dt , p ); continue; }
                f.Work( land , roof );                      // now properly
                f.away = Away( f );
                if ( f.away > notice || realNow + f.count > mostNear ) continue;
                f.near = spare.Count > 0 ? spare.Pop() : new CrowdNear();
                f.near.Begin( f );
            } else {
                f.Work( land , roof );
                // back to far once everybody's in place and you've gone , or a closer flock needs the room
                bool room = realNow + f.count <= mostNear;
                if ( f.near.loose == 0 && ( f.away > notice * 1.25f || !room ) ) { Release( f ); continue; }
            }
            // the closest of these can be properly alive
            if ( f.away < notice * .8f && livingNow + f.count <= mostLiving && f.owner is PaintedBirds.Row r && r.wantsThings && CrowdLiving.Can( f , scape ) ) {
                f.living = new CrowdLiving();
                f.living.Begin( f , r.bird , scape , () => f.regrow = Mathf.Max( f.regrow , p.newBirdAfter ) );
                spare.Push( f.near ); f.near = null;
                livingNow += f.count; realNow += f.count;
                continue;
            }
            realNow += f.count;
            if ( !Paused( f ) || f.near.fresh ) f.near.Step( f , you , land , dt , canBite , Eat );
            if ( Time.time == lastBite ) canBite = false;
        }
        rays.Ask( close , you , Mask() );

        if ( drawer == null || !drawer.Works || cam == null ) return;
        int left = p != null ? p.mostDrawn : 60000;
        drawer.Begin( cam );
        bool filtering = BirdManager.Filtering , gems = Crystal( p );
        foreach ( CrowdFlock f in flocks ) {
            BirdSpeciesSO body = Body( f );
            if ( body == null ) continue;
            CrystalBirds.CrystalBirdSO gem = gems ? CrystalBirds.CrystalBirdsInstead.For( Bird( f ) ) : null;
            if ( f.living != null ) { f.living.Wear( gem != null ); if ( gem == null ) continue; }      // Birdscape draws the living ones , unless they are crystal
            if ( filtering && !BirdManager.Shows( KindOf( f ) , null ) ) continue;
            if ( f.living != null ) { drawer.Near( body , gem , f.living.Drawn( out int many ) , many ); continue; }
            if ( f.near != null ) { drawer.Near( body , gem , f.near.drawn , f.count ); continue; }
            if ( left <= 0 ) continue;
            float d = ( f.middle - eye ).magnitude - f.radius;
            if ( d > farthest || !drawer.Sees( f.middle , f.radius ) ) continue;
            // far off , a flock's way is worked out every few frames. Its wings and its shape still move every frame
            int every = d < 400f ? 1 : d < 900f ? 2 : d < 1800f ? 4 : 8;
            if ( tick - f.worked >= every || tick % every == (int)( f.seed * 64f ) % every ) { f.Work( land , roof ); f.worked = tick; }
            else f.frame.time = f.clock;
            if ( !drawer.Sees( f.seenAt , f.seenSize ) ) continue;
            int before = drawer.Drawn;
            drawer.Far( body , gem , f , left );
            left -= drawer.Drawn - before;
        }
        drawer.End();
    }

    // Crystal birds , or the older ones. Where there's a Birdscape it says , so B switches these too
    bool Crystal( PaintedBirds p ) => ( scape != null && scape.isActiveAndEnabled ? scape.who : p != null ? p.who : Birdscape.Who.TheNewCrystalBirds ) == Birdscape.Who.TheNewCrystalBirds;

    // You're noticed well before they'd mind you
    static float Notice( CrowdFlock f ) => f.mind.nerve * 1.6f + 45f;

    static readonly System.Comparison<CrowdFlock> ByAway = ( a , b ) => a.away.CompareTo( b.away );

    static LivingBirdSO Bird( CrowdFlock f ) => f.owner is PaintedBirds.Row r ? r.bird : f.owner is BirdRoute q ? q.bird : null;
    static BirdSpeciesSO Body( CrowdFlock f ) { LivingBirdSO b = Bird( f ); return b != null ? b.body : null; }

    int Mask() => scape != null ? scape.solid : (LayerMask)~0;

    void Release( CrowdFlock f )
    {
        if ( f.living != null && f.near == null ) { f.living.End( null ); f.living = null; }
        if ( f.near == null ) return;
        spare.Push( f.near );
        f.near = null;
    }

    // Eaten ones come back one by one , and never where you could see it happen.
    // Everybody you've eaten is back , now. Flocks that are close to you get theirs when you've gone , so nobody pops in.
    public static void BringBack()
    {
        foreach ( CrowdFlock f in Flocks ) {
            if ( f.near == null && f.living == null ) f.count = f.born;
            else f.regrow = 0f;
        }
    }

    void Regrow( CrowdFlock f , float dt , PaintedBirds p )
    {
        if ( f.count >= f.born ) return;
        f.regrow -= dt;
        if ( f.regrow > 0f || f.away < 250f ) return;
        f.count++;
        f.regrow = p != null ? p.newBirdAfter : 90f;
    }

    void FindYou( float dt )
    {
        Wren wren = God.instance != null ? God.wren : null;
        you.here = true;
        if ( wren != null && wren.physics != null && wren.physics.rb != null ) { you.pos = wren.transform.position; you.vel = wren.physics.rb.velocity; }
        else if ( scape != null && scape.standIn != null ) {
            you.pos = scape.standIn.position;
            you.vel = Vector3.Lerp( you.vel , ( scape.standIn.position - youWere ) / dt , 1f - Mathf.Exp( -dt * 12f ) );
            youWere = scape.standIn.position;
        } else you.here = false;
        if ( you.here ) you.pos.y -= Wave( you.pos );
    }

    // The flocks think the sea is flat , and are lifted onto the waves when they're drawn ( BirdCrowdSea.compute ). So low over
    // the sea you're put down by as much as they're lifted , or you'd miss a bird that's right in front of you.
    readonly SampleHeightHelper sample = new SampleHeightHelper();
    float Wave( Vector3 at )
    {
        float up = at.y - water;
        if ( OceanRenderer.Instance == null || land == null || up > 24f || land.At( at.x , at.z ) > water + .05f ) return 0f;
        sample.Init( at , 1f );
        if ( !sample.Sample( out float h ) ) return 0f;
        h -= OceanRenderer.Instance.SeaLevel;
        return h * CrowdMath.Smooth( ( 12f - ( up - h ) ) / 10f );
    }

    // The same as catching any other living bird ( Birdscape.Meet ): the sound , the sparkle , food and crystals.
    void Eat( CrowdFlock f , Vector3 at )
    {
        lastBite = Time.time;
        f.regrow = Mathf.Max( f.regrow , PaintedBirds.It != null ? PaintedBirds.It.newBirdAfter : 90f );
        LivingBirdSO b = Bird( f );
        if ( God.instance == null || b == null ) return;
        if ( God.particleSystems != null ) {
            ParticleSystem ps = God.particleSystems.Get( GodParticleType.Eat );
            if ( ps != null ) { ps.transform.position = at; ps.Play(); }
        }
        if ( God.audio != null ) God.audio.Play( God.sounds.eatClip );
        if ( God.wren == null ) return;
        if ( b.fullness > 0f ) God.wren.stats.FullnessAdd( b.fullness );
        CrystalBirds.CrystalBurst.Like( b , at , Vector3.forward , f.mind.wingspan , you.vel , b.crystals , b.crystalType );
    }

    private void OnGUI()
    {
        PaintedBirds p = PaintedBirds.It;
        if ( p == null || !p.showCount || Event.current.type != EventType.Repaint ) return;
        GUI.Label( new Rect( 14f , 10f , 600f , 24f ) , Total.ToString( "N0" ) + " birds , " + flocks.Count.ToString( "N0" ) + " flocks.  Drawn " + Drawn.ToString( "N0" ) + " , real " + realNow + " , living " + livingNow );
    }

    readonly CrowdRays rays = new CrowdRays();
}
}
