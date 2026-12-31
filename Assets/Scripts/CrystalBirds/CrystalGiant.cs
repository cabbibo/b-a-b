using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;
using WrenUtils;

namespace CrystalBirds
{
// A very big bird on its way round a curve , with a crowd of small ones round it. The curve only says roughly where: what it does on the way is up to how it feels.
// It gets playful , and climbs , hangs there , and falls down the sky in one long swoop. It gets nosy , and comes over for a look at you , or down to the water until its
// wing tips nearly touch it. It gets tired , and sails. It is heavy: diving makes it fast , climbing costs it. Behind it comes a long tail of spines , along the way it flew.
//
// Get in behind it and its draft takes you along , through all of that. You can't catch the big one. The small ones you can.
//
// The curve is the Spline on this object: bend it with Unity's own spline tool. How high it is , is about how high they fly.
//
// Menu: Bird Island > Birds > Put giants on a curve here
[RequireComponent( typeof( SplineContainer ) )]
public class CrystalGiant : CrystalSky
{
    [Header( "The big ones" )]
    public CrystalBirdSO kind;
    [Range( 1 , 6 )] [Tooltip( "Spread evenly over the curve." )] public int giants = 2;
    [Tooltip( "From wing tip to wing tip , in meters." )] public float wingspan = 34f;
    public float speed = 17f;
    [Tooltip( "Wingbeats a second." )] public float beats = .22f;

    [Header( "What it is like" )]
    [Range( 0f , 2f )] [Tooltip( "Swoops , rolls , and long turns to one side and the other. 0: it just follows the curve." )] public float playful = 1f;
    [Range( 0f , 2f )] [Tooltip( "Comes over to look at you , goes down to skim the water , goes up in updrafts it passes." )] public float nosy = 1f;
    [Range( 0f , 2f )] [Tooltip( "Sails along with its wings out , for as long as it likes." )] public float tired = .6f;
    [Range( .3f , 2.5f )] [Tooltip( "How far it goes up , down and aside for all that , next to its own size." )] public float bigMoves = 1f;

    [Header( "Its tail" )]
    [Tooltip( "How long , in meters. 0: none." )] public float tail = 62f;
    [Range( 1 , 5 )] public int tails = 3;
    [Range( .2f , 4f )] public float spinesLong = 1f;
    [Range( 0f , 12f )] [Tooltip( "The small ones have one too , this long in meters. 0: none." )] public float crowdTail = 2.6f;

    [Header( "The crowd round each" )]
    public List<CrystalBirdSO> crowd = new List<CrystalBirdSO>();
    [Range( 0 , 60 )] public int howMany = 22;
    [Range( .1f , 3f )] public float crowdSize = .6f;

    [Header( "The draft behind it" )]
    [Tooltip( "How far back it goes , in meters." )] public float draftLength = 75f;
    [Tooltip( "How wide it is right behind the bird , and at the end." )] public Vector2 draftWide = new Vector2( 9f , 17f );
    [Tooltip( "How hard it brings you up to the giant's speed. 0: there is no draft." )] public float pulls = 1.6f;
    [Range( 0f , 1.2f )] [Tooltip( "How much of your weight it carries." )] public float carries = .8f;
    [Tooltip( "How hard it brings you back to the middle." )] public float centers = .35f;
    [Tooltip( "Slivers that show where it is." )] [Range( 0 , 160 )] public int slivers = 70;

    [System.NonSerialized] public bool youAreIn;     // the draft
    [System.NonSerialized] public float ridden;      // for how many seconds , this time

    // ── One of the big ones ─────────────────────────────────────────────────────────────────────
    public enum Doing { GoesAlong , Sails , Swoops , Skims , Corkscrews , LooksAtYou , TakesYouAlong , RidesTheAir , SwingsWide }
    class Big
    {
        public One o; public float s , luck;                     // s: how far along the curve
        public Vector3 vel , up = Vector3.up , pull; public float fast;
        public float play , nose , rest;                        // what it feels , 0 to 1 , always drifting
        public Doing act; public float t , T , side = 1f , deep = 1f , turned; public Updraft air; public float airY;
        public CrystalTail[] tail; public float feels;          // feels: how much is going on in it. Its tail shows it
        public readonly List<Vector3> past = new List<Vector3>(); public Vector3 now;       // where it flew , every meter and a half , the newest last
    }
    Big[] bigs = new Big[0]; System.Random dice; float Next() { return (float)dice.NextDouble(); }
    List<Color> colors = new List<Color>();

    // One of the small ones. They have better things to do than keep their place
    enum Small { KeepsUp , SurfsTheWing , GoesRoundTheTail , Chases , SwingsOut , RacesAhead }
    class Mate { public Small act; public float t , T , a , b; public int after; public CrystalTail tail; public Vector3 pull; }
    Mate[] mates = new Mate[0];
    readonly Dictionary<CrystalBirdSO , List<Color>> theirs = new Dictionary<CrystalBirdSO , List<Color>>();

