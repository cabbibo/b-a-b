using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;




[ExecuteAlways]
public class Waterfall : MonoBehaviour
{

    public bool individualStrands = false; // if true, each strand will be a separate object
    public AudioClip enterWaterfallClip;
    public AudioClip exitWaterfallClip;

    public float forwardVelocity;
    public float downVelocity;
    public float towardsCenterVelocity;

    public int countWidth;
    public int countHeight;


    public bool recreating;
    public List<Vector3> waterfallTopPoints;

    // one for each top point, set with its handles in the scene view. All 0 : how it would be by itself
    [HideInInspector] public List<float> topAngles = new List<float>();   // degrees turned from the way it would start
    [HideInInspector] public List<float> topPushes = new List<float>();   // added to the speed it would start with
    [HideInInspector] public List<float> startWidths = new List<float>(); // meters added to its width at the top
    [HideInInspector] public List<float> endWidths = new List<float>();   // and at the bottom, blends from one to the other
    [HideInInspector] public List<float> bounceLifts = new List<float>(); // meters off of the ground it bounces

    [HideInInspector] public List<float> topGroups = new List<float>();   // which of the groups it's in , from 1 ( 0 : none )

    List<float>[] TopSettings => new[] { topAngles, topPushes, startWidths, endWidths, bounceLifts, topGroups };


    [Header( "Until Water" )]
    [Tooltip( "Strands run downhill til they hit something that's water ( Water Layers , or tagged WaterArea , triggers too ) , or get down to this object's height. Off : they go towards this object , and stop at its height" )]
    public bool untilWater = false;
    public LayerMask waterLayers = 1 << 4;

    // One object with lots of waterfalls on it : the strands aren't ours , each group gets made as its own waterfall
    // in an object under this one , at its center , so it has its own collider , LODs and mist ( WaterfallGroups )
    [HideInInspector] public bool many = false;
    [HideInInspector] public List<Waterfall> groups = new List<Waterfall>();
    [HideInInspector] public Waterfall ungrouped; // the strands that aren't in one yet
    [HideInInspector] public Waterfall manager;   // for a group : the one it's from. All of its points and settings come from there

    public int TopGroup(int i) => Mathf.RoundToInt(Setting(topGroups, i));

    // what the strands go by , groups use the main one's so they don't change by being grouped
    Transform Main => manager != null ? manager.transform : transform;


    [Header( "Look" )]
    [Tooltip( "Drops that flow down it and melt together , bending what's behind them , instead of the mesh" )]
    public bool useParticles = false;
    public WaterfallBlobs.Settings particles = new WaterfallBlobs.Settings();

    [Header( "Blend ( strands going down the same chute become one , Regenerate to see it )" )]
    [Tooltip( "Strands that come this close together ( in meters ) on the way down join. 0 : they never do" )]
    [Min( 0 )] public float blendDistance = 0;
    [Tooltip( "How much of a strand's width the one it joins gets wider by" )]
    [Range( 0 , 1 )] public float blendWiden = .3f;

    [Header( "Dig Into Terrain ( the button , this is for how )" )]
    [Tooltip( "How far under the water the ground gets dug, in meters" )]
    [Min( 0 )] public float digDepth = 2;
    [Tooltip( "How wide the banks are on each side, in meters. Smaller : steeper" )]
    [Min( 0 )] public float digBankWidth = 8;

    // made by the blend, for each strand : which one it joins ( -1 : none ), and how much wider others made it by its end
    [HideInInspector] public List<int> joins = new List<int>();
    [HideInInspector] public List<float> joinedWidths = new List<float>();


    public Vector3 maxTopPoint;

    public float backDistance = 3;


    public float verticalOffset = 1.0f;

    public bool inWaterfall = false;


    public int crystalsCollectedWhileInside = 1;
    public float crystalType = 1;

    public float dampening = 1.0f;


    public bool evenTop;

    public float waterLevel;

    public AnimationCurve widthCurve;
    public float widthMultiplier;


    public float dampenOnBounce = .5f;
    public float forwardForceOnBounce = 1.0f;

    public EmitFromPoints bouncePointEmitter;
    public EmitFromPoints waterfallTopEmitter;
    public EmitFromPoints waterfallBottomEmitter;


    // the mist emitters' settings , here so they're all tuned on the waterfall. Put onto the emitters
    // whenever they change ( and when the fall turns on ) , so set them here , not on the emitters
    [System.Serializable]
    public class MistSettings
    {
        [Tooltip( "Further than this : none of it" )]
        public float distanceToZero = 600;
        [Tooltip( "Closer than this : all of it" )]
        public float distanceToMax = 200;
        [Tooltip( "How many copies of each point up close" )]
        public int maxCount = 10;
        [Tooltip( "How gradually copies grow in as you get closer : the part of maxCount that is mid fade at once" )]
        [Range( 0 , 1 )] public float fadeWidth = .25f;
        [Tooltip( "As copies drop out further away , the rest get bigger to cover for them. 1 : the same area as up close , 0 : no growing" )]
        [Range( 0 , 1 )] public float coverWhenFewer = 1;
        [Tooltip( "The most they grow , however few are left" )]
        [Range( 1 , 10 )] public float maxSizeScale = 3;
        [Tooltip( "How much it goes by how hard the water lands and how much of it there is. 1 : soft hits barely make any , and thin water makes small ones. 0 : every point the same" )]
        [Range( 0 , 1 )] public float splash = 1;
        [Tooltip( "How far it gets thrown the way the water was going" )]
        [Range( 0 , 1 )] public float thrown = .2f;

        public void TakeFrom( EmitFromPoints e )
        {
            distanceToZero = e.distanceToZero;
            distanceToMax  = e.distanceToMax;
            maxCount       = e.maxCountMulitplier;
            fadeWidth      = e.fadeWidth;
            coverWhenFewer = e.coverWhenFewer;
            maxSizeScale   = e.maxSizeScale;
        }

        public void ApplyTo( EmitFromPoints e )
        {
            e.distanceToZero     = distanceToZero;
            e.distanceToMax      = distanceToMax;
            e.maxCountMulitplier = maxCount;
            e.fadeWidth          = fadeWidth;
            e.coverWhenFewer     = coverWhenFewer;
            e.maxSizeScale       = maxSizeScale;
            e.splashAmount       = splash;
            e.throwAmount        = thrown;
        }
    }

