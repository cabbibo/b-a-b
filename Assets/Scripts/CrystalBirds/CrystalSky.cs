using System.Collections.Generic;
using System.Threading.Tasks;
using LivingBirds;
using UnityEngine;
using WrenUtils;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// Crystal birds that live up in the air: cross the sky in a V ( CrystalSkein ) , follow a curve with a crowd round them ( CrystalGiant ) , go from
// one updraft to the next ( CrystalThermal ) , come and go at their nests ( CrystalNests ). They don't have the garden's birds' mind or its home. Whoever
// flies them says where each of them is , sixty times a second , and its body does the rest ( CrystalBird.Lent ).
//
// You can catch them like any other , unless it says not. They fly in the Scene view too ( CrystalBirdGarden.WhileYouEdit ).
[ExecuteAlways]
public abstract class CrystalSky : MonoBehaviour
{
    protected class One
    {
        public CrystalBirdSO q; public CrystalBird b;
        public Vector3 pos , vel , fwd = Vector3.forward , up = Vector3.up; public float size = 1f , phase , beat = 1f , shut , rests , look;       // size: how big its little world is , like the garden's. rests: it sits. look: -1 to 1 , left to right
        public float there = 1f;                    // 0 to 1: it comes and goes by growing
        public bool  food = true;                   // you can catch it
        public float away , back , luck , shown = 1f;       // away: seconds until there is a new one. back: how far that has grown
        internal float drawn; internal bool close , fresh = true;
        public float Wide { get { return (float)q.halfWide * 2f * size; } }
    }
    protected readonly List<One> all = new List<One>(); protected double clock;

    [Header( "Seeing" )]
    [Tooltip( "Further than this nobody flies here , in meters." )]
    public float far = 1400f;
    [Header( "When you catch one" )]
    [Tooltip( "How close counts , in meters. Big ones are easier by themselves." )]
    public float within = 1.6f;
    [Tooltip( "Seconds until there is a new one in its place." )]
    public float backAfter = 25f;

    CrystalFlock nowhere; CrystalBirdDraw draw; double late; float caught = -9f; int made; bool live;

    // who there is , and where everybody is a sixtieth of a second later
    protected abstract void Make();
    protected abstract void Fly( float dt );
    protected virtual int  Says() { return 0; }                             // another number: make them again
    protected virtual void Also( CrystalBirdDraw d , float dt ) { }         // whatever else there is to draw
    internal virtual void Else( Camera only ) { }                           // and what isn't crystal
    protected virtual Vector3 Middle { get { return transform.position; } }

    protected One Add( CrystalBirdSO q , float size , bool food = true )
    {
        if ( nowhere == null ) nowhere = new CrystalFlock( 1 );
        One o = new One { q = q , size = size , food = food , luck = Mathf.Repeat( ( all.Count + 1 ) * .618034f , 1f ) }; o.b = CrystalBird.Lent( q , nowhere , 1 + all.Count * 7 ); all.Add( o ); return o;
    }

    protected virtual void OnEnable()
    {
        flying.Remove( this ); flying.Add( this ); draw = new CrystalBirdDraw(); live = Application.IsPlaying( gameObject ); made = int.MinValue; all.Clear();
#if UNITY_EDITOR
        CrystalBirdGarden.skies.Remove( this ); CrystalBirdGarden.skies.Add( this );
#endif
    }
    protected virtual void OnDisable()
    {
        flying.Remove( this );
#if UNITY_EDITOR
        CrystalBirdGarden.skies.Remove( this );
#endif
        if ( draw != null ) draw.Dispose(); draw = null; all.Clear();
    }

    void Update()     { if ( !Application.IsPlaying( gameObject ) ) return; CrystalTargets.Wake(); Passes( Time.deltaTime , Camera.main ); }
    protected virtual void LateUpdate() { if ( !Application.IsPlaying( gameObject ) ) return; Shows( Camera.main , null , Time.deltaTime ); }

    internal bool Passes( float dt , Camera cam )
    {
        // the scene isn't loaded again when you press play or stop
        if ( live != Application.isPlaying ) { live = Application.isPlaying; made = int.MinValue; caught = -9f; }
        Vector3 eye = cam != null ? cam.transform.position : Middle;
        if ( ( eye - Middle ).magnitude > far + Reach ) { late = 0; return false; }
        int says = Says(); if ( says != made ) { made = says; all.Clear(); clock = 0; Make(); }
        // they fly as one , so if one of them is paused they all are
        bool hold = BirdManager.Pausing && all.Exists( o => BirdManager.Paused( o.q.name , o ) );
        if ( !hold ) late += Mathf.Min( dt , .1f );
        int n = System.Math.Min( 5 , (int)( late / H ) ); late = n == 5 ? 0 : late - n * H;
        foreach ( One o in all ) CrystalKind.Of( o.q );         // made again here if you changed it , not on all the threads at once
        for ( int i = 0; i < n; i++ ) {
            clock += H; Fly( (float)H );
            if ( all.Count < 6 ) foreach ( One o in all ) Step( o ); else Parallel.ForEach( all , Step );
        }
        foreach ( One o in all ) {
            if ( o.away > 0f && ( o.away -= dt ) <= 0f ) { o.away = 0f; o.back = .001f; }
            else if ( o.away <= 0f && o.back > 0f && ( o.back += dt * .5f ) >= 1f ) o.back = 0f;
            float d = ( o.pos - eye ).magnitude , w = d / Mathf.Max( .05f , o.Wide ) , to = w < 4f ? 4f : w < 8f ? 3f : w < 18f ? 2f : 1f; o.shown = Mathf.MoveTowards( o.shown , to , dt * 1.7f ); o.close = d < 60f + o.Wide * 2f;
        }
        Vector3 you , go; if ( live && You( out you , out go ) ) Catch( you , go );
        return true;
    }
    protected virtual float Reach { get { return 0f; } }

