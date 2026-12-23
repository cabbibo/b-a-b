using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;


[ExecuteAlways]
public class IslandCrystalCollection : MonoBehaviour
{
    public Portal       portal;
    public LineRenderer lineRenderer;

    public bool isEther = false;

    public float     radiusForLineRenderer = 1.0f;
    public float     lineWidth             = 0.1f;
    public int       segmentCount          = 50;
    public Transform lookAtPoint;
    public Transform cameraLookFromPoint;

    public int islandID => isEther ? portal.sceneID - 2 : portal.biome;

    // ( edit mode : what's saved , not FullState's numbers left in BaseScene - its LoadState only runs playing )
    public int crystalCount =>
        Application.isPlaying
            ? God.state.crystalsCollectedPerIsland[islandID] + God.state.tmpCrystalsCollectedPerIsland[islandID]
            : Saved( "_CrystalsCollectedPerIsland" ) + Saved( "_TMPCrystalsCollectedPerIsland" );

    int Saved( string key )
    {
        int[] a = PlayerPrefsX.GetIntArray( key );
        return islandID >= 0 && islandID < a.Length ? a[islandID] : 0;
    }


    public int crystalsNeededForCompletion => God.state.crystalsNeededForIslandCompletion[islandID];
    public float crystalPercent => (float)crystalCount / (float)God.state.crystalsNeededForIslandCompletion[islandID];

    public void OnEnable()
    {
        armed = false; // arriving : not until the bird's been outside
        searchedForDrop = false;
        foundDrop = null;

        // the crown's crystals get drawn for each camera as it renders ( the scene view too, in edit mode,
        // where Update doesn't run every frame )
        Camera.onPreCull -= DrawCrown;
        Camera.onPreCull += DrawCrown;

        if ( Drop != null ) {
            HandOverToCrystalDrop();
            UpdateRepresentation();
            return;
        }

        if ( crownAroundCrystal ) {
            SetRingPositions();
            lineRenderer.SetWidth( lineWidth , lineWidth );
            UpdateRepresentation();
            return;
        }

        lineRenderer.loop = false;
        lineRenderer.positionCount = segmentCount + 1;

        for ( int i = 0; i <= segmentCount; i++ ) {
            float angle = (float)i / (float)segmentCount * Mathf.PI;
            var pos = new Vector3( 0.0f , Mathf.Sin( angle ) , Mathf.Cos( angle ) ) * radiusForLineRenderer;
            lineRenderer.SetPosition( i , pos );
        }

        lineRenderer.SetWidth( lineWidth , lineWidth );

//        print( islandID );
        //      print( God.state.crystalsCollectedPerIsland.Length );
        UpdateRepresentation();
    }

    [Tooltip( "Hold the bird completely still for the look at the portal, then give it back its speed + direction" )]
    public bool freezeBirdWhileLooking = true;

    // only drops once the bird has been outside the zone : arriving on the island already inside it
    // ( the trigger fires straight away ) does nothing, it has to leave and come back
    bool armed;

    public void OnTriggerEnter( Collider other )
    {
        if ( God.IsOurWren( other ) && armed && !crownAroundCrystal && Drop == null ) {
            DropCrystals();
        }
    }

    public void OnTriggerExit( Collider other )
    {
        // only if it's really out : freezing the bird ( kinematic on / off ) fakes an exit + enter
        if ( God.IsOurWren( other ) && !crownAroundCrystal && BirdOutside() ) {
            armed = true;
        }
    }

    [Tooltip( "How far clear of the zone the bird has to get before it can drop again. The bird's position is its middle, " +
              "so sitting on the portal it can be just outside while its body still touches the zone : taking off then " +
              "re-touched it and dropped" )]
    public float armDistance = 3;

    // properly away from the zone ( not just its middle a hair outside ) : ready for the next time it flies in
    bool BirdOutside()
    {
        if ( God.wren == null ) {
            return false;
        }

        Vector3 p = God.wren.transform.position;

        foreach (var c in GetComponentsInChildren<Collider>()) {
            if ( c.enabled && c.isTrigger && ( c.ClosestPoint( p ) - p ).sqrMagnitude < armDistance * armDistance ) {
                return false;
            }
        }

        return true;
    }