    [Header( "Mist" )]
    [Tooltip( "Water landing this fast ( meters a second , straight into what it hits ) makes the most mist. Lower : more from small drops. Regenerate after" )]
    [Min( .1f )] public float hardestHit = 15;
    public MistSettings bounceMist = new MistSettings { maxCount = 40 };
    public MistSettings topMist    = new MistSettings { maxCount = 100 };
    public MistSettings bottomMist = new MistSettings { maxCount = 1000 };

    // false until the settings above were first taken from the emitters ( falls made before they were here )
    [SerializeField, HideInInspector] bool mistSettingsTaken;

    public void ApplyMistSettings()
    {
        if ( !mistSettingsTaken ) {
            // first time : keep what each emitter already had
            if ( bouncePointEmitter != null ) bounceMist.TakeFrom( bouncePointEmitter );
            if ( waterfallTopEmitter != null ) topMist.TakeFrom( waterfallTopEmitter );
            if ( waterfallBottomEmitter != null ) bottomMist.TakeFrom( waterfallBottomEmitter );
            mistSettingsTaken = bouncePointEmitter != null || waterfallTopEmitter != null || waterfallBottomEmitter != null;
            return;
        }

        if ( bouncePointEmitter != null ) bounceMist.ApplyTo( bouncePointEmitter );
        if ( waterfallTopEmitter != null ) topMist.ApplyTo( waterfallTopEmitter );
        if ( waterfallBottomEmitter != null ) bottomMist.ApplyTo( waterfallBottomEmitter );
    }

    void OnValidate()
    {
        ApplyMistSettings();
    }

    public bool debug = false;


    [System.Serializable]
    public class BakedLOD
    {
        [Tooltip( "Used until the fall is this much of the screen's height" )]
        [Range( 0 , 1 )] public float screenHeight;
        [Tooltip( "How far ( in meters ) a strand can be from the real one. Higher : fewer triangles" )]
        public float maxError;
        [Tooltip( "Only keep every nth strand, that much wider" )]
        [Min( 1 )] public int everyNthStrand;
    }

    [Header( "LODs ( Bake LODs button )" )]
    [Tooltip( "The full mesh is used until the fall is this much of the screen's height" )]
    [Range( 0 , 1 )] public float fullMeshScreenHeight = .4f;

    // the last one's screenHeight is where the whole fall gets culled
    public BakedLOD[] lods = new BakedLOD[]
    {
        new BakedLOD { screenHeight = .15f , maxError = 1 , everyNthStrand = 1 },
        new BakedLOD { screenHeight = .01f , maxError = 4 , everyNthStrand = 2 },
    };

    // made by the bake
    public MeshRenderer[] lodRenderers;


    //public MeshCollider meshCollider;


    public void OnEnable()
    {
        ApplyMistSettings();
        WaterfallBlobs.Add( this );
        //RegenerateMesh();

       
    }

    void OnDisable()
    {
        WaterfallBlobs.Remove( this );
    }

    public void ResetPoints(){

            bouncePoints = new List<Vector4>();
            bounceVels = new List<Vector3>();
            finalTopPoints = new List<Vector4>();
            finalTopVels = new List<Vector3>();
            finalBottomPoints = new List<Vector4>();
            finalBottomVels = new List<Vector3>();
            bounceAcross = new List<Vector3>();
            finalTopAcross = new List<Vector3>();
            finalBottomAcross = new List<Vector3>();
            bounceSplash = new List<Vector4>();
            finalTopSplash = new List<Vector4>();
            finalBottomSplash = new List<Vector4>();
    }

    public void RegeneratePoints(){
        if (bouncePointEmitter && bouncePoints != null)
        {
            bouncePointEmitter.SetPoints(bouncePoints.ToArray(), bounceVels.ToArray(), bounceAcross.ToArray(), bounceSplash.ToArray());
        }

        if( waterfallTopEmitter){
            
            waterfallTopEmitter.SetPoints(finalTopPoints.ToArray(), finalTopVels.ToArray(), finalTopAcross.ToArray(), finalTopSplash.ToArray());
        }

        if( waterfallBottomEmitter){
                
            waterfallBottomEmitter.SetPoints(finalBottomPoints.ToArray(), finalBottomVels.ToArray(), finalBottomAcross.ToArray(), finalBottomSplash.ToArray());
        }
    }


    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

        if (debug)
        {
            for (int i = 0; i < waterfallTopPoints.Count; i++)
            {
                Debug.DrawLine(waterfallTopPoints[i], waterfallTopPoints[i] + transform.forward, Color.red);
            }


            for (int i = 0; i < 10; i++)
            {

                Vector3 v1 = new Vector3(transform.position.x - 100 * ((float)i / 10), waterLevel, transform.position.z - 100);
                Vector3 v2 = new Vector3(transform.position.x - 100 * ((float)i / 10), waterLevel, transform.position.z + 100);

                Debug.DrawLine(v1, v2, Color.yellow);
            }



            if (Paths != null)
            {
                for (int i = 0; i < Paths.Count; i++)
                {
                    for (int j = 0; j < Paths[i].Count - 1; j++)
                    {
                        Debug.DrawLine(Paths[i][j], Paths[i][j] + Vector3.up, Color.green);
                    }
                }


                for (int i = 0; i < points.Length; i++)
                {
                    Debug.DrawLine(transform.TransformPoint(points[i]), transform.TransformPoint(points[i]) + Vector3.up, Color.blue);
                }
            }

        }




