using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using WrenUtils;

namespace LivingBirds
{
// Runs everything with wings that isn't a bird: bats , cliff swallows , flying fish , mantas and bees.
// You don't have to add this: the first WingedHome in the scene brings it. Add it yourself to change the settings.
//
// The minds are plain code with no Unity objects ( Bat.cs , Bee.cs and so on ) , so a hundred of them cost about as
// much as one GameObject with a few scripts on it.
public class WingedThings : MonoBehaviour
{
    [Tooltip( "New: crystal bats , swallows , fish , mantas and bees. Older: the painted ones. They live the same way. In a scene with a Birdscape , that one says." )]
    public Birdscape.Who who = Birdscape.Who.TheNewCrystalBirds;
    [Range( 0f , 1f )]
    [Tooltip( "0 = day , 1 = night , when the bats go out. A Birdscape's dusk counts too." )]
    public float dusk = 0f;
    [Tooltip( "Height of the sea when there's no Crest." )]
    public float water = 0f;
    [Tooltip( "Homes further than this from the camera stop until you come back." )]
    public float sleepBeyond = 250f;
    [Tooltip( "What's standing in for the wren when you play a scene by itself. Empty = the camera." )]
    public Transform standIn;
    [Tooltip( "Says what the nearest one in the middle of your view is up to." )]
    public bool showWhat = false;

    [Header( "When it happens" )]
    public UnityEvent<WingedHome> onCatch = new UnityEvent<WingedHome>();

    public readonly Wilds wild = new Wilds();
    public CrestSea Sea { get; private set; }

    static readonly List<WingedHome> waiting = new List<WingedHome>();
    static WingedThings one;

    readonly List<WingedHome> homes = new List<WingedHome>();
    readonly Dictionary<Winged , float> away = new Dictionary<Winged , float>();
    WingedDraw draw;
    CrystalBirds.CrystalBodies crystals;
    Birdscape  land;
    bool    game;
    float   askAgain , lastCatch = -9f , lastTouch = -99f;
    Vector3 standInWas;

    public static IReadOnlyList<WingedHome> Homes => one != null ? one.homes : (IReadOnlyList<WingedHome>)System.Array.Empty<WingedHome>();
    public static bool IsAwake( WingedHome h ) { Camera cam = Camera.main; return one != null && one.Awake( h , cam != null ? cam.transform.position : one.wild.you ); }

    public static void Join( WingedHome h )
    {
        if ( !Application.isPlaying ) return;
        waiting.Add( h );
        if ( one == null ) one = FindObjectOfType<WingedThings>();
        if ( one == null ) one = new GameObject( "Winged things" ).AddComponent<WingedThings>();
    }

    public static void Leave( WingedHome h )
    {
        waiting.Remove( h );
        if ( one == null || !one.homes.Remove( h ) ) return;
        foreach ( Winged w in h.mine ) { one.wild.all.Remove( w ); one.away.Remove( w ); }
        h.mine.Clear();
    }

    // Everybody within this far of you gets up: bats let go , swallows leave the nests , fish and mantas come out of the water.
    public static void TakeOff( float within )
    {
        if ( one == null ) return;
        foreach ( WingedHome h in one.homes ) h.TakeOff( one.wild.you , within );
    }

    private void Awake()
    {
        one  = this;
        draw = new WingedDraw();
        crystals = new CrystalBirds.CrystalBodies();
        Sea  = CrestSea.Shared;
        wild.sea      = Sea.wide;
        wild.fine     = Sea.fine;
        wild.groundAt = Ground;
    }

    private void OnDestroy() { if ( crystals != null ) crystals.Dispose(); }