    public void DropCrystals()
    {

        int currentExtraShards = God.wren.shards.numExtraShards;

        if ( currentExtraShards > 0 ) {

            // once per visit : it has to leave the zone before it drops again ( the freeze below fakes
            // a re-enter, and the shards picked up flying low near it meant it dropped over and over )
            armed = false;

            God.state.AddToTMPCrystalCount( islandID , currentExtraShards );


            God.wren.shards.SpendExtraShards();
            God.cameraManager.pointOfInterestManager.SetPointOfInterestForTime( lookAtPoint , cameraLookFromPoint , 3f , 100 , 60 , 1f ,
                false , .1f , freezeBirdWhileLooking );


            UpdateRepresentation();

        }


    }

    private MaterialPropertyBlock mpb;

    public void UpdateRepresentation()
    {

//        print( crystalPercent );


        if ( mpb == null ) {
            mpb = new MaterialPropertyBlock();
        }

        mpb.SetFloat( "_FillAmount" , crystalPercent );


        lineRenderer.SetPropertyBlock( mpb );
    }

    public void Update()
    {
        UpdateRepresentation();

        // the Crystal Drop does the dropping ( its own distance from its crystal ) : we just keep the island's state
        if ( Drop != null ) return;

        // not while arriving : the bird's still wherever it was before until it's put at the portal ( far away =
        // "outside", then put down in the zone = dropped ). Once it's flying and clear of the zone
        if ( Application.isPlaying && !armed && God.wren != null && God.wren.canMove &&
             ( God.sceneController == null || !God.sceneController.inLoadingTransition ) &&
             ( crownAroundCrystal ? BirdAwayFromCrown() : BirdOutside() ) ) {
            armed = true;
        }

        if ( testing && Application.isPlaying ) {
            TestTick();
        }

        if ( crownCrystal != null && ( crownAroundCrystal || testing ) ) {
            if ( crownAroundCrystal ) SetRingPositions(); // ( testing with it off leaves the arch alone )

            // close enough to the crystal with shards to give : they fly to the crown
            if ( crownAroundCrystal && Drop == null && Application.isPlaying && armed && !gathering && !testing && God.wren != null && God.wren.canMove &&
                 God.wren.shards.numExtraShards > 0 &&
                 Vector3.Distance( God.wren.transform.position , crownCrystal.position ) < crownTriggerDistance ) {
                StartCoroutine( GatherToCrown() );
            }
        }
    }


    /*
        Collection Crown : instead of the arch round the portal, a ring round the crystal above it. Fly close and
        the bird stops, the camera takes in the portal, the bird and its trail, and every shard in the trail flies
        off to its own spot round the ring ( kicked out a bit first ), going all the way round as more come in
    */

    [Header( "Crystal Drop" )]
    [Tooltip( "The island's CrystalDrop ( the root, round the portal ). Set : the NewTruth crown goes round its ring and shows how " +
              "full it is, and the dropping's all the CrystalDrop's ( nothing gets dropped here )" )]
    public CrystalDrop crystalDrop;

    // the one we hand over to : Crystal Drop, or ( empty ) the island's own, found in this scene ( one with our portal,
    // else the root one, no Drop Parent )
    CrystalDrop foundDrop;
    bool        searchedForDrop;

    public CrystalDrop Drop
    {
        get
        {
            if ( crystalDrop != null ) return crystalDrop;
            if ( foundDrop != null ) return foundDrop;
            if ( searchedForDrop ) return null; // ( looked once since we were turned on : not every frame )

            searchedForDrop = true;
            CrystalDrop root = null;

            foreach (var go in gameObject.scene.GetRootGameObjects()) {
                foreach (var d in go.GetComponentsInChildren<CrystalDrop>( true )) {
                    if ( portal != null && d.portal == portal ) {
                        foundDrop = d;
                        return d;
                    }

                    if ( d.dropParent == null && root == null ) root = d;
                }
            }

            foundDrop = root;
            return root;
        }
    }

    [Header( "Collection Crown" )]
    [Tooltip( "A ring round the Crown Crystal instead of the arch round the portal. Fly close to it and the trail's shards fly to their spots round it" )]
    public bool      crownAroundCrystal = false;
    public Transform crownCrystal;          // the crystal above the portal. The ring is in its x / y, facing its forward
    public float     crownRadius          = 6;
    public float     crownTriggerDistance = 20; // how close to the crystal the bird has to get