    // ── The curve , a meter at a time
    Vector3[] road; float long1; double look; Vector3 middle; float reach;
    protected override Vector3 Middle { get { return road != null && road.Length > 0 ? middle : transform.position; } }
    protected override float Reach { get { return reach; } }

    void Read()
    {
        var c = GetComponent<SplineContainer>(); road = null; long1 = 0f; if ( c == null || c.Spline == null || c.Spline.Count < 2 ) return;
        const int N = 1200; var p = new Vector3[N + 1]; for ( int i = 0; i <= N; i++ ) p[i] = (Vector3)c.EvaluatePosition( i / (float)N );
        for ( int i = 0; i < N; i++ ) long1 += ( p[i + 1] - p[i] ).magnitude; if ( long1 < 10f ) { long1 = 0f; return; }
        int n = Mathf.Max( 8 , Mathf.CeilToInt( long1 / 2f ) ); road = new Vector3[n]; float at = 0f; int j = 0; Bounds b = new Bounds( p[0] , Vector3.zero );
        for ( int i = 0; i < n; i++ ) {
            float want = long1 * i / n; float l;
            while ( j < N - 1 && at + ( l = ( p[j + 1] - p[j] ).magnitude ) < want ) { at += l; j++; }
            road[i] = Vector3.Lerp( p[j] , p[j + 1] , ( want - at ) / Mathf.Max( 1e-4f , ( p[j + 1] - p[j] ).magnitude ) ); b.Encapsulate( road[i] );
        }
        middle = b.center; reach = b.extents.magnitude + wingspan * 2f;
    }
    Vector3 Road( float s )
    {
        int n = road.Length; float u = Mathf.Repeat( s / long1 , 1f ) * n; int i = (int)u % n; u -= Mathf.Floor( u );
        Vector3 a = road[( i + n - 1 ) % n] , b = road[i] , c = road[( i + 1 ) % n] , d = road[( i + 2 ) % n];
        return .5f * ( 2f * b + ( c - a ) * u + ( 2f * a - 5f * b + 4f * c - d ) * u * u + ( 3f * b - a - 3f * c + d ) * u * u * u );
    }
    float Nearest( Vector3 p ) { float best = 1e18f; int at = 0; for ( int i = 0; i < road.Length; i += 2 ) { float d = ( road[i] - p ).sqrMagnitude; if ( d < best ) { best = d; at = i; } } return long1 * at / road.Length; }

    protected override int Says()
    {
        // somebody may be bending it
        if ( road == null || !Application.isPlaying && Time.realtimeSinceStartup > look ) { look = Time.realtimeSinceStartup + .5; Read(); }
        unchecked { int h = ( kind != null ? kind.GetInstanceID() : 0 ) * 31 + giants; h = h * 31 + howMany + (int)( crowdSize * 1000f ) * 977 + (int)( wingspan * 100f ) * 131 + (int)( tail * 10f ) * 7 + tails * 3 + (int)( crowdTail * 100f ) * 17 + (int)( spinesLong * 100f ) * 19; foreach ( CrystalBirdSO q in crowd ) h = h * 31 + ( q != null ? q.GetInstanceID() : 0 ); return h * 31 + ( road != null ? 1 : 0 ); }
    }
    protected override void Make()
    {
        bigs = new Big[0]; mates = new Mate[0]; theirs.Clear(); if ( kind == null || road == null ) return;
        dice = new System.Random( 11 + giants ); colors = CrystalTail.Of( kind ); List<CrystalBirdSO> who = crowd.FindAll( q => q != null );
        bigs = new Big[giants];
        for ( int g = 0; g < giants; g++ ) {
            Big b = bigs[g] = new Big { o = Add( kind , wingspan / (float)( 2 * System.Math.Max( .4 , kind.halfWide ) ) , false ) , s = long1 * g / giants , luck = Next() , fast = speed , play = .3f + .5f * Next() , nose = Next() * .5f , rest = Next() * .4f };
            // it was on its way already
            float back = draftLength + tail + 40f; for ( float s = back; s > 0f; s -= 1.5f ) b.past.Add( Road( b.s - s ) );
            b.now = b.o.pos = Road( b.s ); b.vel = ( Road( b.s + 2f ) - b.now ).normalized * speed; b.T = 4f + 5f * Next();
            if ( tail > 0f ) {
                b.tail = new CrystalTail[tails];
                // the middle one is the longest , the others beside it
                for ( int k = 0; k < tails; k++ ) { int r = ( k + 1 ) / 2; b.tail[k] = new CrystalTail { length = tail * ( 1f - .24f * r ) , points = 32 , spines = Mathf.RoundToInt( 26 * ( 1f - .18f * r ) ) , spineLong = wingspan * .085f * spinesLong * ( 1f - .16f * r ) , sways = 1.5f + .5f * r , apart = ( k % 2 == 0 ? -1f : 1f ) * r * 1.5f , seed = g + k * .37f }; }
            }
        }
        if ( who.Count == 0 ) return;
        mates = new Mate[giants * howMany];
        for ( int i = 0; i < mates.Length; i++ ) {
            Add( who[i % who.Count] , crowdSize ); mates[i] = new Mate { T = 3f + 8f * Next() , a = Next() , b = Next() };
            if ( crowdTail > 0f ) mates[i].tail = new CrystalTail { length = crowdTail * ( .7f + .6f * Next() ) , points = 9 , spines = 6 , spineLong = crowdTail * .16f , sways = .8f , stiff = .02f , seed = i * .7f };
        }
    }