        if (inWaterfall)
        {
            God.wren.shards.CollectShards(crystalsCollectedWhileInside, crystalType);
        }


    }



    public float outAmount;
    public float upAmount;
    public float powMultiplier = 1.0f;



    public void GenerateIndiviualStrands()
    {





    }



    // Where the water really starts : the top points, evened out if they should be
    // in a copy, otherwise verticalOffset gets added again every time we regenerate
    public List<Vector3> StartPoints()
    {
        maxTopPoint = new Vector3(0, -10000, 0);

        foreach (var p in waterfallTopPoints)
        {
            if (p.y > maxTopPoint.y)
            {
                maxTopPoint = p;
            }
        }

        List<Vector3> topPoints = new List<Vector3>(waterfallTopPoints);

        for (int i = 0; i < topPoints.Count && evenTop; i++)
        {
            topPoints[i] = new Vector3(topPoints[i].x, maxTopPoint.y + verticalOffset, topPoints[i].z);
        }

        return topPoints;
    }


    public List<List<Vector3>> Paths;
    public void RegenerateMesh()
    {

        if (waterfallTopPoints == null || waterfallTopPoints.Count == 0)
        {
            return;
        }

        countWidth = waterfallTopPoints.Count;


        Mesh mesh;

        //if (individualStrands)
        //{
            TraceAll();
            mesh = GenerateIndividualStrandsMesh();
            RegeneratePoints();

        //}
        //else
        //{

        //    Debug.Log("Generating Extruded Mesh");
           // mesh = GenerateExtrudedMesh();

        //}

        MeshFilter meshFilter = GetComponent<MeshFilter>();

        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();

        mesh.name = name;
        meshFilter.sharedMesh = mesh;
        UnityEngine.MeshCollider meshCollider = GetComponent<UnityEngine.MeshCollider>();
        meshCollider.sharedMesh = mesh;
    }

    Vector3[] points;
    Color[] colors;
    Vector3[] normals;
    Vector4[] tangents;

    Vector2[] uvs;

    // EXTRUDED PLANE
    int[] triangles;

