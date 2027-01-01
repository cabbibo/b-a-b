using Crest;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using WrenUtils;

// Hands the level's look to the shaders : LevelLook ( over the whole picture ) and the Cave's own .
// Makes its own post processing volume , nothing to add to a profile . MainTaskWatcher calls it every frame ,
// and the editor does while the preview's on . Off ( and free ) wherever there's no look .
public static class LevelLookDriver
{
    static PostProcessVolume volume;
    static LevelLookEffect   effect;

    // over the islands' own volumes , under FlameDarkness ( 100 )
    const float Priority = 90;

    static readonly int SunDirection = Shader.PropertyToID( "_SunDirection" );

    public static void Apply( LevelLooks looks , int level )
    {
        bool cave = level == MainTask.Cave;
        Shader.SetGlobalFloat( "_CavePlainBefore" , cave ? looks.cave.plainBefore : 0 );
        Shader.SetGlobalFloat( "_CaveRainbowAfter" , cave ? looks.cave.rainbowAfter : 0 );
        Shader.SetGlobalFloat( "_CaveEdge" , cave ? looks.cave.edge : 0 );

        LevelLook look = level switch {
            MainTask.Heaven     => looks.heaven ,
            MainTask.Temple     => looks.temple ,
            MainTask.Desert     => looks.desert ,
            MainTask.Lighthouse => looks.lighthouse ,
            _                   => null // ( the Tree and the City : not yet . The Cave : its own shader )
        };

        // done with the one side and nothing on the other : nothing to draw
        if ( look != null && ( MainTask.Amount <= 0 && look.before <= 0 || MainTask.Amount >= 1 && look.after <= 0 ) ) look = null;

        if ( look == null ) {
            if ( effect != null ) effect.level.value = MainTask.None;
            return;
        }

        if ( volume == null || effect == null ) Make();

        if ( look is TempleLook temple ) {
            var darkness = TempleDarkness();
            temple.inside = darkness != null ? darkness.overall : 0;
        }

        var v = LevelLookEffect.values;
        look.Fill( v.colors , v.numbers );
        v.colors[7] = look.edgeColor.linear;
        v.before    = look.before;
        v.after     = look.after;
        v.edge      = look.edge;
        v.birdKeep  = look.birdKeeps;
        v.bird      = Vector4.zero;

        if ( Application.isPlaying && God.instance != null && God.wren != null ) {
            Vector3 p = God.wren.transform.position;
            v.bird = new Vector4( p.x , p.y , p.z , 3 );
        }

        v.sea = OceanRenderer.Instance != null ? OceanRenderer.Instance.SeaLevel : -1e9f;

        Vector4 sun = Shader.GetGlobalVector( SunDirection );
        v.sun = ( (Vector3)sun ).sqrMagnitude > .01f ? ( (Vector3)sun ).normalized : new Vector3( .4f , .7f , .3f ).normalized;

        effect.level.value = level;
    }

    static FlameDarkness darknessWas;

    static FlameDarkness TempleDarkness()
    {
        if ( darknessWas == null ) darknessWas = Object.FindObjectOfType<FlameDarkness>();
        return darknessWas;
    }

    static void Make()
    {
        Clear();
        effect = ScriptableObject.CreateInstance<LevelLookEffect>();
        effect.enabled.Override( true );
        effect.level.Override( MainTask.None );
        volume = PostProcessManager.instance.QuickVolume( VolumeLayer() , Priority , effect );
    }

    public static void Clear()
    {
        if ( volume != null ) RuntimeUtilities.DestroyVolume( volume , true , true );
        volume = null;
        effect = null;
    }

    // the layer the camera's PostProcessLayer looks for volumes on
    internal static int VolumeLayer()
    {
        var cam   = Application.isPlaying && God.instance != null ? God.camera : Camera.main;
        var layer = cam != null ? cam.GetComponent<PostProcessLayer>() : null;

        if ( layer != null ) {
            int mask = layer.volumeLayer.value;

            for ( int i = 0; i < 32; i++ ) {
                if ( ( mask & ( 1 << i ) ) != 0 ) return i;
            }
        }

        return 0;
    }
}