    // ── What it feels like doing ────────────────────────────────────────────────────────────────
    static float Toward( float x , float to , float dt , float slow ) { return x + ( to - x ) * Mathf.Min( 1f , dt / slow ); }
    void Feels( Big b , float dt , float near )
    {
        float t = (float)clock;
        b.play = Mathf.Clamp01( Toward( b.play , playful * ( .55f + .5f * Wave( t * .05f , b.luck ) + ( youAreIn ? .4f : 0f ) ) , dt , 14f ) );
        b.nose = Mathf.Clamp01( Toward( b.nose , nosy * ( .45f + .5f * Wave( t * .043f , b.luck + .4f ) + .6f * near ) , dt , 11f ) );
        b.rest = Mathf.Clamp01( Toward( b.rest , tired * ( .45f + .5f * Wave( t * .037f , b.luck + .8f ) ) , dt , 20f ) );
    }
    void Decides( Big b , float near )
    {
        Vector3 p = b.o.pos; float low = Mathf.Max( Ground( p.x , p.z ) , Ground( p.x + b.vel.x * 5f , p.z + b.vel.z * 5f ) ) , over = p.y - low; Doing was = b.act; b.t = 0f; b.side = Next() < .5f ? -1f : 1f; b.deep = .75f + .5f * Next(); b.turned = 0f; b.air = null;
        var w = new float[9];
        w[(int)Doing.GoesAlong]  = .35f;
        w[(int)Doing.Sails]      = b.rest;
        w[(int)Doing.SwingsWide] = .35f + .8f * b.play;
        w[(int)Doing.Swoops]     = .2f * playful + 2.1f * b.play;
        w[(int)Doing.Corkscrews] = Mathf.Max( 0f , 1.7f * b.play - .55f );
        w[(int)Doing.Skims]      = over < wingspan * 3.2f ? .15f * nosy + 1.1f * b.nose + .4f * b.play : 0f;
        w[(int)Doing.LooksAtYou] = youAreIn ? 0f : near * 2.6f * b.nose;
        w[(int)Doing.TakesYouAlong] = youAreIn && ridden > 2.5f ? 2.5f * playful : 0f;
        foreach ( Updraft u in Updraft.All ) if ( u != null && Flat( u.transform.position - p ).magnitude < wingspan * 4f + u.radius && p.y < u.Top - 10f ) { b.air = u; w[(int)Doing.RidesTheAir] = .5f * nosy + .9f * b.nose; break; }
        w[(int)was] *= .25f;                                    // not the same thing again
        float all1 = 0f; foreach ( float x in w ) all1 += x; float r = Next() * all1; int k = 0; while ( k < 8 && ( r -= w[k] ) > 0f ) k++;
        b.act = (Doing)k; float slow = Mathf.Sqrt( wingspan / 34f );
        switch ( b.act ) {
            case Doing.Sails:         b.T = 8f + 8f * Next(); b.rest *= .4f; break;
            case Doing.SwingsWide:    b.T = ( 10f + 4f * Next() ) * slow; b.play *= .85f; break;
            case Doing.Swoops:        b.T = ( 12.5f + 3f * Next() ) * slow; b.play *= .55f; b.rest += .15f; break;
            case Doing.Corkscrews:    b.T = 8.5f * slow; b.play *= .4f; b.rest += .3f; break;
            case Doing.Skims:         b.T = 11f + 6f * Next(); b.nose *= .5f; break;
            case Doing.LooksAtYou:    b.T = 7f + 6f * Next(); b.nose *= .55f; break;
            case Doing.TakesYouAlong: b.T = 14f; break;
            case Doing.RidesTheAir:   b.T = 34f; b.airY = p.y; b.nose *= .3f; break;
            default:                  b.T = 4f + 4f * Next(); break;
        }
    }
    static float S( float a , float b , float x ) { return Mathf.SmoothStep( 0f , 1f , Mathf.InverseLerp( a , b , x ) ); }

