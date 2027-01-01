using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// The camera of the bird manager. It borrows the game's own camera , so everything looks and gets simpler with distance
// just as it does in the game , and hands it back when you stop.
//
//   BirdWatch.Follow( pick )     one bird
//   BirdWatch.Look( group )      a whole flock
//   BirdWatch.LookAtAll( kind )  everybody of that kind
//   BirdWatch.Stop()
//
// In the Game view: wheel = closer or further , right mouse button = go round.
[DefaultExecutionOrder( -1000 )]    // the birds pick their detail by where the camera is , so it's put there first
public class BirdWatch : MonoBehaviour
{
    enum On { Nothing , Bird , Group , Kind }

    static BirdWatch it;
    static On       on;
    static BirdPick pick;
    static string   kind;

    public static float distance = 8f , turn = 30f , tilt = 14f;
    public static bool  turnsWithIt = true;         // stay behind it. Off = it can turn round in front of you
    public static bool  goesRound   = false;        // slowly , by itself
    public static bool  wakesThem   = true;         // the flock of the bird you follow comes to life , as if you were near. You don't scare it

    public static bool     Watching => on != On.Nothing && it != null;
    public static bool     OneBird  => Watching && on == On.Bird;
    public static BirdPick Pick     => pick;
    public static BirdSpot Now      { get; private set; }

    Camera     cam;
    Vector3    at , ahead = Vector3.forward , place , slip , was;
    Quaternion facing = Quaternion.identity;
    Vector3    gamePlace;                       // where the game last had it
    Quaternion gameFacing;
    bool       fresh , posed;
    float      lost , count;
    readonly List<BirdGroup> groups = new List<BirdGroup>();

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    static void Forget() { it = null; on = On.Nothing; }

    static bool Begin( On what )
    {
        if ( !Application.isPlaying ) return false;
        if ( it == null ) {
            it = new GameObject( "Bird watch" ) { hideFlags = HideFlags.HideInHierarchy }.AddComponent<BirdWatch>();
            DontDestroyOnLoad( it.gameObject );
        }
        on = what;
        it.fresh = true;
        it.lost  = 0f;
        it.count = 0f;
        return true;
    }

    public static bool Follow( BirdPick p )
    {
        if ( p.host == null || !p.host.Where( p , out BirdSpot s ) || !Begin( On.Bird ) ) return false;
        pick     = p;
        Now      = s;
        distance = Mathf.Max( 1.2f , s.size * 4f );
        return true;
    }

    public static bool Look( BirdGroup g )
    {
        BirdPick p = BirdPick.Whole( g );
        if ( g.host == null || !g.host.Where( p , out BirdSpot s ) || !Begin( On.Group ) ) return false;
        pick     = p;
        Now      = s;
        distance = Mathf.Max( 4f , s.size * .9f );
        return true;
    }

    public static bool LookAtAll( string k )
    {
        if ( !Begin( On.Kind ) ) return false;
        kind = k;
        if ( !it.Everybody( out BirdSpot s ) ) { on = On.Nothing; return false; }
        Now      = s;
        distance = Mathf.Max( 6f , s.size * .8f );
        return true;
    }

    // Hands the camera back.
    public static void Stop()
    {
        if ( it != null && it.posed && it.cam != null ) it.cam.transform.SetPositionAndRotation( it.gamePlace , it.gameFacing );
        on = On.Nothing;
        if ( it != null ) it.posed = false;
    }

    // The bird nearest the middle of your view , out of the kinds that show.
    public static bool InTheMiddle( out BirdPick best )
    {
        best = new BirdPick();
        Camera c = Camera.main;
        if ( c == null ) return false;
        var groups = new List<BirdGroup>();
        var birds  = new List<BirdPick>();
        BirdManager.Groups( groups );
        float close = .4f;
        foreach ( BirdGroup g in groups ) {
            if ( !BirdManager.Shows( g.kind ) ) continue;
            float far = ( g.middle - c.transform.position ).magnitude - g.radius;
            if ( far > 600f || c.transform.InverseTransformPoint( g.middle ).z < -g.radius ) continue;
            birds.Clear();
            g.host.Birds( g.what , birds , 512 );
            foreach ( BirdPick p in birds ) {
                if ( !g.host.Where( p , out BirdSpot s ) ) continue;
                Vector3 v = c.WorldToViewportPoint( s.pos );
                if ( v.z < 0f ) continue;
                // in the middle counts most , then big on screen
                float d = new Vector2( ( v.x - .5f ) * c.aspect , v.y - .5f ).magnitude + .0006f * v.z / Mathf.Max( .2f , s.size );
                if ( d < close ) { close = d; best = p; }
            }
        }
        return best.host != null;
    }

    // Where the birds should think you're looking from. The game may have moved the camera again since.
    public static Vector3 Eye( Camera c )
    {
        if ( Watching && it.posed && c != null && c == it.cam ) return it.place;
        return c != null ? c.transform.position : Vector3.zero;
    }

    // Whose flock should come to life because you're looking at one of its birds.
    public static bool Wakes( out Vector3 near )
    {
        near = Now.pos;
        return wakesThem && OneBird;
    }

