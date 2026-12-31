using System;
using UnityEngine;
using UnityEngine.Events;
using WrenUtils;

namespace CrystalBirds
{
// A long back made of the big vertebrae , winding through the air. Eat them one by one: the same sound , sparkle and crystals as the Bad Boy's.
// Each grows back after a while. Eat all of them before that and the whole of it goes to pieces for good.
//
// To make an activity of it: give it the Quest , or use On Progress ( 0 to 1 ) and On Destroyed.
// It stays inside the box this object is: how big that is , is the scale of it.
//
// Menu: Bird Island > Birds > Put a spine to eat here
public class CrystalSpine : CrystalSky
{
    [Serializable] public class Much : UnityEvent<float> { }

    [Header( "What it is made of" )]
    public Mesh     mesh;
    public Material material;
    public Color    color = new Color( .35f , .95f , .55f );
    [Range( 3 , 60 )] public int vertebrae = 18;
    [Tooltip( "How big one is in the middle of it , in meters. The ends are smaller." )] public float big = 3.2f;
    [Tooltip( "From one to the next , in its own size." )] public float apart = .85f;
    public float speed = 8f;

    [Header( "Eating it" )]
    [Tooltip( "Seconds until one has grown back." )] public float growsBackAfter = 25f;
    public int   crystalsEach = 6;
    [Tooltip( "When all of it is gone." )] public int crystalsForAll = 60;
    public float crystalType = 3f;
    [Tooltip( "Seconds until there is a whole new one. 0: never , it is gone for good." )] public float newOneAfter = 0f;

    [Header( "As an activity" )]
    [Tooltip( "May be empty. How much of it is eaten is how far along the quest is." )] public Quest quest;
    public Much       onProgress  = new Much();
    public UnityEvent onDestroyed = new UnityEvent();

    [NonSerialized] public bool destroyed;
    class Bone { public Vector3 pos; public Quaternion turned = Quaternion.identity; public float size , gone , grown = 1f , luck; }      // gone: seconds until it starts to grow again
    Bone[] bones = new Bone[0]; float ate = -9f , again; MaterialPropertyBlock block; static readonly int COLOR = Shader.PropertyToID( "_Color" ); float wide = 1f; Vector3 heart;

    protected override float Reach { get { return transform.lossyScale.magnitude; } }
    protected override int Says() { return vertebrae; }
    protected override void OnEnable() { base.OnEnable(); destroyed = false; again = 0f; }
    protected override void Make()
    {
        destroyed = false; bones = new Bone[vertebrae]; for ( int i = 0; i < vertebrae; i++ ) bones[i] = new Bone { luck = Mathf.Repeat( i * .618034f , 1f ) };
        if ( mesh != null ) { wide = Mathf.Max( 1e-5f , Mathf.Max( mesh.bounds.size.x , Mathf.Max( mesh.bounds.size.y , mesh.bounds.size.z ) ) ); heart = mesh.bounds.center; }
    }

    // round and round in its box and never the same way twice
    Vector3 Way( double t )
    {
        Vector3 s = transform.lossyScale * .5f; float r = ( Mathf.Abs( s.x ) + Mathf.Abs( s.z ) ) * .5f; double u = t * speed / Mathf.Max( 4f , r * 1.35f );
        Vector3 p = new Vector3( (float)( .74 * Math.Sin( u ) + .24 * Math.Sin( u * 2.37 + 1 ) ) , (float)( .55 * Math.Sin( u * 1.31 + 2 ) + .35 * Math.Sin( u * 2.9 ) ) , (float)( .74 * Math.Cos( u * .93 ) + .24 * Math.Cos( u * 1.9 + .5 ) ) );
        return transform.position + Quaternion.Euler( 0f , transform.eulerAngles.y , 0f ) * Vector3.Scale( p , s );
    }