    // ── How it flies ────────────────────────────────────────────────────────────────────────────
    protected override void Fly( float dt )
    {
        if ( bigs.Length == 0 || road == null ) return; Vector3 you , go; bool here = You( out you , out go ) && Application.isPlaying;
        foreach ( Big b in bigs ) Flies( b , dt , here , you , go );
        if ( mates.Length > 0 ) Crowd( dt );
    }

    void Flies( Big b , float dt , bool here , Vector3 you , Vector3 yourGo )
    {
        One o = b.o; float t = (float)clock , W = wingspan * bigMoves; Vector3 p = b.now;
        float near = here ? Mathf.Clamp01( 1.4f - ( you - p ).magnitude / ( wingspan * 5f ) ) : 0f; Feels( b , dt , near );
        if ( ( b.t += dt ) > b.T ) Decides( b , near ); float u = Mathf.Clamp01( b.t / b.T ) , ends = S( 0f , .12f , u ) * S( 1f , .85f , u );

        // where along the curve it is , and where that goes
        Vector3 on = Road( b.s ) , along = ( Road( b.s + 3f ) - Road( b.s - 3f ) ).normalized; bool off1 = b.act == Doing.RidesTheAir && b.air != null;
        if ( !off1 ) b.s = Mathf.Repeat( b.s + ( Vector3.Dot( b.vel , along ) + Mathf.Clamp( Vector3.Dot( p - on , along ) , -40f , 40f ) * 1.5f ) * dt , long1 );
        float lead = b.fast * 1.7f + wingspan * .25f; Vector3 to = Road( b.s + lead ) , dir = ( Road( b.s + lead + 4f ) - Road( b.s + lead - 4f ) ).normalized , right = Vector3.Cross( Vector3.up , dir ).normalized;

        // it is never quite on it
        float x = Wave( t * .13f , b.luck ) * W * .45f , y = Wave( t * .19f , b.luck + .5f ) * W * .16f , work = 0f , shut = 0f , lookAt = 0f , feels = .15f * b.play; Vector3? roll = null; float low = -1e9f;
        switch ( b.act ) {
            case Doing.Sails:      y -= W * .30f * Mathf.Sin( Mathf.PI * u ); x += b.side * W * .5f * Mathf.Sin( Mathf.PI * u ); work = -.5f; break;
            case Doing.SwingsWide: x += b.side * W * 1.25f * Mathf.Sin( Mathf.PI * 2f * u ) * b.deep; y += W * .32f * Mathf.Sin( Mathf.PI * 4f * u ); feels = .4f; break;
            case Doing.Swoops: {
                // up , slower and slower , over the top , and down the sky. The speed of that carries it up again
                float up1 = S( 0f , .34f , u ) , down1 = S( .36f , .62f , u ) , back = S( .64f , .95f , u );
                y += W * b.deep * ( 1.15f * up1 - 2.25f * down1 + 1.10f * back + .28f * Mathf.Sin( Mathf.PI * S( .7f , 1f , u ) ) ); x += b.side * W * .75f * Mathf.Sin( Mathf.PI * 2f * S( .1f , .95f , u ) );
                work = 1.1f * ( 1f - S( .28f , .36f , u ) ) ; shut = .42f * S( .37f , .45f , u ) * S( .64f , .56f , u ); feels = S( .3f , .4f , u ) * S( .9f , .7f , u ); break; }
            case Doing.Corkscrews: {
                float a = u * Mathf.PI * 2f * 1.5f , r1 = W * .42f * ends; Vector2 c = new Vector2( Mathf.Sin( a ) * b.side , 1f - Mathf.Cos( a ) ) * r1; x += c.x; y += c.y;
                // its back looks to the middle of that all the way round
                roll = ( right * -Mathf.Sin( a ) * b.side + Vector3.up * Mathf.Cos( a ) ).normalized; if ( ends < .8f ) roll = Vector3.Slerp( Vector3.up , roll.Value , ends ).normalized; feels = ends; work = .4f; shut = .12f * ends; break; }
            case Doing.Skims:      low = wingspan * .24f; y -= W * 3.5f * ends; feels = .5f * ends; work = -.2f; break;
            case Doing.LooksAtYou: if ( here ) { Vector3 d = you - p; x += Mathf.Clamp( Vector3.Dot( d , right ) * .8f , -W * 1.7f , W * 1.7f ) * ends; y += Mathf.Clamp( d.y * .8f + W * .18f , -W * .9f , W * .9f ) * ends; lookAt = ends; feels = .35f; } break;
            case Doing.TakesYouAlong: x += b.side * W * .95f * Mathf.Sin( Mathf.PI * 4f * u ) * ends; y += W * .55f * Mathf.Sin( Mathf.PI * 2f * u + .6f ) * ends; feels = .6f; lookAt = .35f * Mathf.Max( 0f , Mathf.Sin( Mathf.PI * 6f * u ) ); break;
        }
        to += right * x + Vector3.up * y;
        if ( off1 ) {
            // round and round in it , and out at the top
            Vector3 c = Flat( p - b.air.transform.position ); float R = Mathf.Max( wingspan * .95f , b.air.radius * .9f ) , d = c.magnitude; Vector3 o1 = d > .1f ? c / d : Vector3.right , round = Vector3.Cross( Vector3.up , o1 ) * b.side;
            to = p + round * lead + o1 * Mathf.Clamp( ( R - d ) * .9f , -lead * 1.6f , lead ); to.y = p.y + ( d < R * 1.6f ? b.air.rises * .55f : 0f ) * 1.7f; if ( d < R * 1.8f ) b.turned += b.fast / Mathf.Max( R , d ) * dt;
            work = -.6f; feels = .3f; if ( b.turned > Mathf.PI * 4.5f || p.y > b.air.Top - 6f || b.t > b.T - .1f ) { b.act = Doing.GoesAlong; b.t = 0f; b.T = 9f; b.s = Nearest( p + b.vel * 2f ); }
        }

        // the land and the sea are still there
        float floor = -1e9f; for ( int i = 0; i < 5; i++ ) { Vector3 q = p + b.vel * ( .75f * i ); floor = Mathf.Max( floor , Ground( q.x , q.z ) ); } float room = low > 0f ? low : wingspan * .5f;
        to.y = Mathf.Max( to.y , floor + room );
        Vector3 want = ( to - p ).normalized;
        // heavy: down is fast , up is slow , and its wings make up the rest
        float climbs = b.vel.y / Mathf.Max( 1f , b.fast ); b.fast += ( -9.8f * .5f * climbs + ( speed * ( b.act == Doing.LooksAtYou ? .9f : 1f ) - b.fast ) * .32f ) * dt; b.fast = Mathf.Clamp( b.fast , speed * .62f , speed * 2f );
        float hard = 5.5f + b.fast * b.fast / ( wingspan * .95f ); Vector3 pull = Vector3.ClampMagnitude( ( want * b.fast - b.vel ) * 1.5f , hard ); if ( p.y < floor + room * .8f ) pull.y = Mathf.Max( pull.y , hard );
        b.pull = Vector3.Lerp( b.pull , pull , 1f - Mathf.Exp( -dt * 3.2f ) );       // it takes a moment for that much bird to change its mind
        b.vel += b.pull * dt; if ( b.vel.sqrMagnitude > .01f ) b.vel = b.vel.normalized * Mathf.Lerp( b.vel.magnitude , b.fast , dt * 2f ); p += b.vel * dt; b.now = p;
        Vector3 last = b.past[b.past.Count - 1]; if ( ( p - last ).sqrMagnitude > 2.25f ) { b.past.Add( p ); int keep = (int)( ( draftLength + tail + 60f ) / 1.5f ); if ( b.past.Count > keep + 60 ) b.past.RemoveRange( 0 , 60 ); }

        // it leans into its turns , starts to before it is there , and its nose goes first
        Vector3 f = ( b.vel.normalized * 6f + b.pull * .16f ).normalized , side = b.pull - f * Vector3.Dot( b.pull , f ); Vector3 upTo = roll ?? ( Vector3.up * 8.5f + side * 1.5f ).normalized;
        b.up = Vector3.Slerp( b.up , upTo , 1f - Mathf.Exp( -dt * ( roll != null ? 3.6f : 1.9f ) ) ).normalized; o.fwd = Vector3.Slerp( o.fwd , f , 1f - Mathf.Exp( -dt * 4f ) ).normalized; o.up = b.up;
        // slow beats when it climbs or has to catch up , each one lifts it a little. Down it shuts them half
        float needs = Mathf.Clamp01( .30f + work + climbs * 2.4f + ( speed - b.fast ) * .16f + .35f * Mathf.Max( 0f , Wave( t * .21f , b.luck * 3f ) ) ); o.beat = Mathf.Lerp( o.beat , needs , dt * 1.6f ); o.phase += dt * beats * ( .75f + .9f * needs ); o.shut = Mathf.Lerp( o.shut , shut , dt * 2.2f );
        o.pos = p + b.up * ( -Mathf.Cos( o.phase * Mathf.PI * 2f ) * o.beat * wingspan * .022f );
        float turns = 0f; if ( here && ( lookAt > 0f || near > .55f ) ) { Vector3 d = Quaternion.Inverse( Quaternion.LookRotation( o.fwd , o.up ) ) * ( you - p ); turns = Mathf.Clamp( Mathf.Atan2( d.x , Mathf.Max( .1f , d.z ) ) , -1f , 1f ) * Mathf.Max( lookAt , near * .6f ); } else turns = .7f * Mathf.Clamp( Wave( t * .23f , b.luck * 7f ) * 1.6f , -1f , 1f ) * b.nose;
        o.look = Mathf.Lerp( o.look , turns , dt * 2f ); b.feels = Mathf.Lerp( b.feels , feels , dt * 1.5f );
        if ( b.tail != null ) for ( int k = 0; k < b.tail.Length; k++ ) {
            int r = ( k + 1 ) / 2; float sd = k == 0 ? 0f : k % 2 == 0 ? 1f : -1f; Vector3 rt = Vector3.Cross( o.up , o.fwd );
            b.tail[k].flares = b.feels; b.tail[k].Step( o.pos - o.fwd * ( (float)kind.halfLong * o.size * .62f ) + rt * ( sd * r * wingspan * .035f ) , ( -o.fwd + rt * sd * r * .16f ).normalized , o.up , dt );
        }
    }
    static Vector3 Flat( Vector3 v ) { v.y = 0f; return v; }

