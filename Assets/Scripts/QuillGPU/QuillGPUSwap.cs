using System.Collections.Generic;
using UnityEngine;

// Sits on a QuillGPURenderer copy of some mesh art ( made by GameObject / Quill GPU / Make GPU Copy ) :
// flip useGPU to compare the two in place. Turns the original's renderers off with forceRenderingOff ,
// which isn't saved , so the original scene is untouched.
// gpuCollision : the copy's own colliders ( built from the strokes ) on , the original's off - or the other way round.
// ( that one does change the original's colliders , turned back on when this goes off )
[ExecuteAlways]
public class QuillGPUSwap : MonoBehaviour
{
    public Transform original;
    [Tooltip( "More originals , for a copy whose pieces sit all over the level : only these pieces hide , not what's next to them" )]
    public Transform[] moreOriginals = new Transform[0];
    public bool useGPU = true;
    public bool gpuCollision = true;
    [Tooltip( "Which collision version every renderer under this uses ( dropdown below : versions are folders of meshes next to the bakes , " +
              "made by QuillGPUCollisionVersions ) . Empty = each bake's own" )]
    public string collisionVersion = "";

    [Header( "Every renderer under this" )]
    [Tooltip( "How far a stroke's shape may be off , as % of the screen height : bigger = coarser LODs sooner , fewer triangles" )]
    [Range( .005f , 5 )] public float maxErrorPercent = .15f;
    [Tooltip( "Strokes smaller than this % of the screen height aren't drawn" )]
    [Range( 0 , 10 )] public float cullPercent = .2f;
    [Tooltip( "Strokes dither in from the cull size to ( 1 + this ) x the cull size , instead of popping. 0 = pop" )]
    [Range( 0 , 4 )] public float fadeBand = 1;
    [Tooltip( "LOD switches cross fade instead of popping : the next coarser LOD fades in over this much of the way to where it takes over. 0 = pop" )]
    [Range( 0 , 1 )] public float lodFadeBand = .5f;

    void OnEnable()
    {
        Apply();
        ApplyCollision();
    }

    void OnValidate()
    {
        Apply();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall += () => { if ( this != null && isActiveAndEnabled ) ApplyCollision(); }; // ( can't add colliders in OnValidate )
#endif
    }

    void OnDisable()
    {
        SetOriginal( true );
        SetOriginalColliders( true );
        foreach (var r in GetComponentsInChildren<QuillGPURenderer>( true )) r.hidden = false;
    }

    void Apply()
    {
        if ( !isActiveAndEnabled ) return;
        SetOriginal( !useGPU );
        foreach (var r in GetComponentsInChildren<QuillGPURenderer>( true )) {
            r.hidden = !useGPU; // not enabled = false : that would unload them , and turning back on loads it all again
            r.maxErrorPercent = maxErrorPercent;
            r.cullPercent = cullPercent;
            r.fadeBand = fadeBand;
            r.lodFadeBand = lodFadeBand;
        }
#if UNITY_EDITOR
        UnityEditor.SceneView.RepaintAll();
#endif
    }

    void ApplyCollision()
    {
        if ( !isActiveAndEnabled ) return;
        foreach (var r in GetComponentsInChildren<QuillGPURenderer>( true )) {
            r.collision = gpuCollision;
            r.SyncCollider();
        }
        SetOriginalColliders( !gpuCollision );
    }

    void SetOriginal( bool on )
    {
        foreach (var o in Originals()) foreach (var r in o.GetComponentsInChildren<Renderer>( true )) r.forceRenderingOff = !on;
    }

    void SetOriginalColliders( bool on )
    {
        foreach (var o in Originals()) foreach (var c in o.GetComponentsInChildren<Collider>( true )) c.enabled = on;
    }

    IEnumerable<Transform> Originals()
    {
        if ( original != null ) yield return original;
        if ( moreOriginals == null ) yield break;
        foreach (var o in moreOriginals) if ( o != null ) yield return o;
    }
}
