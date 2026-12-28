using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MagicCurve;
using static Unity.Mathematics.math;
using Unity.Mathematics;


[ExecuteInEditMode]
public class CurvesOnCurve : MonoBehaviour
{


    public Curve curve;

    public int numTubes = 8;

    [Tooltip("Same seed = same spirals every rebuild. Change it to reroll the look.")]
    public int seed = 1;
    public int lengthSegments = 50;
    public int radialSegments = 6;
    public float radius = 1;

    public float minTubeRadius;
    public float maxTubeRadius;
    public bool applyCurveSizeToTubeSize;

    public float tubeRadiusOsscilateSpeed;
    public float tubeRadiusOsscilateSpeedRandomness;

    public float minOffsetRadius;
    public float maxOffsetRadius;
    public float offsetOsscilateSpeed;
    public float offsetOsscilateSpeedRandomness;
    public bool applyCurveSizeToOffsetSize;

    public float spiralSpeed;
    public float spiralSpeedRandomness;

    [Tooltip("Asset path written by 'Save Mesh'. Saving again overwrites this asset. Clear it to save a new copy.")]
    public string savedMeshPath;


    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }


    Vector3[] positions;
    Vector3[] normals;
    Vector4[] tangents;
    Vector2[] uvs;
    Vector2[] uvs2;
    int[] triangles;

    public int totalVertCount;
    public int totalTriCount;

    MeshFilter filter;
    Mesh builtMesh;

    void OnDestroy()
    {
        Curve.DestroyMesh(ref builtMesh);
    }

    public void OnEnable()
    {
        filter = GetComponent<MeshFilter>();
        curve = GetComponent<Curve>();
        curve.BakeChanged.RemoveListener(OnBaked);
        curve.BakeChanged.AddListener(OnBaked);

        // back on with everything it's under, and the curve hasn't changed : the mesh from before is still right
        bool stillGood = kept && builtMesh != null && filter.sharedMesh == builtMesh;
        kept = false;
        if (stillGood) return;

        if (curve.bakedPoints != null && curve.bakedPoints.Length > 0) BuildMesh(curve);
    }

    // went off along with its object ( not just this component ) while playing : its mesh is kept, and we keep
    // listening to the curve, so it's only built again if the curve gets re-baked in the meantime
    bool kept;

    public void OnDisable()
    {
        kept = Application.isPlaying && !gameObject.activeInHierarchy;
        if (!kept && curve != null) curve.BakeChanged.RemoveListener(OnBaked);
    }

    void OnBaked(Curve c)
    {
        // off : build it when we're back on
        if (!isActiveAndEnabled) { kept = false; return; }
        BuildMesh(c);
    }


    // something else draws these tubes ( CurveOptimizedRenderer, from GetTubePoint ) : don't build our own mesh too
    [System.NonSerialized] public bool externallyRendered;

    void BuildMesh(Curve c)
    {
        if (externallyRendered) return;

        totalVertCount = numTubes * lengthSegments * radialSegments;
        totalTriCount = numTubes * (lengthSegments - 1) * (radialSegments - 1) * 3 * 2;

        positions = new Vector3[totalVertCount];
        normals = new Vector3[totalVertCount];
        tangents = new Vector4[totalVertCount];
        uvs = new Vector2[totalVertCount];
        uvs2 = new Vector2[totalVertCount];
        triangles = new int[totalTriCount];

        // Building the triangles first
        int index = 0;
        for (int i = 0; i < numTubes; i++)
        {
            for (int j = 0; j < lengthSegments - 1; j++)
            {
                for (int k = 0; k < radialSegments - 1; k++)
                {


                    // Getting indicies to build a tube
                    int baseID = i * (lengthSegments * radialSegments) + radialSegments * j + k;
                    int id1 = baseID;
                    int id2 = baseID + 1;
                    int id3 = baseID + radialSegments;
                    int id4 = baseID + radialSegments + 1;

                    triangles[index++] = id1;
                    triangles[index++] = id2;
                    triangles[index++] = id4;
                    triangles[index++] = id1;
                    triangles[index++] = id4;
                    triangles[index++] = id3;

                }
            }
        }

        // reset index of array
        index = 0;

        float3 fwd; float3 up; float3 rit;

        // seeded, so the tubes keep the same spirals every rebuild (the curve rebuilds while
        // you move or rotate it) instead of reshuffling. change seed for a different look
        var rng = new System.Random(seed);

        for (int i = 0; i < numTubes; i++)
        {

            float3 randoms = float3((float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble()) * .99f;



            for (int j = 0; j < lengthSegments; j++)
            {

                float lengthAlongTube = (float)j / (lengthSegments - 1);
                GetTubePoint(randoms, lengthAlongTube, out float3 centerPos, out float tubeRadius, out fwd, out up, out rit);


                for (int k = 0; k < radialSegments; k++)
                {

                    float aroundness = ((float)k / (radialSegments - 1));
                    float angle = aroundness * Mathf.PI * 2;

                    float xAmount = Mathf.Sin(angle);
                    float yAmount = Mathf.Cos(angle);
                    float3 fPos = centerPos + (rit * xAmount + up * yAmount) * tubeRadius;// curve.GetOffsetPositionFromValueAlongCurve( lengthAlongTube , xAmount*w*radius, yAmount*w*radius );
                    float3 normal = fPos - centerPos;
                    float4 tangent = float4(cross(normal, fwd), 1);
                    float2 uv = float2(lengthAlongTube, aroundness);
                    float2 uv2 = float2(i, (float)i / (float)numTubes);

                    positions[index] = transform.InverseTransformPoint(fPos);
                    tangents[index] = float4(transform.InverseTransformDirection(tangent.xyz), 1);
                    normals[index] = transform.InverseTransformDirection(normal);
                    uvs[index] = uv;
                    uvs2[index] = uv2;

                    index++;

                }
            }
        }


        Mesh m = Curve.ReuseMesh(ref builtMesh, name + " (curve mesh)");


        m.Clear();

        m.vertices = positions;
        m.tangents = tangents;
        m.normals = normals;
        m.uv = uvs;
        m.uv2 = uvs2;
        m.triangles = triangles;

        filter.sharedMesh = m;





    }


    // the 3 random values tube i gets (same seed = same values, same as BuildMesh)
    public float3 GetTubeRandoms(int tube)
    {
        var rng = new System.Random(seed);
        float3 r = 0;
        for (int i = 0; i <= tube; i++)
        {
            r = float3((float)rng.NextDouble(), (float)rng.NextDouble(), (float)rng.NextDouble()) * .99f;
        }
        return r;
    }


    // one tube's center, radius and frame at lengthAlongTube ( 0 - 1 ). BuildMesh uses this, and so
    // can other renderers ( CurveOptimizedRenderer ) so they draw the exact same spirals
    public void GetTubePoint(float3 randoms, float lengthAlongTube, out float3 centerPos, out float tubeRadius, out float3 fwd, out float3 up, out float3 rit)
    {
        if (curve == null) curve = GetComponent<Curve>();

        curve.GetDataFromValueAlongCurve(lengthAlongTube, out float3 pos, out fwd, out up, out rit, out float scale);

        float outAngle = lengthAlongTube * (spiralSpeed + spiralSpeedRandomness * randoms.x) + randoms.y * 2 * Mathf.PI;
        float offsetAngle = lengthAlongTube * (offsetOsscilateSpeed + offsetOsscilateSpeedRandomness * randoms.y) + randoms.z * 2 * Mathf.PI;
        float outRad = Mathf.Lerp(minOffsetRadius, maxOffsetRadius, (sin(offsetAngle) + 1) / 2);

        float useCurveWidth = applyCurveSizeToOffsetSize ? scale : 1;
        centerPos = pos + (sin(outAngle) * rit - cos(outAngle) * up) * outRad * useCurveWidth;

        float tubeAngle = lengthAlongTube * (tubeRadiusOsscilateSpeed + tubeRadiusOsscilateSpeedRandomness * randoms.z);
        useCurveWidth = applyCurveSizeToTubeSize ? scale : 1;
        tubeRadius = Mathf.Lerp(minTubeRadius, maxTubeRadius, (sin(tubeAngle) + 1) / 2) * useCurveWidth;
    }

}
