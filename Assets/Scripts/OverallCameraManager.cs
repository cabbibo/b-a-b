using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;

// Once a frame , after the bird ( Wren.LateUpdate , 0 ) and before the ocean reads the camera ( Crest , 100 ). It used to go with
// the physics , 50 times a second , so the whole view moved in steps
[DefaultExecutionOrder( 50 )]
public class OverallCameraManager : MonoBehaviour
{
    public LerpTo                 lerpManager;
    public SlideCameraManager     slideManager;
    public TargetingCameraManager targetingManager;

    public CinematicCameraManager cinematicManager;

    public PointOfInterestCameraController pointOfInterestManager;
    public CutSceneCameraManager           cutSceneManager;

    public BaseCameraManager[] cameraManagers;

    public float[]           normalizedWeights;
    public BaseCameraManager defaultPriority;

    public Transform cameraTransform;

    public new Camera camera;
    public float  totalWeight;


    public BaseCameraManager currentPriority;


    public float priorityRequestSpeed        = .01f;
    public float priorityRequestSpeedDefault = .01f;


    public float priorityRequestTime;


    [Tooltip( "While on, this leaves the camera alone (the loading area / menu has it)." )]
    public bool holdForTransition;

    static int leftAlone = -1;

    // for whatever's moving the camera itself ( sliding into a portal ) : call it each frame you place it , and we don't
    public static void LeaveCameraThisFrame()
    {
        leftAlone = Time.frameCount;
    }

    // The smoothing here was tuned as "this much each physics step" , 50 a second. The same over however long this frame was
    public static float PerStep( float amount )
    {
        if ( !FrameRate.After ) return amount;
        return 1 - Mathf.Pow( 1 - Mathf.Clamp01( amount ) , Time.deltaTime * 50 );
    }

    public void LateUpdate()
    {
        // ( time stopped : the menu or a capture may have the camera , physics never ran then either )
        if ( FrameRate.After && Time.deltaTime > 0 ) {
            PlaceCamera();
        }
    }

    public void FixedUpdate()
    {
        if ( !FrameRate.After ) {
            PlaceCamera();
        }
    }

    // Use the weights of each value to decide where our camera goes!
    void PlaceCamera()
    {

        if ( holdForTransition ) {
            return;
        }


        if ( currentPriority == null ) {
            currentPriority = defaultPriority;
        }

        if ( normalizedWeights == null ) {
            normalizedWeights = new float[cameraManagers.Length];

            for ( int i = 0; i < cameraManagers.Length; i++ ) {
                normalizedWeights[i] = cameraManagers[i].weight;
            }
        }

        if ( normalizedWeights.Length != cameraManagers.Length ) {
            normalizedWeights = new float[cameraManagers.Length];

            for ( int i = 0; i < cameraManagers.Length; i++ ) {
                normalizedWeights[i] = cameraManagers[i].weight;
            }
        }


        // calculate weights
        FadeWeights();

        // normalizeWeights
        NormalizeWeights();

        float totalFOV = 0;
        var totalPos = Vector3.zero;
        var totalForward = Vector3.zero;
        var totalUp = Vector3.zero;


        for ( int i = 0; i < cameraManagers.Length; i++ ) {

            if ( cameraManagers[i].weight > 0 ) {
                cameraManagers[i].WhileInUse();

                totalPos += cameraManagers[i].transform.position * normalizedWeights[i];
                totalFOV += cameraManagers[i].FOV * normalizedWeights[i];
                totalForward += cameraManagers[i].transform.forward * normalizedWeights[i];
                totalUp += cameraManagers[i].transform.up * normalizedWeights[i];

            }

        }


        // ( everything above still kept up , so there's no jump when it's ours again )
        if ( leftAlone == Time.frameCount ) {
            return;
        }

        cameraTransform.position = totalPos;
        cameraTransform.rotation = Quaternion.LookRotation( totalForward , totalUp );

        camera.fieldOfView = totalFOV;


    }

    public void NormalizeWeights()
    {

        float totalWeight = 0;

        for ( int i = 0; i < cameraManagers.Length; i++ ) {
            totalWeight += cameraManagers[i].weight;
        }

        for ( int i = 0; i < cameraManagers.Length; i++ ) {
            normalizedWeights[i] = cameraManagers[i].weight / totalWeight;
        }

    }

    public void FadeWeights()
    {

        float fade = PerStep( priorityRequestSpeed );

        for ( int i = 0; i < cameraManagers.Length; i++ ) {
            if ( cameraManagers[i] != currentPriority ) {
                cameraManagers[i].weight = Mathf.Lerp( cameraManagers[i].weight , 0 , fade );
            } else {
                cameraManagers[i].weight = Mathf.Lerp( cameraManagers[i].weight , 1 , fade );
            }
        }


    }


    public void RequestPriority( BaseCameraManager cm , float fadetime )
    {
        if ( currentPriority != cm ) {
            currentPriority = cm;
            priorityRequestTime = Time.time;
            priorityRequestSpeed = fadetime;
        } else {
            Debug.LogWarning( "Already have priority" );
        }
    }


    public void RequestPriority( BaseCameraManager cm )
    {

        print( "Requesting priority for " + cm.name );

        if ( currentPriority != cm ) {
            print( "requestiong NOW" );
            currentPriority = cm;
            priorityRequestTime = Time.time;
            priorityRequestSpeed = priorityRequestSpeedDefault;
        } else {
//            Debug.LogWarning( "Already have priority" );
        }
    }


    public void ReleasePriority( BaseCameraManager cm , float fadeTime )
    {


        if ( currentPriority == cm ) {
            // dont actullay need fade time if we want default
            currentPriority = defaultPriority;
            priorityRequestTime = Time.time;
            priorityRequestSpeed = fadeTime;
        } else {
            Debug.LogWarning( "Already released priority" );
        }

    }

    public void ReleasePriority( BaseCameraManager cm )
    {

        if ( currentPriority == cm ) {
            currentPriority = defaultPriority;
            priorityRequestTime = Time.time;
            priorityRequestSpeed = priorityRequestSpeedDefault;
        } else {
            Debug.LogWarning( "Already released priority" );
        }


    }


    public void PhaseShift()
    {

        lerpManager.transform.position = God.wren.cameraWork.camTarget.position;
        lerpManager.transform.rotation = God.wren.cameraWork.camTarget.rotation;

    }

    public void SetBaseState()
    {

        print( "setting base state" );
        currentPriority = defaultPriority;
        priorityRequestTime = Time.time;
        priorityRequestSpeed = priorityRequestSpeedDefault;

        for ( int i = 0; i < cameraManagers.Length; i++ ) {
            cameraManagers[i].weight = 0;

            if ( cameraManagers[i] == defaultPriority ) {
                cameraManagers[i].weight = 100;
            }
        }
    }
}