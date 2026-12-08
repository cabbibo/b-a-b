using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using IMMATERIA;
using EasyButtons;


public class BindNewTruthData : Binder
{
    public Form form;

    public int toAdd;
    public int toAddID = -1;
    public int total;

    public Transform truthAdder;

    [Tooltip( "0 -> 1 : the ones being added leave Truth Adder and join the truth, one by one. OnAdded takes the rest " +
              "( a cut scene's CutScenePathFollow drives this )" )]
    [Range( 0 , 1 )] public float addBlend;

    [Tooltip( "How much the ones being added are carried along with Truth Adder as it moves ( 1 = right with it, " +
              "0 = only pulled, so they trail behind )" )]
    [Range( 0 , 1 )] public float addFollow = 1;

    [Tooltip( "Some of them carried less and pulled softer, so they trail behind it as it moves ( 0 = all right with " +
              "it, 1 = the most trailing ones hardly carried at all )" )]
    [Range( 0 , 1 )] public float addTrail = .8f;

    [Tooltip( "How far out round Truth Adder the ones being added splay ( times its scale ), times the cube root of how " +
              "many there are ( so 8 to add = 2x as wide as 1, 64 = 4x : the same crowding however many )" )]
    public float addSpreadScale = 5;

    [Header( "Joining" )]
    [Tooltip( "How hard one that's just joined is thrown out from the truth's center ( at first )" )]
    public float joinBurst = 20000;

    [Tooltip( "How hard it's then sucked back in" )]
    public float joinSuck = 30000;

    [Tooltip( "How long the burst and suck take ( seconds ), before it settles into the usual" )]
    public float joinTime = 2;

    public enum AlignType { Grid , Mesh , Center }

    [Header( "Attempting To Align" )]
    [Tooltip( "On : the ones in the truth are pulled to their spots ( building over Align In Time ) and go grey, ending " +
              "right on them, still, all pointing the same way. Off : thrown out, then pulled back in to the center in " +
              "clumps, then the usual. Key this on a cut scene" )]
    public bool aligning;

    [Tooltip( "How long it takes to get all the way aligned after Aligning's turned on ( seconds )" )]
    public float alignInTime = 1.5f;

    [Tooltip( "How long letting go takes after it's turned off ( seconds : short, so it's a snap )" )]
    public float alignOutTime = .1f;

    // how aligned they are now, 0 - 1 ( heads up / down to Aligning over the times above )
    float alignAmount;

    [Tooltip( "Grid = a cube of spots. Mesh = remaking a crystal : spread over Align Mesh's surface, pointing out along it. " +
              "Center = all at exactly the truth's center" )]
    public AlignType alignType = AlignType.Grid;

    [Tooltip( "How big the grid is ( across, in the truth's own space : 1 = about the size of its usual cloud's spots )" )]
    public float alignSize = 1;

    [Tooltip( "For Mesh : the crystal to remake ( needs Read/Write on in its import settings for builds )" )]
    public Mesh alignMesh;

    [Tooltip( "For Mesh : where it is ( its position, rotation and scale ). Else on the truth" )]
    public Transform alignMeshTransform;

    [Tooltip( "How hard they're thrown out when Aligning's turned off ( times how aligned they'd got ). Turning it on and " +
              "off = bouncing" )]
    public float alignBurst = 30000;

    [Tooltip( "How long the throw out lasts after a drop ( seconds )" )]
    public float alignBurstTime = .4f;

    [Tooltip( "How hard they're then pulled back in to the center, after the throw out" )]
    public float alignSuck = 30000;

    [Tooltip( "How long the pull back in takes to build up and fade ( seconds : longer than Align Burst Time, so it " +
              "comes after )" )]
    public float alignSuckTime = .8f;

    [Tooltip( "While they're pulled back in, how hard they also clump up : one clump for each island's crystals, round " +
              "the center" )]
    public float alignClump = 2000;

    [Tooltip( "How far out from the center the clumps are ( in the truth's own space )" )]
    public float alignClumpSize = .3f;

    [Header( "Continuous Alignment Attempts" )]
    [Tooltip( "On : it keeps trying to align by itself ( Aligning / Align Type ignored ) : a few attempts at each type " +
              "that pop apart before they get there ( each getting further, popping harder ), then one that locks and " +
              "holds, then a pop on to the next type ( Grid, Mesh if there's an Align Mesh, Center, round again )" )]
    public bool continuousAlignmentAttempts;

