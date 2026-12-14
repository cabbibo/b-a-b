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

    [Header( "Near The Camera" )]
    // fade out as they get close to the camera : full at nearFadeStart away, gone at nearFadeEnd
    // ( flying right past the camera was whiting out the screen )
    public float nearFadeStart = 4;
    public float nearFadeEnd   = .75f;

    // and swirled round the camera's view line + nudged out from it, so they part round the lens
    public float vortexRadius = 5;
    public float vortexSwirl  = 25;
    public float vortexPush   = 15;

    [Header( "Clear Of The Middle" )]
    // pushed out from the middle of the screen ( across it, at whatever depth ), so they ring round the flight path
    // instead of covering it : the bird in the middle, they shoot straight out to the edges
    [Tooltip( "Off : the flames just come off the bird . On : pushed out of the middle of the screen" )]
    public bool    clearMiddle;
    [Tooltip( "How far out the clear middle goes, in half screen heights ( 1 = to the top / bottom edge ). 0 = off" )]
    public float   clearRadius = .7f;
    [Tooltip( "How hard they're pushed out of it ( half screen heights a second, per second )" )]
    public float   clearPush   = 60;
    [Tooltip( "The clear middle's offset from the screen's centre, in half screen heights ( x right, y up )" )]
    public Vector2 clearCenter = Vector2.zero;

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

    // out, right now ( crashed ) : no dying off, every flame gone
    public void PutOut()
    {
        fireAmount = 0;
        shownAmount = 0;
        burnOutTime = -1000; // ( stops drawing them )
        if ( particleBuffer != null ) particleBuffer.SetData( new float[count * StructSize] ); // ( none left to come back )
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

        var cam = God.camera != null ? God.camera.transform : null;
        shader.SetVector( "_CameraPos" , cam != null ? cam.position : Vector3.one * 1e6f );
        shader.SetVector( "_CameraForward" , cam != null ? cam.forward : Vector3.forward );
        shader.SetFloat( "_VortexRadius" , cam != null ? vortexRadius : 0 );
        shader.SetFloat( "_VortexSwirl" , vortexSwirl );
        shader.SetFloat( "_VortexPush" , vortexPush );

        var camera = God.camera;
        shader.SetVector( "_CameraRight" , cam != null ? cam.right : Vector3.right );
        shader.SetVector( "_CameraUp" , cam != null ? cam.up : Vector3.up );
        shader.SetFloat( "_ScreenTan" , camera != null ? Mathf.Tan( camera.fieldOfView * .5f * Mathf.Deg2Rad ) : .58f );
        shader.SetFloat( "_ClearRadius" , cam != null && clearMiddle ? clearRadius : 0 );
        shader.SetFloat( "_ClearPush" , clearPush );
        shader.SetVector( "_ClearCenter" , clearCenter );

        shader.GetKernelThreadGroupSizes( kernel , out uint threads , out _ , out _ );
        shader.Dispatch( kernel , ( count + (int)threads - 1 ) / (int)threads , 1 , 1 );

        mpb.SetBuffer( "_ParticleBuffer" , particleBuffer );
        mpb.SetFloat( "_FireAmount" , shownAmount );
        mpb.SetFloat( "_MinSize" , minSize );
        mpb.SetFloat( "_NearFadeStart" , nearFadeStart );
        mpb.SetFloat( "_NearFadeEnd" , nearFadeEnd );

        Graphics.DrawProcedural( material , new Bounds( wren.transform.position , Vector3.one * 5000 ) ,
            MeshTopology.Triangles , count * 6 , 1 , null , mpb , ShadowCastingMode.Off , false , wren.gameObject.layer );
    }
}
