using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MagicCurve;
using static Unity.Mathematics.math;
using Unity.Mathematics;


[ExecuteInEditMode]
[RequireComponent( typeof(MeshFilter) )]
[RequireComponent( typeof(MeshRenderer) )]
[RequireComponent( typeof(Curve) )]
public class ClosedCurveFlatMesh : MonoBehaviour
{
    public bool  twoSided;
    public bool  flipRighthandedness;
    public bool  flipNormals;
    public Curve curve;
    public int   lengthSegments = 50;
    public int   widthSegments  = 8;
    public float width          = 1;

    public float verticalOffset;


    public int flatnessDirection;


    public Transform centerObject;


    private Vector3[] positions;
    private Vector3[] normals;
    private Vector4[] tangents;
    private Vector2[] uvs;
    private int[]     triangles;

    public int totalVertCount;
    public int totalTriCount;

    private MeshFilter filter;
    Mesh builtMesh;

    void OnDestroy()
    {
        Curve.DestroyMesh(ref builtMesh);
    }

    public void OnEnable()
    {
        filter = GetComponent<MeshFilter>();
        curve = GetComponent<Curve>();
        curve.BakeChanged.RemoveListener(BuildMesh);
        curve.BakeChanged.AddListener(BuildMesh);
        if (curve.bakedPoints != null && curve.bakedPoints.Length > 0) BuildMesh(curve);

    }

    public void OnDisable()
    {
        if (curve != null) curve.BakeChanged.RemoveListener(BuildMesh);
    }


