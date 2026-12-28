using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using WrenUtils;
// ( just these : Crest has a [Range] of its own )
using OceanRenderer = Crest.OceanRenderer;
using SampleHeightHelper = Crest.SampleHeightHelper;

/*

    Splashing in , bubbles while you're under , splashing out

    Water doesn't come up as mist . It comes up in fingers , the fingers are threads , the threads get
    beads on them and snap into drops . So that's what this makes : a crown of fingers going in ( and a
    jet up the middle a moment later ) , two torn sheets coming out , and water running off your wings after .

    The drops are little lenses : they bend whatever's behind them , upside down , so they're always the
    colour of the island you're on . Their rainbow edge is SampleColorMap .

    OceanSurf says when ( OnDive , OnPop ) . Costs nothing when there's no water in the air .

    Drawn after Crest's underwater fog , or the bubbles would be fogged as if they were as far away as
    whatever's behind them .

*/
public class OceanSplash : MonoBehaviour
{

    [Header( "Going in" )]
    [Range( 0 , 2 )] public float crownAmount = 1;
    [Tooltip( "How many fingers the crown breaks into" )]
    public int crownFingers = 15;
    [Tooltip( "How high it goes , 1 = about 10 metres when you hit hard" )]
    public float crownHeight = 1;
    [Tooltip( "The jet that comes up the middle , this many seconds later" )]
    public float jetDelay = .26f;
    [Range( 0 , 2 )] public float jetAmount = 1;

    [Header( "Under" )]
    [Tooltip( "The cloud of air you drag down with you" )]
    [Range( 0 , 2 )] public float plungeBubbles = 1;
    [Tooltip( "Bubbles off your wings , a second" )]
    public float trailBubbles = 260;
    public float bubbleSize = 1;

    [Header( "Coming out" )]
    [Range( 0 , 2 )] public float sheetAmount = 1;
    public float sheetHeight = 1;
    [Tooltip( "How much of your speed the water keeps , so you get to see it" )]
    [Range( 0 , 1 )] public float carriedAlong = .72f;
    [Tooltip( "Seconds the water keeps running off you" )]
    public float dripTime = .75f;
    [Range( 0 , 2 )] public float dripAmount = 1;

    [Header( "The water" )]
    public float dropSize = 1;
    public float threadSize = 1;
    public float gravity = 13;
    [Tooltip( "Drops disappear this close to the camera ( gone at x , all there at y )" )]
    public Vector2 dropsNearCamera = new Vector2( .7f , 2.6f );
    public Vector2 threadsNearCamera = new Vector2( 2.5f , 9.5f );
    [Range( 0 , 1 )] public float rainbow = .5f;
    [Tooltip( "How much the drops bend what's behind them" )]
    public float bend = 1;


    const int   max     = 2600;
    const float drop    = 1;
    const float bubble  = 2;
    const float thread  = 3;

    struct Bit
    {
        public Vector3 pos;
        public Vector3 vel;
        public float   size;
        public float   kind;
        public float   age;
        public float   life;
        public float   random;
        public int     patch;
    }

    // same in oceanDrops.shader
    [StructLayout( LayoutKind.Sequential )]
    struct Drawn
    {
        public Vector4 pos; // , size
        public Vector4 vel; // , kind ( and for a thread , how old , in the fraction )
        public float   random;
    }

    // the sea's height where a splash is , as a tilted plane that keeps up with the wave
    class Patch
    {
        public SampleHeightHelper sea; // a new one each time : its answers are a few frames late , so an old one would answer for the old place
        public Vector3 at;
        public Vector3 normal = Vector3.up;
        public float   height;
        public float   rise; // since last frame
        public bool    used;
        public bool    known;
    }

    // one gets left at every splash , and every few metres while there's a trail behind you
    const float patchEvery = 8;
    readonly Patch[] patches = new Patch[20];
    int              nextPatch;
    int              trailPatch;

    readonly Bit[]   bits  = new Bit[max];
    readonly Drawn[] drawn = new Drawn[max];
    int              count;

    OceanSurf        surf;
    OceanInfoManager water;