    [Tooltip( "Seconds after the last shard's pulled in for them to settle before the crown takes them over" )]
    public float crownSettleTime = 2;

    [Header( "Collection Crown Camera" )]
    public float crownCameraFOV     = 60;
    public float crownCameraHeight  = 2;   // up above the bird
    public float crownCameraBirdDistance = 6;  // how far behind the bird ( away from the crown ) it sits
    [Range( 0 , 1 ), Tooltip( "Where it looks between the bird ( 0 ) and the crown ( 1 )" )]
    public float crownCameraLookBlend   = .4f;
    public float crownCameraSideOffset  = 4;  // aims this far over to the trail's side, pushing the bird to the other side
    public float crownHoldTime      = .75f; // seconds the camera stays after they've all arrived

    bool      gathering;
    Transform crownLookAt;
    Transform crownCameraFrom;

    // slots all the way round : one per crystal the island needs ( the NewTruth crown's columns )
    int CrownSlots( int filled ) => Mathf.Max( 1 , NeededSafe() );

    // the NewTruth crown sim lays itself out round this when the crown's on ( BindCollectionDataAdd ) :
    // its x / y round the crystal, its first row at Crown Radius
    // ( with a Crystal Drop : round its ring, starting at its first point, going round the way its fill does )
    public bool      CrownIsCircle      => Drop != null ? Drop.centralCrystal != null : crownAroundCrystal && crownCrystal != null;
    public Matrix4x4 CrownCircleMatrix => Drop != null && Drop.centralCrystal != null
        ? Drop.RingMatrix
        : crownCrystal != null ? Matrix4x4.TRS( crownCrystal.position , crownCrystal.rotation , Vector3.one * crownRadius ) : Matrix4x4.identity;

    // the Crystal Drop takes over the dropping : our trigger round the portal's off ( its distance from its crystal is
    // the zone now ), and it counts toward this island ( our portal ) unless it's been told another
    void HandOverToCrystalDrop()
    {
        if ( !Application.isPlaying ) return; // ( edit mode : leave the scene as it's set up )

        foreach (var c in GetComponentsInChildren<Collider>( true )) {
            if ( c.isTrigger ) c.enabled = false;
        }

        if ( Drop.portal == null ) {
            Drop.portal = portal;
            Drop.isEther = isEther;
        }
    }

    // how many spots round the crown ( the Crystal Drop's ring, or one per crystal the island needs )
    public int CrownCount => Drop != null ? Mathf.Max( 1 , Drop.crystalsToFill ) : Mathf.Max( 1 , NeededSafe() );

    // how full the NewTruth crown shows : the real amount, or the test's once its shards have arrived
    public float DisplayPercent
    {
        get
        {
            if ( Drop != null ) return Drop.FillPercent;

            if ( testing && testArrived ) {
                return (float)( testFilledBefore + testPos.Length ) / Mathf.Max( 1 , NeededSafe() );
            }

            try { return crystalPercent; } catch { return 0; }
        }
    }

    // edit mode might not have the game's state about : nothing filled then
    int FilledSafe()
    {
        try { return crystalCount; } catch { return 0; }
    }

    int NeededSafe()
    {
        try { return crystalsNeededForCompletion; } catch { return 0; }
    }

    Vector3 CrownAxisA => crownCrystal.right;
    Vector3 CrownAxisB => crownCrystal.up;

    Vector3 SlotPosition( int i , int slots , out Vector3 tangent )
    {
        float angle = (float)i / slots * Mathf.PI * 2;
        tangent = -Mathf.Sin( angle ) * CrownAxisA + Mathf.Cos( angle ) * CrownAxisB;
        return crownCrystal.position + ( Mathf.Cos( angle ) * CrownAxisA + Mathf.Sin( angle ) * CrownAxisB ) * crownRadius;
    }

    // the line : a full circle round the crystal
    void SetRingPositions()
    {
        if ( crownCrystal == null ) {
            return;
        }

        lineRenderer.loop = true;
        lineRenderer.positionCount = segmentCount;

        for ( int i = 0; i < segmentCount; i++ ) {
            var p = SlotPosition( i , segmentCount , out _ );
            lineRenderer.SetPosition( i , lineRenderer.useWorldSpace ? p : lineRenderer.transform.InverseTransformPoint( p ) );
        }
    }

