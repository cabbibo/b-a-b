using System;
using System.Collections.Generic;
using OceanRenderer = Crest.OceanRenderer;    // only this: Crest has a Range of its own , and [Range] would mean either
using UnityEngine;
using UnityEngine.Events;
using WrenUtils;

namespace LivingBirds
{
// Birds that live in a landscape. Put one in a scene with a terrain and say who lives here.
//
// It reads what the land offers ( painted trees , flowers , flat ground , shallows , cliffs , warm air over steep
// hills , and anything with a BirdOffers on it ) and lets the birds get on with it. Nothing tells a bird what to do
// next: it gets hungry , tired , lonely or bored , and goes where the land has what it wants.
//
// Menu: Bird Island > Birds > Put living birds in this scene
public class Birdscape : MonoBehaviour
{
    [Serializable]
    public class Living
    {
        public LivingBirdSO bird;
        [Range( 0 , 80 )] public int howMany = 6;
        [Tooltip( "Where they start. Empty = the busiest part of the land." )]
        public Transform around;
    }

    public enum Who { TheNewCrystalBirds , TheOlderBirds }

    [Header( "Who lives here" )]
    [Tooltip( "New: crystal birds , as many and in the same places as the ones in this list. Older: the ones in this list themselves. You can switch while it runs ( B in the test scene )." )]
    public Who who = Who.TheNewCrystalBirds;
    public List<Living> birds = new List<Living>();

    [Header( "The land" )]
    [Tooltip( "Empty = the terrain under this object." )]
    public Terrain terrain;
    [Tooltip( "How far from this object they live." )]
    public float reach = 300f;
    [Tooltip( "Height of the sea. The game's own sea is used when there is one." )]
    public float water = 0f;
    [Tooltip( "Grows simple stand-in trees and flowers when you press Play. Leave off on an island with real ones." )]
    public bool testGarden = false;
    public int  seed = 5;
    [Range( 0f , 1f )]
    [Tooltip( "0 = day , 1 = night. Owls wake up , everybody else goes to bed." )]
    public float dusk = 0f;

    [Header( "Work" )]
    [Tooltip( "Birds closer than this move every frame. Further ones less and less often." )]
    public float near = 70f;
    public float far  = 350f;
    [Tooltip( "What birds steer round." )]
    public LayerMask solid = ~0;
    [Tooltip( "New birds arrive this many seconds after you catch one." )]
    public float newBirdAfter = 20f;

    [Header( "Food you paint ( Terrain Painter > Bird Food )" )]
    [Tooltip( "On: once you've painted a food , they only find it where you painted it. Off: they also find it wherever the land looks right for it." )]
    public bool  onlyPaintedFood = true;
    [Range( .1f , 5f )]
    [Tooltip( "How long eaten food takes to grow back. 1 = about 40 seconds for seeds , 10 for a flower." )]
    public float foodGrowsBack = 1f;

    [Header( "Seeing" )]
    [Tooltip( "Says what the bird in the middle of your view wants." )]
    public bool showWants = true;
    [Tooltip( "Everybody made of whole crystals: light has at most ten in a wing , heavy has every feather. Far ones are always light. C switches it while you test." )]
    public CrystalLook crystals = CrystalLook.Off;

    [Header( "When it happens" )]
    public UnityEvent<LivingBird> onCatch      = new UnityEvent<LivingBird>();
    public UnityEvent<LivingBird> onFollowHome = new UnityEvent<LivingBird>();

    public BirdLand   Land   { get; private set; }
    public BirdGarden Garden { get; private set; }
    public PaintedFood Larder { get; private set; }
    public readonly List<LivingBird> all = new List<LivingBird>();

    // where you are when there's no wren ( the test camera sets this )
    [NonSerialized] public Transform standIn;

    class Due { public Living who; public BirdFlock flock; public float at; }

    readonly List<Due> due = new List<Due>();
    Dice    dice;
    float[,] heights;
    Vector3 origin , size;
    int     lookNext;
    bool    game;           // BaseScene is loaded , so there's a wren , sounds and crystals
    float   askAgain;
    float   lastCatch = -9f;
    Vector3 standInWas;

    // ── The land ─────────────────────────────────────────────────────────────────────────────────

