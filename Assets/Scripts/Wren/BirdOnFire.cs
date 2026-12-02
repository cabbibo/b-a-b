using UnityEngine;
using UnityEngine.Rendering;
using WrenUtils;

// Bird on fire : fiery particles coming off the wren's feathers ( both wings + body ), all on the GPU.
// fireAmount 0 - 1 : 0 is no flames, 1 is full flame, in between emits that much of it.
// At 0 the last ones burn out. Follows God.wren, so it can live anywhere
// ( TempleFlames drives it with how much time is left on the carried flame ).
public class BirdOnFire : MonoBehaviour
{
    [Range( 0 , 1 )]
    public float fireAmount;

    // what's actually shown : jumps up straight away, but eases down over fadeOutTime so the
    // fire visibly dies off instead of cutting out. Shrinks + dims the flames as well as emitting fewer.
    public float fadeOutTime = 3;
    [Range( 0 , 1 )]
    public float minSize = .25f; // flame size at the very end, compared to full
    public float shownAmount;

    public ComputeShader shader;   // Resources/Shaders/Compute/BirdOnFire
    public Material      material; // Resources/Materials/BirdOnFire

    public int count = 4096;

    [Header( "Feel" )]
    public float lifetime        = 1.2f;
    public float emitPerSecond   = 3;    // how often a burnt out particle is reborn
    public float rise            = 4;
    public float curl            = 3;
    public float curlScale       = .5f;
    public float drag            = 2;
    public float spawnJitter     = .05f;
    public float inheritVelocity = .6f;

    const int StructSize = 8; // pos , vel , life , seed

    ComputeBuffer         particleBuffer;
    MaterialPropertyBlock mpb;
    int                   kernel;
    float                 burnOutTime = -1000;

    private void OnEnable()
    {
        particleBuffer = new ComputeBuffer( count , StructSize * sizeof(float) );
        particleBuffer.SetData( new float[count * StructSize] ); // all start burnt out
        mpb = new MaterialPropertyBlock();
        kernel = shader.FindKernel( "Fire" );
    }

    private void OnDisable()
    {
        if ( particleBuffer != null ) {
            particleBuffer.Release();
            particleBuffer = null;
        }
    }

    private void LateUpdate()
    {
        // keep going after it's turned off until the last ones have burnt out
        float target = Mathf.Clamp01( fireAmount );
        shownAmount = target > shownAmount
            ? target
            : Mathf.MoveTowards( shownAmount , target , Time.deltaTime / Mathf.Max( .01f , fadeOutTime ) );

        bool onFire = shownAmount > 0;

        if ( onFire ) {
            burnOutTime = Time.time + lifetime * 2;
        }

        if ( Time.time > burnOutTime || particleBuffer == null ) {
            return;
        }

        var wren = God.wren;

        if ( wren == null || wren.bird == null ) {
            return;
        }

        var bird = wren.bird;

        if ( bird.leftWing_gpu.featherBuffer == null || bird.rightWing_gpu.featherBuffer == null ||
             bird.body_gpu.featherBuffer == null ) {
            return;
        }

        shader.SetBuffer( kernel , "_ParticleBuffer" , particleBuffer );
        shader.SetBuffer( kernel , "_LeftWing" , bird.leftWing_gpu.featherBuffer );
        shader.SetBuffer( kernel , "_RightWing" , bird.rightWing_gpu.featherBuffer );
        shader.SetBuffer( kernel , "_Body" , bird.body_gpu.featherBuffer );

        shader.SetInt( "_NumLeft" , bird.leftWing_gpu.totalFeathers );
        shader.SetInt( "_NumRight" , bird.rightWing_gpu.totalFeathers );
        shader.SetInt( "_NumBody" , bird.body_gpu.totalFeatherPoints );
        shader.SetInt( "_Count" , count );

        shader.SetFloat( "_Time" , Time.time );
        shader.SetFloat( "_DT" , Time.deltaTime );
        shader.SetInt( "_Emitting" , onFire ? 1 : 0 );

        // less fire = fewer particles reborn
        shader.SetFloat( "_EmitChance" , emitPerSecond * Time.deltaTime * shownAmount );
        shader.SetFloat( "_LifeSpeed" , 1f / Mathf.Max( .01f , lifetime ) );
        shader.SetFloat( "_Rise" , rise );
        shader.SetFloat( "_Curl" , curl );
        shader.SetFloat( "_CurlScale" , curlScale );
        shader.SetFloat( "_Drag" , drag );
        shader.SetFloat( "_SpawnJitter" , spawnJitter );
        shader.SetVector( "_BirdVel" , wren.physics.vel * inheritVelocity );

        shader.GetKernelThreadGroupSizes( kernel , out uint threads , out _ , out _ );
        shader.Dispatch( kernel , ( count + (int)threads - 1 ) / (int)threads , 1 , 1 );

        mpb.SetBuffer( "_ParticleBuffer" , particleBuffer );
        mpb.SetFloat( "_FireAmount" , shownAmount );
        mpb.SetFloat( "_MinSize" , minSize );

        Graphics.DrawProcedural( material , new Bounds( wren.transform.position , Vector3.one * 5000 ) ,
            MeshTopology.Triangles , count * 6 , 1 , null , mpb , ShadowCastingMode.Off , false , wren.gameObject.layer );
    }
}
