using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
// ( just these : Crest has a [Range] of its own )
using OceanRenderer = Crest.OceanRenderer;
using UnderwaterRenderer = Crest.UnderwaterRenderer;

/*

    How it looks under water : beams coming down , lines of light on the floor , haze , the surface from
    below , and specks drifting past .

    You don't have to put it anywhere . Wherever there's a Crest ocean and a camera with an Underwater Renderer
    it just happens ( in the scene view too ) , in the colour of that ocean's material . While you play there's an
    "Underwater look" object you can play with . Put one of these in a scene to give that scene its own numbers .

    It only costs anything while the camera's in the water , or nearly .

    The drawing is UnderwaterLook.hlsl ( the water ) and underwaterLook.shader ( the light and the specks ) .

*/
[ExecuteAlways]
public class UnderwaterLook : MonoBehaviour
{

    [Tooltip( "Off = how Crest does it" )]
    public bool on = true;

    [Header( "The water" )]
    [Tooltip( "How far you can see . 1 = as far as the ocean material and the camera's Underwater Renderer say" )]
    [Range( .2f , 6 )] public float clear = 2.4f;
    [Tooltip( "How much the water itself glows" )]
    [Range( 0 , 3 )] public float glow = .24f;
    [Tooltip( "How much brighter it is on the sun's side" )]
    [Range( 0 , 4 )] public float glowTowardsSun = 1.5f;
    [Tooltip( "How much of the red , green and blue gets lost every metre down" )]
    public Vector3 lostPerMetre = new Vector3( .13f , .055f , .022f );

    [Tooltip( "Another colour than the ocean material's . Its alpha is how much , 0 = keep the island's own" )]
    public Color otherColor = new Color( .05f , .45f , .85f , 0 );

    [Header( "Beams" )]
    [Range( 0 , 6 )] public float beams = 1.8f;
    [Tooltip( "Bigger = fewer , wider ones" )]
    [Range( 4 , 80 )] public float beamSize = 26;
    [Tooltip( "How far away you can see them" )]
    [Range( 5 , 120 )] public float beamsReach = 60;
    [Tooltip( "Low = soft , high = separate shafts" )]
    [Range( .5f , 5 )] public float beamContrast = 2.2f;

    [Tooltip( "On top of the sun's colour . Warm it up for murky water" )]
    public Color beamColor = Color.white;

    [Header( "Lines of light on things" )]
    [Range( 0 , 4 )] public float lines = 1.6f;
    [Tooltip( "Metres until the pattern repeats . Bigger = bigger pattern" )]
    [Range( 2 , 40 )] public float lineSize = 13;
    [Tooltip( "How deep they're the sharpest" )]
    public float sharpestAt = 8;
    [Tooltip( "Deeper than this there aren't any" )]
    public float goneBelow = 60;
    [Tooltip( "How fast the light moves" )]
    [Range( 0 , 2 )] public float speed = .7f;

    [Header( "The surface , from below" )]
    [Tooltip( "How bright the sky is through it" )]
    [Range( 0 , 4 )] public float skyBrightness = 2.2f;
    [Tooltip( "The sun coming through it" )]
    [Range( 0 , 4 )] public float glitter = 1;
    [Tooltip( "More = more broken up" )]
    [Range( 0 , 3 )] public float ripples = 2;
    [Range( 2 , 40 )] public float rippleSize = 11;

    [Header( "Specks" )]
    [Range( 0 , 8000 )] public int specks = 3000;
    [Tooltip( "Metres" )]
    public float speckSize = .018f;
    [Range( 0 , 4 )] public float speckBrightness = 2.5f;
    [Tooltip( "How far around you they are" )]
    public float specksReach = 12;
    public Vector3 speckDrift = new Vector3( .05f , -.03f , .03f );