    // Looks at the ground and fills in what it offers. Also used by the "What does this land offer?" button.
    public void ReadLand()
    {
        if ( terrain == null ) terrain = TerrainUnder( transform.position );
        if ( terrain == null ) { Debug.LogWarning( "[Birdscape] no terrain here for the birds to live on." , this ); return; }

        TerrainData td = terrain.terrainData;
        int n   = td.heightmapResolution;
        heights = td.GetHeights( 0 , 0 , n , n );
        origin  = terrain.transform.position;
        size    = td.size;
        if ( OceanRenderer.Instance != null ) water = OceanRenderer.Instance.SeaLevel;

        Land          = new BirdLand();
        Land.groundAt = Ground;
        Land.water    = water;
        Garden        = new BirdGarden();

        Vector3 c = transform.position;
        float x0 = Mathf.Max( origin.x , c.x - reach ) , x1 = Mathf.Min( origin.x + size.x , c.x + reach );
        float z0 = Mathf.Max( origin.z , c.z - reach ) , z1 = Mathf.Min( origin.z + size.z , c.z + reach );
        float much = Mathf.Clamp( ( x1 - x0 ) * ( z1 - z0 ) / ( 600f * 600f ) , .25f , 4f );
        Larder = new PaintedFood( Land , IslandOf( terrain ) , foodGrowsBack );
        // stand-in flowers only while there are no painted ones
        Garden.Plant( Land , x0 , z0 , x1 , z1 , (uint)Mathf.Max( 1 , seed ) , much , testGarden , !( onlyPaintedFood && Larder.Any( BirdFood.Nectar ) ) );

        if ( onlyPaintedFood ) Larder.InsteadOf( Land.places );
        Larder.Always( x0 , z0 , x1 , z1 );
        ReadTrees( td , x0 , z0 , x1 , z1 );
        ReadFlowers( td , x0 , z0 , x1 , z1 );
        foreach ( BirdOffers o in FindObjectsOfType<BirdOffers>() ) o.AddTo( Land );
        // the older markers work too
        foreach ( PerchPoint  p in FindObjectsOfType<PerchPoint>() )  Put( Offer.Branch , p.transform.position , 0f , 1 );
        foreach ( UpdraftZone u in FindObjectsOfType<UpdraftZone>() ) Put( Offer.RisingAir , u.transform.position , u.radius , 14 );
    }

    static IslandData IslandOf( Terrain t )
    {
        foreach ( IslandData i in FindObjectsOfType<IslandData>() ) if ( i.terrain == t ) return i;
        return null;
    }

    static Terrain TerrainUnder( Vector3 p )
    {
        foreach ( Terrain t in Terrain.activeTerrains ) {
            Vector3 l = p - t.transform.position;
            if ( l.x >= 0f && l.z >= 0f && l.x <= t.terrainData.size.x && l.z <= t.terrainData.size.z ) return t;
        }
        return Terrain.activeTerrain;
    }

    // Height of the ground , from a copy of the terrain's heights: asked thousands of times a frame.
    float Ground( float x , float z )
    {
        int   n = heights.GetLength( 0 ) - 1;
        float u = Mathf.Clamp( ( x - origin.x ) / size.x * n , 0f , n - .001f );
        float v = Mathf.Clamp( ( z - origin.z ) / size.z * n , 0f , n - .001f );
        int   i = (int)u , j = (int)v;
        float a = u - i , b = v - j;
        float h = ( heights[j , i] * ( 1f - a ) + heights[j , i + 1] * a ) * ( 1f - b ) + ( heights[j + 1 , i] * ( 1f - a ) + heights[j + 1 , i + 1] * a ) * b;
        return origin.y + h * size.y;
    }

    void Put( Offer o , Vector3 at , float radius , int room )
    {
        BirdPlace p = new BirdPlace();
        p.offer  = o;
        p.pos    = at;
        p.radius = radius;
        p.room   = room;
        Land.Add( p );
    }