    bool BirdAwayFromCrown()
    {
        return God.wren != null && crownCrystal != null &&
               Vector3.Distance( God.wren.transform.position , crownCrystal.position ) > crownTriggerDistance + armDistance;
    }

    IEnumerator GatherToCrown()
    {
        gathering = true;
        armed = false; // once per visit, like dropping

        var shards = God.wren.shards;
        int extra = shards.numExtraShards;
        int before = crystalCount;

        var trail = shards.shardTrail;

        // where its trail is, before it gets frozen : the trail's points are one per physics step behind the bird,
        // and the shards spread along it by how many there are out of how many it can hold
        Vector3 velocity = God.wren.physics.vel;
        float trailLength = (float)extra / Mathf.Max( 1 , trail.maxShards ) * trail.numPointsTrail * velocity.magnitude * Time.fixedDeltaTime;
        FrameCrownCamera( God.wren.transform.position , velocity , trailLength );

        float gatherTime = trail.crownStagger + trail.crownPushTime + crownSettleTime;

        God.cameraManager.pointOfInterestManager.SetPointOfInterestForTime( crownLookAt , crownCameraFrom ,
            gatherTime + crownHoldTime , 100 , crownCameraFOV , 1f , false , .1f , true );

        trail.StartCrown( extra , before , CrownSlots( before + extra ) , crownCrystal.position , CrownAxisA , CrownAxisB , crownRadius );

        yield return new WaitForSeconds( gatherTime );

        // they're there : the crown draws them now, the trail lets them go
        God.state.AddToTMPCrystalCount( islandID , extra );
        trail.EndCrown();
        shards.SpendExtraShards();
        UpdateRepresentation();

        gathering = false;
    }

    // close behind the bird looking out to the crown + portal, the bird on one side of the screen and its trail off the other
    void FrameCrownCamera( Vector3 bird , Vector3 velocity , float trailLength )
    {
        if ( crownLookAt == null ) {
            crownLookAt = new GameObject( "CrownLookAt" ).transform;
            crownLookAt.SetParent( transform , false );
            crownLookAt.gameObject.hideFlags = HideFlags.DontSave;
            crownCameraFrom = new GameObject( "CrownCameraFrom" ).transform;
            crownCameraFrom.SetParent( transform , false );
            crownCameraFrom.gameObject.hideFlags = HideFlags.DontSave;
        }

        Vector3 tail = bird - velocity.normalized * trailLength;
        Vector3 crown = crownCrystal.position;

        // just behind the bird, looking past it to the crown + portal off in the distance
        Vector3 toCrown = crown - bird;
        if ( toCrown.sqrMagnitude < .01f ) toCrown = Vector3.forward;
        toCrown.Normalize();

        Vector3 from = bird - toCrown * crownCameraBirdDistance + Vector3.up * crownCameraHeight;

        // something in the way : come in closer to the bird
        int mask = ~LayerMask.GetMask( "Wren" );
        if ( Physics.Linecast( bird , from , out var hit , mask , QueryTriggerInteraction.Ignore ) ) {
            from = Vector3.Lerp( bird , hit.point , .8f );
        }

        // aim over to the trail's side, so the bird sits on the other side of the screen from it
        Vector3 trailSide = Vector3.ProjectOnPlane( tail - bird , toCrown );
        trailSide = trailSide.sqrMagnitude > .01f ? trailSide.normalized : Vector3.zero;

        Vector3 lookAt = Vector3.Lerp( bird , crown , crownCameraLookBlend ) + trailSide * crownCameraSideOffset;

        crownLookAt.position = lookAt;
        crownCameraFrom.position = from;
        crownCameraFrom.rotation = Quaternion.LookRotation( lookAt - from );
    }

    // the test's shards on their way ( the collected ones are the NewTruth crown's, drawn by its DrawInstancedMesh ) :
    // that crown's mesh, plain white
    Matrix4x4[] crownMatrices = new Matrix4x4[1023];

    Camera   drawingFor;
    Mesh     testMesh;
    Material testMaterial;