    float   dripping;
    float   jetIn = -1;
    Vector3 jetAt;
    Vector3 jetGoing;
    float   jetHard;
    float   jetLift;
    int     jetPatch;

    float   leftOverDrips;
    float   leftOverBubbles;

    Material              material;
    MaterialPropertyBlock mpb;
    ComputeBuffer         buffer;
    CommandBuffer         commands;
    Camera                drawingOn;

    static readonly int _Behind = Shader.PropertyToID( "_WaterBehind" );


    void OnEnable()
    {
        for ( int i = 0; i < patches.Length; i++ ) patches[i] ??= new Patch();

        surf  = GetComponent<OceanSurf>();
        water = GetComponent<OceanInfoManager>();
        if ( surf == null || water == null ) return;
        surf.OnDive += Dive;
        surf.OnPop  += Pop;
    }

    void OnDisable()
    {
        if ( surf != null ) {
            surf.OnDive -= Dive;
            surf.OnPop  -= Pop;
        }

        StopDrawing();
        count    = 0;
        dripping = 0;
        jetIn    = -1;
        buffer?.Release();
        buffer = null;
        commands?.Release();
        commands = null;
    }

    void OnDestroy()
    {
        if ( material != null ) Destroy( material );
    }


    // MAKING IT

    float R => Random.value;
    float Spread => Random.value - .5f;

    void Add( Vector3 pos , Vector3 vel , float size , float kind , float life , int patch )
    {
        if ( count == max ) return;
        bits[count++] = new Bit { pos = pos , vel = vel , size = size , kind = kind , life = life , random = R , patch = patch };
    }

    // mostly tiny , a few big
    float DropSize( float most ) => ( .022f + most * R * R * R ) * dropSize;

    void AddBubble( Vector3 pos , Vector3 vel )
    {
        Add( pos , vel , ( .025f + .15f * R * R * R ) * bubbleSize , bubble , 2.4f + R * 1.6f , trailPatch );
    }

    int LeavePatch( Vector3 at )
    {
        int id    = nextPatch;
        nextPatch = ( nextPatch + 1 ) % patches.Length;
        patches[id].sea    = new SampleHeightHelper();
        patches[id].at     = at;
        patches[id].height = water.height;
        patches[id].rise   = 0;
        patches[id].used   = true;
        patches[id].known  = false;
        trailPatch         = id;
        patches[id].normal = water.normal.y > .1f ? water.normal : Vector3.up;
        return id;
    }

    static Vector3 Flat( Vector3 v )
    {
        v.y = 0;
        return v.sqrMagnitude > .0001f ? v.normalized : Vector3.forward;
    }


    void Dive( Vector3 at , Vector3 vel , float hit )
    {
        Vector3 go    = Flat( vel );
        Vector3 side  = new Vector3( go.z , 0 , -go.x );
        float   speed = vel.magnitude;
        float   hard  = Mathf.Clamp( 7 + hit * .5f , 7 , 20 );
        float   lift  = surf.seaLift;
        int     patch = LeavePatch( at );

        // a crown that breaks into fingers . Long , because you go in at a slant
        int fingers = Mathf.Max( crownFingers , 1 );
        for ( int i = (int)( 760 * crownAmount ); i > 0; i-- ) {
            float   finger = Mathf.Floor( R * fingers );
            float   angle  = ( finger + Spread * .22f ) / fingers * Mathf.PI * 2;
            float   u      = Mathf.Sqrt( R );
            Vector3 dir    = side * Mathf.Cos( angle ) + go * Mathf.Sin( angle );
            float   up     = hard * crownHeight * ( .3f + .75f * u ) * ( .75f + .35f * Mathf.Sin( finger * 7.1f ) );

            Add( at + dir * ( .4f + R * .3f ) + go * ( ( R - .2f ) * 2.6f ) ,
                 dir * ( hard * .5f * ( .45f + .6f * u ) ) + go * ( speed * .16f * u ) + Vector3.up * ( up + lift ) ,
                 DropSize( .15f * ( 1 - u * .8f ) ) , drop , 3 , patch );
        }

        Threads( at , go , side , hard * crownHeight , speed * .2f , lift , (int)( 330 * crownAmount ) , patch );

        jetIn    = jetDelay;
        jetAt    = at + go * 1.2f;
        jetGoing = go;
        jetHard  = hard * crownHeight;
        jetLift  = lift;
        jetPatch = patch;

        // the air you pull down behind you
        Vector3 down = speed > .1f ? vel / speed : Vector3.down;
        for ( int i = (int)( 330 * plungeBubbles ); i > 0; i-- )
            AddBubble( at + down * ( R * 7 ) + new Vector3( Spread * 1.2f , -.2f - 2 * R , Spread * 1.2f ) , vel * ( .28f * R ) );
    }

