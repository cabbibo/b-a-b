using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class QuillFadeMaterialController : MonoBehaviour
{
    public float fade;
    public float multiplier = 1.0f;
    [Range( 0 , 1 ), Tooltip( "0 = grey, 1 = its full colour" )]
    public float saturation = 1.0f;
    public Color color;

    public Transform fadeLocation;


    // Start is called before the first frame update
    void Start()
    {

    }

    MaterialPropertyBlock mpb;
    public Renderer[] renderers;

    // each renderer's QuillMaterialExtraMultipliers ( above it ), multiplied : looked up again when one changes
    float[] extras;
    int     extrasVersion = -1;
    Renderer[] extrasFor;

    void UpdateExtras()
    {
        if (extras != null && extrasFor == renderers && extras.Length == renderers.Length && extrasVersion == QuillMaterialExtraMultiplier.version) return;

        extras = new float[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) extras[i] = renderers[i] != null ? QuillMaterialExtraMultiplier.For(renderers[i]) : 1;
        extrasFor = renderers;
        extrasVersion = QuillMaterialExtraMultiplier.version;
    }

    void doUpdate()
    {

        if (mpb == null)
        {
            mpb = new MaterialPropertyBlock();

        }

        UpdateExtras();

        for (int i = 0; i < renderers.Length; i++)
        {


            renderers[i].GetPropertyBlock(mpb);

            mpb.SetFloat("_Fade", fade);
            mpb.SetColor("_Color", color);
            mpb.SetFloat("_Multiplier", multiplier * extras[i]);
            mpb.SetFloat("_Saturation", saturation);

            if (fadeLocation != null)
            {
                mpb.SetVector("_FadeLocation", fadeLocation.transform.position);
            }
            else
            {
                mpb.SetVector("_FadeLocation", transform.position);
            }


            renderers[i].SetPropertyBlock(mpb);

        }

    }

    // Update is called once per frame
    void Update()
    {
        doUpdate();
    }

    void OnEnable()
    {
        doUpdate();
    }

    // every renderer on this object and everything under it ( inactive ones too )
    [EasyButtons.Button( "Get All Children Renderers" )]
    public void GetAllChildrenRenderers()
    {
#if UNITY_EDITOR
        UnityEditor.Undo.RecordObject( this , "Get All Children Renderers" );
#endif
        renderers = GetComponentsInChildren<Renderer>( true );
        doUpdate();
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty( this );
#endif
    }

    // edit mode : straight away as you drag the sliders
    void OnValidate()
    {
        extrasVersion = -1; // ( the renderers list may have changed in place )
        if (renderers != null) doUpdate();
    }
}
