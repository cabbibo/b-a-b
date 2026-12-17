using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;

public class WrenSimulationController : MonoBehaviour
{
    public Wren wren;

    public Transform featherHeart;

    public bool onGround;


    [Range( 0 , 1 )]
    public float percentageRendered;


    /*
        On Mesh : every feather on On Mesh Target's surface ( each its own spot ) instead of the bird.
        Turned on  : they explode out round the bird, then slowwwly lerp onto the mesh
        Turned off : they explode out from the mesh along its normals ( bent Toward Bird ), then slowly lerp back to acting normally
        Inside Scale : their spots shrunk into the mesh ( 1 = its surface ), so they sit hidden inside and burst out through it
        Up to Max Scale / Max Brightness as they explode out, back down over the return.
        ( the mesh needs Read/Write on in its import settings for builds )
    */
    [Header( "On Mesh" )]
    public bool       onMesh;
    public MeshFilter onMeshTarget;
    public float      explodeTime     = 2;
    public float      returnTime      = 8;
    public float      explodeDistance = 6;
    [Range( 0 , 1 )] public float explodeNoise = .5f; // 0 = all the same distance and direction , 1 = 0 - 2x as far , scattered
    public float      onMeshScaleMultiplier = 1; // their size while they're on the mesh
    public float      maxScale      = 5;
    public float      maxBrightness   = 5;
    [Tooltip( "Where their spots are : 1 = on the mesh's surface , near 0 = shrunk into its middle ( hidden inside , they burst out through it )" )]
    [Range( 0 , 1 )] public float insideScale = .1f;
    [Tooltip( "Going off : how much they explode towards the bird ( 0 = straight out from the mesh )" )]
    public float      towardBird      = 1;

    private bool          wasOnMesh;
    private float         meshPointsScale;
    private bool          meshSwitched; // ( nothing happens till it's first turned on )
    private float         meshSwitchTime;
    private ComputeBuffer meshPoints;
    private Mesh          meshPointsFrom;

    // Start is called before the first frame update
    private void Start()
    {

    }

    private void OnDisable()
    {
        if ( wren != null && wren.bird.onMeshPoints == meshPoints ) {
            wren.bird.onMeshPoints = null;
            wren.bird.onMeshActive = 0;
            wren.bird.onMeshScaleBoost = 0;
            wren.bird.onMeshBrightnessBoost = 0;
        }

        meshPoints?.Release();
        meshPoints = null;
        meshPointsFrom = null;
    }

    private void UpdateOnMesh()
    {
        var bird = wren.bird;

        if ( onMesh != wasOnMesh ) {
            wasOnMesh = onMesh;
            meshSwitched = true;
            meshSwitchTime = Time.time;
        }

        float t = Time.time - meshSwitchTime;
        float explode = Mathf.Clamp01( t / Mathf.Max( explodeTime , .0001f ) );
        float back = Mathf.Clamp01( ( t - explodeTime ) / Mathf.Max( returnTime , .0001f ) );

        // off, and done going back to normal ( or never on ) : leave the bird be
        bool active = meshSwitched && ( onMesh || back < 1 ) && MakeMeshPoints();

        if ( !active ) {
            // ( only if it's ours : another controller might be using it )
            if ( meshPoints != null && bird.onMeshPoints == meshPoints ) {
                bird.onMeshActive = 0;
                bird.onMeshScaleBoost = 0;
                bird.onMeshBrightnessBoost = 0;
            }

            return;
        }

        // big and bright as they explode out ( same easing as the shader's ), back down over the return
        float pulse = explode < 1 ? 1 - Mathf.Pow( 1 - explode , 3 ) : 1 - Mathf.SmoothStep( 0 , 1 , back );

        bird.onMeshPoints = meshPoints;
        bird.onMeshCount = meshPoints.count / 2;
        bird.onMeshTransform = onMeshTarget.transform.localToWorldMatrix;
        bird.onMeshActive = 1;
        bird.onMeshToMesh = onMesh ? 1 : 0;
        bird.onMeshExplode = explode;
        bird.onMeshReturn = back;
        bird.onMeshDistance = explodeDistance;
        bird.onMeshNoise = explodeNoise;
        bird.onMeshTowardBird = towardBird;
        bird.onMeshScale = onMeshScaleMultiplier;
        bird.onMeshScaleBoost = ( maxScale - 1 ) * pulse;
        bird.onMeshBrightnessBoost = ( maxBrightness - 1 ) * pulse;
    }

