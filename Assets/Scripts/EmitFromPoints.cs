using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class EmitFromPoints : MonoBehaviour
{



    //public Vector4[] points;

    public ComputeBuffer buffer;
    public ComputeBuffer bufferVels;

    public int countMultiplier = 10;

    public int count;

    public Vector4[] points;
    public Vector3[] vels;


    public void SetPoints(Vector4[] pl, Vector3[] vl)
    {
        //points = pl;


        points = pl;
        vels = vl;
        SetupBuffer();


    }


    public void SetupBuffer()
    {

        count = points.Length;
        if (buffer != null)
        {
            buffer.Release();
            bufferVels.Release();
        }

        buffer = new ComputeBuffer(count, sizeof(float) * 4);
        buffer.SetData(points);

        bufferVels = new ComputeBuffer(count, sizeof(float) * 3);
        bufferVels.SetData(vels);

    }

    public void OnEnable()
    {
        if (points != null && points.Length > 0)
        {
            SetupBuffer();
        }

    }

    public void OnDisable()
    {
        if (buffer != null)
        {
            buffer.Release();
            bufferVels.Release();
        }
    }



    public MaterialPropertyBlock mpb;
    public Material material;

    public float distanceToZero;
    public float distanceToMax;
    public int maxCountMulitplier;

    public float dist;
    public float distance;

    [Tooltip( "How gradually copies grow in as you get closer : the part of maxCountMulitplier that is mid fade at once" )]
    [Range( 0 , 1 )] public float fadeWidth = .25f;


    // Update is called once per frame
    void Update()
    {


        distance = Vector3.Distance(Camera.main.transform.position, transform.position);

        dist = (distance - distanceToMax) / (distanceToZero - distanceToMax);


        // Copies come in one after another as we get closer, copy 0 first. A whole band of them ( fadeCopies )
        // is growing in at any time, so nothing pops even when flying in adds lots of them per frame.
        // ( - 1 cause the last copy never used to show, keeps the count up close the same )
        int allCopies = maxCountMulitplier > 0 ? Mathf.Max(1, maxCountMulitplier - 1) : 0;
        float fadeCopies = Mathf.Max(1, maxCountMulitplier * fadeWidth);
        float visibleCopies = Mathf.Lerp(allCopies - 1 + fadeCopies, 0, Mathf.Clamp01(dist));

        countMultiplier = Mathf.Min(allCopies, Mathf.CeilToInt(visibleCopies));

        if (count > 0 && countMultiplier > 0)
        {
            if (mpb == null)
            {
                mpb = new MaterialPropertyBlock();
            }

            mpb.SetBuffer("_Points", buffer);
            mpb.SetBuffer("_Vels", bufferVels);
            mpb.SetInt("_Count", count);
            mpb.SetInt("_CountMultiplier", countMultiplier);
            mpb.SetInt("_MaxCountMultiplier", maxCountMulitplier);
            mpb.SetFloat("_VisibleCopies", visibleCopies);
            mpb.SetFloat("_FadeCopies", fadeCopies);
            //   print("Drawing " + points.Length + " points");

            Graphics.DrawProcedural(
                material,
                new Bounds(Vector3.zero, Vector3.one * 100000),
                MeshTopology.Triangles,
                count * 3 * 2 * countMultiplier,
                1,
                null,
                mpb
            );
        }

    }
}
