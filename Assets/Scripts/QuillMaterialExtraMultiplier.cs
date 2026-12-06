using UnityEngine;

/*
    An extra Multiplier for everything under this ( QuillFadeMaterialController ) : each of its renderers that's in here
    gets the controller's multiplier times this. Several up the hierarchy multiply together. Edit mode too
*/
[ExecuteAlways]
public class QuillMaterialExtraMultiplier : MonoBehaviour
{
    public float multiplier = 1;

    // bumped whenever one's added, removed, moved or changed : the controllers look them up again
    public static int version;

    void OnEnable() => version++;
    void OnDisable() => version++;
    void OnValidate() => version++;
    void OnTransformParentChanged() => version++;

    // times every one above r ( and on it )
    public static float For( Renderer r )
    {
        float m = 1;
        foreach (var e in r.GetComponentsInParent<QuillMaterialExtraMultiplier>( true )) {
            if ( e.isActiveAndEnabled ) m *= e.multiplier;
        }
        return m;
    }
}