    void Jet()
    {
        for ( int i = (int)( 150 * jetAmount ); i > 0; i-- ) {
            float u = R;
            Add( jetAt + jetGoing * ( Spread * .35f ) ,
                 jetGoing * 1.5f + new Vector3( Spread * .9f , jetHard * ( .35f + 1.05f * u ) + jetLift , Spread * .9f ) ,
                 ( .03f + .16f * ( 1 - u ) * R ) * dropSize , drop , 3 , jetPatch );
        }
    }

    void Threads( Vector3 at , Vector3 go , Vector3 side , float hard , float along , float lift , int n , int patch )
    {
        for ( ; n > 0; n-- ) {
            float   finger = Mathf.Floor( R * 17 );
            float   angle  = ( finger + Spread * .5f ) / 17 * Mathf.PI * 2;
            float   u      = Mathf.Pow( R , .7f );
            Vector3 dir    = side * Mathf.Cos( angle ) + go * ( Mathf.Sin( angle ) * .7f );
            float   up     = hard * ( .2f + .9f * u ) * ( .75f + .3f * Mathf.Sin( finger * 5.3f ) );

            Add( at + dir * ( .3f + .5f * R ) + go * ( Spread * 2.4f ) ,
                 dir * ( hard * .5f * ( .35f + .7f * u ) ) + go * ( along * ( .5f + .5f * u ) ) + Vector3.up * ( up + lift ) ,
                 ( .14f + .62f * R * R * ( .5f + u ) ) * threadSize , thread , .75f + .8f * R , patch );
        }
    }

    void Pop( Vector3 at , Vector3 vel , float gain )
    {
        float   speed = vel.magnitude;
        Vector3 go    = speed > .1f ? vel / speed : Vector3.up;
        Vector3 flat  = Flat( vel );
        Vector3 side  = new Vector3( flat.z , 0 , -flat.x );
        float   up    = Mathf.Clamp( 6 + vel.y * .6f , 6 , 17 ) * sheetHeight;
        float   lift  = surf.seaLift;
        int     patch = LeavePatch( at );

        // two sheets peel off , one each side , torn into strings
        for ( int i = (int)( 620 * sheetAmount ); i > 0; i-- ) {
            float s      = R < .5f ? -1 : 1;
            float strand = Mathf.Floor( R * 13 );
            float u      = Mathf.Sqrt( R );
            float lean   = .35f + .75f * strand / 13;

            Add( at - go * ( strand * .16f + R * .12f ) + side * ( s * .25f ) ,
                 side * ( s * up * .8f * lean * ( .3f + .8f * u ) )
                 + Vector3.up * ( up * ( 1.25f - .55f * lean ) * ( .25f + .85f * u ) + lift )
                 + go * ( speed * carriedAlong * ( .5f + .55f * ( 1 - lean ) ) * ( .6f + .4f * u ) ) ,
                 DropSize( .14f * ( 1 - u * .8f ) ) , drop , 3 , patch );
        }

        Threads( at , go , side , up , speed * carriedAlong , lift , (int)( 230 * sheetAmount ) , patch );

        dripping = dripTime;
    }

