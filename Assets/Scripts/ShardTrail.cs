using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WrenUtils;


[ExecuteAlways]
public class ShardTrail : MonoBehaviour
{
    public int           maxShards;
    public int           currentShards;
    public Wren          wren;
    public Material      debugMaterial;
    public ComputeShader shader;
    public ComputeBuffer shardBuffer;

    public ComputeBuffer vertBuffer;
    public ComputeBuffer triBuffer;
    public Mesh[]        meshes;


    public int       numPointsTrail;
    public Vector3[] trailPoints;

    public ComputeBuffer trailBuffer;


    public LineRenderer debugLineRenderer;


    public Mesh shardMesh;
    /*
            public int totalMeshPoints;
            public int vertsPerMesh;
            public int totalTris;
            public int trisPerMesh;*/

    public int  numGroups;
    public uint numThreads;


    public MaterialPropertyBlock mpb;

    [Header( "Bird Crystals" )]
    [Tooltip( "Each crystal keeps the color and the cut it had in the bird you caught ( the shader Birds/CrystalTrail ). Off : the island's own trail material" )]
    public bool  birdCrystals  = true;
    [Tooltip( "How long an ordinary one is, in meters" )]
    public float crystalLength = .3f;

    Material      crystalMaterial;
    ComputeBuffer cutBuffer;
    ComputeBuffer lookBuffer;
    Vector4[]     looks;                 // 4 for each shard : CrystalBirds.ShardLook
    int           looksFrom = int.MaxValue;
    int           looksTo   = -1;
    int           lastCount = -1;        // how many there were the last time the GPU heard about it
    int           drawnMost;             // the ones that were let go are still floating : keep drawing those a while
    float         drawnUntil;

    // shards from .. to ( counted in the trail, the body's not in it ) have just been collected. null : nobody said what they look like, they go by their type
    public void Dress( int from , int to , List<CrystalBirds.ShardLook> as1 )
    {
        if ( looks == null ) return;

        from = Mathf.Max( from , 0 );
        to   = Mathf.Min( to , maxShards );

        if ( to <= from ) return;

        for ( int i = from; i < to; i++ ) {
            var l = as1 != null && as1.Count > 0 ? as1[( i - from ) % as1.Count] : default;
            looks[i * 4 + 0] = l.shape;
            looks[i * 4 + 1] = l.paint;
            looks[i * 4 + 2] = l.line;
            looks[i * 4 + 3] = l.size;
        }

        looksFrom = Mathf.Min( looksFrom , from );
        looksTo   = Mathf.Max( looksTo , to );
    }

    public void OnEnable()
    {
        Create();
    }

    public void OnDisable()
    {
        Destroy();
    }


    public void Update()
    {
        RenderShards();
    }

    public void FixedUpdate()
    {
        UpdateShards();
    }

    public void Create()
    {

//        print( "hi" );

        if ( mpb == null ) {
            mpb = new MaterialPropertyBlock();
        }


        //        vertBuffer = new ComputeBuffer(shardMesh.vertices.Length, 8 * sizeof(float));
        //        triBuffer = new ComputeBuffer(shardMesh.triangles.Length, sizeof(int));


        maxShards = wren.shards.maxShards - wren.shards.numShardsInBody;

        shardBuffer = new ComputeBuffer( maxShards , 16 * sizeof(float) );


        lookBuffer = new ComputeBuffer( Mathf.Max( 1 , maxShards ) * 4 , 4 * sizeof(float) );
        if ( looks == null || looks.Length != Mathf.Max( 1 , maxShards ) * 4 ) looks = new Vector4[Mathf.Max( 1 , maxShards ) * 4];
        looksFrom = 0;
        looksTo   = maxShards;
        lastCount = -1;

        var corners = CrystalBirds.CrystalBirdDraw.Corners( out int cuts );
        cutBuffer = new ComputeBuffer( cuts * CrystalBirds.CrystalBirdDraw.CORNERS , 6 * sizeof(float) );
        cutBuffer.SetData( corners );

        trailPoints = new Vector3[numPointsTrail];
        trailBuffer = new ComputeBuffer( numPointsTrail , 3 * sizeof(float) );


        for ( int i = 0; i < numPointsTrail; i++ ) {
            trailPoints[i] = wren.bird.shoulder.position - wren.bird.shoulder.forward * i * 0.04f;
        }


        populateMeshData();

        shader.SetFloat( "_Reset" , 1 );
        UpdateShards();
        shader.SetFloat( "_Reset" , 0 );


    }