    protected override void Fly( float dt )
    {
        if ( destroyed ) return; float gap = big * apart; Vector3 at = Way( clock ); double t = clock; Vector3 ahead = Way( clock + .15 );
        for ( int i = 0; i < bones.Length; i++ ) {
            Bone b = bones[i]; float n = ( i + .5f ) / bones.Length; b.size = big * Mathf.Lerp( .4f , 1f , Mathf.Min( 1f , Mathf.Min( n * 5f , ( 1f - n ) * 1.8f ) ) );
            b.pos = at; Vector3 f = ahead - at; if ( f.sqrMagnitude > 1e-8f ) b.turned = Quaternion.LookRotation( f );
            if ( b.gone > 0f ) b.gone -= dt; else if ( b.grown < 1f ) b.grown = Mathf.Min( 1f , b.grown + dt / 1.6f );
            // the next one a step back on the same road
            Vector3 was = at; double step = gap * .25 / Math.Max( 1f , speed ); int k = 0; ahead = at; while ( ( at - was ).magnitude < gap && k++ < 60 ) { t -= step; at = Way( t ); }
        }
    }

    protected override void LateUpdate()
    {
        if ( !Application.IsPlaying( gameObject ) ) return;
        if ( destroyed ) { if ( newOneAfter > 0f && ( again += Time.deltaTime ) > newOneAfter ) { destroyed = false; again = 0f; Make(); onProgress.Invoke( 0f ); } return; }
        Shows( Camera.main , null , Time.deltaTime );
        Vector3 you , go; if ( Time.time - ate < .08f && Time.time >= ate || !You( out you , out go ) ) return;
        foreach ( Bone b in bones ) { float r = b.size * .5f + within * .6f; if ( b.gone <= 0f && b.grown > .7f && ( b.pos - you ).sqrMagnitude < r * r ) { Eat( b , go ); return; } }
    }
    void Eat( Bone b , Vector3 go )
    {
        ate = Time.time; b.gone = growsBackAfter; b.grown = 0f; bool game = God.instance != null;
        if ( game && God.audio != null && God.sounds != null ) God.audio.Play( God.sounds.eatClip , UnityEngine.Random.Range( .5f , 1f ) );
        if ( game && God.particleSystems != null && God.particleSystems.eatParticleSystem != null ) God.particleSystems.Emit( God.particleSystems.eatParticleSystem , b.pos , 100 );
        CrystalBurst.Plain( b.pos , b.size , color , go , crystalsEach , crystalType , 14 );
        int gone = 0; foreach ( Bone o in bones ) if ( o.gone > 0f || o.grown < .7f ) gone++;
        float much = (float)gone / bones.Length; onProgress.Invoke( much ); if ( quest != null ) quest.SetCompletion( much );
        if ( gone == bones.Length ) AllOfIt( b.pos , go );
    }
    void AllOfIt( Vector3 at , Vector3 go )
    {
        destroyed = true; again = 0f; bool game = God.instance != null;
        if ( game && God.audio != null && God.sounds != null ) God.audio.Play( God.sounds.largeSuccessSound , 1f );
        if ( game && God.particleSystems != null && God.particleSystems.largeSuccessParticleSystem != null ) God.particleSystems.Emit( God.particleSystems.largeSuccessParticleSystem , at , 1000 );
        // what is left of each of them , from one end to the other
        for ( int i = 0; i < bones.Length; i++ ) CrystalBurst.Plain( bones[i].pos , bones[i].size , Color.Lerp( color , Color.white , .3f ) , go * .4f , ( i + 1 ) * crystalsForAll / bones.Length - i * crystalsForAll / bones.Length , crystalType , 8 );
        onDestroyed.Invoke();
    }

    internal override void Else( Camera only )
    {
        if ( destroyed || mesh == null || material == null ) return; if ( block == null ) block = new MaterialPropertyBlock(); block.SetColor( COLOR , color );
        foreach ( Bone b in bones ) {
            if ( b.grown <= 0f || b.size <= 0f ) continue; float g = b.grown < 1f ? Mathf.SmoothStep( 0f , 1f , b.grown ) * ( 1f + .25f * Mathf.Sin( b.grown * Mathf.PI ) ) : 1f , s = b.size / wide * g;
            Matrix4x4 m = Matrix4x4.TRS( b.pos , b.turned , new Vector3( s , s , s ) ) * Matrix4x4.Translate( -heart ); for ( int i = 0; i < mesh.subMeshCount; i++ ) Graphics.DrawMesh( mesh , m , material , gameObject.layer , only , i , block );
        }
    }
    void OnDrawGizmosSelected() { Gizmos.color = color; Gizmos.matrix = Matrix4x4.TRS( transform.position , Quaternion.Euler( 0f , transform.eulerAngles.y , 0f ) , transform.lossyScale ); Gizmos.DrawWireCube( Vector3.zero , Vector3.one ); }
}
}
