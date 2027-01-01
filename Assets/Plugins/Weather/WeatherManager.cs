using UnityEngine;
using UnityEngine.Rendering;

/*

    The weather . Each island has one before its main task and one after ( Bird Island > Terrain > Weather ) , and that's what you get
    without doing anything . Finishing the task changes one into the other from where you finished it , spreading out ( MainTask ) .

    To set it by hand , from a quest or a button or anything :

        God.weatherManager.Set( WeatherKind.Snow );      everywhere , over the book's change time
        God.weatherManager.Set( WeatherKind.Snow , 20 ); or this many seconds
        God.weatherManager.BackToIsland();               back to what the island has

    ( SetClear , SetRain , ... are the same with nothing to fill in , for UnityEvents . WeatherChange is a component for it )

    Drawn on the graphics card and nothing read back , over everything else in the picture : after the clouds and after the
    level's before and after look , or those would paint over it ( WeatherEffect ) . With nothing but clear sky it's off and
    costs nothing . WeatherWorld tells this about the game ( where the camera is , the sea , the wind ) , because this lives
    in Plugins and can't see it .

*/
public class WeatherManager : MonoBehaviour
{

    public RainManager rainManager;

    public RainbowManager rainbowManager;
    public SnowManager    snowManager;
    public SandManager    sandManager;
    public LightningManager lightningManager;
    public SunManager     sunManager;

    public StarManager starManager;


    // what the game says ( WeatherWorld )
    public struct World
    {
        public Camera  camera;
        public Vector3 wind;       // which way it blows here , flat , 1 long
        public Vector3 gust;       // and anything on top ( a wind tunnel ) , meters a second
        public float   sea;        // height of it , None if there isn't one
        public Vector4 seaMiddle;  // Crest's , w how many slices
        public float   ground;     // about how high the land is here
        public float   ceiling;    // how high the clouds are
        public Vector2 middle;     // the middle of the island , xz
        public bool    under;      // the camera's under water
        public bool    arriving;   // behind the loading screen : no changes to watch , just be how it should be
    }

    public const float NoSea = -10000;

    public World world = new World { wind = new Vector3( 1 , 0 , 0 ) , sea = NoSea , ceiling = 1200 };


    public readonly WeatherMix before = new WeatherMix();
    public readonly WeatherMix after  = new WeatherMix();

    public bool        ByHand { get; private set; }
    public WeatherKind Hand   { get; private set; }
    float handSeconds;
    int   level = int.MinValue;

    // how much of each is falling on the camera , for sounds and anything else that wants to know
    public float Rain { get; private set; }
    public float Snow { get; private set; }
    public float Sand { get; private set; }
    public float Fog  { get; private set; }

    public Vector3 Wind { get; private set; }

    float   time;
    float   gustiness;
    Vector3 blown;
    Vector3 camWas , camVel;
    bool    camKnown;

    Texture3D   noise;
    Material    airMaterial;
    WeatherRoof roof;


    /*
        Setting it
    */

    public void Set( WeatherKind kind ) => Set( kind , WeatherBook.Instance.changeTime );

    public void Set( WeatherKind kind , float seconds )
    {
        ByHand      = true;
        Hand        = kind;
        handSeconds = seconds;
        if ( seconds <= 0 ) Snap();
    }

    public void SetClear()     => Set( WeatherKind.Clear );
    public void SetCloudy()    => Set( WeatherKind.Cloudy );
    public void SetRain()      => Set( WeatherKind.Rain );
    public void SetSnow()      => Set( WeatherKind.Snow );
    public void SetSandstorm() => Set( WeatherKind.Sandstorm );
    public void SetFog()       => Set( WeatherKind.Fog );

    public void BackToIsland() => BackToIsland( WeatherBook.Instance.changeTime );

    public void BackToIsland( float seconds )
    {
        ByHand      = false;
        handSeconds = seconds;
        if ( seconds <= 0 ) Snap();
    }

    // lightning , whatever the weather is : somewhere , or right there
    public void Strike()
    {
        var     cam = world.camera != null ? world.camera.transform : transform;
        Vector3 p   = cam.position + Vector3.ProjectOnPlane( cam.forward , Vector3.up ).normalized * WeatherBook.Instance.lightningNear * 1.5f;
        p.y = LightningManager.Ground( p , world.ceiling , world );
        Strike( p );
    }