    public int totalVerts;
    public int totalTris;

    public int allVerts;
    public int allTris;


    public void populateMeshData()
    {


        totalVerts = shardMesh.vertices.Length;
        totalTris = shardMesh.triangles.Length;


        float[] values = new float[totalVerts * 8];


        var positions = shardMesh.vertices;
        var normals = shardMesh.normals;
        var uvs = shardMesh.uv;

        for ( int j = 0; j < shardMesh.vertices.Length; j++ ) {

            values[j * 8 + 0] = positions[j].x;
            values[j * 8 + 1] = positions[j].y;
            values[j * 8 + 2] = positions[j].z;

            values[j * 8 + 3] = normals[j].x;
            values[j * 8 + 4] = normals[j].y;
            values[j * 8 + 5] = normals[j].z;

            if ( j < uvs.Length ) {

                values[j * 8 + 6] = uvs[j].x;
                values[j * 8 + 7] = uvs[j].y;
            } else {

                values[j * 8 + 6] = 0;
                values[j * 8 + 7] = 0;
            }

        }


        vertBuffer = new ComputeBuffer( totalVerts , 8 * sizeof(float) );
        triBuffer = new ComputeBuffer( totalTris , sizeof(int) );

        vertBuffer.SetData( values );

        triBuffer.SetData( shardMesh.triangles );


    }


    // Start is called before the first frame update
    public void Destroy()
    {

        if ( vertBuffer != null ) {
            vertBuffer.Dispose();
        }

        if ( triBuffer != null ) {
            triBuffer.Dispose();
        }

        if ( shardBuffer != null ) {
            shardBuffer.Dispose();
        }

        if ( trailBuffer != null ) {
            trailBuffer.Dispose();
        }

        if ( lookBuffer != null ) {
            lookBuffer.Dispose();
        }

        if ( cutBuffer != null ) {
            cutBuffer.Dispose();
        }

        if ( crystalMaterial != null ) {
            if ( Application.isPlaying ) Destroy( crystalMaterial );
            else DestroyImmediate( crystalMaterial );
        }
    }

    Vector3 lastBirdPosition;

    // Update is called once per frame
    public void UpdateShards()
    {
        // the bird frozen ( cut scene / Pause And Look At hold it , the menu / a slide / a tutorial make it kinematic ) :
        // the trail stays where it is too , not running on up into the bird . Moved while it's kinematic ( carried
        // somewhere ) , it follows as usual
        var rb = wren.physics.rb;
        bool birdFrozen = rb != null && ( rb.isKinematic || rb.constraints == RigidbodyConstraints.FreezeAll ) &&
                          ( wren.transform.position - lastBirdPosition ).sqrMagnitude < 1e-6f;
        lastBirdPosition = wren.transform.position;

        if ( !birdFrozen ) {
            for ( int i = numPointsTrail - 1; i > 0; i-- ) {
                trailPoints[i] = trailPoints[i - 1];
            }

            trailPoints[0] = wren.bird.shoulder.position;
        }


        debugLineRenderer.positionCount = numPointsTrail;
        debugLineRenderer.SetPositions( trailPoints );

        trailBuffer.SetData( trailPoints );

        if ( shardBuffer != null ) {

            //print("GPU BODY BIRD HEAD :" + bird.head.position );

            uint y;
            uint z;
            shader.GetKernelThreadGroupSizes( 0 , out numThreads , out y , out z );


//            print( wren.shards.collectType );


            shader.SetBuffer( 0 , "_VertBuffer" , shardBuffer );
            shader.SetBuffer( 0 , "_TrailBuffer" , trailBuffer );
            shader.SetInt( "_VertBuffer_COUNT" , maxShards );
            shader.SetInt( "_TrailBuffer_COUNT" , numPointsTrail );
            shader.SetVector( "_Chest" , wren.bird.shoulder.position );
            shader.SetFloat( "_Time" , Time.time );
            shader.SetMatrix( "_WorldToLocal" , wren.transform.worldToLocalMatrix );
            shader.SetFloat( "_TotalShardsInBody" , wren.shards.numShardsInBody );
            shader.SetFloat( "_ONumShards" , wren.shards.oNumShards );
            shader.SetFloat( "_NumShards" , wren.shards.numShards );
            // how many there were the last time it ran, not the last frame : between two of these there can be many frames, and
            // what was collected in one of the others would never be told where it starts
            shader.SetFloat( "_TmpNumShards" , lastCount < 0 ? wren.shards.tmpNumShards : lastCount );
            lastCount = wren.shards.numShards;
            shader.SetFloat( "_CollectionSpread" , wren.shards.collectSpread );
            shader.SetVector( "_WrenVel" , wren.physics.vel );
            shader.SetVector( "_CollectionPosition" , wren.shards.collectPosition );
            shader.SetFloat( "_CollectionType" , wren.shards.collectType );

            shader.SetInt( "_CrownOn" , crownOn ? 1 : 0 );
            shader.SetInt( "_CrownCount" , crownCount );
            shader.SetInt( "_CrownStartSlot" , crownStartSlot );
            shader.SetInt( "_CrownSlots" , crownSlots );
            shader.SetVector( "_CrownCenter" , crownCenter );
            shader.SetVector( "_CrownAxisA" , crownAxisA );
            shader.SetVector( "_CrownAxisB" , crownAxisB );
            shader.SetFloat( "_CrownRadius" , crownRadius );
            shader.SetFloat( "_CrownTime" , Time.time - crownStartTime );
            shader.SetFloat( "_CrownPush" , crownPush );
            shader.SetFloat( "_CrownPushTime" , crownPushTime );
            shader.SetFloat( "_CrownPullIn" , crownPullIn );
            shader.SetFloat( "_CrownPull" , crownPull );
            shader.SetFloat( "_CrownDamping" , crownDamping );
            shader.SetFloat( "_CrownStagger" , crownFillTime >= 0 ? crownFillTime : crownStagger );
            shader.SetInt( "_CrownOrdered" , crownFillTime >= 0 ? 1 : 0 );
            shader.SetFloat( "_CrownScale" , crownScale );
            shader.SetFloat( "_CrownHandoffDistance" , crownHandoffDistance );


            numGroups = (maxShards + ((int)numThreads - 1)) / (int)numThreads;

            if ( numGroups <= 0 ) {
                numGroups = 1;
            }

            shader.Dispatch( 0 , numGroups , 1 , 1 );


        }


    }