    // spots spread evenly over the target's surface ( local : position, normal, position, normal ... ) , made once a mesh
    private bool MakeMeshPoints()
    {
        var mesh = onMeshTarget != null ? onMeshTarget.sharedMesh : null;

        if ( mesh == null ) return false;
        if ( mesh == meshPointsFrom && meshPoints != null && insideScale == meshPointsScale ) return true;

        if ( !mesh.isReadable ) {
            Debug.LogWarning( "[WrenSimulationController] On Mesh : turn Read/Write on for " + mesh.name , onMeshTarget );
            meshPointsFrom = null;
            return false;
        }

        var verts = mesh.vertices;
        var tris = mesh.triangles;

        if ( tris.Length < 3 ) return false;

        // by area , so the spots are even
        var areas = new float[tris.Length / 3];
        float total = 0;
        for ( int i = 0; i < areas.Length; i++ ) {
            total += Vector3.Cross( verts[tris[i * 3 + 1]] - verts[tris[i * 3]] , verts[tris[i * 3 + 2]] - verts[tris[i * 3]] ).magnitude;
            areas[i] = total;
        }

        int count = Mathf.Max( 4096 , wren.bird.totalShards );
        var data = new Vector3[count * 2];
        var random = new System.Random( 1 ); // ( the same spots every time )
        Vector3 middle = mesh.bounds.center;

        for ( int k = 0; k < count; k++ ) {
            float pick = (float)random.NextDouble() * total;
            int tri = System.Array.BinarySearch( areas , pick );
            if ( tri < 0 ) tri = Mathf.Min( ~tri , areas.Length - 1 );

            Vector3 a = verts[tris[tri * 3]] , b = verts[tris[tri * 3 + 1]] , c = verts[tris[tri * 3 + 2]];
            float u = (float)random.NextDouble() , v = (float)random.NextDouble();
            if ( u + v > 1 ) {
                u = 1 - u;
                v = 1 - v;
            }

            // shrunk towards the middle by insideScale ( 1 = right on the surface )
            Vector3 onSurface = a + ( b - a ) * u + ( c - a ) * v;
            data[k * 2] = middle + ( onSurface - middle ) * insideScale;
            data[k * 2 + 1] = Vector3.Cross( b - a , c - a ).normalized;
        }

        meshPoints?.Release();
        meshPoints = new ComputeBuffer( count * 2 , sizeof( float ) * 3 );
        meshPoints.SetData( data );
        meshPointsFrom = mesh;
        meshPointsScale = insideScale;
        return true;
    }

    private bool oldOnGround;

    // Update is called once per frame
    private void Update()
    {

        if ( wren == null && God.wren != null ) {
            wren = God.wren;
            onGround = wren.state.onGround;
        }

        if ( wren != null ) {
            wren.bird.percentageRendered = percentageRendered;
        }

        if ( God.wren != null ) {
            wren = God.wren;
            onGround = wren.state.onGround;
        }

        if ( wren != null ) {
            UpdateOnMesh();
        }


    }

    public void TrickTakeOff()
    {
//        print("trick ya");
        wren.state.TakeOff();
        wren.state.HitGround();
    }

    public void SetFeatherHeart()
    {
        wren.bird.specialTarget = featherHeart;
        wren.bird._LockedValue = -1;
        wren.bird.ResetAtLocation( featherHeart.position );
    }

    public void UnsetFeatherHeart()
    {
        wren.bird.specialTarget = null;
        wren.bird._LockedValue = 0;
        //wren.bird.ResetAtLocation(featherHeart.position);
    }

    public void SetPercentRendered( float v )
    {
        percentageRendered = v;
    }

    public void SetPosition( Transform t )
    {

        print( "SETTING start position here" );
        wren.startingPosition = t;
        wren.FullReset();

    }


    public void TurnOffSoul()
    {
        wren.soul.SetActive( false );
    }

    public void TurnOnSoul()
    {
        wren.soul.SetActive( true );
    }
}