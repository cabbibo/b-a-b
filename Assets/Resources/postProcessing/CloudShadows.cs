using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.PostProcessing;

/*

    The clouds' shadow , hard , like they're solid : a depth map of them from the sun , made before each camera that wants it
    draws , with the clouds' own settings ( globals , from CloudsEffect ) so it lines up with the ones you see.
    Only out to Shadow Distance ( on the clouds ) from the camera : closer is sharper , it's the same pixels over less.

    Goes into the sun's screen space shadow mask , so everything that receives the sun's shadows gets the clouds' too ,
    without its shader knowing ( Ground Shadow , on the clouds ). The raymarched fog reads the map itself.
    Any other shader can : CloudShadow.cginc

    CloudsEffect and FogEffect ask for it every frame ( Want ) , so it stops by itself when they do.

*/
public static class CloudShadows
{
    const int        mapSize   = 1024;
    const float      lowestSun = .1f; // ( the sun's height the shadows stop getting longer at )
    const string     maskName  = "Cloud Shadows";
    const LightEvent when      = LightEvent.AfterScreenspaceMask;

    static readonly Dictionary<Camera , float> wanted = new(); // and how much on the ground

    static float         distance = 1500;
    static RenderTexture map;
    static Material      material;
    static CommandBuffer draw , mask;
    static Light         sun , maskOn;
    static Camera        mapFor;

    // 0 once the sun's down
    static float SunUp => Mathf.Clamp01( Shader.GetGlobalVector( "_CloudSunDir" ).y / lowestSun );

    static CloudShadows()
    {
        Camera.onPreCull += BeforeCamera;
        #if UNITY_EDITOR
        UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Release;
        #endif
    }

    // For the next time this camera draws
    public static void Want( Camera camera , float ground = 0 )
    {
        wanted.TryGetValue( camera , out float already );
        wanted[camera] = Mathf.Max( already , ground );
    }

    public static void Set( Light light , float shadowDistance )
    {
        sun      = light;
        distance = Mathf.Max( 10 , shadowDistance );
    }

    // How much of amount to use , for a camera that's drawing now : 0 if there's no map for it
    public static float Amount( Camera camera , float amount )
    {
        return mapFor == camera ? amount * SunUp : 0;
    }

    static void BeforeCamera( Camera camera )
    {
        bool wants = wanted.TryGetValue( camera , out float ground );
        wanted.Remove( camera );

        // ones without post ( reflections ) see the shadows of whichever drew before them
        if ( !wants && !camera.TryGetComponent<PostProcessLayer>( out _ ) ) {
            return;
        }

        bool on = wants && SunUp > 0 && Shader.GetGlobalFloat( "_CloudsOn" ) > .5f && Shader.GetGlobalTexture( "_CloudShapeTex" ) != null && Setup();
        mapFor  = on ? camera : null;
        ground  = on ? ground * SunUp : 0;

        if ( on ) {
            DrawMap( camera.transform.position );
        }

        Shader.SetGlobalFloat( "_CloudGroundShadow" , ground );
        PutMaskOn( ground > 0 ? sun : null );
    }

    static bool Setup()
    {
        if ( material == null ) {
            var shader = Shader.Find( "Hidden/CloudShadow" );
            if ( shader == null || !shader.isSupported ) return false;
            material = new Material( shader ) { hideFlags = HideFlags.HideAndDontSave };
        }

        if ( map == null ) {
            map = new RenderTexture( mapSize , mapSize , 0 , RenderTextureFormat.RFloat ) {
                name = "Cloud Shadow Map" , filterMode = FilterMode.Point , wrapMode = TextureWrapMode.Clamp , hideFlags = HideFlags.HideAndDontSave
            };
        }

        draw ??= new CommandBuffer { name = "Cloud Shadow Map" };
        return true;
    }

    static void DrawMap( Vector3 cam )
    {
        // around where the camera's shadowed from , moved a whole pixel at a time so the shadows don't shimmer
        Vector3 sunDir = Shader.GetGlobalVector( "_CloudSunDir" );
        Vector3 middle = cam + sunDir / Mathf.Max( sunDir.y , lowestSun ) * ( Shader.GetGlobalFloat( "_CloudBottom" ) - cam.y );
        float   mapMeters = distance * 2.5f; // ( it fades out over the outer part of the map , past the distance )
        float   pixel  = mapMeters / mapSize;

        Shader.SetGlobalVector( "_CloudShadowArea" , new Vector4( Mathf.Round( middle.x / pixel ) * pixel , Mathf.Round( middle.z / pixel ) * pixel , mapMeters , lowestSun ) );
        Shader.SetGlobalFloat( "_CloudShadowSize" , mapSize );
        Shader.SetGlobalTexture( "_CloudShadowMap" , map );

        var before = RenderTexture.active;
        draw.Clear();
        draw.SetRenderTarget( map );
        draw.DrawProcedural( Matrix4x4.identity , material , 0 , MeshTopology.Triangles , 3 );
        Graphics.ExecuteCommandBuffer( draw );
        RenderTexture.active = before;
    }

    static void PutMaskOn( Light light )
    {
        if ( maskOn == light ) return;

        TakeMaskOff( maskOn );
        maskOn = light;
        if ( light == null ) return;

        TakeMaskOff( light ); // ( one left from before scripts reloaded would darken it twice )

        if ( mask == null ) {
            // the mask's what's being drawn to at this point
            mask = new CommandBuffer { name = maskName };
            mask.DrawProcedural( Matrix4x4.identity , material , 1 , MeshTopology.Triangles , 3 );
        }

        light.AddCommandBuffer( when , mask );
    }

    static void TakeMaskOff( Light light )
    {
        if ( light == null ) return;

        foreach (var b in light.GetCommandBuffers( when )) {
            if ( b.name == maskName ) light.RemoveCommandBuffer( when , b );
        }
    }

    static void Release()
    {
        Camera.onPreCull -= BeforeCamera;
        TakeMaskOff( maskOn );
        if ( map != null ) Object.DestroyImmediate( map );
        if ( material != null ) Object.DestroyImmediate( material );
        draw?.Release();
        mask?.Release();
    }
}
