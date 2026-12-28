using System.Collections.Generic;
using UnityEngine;

// Landings , one after the other , to look at and to tune BirdSpeciesSO.landing with. Put it on an empty object and
// press Play ( or: Bird Island > Birds > Watch landings here ). It grows a crooked branch , sets a few birds on it , and
// from then on somebody comes in or somebody leaves , every time from another side , in another wind. Slows down for the
// moments that matter. Changes to the preset show on the next one.
public class BirdLandingPreview : MonoBehaviour
{
    public BirdSpeciesSO species;
    [Tooltip( "How many are sitting there already." )] [Range( 0 , 4 )]              public int   others = 2;
    [Tooltip( "How fast time goes while the feet touch and while they push off. 1 = no slow motion." )] [Range( .05f , 1 )] public float slowMotion = .17f;
    [Tooltip( "Lets the main camera follow whoever is moving." )]                    public bool  moveCamera = true;
    [Tooltip( "Seconds between one and the next." )]                                 public float sitSeconds = 3;
    [Tooltip( "How far below and above the perch it starts , in half wingspans." )]  public Vector2 height = new Vector2( -1.5f , 2.5f );
    [Tooltip( "Open ground instead of a branch: herons , geese and condors step or hop to a stop." )] public bool ground = false;
    [Tooltip( "The sea , with its waves if there is an ocean here: they ski in on their feet and run along it to get off." )] public bool water = false;
    [Tooltip( "Side = thrown over at the last moment , Miss = grabs at the branch and scrabbles , Round = pulls out and comes round again." )] public BirdTrouble whatHappens = BirdTrouble.Whatever;
    [Tooltip( "Try another way off than its own." )]                                 public bool  otherTakeOff = false;
    public BirdTakeOffKind takeOff = BirdTakeOffKind.Leap;
    [Tooltip( "How far the tip of the branch dips under a bird." )] [Range( 0 , .5f )] public float give = .16f;
    [Tooltip( "The most wind there can be." )]                                       public float wind = 5;

    private class One { public BirdBody body; public BirdLanding landing; public BirdLaunch launch; public float since; }
    private readonly List<One> _birds = new List<One>();
    private One _now;
    private BirdPerch _perch;
    private LivingBirds.CrestSea _sea;          // the game's own waves , if there is an ocean
    private float _wait = .5f , _half , _yaw , _yawTo;
    private Vector3 _look; private bool _looking;
    private Mesh _mesh; private Vector3[] _rest , _shown; private Vector3[] _bone;
    private const int SIDES = 8;

    private void Start()
    {
        if ( species == null ) species = Resources.Load<BirdSpeciesSO>( "DesignConfigs/BirdBodies/BarnOwl/BarnOwl" );
        if ( species == null ) { enabled = false; return; }
        _half = species.wingspan * .5f;
        if ( water ) ground = true;
        if ( water ) { _sea = LivingBirds.CrestSea.Shared; _perch = new BirdSea( transform.position , transform.position.y , ( x , z ) => _sea.real ? _sea.Height( x , z ) : transform.position.y ); }
        else if ( ground ) _perch = new BirdPerch( transform.position ); else Grow();
        for ( int i = 0; i < others; i++ ) {
            Vector3 at = Somewhere();
            if ( _perch.Space( at , _half , null ) < 1 ) continue;
            One o = Make();
            Vector3 way = _perch.Along( at );
            o.body.SitOn( _perch , at , ( way.sqrMagnitude < .1f ? transform.forward : new Vector3( way.z , 0 , -way.x ) ) * ( Random.value < .5f ? 1 : -1 ) );
        }
    }

    private void OnDisable() { Time.timeScale = 1; }

    private One Make()
    {
        One o = new One { body = new GameObject( species.name ).AddComponent<BirdBody>() };
        o.body.transform.SetParent( transform , false );
        o.body.species = species;
        _birds.Add( o );
        return o;
    }

    private Vector3 Somewhere()
    {
        BirdBranch b = _perch as BirdBranch;
        if ( b != null ) return b.Hold( b.Point( b.length * Random.Range( .4f , .9f ) ) );
        return _perch.Hold( transform.position + Quaternion.AngleAxis( Random.value * 360 , Vector3.up ) * Vector3.forward * ( Random.value * _half * 3 ) );
    }