    void ReadTrees( TerrainData td , float x0 , float z0 , float x1 , float z1 )
    {
        TreePrototype[] kinds = td.treePrototypes;
        var perches = new List<Vector3>[kinds.Length];
        foreach ( TreeInstance t in td.treeInstances ) {
            Vector3 at = origin + Vector3.Scale( t.position , size );
            if ( at.x < x0 || at.x > x1 || at.z < z0 || at.z > z1 ) continue;
            GameObject prefab = kinds[t.prototypeIndex].prefab;
            if ( prefab == null ) continue;
            if ( perches[t.prototypeIndex] == null ) perches[t.prototypeIndex] = BirdPerches.On( prefab , 7 );
            Quaternion turn  = Quaternion.AngleAxis( t.rotation * Mathf.Rad2Deg , Vector3.up );
            Vector3    scale = Vector3.Scale( prefab.transform.localScale , new Vector3( t.widthScale , t.heightScale , t.widthScale ) );
            foreach ( Vector3 v in perches[t.prototypeIndex] ) Put( Offer.Branch , at + turn * Vector3.Scale( v , scale ) , 0f , 1 );
        }
    }

    // Bark to hold on to , for woodpeckers: a few places round each trunk , low down , where there's a collider to feel for.
    void FindTrunks()
    {
        if ( !birds.Exists( l => l.bird != null && ( l.bird.kind.eats & Food.ClimbTrunks ) != 0 ) ) return;
        Physics.SyncTransforms();
        RaycastHit hit;
        foreach ( GardenTree t in Garden.trees )
            foreach ( BirdPlace p in t.climbs )
                if ( Physics.Raycast( p.pos - p.face * 3f , p.face , out hit , 4f , solid , QueryTriggerInteraction.Ignore ) ) p.pos = hit.point;

        TreeInstance[] real = terrain.terrainData.treeInstances;
        int every = Mathf.Max( 1 , real.Length / 400 );
        for ( int i = 0; i < real.Length; i += every ) {
            Vector3 at = origin + Vector3.Scale( real[i].position , size );
            if ( Mathf.Abs( at.x - transform.position.x ) > reach || Mathf.Abs( at.z - transform.position.z ) > reach ) continue;
            for ( int k = 0; k < 3; k++ ) {
                float   a   = i + k * 2.1f;
                Vector3 out_ = new Vector3( Mathf.Sin( a ) , 0f , Mathf.Cos( a ) );
                Vector3 y   = at + Vector3.up * ( 1.8f + .6f * k );
                if ( !Physics.Raycast( y + out_ * 6f , -out_ , out hit , 6f , solid , QueryTriggerInteraction.Ignore ) ) continue;
                if ( Mathf.Abs( hit.normal.y ) > .5f || hit.distance < 2f ) continue;        // the hill , or the next tree
                BirdPlace p = new BirdPlace();
                p.offer  = Offer.Trunk;
                p.pos    = hit.point;
                p.face   = new Vector3( -hit.normal.x , 0f , -hit.normal.z ).normalized;
                p.refill = 20f;
                Land.Add( p );
            }
        }
    }

    // Painted details with "flower" , "bloom" or "blossom" in their name.
    void ReadFlowers( TerrainData td , float x0 , float z0 , float x1 , float z1 )
    {
        DetailPrototype[] kinds = td.detailPrototypes;
        var taken = new HashSet<Vector2Int>();
        for ( int k = 0; k < kinds.Length; k++ ) {
            UnityEngine.Object what = kinds[k].usePrototypeMesh ? kinds[k].prototype : (UnityEngine.Object)kinds[k].prototypeTexture;
            if ( what == null ) continue;
            string name = what.name.ToLowerInvariant();
            if ( !name.Contains( "flower" ) && !name.Contains( "bloom" ) && !name.Contains( "blossom" ) ) continue;
            int w = td.detailWidth , h = td.detailHeight;
            int[,] map = td.GetDetailLayer( 0 , 0 , w , h , k );
            for ( int j = 0; j < h; j++ ) for ( int i = 0; i < w; i++ ) {
                if ( map[j , i] == 0 || taken.Count > 1200 ) continue;
                float x = origin.x + ( i + .5f ) / w * size.x , z = origin.z + ( j + .5f ) / h * size.z;
                if ( x < x0 || x > x1 || z < z0 || z > z1 ) continue;
                if ( !taken.Add( new Vector2Int( Mathf.FloorToInt( x / 2.5f ) , Mathf.FloorToInt( z / 2.5f ) ) ) ) continue;
                BirdPlace p = new BirdPlace();
                p.offer  = Offer.Flower;
                p.pos    = new Vector3( x , Ground( x , z ) + kinds[k].maxHeight * .9f , z );
                p.refill = 11f;
                Land.Add( p );
            }
        }
    }

