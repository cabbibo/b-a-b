using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Steps and draws every BirdBody. Makes itself when the first bird appears, so nothing needs placing.
// Birds of one species at one level of detail go out together: a hundred ravens is a handful of draws.
public class BirdBodyRenderer : MonoBehaviour
{
    // How big a bird is on screen ( wingspan over screen height ) before it gets the finer shape.
    public static float nearSize = .22f , midSize = .045f;
    // Below this it isn't drawn at all.
    public static float farSize = .0016f;

    private const int BATCH = 400;

    private static BirdBodyRenderer _it;
    private static bool _quitting;
    private static readonly List<BirdBody> _birds = new List<BirdBody>();

    private class Batch
    {
        public int n;
        public readonly Matrix4x4[] matrix = new Matrix4x4[BATCH];
        public readonly Vector4[] beat = new Vector4[BATCH] , body = new Vector4[BATCH] , stand = new Vector4[BATCH] , more = new Vector4[BATCH] , land = new Vector4[BATCH] , step = new Vector4[BATCH] , odd = new Vector4[BATCH] , feet = new Vector4[BATCH];
        public Vector4[] lag , trailA , trailB , trailC;                // only for species that follow: BirdFlow.cs
    }

    private class Kind
    {
        public BirdSpeciesSO species;
        public BirdShape shape;
        public Material  solid , blur;
        public int       version = -1;
        public Batch[]   whole , bodies , wings;        // per level: all of it , body only , see-through wings
    }

    private readonly Dictionary<BirdSpeciesSO , Kind> _kinds = new Dictionary<BirdSpeciesSO , Kind>();
    private MaterialPropertyBlock _block;

    private static readonly int _Beat  = Shader.PropertyToID( "_BirdBeat" )  , _Body = Shader.PropertyToID( "_BirdBody" ) ,
                                _Stand = Shader.PropertyToID( "_BirdStand" ) , _More  = Shader.PropertyToID( "_BirdMore" ) ,
                                _Land  = Shader.PropertyToID( "_BirdLand" )  , _Step = Shader.PropertyToID( "_BirdStep" ) ,
                                _Odd   = Shader.PropertyToID( "_BirdOdd" )   , _Feet = Shader.PropertyToID( "_BirdFeet" ) ,
                                _Lag   = Shader.PropertyToID( "_BirdLag" )   , _TrailA = Shader.PropertyToID( "_BirdTrailA" ) , _TrailB = Shader.PropertyToID( "_BirdTrailB" ) , _TrailC = Shader.PropertyToID( "_BirdTrailC" );

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    private static void Forget() { _birds.Clear(); _it = null; _quitting = false; }

    internal static void Add( BirdBody b )
    {
        if ( _quitting || !Application.isPlaying ) return;
        if ( !_birds.Contains( b ) ) _birds.Add( b );
        if ( _it != null ) return;
        var go = new GameObject( "Bird Bodies" );
        DontDestroyOnLoad( go );
        _it = go.AddComponent<BirdBodyRenderer>();
    }

    internal static void Remove( BirdBody b ) { _birds.Remove( b ); }

    private void Awake()             { _block = new MaterialPropertyBlock(); }
    private void OnApplicationQuit() { _quitting = true; }

    private void OnDestroy()
    {
        foreach ( Kind k in _kinds.Values ) {
            if ( k.shape != null ) k.shape.Destroy();
            if ( k.solid != null ) Destroy( k.solid );
            if ( k.blur  != null ) Destroy( k.blur );
        }
        if ( _it == this ) _it = null;
    }

    private Kind Get( BirdSpeciesSO s )
    {
        Kind k;
        if ( !_kinds.TryGetValue( s , out k ) ) {
            k = new Kind { species = s , shape = BirdShape.Load( s ) };
            _kinds[s] = k;                      // remembered even when it fails, so it only complains once
            if ( k.shape == null || s.material == null ) {
                Debug.LogWarning( "[BirdBody] " + s.name + " needs a shape ( or My Mesh ) and a material." , s );
                k.shape = null;
                return k;
            }
            k.solid = new Material( s.material );
            if ( s.blurMaterial != null ) k.blur = new Material( s.blurMaterial );
            int n = k.shape.levels.Length;
            k.whole = new Batch[n]; k.bodies = new Batch[n]; k.wings = new Batch[n];
        }
        if ( k.shape != null && k.version != s.version ) {
            k.version = s.version;
            s.Apply( k.solid );
            if ( k.blur != null ) s.Apply( k.blur );
        }
        return k;
    }

    // After every brain has had its Update.
    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        Camera cam = Camera.main;
        Vector3 eye = LivingBirds.BirdWatch.Eye( cam );
        float lens  = cam != null ? 2f * Mathf.Tan( cam.fieldOfView * .5f * Mathf.Deg2Rad ) : 1f;
        // Light machines drop to the simpler shapes sooner
        float detail = Mathf.Lerp( .35f , 1f , PerfController.detail );