    bool Everybody( out BirdSpot s )
    {
        s = new BirdSpot { way = Vector3.forward , kind = kind };
        BirdManager.Groups( groups );
        Vector3 lo = Vector3.one * 1e9f , hi = -lo;
        foreach ( BirdGroup g in groups ) {
            if ( g.kind != kind ) continue;
            lo = Vector3.Min( lo , g.middle - Vector3.one * g.radius );
            hi = Vector3.Max( hi , g.middle + Vector3.one * g.radius );
        }
        if ( lo.x > hi.x ) return false;
        s.pos  = ( lo + hi ) * .5f;
        s.size = Mathf.Max( hi.x - lo.x , hi.z - lo.z );
        return true;
    }

    private void OnEnable()  { Camera.onPreCull += Last; }
    private void OnDisable() { Camera.onPreCull -= Last; }

    // The game moves its camera in FixedUpdate , Update and LateUpdate. Before each round of those it's put where we want it ,
    // and once more just before the picture is taken.
    private void Update()
    {
        if ( !Watching ) return;
        if ( posed ) Pose();
        if ( !Mouse() ) return;
        if ( Input.GetMouseButton( 1 ) ) { turn += Input.GetAxis( "Mouse X" ) * 4f; tilt = Mathf.Clamp( tilt - Input.GetAxis( "Mouse Y" ) * 3f , -80f , 85f ); }
        float wheel = Input.mouseScrollDelta.y;
        if ( wheel != 0f ) distance = Mathf.Clamp( distance * Mathf.Exp( -wheel * .12f ) , .3f , 4000f );
    }

    static bool Mouse() { Vector3 m = Input.mousePosition; return Application.isFocused && m.x >= 0f && m.y >= 0f && m.x <= Screen.width && m.y <= Screen.height; }

    private void LateUpdate()
    {
        if ( !Watching ) return;
        Camera main = Camera.main;
        if ( main == null ) return;
        if ( main != cam ) { cam = main; posed = false; }
        if ( !posed ) { gamePlace = cam.transform.position; gameFacing = cam.transform.rotation; }

        float dt = Mathf.Min( Time.unscaledDeltaTime , .1f );
        BirdSpot s = Now;
        bool any = true;
        if ( on != On.Kind ) any = pick.host.Where( pick , out s );
        else if ( ( count -= dt ) < 0f ) { count = .5f; any = Everybody( out s ); }

        if ( any ) { Now = s; lost = 0f; }
        else if ( ( lost += dt ) > 2f ) { Stop(); return; }            // eaten , or gone home. Look at the empty spot for a moment first

        if ( goesRound ) turn += dt * 14f;
        Vector3 way = new Vector3( Now.way.x , 0f , Now.way.z );
        if ( on == On.Bird && turnsWithIt && way.sqrMagnitude > .01f ) ahead = fresh ? way.normalized : Vector3.Slerp( ahead , way.normalized , 1f - Mathf.Exp( -dt * 1.6f ) );
        else if ( fresh ) ahead = on == On.Bird && way.sqrMagnitude > .01f ? way.normalized : Vector3.forward;
        // it keeps up with a bird exactly , and only smooths out jumps. A whole flock is followed softly
        if ( on == On.Bird ) {
            if ( fresh || ( at - Now.pos ).magnitude > distance * 6f + 40f ) slip = Vector3.zero;
            else if ( ( Now.pos - was ).magnitude > 1f + 90f * dt )         slip = at - Now.pos;
            slip *= Mathf.Exp( -dt * 5f );
            at    = Now.pos + slip;
        } else at = fresh ? Now.pos : Vector3.Lerp( at , Now.pos , 1f - Mathf.Exp( -dt * 3f ) );
        was   = Now.pos;
        fresh = false;

        float near = Mathf.Max( cam.nearClipPlane * 1.3f , on == On.Bird ? Now.size * .6f : 0f );
        Quaternion q = Quaternion.LookRotation( ahead , Vector3.up ) * Quaternion.Euler( tilt , turn , 0f );
        place = at - q * Vector3.forward * Mathf.Max( near , distance );
        place.y = Mathf.Max( place.y , Floor( place ) + Mathf.Min( .6f , distance * .2f ) + cam.nearClipPlane );
        Vector3 to = at - place;
        facing = to.sqrMagnitude > 1e-6f ? Quaternion.LookRotation( to , Vector3.up ) : q;
        posed  = true;
        cam.transform.SetPositionAndRotation( place , facing );
        OverallCameraManager.LeaveCameraThisFrame();
    }

    void Pose()
    {
        if ( cam == null ) return;
        Transform t = cam.transform;
        if ( ( t.position - place ).sqrMagnitude > 1e-6f || Quaternion.Angle( t.rotation , facing ) > .01f ) { gamePlace = t.position; gameFacing = t.rotation; }
        t.SetPositionAndRotation( place , facing );
    }

    void Last( Camera c ) { if ( posed && Watching && c == cam ) Pose(); }

    static float Floor( Vector3 p )
    {
        foreach ( Terrain t in Terrain.activeTerrains ) {
            Vector3 l = p - t.transform.position , size = t.terrainData.size;
            if ( l.x >= 0f && l.z >= 0f && l.x <= size.x && l.z <= size.z ) return t.transform.position.y + t.SampleHeight( p );
        }
        return -1e9f;
    }
}
}
