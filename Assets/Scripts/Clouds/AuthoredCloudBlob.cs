using UnityEngine;

/*

    One lump of an AuthoredCloud : a ball , moved , turned and squashed with its transform ( its scale is its radius ).
    Blobs melt into each other where they're close. Has to be somewhere under the AuthoredCloud.

*/
[ExecuteAlways]
public class AuthoredCloudBlob : MonoBehaviour
{
    [Range( -2f , 2f ) , Tooltip( "How much cloud it adds. Below 0 it carves some out instead" )]
    public float amount = 1;

#if UNITY_EDITOR
    // only while something in this cloud is selected , then you can click the blobs in the scene view
    void OnDrawGizmos()
    {
        var picked = UnityEditor.Selection.activeTransform;
        if ( picked == null ) return;

        var cloud = GetComponentInParent<AuthoredCloud>();
        if ( cloud == null || !picked.IsChildOf( cloud.transform ) ) return;

        Gizmos.matrix = transform.localToWorldMatrix;

        Gizmos.color = new Color( 1 , 1 , 1 , 0 );
        Gizmos.DrawSphere( Vector3.zero , .7f ); // ( not seen , just for clicking on )

        var c = amount < 0 ? new Color( 1 , .4f , .3f ) : new Color( 1 , .85f , .95f );
        c.a = picked == transform ? 1 : .25f;
        Gizmos.color = c;
        Gizmos.DrawWireSphere( Vector3.zero , 1 );
    }
#endif
}