    Mesh TestMesh
    {
        get
        {
            if ( testMesh == null ) {
                foreach (var b in FindObjectsOfType<BindCollectionDataAdd>( true )) {
                    if ( b.crystalCollection == this && b.instanceRenderer != null ) testMesh = b.instanceRenderer.mesh;
                }

                if ( testMesh == null ) {
                    var trail = FindObjectOfType<ShardTrail>( true );
                    testMesh = trail != null ? trail.shardMesh : null;
                }
            }

            return testMesh;
        }
    }

    Material TestMaterial
    {
        get
        {
            if ( testMaterial == null ) {
                testMaterial = new Material( Shader.Find( "Standard" ) ) { enableInstancing = true , hideFlags = HideFlags.DontSave };
            }

            return testMaterial;
        }
    }

    void DrawCrown( Camera cam )
    {
        if ( this == null || !testing || testArrived || testPos == null || TestMesh == null ) {
            return;
        }

        drawingFor = cam;
        int n = 0;

        for ( int i = 0; i < testPos.Length; i++ ) {
            Vector3 fwd = testVel[i].sqrMagnitude > 1e-12f ? testVel[i].normalized : Vector3.forward;
            n = AddCrownMatrix( n , Matrix4x4.TRS( testPos[i] , Quaternion.LookRotation( fwd ) , Vector3.one * crownTestShardSize ) );
        }

        FlushCrown( n );
    }

    int AddCrownMatrix( int n , Matrix4x4 m )
    {
        crownMatrices[n++] = m;

        if ( n == crownMatrices.Length ) {
            FlushCrown( n );
            n = 0;
        }

        return n;
    }

    void FlushCrown( int n )
    {
        if ( n > 0 ) {
            Graphics.DrawMeshInstanced( TestMesh , 0 , TestMaterial , crownMatrices , n , null ,
                UnityEngine.Rendering.ShadowCastingMode.On , true , gameObject.layer , drawingFor );
        }
    }


    /*
        Test shard giving : works in edit mode. A pretend trail of shards near the crystal flies to the crown
        the same way the real ones do ( the same kick / pull / damping, on the CPU here, using the ShardTrail's
        settings ), after however many this island has filled already. The scene view ( or the game camera,
        playing ) gets put where the real shot would be. Nothing gets saved : it goes back to how it was after
    */

    [Header( "Collection Crown Test" )]
    [Min( 1 )] public int crownTestShards   = 30;
    public float          crownTestBirdSpeed = 20; // pretend bird, flying past the crystal, trail behind it
    public float          crownTestShardSize = .5f;

    bool      testing;
    bool      testArrived; // settled : the crown shows them filled in, ours go
    int       testFilledBefore;
    int       testSlots;
    double    testStartTime;
    int       testSteps;
    Vector3[] testPos;
    Vector3[] testVel;
    Vector3[] testKick;
    float[]   testStagger;

    // the ShardTrail's crown settings ( defaults if there isn't one about )
    float tPush = .02f , tPushTime = .6f , tPullIn = .5f , tPull = .003f , tDamping = .88f , tStagger = .8f;

    const float TestStepRate = 50; // like the physics steps the real one runs at

    double TestNow => Application.isPlaying ? Time.timeAsDouble : UnityEditor_TimeSinceStartup();

    static double UnityEditor_TimeSinceStartup()
    {
#if UNITY_EDITOR
        return UnityEditor.EditorApplication.timeSinceStartup;
#else
        return Time.realtimeSinceStartupAsDouble;
#endif
    }

