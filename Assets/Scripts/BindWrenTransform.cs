using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using IMMATERIA;
using WrenUtils;


public class BindWrenTransform : Binder
{

    public Transform transformToBind;
    public Matrix4x4 transformMatrix;
    public string shaderName = "_Transform";
    public override void Bind()
    {
        if (transformToBind == null) { transformToBind = this.transform; }
        toBind.BindMatrix(shaderName, () => this.transformMatrix);

        // ( unbound it kept whatever was last set on the compute asset , throwing them all ~1500 off ) .
        // Per frame : the compute spawns them _WrenVel * 100 ahead , so ~100 frames ahead of the bird
        toBind.BindVector3("_WrenVel", () => Application.isPlaying && WrenUtils.God.wren != null ? WrenUtils.God.wren.physics.rb.velocity * Time.deltaTime : Vector3.zero);
    }


    public override void WhileLiving(float v)
    {

        if (WrenUtils.God.wren != null)
        {
            //  print("hmmm");
            transformMatrix = WrenUtils.God.wren.transform.localToWorldMatrix;
        }
#if UNITY_EDITOR
        else if (!Application.isPlaying && UnityEditor.SceneView.lastActiveSceneView != null)
        {
            // edit mode : around what the scene view's looking at ( its pivot : F on the wind zone puts them in it )
            var sv = UnityEditor.SceneView.lastActiveSceneView;
            // normalized : the scene view's rotation drifts just off unit length while it animates , and TRS errors on that
            transformMatrix = Matrix4x4.TRS(sv.pivot, sv.rotation.normalized, Vector3.one);
        }
#endif
        else
        {

            // print("hmmmm");
            transformMatrix = transformToBind.localToWorldMatrix;
        }
    }


}