    static void Step( One o )
    {
        double s = 1.0 / o.size; V3 z = Nrm( new V3( o.fwd ) ) , y = Square( new V3( o.up ) , z );
        var a = new CrystalBird.Pose { turned = new M3( Cross( y , z ) , y , z ) , phase = o.phase , beat = o.beat , shutL = o.shut , shutR = o.shut , rests = o.rests , look = o.look }; a.at = new V3( o.pos.x * s , o.pos.y * s + HIGH , o.pos.z * s );
        // the first time , or after it was put somewhere else , all of it has to get there before anybody sees it
        int n = 1; if ( o.fresh ) { o.fresh = false; o.b = CrystalBird.Lent( o.q , o.b.S , 1 + (int)( o.luck * 9999 ) ); n = 20; }
        for ( int i = 0; i < n; i++ ) o.b.Follows( a );
    }
    const double HIGH = 1000;       // up there is no ground to feel for
    // it is somewhere else from one moment to the next
    protected static void Jump( One o ) { o.fresh = true; }

    // its little world is the real one , only smaller and a thousand of its meters up
    static Vector3 Place( One o ) { o.b.floor = o.b.floorWas = -HIGH * o.size; return Vector3.zero; }

    internal void Shows( Camera cam , Camera only , float dt )
    {
        if ( draw == null || !draw.Ready() ) return; draw.Begin(); double back = 1 - late / H;
        Vector3 eye = cam != null ? cam.transform.position : Middle;
        bool picky = BirdManager.Filtering;         // the bird manager only wants to see some of them
        foreach ( One o in all ) {
            o.drawn = o.away > 0f ? 0f : o.there * ( o.back > 0f ? Mathf.SmoothStep( 0f , 1f , o.back ) : 1f );
            if ( o.drawn < .01f || o.fresh || ( o.pos - eye ).sqrMagnitude > far * far ) continue;
            if ( picky && !BirdManager.Shows( o.q.name , o ) ) continue;
            o.b.grown = o.drawn; Vector3 at = Place( o ); draw.Bird( o.b , at , o.size , back , o.shown , o.close );
        }
        Also( draw , dt );
        draw.Draw( gameObject.layer , only );
        Else( only );
    }

    // ── For targeting ( CrystalTargets ) ──────────────────────────────────────────────────────────
    internal static readonly List<CrystalSky> flying = new List<CrystalSky>();
    internal void Near( Vector3 you , float within , List<CrystalTargets.Seen> to )
    {
        foreach ( One o in all ) { if ( o.away > 0f || o.drawn < .5f ) continue; float d = ( o.pos - you ).magnitude; if ( d < within + o.Wide ) to.Add( new CrystalTargets.Seen { sky = this , one = o , at = o.pos , far = d , wide = o.Wide , kind = o.q } ); }
    }
    internal bool Still( object one , out Vector3 at ) { foreach ( One o in all ) if ( ReferenceEquals( o , one ) ) { at = o.pos; return o.away <= 0f && o.drawn > .1f; } at = Vector3.zero; return false; }

