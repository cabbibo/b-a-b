using System.Collections.Generic;
using UnityEngine;

/*
 * Where this scene's trees stop being imposters. Each tree is an imposter until it's close , then pops straight to its
 * full mesh ( the prefabs in Extra/Tree/Imposters , each tuned to how close its own pictures hold up ).
 *
 * The quality levels' LOD bias would move that ( Ultra's 4 = full trees four times as far out ) , so while playing this
 * takes the bias back out : the swap is at the same distance on every level. Only trees with an imposter are touched ,
 * and nothing is saved into the scene.
 */
public class ImposterSwap : MonoBehaviour
{
    [Tooltip( "How close a tree gets before it turns into its full mesh. 1 = as tuned ( an ordinary oak or birch 80 m , cypress 60 m , shrub 35 m ) , 2 = twice as close , .5 = twice as far" )]
    [Range( .25f , 4 )] public float holdImposter = 1;

    readonly Dictionary<LODGroup , float> sizes = new(); // each tree's own size , before

    void OnEnable()
    {
        foreach (var lg in FindObjectsByType<LODGroup>( FindObjectsInactive.Include , FindObjectsSortMode.None )) {
            if ( lg.gameObject.scene != gameObject.scene || sizes.ContainsKey( lg ) || !EndsInImposter( lg ) ) continue;
            sizes[lg] = lg.size;
        }
        PerfController.OnLevelChanged += LevelChanged;
        Apply();
    }

    void OnDisable()
    {
        PerfController.OnLevelChanged -= LevelChanged;
        foreach (var kv in sizes) if ( kv.Key != null ) kv.Key.size = kv.Value;
        sizes.Clear();
    }

    void OnValidate() { if ( Application.isPlaying && isActiveAndEnabled ) Apply(); }

    void LevelChanged( PerfLevel level ) => Apply();

    void Apply()
    {
        float k = 1 / Mathf.Max( .01f , QualitySettings.lodBias * holdImposter );
        foreach (var kv in sizes) if ( kv.Key != null ) kv.Key.size = kv.Value * k;
    }

    static bool EndsInImposter( LODGroup lg )
    {
        var lods = lg.GetLODs();
        if ( lods.Length == 0 || lods[^1].renderers.Length == 0 || lods[^1].renderers[0] == null ) return false;
        var m = lods[^1].renderers[0].sharedMaterial;
        return m != null && m.IsKeywordEnabled( "_IMPOSTER" );
    }
}