    private void BuildMesh( Curve c )
    {

        print( "Building" );

        totalVertCount = lengthSegments * widthSegments;
        totalTriCount = lengthSegments * (widthSegments - 1) * 3 * 2;

        if ( twoSided ) {
            totalTriCount *= 2;
            totalVertCount *= 2;
        }

        positions = new Vector3[totalVertCount];
        normals = new Vector3[totalVertCount];
        tangents = new Vector4[totalVertCount];
        uvs = new Vector2[totalVertCount];
        triangles = new int[totalTriCount];

        // Building the triangles first
        int index = 0;

        // verts in ONE side. The closing row wraps back to the start of its own side,
        // the back side's copies are offset by this afterwards
        int sideVertCount = lengthSegments * widthSegments;

        for ( int i = 0; i < lengthSegments; i++ ) {
            for ( int j = 0; j < widthSegments - 1; j++ ) {


                // Getting indicies to build a tube
                int baseID = widthSegments * i + j;
                int id1 = baseID;
                int id2 = baseID + 1;
                int id3 = baseID + widthSegments;
                int id4 = baseID + widthSegments + 1;

                id1 %= sideVertCount;
                id2 %= sideVertCount;
                id3 %= sideVertCount;
                id4 %= sideVertCount;

                if ( !flipRighthandedness ) {
                    triangles[index++] = id1;
                    triangles[index++] = id2;
                    triangles[index++] = id4;
                    triangles[index++] = id1;
                    triangles[index++] = id4;
                    triangles[index++] = id3;
                } else {
                    triangles[index++] = id1;
                    triangles[index++] = id4;
                    triangles[index++] = id2;
                    triangles[index++] = id1;
                    triangles[index++] = id3;
                    triangles[index++] = id4;
                }


                if ( twoSided && !flipRighthandedness ) {
                    triangles[index++] = id1 + totalVertCount / 2;
                    triangles[index++] = id4 + totalVertCount / 2;
                    triangles[index++] = id2 + totalVertCount / 2;
                    triangles[index++] = id1 + totalVertCount / 2;
                    triangles[index++] = id3 + totalVertCount / 2;
                    triangles[index++] = id4 + totalVertCount / 2;
                } else if ( twoSided && flipRighthandedness ) {
                    triangles[index++] = id1 + totalVertCount / 2;
                    triangles[index++] = id2 + totalVertCount / 2;
                    triangles[index++] = id4 + totalVertCount / 2;
                    triangles[index++] = id1 + totalVertCount / 2;
                    triangles[index++] = id4 + totalVertCount / 2;
                    triangles[index++] = id3 + totalVertCount / 2;

                }


            }
        }


        float3 center = 0;
        var edgePositions = new float3[lengthSegments];


        for ( int i = 0; i < lengthSegments; i++ ) {
            float lengthAlongTube = (float)i / (lengthSegments - 1);
            edgePositions[i] = curve.GetPositionFromValueAlongCurve( lengthAlongTube );
            center += edgePositions[i];
        }


        center /= (float)lengthSegments;


        float3 lCenter = centerObject.InverseTransformPoint( center );
        lCenter.y += verticalOffset;
        center = centerObject.TransformPoint( lCenter );

        var aveNormal = new float3( 0 , 0 , 0 );

        for ( int i = 0; i < lengthSegments; i++ ) {


            float3 lEP = centerObject.InverseTransformPoint( edgePositions[i] );

            if ( flatnessDirection == -1 ) {

            } else if ( flatnessDirection == 0 ) {
                lEP.x = lCenter.x + verticalOffset;
            } else if ( flatnessDirection == 1 ) {
                lEP.y = lCenter.y + verticalOffset;
            } else if ( flatnessDirection == 2 ) {
                lEP.z = lCenter.z + verticalOffset;
            }


            // lEP.y = lCenter.y;
            edgePositions[i] = centerObject.TransformPoint( lEP );


        }

        for ( int i = 0; i < lengthSegments; i++ ) {

            var nextDir = edgePositions[(i + 1) % lengthSegments] - edgePositions[i];
            var prevDir = edgePositions[i] - edgePositions[(i - 1 + lengthSegments) % lengthSegments];

            var normal = normalize( cross( nextDir , prevDir ) );

            aveNormal += normal;
        }

        aveNormal = normalize( aveNormal );


        float3 nor = centerObject.forward;

        if ( flatnessDirection == -1 ) {

        } else if ( flatnessDirection == 0 ) {
            nor = centerObject.right;
        } else if ( flatnessDirection == 1 ) {
            nor = centerObject.up;
        } else if ( flatnessDirection == 2 ) {
            nor = centerObject.forward;
        }


        // reset index of array
        index = 0;

        for ( int i = 0; i < lengthSegments; i++ ) {

            float lengthAlongTube = (float)i / (lengthSegments - 1);


            var dir = edgePositions[i] - center;


            for ( int j = 0; j < widthSegments; j++ ) {

                float widthness = (float)j / ((float)widthSegments - 1);

                var fPos = edgePositions[i] -
                           dir * widthness; //curve.GetOffsetPositionFromValueAlongCurve( lengthAlongTube , ((float)widthness-.5f)*w*width, 0 );
                //float3 normal = curve.GetUpFromLengthAlongCurve(lengthAlongTube);
                var tangent = float4( normalize( dir ) , 1 ); //float4(cross(normal,forward),1);
                var uv = float2( lengthAlongTube , widthness );

                positions[index] = transform.InverseTransformPoint( fPos );
                tangents[index] = float4( transform.InverseTransformDirection( tangent.xyz ) , 1 );
                normals[index] = transform.InverseTransformDirection( aveNormal ); //transform.InverseTransformDirection(normal);
                uvs[index] = uv;

                if ( twoSided ) {
                    // same local space as the front side (these were left in world space)
                    positions[index + totalVertCount / 2] = positions[index];
                    tangents[index + totalVertCount / 2] = tangents[index];
                    normals[index + totalVertCount / 2] = -normals[index];
                    uvs[index + totalVertCount / 2] = uv;
                }

                index++;

            }
        }


        Mesh m = Curve.ReuseMesh(ref builtMesh, name + " (curve mesh)");


        m.Clear();

        m.vertices = positions;
        m.tangents = tangents;
        m.normals = normals;
        m.uv = uvs;
        m.triangles = triangles;

        filter.sharedMesh = m;


    }
}