    Rect edge;
    float Ground( float x , float z )
    {
        if ( land != null && land.Land != null && land.terrain != null ) {
            if ( edge.width <= 0f ) { Vector3 p = land.terrain.transform.position , q = land.terrain.terrainData.size; edge = new Rect( p.x , p.z , q.x , q.z ); }
            if ( edge.Contains( new Vector2( x , z ) ) ) return land.Land.groundAt( x , z );         // past its edge the sea is deep
        }
        foreach ( Terrain t in Terrain.activeTerrains ) {
            Vector3 l = new Vector3( x , 0f , z ) - t.transform.position;
            if ( l.x < 0f || l.z < 0f || l.x > t.terrainData.size.x || l.z > t.terrainData.size.z ) continue;
            return t.transform.position.y + t.SampleHeight( new Vector3( x , 0f , z ) );
        }
        return ( Sea.real ? Sea.wide.level : water ) - 60f;
    }

    private void Update()
    {
        float dt = Mathf.Min( Time.deltaTime , .1f );
        if ( dt <= 0f ) return;
        if ( !game && Time.unscaledTime > askAgain ) { game = God.instance != null; if ( land == null ) land = FindObjectOfType<Birdscape>(); askAgain = Time.unscaledTime + 1f; }
        if ( draw.ocean == null && Time.timeSinceLevelLoad < 20f && Time.frameCount % 120 == 5 ) draw.ocean = FindObjectOfType<OceanSplash>();

        Camera  cam = Camera.main;
        FindYou( dt , cam );
        Vector3 eye = cam != null ? cam.transform.position : wild.you;
        Sea.AskOnce( ( wild.youAreHere ? wild.you + wild.yourVelocity * .3f : eye ) , water , dt );
        wild.dusk = Mathf.Max( dusk , land != null ? land.dusk : 0f );

        // new homes , one a frame , because feeling out a cave takes a moment
        if ( waiting.Count > 0 && Time.timeSinceLevelLoad > .2f ) {
            WingedHome h = waiting[0];
            waiting.RemoveAt( 0 );
            homes.Add( h );
            h.Settle( wild );
        }

        int steps = Mathf.CeilToInt( dt / .034f );
        for ( int s = 0; s < steps; s++ ) {
            wild.time += dt / steps;
            foreach ( WingedHome h in homes ) if ( Awake( h , eye ) && !( BirdManager.Pausing && BirdManager.Paused( WingedHost.KindOf( h ) , null ) ) ) h.Step( dt / steps );
        }

        if ( land != null ) who = land.who;
        bool gems = who == Birdscape.Who.TheNewCrystalBirds;
        draw.Begin();
        crystals.Begin( dt );
        foreach ( WingedHome h in homes ) {
            if ( !Awake( h , eye ) ) continue;
            WingedKind k = h.Kind;
            foreach ( Winged w in h.mine ) {
                if ( away.Count > 0 && away.TryGetValue( w , out float t ) ) { if ( !Back( h , w , t -= dt ) ) { away[w] = t; continue; } away.Remove( w ); }
                if ( w.Hidden() ) continue;
                bool show = !BirdManager.Filtering || BirdManager.Shows( WingedHost.KindOf( h ) , w );
                if ( show && !( gems && crystals.Add( h , w , k == WingedKind.Bat ? ( (Bat)w ).turning : k == WingedKind.Swallow && ( (CliffSwallow)w ).act == SwallowAct.Nest ? ( (CliffSwallow)w ).look : 0f , eye ) ) )
                    draw.Add( k , w , k == WingedKind.Manta ? ( (Manta)w ).turn : k == WingedKind.Bat ? ( (Bat)w ).turning : k == WingedKind.Swallow && ( (CliffSwallow)w ).act == SwallowAct.Nest ? ( (CliffSwallow)w ).look : 0f , eye );
                if ( wild.youAreHere ) Meet( h , w );
            }
        }
        foreach ( WingMark m in wild.marks ) if ( ( m.pos - eye ).sqrMagnitude < 120f * 120f ) draw.Show( m , transform );
        wild.marks.Clear();
        draw.Draw( gameObject.layer );
        crystals.Draw( gameObject.layer );
    }

    // Not while you're looking at the very spot , for ten seconds at most. With a BirdRespawn on the same object , only
    // when you're as close to its home as that says.
    bool Back( WingedHome h , Winged w , float left )
    {
        if ( left > 0f || ( h.back != null && !h.back.Lets( h.transform.position , wild.you ) ) ) return false;
        return left < -10f || w.Hidden() || !BirdRespawn.Seen( w.pos , w.catchRadius );
    }