    // ── The birds ────────────────────────────────────────────────────────────────────────────────
    private void Start()
    {
        ReadLand();
        if ( Land == null ) { enabled = false; return; }
        dice = new Dice( (uint)Mathf.Max( 1 , seed ) * 7u + 4u );
        if ( testGarden ) BirdGardenView.Build( Garden , transform , solid );
        FindTrunks();
        MoveIn();
    }

    // ── The new ones or the older ones. Whoever isn't here is only put away , so you can go back and forth
    public CrystalBirds.CrystalBirdsInstead New { get; private set; }
    bool older;                         // they have been let out
    Who  lives;
    void MoveIn()
    {
        lives = who;
        bool old = who == Who.TheOlderBirds;
        if ( !old && New == null ) {
            New = CrystalBirds.CrystalBirdsInstead.In( this );
            foreach ( Living l in birds ) WhereItLives( l );
        }
        if ( New != null ) New.gameObject.SetActive( !old );
        if ( old && !older ) { older = true; foreach ( Living l in birds ) Release( l , l.howMany ); }
        foreach ( LivingBird b in all ) b.gameObject.SetActive( old || b.painted );          // the painted flocks have both
    }
    // lets the older ones choose their places the way they always do , and gives those to the new ones
    void WhereItLives( Living l )
    {
        if ( l.bird == null || l.howMany <= 0 ) return;
        int first = Land.birds.Count , flocks = Land.flocks.Count;
        BirdGarden.Release( Land , l.bird.kind , l.howMany , l.around != null ? l.around.position : Garden.heart , l.around != null ? 25f : reach * .3f , new Dice( (uint)( seed * 31 + birds.IndexOf( l ) + 1 ) ) );
        List<BirdMind> mine = Land.birds.GetRange( first , Land.birds.Count - first );
        for ( int i = 0; i < mine.Count; ) {
            // a flock together , and loners by threes
            int n = 1; while ( i + n < mine.Count && ( mine[i].flock != null ? mine[i + n].flock == mine[i].flock : n < 3 ) ) n++;
            if ( mine[i].flock == null && mine.Count - i - n == 1 ) n++;
            New.Add( l.bird , n , mine[i].home );
            i += n;
        }
        foreach ( BirdMind m in mine ) Land.Remove( m );
        Land.flocks.RemoveRange( flocks , Land.flocks.Count - flocks );
    }

    // Drop some birds in. Call this from anywhere to add more while playing.
    public void Release( Living l , int count )
    {
        if ( Land == null || l.bird == null || count <= 0 ) return;
        Vector3 at    = l.around != null ? l.around.position : Garden.heart;
        int     first = Land.birds.Count;
        BirdGarden.Release( Land , l.bird.kind , count , at , l.around != null ? 25f : reach * .3f , dice );
        for ( int i = first; i < Land.birds.Count; i++ ) Embody( Land.birds[i] , l );
    }

    void Embody( BirdMind mind , Living l ) { BirdRespawn.Born( this , Embody( mind , l.bird ) ); }

    LivingBird Embody( BirdMind mind , LivingBirdSO bird )
    {
        var go = new GameObject( bird.kind.name );
        go.transform.SetParent( transform , false );
        LivingBird b = go.AddComponent<LivingBird>();
        b.bird   = bird;
        b.mind   = mind;
        b.body   = go.AddComponent<BirdBody>();
        b.waited = dice.Next() * .08f;
        all.Add( b );
        return b;
    }

    // For BirdRespawn: out of the world but kept , and in again with a fresh mind. "still" = leave it showing for now.
    public void PutAway( LivingBird b , bool still )
    {
        Land.Remove( b.mind );
        all.Remove( b );
        if ( !still ) b.gameObject.SetActive( false );
    }