    private void RenderShards()
    {

        if ( birdCrystals && RenderCrystals() ) {
            return;
        }

        allVerts = shardMesh.vertices.Length * maxShards;
        allTris = shardMesh.triangles.Length * maxShards;

        mpb.SetBuffer( "_ShardBuffer" , shardBuffer );
        mpb.SetBuffer( "_VertBuffer" , vertBuffer );
        mpb.SetBuffer( "_TriBuffer" , triBuffer );
        mpb.SetInt( "_Count" , maxShards );
        mpb.SetInt( "_TriCount" , totalTris );
        mpb.SetInt( "_VertCount" , totalVerts );
        mpb.SetMatrix( "_Model" , wren.transform.localToWorldMatrix );
        Graphics.DrawProcedural( debugMaterial , new Bounds( transform.position , Vector3.one * 5000 ) ,
            MeshTopology.Triangles , maxShards * totalTris , 1 , null , mpb , ShadowCastingMode.TwoSided , true ,
            LayerMask.NameToLayer( "Wren" ) );


    }


    bool RenderCrystals()
    {
        if ( crystalMaterial == null ) {
            var s = Resources.Load<Shader>( "Shaders/GemBirds/CrystalTrail" );

            if ( s == null || !s.isSupported ) {
                return false;
            }

            crystalMaterial = new Material( s ) { hideFlags = HideFlags.DontSave };
        }

        if ( looksTo > looksFrom ) {
            lookBuffer.SetData( looks , looksFrom * 4 , looksFrom * 4 , ( looksTo - looksFrom ) * 4 );
            looksFrom = int.MaxValue;
            looksTo   = -1;
        }

        // no more than there are. The ones that were let go take over a minute to fade
        int have = Mathf.Clamp( wren.shards.numExtraShards , 0 , maxShards );

        if ( have >= drawnMost || Time.time > drawnUntil ) {
            drawnMost  = have;
            drawnUntil = Time.time + 90;
        }

        if ( drawnMost == 0 ) {
            return true;
        }

        mpb.SetBuffer( "_ShardBuffer" , shardBuffer );
        mpb.SetBuffer( "_LookBuffer" , lookBuffer );
        mpb.SetBuffer( "_CutBuffer" , cutBuffer );
        mpb.SetInt( "_Count" , maxShards );
        mpb.SetInt( "_CutCorners" , CrystalBirds.CrystalBirdDraw.CORNERS );
        mpb.SetFloat( "_Long" , crystalLength );
        // they move with the physics , 50 times a second : drawn between the last two steps , like the bird ( interpolated ) is
        mpb.SetFloat( "_Between" , Application.isPlaying && FrameRate.After ? Mathf.Clamp01( ( Time.time - Time.fixedTime ) / Time.fixedDeltaTime ) : 1 );
        Graphics.DrawProcedural( crystalMaterial , new Bounds( transform.position , Vector3.one * 5000 ) ,
            MeshTopology.Triangles , drawnMost * CrystalBirds.CrystalBirdDraw.CORNERS , 1 , null , mpb , ShadowCastingMode.Off , false ,
            LayerMask.NameToLayer( "Wren" ) );

        return true;
    }