    // ── The small ones ──────────────────────────────────────────────────────────────────────────
    void Crowd( float dt )
    {
        int from = bigs.Length; float t = (float)clock;
        for ( int i = 0; i < mates.Length; i++ ) {
            One o = all[from + i]; Mate m = mates[i]; int n = i % howMany , first = i - n; Big big = bigs[i / howMany]; One B = big.o; float l = o.luck , l2 = Mathf.Repeat( l * 7.13f , 1f );
            if ( ( m.t += dt ) > m.T ) {
                m.t = 0f; m.a = Next(); m.b = Next(); float r = Next();
                m.act = r < .30f ? Small.KeepsUp : r < .46f ? Small.SurfsTheWing : r < .62f ? Small.GoesRoundTheTail : r < .77f ? Small.Chases : r < .90f ? Small.SwingsOut : Small.RacesAhead;
                m.T = ( m.act == Small.SurfsTheWing ? 7f : m.act == Small.GoesRoundTheTail ? 8f : 5f ) + 5f * Next(); m.after = first + (int)( Next() * .999f * howMany ); if ( m.after == i ) m.after = first + ( n + 1 ) % howMany;
            }
            Quaternion q = Quaternion.LookRotation( B.fwd , B.up ); float u = m.t / m.T , ends = S( 0f , .2f , u ) * S( 1f , .8f , u ) , quick = 1f; Vector3 go = big.vel , to;
            // each has its place in a big ring round it , more of them behind. When it dives they open like a hand , and close again after
            float a = n * 2.39996f + Wave( t * .16f , l ) * .9f , R = wingspan * ( .40f + .34f * l2 + .10f * Wave( t * .3f , l2 ) ) * ( 1f + .55f * big.feels );
            Vector3 place = new Vector3( Mathf.Cos( a ) * R , Mathf.Sin( a ) * R * .5f + wingspan * .07f , -wingspan * ( .75f * l - .22f ) + wingspan * .16f * Wave( t * .23f , l * 3f ) ); to = B.pos + q * place;
            switch ( m.act ) {
                case Small.SurfsTheWing: {      // in the air that comes up off a wing tip , in a row
                    float sd = m.a < .5f ? -1f : 1f , row = .4f + 3.2f * m.b; to = Vector3.Lerp( to , B.pos + q * new Vector3( sd * wingspan * ( .50f + .035f * row ) , wingspan * ( .03f + .05f * Mathf.Sin( t * 1.3f + l * 9f ) ) , -wingspan * ( .04f + .055f * row ) ) , ends ); quick = 1.3f; break; }
                case Small.GoesRoundTheTail: {  // down the length of it in a screw , and back up the other way
                    if ( big.tail == null || !big.tail[0].Has ) break; float k = .06f + .8f * Mathf.PingPong( u * 2f , 1f ) , c = t * 2.6f * ( m.a < .5f ? -1f : 1f ) + l * 6.28f; Vector3 z , y , p = big.tail[0].At( k , out z , out y ) , x = Vector3.Cross( y , z );
                    to = Vector3.Lerp( to , p + ( x * Mathf.Cos( c ) + y * Mathf.Sin( c ) ) * ( wingspan * .10f * ( 1.15f - .5f * k ) + 1.2f ) , ends ); quick = 1.6f; break; }
                case Small.Chases: {
                    One e = all[from + m.after]; if ( e.away > 0f || ( e.pos - o.pos ).sqrMagnitude > wingspan * wingspan * 1.5f ) { m.t = m.T; break; } to = e.pos - e.fwd * 1.6f + Vector3.up * Mathf.Sin( t * 3f + l * 9f ) * .8f; go = e.vel; quick = 1.9f; break; }
                case Small.SwingsOut: {         // away in a long loop , over the top , and in again on the other side
                    float c = u * Mathf.PI * 2f , sd = m.a < .5f ? -1f : 1f; to = B.pos + q * ( place + new Vector3( sd * Mathf.Sin( c * .5f ) * wingspan * ( .7f + .6f * m.b ) , Mathf.Sin( c ) * wingspan * .42f , Mathf.Sin( c * .5f + .6f ) * wingspan * .3f ) ); quick = 1.2f; break; }
                case Small.RacesAhead: to = Vector3.Lerp( to , B.pos + q * new Vector3( Wave( t * .9f , l ) * wingspan * .22f , wingspan * ( .05f + .10f * Wave( t * 1.1f , l2 ) ) , wingspan * ( .42f + .35f * m.b ) ) , ends ); quick = 1.5f; break;
            }
            if ( o.vel == Vector3.zero || ( o.pos - to ).sqrMagnitude > 9f * wingspan * wingspan ) { o.pos = to; o.vel = go; Jump( o ); if ( m.tail != null ) m.tail.Again(); }
            // it flies there. So when the big one turns they swing out , and come after it
            Vector3 pull = ( to - o.pos ) * 2.2f * quick + ( go - o.vel ) * 1.9f; pull = Vector3.ClampMagnitude( pull , 34f * quick ); m.pull = Vector3.Lerp( m.pull , pull , 1f - Mathf.Exp( -dt * 9f ) );
            o.vel = Vector3.ClampMagnitude( o.vel + m.pull * dt , big.fast + 16f ); o.pos += o.vel * dt; float under = Ground( o.pos.x , o.pos.z ) + 1.2f; if ( o.pos.y < under ) { o.pos.y = under; if ( o.vel.y < 0f ) o.vel.y *= -.3f; }
            o.fwd = o.vel.sqrMagnitude > .1f ? o.vel.normalized : B.fwd; Vector3 side = m.pull - o.fwd * Vector3.Dot( m.pull , o.fwd ); o.up = Vector3.Slerp( o.up , ( Vector3.up * 9.5f + side ).normalized , dt * 6f );
            float needs = Mathf.Clamp01( .55f + m.pull.y * .05f + Vector3.Dot( m.pull , o.fwd ) * .05f + ( Wave( t * .8f , l * 5f ) > .4f ? -.6f : .25f ) ); o.phase += dt * ( 2.2f + l * 1.2f + 1.2f * needs ); o.beat = Mathf.Lerp( o.beat , needs , dt * 5f ); o.shut = Mathf.Lerp( o.shut , Mathf.Clamp01( -o.fwd.y * 1.2f - .3f ) * .5f , dt * 5f );
            if ( m.tail != null ) m.tail.Step( o.pos - o.fwd * ( (float)o.q.halfLong * o.size * .6f ) , -o.fwd , o.up , dt );
        }
    }