    public LivingBird BringBack( LivingBird b , LivingBirdSO bird , BirdMind mind , bool grows )
    {
        Land.birds.Add( mind );
        if ( mind.flock != null ) mind.flock.birds.Add( mind );
        if ( b == null ) b = Embody( mind , bird );
        else { b.mind = mind; b.toldHome = false; all.Add( b ); }
        b.waited = 0f;
        b.grown  = grows ? 0f : 1f;
        b.gameObject.SetActive( true );
        b.Show();
        return b;
    }

    void Lose( LivingBird b )
    {
        Land.Remove( b.mind );
        all.Remove( b );
        Destroy( b.gameObject );
    }

    CrystalLook shown = CrystalLook.Off;

    private void Update()
    {
        if ( crystals != shown ) BirdCrystals.look = shown = crystals;          // only when you change it , so other code can too
        float dt = Mathf.Min( Time.deltaTime , .1f );
        if ( Land == null || dt <= 0f ) return;

        if ( !game && Time.unscaledTime > askAgain ) { game = God.instance != null; askAgain = Time.unscaledTime + 1f; }
        if ( OceanRenderer.Instance != null ) Land.water = OceanRenderer.Instance.SeaLevel;
        Land.dusk = dusk;
        FindYou( dt );
        Land.Begin( dt );

        Camera  cam = Camera.main;
        Vector3 eye = cam != null ? cam.transform.position : Land.you;
        Larder.Step( Land.youAreHere ? Land.you : eye );

        if ( who != lives ) MoveIn();
        bool crystal = who == Who.TheNewCrystalBirds;
        if ( crystal ) { New.Step(); if ( !all.Exists( b => b.painted ) ) return; }

        // the real waves , for whoever floats on them. The winged things read the same map
        if ( OceanRenderer.Instance != null ) {
            CrestSea.Shared.AskOnce( Land.youAreHere ? Land.you + Land.yourVelocity * .3f : eye , Land.water , dt );
            Land.seaAt = CrestSea.Shared.Height;
        } else Land.seaAt = null;

        for ( int i = all.Count - 1; i >= 0; i-- ) {
            LivingBird b = all[i];
            if ( crystal && !b.painted ) continue;
            if ( BirdManager.Pausing && BirdManager.Paused( b.bird.kind.name , b ) ) { b.waited = 0f; continue; }
            b.waited += dt;
            b.grown   = Mathf.Min( 1f , b.grown + dt * 1.5f );
            // near birds move every frame , far ones about 12 times a second. They cover the same ground either way
            float every = Mathf.Lerp( 0f , 1f / 12f , ( ( b.mind.pos - eye ).magnitude - near ) / Mathf.Max( 1f , far - near ) );
            if ( b.waited < every ) continue;
            b.mind.ahead -= b.mind.vel.magnitude * b.waited;
            b.Step( Mathf.Min( b.waited , .1f ) );
            b.waited = 0f;
            Meet( b );
        }

        LookAhead( eye );
        if ( Land.finished.Count > 0 ) BirdRespawn.Finished( this );
        Refill();
    }

    // The local wren , or whatever is standing in for it. Other players' birds are their own for now.
    void FindYou( float dt )
    {
        Wren wren = game ? God.wren : null;
        Land.youAreHere = true;
        if ( wren != null && wren.physics != null && wren.physics.rb != null ) {
            Land.you          = wren.transform.position;
            Land.yourVelocity = wren.physics.rb.velocity;
        } else if ( standIn != null ) {
            Land.you          = standIn.position;
            Land.yourVelocity = Vector3.Lerp( Land.yourVelocity , ( standIn.position - standInWas ) / dt , 1f - Mathf.Exp( -dt * 12f ) );
            standInWas        = standIn.position;
        } else Land.youAreHere = false;
    }

    // Up you go! Everybody within this many metres of you takes off. Penguins pop up and slide down to the sea.
    // Also on this component's menu ( the three dots ) while playing.
    public void TakeOff( float within )
    {
        if ( who == Who.TheNewCrystalBirds ) { if ( New != null && New.garden != null ) New.garden.TakeOff( Land.you , within ); return; }
        foreach ( LivingBird b in all )
            if ( ( b.mind.pos - Land.you ).magnitude < within ) b.mind.GoUp();
    }

    [ContextMenu( "Everybody take off" )]
    void EverybodyTakeOff() { if ( Application.isPlaying && Land != null ) TakeOff( 1e6f ); }

