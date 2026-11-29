using System.Collections;
using System.Collections.Generic;
using UnityEngine;


/*
 * Tints every renderer under this transform (itself included) with one colour, through a
 * MaterialPropertyBlock, so no materials get copied and they all keep sharing / batching.
 * Runs in edit mode too, and re-applies when you change the colour in the inspector.
 */
[ExecuteAlways]
public class SetColorOfChildrenRenderers : MonoBehaviour
{
    public Color color = Color.white;

    [Tooltip("The shader colour property to set. _Color for most shaders.")]
    public string colorProperty = "_Color";

    [Tooltip("Also tint renderers on children that are switched off.")]
    public bool includeInactive = true;

    MaterialPropertyBlock mpb;


    void OnEnable()
    {
        Apply();
    }


#if UNITY_EDITOR
    // changing the colour in the inspector updates right away
    void OnValidate()
    {
        if (isActiveAndEnabled) Apply();
    }
#endif


    public void Apply()
    {
        if (mpb == null) mpb = new MaterialPropertyBlock();

        foreach (Renderer r in GetComponentsInChildren<Renderer>(includeInactive))
        {
            // read the renderer's own block first so anything else already set on it
            // (crysplosion values, portal values...) is kept, then add the colour
            r.GetPropertyBlock(mpb);
            mpb.SetColor(colorProperty, color);
            r.SetPropertyBlock(mpb);
        }
    }


    // set it from code / events
    public void SetColor(Color c)
    {
        color = c;
        Apply();
    }
}