    void OffTheWings( float dt )
    {
        if ( surf == null || water == null || God.wren == null ) return;

        var     bird = God.wren.physics;
        Vector3 vel  = bird.rb.velocity;
        Vector3 at   = God.wren.transform.position;
        Vector3 l    = Vector3.LerpUnclamped( at , bird.leftWing.position , 1.7f );
        Vector3 r    = Vector3.LerpUnclamped( at , bird.rightWing.position , 1.7f );

        if ( ( surf.under || dripping > 0 ) && ( at - patches[trailPatch].at ).magnitude > patchEvery ) LeavePatch( at );

        if ( surf.under ) {
            dripping = 0;
            leftOverBubbles += trailBubbles * dt;
            for ( ; leftOverBubbles >= 1; leftOverBubbles-- )
                AddBubble( ( R < .3f ? at : R < .5f ? l : r ) - vel * ( dt * R ) , vel * .12f + new Vector3( Spread , Spread , Spread ) );
        } else if ( dripping > 0 ) {
            float k = dripping / Mathf.Max( dripTime , .01f );
            dripping       -= dt;
            leftOverDrips  += 900 * k * dripAmount * dt;
            for ( ; leftOverDrips >= 1; leftOverDrips-- ) {
                Vector3 from = Vector3.Lerp( l , r , R < .5f ? R * R : 1 - R * R ) - vel * ( dt * R );
                Vector3 v    = vel * ( .55f + .3f * R ) + new Vector3( Spread * 1.6f , ( R - .6f ) * 1.6f , Spread * 1.6f );
                if ( R < .16f ) Add( from , v , ( .2f + .5f * R * k ) * threadSize , thread , .8f , trailPatch );
                else Add( from , v , ( .016f + .07f * R * R * k ) * dropSize , drop , 2.2f , trailPatch );
            }
        }
    }


    // SOMEBODY ELSE'S ( a manta coming down ... ) . They say what the water does , drop by drop , and it gets drawn like yours

    // False = no sea here , or no room : draw it yourself . Always leaves room for your own splashes .
    public bool Begin( Vector3 at , out int patch )
    {
        patch = 0;
        if ( !isActiveAndEnabled || surf == null || water == null || OceanRenderer.Instance == null || count > max / 2 ) return false;
        int yours  = trailPatch;
        patch      = LeavePatch( at );
        trailPatch = yours;
        return true;
    }

    public void Water( Vector3 pos , Vector3 vel , float size , bool asThread , int patch )
    {
        if ( count > max * 3 / 4 ) return;
        if ( asThread ) Add( pos , vel , size * threadSize , thread , .8f + .8f * R , patch );
        else            Add( pos , vel , size * dropSize   , drop   , 3 , patch );
    }


    // MOVING IT

    void LateUpdate()
    {
        float dt = Mathf.Min( Time.deltaTime , .05f );

        if ( OceanRenderer.Instance == null ) {
            count = 0;
            jetIn = -1;
        }

        if ( dt > 0 && OceanRenderer.Instance != null ) {
            OffTheWings( dt );

            if ( jetIn >= 0 ) {
                jetIn -= dt;
                if ( jetIn < 0 ) Jet();
            }

            Move( dt );
        }

        if ( count > 0 ) Draw();
        else StopDrawing();
    }

    void Move( float dt )
    {
        if ( count == 0 || water == null ) return;

        foreach ( var p in patches ) {
            if ( !p.used ) continue;
            p.rise = 0;
            p.sea.Init( p.at , 1 );
            if ( p.sea.Sample( out float seaHeight , out Vector3 normal ) && normal.y > .1f ) {
                p.rise   = p.known ? seaHeight - p.height : 0;
                p.known  = true;
                p.height = seaHeight;
                p.normal = normal;
            }
        }

        int kept = 0;
        for ( int i = 0; i < count; i++ ) {
            Bit b  = bits[i];
            b.age += dt;
            if ( b.age > b.life ) continue;

            if ( b.kind == bubble ) {
                // big ones go up faster , and they all wobble
                float   rise   = 1.2f + 9 * b.size;
                Vector3 wobble = new Vector3( Mathf.Sin( b.age * 9 + b.random * 50 ) , 0 , Mathf.Cos( b.age * 8 + b.random * 70 ) ) * ( .36f * rise );
                b.vel = Vector3.Lerp( b.vel , wobble + Vector3.up * rise , 1 - Mathf.Exp( -3.2f * dt ) );
            } else {
                // little ones stop sooner
                float drag = b.kind == thread ? .5f : .25f + .03f / Mathf.Max( b.size , .005f );
                b.vel   *= Mathf.Exp( -drag * dt );
                b.vel.y -= gravity * dt;
            }

            Patch on = patches[b.patch];

            b.pos += b.vel * dt;
            if ( b.kind == bubble ) b.pos.y += on.rise; // the swell takes them up and down with it

            Vector3 away  = b.pos - on.at;
            float   level = on.height - ( on.normal.x * away.x + on.normal.z * away.z ) / on.normal.y;

            if ( b.kind == bubble ? b.pos.y > level - b.size : b.vel.y < 0 && b.pos.y < level - ( b.kind == thread ? .4f : .15f ) ) continue;

            bits[kept++] = b;
        }
        count = kept;

        // nothing left : stop asking the sea about them
        if ( count == 0 ) foreach ( var p in patches ) p.used = false;
    }


