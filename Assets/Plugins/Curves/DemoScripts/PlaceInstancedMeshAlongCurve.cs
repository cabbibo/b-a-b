using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Unity.Mathematics.math;
using Unity.Mathematics;



using MagicCurve;


[ExecuteInEditMode]

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(Curve))]
public class PlaceInstancedMeshAlongCurve : MonoBehaviour
{

    public Curve curve;
    public int numberOfObjects;
    public float scaleMultiplier;
    public Vector3 offset;
    public Mesh mesh;

    MeshFilter filter;
    Mesh builtMesh;

    void OnDestroy()
    {
        Curve.DestroyMesh(ref builtMesh);
    }


    public void OnEnable(){
        filter = GetComponent<MeshFilter>();
        curve = GetComponent<Curve>();
        curve.BakeChanged.RemoveListener(BuildMesh);
        curve.BakeChanged.AddListener(BuildMesh);
        if (curve.bakedPoints != null && curve.bakedPoints.Length > 0) BuildMesh(curve);
    }

    public void OnDisable(){
        if (curve != null) curve.BakeChanged.RemoveListener(BuildMesh);
    }
    void BuildMesh(Curve c){

        if (mesh == null || numberOfObjects <= 0) return;

        CombineInstance[] combine = new CombineInstance[numberOfObjects];

        for(int i = 0; i < numberOfObjects; i++){

            float val = (float)i/numberOfObjects;

            float3 p; float3 f; float3 u; float3 r; float s;

            curve.GetDataFromValueAlongCurve(val,out p,out f,out u,out r,out s);

            combine[i].transform = transform.worldToLocalMatrix * Matrix4x4.TRS( p + f * offset.z + u * offset.y + r * offset.x, Quaternion.LookRotation( f,u) , Vector3.one * s * scaleMultiplier);
            combine[i].mesh = mesh;




        }
        // GO ahead and combine the meshes 
        // ( using the big index incase there are too many verts! )
        Mesh m = Curve.ReuseMesh(ref builtMesh, name + " (curve mesh)");
        m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.CombineMeshes(combine);
        filter.sharedMesh = m;


    }

}
