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

        // if we're off, OnEnable does it
        if (isActiveAndEnabled)
        {
            SetupBuffer();
        }


    }


    public void SetupBuffer()
    {

        count = points != null ? points.Length : 0;
        if (buffer != null)
        {
            buffer.Release();
            bufferVels.Release();
            buffer = null;
            bufferVels = null;
        }

        if (count == 0)
        {
            return;
        }

        buffer = new ComputeBuffer(count, sizeof(float) * 4);
        buffer.SetData(points);

        bufferVels = new ComputeBuffer(count, sizeof(float) * 3);
        bufferVels.SetData(vels);

        bounds = GetBounds();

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
            buffer = null;
            bufferVels = null;
        }
    }



    // Everywhere the particles can get to, so the mist can be culled when it's off screen
    // ( has to cover the furthest the vert shaders can move one from its point )
    Bounds bounds;

    Bounds GetBounds()
    {
        if (material == null)
        {
            return new Bounds(Vector3.zero, Vector3.one * 100000);
        }

        Bounds b = new Bounds(points[0], Vector3.zero);
        float maxSpeed = 0;

        for (int i = 0; i < points.Length; i++)
        {
            b.Encapsulate(points[i]);
            maxSpeed = Mathf.Max(maxSpeed, vels[i].magnitude);
        }

        float size = material.GetFloat("_Size") * Mathf.Max(1, maxSizeScale); // the biggest they get, further away
        float velocity = material.GetFloat("_VelocityMultiplier");
        float reach;

        if (material.HasProperty("_VelocityRandomness"))
        {
            // WaterfallEmitPointRenderer
            float speed = ((Vector3)material.GetVector("_BaseVelocity")).magnitude + maxSpeed * velocity;
            reach = size * 7 + 35 + 3 * (speed + 1.75f * (material.GetFloat("_VelocityRandomness") + 3));
        }
        else
        {
            // WaterfallBouncePointRenderer, these are sized by speed
            reach = size * maxSpeed * 4 + 5 + 3 * velocity * (maxSpeed + 5.25f);
        }

        b.Expand(reach * 2);
        return b;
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

    [Header( "Bigger further away" )]
    [Tooltip( "As copies drop out further away , the rest get bigger to cover for them. 1 : they cover the same area as " +
              "all of them up close ( each one sqrt( all / showing ) times bigger ). 0 : no growing , the old look" )]
    [Range( 0 , 1 )] public float coverWhenFewer = 1;

    [Tooltip( "The most they grow , however few are left ( the last few copies before it's all gone would be huge )" )]
    [Range( 1 , 10 )] public float maxSizeScale = 3;

    [Tooltip( "Read only : how much bigger they're drawn right now" )]
    public float sizeScale = 1;


    // Update is called once per frame
    void Update()
    {


        distance = Camera.main != null ? Vector3.Distance(Camera.main.transform.position, transform.position) : Mathf.Infinity;

#if UNITY_EDITOR
        // while building, get closer with the scene view too ( and islands opened by themselves have no main camera )
        if (!Application.isPlaying && UnityEditor.SceneView.lastActiveSceneView != null)
        {
            distance = Mathf.Min(distance, Vector3.Distance(UnityEditor.SceneView.lastActiveSceneView.camera.transform.position, transform.position));
        }
#endif

        if (distance == Mathf.Infinity)
        {
            return;
        }

        dist = (distance - distanceToMax) / (distanceToZero - distanceToMax);


        // Copies come in one after another as we get closer, copy 0 first. A whole band of them ( fadeCopies )
        // is growing in at any time, so nothing pops even when flying in adds lots of them per frame.
        // ( - 1 cause the last copy never used to show, keeps the count up close the same )
        int allCopies = maxCountMulitplier > 0 ? Mathf.Max(1, maxCountMulitplier - 1) : 0;
        float fadeCopies = Mathf.Max(1, maxCountMulitplier * fadeWidth);
        float visibleCopies = Mathf.Lerp(allCopies - 1 + fadeCopies, 0, Mathf.Clamp01(dist));

        countMultiplier = Mathf.Min(allCopies, Mathf.CeilToInt(visibleCopies));

        // the area they cover goes with how many ( copies ) times size squared , so to keep it :
        // size times sqrt( all / showing ). The ones fading in count for part , so visibleCopies , not the whole count
        float showing = Mathf.Clamp(visibleCopies, 1, allCopies);
        sizeScale = allCopies > 0 ? Mathf.Min(maxSizeScale, Mathf.Pow(allCopies / showing, .5f * coverWhenFewer)) : 1;

        if (buffer != null && count > 0 && countMultiplier > 0)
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
            mpb.SetFloat("_SizeScale", sizeScale);
            //   print("Drawing " + points.Length + " points");

#if UNITY_EDITOR
            // the material might be getting tweaked
            if (!Application.isPlaying)
            {
                bounds = GetBounds();
            }
#endif

            Graphics.DrawProcedural(
                material,
                bounds,
                MeshTopology.Triangles,
                count * 3 * 2 * countMultiplier,
                1,
                null,
                mpb
            );
        }

    }
}