    // ── The draft ───────────────────────────────────────────────────────────────────────────────
    // where it was , that many meters back along the way it flew
    Vector3 Was( Big b , float back )
    {
        float first = ( b.now - b.past[b.past.Count - 1] ).magnitude; if ( back <= first ) return Vector3.Lerp( b.now , b.past[b.past.Count - 1] , first > .01f ? back / first : 1f );
        float k = ( back - first ) / 1.5f; int i = b.past.Count - 1 - (int)k; float f = k - (int)k; if ( i < 1 ) return b.past[0]; return Vector3.Lerp( b.past[i] , b.past[i - 1] , f );
    }
    // how far in you are , 0 to 1 , what the way back to the middle is , and how the way bends there
    float In( Big b , Vector3 at , out Vector3 middle1 , out Vector3 along , out Vector3 bends )
    {
        middle1 = b.now; along = b.o.fwd; bends = Vector3.zero; float best = 1e9f , back = 0f , near1 = wingspan * .18f;
        for ( int i = 0; i <= 30; i++ ) { float d1 = near1 + draftLength * i / 30f; Vector3 p = Was( b , d1 ); float d = ( p - at ).sqrMagnitude; if ( d < best ) { best = d; back = d1; middle1 = p; } }
        Vector3 a1 = Was( b , Mathf.Max( 0f , back - 5f ) ) , c1 = Was( b , back + 5f ); along = ( a1 - c1 ).normalized; bends = ( a1 + c1 - middle1 * 2f ) / 25f; Vector3 off = at - middle1; float z = Vector3.Dot( off , along ); off -= along * z; middle1 += along * z;
        float k = Mathf.Clamp01( ( back - near1 ) / draftLength ) , w = Mathf.Lerp( draftWide.x , draftWide.y , k );
        return Mathf.Clamp01( ( 1f - off.magnitude / w ) * 2.5f ) * Mathf.Clamp01( ( 1f - k ) * 4f ) * ( Mathf.Abs( z ) > draftLength / 12f ? 0f : 1f );
    }
    void FixedUpdate()
    {
        if ( !Application.isPlaying || road == null || bigs.Length == 0 || pulls <= 0f ) { youAreIn = false; ridden = 0f; return; }
        if ( God.instance == null || God.wren == null || God.wren.physics == null || God.wren.physics.rb == null || God.wren.state.onGround ) { youAreIn = false; ridden = 0f; return; }
        Rigidbody rb = God.wren.physics.rb; float best = 0f , fast = speed; Vector3 mid = Vector3.zero , along = Vector3.forward , bends = Vector3.zero; Vector3 at = God.wren.transform.position;
        foreach ( Big b in bigs ) { if ( ( b.now - at ).sqrMagnitude > ( draftLength + wingspan ) * ( draftLength + wingspan ) * 1.5f ) continue; Vector3 m , a , c; float k = In( b , at , out m , out a , out c ); if ( k > best ) { best = k; mid = m; along = a; bends = c; fast = b.fast; } }
        youAreIn = best > .05f; ridden = youAreIn ? ridden + Time.fixedDeltaTime : 0f; if ( !youAreIn ) return;
        Vector3 v = rb.velocity; float ahead = Vector3.Dot( v , along ) , slow = fast * 1.12f - ahead;        // a little faster than it , so you do catch up
        Vector3 off = mid - at , aside = v - along * ahead;
        Vector3 f = along * Mathf.Clamp( slow * pulls , -4f , 30f ) + off * centers * pulls * 2f - aside * centers * 1.2f + Vector3.ClampMagnitude( bends * ahead * ahead , 14f ) * .8f       // and round its bends with it
                  - ( God.wren.physics.leftWingGravityForce + God.wren.physics.rightWingGravityForce ) * carries;       // the wren has its own weight , one half on each wing
        God.wren.physics.AddForce( f * best * rb.mass );
    }

