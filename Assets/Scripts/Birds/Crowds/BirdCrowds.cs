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
public class BirdCrowds : MonoBehaviour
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

    private void OnDestroy()
    {
        foreach ( CrowdFlock f in flocks ) f.living?.End( null );
        rays.Done();
        drawer?.Destroy();
        if ( it == this ) it = null;
    }

    // ── making the flocks ────────────────────────────────────────────────────────────────────────
    int Routes() { int v = BirdRoute.All.Count * 1000; foreach ( BirdRoute r in BirdRoute.All ) v += r.version; return v; }

    IEnumerator Make( bool paintToo )
    {
        busy = true;
        PaintedBirds p = PaintedBirds.It;
        Terrain t = null; IslandData i = null;
        if ( p != null ) p.Where( out t , out i ); else t = Terrain.activeTerrain;

        if ( land == null || t != madeFor ) {
            yield return ReadLand( t );
            paintToo = true;
        }
        for ( int k = flocks.Count - 1; k >= 0; k-- ) if ( paintToo || flocks[k].path != null ) { Release( flocks[k] ); flocks.RemoveAt( k ); }

        if ( paintToo && p != null && t != null ) {
            Vector3 size = t.terrainData.size , from = i != null ? i.transform.position : t.transform.position;
            uint n = 0;
            foreach ( PaintedBirds.Row r in p.birds.ToArray() ) {
                flocks.AddRange( p.Flocks( r , ++n , land , water , from , size ) );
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
                StartCoroutine( Make( paintToo ) );
            }
        }
        FindYou( dt );
        if ( land == null ) return;

        rays.Finish();
        int   mostNear = p != null ? p.mostNear : 400;
        float farthest = p != null ? p.farthest : 4000f;
        Camera cam = Camera.main;
        Vector3 eye = cam != null ? cam.transform.position : you.pos;

        // how far you are from each. Cheap: nothing is worked out for a flock that's out of reach and out of sight
        tick++;
        close.Clear();
        foreach ( CrowdFlock f in flocks ) {
            f.clock += dt * ( f.near != null ? f.near.pace : f.living != null ? .5f : 1f );
            bool real = f.near != null || f.living != null;
            if ( !real ) f.Roughly();
            f.away = you.here ? ( f.middle - you.pos ).magnitude - f.radius : 9999f;
            if ( real || f.away < Notice( f ) ) close.Add( f );
            else if ( f.count < f.born ) Regrow( f , dt , p );
        }
        close.Sort( ByAway );
        if ( tick % 30 == 0 ) flocks.Sort( ByAway );        // so that if there are too many to draw , it's the furthest that go

        realNow = livingNow = 0;
        int mostLiving = p != null ? p.mostWithWants : 0;
        foreach ( CrowdFlock f in close ) if ( f.living != null ) { livingNow += f.count; realNow += f.count; }
        bool canBite = Time.time - lastBite > .45f;        // one at a time , so flying through a flock isn't forty birds at once
        foreach ( CrowdFlock f in close ) {
            float notice = Notice( f );
            if ( f.living != null ) {
                // back when you've left the place it belongs , wherever its birds have got to: some will follow you for miles
                f.Work( land , roof );
                float gone = ( f.middle - you.pos ).magnitude - f.radius;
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
                f.away = ( f.middle - you.pos ).magnitude - f.radius;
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
            f.near.Step( f , you , land , dt , canBite , Eat );
            if ( Time.time == lastBite ) canBite = false;
        }
        rays.Ask( close , you , Mask() );

        if ( drawer == null || !drawer.Works || cam == null ) return;
        int left = p != null ? p.mostDrawn : 60000;
        drawer.Begin( cam );
        foreach ( CrowdFlock f in flocks ) {
            BirdSpeciesSO body = Body( f );
            if ( body == null || f.living != null ) continue;      // Birdscape draws the living ones
            if ( f.near != null ) { drawer.Near( body , f.near.drawn , f.count ); continue; }
            if ( left <= 0 ) continue;
            float d = ( f.middle - eye ).magnitude - f.radius;
            if ( d > farthest || !drawer.Sees( f.middle , f.radius ) ) continue;
            // far off , a flock's way is worked out every few frames. Its wings and its shape still move every frame
            int every = d < 400f ? 1 : d < 900f ? 2 : d < 1800f ? 4 : 8;
            if ( tick - f.worked >= every || tick % every == (int)( f.seed * 64f ) % every ) { f.Work( land , roof ); f.worked = tick; }
            else f.frame.time = f.clock;
            if ( !drawer.Sees( f.seenAt , f.seenSize ) ) continue;
            int before = drawer.Drawn;
            drawer.Far( body , f , left );
            left -= drawer.Drawn - before;
        }
        drawer.End();
    }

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
        if ( b.crystals > 0 )  God.wren.shards.CollectShards( b.crystals , b.crystalType , at );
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