    [Tooltip( "How many attempts at each type pop apart before one locks" )]
    public int attemptsBeforeLock = 3;

    [Tooltip( "How long it's held, locked, before moving on ( seconds )" )]
    public float lockTime = 2.5f;

    [Tooltip( "How long each pop lasts before the next attempt ( seconds )" )]
    public float popTime = .5f;

    [Header( "Super Simulation" )]
    [Tooltip( "On : extra alive. Attractors drift through it ( pulling, swirling, now and then pushing ), repellers carve " +
              "through, the whole thing breathes. Eased in and out over Super Fade Time" )]
    public bool superSimulation;

    public float superFadeTime = 1.5f;

    [Tooltip( "How hard it all pulls and pushes" )]
    public float superStrength = 1;

    [Tooltip( "How fast the attractors and repellers move about, and their pulls swell and fade" )]
    public float superSpeed = 1;

    [Tooltip( "How far out from the truth's center it all reaches ( world units ). Match it to the usual cloud : the " +
              "cyan sphere ( select this ) should take in most of the crystals" )]
    public float superSize = 30;

    [Tooltip( "How far up from the truth's center it all is ( world units ), so being bigger it doesn't go through the floor" )]
    public float superHeight = 15;

    [Tooltip( "Each crystal's own offset to every attractor / repeller ( Super Size units ), so they gather in clouds, " +
              "not lines. More = looser" )]
    public float superSpread = .15f;

    [Tooltip( "How fast the spread goes down to 0 ( tight ) and back up to Super Spread, each color at its own time " +
              "( times Super Speed )" )]
    public float superSpreadPulse = .25f;

    [Tooltip( "Smooth curl noise on top, flowing slowly" )]
    public float superNoise = 200;

    [Header( "Super Simulation : Color Clumping" )]
    [Tooltip( "How hard each island's crystals pull together ( round their own drifting spot ). Each color's pull comes " +
              "and goes at its own times" )]
    public float superColorClump = 300;

    [Tooltip( "How far out from the center each color's spot wanders ( Super Size units )" )]
    public float superColorClumpRange = .4f;

    [Tooltip( "How fast each color's pull comes and goes ( times Super Speed )" )]
    public float superColorClumpPulse = .3f;

    [Tooltip( "How much of the usual simulation's forces are kept while it's on ( 1 = all of them, 0 = none )" )]
    [Range( 0 , 1 )] public float superUsualForces = .4f;

    // ( the rest in Super Size units : 1 = Super Size )
    [Header( "Super Simulation : Attractors" )]
    [Range( 0 , 8 )] public int superAttractors = 5;

    [Tooltip( "How far out from the center they wander ( Super Size units )" )]
    public float superAttractRange = .6f;

    [Tooltip( "How far round each it reaches ( Super Size units )" )]
    public float superAttractRadius = .35f;

    [Tooltip( "How hard each pulls ( or pushes, when it's flipped )" )]
    public float superAttractPull = 600;

    [Tooltip( "How hard they swirl round each" )]
    public float superAttractSwirl = 400;

    [Tooltip( "How fast their pulls swell, fade and flip ( times Super Speed )" )]
    public float superAttractPulse = 1;

    [Header( "Super Simulation : Repellers" )]
    [Range( 0 , 8 )] public int superRepellers = 3;

    [Tooltip( "How far out from the center they wander ( Super Size units )" )]
    public float superRepelRange = .5f;

    [Tooltip( "How far round each it pushes ( Super Size units )" )]
    public float superRepelRadius = .17f;

    public float superRepelPush = 1500;

    [Header( "Super Simulation : Whole Thing" )]
    [Tooltip( "How hard it breathes in and out" )]
    public float superBreathe = 150;

    [Tooltip( "How fast it breathes ( times Super Speed )" )]
    public float superBreatheSpeed = .5f;