    public void Strike( Vector3 spot ) => lightningManager.Strike( spot , world.ceiling , world.camera != null ? world.camera.transform.position : spot );

    WeatherKind Want( bool afterTask ) => ByHand ? Hand : WeatherBook.Instance.For( MainTask.Level , afterTask );

    void Snap()
    {
        before.Snap( Want( false ) );
        after.Snap( Want( true ) );
    }


    public void SetValues( WeatherSettings WS )
    {
        // WS.SetValues(this);

//        print("SETTING");

        sunManager.auto            = WS.sun_auto;
        sunManager.rawTimeInCycle  = WS.sun_rawTimeInCycle;
        sunManager.showSunRenderer = WS.sun_showSunRenderer;
        sunManager.daySpeed        = WS.sun_daySpeed;
        sunManager.nightSpeed      = WS.sun_nightSpeed;

    }


    void OnEnable()
    {
        // ( nobody has to add these to the prefab , but if you do they're used : their settings are on them )
        rainManager = Find( rainManager );
        snowManager = Find( snowManager );
        sandManager = Find( sandManager );
        lightningManager = Find( lightningManager );
        handSeconds = WeatherBook.Instance.changeTime;
        level       = int.MinValue;
        camKnown    = false;
        roof      ??= new WeatherRoof();
        Camera.onPreCull += OnPreCullCamera;
    }

    T Find<T>( T it ) where T : Component
    {
        if ( it == null ) it = GetComponentInChildren<T>( true );
        if ( it == null ) it = gameObject.AddComponent<T>();
        return it;
    }

    void OnDisable()
    {
        Camera.onPreCull -= OnPreCullCamera;
        Showing = false;
        roof?.Release();
        roof = null;
    }

    void OnDestroy()
    {
        if ( noise != null ) Destroy( noise );
        if ( airMaterial != null ) Destroy( airMaterial );
        if ( lightningManager != null ) lightningManager.Release();
    }


    void Update()
    {
        var   book = WeatherBook.Instance;
        float dt   = Time.deltaTime;

        // somewhere new : straight to how it is there
        if ( MainTask.Level != level || world.arriving ) {
            if ( MainTask.Level != level ) ByHand = false;
            level = MainTask.Level;
            Snap();
        }

        float step = handSeconds > 0 ? dt / handSeconds : 1;
        before.Toward( Want( false ) , step );
        after.Toward( Want( true ) , step );
        before.Add( book );
        after.Add( book );

        // here
        Vector3 at = world.camera != null ? world.camera.transform.position : transform.position;
        float   m  = MainTask.At( at );
        Rain = WeatherMix.FallMix( before.fall.x , after.fall.x , m );
        Snow = WeatherMix.FallMix( before.fall.y , after.fall.y , m );
        Sand = WeatherMix.FallMix( before.fall.z , after.fall.z , m );
        Fog  = Mathf.Lerp( before.fall.w , after.fall.w , MainTask.Amount );

        // the wind comes and goes
        time       = Mathf.Repeat( time + dt , 4096 );
        gustiness += dt;
        float gust = 1 + .28f * Mathf.Sin( gustiness * .23f ) + .16f * Mathf.Sin( gustiness * .61f + 1 );
        Wind   = world.wind * ( Mathf.Lerp( before.wind , after.wind , m ) * gust ) + world.gust;
        blown -= Wind * dt;

        rainManager.Step( Wind , book.rain , dt );
        snowManager.Step( Wind , book.snow , dt );
        sandManager.Step( Wind , book.sandstorm , dt );

        float air = Mathf.Lerp( before.sky.z , after.sky.z , m );
        lightningManager.Step( book , Mathf.Lerp( before.lightning , after.lightning , m ) , air > 0 ? 3 / air : 0 , world , world.arriving || world.under , dt );
        lightningManager.Tell();
    }

    // it opens to either side of the line from you to the sun
    Vector2 SplitWay()
    {
        Vector3 sun = SunDirection;
        Vector2 way = new Vector2( sun.z , -sun.x );
        return way.sqrMagnitude > .0001f ? way.normalized : Vector2.right;
    }

    Vector3 SunDirection => sunManager != null && sunManager.sun != null ? -sunManager.sun.transform.forward : new Vector3( .3f , .8f , .5f ).normalized;