/*
    public Mesh GenerateExtrudedMesh()
    {




        points = new Vector3[countWidth * countHeight * 2];
        colors = new Color[countWidth * countHeight * 2];

        uvs = new Vector2[countWidth * countHeight * 2];

        // EXTRUDED PLANE
        triangles = new int[(countWidth - 1) * (countHeight - 1) * 6 * 2 + (countWidth - 1) * 6 * 2 + (countHeight - 1) * 6 * 2];

        Mesh mesh = new Mesh();


        for (int fb = 0; fb < 2; fb++)
        {
            for (int i = 0; i < countWidth; i++)
            {


                // making the top points even vertically

                Vector3 topPoint = waterfallTopPoints[i];






                for (int j = 0; j < countHeight; j++)
                {
                    float z = forwardVelocity * Mathf.Pow((float)j, .5f);// (float)j);
                    float y = downVelocity * (float)j;
                    float x = ((float)i / (float)countWidth) - .5f;

                    float fOut = (float)j / (float)countHeight;

                    Vector3 p = topPoint + transform.forward * fOut * outAmount;// + transform.up * y + transform.right * x;


                    Vector3 downPoint = p;

                    Vector3 downPointCast = topPoint + transform.forward * Mathf.Pow(fOut, powMultiplier) * outAmount;

                    RaycastHit hit;
                    if (Physics.Raycast(downPointCast, Vector3.down, out hit))
                    {
                        downPoint = new Vector3(downPoint.x, Mathf.Lerp(topPoint.y, hit.point.y, Mathf.Pow(fOut, .6f)), downPoint.z) + Vector3.up * upAmount * (1 - fOut * fOut * fOut * 1.05f);
                    }





                    float backOffset = 0;
                    if (fb == 1)
                    {
                        backOffset = backDistance;
                    }

                    // Vector3 fPoint = topPoint + transform.forward * z + transform.up * y + transform.forward * backOffset;
                    Vector3 fPoint = downPoint + transform.forward * backOffset;
                    points[i * countHeight + j + fb * countWidth * countHeight] = transform.InverseTransformPoint(fPoint);////new Vector3(i, j, 0);
                    uvs[i * countHeight + j + fb * countWidth * countHeight] = new Vector2((float)i / ((float)countWidth - 1), (float)j / ((float)countHeight - 1));
                    colors[i * countHeight + j + fb * countWidth * countHeight] = new Color((float)i / ((float)countWidth - 1), (float)j / ((float)countHeight - 1), (float)fb, 1);
                }


            }

        }


        // LAST ONE GOES TO THE BACK PART
        for (int i = 0; i < countWidth - 1; i++)
        {
            for (int j = 0; j < countHeight - 1; j++)
            {
                triangles[(i * (countHeight - 1) + j) * 6] = i * countHeight + j;
                triangles[(i * (countHeight - 1) + j) * 6 + 1] = (i + 1) * countHeight + j;
                triangles[(i * (countHeight - 1) + j) * 6 + 2] = i * countHeight + j + 1;


                triangles[(i * (countHeight - 1) + j) * 6 + 3] = i * countHeight + j + 1;
                triangles[(i * (countHeight - 1) + j) * 6 + 4] = (i + 1) * countHeight + j;
                triangles[(i * (countHeight - 1) + j) * 6 + 5] = (i + 1) * countHeight + j + 1;

            }

        }


        // Back side
        int backPartOffset = countWidth * countHeight;
        int backPartTriangleOffset = (countWidth - 1) * (countHeight - 1) * 6;
        for (int i = 0; i < countWidth - 1; i++)
        {
            for (int j = 0; j < countHeight - 1; j++)
            {


                triangles[(i * (countHeight - 1) + j) * 6 + backPartTriangleOffset] = i * countHeight + j + backPartOffset;
                triangles[(i * (countHeight - 1) + j) * 6 + 1 + backPartTriangleOffset] = i * countHeight + j + 1 + backPartOffset;
                triangles[(i * (countHeight - 1) + j) * 6 + 2 + backPartTriangleOffset] = (i + 1) * countHeight + j + backPartOffset;

                triangles[(i * (countHeight - 1) + j) * 6 + 3 + backPartTriangleOffset] = i * countHeight + j + 1 + backPartOffset;
                triangles[(i * (countHeight - 1) + j) * 6 + 4 + backPartTriangleOffset] = (i + 1) * countHeight + j + 1 + backPartOffset;
                triangles[(i * (countHeight - 1) + j) * 6 + 5 + backPartTriangleOffset] = (i + 1) * countHeight + j + backPartOffset;


            }

        }


        // Sides
        // connecting the front to the back on the top section
        int extraOffset = (countWidth - 1) * (countHeight - 1) * 6 * 2;

        // Side one

        for (int i = 0; i < countHeight - 1; i++)
        {

            triangles[(i) * 6 + 0 + extraOffset] = i;
            triangles[(i) * 6 + 1 + extraOffset] = i + 1;
            triangles[(i) * 6 + 2 + extraOffset] = i + 1 + backPartOffset;

            triangles[(i) * 6 + 3 + extraOffset] = i;
            triangles[(i) * 6 + 4 + extraOffset] = i + 1 + backPartOffset;
            triangles[(i) * 6 + 5 + extraOffset] = i + backPartOffset;

        }


        extraOffset += (countHeight - 1) * 6;

        // Side two!
        for (int i = 0; i < countHeight - 1; i++)
        {

            triangles[(i) * 6 + 0 + extraOffset] = i + countWidth * countHeight - countHeight;
            triangles[(i) * 6 + 1 + extraOffset] = i + countWidth * countHeight - countHeight + 1 + backPartOffset;
            triangles[(i) * 6 + 2 + extraOffset] = i + countWidth * countHeight - countHeight + 1;

            triangles[(i) * 6 + 3 + extraOffset] = i + countWidth * countHeight - countHeight;
            triangles[(i) * 6 + 4 + extraOffset] = i + countWidth * countHeight - countHeight + backPartOffset;
            triangles[(i) * 6 + 5 + extraOffset] = i + countWidth * countHeight - countHeight + 1 + backPartOffset;

        }

        extraOffset += (countHeight - 1) * 6;
        // top side

        for (int i = 0; i < countWidth - 1; i++)
        {

            triangles[(i) * 6 + 0 + extraOffset] = i * countHeight;
            triangles[(i) * 6 + 1 + extraOffset] = i * countHeight + backPartOffset;
            triangles[(i) * 6 + 2 + extraOffset] = (i + 1) * countHeight;

            triangles[(i) * 6 + 3 + extraOffset] = i * countHeight + backPartOffset;
            triangles[(i) * 6 + 4 + extraOffset] = (i + 1) * countHeight + backPartOffset;
            triangles[(i) * 6 + 5 + extraOffset] = (i + 1) * countHeight;
        }

        extraOffset += (countWidth - 1) * 6;

        // bottom side
        for (int i = 0; i < countWidth - 1; i++)
        {
            triangles[(i) * 6 + 0 + extraOffset] = (i + 1) * countHeight - 1;
            triangles[(i) * 6 + 1 + extraOffset] = (i + 2) * countHeight - 1 + backPartOffset;
            triangles[(i) * 6 + 2 + extraOffset] = (i + 1) * countHeight - 1 + backPartOffset;

            triangles[(i) * 6 + 3 + extraOffset] = (i + 1) * countHeight - 1;
            triangles[(i) * 6 + 4 + extraOffset] = (i + 2) * countHeight - 1;
            triangles[(i) * 6 + 5 + extraOffset] = (i + 2) * countHeight - 1 + backPartOffset;

        }











        mesh.vertices = points;
        mesh.triangles = triangles;
        mesh.colors = colors;

        mesh.uv = uvs;
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();

        return mesh;




        //  MeshCollider meshCollider = gameObject.GetComponent<MeshCollider>();
        //meshCollider.sharedMesh = mesh;


        // print(meshCollider.convex);
        //  meshCollider.sharedMesh = mesh;


    }
*/




    public Mesh GenerateIndividualStrandsMesh()
    {



        int totalPointCount = 0;
        int totalTriCount = 0;

        for (int i = 0; i < Paths.Count; i++)
        {

            totalPointCount += Paths[i].Count;
            totalTriCount += (Paths[i].Count - 1) * 6;

        }

        totalPointCount *= 2;


        // EXTRUDED PLANE
        triangles = new int[totalTriCount];
        points = new Vector3[totalPointCount];
        colors = new Color[totalPointCount];
        uvs = new Vector2[totalPointCount];
        normals = new Vector3[totalPointCount];
        tangents = new Vector4[totalPointCount];


        int totalPoints = 0;

        float fWidth = 1;
        for (int i = 0; i < Paths.Count; i++)
        {

            for (int j = 0; j < Paths[i].Count; j++)
            {

                fWidth = TracedWidth(i, j);

                Vector3 left = StrandSide(Paths[i], j);

                Vector3 localLeft = transform.InverseTransformDirection(left);

                Vector3 up = Vector3.up;
                Vector3 normal = Vector3.Cross(left, up).normalized;

                points[totalPoints + j * 2 + 0] = transform.InverseTransformPoint(Paths[i][j] - (left * .5f) * fWidth);
                points[totalPoints + j * 2 + 1] = transform.InverseTransformPoint(Paths[i][j] + (left * .5f) * fWidth);

                uvs[totalPoints + j * 2 + 0] = new Vector2(0, (float)j / (float)tracedCounts[i]);
                uvs[totalPoints + j * 2 + 1] = new Vector2(1, (float)j / (float)tracedCounts[i]);

                colors[totalPoints + j * 2 + 0] = new Color((float)i / (float)Paths.Count, (float)j / (float)tracedCounts[i], 0, 1);
                colors[totalPoints + j * 2 + 1] = new Color((float)i / (float)Paths.Count, (float)j / (float)tracedCounts[i], 0, 1);

                normals[totalPoints + j * 2 + 0] = transform.InverseTransformDirection(normal);
                normals[totalPoints + j * 2 + 1] = transform.InverseTransformDirection(normal);

                tangents[totalPoints + j * 2 + 0] = new Vector4(localLeft.x,localLeft.y,localLeft.z, 1);
                tangents[totalPoints + j * 2 + 1] = new Vector4(localLeft.x,localLeft.y,localLeft.z, 1) ;



            }

            totalPoints += Paths[i].Count * 2;

        }

        totalPoints = 0;
        int totalPointsPlus = 0;
        for (int i = 0; i < Paths.Count; i++)
        {


            for (int j = 0; j < Paths[i].Count - 1; j++)
            {

                triangles[6 * totalPoints + j * 6 + 0] = 2 * totalPointsPlus + j * 2 + 0;
                triangles[6 * totalPoints + j * 6 + 1] = 2 * totalPointsPlus + j * 2 + 1;
                triangles[6 * totalPoints + j * 6 + 2] = 2 * totalPointsPlus + j * 2 + 3;

                triangles[6 * totalPoints + j * 6 + 3] = 2 * totalPointsPlus + j * 2 + 0;
                triangles[6 * totalPoints + j * 6 + 4] = 2 * totalPointsPlus + j * 2 + 3;
                triangles[6 * totalPoints + j * 6 + 5] = 2 * totalPointsPlus + j * 2 + 2;

            }

            totalPoints += Paths[i].Count - 1;
            totalPointsPlus += Paths[i].Count;


        }



        Mesh mesh = new Mesh();


        mesh.vertices = points;
        mesh.triangles = triangles;
        mesh.colors = colors;
        mesh.normals = normals;

        mesh.uv = uvs;
        //mesh.RecalculateNormals();
        mesh.RecalculateTangents();

        return mesh;


    }

    public float maxDistance = 100;

    public Vector3 velocity = new Vector3(0, 0, 0);
    public int numberBounces = 0;
    public int maxBounces = 10;
    public int maxPathCount = 100;
    public float stepSize = 4;

    public List<Vector4> bouncePoints;
    public List<Vector3> bounceVels;


    public List<Vector4> finalTopPoints;
    public List<Vector3> finalTopVels;

    public List<Vector4> finalBottomPoints;
    public List<Vector3> finalBottomVels;

    // from one side of its strand to the other at each of those points, so the mist comes off of all of its width
    [HideInInspector] public List<Vector3> bounceAcross = new List<Vector3>();
    [HideInInspector] public List<Vector3> finalTopAcross = new List<Vector3>();
    [HideInInspector] public List<Vector3> finalBottomAcross = new List<Vector3>();

    // and how it splashes ( see Splash )
    [HideInInspector] public List<Vector4> bounceSplash = new List<Vector4>();
    [HideInInspector] public List<Vector4> finalTopSplash = new List<Vector4>();
    [HideInInspector] public List<Vector4> finalBottomSplash = new List<Vector4>();

    // while generating : which point of its path each bounce is
    List<int> bounceAts;
    List<Vector3> bounceNormals; // and what it landed on

    // while generating : how many points each strand had before joining another ( its uvs and widths still go by that ),
    // and who joined it at which point, making it how much wider
    int[] tracedCounts;
    List<(int at, float width)>[] joined;

    void GetPaths(List<Vector3> topPoints)
    {

        Paths = new List<List<Vector3>>();
        bouncePoints = new List<Vector4>();
        bounceVels = new List<Vector3>();
        bounceAts = new List<int>();
        bounceNormals = new List<Vector3>();

        int count = topPoints.Count;
        tracedCounts = new int[count];
        joined = new List<(int, float)>[count];

        // where each strand's mist ended up in the lists ( one without a bottom has -1 )
        int[] bounceEnds = new int[count];
        int[] bottoms = new int[count];

        for (int i = 0; i < count; i++)
        {
            int bottomsBefore = finalBottomPoints.Count;
            Paths.Add(TraceStrand(i, topPoints[i], true));

            tracedCounts[i] = Paths[i].Count;
            joined[i] = new List<(int, float)>();
            bounceEnds[i] = bouncePoints.Count;
            bottoms[i] = finalBottomPoints.Count > bottomsBefore ? bottomsBefore : -1;
        }

        BlendPaths(topPoints);
        DropJoinedBounces(bounceEnds);
        SpreadMist(bottoms);
    }

    // Everything about the mist's points that comes from the strands : how wide they are there ( the same as the mesh ) ,
    // and how hard the water lands on them
    void SpreadMist(int[] bottoms)
    {
        bounceAcross = new List<Vector3>();
        finalTopAcross = new List<Vector3>();
        finalBottomAcross = new List<Vector3>();
        bounceSplash = new List<Vector4>();
        finalTopSplash = new List<Vector4>();
        finalBottomSplash = new List<Vector4>();

        var bottomPoints = new List<Vector4>();
        var bottomVels = new List<Vector3>();

        float widest = .01f;

        for (int i = 0; i < Paths.Count; i++)
        {
            for (int j = 0; j < Paths[i].Count; j++) widest = Mathf.Max(widest, TracedWidth(i, j));
        }

        int b = 0;

        for (int i = 0; i < Paths.Count; i++)
        {
            var path = Paths[i];
            float speed = 1; // meters a second , a strand's already moving a bit when it goes over

            // nothing lands at the top , so it's always all of it there ( a thin one's are just smaller )
            Vector4 top = new Vector4(0, 0, 0, 1);
            finalTopAcross.Add(Across(i, 0));
            finalTopSplash.Add(top);

            // each strand's bounces start with its top ( the only one at point 0 )
            bounceAcross.Add(Across(i, 0));
            bounceSplash.Add(top);
            b++;

            for (int j = 1; j < path.Count; j++)
            {
                // faster the further it falls , for real ( and slower going up )
                speed = Mathf.Sqrt(Mathf.Max(1, speed * speed + 2 * 9.81f * (path[j - 1].y - path[j].y)));

                Vector3 into = (path[j] - path[j - 1]).normalized * speed;

                while (b < bounceAts.Count && bounceAts[b] == j)
                {
                    bounceAcross.Add(Across(i, j));
                    bounceSplash.Add(Splash(into, bounceNormals[b], Flow(i, j, widest), out float after));
                    speed = after;
                    b++;
                }

                // only one splash for all the ones that joined : where the one they're in ends
                if (j == path.Count - 1 && joins[i] < 0 && bottoms[i] >= 0)
                {
                    bottomPoints.Add(finalBottomPoints[bottoms[i]]);
                    bottomVels.Add(finalBottomVels[bottoms[i]]);
                    finalBottomAcross.Add(Across(i, j));
                    finalBottomSplash.Add(Splash(into, Vector3.up, Flow(i, j, widest), out _));
                }
            }
        }

        finalBottomPoints = bottomPoints;
        finalBottomVels = bottomVels;
    }

    // Water landing on something : what goes straight into it splashes , the rest keeps sliding along it.
    // xyz : the way the splash gets thrown , meters a second.  w : how much of it there is , 0 - 1
    Vector4 Splash(Vector3 into, Vector3 normal, float flow, out float after)
    {
        float hard = Mathf.Max(0, -Vector3.Dot(into, normal));
        Vector3 along = into + normal * hard;
        after = along.magnitude * .8f;

        Vector3 thrown = along * .5f + normal * hard * .35f;
        float much = Mathf.Clamp(Mathf.Sqrt(hard / Mathf.Max(hardestHit, .1f)) * flow, .04f, 1);
        return new Vector4(thrown.x, thrown.y, thrown.z, much);
    }

    // How much water there is in strand i at point j , next to the most there is anywhere
    float Flow(int i, int j, float widest)
    {
        // ( a strand that starts out at no width still makes a bit , just tiny )
        return Mathf.Max(Mathf.Sqrt(TracedWidth(i, j) / widest), .2f);
    }

    // From one side of strand i to the other at point j ( past its end : its end )
    Vector3 Across(int i, int j)
    {
        j = Mathf.Min(j, Paths[i].Count - 1);
        return StrandSide(Paths[i], j) * TracedWidth(i, j);
    }

    // Just the Paths, without making the mesh ( regenerate after, this clears the mist's points )
    public void TraceAll()
    {
        ResetPoints();
        GetPaths(StartPoints());
    }

    // How wide strand i of Paths is at point j, with what joined it
    public float TracedWidth(int i, int j)
    {
        return StrandWidth(i, j, tracedCounts[i]) + JoinedWidth(i, j);
    }

    // Strands that get close to another one on the way down end there, and make that one wider from there on
    void BlendPaths(List<Vector3> topPoints)
    {
        int count = Paths.Count;
        joins = new List<int>();
        joinedWidths = new List<float>();
        for (int i = 0; i < count; i++) joins.Add(-1);

        // from the middle outwards, so the sides flow into the middle
        var order = new List<int>(joins.Count);
        for (int i = 0; i < count; i++) order.Add(i);
        order.Sort((a, b) =>
        {
            int c = Mathf.Abs(2 * a - (count - 1)).CompareTo(Mathf.Abs(2 * b - (count - 1)));
            return c != 0 ? c : a.CompareTo(b);
        });

        var joinedAt = new int[count];

        for (int n = 1; n < count && blendDistance > 0; n++)
        {
            int i = order[n];

            if (FindJoin(i, order, n, topPoints, out int point, out int into, out int intoPoint))
            {
                joins[i] = into;
                joinedAt[i] = intoPoint;

                Paths[i].RemoveRange(point + 1, Paths[i].Count - point - 1);
                Paths[i].Add(Paths[into][intoPoint]);
            }
        }

        // the last ones to join first, so what flowed into those gets passed on
        for (int n = count - 1; n >= 0; n--)
        {
            int i = order[n];

            if (joins[i] >= 0)
            {
                int end = Paths[i].Count - 1;
                float width = StrandWidth(i, end, tracedCounts[i]) + JoinedWidth(i, end);
                joined[joins[i]].Add((joinedAt[i], width * blendWiden));
            }
        }

        for (int i = 0; i < count; i++)
        {
            joinedWidths.Add(JoinedWidth(i, Paths[i].Count - 1));
        }
    }

    // The first spot strand i is close enough to one of the ones before it in the order
    bool FindJoin(int i, List<int> order, int before, List<Vector3> topPoints, out int point, out int into, out int intoPoint)
    {
        var path = Paths[i];
        into = intoPoint = -1;

        for (point = 1; point < path.Count - 1; point++)
        {
            Vector3 p = path[point];
            float nearest = float.MaxValue;

            for (int n = 0; n < before; n++)
            {
                int k = order[n];

                // they have to actually come together, not just start out next to each other
                float close = Mathf.Min(blendDistance, Vector3.Distance(topPoints[i], topPoints[k]) * .5f);
                var other = Paths[k];

                for (int m = 1; m < other.Count; m++)
                {
                    Vector3 a = other[m - 1];
                    Vector3 along = other[m] - a;
                    Vector3 toP = p - a;

                    // too far up or down for it to be this part
                    if (toP.y > close || toP.y < -Mathf.Abs(along.y) - close)
                    {
                        continue;
                    }

                    float t = Mathf.Clamp01(Vector3.Dot(toP, along) / Mathf.Max(along.sqrMagnitude, .0001f));
                    float d = Vector3.Distance(toP, along * t);

                    // ( only onto somewhere further down )
                    if (d < close && d < nearest && other[m].y <= p.y)
                    {
                        nearest = d;
                        into = k;
                        intoPoint = m;
                    }
                }
            }

            if (into >= 0)
            {
                return true;
            }
        }

        return false;
    }

    // How much wider the ones that joined strand i make it at point j, growing in over a few points
    float JoinedWidth(int i, int j)
    {
        const float growPoints = 5;
        float width = 0;

        foreach (var (at, added) in joined[i])
        {
            width += added * Mathf.SmoothStep(0, 1, (j - at + 1) / growPoints);
        }

        return width;
    }

    // A strand that joined another one doesn't bounce anymore after that
    void DropJoinedBounces(int[] bounceEnds)
    {
        for (int i = Paths.Count - 1; i >= 0; i--)
        {
            if (joins[i] < 0)
            {
                continue;
            }

            int first = i > 0 ? bounceEnds[i - 1] : 0;
            float joinedY = Paths[i][Paths[i].Count - 1].y;

            // ( the first one's its top )
            for (int b = bounceEnds[i] - 1; b > first; b--)
            {
                if (bouncePoints[b].y < joinedY)
                {
                    bouncePoints.RemoveAt(b);
                    bounceVels.RemoveAt(b);
                    bounceAts.RemoveAt(b);
                    bounceNormals.RemoveAt(b);
                }
            }

        }
    }

    // The strand that strand i ends up in, itself if it doesn't join any
    public int EndStrand(int i)
    {
        // ( the count's just in case they're from before points were added )
        for (int n = 0; n < joins.Count && i < joins.Count && joins[i] >= 0; n++)
        {
            i = joins[i];
        }

        return i;
    }


    public float TopAngle(int i) => Setting(topAngles, i);
    public float TopPush(int i) => Setting(topPushes, i);
    public float BounceLift(int i) => Setting(bounceLifts, i);

    static float Setting(List<float> list, int i)
    {
        return list != null && i < list.Count ? list[i] : 0;
    }

    // Makes sure every top point has all of its settings, call before changing them
    public void MatchTopSettings()
    {
        topAngles ??= new List<float>();
        topPushes ??= new List<float>();
        startWidths ??= new List<float>();
        endWidths ??= new List<float>();
        bounceLifts ??= new List<float>();
        topGroups ??= new List<float>();

        int amount = waterfallTopPoints.Count;

        foreach (var list in TopSettings)
        {
            while (list.Count < amount) list.Add(0);
            if (list.Count > amount) list.RemoveRange(amount, list.Count - amount);
        }
    }

    // How wide strand i is at point j of the count on its path, in meters
    public float StrandWidth(int i, int j, int count)
    {
        float width = widthCurve.Evaluate((float)j / (float)count) * widthMultiplier;
        float added = Mathf.Lerp(Setting(startWidths, i), Setting(endWidths, i), (float)j / (float)Mathf.Max(count - 1, 1));

        // ( not touched if there's nothing added, so falls without any stay exactly the same )
        return added != 0 ? Mathf.Max(0, width + added) : width;
    }

    // Which way a strand's width goes at point j
    public static Vector3 StrandSide(List<Vector3> path, int j)
    {
        int from = Mathf.Max(j - 1, 0);
        return Vector3.Cross((path[from] - path[from + 1]).normalized, Vector3.up).normalized;
    }

    // TracePath with all of top point i's settings
    public List<Vector3> TraceStrand(int i, Vector3 topPoint, bool record)
    {
        return TracePath(topPoint, record, TopAngle(i), TopPush(i), BounceLift(i));
    }

    // How a strand sets off from its top point : towards our center and / or our forward, turned by angle,
    // and faster or slower by push ( along our forward if it wouldn't have any speed itself )
    public Vector3 StartVelocity(Vector3 topPoint, float angle, float push)
    {
        Vector3 v = Towards(topPoint) * towardsCenterVelocity;
        v += Main.forward * forwardVelocity;

        if (push != 0)
        {
            float speed = v.magnitude;
            v = (speed > .0001f ? v / speed : Main.forward) * Mathf.Max(0, speed + push);
        }

        return Quaternion.AngleAxis(angle, Vector3.up) * v;
    }


    // The way the water wants to go from here , flat : downhill , or to our center
    Vector3 Towards(Vector3 p)
    {
        if (!untilWater)
        {
            Vector3 towardsCenter = Main.position - p;
            return new Vector3(towardsCenter.x, 0, towardsCenter.z).normalized;
        }

        float around = Mathf.Max(stepSize, 3);
        Vector3 downhill = new Vector3(
            GroundHeight(p + Vector3.left * around, p.y) - GroundHeight(p + Vector3.right * around, p.y), 0,
            GroundHeight(p + Vector3.back * around, p.y) - GroundHeight(p + Vector3.forward * around, p.y));

        return downhill.magnitude > .01f ? downhill.normalized : Vector3.zero;
    }

    float GroundHeight(Vector3 p, float otherwise)
    {
        return Physics.Raycast(p + Vector3.up * maxDistance * 2, Vector3.down, out RaycastHit hit, maxDistance * 10, LayerMask.GetMask("Terrain")) ? hit.point.y : otherwise;
    }

    // The first water on the way from one point to the next
    bool HitsWater(Vector3 from, Vector3 to, out Vector3 at)
    {
        float nearest = float.MaxValue;
        at = to;

        foreach (var hit in Physics.RaycastAll(from, to - from, Vector3.Distance(from, to), ~0, QueryTriggerInteraction.Collide))
        {
            bool water = (waterLayers & (1 << hit.collider.gameObject.layer)) != 0 || hit.collider.tag == "WaterArea";

            // ( not a waterfall that's on that layer )
            if (water && hit.distance < nearest && hit.collider.GetComponentInParent<Waterfall>() == null)
            {
                nearest = hit.distance;
                at = hit.point;
            }
        }

        return nearest < float.MaxValue;
    }

    // if the last one traced got to water
    [System.NonSerialized] public bool reachedWater;


    // One strand, from its top point down the terrain to the water level ( our height ) , or til it hits water
    // record : also save its bounces etc. for the emitters ( off for just previewing it in the editor )
    public List<Vector3> TracePath(Vector3 topPoint, bool record, float angle = 0, float push = 0, float lift = 0)
    {

            waterLevel = Main.position.y;
            reachedWater = false;

            List<Vector3> path = new List<Vector3>();
            path.Add(topPoint);
            numberBounces = 0;

            bool canDo = true;
            float downVel = 0;

            velocity = StartVelocity(topPoint, angle, push);

            if (record)
            {
                bouncePoints.Add(new Vector4(topPoint.x, topPoint.y, topPoint.z, velocity.magnitude));
                bounceVels.Add(velocity);
                bounceAts.Add(0);
                bounceNormals.Add(Vector3.up);

                finalTopPoints.Add(new Vector4(topPoint.x, topPoint.y, topPoint.z, velocity.magnitude));
                finalTopVels.Add(velocity);
            }

            // til water it goes as far as it has to ( but there does have to be some end to it )
            int most = untilWater ? Mathf.Max(maxPathCount, 1000) : maxPathCount;

            while (canDo == true && path.Count < most)
            {
                Vector3 lastPoint = path[path.Count - 1];


                Vector3 nextPoint = lastPoint + velocity.normalized * stepSize + Vector3.up * upAmount;
                velocity += Vector3.up * downVelocity;
                velocity *= dampening;

                RaycastHit hit;

                int layer_mask = LayerMask.GetMask("Terrain");
                if (Physics.Raycast(nextPoint + Vector3.up * maxDistance * 2, Vector3.down, out hit, maxDistance * 10, layer_mask))
                {

                    // after its first bounce it stays this far off of the ground ( but not where the ground's under
                    // the water, or it would never get down to it )
                    Vector3 lifted = Vector3.up * (hit.point.y > waterLevel ? lift : 0);
                    float floor = hit.point.y + (numberBounces > 0 ? lifted.y : 0);

                    if (floor > nextPoint.y)
                    {

                        velocity = Vector3.Reflect(velocity, hit.normal);

                        velocity += Towards(hit.point) * (untilWater ? Mathf.Max(forwardVelocity, towardsCenterVelocity) : forwardVelocity) * forwardForceOnBounce;
                        velocity *= dampenOnBounce;
                        velocity += Vector3.up * downVelocity;

                        nextPoint = hit.point + lifted + Vector3.up * upAmount;// new Vector3(nextPoint.x, hit.point.y, nextPoint.z);

                        if (record)
                        {
                            bouncePoints.Add(new Vector4(hit.point.x, hit.point.y + lifted.y, hit.point.z, velocity.magnitude));
                            bounceVels.Add(velocity);
                            bounceAts.Add(path.Count);
                            bounceNormals.Add(hit.normal);
                        }

                        // downVel = -downVel * .01f;
                        numberBounces++;

                        if (numberBounces > maxBounces && !untilWater)
                        {
                            canDo = false;
                        }

                    }



                    /*if (velocity.y < -30)
                    {
                        canDo = false;
                    }*/
                }
                else if (!untilWater)
                {
                    canDo = false;
                }


                if (untilWater && HitsWater(lastPoint, nextPoint, out Vector3 water))
                {
                    nextPoint = water;
                    canDo = false;
                    reachedWater = true;
                }
                else if (nextPoint.y < waterLevel)
                {
                    nextPoint = new Vector3(nextPoint.x, waterLevel, nextPoint.z);
                    canDo = false;
                    reachedWater = true;
                }
                else if (untilWater && (path.Count == most - 1 || (path.Count > 20 && Vector3.Distance(nextPoint, path[path.Count - 16]) < stepSize * 2)))
                {
                    // stuck in a dip , it'd only go back and forth
                    canDo = false;
                }

                if (canDo == false && record)
                {
                    bouncePoints.Add(new Vector4(nextPoint.x, nextPoint.y, nextPoint.z, velocity.magnitude));
                    bounceVels.Add(velocity);
                    bounceAts.Add(path.Count);
                    bounceNormals.Add(Vector3.up);

                    finalBottomPoints.Add(new Vector4(nextPoint.x, nextPoint.y, nextPoint.z, velocity.magnitude));
                    finalBottomVels.Add(velocity);
                }


                path.Add(nextPoint);

            }

            return path;

    }



    public void Reset()
    {

        recreating = true;
        waterfallTopPoints = new List<Vector3>();
        foreach (var list in TopSettings) list?.Clear();
        maxTopPoint = new Vector3(0, -10000, 0);

    }


    public void OnTriggerEnter(Collider other)
    {
        if (God.IsOurWren(other))
        {
            print("Wren is in the waterfall");
            EnterWaterfall();

        }
    }

    public void OnTriggerExit(Collider other)
    {
        if (God.IsOurWren(other))
        {
            if (inWaterfall)
            {
                print("Wren is out of the waterfall");
                ExitWaterfall();
            }
        }
    }
    public void EnterWaterfall()
    {
        inWaterfall = true;
        God.audio.Play(enterWaterfallClip);
    }

    public void ExitWaterfall()
    {
        inWaterfall = false;
        God.audio.Play(exitWaterfallClip);
    }

    // Adds a top point next to the ones it's closest to, so the strands stay in order along the edge. Returns where it went
    public int AddTopPoint(Vector3 p)
    {
        if (waterfallTopPoints.Count < 2)
        {
            return InsertTopPoint(waterfallTopPoints.Count, p);
        }

        int last = waterfallTopPoints.Count - 1;

        // on either end, or whichever gap it's the smallest detour for
        int best = 0;
        float bestDist = Vector3.Distance(p, waterfallTopPoints[0]);

        for (int i = 0; i < last; i++)
        {
            Vector3 a = waterfallTopPoints[i];
            Vector3 b = waterfallTopPoints[i + 1];
            float detour = Vector3.Distance(a, p) + Vector3.Distance(p, b) - Vector3.Distance(a, b);

            if (detour < bestDist)
            {
                bestDist = detour;
                best = i + 1;
            }
        }

        if (Vector3.Distance(p, waterfallTopPoints[last]) < bestDist)
        {
            best = last + 1;
        }

        return InsertTopPoint(best, p);
    }

    // with settings halfway between the ones on either side of it
    int InsertTopPoint(int at, Vector3 p)
    {
        MatchTopSettings();

        int last = waterfallTopPoints.Count - 1;
        int before = Mathf.Max(at - 1, 0);
        int after = Mathf.Min(at, last);

        foreach (var list in TopSettings)
        {
            float between = last < 0 ? 0
                : list == topGroups ? (list[before] == list[after] ? list[before] : 0)
                : list == topAngles ? Mathf.LerpAngle(list[before], list[after], .5f)
                : (list[before] + list[after]) * .5f;

            list.Insert(at, between);
        }

        waterfallTopPoints.Insert(at, p);
        return at;
    }

    public void RemoveTopPoint(int i)
    {
        MatchTopSettings();
        waterfallTopPoints.RemoveAt(i);

        foreach (var list in TopSettings)
        {
            list.RemoveAt(i);
        }
    }


    // Puts our saved points back on the emitters without tracing the terrain again
    public void RefillEmitters()
    {
        int strands = waterfallTopPoints.Count;

        // older falls saved their top and bottom points once per regenerate, the last ones are the real ones
        KeepLast(finalTopPoints, strands);
        KeepLast(finalTopVels, strands);
        KeepLast(finalBottomPoints, strands);
        KeepLast(finalBottomVels, strands);

        RegeneratePoints();
    }

    void KeepLast<T>(List<T> list, int amount)
    {
        if (list.Count > amount)
        {
            list.RemoveRange(0, list.Count - amount);
        }
    }






}