    // Did you catch it , or follow it home?
    void Meet( LivingBird b )
    {
        if ( !Land.youAreHere || b.mind.gone ) return;

        if ( b.mind.ledYouHome && !b.toldHome ) {
            b.toldHome = true;
            Give( b , b.bird.crystalsForFollowingHome );
            onFollowHome.Invoke( b );
        }
        if ( !b.mind.ledYouHome ) b.toldHome = false;

        // one at a time , so flying through a flock isn't forty birds at once
        if ( Time.time - lastCatch < .45f || ( b.mind.pos - Land.you ).magnitude > b.mind.kind.catchRadius ) return;
        lastCatch = Time.time;

        if ( game ) {
            if ( God.particleSystems != null ) {
                ParticleSystem ps = God.particleSystems.Get( GodParticleType.Eat );
                if ( ps != null ) { ps.transform.position = b.mind.pos; ps.Play(); }
            }
            if ( God.audio != null ) God.audio.Play( God.sounds.eatClip );
        }
        Give( b , b.bird.crystals , true );
        onCatch.Invoke( b );
        FeatherBirds.Burst( b.body , true );                                // if it has any

        Land.Alarm( b.mind );
        if ( BirdRespawn.Take( b , BirdRespawn.Why.Eaten ) ) return;        // a place it comes back to is looking after it
        due.Add( new Due { who = birds.Find( l => l.bird == b.bird ) , flock = b.mind.flock , at = Time.time + newBirdAfter * UnityEngine.Random.Range( .7f , 1.4f ) } );
        Lose( b );
    }

    void Give( LivingBird b , int crystals , bool ate = false )
    {
        if ( !game || God.wren == null ) return;
        if ( b.bird.fullness > 0f ) God.wren.stats.FullnessAdd( b.bird.fullness );
        // eaten: it comes apart , and what it is worth gets to you with its crystals
        if ( ate ) CrystalBirds.CrystalBurst.Like( b.bird , b.mind.pos , b.mind.vel , b.mind.kind.wingspan , God.wren.physics.rb.velocity , crystals , b.bird.crystalType );
        else if ( crystals > 0 ) God.wren.shards.CollectShards( crystals , b.bird.crystalType , b.mind.pos );
    }

    void Refill()
    {
        for ( int i = due.Count - 1; i >= 0; i-- ) {
            Due d = due[i];
            if ( d.at > Time.time ) continue;
            due.RemoveAt( i );
            if ( d.who == null ) continue;
            if ( d.flock == null || d.flock.birds.Count == 0 ) { Release( d.who , 1 ); continue; }
            // back into its flock
            Vector3 at = d.flock.middle + new Vector3( 5f , 0f , 0f );
            bool   hop = d.flock.kind.flight == FlightStyle.Hop;
            at.y = Land.Surface( at.x , at.z ) + ( hop ? 0f : 12f );
            BirdMind m = new BirdMind( d.flock.kind , Land , at , (uint)UnityEngine.Random.Range( 1 , 1000000 ) );
            m.flock = d.flock;
            m.home  = d.flock.home;
            if ( hop ) { m.act = Act.Hop; m.vel = Vector3.zero; }
            Land.birds.Add( m );
            d.flock.birds.Add( m );
            Embody( m , d.who );
        }
    }

    // A few rays a frame , shared round the birds that are near and flying.
    void LookAhead( Vector3 eye )
    {
        int tries = Mathf.Min( all.Count , 40 ) , rays = 12;
        while ( tries-- > 0 && rays > 0 ) {
            lookNext = ( lookNext + 1 ) % all.Count;
            BirdMind m = all[lookNext].mind;
            if ( m.act == Act.Sit || m.act == Act.Hop || m.act == Act.Land ) continue;
            if ( ( m.pos - eye ).sqrMagnitude > far * far * .25f ) { m.ahead = 999f; continue; }      // too far to feel for walls: forget the last one
            float s = m.vel.magnitude;
            if ( s < .5f ) continue;
            rays--;
            RaycastHit hit;
            bool any = Physics.Raycast( m.pos , m.vel / s , out hit , m.kind.speed * .9f + 3f , solid , QueryTriggerInteraction.Ignore );
            if ( any && game && God.IsOurWren( hit.collider ) ) any = false;     // you're not a wall
            m.ahead       = any ? hit.distance : 999f;
            m.aheadNormal = any ? hit.normal   : Vector3.up;
        }
    }