    private void ComeIn()
    {
        float w = Random.value < .35f ? Random.Range( .5f , 1 ) * wind : Random.value * wind * .3f;
        _perch.wind  = Quaternion.AngleAxis( Random.value * 360 , Vector3.up ) * Vector3.forward * w;
        _perch.gusts = Random.Range( .3f , .8f );
        Vector3 from = Quaternion.AngleAxis( Random.value * 360 , Vector3.up ) * Vector3.forward;
        float   v    = species.cruiseSpeed * Random.Range( .72f , 1.12f );
        Vector3 spot = Somewhere() , at = spot + from * Mathf.Max( v * 1.8f , _half * 9 ) + Vector3.up * ( Random.Range( ground ? 1 : height.x , height.y ) * _half );
        One o = Make();
        o.landing = new BirdLanding { Habits = o.body.Habits };
        o.landing.Make( whatHappens );
        o.landing.Begin( species , at , Quaternion.AngleAxis( Random.Range( -20 , 20 ) , Vector3.up ) * -from * v , _perch , spot , 1 , ground );
        _now = o;
        Watch( -from );
    }

    private void Leave( One o , float hurry )
    {
        Vector3 way = Quaternion.AngleAxis( Random.value * 360 , Vector3.up ) * Vector3.forward;
        o.launch = new BirdLaunch(); o.since = 0; o.landing = null;
        if ( otherTakeOff ) o.launch.Begin( o.body , way , hurry , takeOff ); else o.launch.Begin( o.body , way , hurry );
        _now = o;
        Watch( way );
    }

    // from the side , and whichever side is nearer
    private void Watch( Vector3 way )
    {
        float a = Mathf.Atan2( way.x , way.z ) * Mathf.Rad2Deg , l = a + 65 , r = a - 65;
        _yawTo = Mathf.Abs( Mathf.DeltaAngle( _yaw , l ) ) < Mathf.Abs( Mathf.DeltaAngle( _yaw , r ) ) ? l : r;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if ( dt <= 0 ) return;
        if ( _sea != null ) {
            _sea.AskOnce( transform.position , transform.position.y , dt );
            if ( _sea.real ) ( (BirdSea)_perch ).level = _sea.wide.level;
        }
        _perch.Step( dt );

        bool slow = false;
        for ( int i = _birds.Count - 1; i >= 0; i-- ) {
            One o = _birds[i]; o.since += dt;
            if ( o.launch != null ) {
                o.body.SetPose( o.launch.Step( dt ) );
                if ( o == _now && ( o.launch.Air < .4f && ( o.launch.Kind != BirdTakeOffKind.Run || o.launch.Seconds % 1.6f < .8f ) ) ) slow = true;
                if ( o.launch.Seconds > 5 ) { Destroy( o.body.gameObject ); _birds.RemoveAt( i ); if ( o == _now ) _now = null; }
            } else if ( o.landing != null ) {
                bool was = o.landing.Touched;
                o.body.SetPose( o.landing.Step( dt ) );
                if ( o.landing.GaveUp ) { o.launch = new BirdLaunch(); o.launch.Begin( species , o.landing.Position , o.body.Pose.velocity , o.landing.Flat , 1 ); o.landing = null; o.since = 0; continue; }
                if ( o.landing.Touched && !was ) { o.since = 0; _wait = sitSeconds; }
                if ( o == _now && ( o.landing.Touched ? o.since < .9f : o.landing.TimeLeft < .6f || o.landing.Missed ) ) slow = true;
            }
        }
        Time.timeScale = Mathf.MoveTowards( Time.timeScale , slow ? slowMotion : 1 , Time.unscaledDeltaTime * ( slow ? 5 : 2 ) );

        bool busy = _now != null && _now.landing != null && !_now.landing.Touched;
        if ( !busy && ( _wait -= dt ) < 0 ) {
            _wait = sitSeconds;
            List<One> sitting = _birds.FindAll( o => o.launch == null );
            if ( sitting.Count > others ) Leave( _now != null && _now.launch == null && Random.value < .6f ? _now : sitting[Random.Range( 0 , sitting.Count )] , Random.value < .25f ? 1 : Random.Range( .1f , .5f ) );
            else ComeIn();
        }
        Bend();
    }

    private void LateUpdate()
    {
        Camera c = Camera.main;
        if ( !moveCamera || c == null || _now == null ) return;
        float dt = Time.unscaledDeltaTime;
        Vector3 at = _now.landing != null && !_now.landing.Touched ? Vector3.Lerp( _now.landing.Spot , _now.landing.Position , .7f * Mathf.Clamp01( _now.landing.TimeLeft ) ) : _now.launch != null ? Vector3.Lerp( _now.body.DrawnPosition , _perch.at , .3f ) : _now.body.DrawnPosition;
        if ( !_looking ) { _look = at; _yaw = _yawTo; _looking = true; }
        _look = Vector3.Lerp( _look , at , 1 - Mathf.Exp( -dt * 5 ) );
        _yaw  = Mathf.LerpAngle( _yaw , _yawTo , 1 - Mathf.Exp( -dt * 1.5f ) );
        float back = _half * 5 * 60 / Mathf.Max( 10 , c.fieldOfView ) * ( 1 + .1f * Vector3.Distance( at , _now.body.DrawnPosition ) / _half );
        c.transform.position = _look + Quaternion.AngleAxis( _yaw , Vector3.up ) * new Vector3( 0 , .16f , -1 ) * back;
        c.transform.LookAt( _look );
    }