    /*
        Crown gather ( IslandCrystalCollection ) : the trail's shards fly off to their own spots round an
        island's crown. Kick out a bit, then pulled in, damped enough they just arrive
    */

    [Header( "Crown Gather" )]
    public float crownPush     = .02f;  // the kick out ( per step, while it fades )
    public float crownPushTime = .6f;   // seconds of kicking out
    [Range( .01f , 1 )]
    public float crownPullIn   = .5f;   // the pull's at full this far into the kick
    public float crownPull     = .003f; // spring to its spot
    [Range( 0 , 1 ) , Tooltip( "Velocity kept each step once pulling. Low enough and they just arrive, no springing round their spot" )]
    public float crownDamping  = .88f;
    public float crownStagger  = .8f;   // seconds between the first and last getting pulled in

    bool    crownOn;
    int     crownCount;
    int     crownStartSlot;
    int     crownSlots;
    Vector3 crownCenter;
    Vector3 crownAxisA;
    Vector3 crownAxisB;
    float   crownRadius;
    float   crownStartTime;
    float   crownFillTime = -1;
    float   crownScale = 1;
    float   crownHandoffDistance;

    // the first count trail shards go to slots startSlot onwards, of slots all the way round the ring.
    // fillTime : pulled in one after the other round the ring over this many seconds ( below 0 = crownStagger, any order )
    // scale : they grow to this on the way. handoffDistance : this close to its spot, a shard gets flagged ( debug.x ) and
    // hidden a few steps later, for whoever's reading the buffer back to take over ( 0 = they all stay till EndCrown )
    public void StartCrown( int count , int startSlot , int slots , Vector3 center , Vector3 axisA , Vector3 axisB , float radius ,
        float fillTime = -1 , float scale = 1 , float handoffDistance = 0 )
    {
        crownOn = true;
        crownFillTime = fillTime;
        crownScale = scale;
        crownHandoffDistance = handoffDistance;
        crownCount = count;
        crownStartSlot = startSlot;
        crownSlots = slots;
        crownCenter = center;
        crownAxisA = axisA;
        crownAxisB = axisB;
        crownRadius = radius;
        crownStartTime = Time.time;

        // none handed over yet
        shader.SetFloat( "_Reset" , 4 );
        UpdateShards();
        shader.SetFloat( "_Reset" , 0 );
    }

    // the crown's drawing them now : ours go out
    public void EndCrown()
    {
        crownOn = false;

        shader.SetFloat( "_Reset" , 3 );
        UpdateShards();
        shader.SetFloat( "_Reset" , 0 );
    }

    // teleported ( Wren.PhaseShift , like the feathers ) : the whole trail and its shards moved along with the bird ,
    // not stretched back to where it was
    public void PhaseShift( Vector3 delta )
    {
        if ( trailPoints == null || trailBuffer == null ) return;

        for ( int i = 0; i < numPointsTrail; i++ ) {
            trailPoints[i] += delta;
        }

        lastBirdPosition += delta;

        trailBuffer.SetData( trailPoints );

        if ( shardBuffer != null ) {
            shader.GetKernelThreadGroupSizes( 0 , out numThreads , out _ , out _ );
            shader.SetBuffer( 0 , "_VertBuffer" , shardBuffer );
            shader.SetInt( "_VertBuffer_COUNT" , maxShards );
            shader.SetFloat( "_Reset" , 2 );
            shader.SetVector( "_PhaseShiftDelta" , delta );
            shader.Dispatch( 0 , Mathf.Max( 1 , ( maxShards + ( (int)numThreads - 1 ) ) / (int)numThreads ) , 1 , 1 );
            shader.SetFloat( "_Reset" , 0 );
        }
    }
}