    [Header( "The sun" )]
    [Tooltip( "Empty = the scene's sun" )]
    public Light sun;
    [Tooltip( "A dim sun counts as at least this bright , a bright one as at most" )]
    public Vector2 sunBetween = new Vector2( .6f , 1.4f );


    // the one that's in charge : the last one placed in a scene , or the one that makes itself
    static readonly List<UnderwaterLook> placed = new List<UnderwaterLook>();
    static UnderwaterLook ownOne;
    static UnderwaterLook inCharge => placed.Count > 0 ? placed[placed.Count - 1] : ownOne;

    const int waves      = 28;
    const int slopeSize  = 256;
    const int lightSize  = 512;
    const int lightSheet = 256; // squares across

    static readonly Vector4[] waveNow = new Vector4[waves];
    static Vector4[]          waveIs; // which way , slope , where it starts
    static Material      material;
    static RenderTexture slopes;
    static RenderTexture lit;
    static Light         foundSun;
    static float         lookForSunAt;
    static int           madeAt = -1;


    // TURNING ITSELF ON

#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
#endif
    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.BeforeSceneLoad )]
    static void Listen()
    {
        UnderwaterRenderer.BeforeEffect -= Before;
        UnderwaterRenderer.AfterEffect  -= After;
        UnderwaterRenderer.BeforeEffect += Before;
        UnderwaterRenderer.AfterEffect  += After;
        foundSun     = null;
        lookForSunAt = 0;
        madeAt       = -1;
        // the one from before you pressed play is hidden , this way you get one you can see
        if ( Application.isPlaying && ownOne != null ) DestroyImmediate( ownOne.gameObject );
    }

    void OnEnable()
    {
        if ( this != ownOne && gameObject.hideFlags != HideFlags.HideAndDontSave && !placed.Contains( this ) ) placed.Add( this );
    }

    void OnDisable() => placed.Remove( this );

    static void MakeOwnOne()
    {
        // left over from before the scripts changed
        foreach ( var old in Resources.FindObjectsOfTypeAll<UnderwaterLook>() )
            if ( old.hideFlags == HideFlags.HideAndDontSave || old.gameObject.hideFlags == HideFlags.HideAndDontSave ) DestroyImmediate( old.gameObject );

        // ( switched off while it's made , so it doesn't think it was placed )
        var go = new GameObject( "Underwater look" );
        go.SetActive( false );
        ownOne = go.AddComponent<UnderwaterLook>();
        if ( Application.isPlaying ) DontDestroyOnLoad( go );
        else go.hideFlags = HideFlags.HideAndDontSave;
        go.SetActive( true );
    }


    // DRAWING ( Crest calls these , only when the camera's near the water )

    static void Before( CommandBuffer commands , Camera cam )
    {
        placed.RemoveAll( p => p == null );
        if ( inCharge == null ) MakeOwnOne();
        if ( !inCharge.on || !Ready() ) {
            Shader.SetGlobalFloat( _Look , 0 );
            return;
        }
        inCharge.Set( commands );
    }

    static void After( CommandBuffer commands , Camera cam )
    {
        if ( inCharge != null && inCharge.on && material != null ) inCharge.DrawSpecks( commands , cam );
    }

    static bool Ready()
    {
        if ( material == null ) {
            var shader = Resources.Load<Shader>( "Shaders/Special/underwaterLook" );
            if ( shader == null || !shader.isSupported ) return false;
            material = new Material( shader ) { hideFlags = HideFlags.HideAndDontSave };
        }
        if ( slopes == null ) slopes = Texture( slopeSize , RenderTextureFormat.RGHalf , "Underwater ripples" );
        if ( lit == null )    lit    = Texture( lightSize , RenderTextureFormat.RHalf , "Underwater light" );
        if ( waveIs == null ) MakeWaves();
        return true;
    }

    static RenderTexture Texture( int size , RenderTextureFormat format , string name )
    {
        var t = new RenderTexture( size , size , 0 , format , RenderTextureReadWrite.Linear ) {
            name = name , wrapMode = TextureWrapMode.Repeat , filterMode = FilterMode.Trilinear , anisoLevel = 4 ,
            useMipMap = true , autoGenerateMips = false , hideFlags = HideFlags.HideAndDontSave
        };
        t.Create();
        return t;
    }

    // a handful of waves going mostly one way , whole ones so it tiles
    static void MakeWaves()
    {
        var random = new System.Random( 7 );
        float R() => (float)random.NextDouble();
        waveIs = new Vector4[waves];
        for ( int i = 0; i < waves; i++ ) {
            float   along = Mathf.Lerp( 1.4f , 11 , Mathf.Pow( ( i + R() ) / waves , 1.5f ) );
            float   angle = ( R() + R() - 1 ) * 2.2f + .6f;
            Vector2 way   = new Vector2( Mathf.Round( Mathf.Cos( angle ) * along ) , Mathf.Round( Mathf.Sin( angle ) * along ) );
            if ( way == Vector2.zero ) way.x = 1;
            waveIs[i] = new Vector4( way.x , way.y , .085f / Mathf.Pow( way.magnitude , .35f ) , R() * Mathf.PI * 2 );
        }
    }

    void Set( CommandBuffer commands )
    {
        var   ocean = OceanRenderer.Instance;
        float time  = Application.isPlaying ? Time.time : Time.realtimeSinceStartup;

        FindSun( out Vector3 toSun , out Color sunColor );
        // water bends it to be more straight down
        toSun.y        = Mathf.Max( toSun.y , .12f );
        toSun          = toSun.normalized;
        Vector3 inside = new Vector3( toSun.x / 1.333f , 0 , toSun.z / 1.333f );
        inside.y       = Mathf.Sqrt( 1 - inside.sqrMagnitude );

        Shader.SetGlobalFloat( _Look , 1 );
        Shader.SetGlobalVector( _SunAir , toSun );
        Shader.SetGlobalVector( _SunWater , inside );
        Shader.SetGlobalVector( _SunColor , sunColor );
        Shader.SetGlobalVector( _Absorb , lostPerMetre );
        Shader.SetGlobalVector( _Haze , new Vector4( 1 / Mathf.Max( clear , .01f ) , glow , glowTowardsSun , 0 ) );
        Shader.SetGlobalVector( _Color , otherColor.linear );
        Shader.SetGlobalVector( _Beams , new Vector4( beams , beamSize , beamsReach , beamContrast ) );
        Shader.SetGlobalVector( _BeamColor , beamColor.linear );
        Shader.SetGlobalVector( _Lines , new Vector4( lines , lineSize , Mathf.Max( sharpestAt , .5f ) , Mathf.Max( goneBelow , 1 ) ) );
        Shader.SetGlobalVector( _Surface , new Vector4( skyBrightness , glitter , ripples , rippleSize ) );
        Shader.SetGlobalTexture( _Caustics , lit );
        Shader.SetGlobalTexture( _Ripples , slopes );

        // once a frame , however many cameras
        if ( madeAt == Time.frameCount && Application.isPlaying ) return;
        madeAt = Time.frameCount;

        // short waves go slower , like real ones
        for ( int i = 0; i < waves; i++ ) {
            var   w    = waveIs[i];
            float fast = Mathf.Sqrt( 9.8f * 2 * Mathf.PI * new Vector2( w.x , w.y ).magnitude / lineSize );
            waveNow[i] = new Vector4( w.x , w.y , w.z , Mathf.Repeat( w.w - time * speed * fast , Mathf.PI * 2 ) );
        }
        material.SetVectorArray( "_Waves" , waveNow );
        material.SetTexture( "_Ripples" , slopes );
        material.SetFloat( "_Bend" , .11f );
        material.SetFloat( "_Size" , lightSize );
        material.SetInt( "_Across" , lightSheet );

        commands.SetRenderTarget( slopes );
        commands.DrawProcedural( Matrix4x4.identity , material , 0 , MeshTopology.Triangles , 3 );
        commands.GenerateMips( slopes );
        commands.SetRenderTarget( lit );
        commands.ClearRenderTarget( false , true , Color.clear );
        commands.DrawProcedural( Matrix4x4.identity , material , 1 , MeshTopology.Triangles , lightSheet * lightSheet * 6 );
        commands.GenerateMips( lit );
    }

    void FindSun( out Vector3 to , out Color color )
    {
        var l = sun != null ? sun : RenderSettings.sun != null ? RenderSettings.sun : OceanRenderer.Instance._primaryLight;
        if ( l == null || !l.isActiveAndEnabled ) {
            if ( ( foundSun == null || !foundSun.isActiveAndEnabled ) && Time.realtimeSinceStartup > lookForSunAt ) {
                lookForSunAt = Time.realtimeSinceStartup + 2;
                foundSun     = null;
                foreach ( var o in FindObjectsByType<Light>( FindObjectsSortMode.None ) )
                    if ( o.type == LightType.Directional && ( foundSun == null || o.intensity > foundSun.intensity ) ) foundSun = o;
            }
            l = foundSun;
        }

        if ( l == null ) {
            to    = new Vector3( .35f , .8f , .3f );
            color = Color.white * sunBetween.x;
            return;
        }

        to       = -l.transform.forward;
        color    = l.color.linear * l.intensity;
        float how = Mathf.Max( color.maxColorComponent , .001f );
        color   *= Mathf.Clamp( how , sunBetween.x , sunBetween.y ) / how;
    }

    void DrawSpecks( CommandBuffer commands , Camera cam )
    {
        if ( specks <= 0 || speckBrightness <= 0 || cam.orthographic ) return;
        var p = OceanRenderer.Instance.UnderwaterDepthFogDensity / Mathf.Max( clear , .01f );

        material.SetVector( "_Specks" , new Vector4( speckSize , speckBrightness , specksReach , Application.isPlaying ? Time.time : Time.realtimeSinceStartup % 10000 ) );
        material.SetVector( "_SpecksDrift" , speckDrift );
        material.SetVector( "_SpecksThick" , new Vector4( p.x , p.y , p.z , OceanRenderer.Instance.SeaLevel ) );
        material.SetFloat( "_SpecksPixel" , Mathf.Tan( cam.fieldOfView * Mathf.Deg2Rad * .5f ) * 2 / cam.pixelHeight );
        commands.DrawProcedural( Matrix4x4.identity , material , 2 , MeshTopology.Triangles , specks * 6 );
    }


    static readonly int _Look     = Shader.PropertyToID( "_UnderwaterLook" );
    static readonly int _SunAir   = Shader.PropertyToID( "_UnderwaterSunAir" );
    static readonly int _SunWater = Shader.PropertyToID( "_UnderwaterSunWater" );
    static readonly int _SunColor = Shader.PropertyToID( "_UnderwaterSunColor" );
    static readonly int _Absorb   = Shader.PropertyToID( "_UnderwaterAbsorb" );
    static readonly int _Haze     = Shader.PropertyToID( "_UnderwaterHaze" );
    static readonly int _Color    = Shader.PropertyToID( "_UnderwaterColor" );
    static readonly int _Beams    = Shader.PropertyToID( "_UnderwaterBeams" );
    static readonly int _BeamColor = Shader.PropertyToID( "_UnderwaterBeamColor" );
    static readonly int _Lines    = Shader.PropertyToID( "_UnderwaterLines" );
    static readonly int _Surface  = Shader.PropertyToID( "_UnderwaterSurface" );
    static readonly int _Caustics = Shader.PropertyToID( "_UnderwaterCaustics" );
    static readonly int _Ripples  = Shader.PropertyToID( "_UnderwaterRipples" );

}