    [EasyButtons.Button( "Test Shard Giving" )]
    public void TestShardGiving()
    {
        if ( crownCrystal == null ) {
            Debug.LogWarning( "[IslandCrystalCollection] Needs a Crown Crystal to test" , this );
            return;
        }

        var trail = Application.isPlaying && God.wren != null ? God.wren.shards.shardTrail : FindObjectOfType<ShardTrail>( true );

        if ( trail != null ) {
            tPush = trail.crownPush;
            tPushTime = trail.crownPushTime;
            tPullIn = trail.crownPullIn;
            tPull = trail.crownPull;
            tDamping = trail.crownDamping;
            tStagger = trail.crownStagger;
        }

        int n = crownTestShards;
        testFilledBefore = FilledSafe();
        testSlots = CrownSlots( testFilledBefore + n );

        // the pretend bird : out from the crystal a bit, flying across, its trail strung out behind
        Vector3 outward = Vector3.ProjectOnPlane( crownCrystal.forward , Vector3.up );
        if ( outward.sqrMagnitude < .01f ) outward = Vector3.forward;
        outward.Normalize();

        Vector3 bird = crownCrystal.position + outward * crownTriggerDistance * .8f;
        Vector3 velocity = Vector3.Cross( Vector3.up , outward ) * crownTestBirdSpeed;
        float spacing = crownTestBirdSpeed * Time.fixedDeltaTime;

        var rand = new System.Random( 1 );
        testPos = new Vector3[n];
        testVel = new Vector3[n];
        testKick = new Vector3[n];
        testStagger = new float[n];

        for ( int i = 0; i < n; i++ ) {
            Vector3 jitter = new Vector3( (float)rand.NextDouble() - .5f , (float)rand.NextDouble() - .5f , (float)rand.NextDouble() - .5f );
            testPos[i] = bird - velocity.normalized * spacing * i + jitter;
            testVel[i] = velocity * Time.fixedDeltaTime * .5f;
            testKick[i] = ( jitter.normalized + Vector3.up * .5f ).normalized;
            testStagger[i] = (float)rand.NextDouble();
        }

        FrameCrownCamera( bird , velocity , spacing * n );

        if ( Application.isPlaying ) {
            God.cameraManager.pointOfInterestManager.SetPointOfInterestForTime( crownLookAt , crownCameraFrom ,
                TestLength , 100 , crownCameraFOV , 1f , false , .1f , true );
        } else {
#if UNITY_EDITOR
            var view = UnityEditor.SceneView.lastActiveSceneView;
            if ( view != null ) view.AlignViewToObject( crownCameraFrom );

            UnityEditor.EditorApplication.update -= TestTick;
            UnityEditor.EditorApplication.update += TestTick;
#endif
        }

        testStartTime = TestNow;
        testSteps = 0;
        testing = true;
        testArrived = false;
    }

    float TestLength => tStagger + tPushTime + crownSettleTime + crownHoldTime;

    // the same as the compute's crown part, one physics step
    void TestStep( float time )
    {
        float leaving = Mathf.Clamp01( 1 - time / Mathf.Max( tPushTime , .01f ) );

        for ( int i = 0; i < testPos.Length; i++ ) {
            int slot = testFilledBefore + i;
            float angle = (float)slot / testSlots * Mathf.PI * 2;
            float ringOut = 1 + Mathf.Floor( (float)slot / testSlots ) * .1f; // each time round a row further out, like the crown
            Vector3 target = crownCrystal.position + ( Mathf.Cos( angle ) * CrownAxisA + Mathf.Sin( angle ) * CrownAxisB ) * crownRadius * ringOut;
            Vector3 tangent = -Mathf.Sin( angle ) * CrownAxisA + Mathf.Cos( angle ) * CrownAxisB;

            float turn = time - testStagger[i] * tStagger;
            float pull = Mathf.Clamp01( turn / Mathf.Max( tPushTime * tPullIn , .01f ) );

            testVel[i] += testKick[i] * tPush * leaving;
            testVel[i] += ( target - testPos[i] ) * tPull * pull;
            testVel[i] *= Mathf.Lerp( .95f , tDamping , pull );
            testVel[i] += tangent * 1e-5f;
            testPos[i] += testVel[i];
        }
    }

    // catch up on the steps since last time, stop once it's all done
    void TestTick()
    {
        if ( this == null || !testing ) {
            StopTestTick();
            return;
        }

        float elapsed = (float)( TestNow - testStartTime );
        int target = Mathf.FloorToInt( elapsed * TestStepRate );

        while ( testSteps < target ) {
            testSteps++;
            TestStep( testSteps / TestStepRate );
        }

        testArrived = elapsed > tStagger + tPushTime + crownSettleTime;

        if ( elapsed > TestLength ) {
            testing = false;
            StopTestTick();
        }

#if UNITY_EDITOR
        // edit mode only redraws when something changes : keep it drawing
        if ( !Application.isPlaying ) {
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
            UnityEditor.SceneView.RepaintAll();
        }
#endif
    }

    void StopTestTick()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.update -= TestTick;
#endif
    }

    void OnDisable()
    {
        Camera.onPreCull -= DrawCrown;
        testing = false;
        StopTestTick();
    }
}