    // ── a branch nobody would call straight ──
    private void Grow()
    {
        const int N = 28;
        float k = Mathf.Clamp( Mathf.Pow( _half , .8f ) * 1.75f , .3f , 2.4f ) , L = 4 * k;
        Vector3[] p = new Vector3[N + 1]; float[] r = new float[N + 1];
        float a = 0 , up = .15f , lump = 0; Vector3 at = Vector3.zero;
        for ( int i = 0; i <= N; i++ ) {
            float q = (float)i / N;
            p[i] = at; lump = lump * .55f + Random.Range( -.17f , .17f );
            r[i] = k * ( .10f * Mathf.Pow( 1 - q , .8f ) + .016f ) * ( 1 + lump );
            if ( i == 7 || i == 15 || i == 22 ) { a += Random.Range( .3f , .75f ) * ( Random.value < .5f ? -1 : 1 ); up += Random.Range( -.3f , .3f ); }
            a += Random.Range( -.07f , .07f ); up = Mathf.Clamp( up + Random.Range( -.08f , .08f ) + ( .12f - up ) * .05f , -.42f , .55f );
            at += new Vector3( Mathf.Cos( a ) * Mathf.Cos( up ) , Mathf.Sin( up ) , Mathf.Sin( a ) * Mathf.Cos( up ) ) * ( L / N );
        }
        Vector3 shift = transform.position - p[N * 2 / 3];
        for ( int i = 0; i <= N; i++ ) p[i] += shift;
        _perch = new BirdBranch( p , r ) { give = give * k , springy = 2.2f / Mathf.Sqrt( k ) };

        _rest = new Vector3[( N + 1 ) * SIDES]; _shown = new Vector3[_rest.Length]; _bone = new Vector3[_rest.Length];
        Color[] c = new Color[_rest.Length]; int[] t = new int[N * SIDES * 6]; int n = 0;
        for ( int i = 0; i <= N; i++ ) {
            Vector3 way = ( p[Mathf.Min( N , i + 1 )] - p[Mathf.Max( 0 , i - 1 )] ).normalized , x = Vector3.Cross( Vector3.up , way ).normalized , y = Vector3.Cross( way , x );
            for ( int j = 0; j < SIDES; j++ ) {
                float g = 2 * Mathf.PI * j / SIDES;
                int m = i * SIDES + j , o = i * SIDES + ( j + 1 ) % SIDES;
                _rest[m] = p[i] + ( x * Mathf.Cos( g ) + y * Mathf.Sin( g ) ) * r[i] - transform.position; _bone[m] = p[i];
                c[m] = new Color( .40f , .27f , .22f );
                if ( i == N ) continue;
                t[n++] = m; t[n++] = m + SIDES; t[n++] = o; t[n++] = o; t[n++] = m + SIDES; t[n++] = o + SIDES;
            }
        }
        _mesh = new Mesh { name = "Branch" };
        _mesh.vertices = _rest; _mesh.colors = c; _mesh.triangles = t; _mesh.RecalculateNormals(); _mesh.RecalculateBounds();
        GameObject go = new GameObject( "Branch" );
        go.transform.SetParent( transform , false );
        go.transform.rotation = Quaternion.identity;
        go.AddComponent<MeshFilter>().sharedMesh = _mesh;
        Shader s = Resources.Load<Shader>( "Shaders/BirdGarden/BirdGarden" );
        go.AddComponent<MeshRenderer>().sharedMaterial = new Material( s != null ? s : Shader.Find( "Diffuse" ) );
    }

    private void Bend()
    {
        if ( _mesh == null ) return;
        for ( int i = 0; i < _rest.Length; i++ ) _shown[i] = _rest[i] + ( i % SIDES == 0 ? _moved = _perch.Moved( _bone[i] ) : _moved );
        _mesh.vertices = _shown; _mesh.RecalculateNormals();
    }
    private Vector3 _moved;

    private void OnDrawGizmos() { Gizmos.DrawWireSphere( transform.position , .03f ); }
}
