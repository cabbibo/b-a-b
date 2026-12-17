using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[ExecuteAlways]
public class ShardShaderValues : MonoBehaviour
{

    public float hueStart = 1;
    public float hueSize = 1;
    public float noiseSpeed = 1;
    public float noiseSize = 10;
    [Range(1, 6)] public float octaves = 1;
    public float saturation = .8f;
    public float lightness = 1;
    public float contrast = 1;
    public float _ColorMultiplier = 1;
    public float _CenterOrbFalloff = .5f;
    public float _CenterOrbFalloffSharpness = .5f;
    public float _CenterOrbImportance = 1;

    public float _DeltaStepSize = .1f;

    [Tooltip( "brightest any channel can get ( 2.5 = how it always was ). Lower it so text over it can be read" )]
    public float maxBrightness = 2.5f;

    // drop renderers in here to drive them directly
    public List<Renderer> extraRenderers = new List<Renderer>();
    // also grab any renderer underneath us whose material uses the shard values
    public bool autoGatherChildren = true;

    private List<Renderer> renderers = new List<Renderer>();
    private MaterialPropertyBlock mpb;

    void OnEnable() { GatherRenderers(); }
    void OnTransformChildrenChanged() { GatherRenderers(); }
    void OnValidate() { GatherRenderers(); }

    // every renderer on us or underneath us whose material uses the shard values
    // (skips anything that has its own closer ShardShaderValues)
    void GatherRenderers()
    {
        renderers.Clear();
        foreach (var r in extraRenderers)
        {
            if (r != null && !renderers.Contains(r)) renderers.Add(r);
        }

        if (!autoGatherChildren) return;

        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r.GetComponentInParent<ShardShaderValues>(true) != this) continue;
            foreach (var m in r.sharedMaterials)
            {
                if (m != null && m.HasProperty("_HueStart"))
                {
                    if (!renderers.Contains(r)) renderers.Add(r);
                    break;
                }
            }
        }
    }

    // Update is called once per frame
    void Update()
    {

        // in editor, pick up renderers/materials as they get added or swapped
        if (!Application.isPlaying) GatherRenderers();

        if (mpb == null)
        {
            mpb = new MaterialPropertyBlock();
        }

        // dont *NEED* to have a renderer attached!
        foreach (var renderer in renderers)
        {
            if (renderer == null) continue;
            if (CrystalDrop.lookRenderers.Contains(renderer)) continue; // a crystal drop's piece : its look drives it

            renderer.GetPropertyBlock(mpb);
            mpb.SetFloat("_HueStart", hueStart);
            mpb.SetFloat("_HueSize", hueSize);
            mpb.SetFloat("_NoiseSpeed", noiseSpeed);
            mpb.SetFloat("_NoiseSize", noiseSize);
            mpb.SetFloat("_Octaves", octaves);
            mpb.SetFloat("_Saturation", saturation);
            mpb.SetFloat("_Lightness", lightness);
            mpb.SetFloat("_Contrast", contrast);
            mpb.SetFloat("_ColorMultiplier", _ColorMultiplier);
            mpb.SetFloat("_CenterOrbFalloff", _CenterOrbFalloff);
            mpb.SetFloat("_CenterOrbFalloffSharpness", _CenterOrbFalloffSharpness);
            mpb.SetFloat("_CenterOrbImportance", _CenterOrbImportance);
            mpb.SetFloat("_DeltaStepSize", _DeltaStepSize);
            mpb.SetFloat("_MaxBrightness", maxBrightness);
            renderer.SetPropertyBlock(mpb);
        }

    }
}