        for ( int i = _birds.Count - 1; i >= 0; i-- ) {
            BirdBody b = _birds[i];
            if ( b == null ) { _birds.RemoveAt( i ); continue; }
            if ( !b.Ready ) continue;
            Kind k = Get( b.species );
            if ( k.shape == null ) continue;
            if ( dt > 0 ) b.Step( dt );
            if ( b.hidden ) { b.splashes.Clear(); continue; }
            if ( BirdSpray.on && b.splashes.Count > 0 ) BirdSpray.Take( b );

            float size = b.species.wingspan * b.scale;
            if ( size <= 0 ) continue;
            float seen = cam == null ? 1 : size / ( Mathf.Max( .01f , Vector3.Distance( eye , b.DrawnPosition ) ) * lens ) * detail;
            if ( seen < farSize ) continue;
            seen = LivingBirds.BirdManager.Seen( seen );                // the bird manager can ask for one level of detail
            if ( dt > 0 ) { b.Follow( dt , b.drawnAt < Time.frameCount - 1 ); b.drawnAt = Time.frameCount; }
            if ( BirdCrystals.look != CrystalLook.Off && BirdCrystals.Take( b , seen , dt ) ) continue;       // the same bird , made of crystals
            if ( FeatherBirds.Take( b , seen , dt ) ) continue;         // made of separate feathers , like yours
            int top = k.shape.levels.Length - 1;
            int level = Mathf.Min( top , seen > nearSize ? 0 : seen > midSize ? 1 : 2 );

            bool blurred = k.blur != null && b.species.blurCopies > 0 && b.beat.y > .35f && level < 2;
            if ( !blurred ) { Put( k , k.whole , level , b , b.beat , b.more , 0 ); continue; }

            Put( k , k.bodies , level , b , b.beat , b.more , 1 );
            int copies = level == 0 ? b.species.blurCopies : Mathf.Max( 2 , b.species.blurCopies / 2 );
            float step = b.species.blurStep * b.species.blurCopies / copies;
            for ( int c = 0; c < copies; c++ ) {
                Vector4 beat = b.beat , more = b.more;
                beat.x -= c * step;
                more.y  = b.species.blurAlpha * ( 1 - (float)c / copies * .6f ) * ( level == 0 ? 1f : 1.4f );
                Put( k , k.wings , level , b , beat , more , 2 );
            }
        }

        if ( BirdCrystals.look != CrystalLook.Off ) BirdCrystals.SendAll();
        FeatherBirds.SendAll( dt );

        foreach ( Kind k in _kinds.Values ) {
            if ( k.shape == null ) continue;
            for ( int l = 0; l < k.shape.levels.Length; l++ ) {
                Send( k , k.whole[l]  , l , 0 );
                Send( k , k.bodies[l] , l , 1 );
                Send( k , k.wings[l]  , l , 2 );
            }
        }
    }

    private void Put( Kind k , Batch[] into , int level , BirdBody b , Vector4 beat , Vector4 more , int what )
    {
        Batch t = into[level] ?? ( into[level] = new Batch() );
        if ( t.n == BATCH ) Send( k , t , level , what );
        t.matrix[t.n] = b.matrix; t.beat[t.n] = beat; t.body[t.n] = b.body; t.stand[t.n] = b.stand; t.more[t.n] = more; t.land[t.n] = b.land; t.step[t.n] = b.step; t.odd[t.n] = b.odd; t.feet[t.n] = b.feet;
        if ( b.Follows ) {
            if ( t.lag == null ) { t.lag = new Vector4[BATCH]; t.trailA = new Vector4[BATCH]; t.trailB = new Vector4[BATCH]; t.trailC = new Vector4[BATCH]; }
            t.lag[t.n] = b.lag; t.trailA[t.n] = b.trailA; t.trailB[t.n] = b.trailB; t.trailC[t.n] = b.trailC;
        }
        t.n++;
    }

    private void Send( Kind k , Batch t , int level , int what )
    {
        if ( t == null || t.n == 0 ) return;
        _block.Clear();
        _block.SetVectorArray( _Beat  , t.beat );
        _block.SetVectorArray( _Body  , t.body );
        _block.SetVectorArray( _Stand , t.stand );
        _block.SetVectorArray( _More  , t.more );
        _block.SetVectorArray( _Land  , t.land );
        _block.SetVectorArray( _Step  , t.step );
        _block.SetVectorArray( _Odd   , t.odd );
        _block.SetVectorArray( _Feet  , t.feet );
        if ( t.lag != null ) {
            _block.SetVectorArray( _Lag    , t.lag );
            _block.SetVectorArray( _TrailA , t.trailA );
            _block.SetVectorArray( _TrailB , t.trailB );
            _block.SetVectorArray( _TrailC , t.trailC );
        }
        Mesh mesh = k.shape.levels[level];
        // the last level is too small to be worth a shadow
        ShadowCastingMode shadow = what == 2 || level == 2 ? ShadowCastingMode.Off : ShadowCastingMode.TwoSided;
        if ( what != 2 ) Graphics.DrawMeshInstanced( mesh , 0 , k.solid , t.matrix , t.n , _block , shadow , true , 0 , null , LightProbeUsage.Off );
        if ( what != 1 ) Graphics.DrawMeshInstanced( mesh , 1 , what == 2 ? k.blur : k.solid , t.matrix , t.n , _block , shadow , true , 0 , null , LightProbeUsage.Off );
        t.n = 0;
    }
}