    /*
        Drawing it
    */

    // is there anything to draw at all
    public bool Showing { get; private set; }

    bool Ready()
    {
        if ( airMaterial == null ) {
            var shader = Shader.Find( "Hidden/WeatherAir" );
            if ( shader == null || !shader.isSupported ) return false;
            airMaterial = new Material( shader ) { hideFlags = HideFlags.HideAndDontSave };
        }
        if ( noise == null ) noise = WeatherNoise.Make();
        return true;
    }

    // last thing before the camera draws , when it's where it's going to be
    void OnPreCullCamera( Camera cam )
    {
        if ( cam != world.camera ) return;

        // how fast it's going . A cut or a teleport isn't going fast
        Vector3 at = cam.transform.position;
        float   dt = Time.deltaTime;
        if ( dt > 0 ) {
            Vector3 v = ( at - camWas ) / dt;
            camVel   = !camKnown || v.sqrMagnitude > 400 * 400 ? Vector3.zero : Vector3.Lerp( camVel , v , 1 - Mathf.Exp( -dt * 14 ) );
            camWas   = at;
            camKnown = true;
        }

        Showing = !world.under && ( before.Anything || after.Anything || lightningManager.Any ) && Ready();
        if ( Showing ) cam.depthTextureMode |= DepthTextureMode.Depth;
    }

    // over whatever's in picture ( WeatherEffect calls this , as the last thing before bloom and the rest )
    public void Paint( CommandBuffer cmd , RenderTargetIdentifier picture , Camera cam )
    {
        if ( !Showing ) return;

        Vector3 at = cam.transform.position;
        Tell( cam , at );

        cmd.SetRenderTarget( picture );
        lightningManager.DrawLight( cmd , airMaterial );

        // the air , at half size
        int w = Mathf.Max( 1 , cam.pixelWidth / 2 ) , h = Mathf.Max( 1 , cam.pixelHeight / 2 );
        cmd.SetGlobalVector( Ids.AirSize , new Vector4( 1f / w , 1f / h , w , h ) );
        cmd.GetTemporaryRT( Ids.AirTex , w , h , 0 , FilterMode.Point , RenderTextureFormat.ARGBHalf , RenderTextureReadWrite.Linear );
        cmd.SetRenderTarget( Ids.AirTex );
        cmd.DrawProcedural( Matrix4x4.identity , airMaterial , 0 , MeshTopology.Triangles , 3 );

        // the clouds , and that , over the picture
        cmd.SetRenderTarget( picture );
        cmd.DrawProcedural( Matrix4x4.identity , airMaterial , 1 , MeshTopology.Triangles , 3 );
        cmd.ReleaseTemporaryRT( Ids.AirTex );

        lightningManager.DrawBolts( cmd , WeatherBook.Instance.softFlashes );

        // and what's falling , over that
        float rain = Mathf.Max( before.fall.x , after.fall.x ) , snow = Mathf.Max( before.fall.y , after.fall.y ) , sand = Mathf.Max( before.fall.z , after.fall.z );
        if ( rain > 0 || snow > 0 || sand > 0 ) roof.Look( at , world.ceiling );

        var book = WeatherBook.Instance;
        rainManager.Draw( cmd , rain , book.howMany , at , book.rain );
        snowManager.Draw( cmd , snow , book.howMany , at , book.snow );
        sandManager.Draw( cmd , sand , book.howMany , at , book.sandstorm );
        if ( rain > 0 ) rainManager.DrawSplashes( cmd , book.howMany , world.sea > NoSea && world.seaMiddle.w > 1 );
    }