    [Tooltip( "How hard it's pulled back to the center, so it stays together" )]
    public float superHold = 300;

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color( 0 , 1 , 1 , .4f );
        Gizmos.DrawWireSphere( transform.position + Vector3.up * superHeight , superSize );
    }

    float superAmount;

    float SuperAmount()
    {
        float dt = Mathf.Max( Time.deltaTime , .0001f );
        superAmount = superFadeTime > 0 ? Mathf.MoveTowards( superAmount , superSimulation ? 1 : 0 , dt / superFadeTime ) : ( superSimulation ? 1 : 0 );
        return superAmount;
    }

    public ComputeBuffer numCrystalsBuffer;

    float lastAlign;
    float alignRelease;
    float alignPull;

    // the pull back in : follows the throw out, but slower, so it builds after it and lasts longer ( asked once a
    // dispatch, after AlignRelease )
    float AlignPull()
    {
        float dt = Mathf.Max( Time.deltaTime , .0001f );
        float k = alignSuckTime > 0 ? 1 - Mathf.Exp( -dt / alignSuckTime ) : 1;
        alignPull += ( alignRelease - alignPull ) * k;
        return alignPull;
    }

    /*
        For the Mesh alignment : a point each on the mesh's surface ( spread by area, the same every time ), and its
        normal. Remade when the mesh or how many crystals there are changes
    */
    ComputeBuffer alignPoints;
    Mesh          alignPointsMesh;
    int           alignPointsCount;

    ComputeBuffer AlignPoints()
    {
        int count = alignMesh != null ? Mathf.Max( 1 , total ) : 1;
        if ( alignPoints != null && alignPointsMesh == alignMesh && alignPointsCount == count ) return alignPoints;

        alignPoints?.Release();
        alignPointsMesh = alignMesh;
        alignPointsCount = count;

        var data = new Vector3[count * 2];

        if ( alignMesh != null ) {
            var verts = alignMesh.vertices;
            var norms = alignMesh.normals;
            var tris = alignMesh.triangles;

            // how far along the total area each triangle ends
            var areaUpTo = new float[tris.Length / 3];
            float area = 0;
            for ( int t = 0; t < areaUpTo.Length; t++ ) {
                Vector3 a = verts[tris[t * 3]] , b = verts[tris[t * 3 + 1]] , c = verts[tris[t * 3 + 2]];
                area += Vector3.Cross( b - a , c - a ).magnitude * .5f;
                areaUpTo[t] = area;
            }

            var random = new System.Random( 1234 );
            for ( int i = 0; i < count && areaUpTo.Length > 0; i++ ) {
                int t = System.Array.BinarySearch( areaUpTo , (float)random.NextDouble() * area );
                if ( t < 0 ) t = ~t;
                t = Mathf.Min( t , areaUpTo.Length - 1 );

                // a random spot on it
                float u = (float)random.NextDouble() , v = (float)random.NextDouble();
                if ( u + v > 1 ) { u = 1 - u; v = 1 - v; }

                int i0 = tris[t * 3] , i1 = tris[t * 3 + 1] , i2 = tris[t * 3 + 2];
                data[i * 2] = verts[i0] + ( verts[i1] - verts[i0] ) * u + ( verts[i2] - verts[i0] ) * v;
                data[i * 2 + 1] = norms.Length == verts.Length
                    ? ( norms[i0] * ( 1 - u - v ) + norms[i1] * u + norms[i2] * v ).normalized
                    : Vector3.Cross( verts[i1] - verts[i0] , verts[i2] - verts[i0] ).normalized;
            }
        }

        alignPoints = new ComputeBuffer( count , sizeof( float ) * 6 );
        alignPoints.SetData( data );
        return alignPoints;
    }

    void OnDestroy() => alignPoints?.Release();

    static readonly int AlignAttemptID = Shader.PropertyToID( "_NewTruthAlignAttempt" );

    // how aligned they are, heading to Aligning ( asked once a dispatch, first ). The greying's on the crystals'
    // material, so it's a global
    float AlignAmount()
    {
        float dt = Mathf.Max( Time.deltaTime , .0001f );

        // what it's heading for : Aligning / Align Type, or the attempts doing it by themselves
        bool on = aligning;
        alignTypeNow = alignType;
        if ( continuousAlignmentAttempts ) StepAttempts( dt , out on );

        float time = on ? alignInTime : alignOutTime;
        alignAmount = time > 0 ? Mathf.MoveTowards( alignAmount , on ? 1 : 0 , dt / time ) : ( on ? 1 : 0 );

        Shader.SetGlobalFloat( AlignAttemptID , alignAmount );
        return alignAmount;
    }

    void OnDisable() => Shader.SetGlobalFloat( AlignAttemptID , 0 );

    /*
        Continuous attempts : on for a while ( attempt k of n gets k / ( n + 1 ) of the way there, the last all the way,
        then held Lock Time ), off for Pop Time ( the pop : letting go throws them out, harder the further they got ),
        and again. After the one that locks, on to the next type
    */
    AlignType alignTypeNow;
    int       attemptType;    // ( which of AttemptTypes )
    int       attempt;        // ( this type's attempt : attemptsBeforeLock = the one that locks )
    bool      attemptOn = true;
    float     attemptTimer;

    AlignType[] AttemptTypes() => alignMesh != null
        ? new[] { AlignType.Grid , AlignType.Mesh , AlignType.Center }
        : new[] { AlignType.Grid , AlignType.Center };

    void StepAttempts( float dt , out bool on )
    {
        var types = AttemptTypes();
        attemptType %= types.Length;
        int n = Mathf.Max( 0 , attemptsBeforeLock );

        attemptTimer += dt;

        if ( attemptOn ) {
            bool locking = attempt >= n;
            float onFor = locking ? alignInTime + lockTime : alignInTime * ( attempt + 1f ) / ( n + 1f );

            if ( attemptTimer >= onFor ) {
                attemptOn = false;
                attemptTimer = 0;

                if ( locking ) {
                    attempt = 0;
                    attemptType = ( attemptType + 1 ) % types.Length;
                } else {
                    attempt++;
                }
            }
        } else if ( attemptTimer >= popTime ) {
            attemptOn = true;
            attemptTimer = 0;
        }

        on = attemptOn;
        alignTypeNow = types[attemptType];
    }

    // how much it's just let go ( how aligned it was ), fading off over Align Burst Time ( asked once a dispatch )
    float AlignRelease()
    {
        float dt = Mathf.Max( Time.deltaTime , .0001f );
        alignRelease *= alignBurstTime > 0 ? Mathf.Exp( -dt / alignBurstTime ) : 0;
        alignRelease += Mathf.Max( 0 , lastAlign - alignAmount );
        lastAlign = alignAmount;
        return alignRelease;
    }

    Matrix4x4 lastTruthAdder;
    bool      hasLastTruthAdder;

    public override void Create()
    {
        GetTotal();
        form.count = Mathf.Max( 1 , total );

        // the form needs at least 1 particle, but with no crystals that 1 shouldn't be drawn
        foreach (var drawer in FindObjectsOfType<DrawInstancedMesh>( true )) {
            if ( drawer.form == form ) {
                drawer.enabled = total > 0;
            }
        }
    }

    public void GetTotal()
    {

        total = WrenUtils.God.state.TotalCrystals;

        numCrystalsBuffer = new ComputeBuffer( 7 , sizeof(int) );
        numCrystalsBuffer.SetData( WrenUtils.God.state.crystalsCollectedPerIsland );


    }

    public override void Bind()
    {

        toBind.BindInt( "_ToAdd" , () => toAdd );
        toBind.BindInt( "_Total" , () => total );
        toBind.BindBuffer( "_NumCrystalsBuffer" , () => numCrystalsBuffer );
        toBind.BindInt( "_ToAddID" , () => toAddID );
        toBind.BindFloat( "_AddBlend" , () => addBlend );

        toBind.BindMatrix( "_TruthAdder" , () => truthAdder.localToWorldMatrix );
        toBind.BindMatrix( "_TruthAdderMove" , TruthAdderMove );
        toBind.BindFloat( "_AddFollow" , () => addFollow );
        toBind.BindFloat( "_AddTrail" , () => addTrail );
        toBind.BindFloat( "_AddSpread" , () => addSpreadScale );
        toBind.BindFloat( "_JoinBurst" , () => joinBurst );
        toBind.BindFloat( "_JoinSuck" , () => joinSuck );
        toBind.BindFloat( "_JoinTime" , () => joinTime );
        toBind.BindFloat( "_AlignAttempt" , AlignAmount );
        toBind.BindFloat( "_AlignSize" , () => alignSize );
        toBind.BindFloat( "_AlignRelease" , AlignRelease );
        toBind.BindFloat( "_AlignBurst" , () => alignBurst );
        toBind.BindFloat( "_AlignPull" , AlignPull );
        toBind.BindFloat( "_AlignSuck" , () => alignSuck );
        toBind.BindFloat( "_AlignClump" , () => alignClump );
        toBind.BindFloat( "_AlignClumpSize" , () => alignClumpSize );
        toBind.BindFloat( "_Super" , SuperAmount );
        toBind.BindFloat( "_SuperStrength" , () => superStrength );
        toBind.BindFloat( "_SuperSpeed" , () => superSpeed );
        toBind.BindFloat( "_SuperSize" , () => superSize );
        toBind.BindFloat( "_SuperUsual" , () => superUsualForces );
        toBind.BindFloat( "_SuperSpread" , () => superSpread );
        toBind.BindFloat( "_SuperSpreadPulse" , () => superSpreadPulse );
        toBind.BindFloat( "_SuperNoise" , () => superNoise );
        toBind.BindFloat( "_SuperHeight" , () => superHeight );
        toBind.BindFloat( "_SuperColorClump" , () => superColorClump );
        toBind.BindFloat( "_SuperColorClumpRange" , () => superColorClumpRange );
        toBind.BindFloat( "_SuperColorClumpPulse" , () => superColorClumpPulse );
        toBind.BindInt( "_SuperAttractors" , () => superAttractors );
        toBind.BindFloat( "_SuperAttractRange" , () => superAttractRange );
        toBind.BindFloat( "_SuperAttractRadius" , () => superAttractRadius );
        toBind.BindFloat( "_SuperAttractPull" , () => superAttractPull );
        toBind.BindFloat( "_SuperAttractSwirl" , () => superAttractSwirl );
        toBind.BindFloat( "_SuperAttractPulse" , () => superAttractPulse );
        toBind.BindInt( "_SuperRepellers" , () => superRepellers );
        toBind.BindFloat( "_SuperRepelRange" , () => superRepelRange );
        toBind.BindFloat( "_SuperRepelRadius" , () => superRepelRadius );
        toBind.BindFloat( "_SuperRepelPush" , () => superRepelPush );
        toBind.BindFloat( "_SuperBreathe" , () => superBreathe );
        toBind.BindFloat( "_SuperBreatheSpeed" , () => superBreatheSpeed );
        toBind.BindFloat( "_SuperHold" , () => superHold );
        toBind.BindInt( "_AlignType" , () => (int)alignTypeNow );
        toBind.BindBuffer( "_AlignPoints" , AlignPoints );
        toBind.BindInt( "_AlignPoints_COUNT" , () => alignMesh != null ? alignPointsCount : 0 ); // ( 0 = no mesh )
        toBind.BindMatrix( "_AlignMesh" , () => alignMeshTransform != null ? alignMeshTransform.localToWorldMatrix : Matrix4x4.identity );
        toBind.BindInt( "_AlignMeshOnTruth" , () => alignMeshTransform != null ? 0 : 1 );

    }

    // how Truth Adder moved since the last dispatch ( asked once a dispatch )
    Matrix4x4 TruthAdderMove()
    {
        var now = truthAdder.localToWorldMatrix;
        var move = hasLastTruthAdder ? now * lastTruthAdder.inverse : Matrix4x4.identity;
        lastTruthAdder = now;
        hasLastTruthAdder = true;
        return move;
    }


    public override void OnBirthed()
    {

    }

    public void SetToAdd( int id , int number )
    {
        toAdd = number;
        toAddID = id;
        addBlend = 0;
    }

    [Button( "OnAdded" )]
    public void OnAdded()
    {
        toAdd = 0;
        toAddID = -1;
        addBlend = 0;
    }

    [Button( "RandomToAdd" )]
    public void RandomToAdd()
    {
        // randomID
        int id = Random.Range( 0 , 7 );

        int count = WrenUtils.God.state.crystalsCollectedPerIsland[id];

        int randCount = Random.Range( 0 , count );
        SetToAdd( id , randCount );


    }
}