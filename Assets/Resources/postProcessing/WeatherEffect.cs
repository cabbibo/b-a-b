using System;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using WrenUtils;

// Puts the weather over the picture ( WeatherManager.Paint ) . Not one to add to a profile : it makes its own volume , and is
// only on while there's weather .
//
// It's a post effect so it can go after the ones that change the whole picture , the clouds and LevelLook : rain's in front of the
// sky , so it can't be there before the sky's been painted . And before bloom and the color grading , so it gets those .
[Serializable]
[PostProcess( typeof(WeatherRenderer) , PostProcessEvent.BeforeStack , "Custom/Weather" )]
public sealed class WeatherEffect : PostProcessEffectSettings
{
    static PostProcessVolume volume;

    public override bool IsEnabledAndSupported( PostProcessRenderContext context )
    {
        return enabled.value && Manager( context.camera ) != null;
    }

    public static WeatherManager Manager( Camera cam )
    {
        if ( !Application.isPlaying || God.instance == null ) return null;
        var weather = God.weatherManager;
        return weather != null && weather.Showing && weather.world.camera == cam ? weather : null;
    }

    // WeatherWorld calls this every frame : makes sure it's there , and that it's the last before the stack
    public static void Keep( Camera cam )
    {
        if ( cam == null || !cam.TryGetComponent( out PostProcessLayer layer ) ) return;

        if ( volume == null ) {
            int on = VolumeLayer( layer );
            if ( on < 0 ) return;
            var effect = CreateInstance<WeatherEffect>();
            effect.enabled.Override( true );
            volume = PostProcessManager.instance.QuickVolume( on , 95 , effect );
            DontDestroyOnLoad( volume.gameObject );
        }

        if ( layer.sortedBundles == null || !layer.sortedBundles.TryGetValue( PostProcessEvent.BeforeStack , out var list ) ) return;
        int at = list.Count - 1;
        while ( at >= 0 && !( list[at].bundle?.settings is WeatherEffect ) ) at--;
        if ( at < 0 || at == list.Count - 1 ) return;
        var mine = list[at];
        list.RemoveAt( at );
        list.Add( mine );
    }

    static int VolumeLayer( PostProcessLayer layer )
    {
        for ( int i = 0; i < 32; i++ ) {
            if ( ( layer.volumeLayer.value & ( 1 << i ) ) != 0 ) return i;
        }

        return -1;
    }
}

public sealed class WeatherRenderer : PostProcessEffectRenderer<WeatherEffect>
{
    public override DepthTextureMode GetCameraFlags()
    {
        return DepthTextureMode.Depth;
    }

    public override void Render( PostProcessRenderContext context )
    {
        context.command.BlitFullscreenTriangle( context.source , context.destination );
        WeatherEffect.Manager( context.camera )?.Paint( context.command , context.destination , context.camera );
    }
}