    // ── Seeing ───────────────────────────────────────────────────────────────────────────────────
    static readonly string[] wants = { "Hungry" , "Tired" , "Lonely" , "Bored" , "Scared" };
    GUIStyle big , small;

    private void OnGUI()
    {
        if ( !showWants || Land == null || who == Who.TheNewCrystalBirds || Event.current.type != EventType.Repaint ) return;
        Camera cam = Camera.main;
        if ( cam == null ) return;

        LivingBird best = null;
        float      close = .35f;
        foreach ( LivingBird b in all ) {
            if ( b.body.hidden ) continue;
            Vector3 v = cam.WorldToViewportPoint( b.mind.pos );
            if ( v.z < 0f || v.z > 120f ) continue;
            float d = new Vector2( ( v.x - .5f ) * cam.aspect , v.y - .5f ).magnitude + v.z * .001f;
            if ( d < close ) { close = d; best = b; }
        }
        if ( best == null ) return;

        if ( big == null ) {
            big   = new GUIStyle( GUI.skin.label ) { fontSize = 22 , fontStyle = FontStyle.Bold };
            small = new GUIStyle( GUI.skin.label ) { fontSize = 14 };
        }
        BirdMind m = best.mind;
        Vector3  p = cam.WorldToScreenPoint( m.pos );
        float    x = p.x + 26f , y = Screen.height - p.y - 40f;
        GUI.Label( new Rect( x , y , 400f , 30f ) , m.kind.name , big );
        GUI.Label( new Rect( x , y + 26f , 460f , 22f ) , m.Says() , small );
        float[] v5 = { m.hunger , m.tired , m.lonely , m.bored , Mathf.Clamp01( m.fear ) };
        for ( int i = 0; i < 5; i++ ) {
            GUI.Label( new Rect( x , y + 48f + i * 16f , 60f , 20f ) , wants[i] , small );
            GUI.color = new Color( 1f , 1f , 1f , .25f );
            GUI.DrawTexture( new Rect( x + 58f , y + 57f + i * 16f , 80f , 4f ) , Texture2D.whiteTexture );
            GUI.color = Color.white;
            GUI.DrawTexture( new Rect( x + 58f , y + 57f + i * 16f , 80f * v5[i] , 4f ) , Texture2D.whiteTexture );
        }
    }

    public static Color ColorOf( Offer o )
    {
        switch ( o ) {
            case Offer.Flower:    return new Color( 1f , .35f , .7f );
            case Offer.Branch:    return new Color( .45f , .9f , .35f );
            case Offer.Ground:    return new Color( .9f , .8f , .3f );
            case Offer.Shallows:  return new Color( .3f , .9f , .9f );
            case Offer.RisingAir: return new Color( 1f , 1f , 1f );
            case Offer.Carrion:   return new Color( .7f , .1f , .1f );
            case Offer.Insects:   return new Color( .3f , .3f , .3f );
            case Offer.Cliff:     return new Color( .8f , .5f , .3f );
            case Offer.Trunk:     return new Color( .5f , .35f , .2f );
            default:              return new Color( .2f , .4f , 1f );
        }
    }

    // What the land offers , drawn when you select this. Press "What does this land offer?" to see it before you play.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color( 1f , 1f , 1f , .4f );
        Gizmos.DrawWireCube( transform.position , new Vector3( reach * 2f , 1f , reach * 2f ) );
        if ( Land == null ) return;
        foreach ( BirdPlace p in Land.places ) {
            Color c = ColorOf( p.offer );
            c.a = p.eats ? .25f + .75f * p.food : .15f;      // fades as it's eaten
            Gizmos.color = c;
            if ( p.offer == Offer.RisingAir ) Gizmos.DrawLine( p.pos , p.pos + Vector3.up * p.high );
            if ( p.radius > 0f ) Gizmos.DrawWireSphere( p.pos , p.radius ); else Gizmos.DrawSphere( p.pos , .35f );
        }
    }
}
}