    protected override void Also( CrystalBirdDraw d , float dt )
    {
        if ( road == null || kind == null ) return; float t = (float)clock;
        foreach ( Big b in bigs ) if ( b.tail != null ) foreach ( CrystalTail k in b.tail ) k.Draw( d , colors , kind.lines , 1f , true );
        for ( int i = 0; i < mates.Length; i++ ) {
            One o = all[bigs.Length + i]; if ( mates[i].tail == null || o.drawn < .05f || o.fresh ) continue; List<Color> c; if ( !theirs.TryGetValue( o.q , out c ) ) theirs[o.q] = c = CrystalTail.Of( o.q );
            mates[i].tail.Draw( d , c , o.q.lines , o.drawn , false );
        }
        if ( slivers == 0 || pulls <= 0f ) return;
        foreach ( Big big in bigs ) {
            for ( int i = 0; i < slivers; i++ ) {
                // they come off the wings and wind round the draft , all the way to its end
                float l = Mathf.Repeat( i * .618034f , 1f ) , k = Mathf.Repeat( l + t * .16f , 1f ) , b = wingspan * .18f + k * draftLength , w = Mathf.Lerp( draftWide.x , draftWide.y , k ) , a = i * 2.39996f + t * .9f + k * 5f;
                float size = .9f * Mathf.Sin( Mathf.PI * Mathf.Clamp01( k * 1.02f ) ); if ( size < .05f ) continue;
                Vector3 p = Was( big , b ) , f = ( Was( big , Mathf.Max( 0f , b - 3f ) ) - Was( big , b + 3f ) ).normalized , r = Vector3.Cross( Vector3.up , f ).normalized , u = Vector3.Cross( f , r );
                d.Chip( p + ( r * Mathf.Cos( a ) + u * Mathf.Sin( a ) ) * w , f + ( u * Mathf.Cos( a ) - r * Mathf.Sin( a ) ) * .35f , r * Mathf.Cos( a ) + u * Mathf.Sin( a ) , size , AIR , LINE );
            }
        }
    }

    // what it is doing , in words , for whoever looks at it
    public string Says( int g ) { return g < bigs.Length ? bigs[g].act.ToString() : ""; }
    internal Vector3 Flying( int g , out float fast ) { fast = bigs[g].fast; return bigs[g].now; }

    void OnDrawGizmosSelected() { if ( road == null ) return; Gizmos.color = new Color( 1f , .8f , .4f ); for ( int i = 0; i < road.Length; i++ ) Gizmos.DrawLine( road[i] , road[( i + 1 ) % road.Length] ); }
}
}