    void Tell( Camera cam , Vector3 at )
    {
        var book = WeatherBook.Instance;

        // white in the middle of the day , blue at night
        float day   = sunManager != null ? Mathf.Clamp01( sunManager.dayNess * 4 ) : 1;
        Color light = Color.Lerp( new Color( .1f , .13f , .26f ) , Color.white , day ) * book.brightness;
        var   sun   = sunManager != null ? sunManager.sun : null;
        Color glow  = sun != null ? sun.color.linear * Mathf.Min( sun.intensity , 1.3f ) : Color.white;
        glow *= Mathf.Clamp01( SunDirection.y * 6 + .3f ) * book.brightness;

        Shader.SetGlobalTexture( Ids.Noise , noise );
        Shader.SetGlobalVector( Ids.Cam , at );
        Shader.SetGlobalVector( Ids.CamVel , camVel );
        Shader.SetGlobalFloat( Ids.Time , time );
        Shader.SetGlobalVector( Ids.SkyA , before.sky );
        Shader.SetGlobalVector( Ids.SkyB , after.sky );
        Shader.SetGlobalVector( Ids.FallA , before.fall );
        Shader.SetGlobalVector( Ids.FallB , after.fall );
        Shader.SetGlobalVector( Ids.AirA , before.air );
        Shader.SetGlobalVector( Ids.AirB , after.air );
        Shader.SetGlobalVector( Ids.CloudA , before.cloud );
        Shader.SetGlobalVector( Ids.CloudB , after.cloud );
        Shader.SetGlobalVector( Ids.Wind , Wind );
        Shader.SetGlobalVector( Ids.AirMove , blown );
        Shader.SetGlobalVector( Ids.Lean , rainManager.Lean );
        Shader.SetGlobalFloat( Ids.Sea , world.sea );
        Shader.SetGlobalVector( Ids.SeaMiddle , world.seaMiddle );
        Shader.SetGlobalFloat( Ids.Ground , world.ground );
        Shader.SetGlobalFloat( Ids.Ceiling , world.ceiling );
        Shader.SetGlobalVector( Ids.Middle , world.middle );
        Shader.SetGlobalVector( Ids.Sun , SunDirection );
        Shader.SetGlobalVector( Ids.SunColor , glow );
        Shader.SetGlobalVector( Ids.Light , light );
        Shader.SetGlobalVector( Ids.SplitDir , SplitWay() );

        var proj = cam.projectionMatrix;
        Shader.SetGlobalFloat( Ids.Pixel , 2 / ( proj.m11 * Mathf.Max( cam.pixelHeight , 1 ) ) );
        Shader.SetGlobalMatrix( Ids.CamToWorld , cam.cameraToWorldMatrix );
        Shader.SetGlobalVector( Ids.Frustum , new Vector4( proj.m00 , proj.m11 , proj.m02 , proj.m12 ) );
        Shader.SetGlobalMatrix( Ids.VP , GL.GetGPUProjectionMatrix( proj , true ) * cam.worldToCameraMatrix );
        Shader.SetGlobalFloat( Ids.FogOpens , book.fogOpens );
    }

    static class Ids
    {
        static int Id( string name ) => Shader.PropertyToID( name );
        public static readonly int Noise = Id( "_WeatherNoise" ) , Cam = Id( "_WeatherCam" ) , CamVel = Id( "_WeatherCamVel" ) , Time = Id( "_WeatherTime" ) ,
            SkyA = Id( "_WeatherSkyA" ) , SkyB = Id( "_WeatherSkyB" ) , FallA = Id( "_WeatherFallA" ) , FallB = Id( "_WeatherFallB" ) ,
            AirA = Id( "_WeatherAirA" ) , AirB = Id( "_WeatherAirB" ) , CloudA = Id( "_WeatherCloudA" ) , CloudB = Id( "_WeatherCloudB" ) ,
            Wind = Id( "_WeatherWind" ) , AirMove = Id( "_WeatherAirMove" ) , Lean = Id( "_WeatherLean" ) , Sea = Id( "_WeatherSea" ) , SeaMiddle = Id( "_WeatherSeaMiddle" ) ,
            Ground = Id( "_WeatherGround" ) , Ceiling = Id( "_WeatherCeiling" ) , Middle = Id( "_WeatherMiddle" ) , Sun = Id( "_WeatherSun" ) , SunColor = Id( "_WeatherSunColor" ) , Light = Id( "_WeatherLight" ) ,
            SplitDir = Id( "_WeatherSplitDir" ) , Pixel = Id( "_WeatherPixel" ) , CamToWorld = Id( "_WeatherCamToWorld" ) , Frustum = Id( "_WeatherFrustum" ) ,
            AirTex = Id( "_WeatherAirTex" ) , AirSize = Id( "_WeatherAirSize" ) , VP = Id( "_WeatherVP" ) ,
            FogOpens = Id( "_WeatherFogOpens" );
    }

}
