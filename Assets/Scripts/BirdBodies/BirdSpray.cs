using UnityEngine;

// What feet and breasts do to the water: drops thrown up and left behind , and foam where they were. The body says
// where and how hard ( BirdBody.splashes ) , BirdBodyRenderer passes it on , this draws it for all of them at once.
// Nothing to set up. Switch it off with BirdSpray.on = false if the game has its own splashes , and read body.splashes.
public class BirdSpray : MonoBehaviour
{
    public static bool on = true;

    private static BirdSpray _it;
    private ParticleSystem _drops , _foam;

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    private static void Forget() { _it = null; on = true; }

    public static void Take( BirdBody body )
    {
        if ( _it == null ) {
            Shader s = Resources.Load<Shader>( "Shaders/BirdBody/BirdSpray" );
            if ( s == null ) { on = false; return; }
            _it = new GameObject( "Bird spray" ).AddComponent<BirdSpray>();
            Material m = new Material( s );
            _it._drops = _it.Make( "Drops" , m , true );
            _it._foam  = _it.Make( "Foam"  , m , false );
        }
        for ( int i = 0; i < body.splashes.Count; i++ ) _it.Throw( body.splashes[i] , body.Half );
        body.splashes.Clear();
    }

    private ParticleSystem Make( string what , Material m , bool drops )
    {
        GameObject go = new GameObject( what );
        go.transform.SetParent( transform , false );
        ParticleSystem p = go.AddComponent<ParticleSystem>();
        p.Stop();
        ParticleSystem.MainModule main = p.main;
        main.loop = true; main.playOnAwake = false; main.startSpeed = 0; main.maxParticles = drops ? 3000 : 600;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = drops ? .94f : 0;
        ParticleSystem.EmissionModule e = p.emission; e.enabled = false;
        ParticleSystem.ShapeModule sh = p.shape; sh.enabled = false;
        ParticleSystem.ColorOverLifetimeModule c = p.colorOverLifetime; c.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys( new[] { new GradientColorKey( Color.white , 0 ) , new GradientColorKey( Color.white , 1 ) } ,
                   new[] { new GradientAlphaKey( drops ? 1 : 0 , 0 ) , new GradientAlphaKey( 1 , .12f ) , new GradientAlphaKey( drops ? .8f : .5f , .6f ) , new GradientAlphaKey( 0 , 1 ) } );
        c.color = g;
        ParticleSystem.SizeOverLifetimeModule z = p.sizeOverLifetime; z.enabled = true;
        z.size = new ParticleSystem.MinMaxCurve( 1 , drops ? AnimationCurve.Linear( 0 , 1 , 1 , .6f ) : AnimationCurve.Linear( 0 , .45f , 1 , 1 ) );
        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = m;
        r.renderMode = drops ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.HorizontalBillboard;
        if ( drops ) { r.velocityScale = .012f; r.lengthScale = 1; }
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        p.Play();
        return p;
    }

    // way: how fast the bird was going , half: how big it is
    private void Throw( BirdBody.Splash s , float half )
    {
        float root = Mathf.Sqrt( half ) , k = s.size;
        ParticleSystem.EmitParams e = new ParticleSystem.EmitParams();
        int n = Mathf.RoundToInt( 14 + 40 * k );
        for ( int i = 0; i < n; i++ ) {
            // most stay low and fall behind , a few go high , a handful are only mist
            float a = Random.value * 6.283f , sp = Random.value , b = Random.value , outward = ( .25f + .9f * Random.value ) * root * ( .5f + .4f * k );
            bool mist = i < 3 + k * 4;
            e.position      = s.at + new Vector3( Mathf.Sin( a ) , .4f , Mathf.Cos( a ) ) * ( half * .05f * k );
            e.velocity      = new Vector3( Mathf.Sin( a ) * outward , ( .6f + 2.5f * sp * sp ) * root * ( .5f + .75f * k ) , Mathf.Cos( a ) * outward ) + s.way * Random.Range( .05f , .35f );
            e.startSize     = half * ( mist ? Random.Range( .06f , .14f ) : .008f + .022f * b * b );
            e.startLifetime = Random.Range( .45f , 1.1f );
            e.startColor    = new Color( .92f , .98f , 1 , mist ? .13f : .55f + .4f * b );
            _drops.Emit( e , 1 );
        }
        for ( int i = 0; i < 3; i++ ) {
            Vector2 off = Random.insideUnitCircle * ( half * .16f * k );
            e.position      = s.at + new Vector3( off.x , .02f + .004f * i , off.y );
            e.velocity      = s.way * Random.Range( 0 , .04f );
            e.startSize     = half * ( .30f + .45f * k ) * Random.Range( .7f , 1.3f );
            e.startLifetime = Random.Range( 1.6f , 3.4f );
            e.startColor    = new Color( .95f , .99f , 1 , .34f );
            _foam.Emit( e , 1 );
        }
    }
}