    // DRAWING IT

    void Draw()
    {
        if ( material == null ) {
            var shader = Resources.Load<Shader>( "Shaders/Special/oceanDrops" );
            if ( shader == null || !SystemInfo.supportsComputeShaders ) return;
            material = new Material( shader );
            mpb      = new MaterialPropertyBlock();
        }

        buffer ??= new ComputeBuffer( max , 9 * sizeof( float ) );

        for ( int i = 0; i < count; i++ ) {
            Bit   b    = bits[i];
            float size = b.size * Mathf.Clamp01( b.age * 14 );
            float kind = b.kind;

            if ( kind == bubble ) size *= 1 + .12f * Mathf.Sin( b.age * 17 + b.random * 9 );
            if ( kind == thread ) {
                size *= 1 + b.age * .8f;
                kind += .99f * Mathf.Clamp01( b.age / b.life );
            } else {
                size *= Mathf.Clamp01( ( b.life - b.age ) * 4 );
            }

            drawn[i] = new Drawn {
                pos    = new Vector4( b.pos.x , b.pos.y , b.pos.z , size ) ,
                vel    = new Vector4( b.vel.x , b.vel.y , b.vel.z , kind ) ,
                random = b.random
            };
        }
        buffer.SetData( drawn , 0 , 0 , count );

        var cam = God.camera;
        if ( cam == null ) return;
        if ( cam != drawingOn ) {
            StopDrawing();
            commands ??= new CommandBuffer { name = "Ocean splash" };
            cam.AddCommandBuffer( CameraEvent.AfterHaloAndLensFlares , commands );
            drawingOn = cam;
        }

        bool camUnder = OceanRenderer.Instance != null && OceanRenderer.Instance.ViewerHeightAboveWater < 0;
        var  sun      = God.sun != null ? God.sun : RenderSettings.sun;

        mpb.SetBuffer( "_Drops" , buffer );
        mpb.SetVector( "_DropsNear" , dropsNearCamera );
        mpb.SetVector( "_ThreadsNear" , threadsNearCamera );
        mpb.SetFloat( "_Rainbow" , rainbow );
        mpb.SetFloat( "_Bend" , bend );
        mpb.SetFloat( "_CameraUnder" , camUnder ? 1 : 0 );
        mpb.SetVector( "_ToSun" , sun != null ? -sun.transform.forward : new Vector3( .4f , .7f , .4f ).normalized );
        mpb.SetColor( "_SunColor" , sun != null ? sun.color.linear * Mathf.Clamp( sun.intensity , .3f , 1.5f ) : Color.white );

        // keep a half size copy of the picture so far , for the drops to bend
        commands.Clear();
        commands.GetTemporaryRT( _Behind , -2 , -2 , 0 , FilterMode.Bilinear , cam.allowHDR ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default );
        commands.Blit( BuiltinRenderTextureType.CameraTarget , _Behind );
        commands.SetGlobalTexture( _Behind , _Behind );
        commands.SetRenderTarget( BuiltinRenderTextureType.CameraTarget );
        commands.DrawProcedural( Matrix4x4.identity , material , 0 , MeshTopology.Triangles , 6 , count , mpb );
        commands.ReleaseTemporaryRT( _Behind );
    }

    void StopDrawing()
    {
        if ( drawingOn != null && commands != null ) drawingOn.RemoveCommandBuffer( CameraEvent.AfterHaloAndLensFlares , commands );
        drawingOn = null;
    }

}