    // Everybody at this home back now , or away. No home = all of them.
    public static void BringBack( WingedHome h )
    {
        if ( one == null ) return;
        foreach ( WingedHome o in one.homes ) if ( h == null || o == h ) foreach ( Winged w in o.mine ) one.away.Remove( w );
    }

    public static void Take( WingedHome h )
    {
        if ( one == null ) return;
        foreach ( Winged w in h.mine ) one.away[w] = h.back != null ? h.back.waitAtLeast : h.backAfter;
    }

    bool Awake( WingedHome h , Vector3 eye )
    {
        float d = sleepBeyond + h.roam;
        return ( h.transform.position - eye ).sqrMagnitude < d * d;
    }

    // The local wren , or whatever is standing in for it.
    void FindYou( float dt , Camera cam )
    {
        Wren wren = game ? God.wren : null;
        wild.youAreHere = true;
        if ( wren != null && wren.physics != null && wren.physics.rb != null ) {
            wild.you          = wren.transform.position;
            wild.yourVelocity = wren.physics.rb.velocity;
            return;
        }
        Transform t = standIn != null ? standIn : land != null && land.standIn != null ? land.standIn : cam != null ? cam.transform : null;
        if ( t == null ) { wild.youAreHere = false; return; }
        wild.you          = t.position;
        wild.yourVelocity = Vector3.Lerp( wild.yourVelocity , Vector3.ClampMagnitude( ( t.position - standInWas ) / dt , 60f ) , 1f - Mathf.Exp( -dt * 12f ) );
        standInWas        = t.position;
    }

    void Meet( WingedHome h , Winged w )
    {
        if ( Time.time - lastCatch < .45f || ( w.pos - wild.you ).sqrMagnitude > w.catchRadius * w.catchRadius ) return;
        if ( !h.eaten ) {
            // a touch , not a meal , and not over and over
            if ( Time.time - lastTouch < 8f ) return;
            lastTouch = Time.time;
        } else away[w] = h.backAfter * Random.Range( .7f , 1.4f );
        lastCatch = Time.time;
        if ( game ) {
            if ( h.eaten && God.particleSystems != null ) {
                ParticleSystem ps = God.particleSystems.Get( GodParticleType.Eat );
                if ( ps != null ) { ps.transform.position = w.pos; ps.Play(); }
            }
            if ( God.audio != null ) God.audio.Play( God.sounds.eatClip );
            // eaten: it comes apart , and what it is worth gets to you with its crystals
            if ( h.eaten && God.wren != null ) CrystalBirds.CrystalBurst.Of( CrystalBirds.CrystalBodies.For( h ) , w.pos , w.fwd , w.span * w.size , wild.yourVelocity , h.crystals , h.crystalType );
            else if ( h.crystals > 0 && God.wren != null ) God.wren.shards.CollectShards( h.crystals , h.crystalType , w.pos );
        }
        h.caught++;
        h.Alarm( w );
        onCatch.Invoke( h );
    }

    private void OnGUI()
    {
        if ( !showWhat || Event.current.type != EventType.Repaint || Camera.main == null ) return;
        Camera cam = Camera.main;
        Winged best = null;
        float  near = .3f;
        foreach ( WingedHome h in homes ) foreach ( Winged w in h.mine ) {
            if ( w.Hidden() || away.ContainsKey( w ) ) continue;
            Vector3 v = cam.WorldToViewportPoint( w.pos );
            if ( v.z < 0f || v.z > 60f ) continue;
            float d = new Vector2( ( v.x - .5f ) * cam.aspect , v.y - .5f ).magnitude + v.z * .002f;
            if ( d < near ) { near = d; best = w; }
        }
        if ( best == null ) return;
        Vector3 p = cam.WorldToScreenPoint( best.pos );
        GUI.Label( new Rect( p.x + 26f , Screen.height - p.y - 20f , 420f , 30f ) , best.Says() );
    }
}
}