    // ── For the bird manager ( CrystalSkyHost ) ───────────────────────────────────────────────────
    public class Kin { public CrystalSky sky; public CrystalBirdSO q; }     // everyone of one kind up here
    readonly List<Kin> kin = new List<Kin>();
    static bool There( One o ) { return o.away <= 0f && o.drawn > .1f; }
    bool Round( Kin k , out Vector3 middle , out float radius , out int n )
    {
        middle = Vector3.zero; radius = 0f; n = 0;
        foreach ( One o in all ) if ( o.q == k.q && There( o ) ) { middle += o.pos; n++; }
        if ( n == 0 ) return false;
        middle /= n; foreach ( One o in all ) if ( o.q == k.q && There( o ) ) radius = Mathf.Max( radius , ( o.pos - middle ).magnitude + o.Wide * .5f );
        return true;
    }
    internal void Groups( IBirdHost host , List<BirdGroup> into )
    {
        foreach ( One o in all ) if ( !kin.Exists( k => k.q == o.q ) ) kin.Add( new Kin { sky = this , q = o.q } );
        foreach ( Kin k in kin ) { Vector3 middle; float radius; int n; if ( k.q != null && Round( k , out middle , out radius , out n ) ) into.Add( new BirdGroup { host = host , what = k , kind = k.q.name , name = "Crystal , " + name , count = n , middle = middle , radius = radius , state = "living" , from = gameObject } ); }
    }
    internal void Birds( IBirdHost host , Kin k , List<BirdPick> into , int most )
    {
        foreach ( One o in all ) if ( o.q == k.q && There( o ) && most-- > 0 ) into.Add( new BirdPick { host = host , group = k , bird = o } );
    }
    internal bool Where( Kin k , BirdPick p , out BirdSpot s )
    {
        s = new BirdSpot { kind = k.q.name , way = Vector3.forward };
        if ( p.n < 0 ) { float r; int n; if ( !Round( k , out s.pos , out r , out n ) ) return false; s.size = r * 2f; return true; }
        One o = p.bird as One; if ( o == null || !There( o ) || !all.Contains( o ) ) return false;
        s.pos = o.pos; s.way = o.fwd; s.size = o.Wide; s.doing = o.rests > .5f ? "Sits." : "Flies with " + name + "."; return true;
    }

    // ── The ground and the sea under them ───────────────────────────────────────────────────────
    static Terrain[] terrains; static float lookAt;
    protected static float Ground( float x , float z )
    {
        float y = Sea;
        if ( terrains == null || Time.realtimeSinceStartup > lookAt || Time.realtimeSinceStartup < lookAt - 3f ) { lookAt = Time.realtimeSinceStartup + 2f; terrains = Terrain.activeTerrains; }
        foreach ( Terrain t in terrains ) { if ( t == null ) continue; Vector3 l = new Vector3( x , 0f , z ) - t.transform.position; Vector3 s = t.terrainData.size; if ( l.x >= 0f && l.z >= 0f && l.x <= s.x && l.z <= s.z ) y = Mathf.Max( y , t.transform.position.y + t.SampleHeight( new Vector3( x , 0f , z ) ) ); }
        return y;
    }
    protected static float Sea { get { return Crest.OceanRenderer.Instance != null ? Crest.OceanRenderer.Instance.SeaLevel : -500f; } }

    // ── You ─────────────────────────────────────────────────────────────────────────────────────
    static Vector3 youWas , youGo; static int asked = -1; static bool youAre;
    protected static bool You( out Vector3 at , out Vector3 go )
    {
        if ( asked != Time.frameCount ) {
            asked = Time.frameCount; Vector3 now = youWas; bool were = youAre; youAre = true;
            if ( God.instance != null && God.wren != null && God.wren.physics != null && God.wren.physics.rb != null ) { now = God.wren.transform.position; youGo = God.wren.physics.rb.velocity; }
            else if ( CrystalBurst.standIn != null ) { now = CrystalBurst.standIn.position; if ( were && Time.deltaTime > 0f ) youGo = Vector3.Lerp( youGo , Vector3.ClampMagnitude( ( now - youWas ) / Time.deltaTime , 60f ) , .3f ); }
            else youAre = false;
            youWas = now;
        }
        at = youWas; go = youGo; return youAre;
    }
    void Catch( Vector3 you , Vector3 go )
    {
        if ( Time.time - caught < .35f && Time.time >= caught ) return;
        foreach ( One o in all ) {
            if ( !o.food || !o.q.caught.canBe || o.away > 0f || o.back > 0f || o.drawn < .9f ) continue;
            float r = within + o.Wide * .22f; if ( ( o.pos - you ).sqrMagnitude > r * r ) continue;
            caught = Time.time; Eaten( o , go ); return;
        }
    }
    protected virtual void Eaten( One o , Vector3 go )
    {
        Caught c = o.q.caught; Vector3 at = Place( o ); CrystalBurst.Of( o.b , at , o.size , 0 , 4f , go , c.crystals , c.crystalType );
        Bite( o.pos , 1f ); if ( God.instance != null && God.wren != null && c.fullness > 0f ) God.wren.stats.FullnessAdd( c.fullness );
        o.away = backAfter * ( .7f + .6f * o.luck );
    }
    // the sound and the sparkle there is for eating anything
    protected static void Bite( Vector3 at , float pitch )
    {
        if ( God.instance == null ) return;
        if ( God.particleSystems != null ) { ParticleSystem ps = God.particleSystems.Get( GodParticleType.Eat ); if ( ps != null ) { ps.transform.position = at; ps.Play(); } }
        if ( God.audio != null && God.sounds != null ) God.audio.Play( God.sounds.eatClip , pitch );
    }

    // ── Little things they share ────────────────────────────────────────────────────────────────
    protected static float Wave( float t , float seed ) { return .6f * Mathf.Sin( t + seed * 17f ) + .4f * Mathf.Sin( t * 1.83f + seed * 41f ); }
    // slivers that hang in the air and show which way it goes
    protected static readonly Color AIR = new Color( .93f , .98f , 1f ) , LINE = new Color( .55f , .72f , .85f );
}
}
