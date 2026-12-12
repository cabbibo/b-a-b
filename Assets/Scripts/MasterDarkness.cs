using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WrenUtils;

// Turns everything down to dark ( Darkness : 0 off, 1 all the way ), except what's marked to stay lit ( the top
// stencil bit : the New Truth's crystals ), and Keep Lit / anything on Keep Lit Layers, drawn again on top. After the
// transparent things, before post processing, so bloom etc. still work on what's lit. Key Darkness on a cut scene.
// Works in edit mode too ( on the main camera )
[ExecuteAlways]
public class MasterDarkness : MonoBehaviour
{
    [Range(0, 1)] public float darkness;

    [Tooltip("What it fades to ( black = dark )")]
    public Color color = Color.black;

    [Tooltip("Drawn again on top of the darkness, so they stay lit")]
    public List<Renderer> keepLit = new List<Renderer>();

    [Tooltip("Everything on these layers stays lit too ( looked for when the darkness comes on, or Refresh Keep Lit )")]
    public LayerMask keepLitLayers;

    [Tooltip("How many on Keep Lit Layers it's found ( debug : 0 = nothing there, or the layer's not ticked )")]
    public int keptLitFound;

    bool needsRefresh = true;

    Material material;
    CommandBuffer buffer;
    Camera onCamera;

    readonly List<Renderer> onLayers = new List<Renderer>();

    const CameraEvent When = CameraEvent.AfterForwardAlpha;

    void Reset() => keepLitLayers = LayerMask.GetMask("SceneText");

    // looks again next frame : the layers changed, or ( in the editor ) something was added / moved / changed
    void OnValidate() => needsRefresh = true;
    void MarkRefresh() => needsRefresh = true;

    void OnEnable()
    {
        material = new Material(Shader.Find("Hidden/MasterDarkness")) { hideFlags = HideFlags.DontSave };
        buffer = new CommandBuffer { name = "Master Darkness" };
        needsRefresh = true;

#if UNITY_EDITOR
        UnityEditor.EditorApplication.hierarchyChanged += MarkRefresh;
#endif
    }

    void OnDisable()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.hierarchyChanged -= MarkRefresh;
#endif

        Attach(null);
        buffer?.Release();
        buffer = null;

        if (material != null)
        {
            if (Application.isPlaying) Destroy(material);
            else DestroyImmediate(material);
        }
    }

    private static readonly PerfSampler s_perfUpdate = Perf.Sampler( "MasterDarkness.Update" , "Rendering" );
    void Update()
    {
        using var _perf = s_perfUpdate.Auto();
        // only on while it's dark at all ( coming on : what's on the layers now )
        bool wasOn = onCamera != null;
        Attach(darkness > 0 ? (Application.isPlaying && God.camera != null ? God.camera : Camera.main) : null);
        if (onCamera == null) return;
        if (!wasOn || needsRefresh) RefreshKeepLit();

        material.SetFloat("_Darkness", darkness);
        material.SetColor("_Color", color);

        // the darkness, then what stays lit on top of it
        buffer.Clear();
        buffer.DrawProcedural(Matrix4x4.identity, material, 0, MeshTopology.Triangles, 3);

        foreach (var r in keepLit) Redraw(r);
        foreach (var r in onLayers) Redraw(r);
    }

    void Redraw(Renderer r)
    {
        if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) return;

        var mats = r.sharedMaterials;
        for (int i = 0; i < mats.Length; i++)
        {
            if (mats[i] != null) buffer.DrawRenderer(r, mats[i], i);
        }
    }

    // looks for what's on Keep Lit Layers ( call it if something's put there while it's dark )
    [EasyButtons.Button("Refresh Keep Lit")]
    public void RefreshKeepLit()
    {
        needsRefresh = false;
        onLayers.Clear();

        if (keepLitLayers.value != 0)
        {
            foreach (var r in FindObjectsOfType<Renderer>())
            {
                if ((keepLitLayers.value & (1 << r.gameObject.layer)) != 0 && !keepLit.Contains(r)) onLayers.Add(r);
            }
        }

        keptLitFound = onLayers.Count;
    }

    // onto this camera ( off the last one )
    void Attach(Camera cam)
    {
        if (cam == onCamera) return;

        if (onCamera != null && buffer != null) onCamera.RemoveCommandBuffer(When, buffer);
        if (cam != null) cam.AddCommandBuffer(When, buffer);
        onCamera = cam;
    }
}
