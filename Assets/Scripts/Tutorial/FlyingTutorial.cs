using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Runtime.Remoting;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using WrenUtils;

#if UNITY_EDITOR
using UnityEditor;


#endif

public class FlyingTutorial : TutorialCoroutine
{
    public bool speedRun;

    public float timeBetweenStates = 1f;

    public float waitTimeInFirstShots  = .1f;
    public float waitTimeInFlightSpace = .1f;
    public float cameraLerpTime        = 1f;

    public float staminaCutoff = .5f;


    public float diveCutoff = .8f;
    public float diveMultiplier;


    public float minWaitTimeForXPress;

    public UnityAction OnTutorialStart;
    public UnityAction OnTutorialDiveFinished;
    public UnityAction OnFreeFlightStarted;


    public PhysicsParams upDownPhysics;
    public PhysicsParams swoopPhysics;
    public PhysicsParams leftRightPhysics;
    public PhysicsParams fullPhysics;


    //  public CinematicCameraHandler cinematicCamera;

    /*public CanvasGroup groupContainer;
    public CanvasGroup xToContinue;

    public TextMeshProUGUI controllerText;

    public RectTransform progressBar;

    public bool debug;
    public int debugCamIdx = 0;

    public Gradient fadeGradient;*/
    //public Renderer fade;

    public TutorialEnder ender;

    [Header( "Start" )]
    public GameObject activeInTutorial;

    public GameObject activeAfterTutorial;
    public GameObject cloudParticles;


    [Header( "Cameras" )]
    public CinematicCamera cameraInsideCloseup;

    public CinematicCamera cameraCloseBack;
    public CinematicCamera cameraFarBack;


    [Header( "Tooltip Cards" )]
    public CanvasGroup groupCard;

    public CanvasGroup     groupXToContinue;
    public TextMeshProUGUI cardTitle;
    public TextMeshProUGUI cardText;
    public GameObject      cardFlyOnGround;

    [Header( "Ending" )]
    public CanvasGroup groupEnd;
    //float _lastSequenceTime;


    public WeatherManager weatherManager;
    public Material       featherStartMaterial;
    public Material       featherMainMaterial;


    public GameObject hitTarget;
    public float      hitTargetRadius                    = 20;
    public float      moveTowardsTargetForwardMultiplier = 100;


    public float amountProgressPerHit = .3f;


    private static FlyingTutorial _instance;

    public static FlyingTutorial Instance
    {
        get
        {
            if ( !_instance ) {
                _instance = FindObjectOfType<FlyingTutorial>();
            }

            return _instance;
        }
    }


    public PostParameters preSplosionPostParameters;
    public PostParameters postSplosionPostParameters;


    private void Update()
    {

        God.interfaceTutorial.fade.transform.position = God.camera.transform.position;
        CheckCheats();

    }


    public override bool ConditionsForCompleted()
    {
        return God.wrenCanDo.hasLearnedFlight;
    }


    /**
          _____ _   _ _____
         |_   _| | | | ____|
           | | | |_| |  _|
           | | |  _  | |___
           |_| |_|_|_|_____| _   _   _    _
            / \  / ___|_   _| | | | / \  | |
           / _ \| |     | | | | | |/ _ \ | |
          / ___ \ |___  | | | |_| / ___ \| |___
         /_/__ \_\____|_|_|_ \___/_/__ \_\_____|__ _____
         / ___|| ____/ _ \| | | | ____| \ | |/ ___| ____|
         \___ \|  _|| | | | | | |  _| |  \| | |   |  _|
          ___) | |__| |_| | |_| | |___| |\  | |___| |___
         |____/|_____\__\_\\___/|_____|_| \_|\____|_____|

*/

    // STATE MACHINE FOR TUTORIAL
    public override IEnumerator TutorialSequence()
    {

        // auto takeoff
        if ( God.wren ) {
            God.wren.state.TakeOff();
            God.wren.shards.SetToBodyShards();
        }


        if ( !wentBack ) yield return BeginningWait();

        DoTutorialSequenceSetup();

        print( "TUTORIAL SEQUENCE START" );


        //        cinematicCamera.tutorialCameraIdx = (float)Camera.Closeup;

        OnFirstShot();


        print( "AFterFirstShot" );


        // the wiggling : once , saved , so after it the flying starts at the swoop ( diving , coming back up ) . Game State Presets too
        // ( gone back to it : it again )
        if ( Section( 0 ) && ( wentBack || PlayerPrefs.GetInt( WiggleDoneKey , 0 ) == 0 ) ) {
            yield return WigglingSection();
            PlayerPrefs.SetInt( WiggleDoneKey , 1 );
        } else {
            SkipWiggling();
        }


        // OnRotateToFrontStart();
        //cinematicCamera.tutorialCameraIdx = (float)Camera.Front;
        // yield return WaitWithCheat(waitTimeInFirstShots);
        //yield return LerpCamera((float)Camera.Front, (float)Camera.Play, 5);
        // OnRotateToFrontEnd();

        // yield return FadeBG(1, 0);

        //God.wren.shards.SpendAllShards();

        // yield return WaitWithCheat(waitTimeInFlightSpace);


        God.interfaceTutorial.SetBGFade( 0 );

        God.wren.physics.rb.isKinematic = false;
        God.wren.physics.rb.velocity = Vector3.zero;
        God.wren.physics.rb.angularVelocity = Vector3.zero;
        God.wren.physics.rb.rotation = Quaternion.identity;
        God.wren.transform.rotation = Quaternion.identity;
        God.wren.canMove = true;


        God.wren.interfaceUtils.showStaminaRing = true;


        God.interfaceTutorial.TutorialSectionComplete();


        God.interfaceTutorial.SetBGFade( 0 );
        God.wren.parameters.LoadPhysics( upDownPhysics );


        God.wren.bird.featherMaterial = featherMainMaterial;

        yield return God.interfaceTutorial.WaitWithCheat( 1 );
/*

        yield return FlapSequence();
        God.interfaceTutorial.TutorialSectionComplete();
        yield return StopSequence();
        God.interfaceTutorial.TutorialSectionComplete();

        */


        God.wren.bird.featherMaterial = featherMainMaterial;

        if ( Section( 1 ) ) {
            God.wren.parameters.LoadPhysics( swoopPhysics );

            yield return SwoopSequence();

            God.interfaceTutorial.TutorialSectionComplete();

            yield return StopSequence();
        }

        // up down feels bad
        //  God.wren.parameters.LoadPhysics("wrenTutorialSequence_UpDown");

        if ( Section( 2 ) ) {
            God.wren.parameters.LoadPhysics( swoopPhysics );
            yield return God.interfaceTutorial.WaitWithCheat( 3 );
            yield return FlapQuickSequence();
            yield return UpDownSequence();

            God.interfaceTutorial.TutorialSectionComplete();

            yield return StopSequence();
        }


        if ( Section( 3 ) ) {
            yield return God.interfaceTutorial.WaitWithCheat( 3 );
            God.wren.parameters.LoadPhysics( leftRightPhysics );
            yield return FlapQuickSequence();
            yield return LeftRightSequence();


            God.interfaceTutorial.TutorialSectionComplete();
        }


        God.interfaceTutorial.SetBGFade( 0 );

        if ( Section( 4 ) ) {
            yield return God.interfaceTutorial.WaitWithCheat( 3 );

            God.wren.parameters.LoadPhysics( fullPhysics );
            God.wren.interfaceUtils.showForces = true;

            yield return FreeFlightSection();


            // Start free flight
            God.interfaceTutorial.TutorialSectionComplete();
        }

        Section( 5 );
        God.wren.parameters.LoadPhysics( fullPhysics );
        God.wren.interfaceUtils.showForces = true;

        OnDiveInstructions();
        yield return God.interfaceTutorial.WaitWithCheat( 3 );

        God.interfaceTutorial.SetBGFade( 0 );

        // DIVe
        yield return DiveSequence();

        God.interfaceTutorial.ShowProgress( 0 );
        God.interfaceTutorial.FadeFullGroupCoroutine( 1 , 0 );

        // ( on the post controller , like its own WormHole : completing stops this one )
        God.postController.StartCoroutine( WormHoleToIsland() );


    }


    [Header( "Dive : down to the island" )]
    [Tooltip( "How long switching the island on can take each frame ( ms ) , behind the wormhole" )]
    public float switchOnMsPerFrame = 6;
    [Tooltip( "Then the wormhole stays till this many frames in a row are quick..." )]
    public int   settleStableFrames = 5;
    [Tooltip( "...quick : under this many ms..." )]
    public float settleFrameMs = 34;
    [Tooltip( "...but never longer than this ( seconds ) . The bird's held still for it" )]
    public float settleMaxTime = 1.5f;

    /*
        The end of the dive : wormhole in , the whole island switched on ( Post Objects ) , down onto it , wormhole out .
        It used to all happen in one frame , at the peak , and then come straight out into the island's first ( slow )
        frames . Now a bit at a time , and only out once it's running smoothly , like SceneController's arriving
    */
    IEnumerator WormHoleToIsland()
    {
        var post = God.postController;

        yield return post.WormHoleIn( post.defaultWormholeSpeed.x );

        PerfCapture.Mark(); // ( recording with F7 : a mark at the peak , and another coming out )

        // ---- the island on , a bit each frame
        float switching = 0 , arriving = 0; // the slowest frame of each
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var waiting = new List<GameObject>();

        foreach (var go in postObjects) {
            if ( go == null || go.activeSelf ) continue;
            HoldBack( go.transform , 3 , waiting );
            waiting.Insert( 0 , go );

            foreach (var part in waiting) {
                if ( part == null ) continue;
                part.SetActive( true );

                if ( watch.Elapsed.TotalMilliseconds > switchOnMsPerFrame ) {
                    yield return null;
                    switching = Mathf.Max( switching , Time.unscaledDeltaTime * 1000 );
                    watch.Restart();
                }
            }

            waiting.Clear();
        }

        yield return null;
        switching = Mathf.Max( switching , Time.unscaledDeltaTime * 1000 );

        // the island went away while we were at it ( a load from the menu ) : that has the wormhole now
        if ( this == null ) {
            if ( God.sceneController == null || !God.sceneController.inLoadingTransition ) {
                yield return post.WormHoleOut( post.defaultWormholeSpeed.y );
            }

            yield break;
        }

        // ---- down onto it
        OnComplete();

        // held still till you can see ( frozen , not kinematic : see PauseAndLookAt )
        var wren = God.wren;
        var rb = wren.physics.rb;
        bool couldMove = wren.canMove;
        var constraints = rb.constraints;
        var velocity = rb.velocity;
        wren.canMove = false;
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.constraints = RigidbodyConstraints.FreezeAll;

        float start = Time.unscaledTime;
        int quick = 0;

        while (quick < settleStableFrames && Time.unscaledTime - start < settleMaxTime) {
            yield return null;
            float ms = Time.unscaledDeltaTime * 1000;
            arriving = Mathf.Max( arriving , ms );
            quick = ms < settleFrameMs ? quick + 1 : 0;
        }

        if ( wren != null && rb != null ) {
            rb.constraints = constraints;
            rb.velocity = velocity;
            wren.canMove = couldMove; // ( the menu up : it keeps it frozen itself )
        }

        PerfCapture.Mark();
        Debug.Log( $"[Dive] slowest frame ( ms ) : switching the island on {switching:0} , arriving {arriving:0} " +
                   $"( {Time.unscaledTime - start:0.0} s till it was smooth )" );

        yield return post.WormHoleOut( post.defaultWormholeSpeed.y );
    }

    // everything on under t ( t itself is off , so nothing notices ) switched off , to go back on one at a time :
    // each before what's under it , the order they'd go on in anyway
    static void HoldBack( Transform t , int levels , List<GameObject> held )
    {
        foreach (Transform child in t) {
            if ( !child.gameObject.activeSelf ) continue;

            child.gameObject.SetActive( false );
            held.Add( child.gameObject );
            if ( levels > 1 ) HoldBack( child , levels - 1 , held );
        }
    }


    public const string WiggleDoneKey = "_TutorialWiggleDone";

    // the start : wiggling , the bird shown , zoomed out , exploded into its skeleton
    IEnumerator WigglingSection()
    {
        yield return God.interfaceTutorial.WaitWithCheat( 3 );


        God.interfaceTutorial.FadeFullGroupCoroutine( 0 , 1 );


        print( "AFTER FADE FULL GROUP" );


        yield return God.interfaceTutorial.WaitWithCheat( 1 );


        print( "WAITING" );

        God.interfaceTutorial.ShowPoetryText( "it feels strange to be something new" );

        God.interfaceTutorial.SetControllerHint(
            InterfaceTutorial.ControllerHint.Wiggle ,
            "WIGGLE"
        );

        yield return WiggleSequence(); //WaitForXToContinue();


        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.None );
        print( "AFTER X TO CONTINUE" );
        God.postController.WormHole( OnBirdBackShown );


        yield return God.interfaceTutorial.WaitWithCheat( 3 );

        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Wiggle );
        God.interfaceTutorial.poetryText.text = "your feathers light as air";

        yield return WiggleSequence2( 1 ); //WaitForXToContinue();

        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.None );
        God.interfaceTutorial.TutorialSectionComplete();


        OnBirdZoomOutStart();
        yield return God.interfaceTutorial.LerpCamera( cameraCloseBack , cameraFarBack , 10 );
        OnBirdZoomOutEnd();

        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Wiggle );
        God.interfaceTutorial.poetryText.text = "wiggle your crystalline wings small bird";

        // yield return WaitWithCheat(waitTimeInFirstShots);
        yield return WiggleSequence2( 2 );

        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.None );
        God.interfaceTutorial.TutorialSectionComplete();

        God.postController.WormHole( DoWrenSplosition , PostSplosion );
        //DoWrenSplosition();


        yield return God.interfaceTutorial.WaitWithCheat( 3 );
        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Wiggle );
        God.interfaceTutorial.poetryText.text = "even at your core, you are still a bird now";


        yield return WiggleSequence2( 2 );
        God.interfaceTutorial.TutorialSectionComplete();
        God.interfaceTutorial.HidePoetryText();
        God.cameraManager.cinematicManager.ReleasePriority( .1f );
    }

    // done before : where the wiggling leaves it ( exploded , no crystals , the after post ) , straight on to the flying
    void SkipWiggling()
    {
        God.wren.shards.SpendAllShards();
        God.wren.bird.drawSkeleton = true;
        PostSplosion();
        God.interfaceTutorial.HidePoetryText();
        God.cameraManager.cinematicManager.ReleasePriority( .1f );
    }


    /**
____            _   _               _   _      _
/ ___|  ___  ___| |_(_) ___  _ __   | | | | ___| |_ __   ___ _ __ ___
\___ \ / _ \/ __| __| |/ _ \| '_ \  | |_| |/ _ \ | '_ \ / _ \ '__/ __|
___) |  __/ (__| |_| | (_) | | | | |  _  |  __/ | |_) |  __/ |  \__ \
|____/ \___|\___|\__|_|\___/|_| |_| |_| |_|\___|_| .__/ \___|_|  |___/
                                                  |_|
*/
    public IEnumerator BeginningWait()
    {
        yield return null;
        while (God.wren == null)
            yield return null;

        while (God.wren.physics.onGround) // wait for takeoff ro we should just set this ourselves?
            yield return null;


    }


    public void DoTutorialSequenceSetup()
    {


        God.cameraManager.cinematicManager.SetCamera( cameraInsideCloseup.info , 1 );

        //stateManager.SetCinematicFlightTutorialState();

        God.postController.FadeIn();

        God.interfaceTutorial.ShowContinue( false );
        God.interfaceTutorial.ShowText();

        God.interfaceTutorial.ShowProgress( 0 );
        God.interfaceTutorial.SetBGFade( 0 );

        //God.interfaceTutorial.groupSticks.SetActive(true);
        //God.interfaceTutorial.controllerText.text = "test";


        God.wren.bird.featherMaterial = featherStartMaterial;
        God.wren.bird.ResetFeatherValues();

        God.wren.bird.drawSkeleton = false;
        God.wren.canMove = false;
        God.wren.physics.rb.isKinematic = true;
        God.wren.interfaceUtils.showStaminaRing = false;
        God.wren.interfaceUtils.showForces = false;


        God.postController.SetPostParameters( preSplosionPostParameters );


        OnBirdAllSetUp();


    }


    private Vector3 tv1;


    /**
_   _          ___         ____                        ____
| | | |_ __    / _ \ _ __  |  _ \  _____      ___ __   / ___|  ___  __ _ _   _  ___ _ __   ___ ___
| | | | '_ \  | | | | '__| | | | |/ _ \ \ /\ / / '_ \  \___ \ / _ \/ _` | | | |/ _ \ '_ \ / __/ _ \
| |_| | |_) | | |_| | |    | |_| | (_) \ V  V /| | | |  ___) |  __/ (_| | |_| |  __/ | | | (_|  __/
\___/| .__/   \___/|_|    |____/ \___/ \_/\_/ |_| |_| |____/ \___|\__, |\__,_|\___|_| |_|\___\___|
       |_|                                                             |_|
*/
    public bool placeUpOrDown;

    private IEnumerator UpDownSequence()
    {
        float t = 0;


        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Forward );
        God.interfaceTutorial.FadeFullGroupCoroutine( 0 , 1 );


        PlaceHitTarget();
        // ActivatePointer();
        //  hitTarget.SetActive(true);

        while (t < 1) {


            // hitTarget.transform.LookAt(hitTarget.transform.position + Vector3.forward);


            tv1 = God.wren.transform.position - targetManager.currentTarget.transform.position;

            // turn wren towards target in xz plane
            float upOrDown = Vector3.Dot( God.wren.transform.up , tv1 );
            float leftOrRight = Vector3.Dot( God.wren.transform.right , Vector3.forward );


            God.wren.physics.AddForce( God.wren.transform.right * leftOrRight * moveTowardsTargetForwardMultiplier ,
                God.wren.transform.position + God.wren.transform.forward );


            if ( upOrDown > 0 ) {
                God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Forward , "" );
            } else {
                God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Back , "" );
            }


            if ( tv1.magnitude < hitTargetRadius ) {
                t += amountProgressPerHit;


                // only place new if not finished
                if ( t < 1 ) {

                    // place next target
                    OnTargetHit();

                    // canHit = true;

                    if ( upOrDown > 0 ) {
                        PlaceHitTarget();
                    } else {
                        PlaceHitTarget();
                    }

                } else {
                    DeactivatePointer();
                    targetManager.EraseAllTargets();
                }

            } else {

                if ( Vector3.Dot( God.wren.transform.forward , tv1 ) > 0 ) {

                    if ( upOrDown > 0 ) {
                        DeactivatePointer();
                        PlaceHitTarget();
                    } else {

                        DeactivatePointer();
                        PlaceHitTarget();
                    }
                }

                // fade it out if we want to make it be constant 
                //t = Mathf.Clamp01(t - Time.unscaledDeltaTime * 1.25f);
            }

            //  God.interfaceTutorial.ShowProgress( t );
            // Set back to normal;

            if ( InterfaceTutorial.SkipPressed() ) {
                break;
            }

            yield return null;


        }


        DeactivatePointer();
        targetManager.EraseAllTargets();
        God.interfaceTutorial.FadeFullGroupCoroutine( 1 , 0 );

        //hitTarget.SetActive(false);
        // after wee have completed
        // God.wren.physics.lockX = false;
    }


    /**
______        _____   ___  ____    ____  _____ ___  _   _ _____ _   _  ____ _____
/ ___\ \      / / _ \ / _ \|  _ \  / ___|| ____/ _ \| | | | ____| \ | |/ ___| ____|
\___ \\ \ /\ / / | | | | | | |_) | \___ \|  _|| | | | | | |  _| |  \| | |   |  _|
___) |\ V  V /| |_| | |_| |  __/   ___) | |__| |_| | |_| | |___| |\  | |___| |___
|____/  \_/\_/  \___/ \___/|_|     |____/|_____\__\_\\___/|_____|_| \_|\____|_____|

*/
    /// top
    public bool divingOrNot;

    public float hitTime;

    public bool canPlace;

    public float maxHeightAboveBelow = 4f;

    private IEnumerator SwoopSequence()
    {
        float t = 0;

        //PlaceSwoopTarget(-1);
        canPlace = true;
        divingOrNot = true;

        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Swoop , "" );
        God.interfaceTutorial.FadeFullGroupCoroutine( 0 , 1 ); //StartCoroutine(FadeGroup(groupContainer, 0, 1));

        // ActivatePointer();

        divingOrNot = true;

        float heightDiff = 10; //God.wren.transform.position.y - targetManager.currentTarget.transform.position.y;
        float oHeightDiff = 10; //heightDiff;


        while (t < 1) {


            //  hitTarget.transform.LookAt(hitTarget.transform.position + Vector3.up);

            // turn wren towards target in xz plane
            // float upOrDown = Vector3.Dot(God.wren.transform.up, tv1);
            float leftOrRight = Vector3.Dot( God.wren.transform.right , Vector3.forward );


            God.wren.physics.AddForce( God.wren.transform.right * leftOrRight * moveTowardsTargetForwardMultiplier ,
                God.wren.transform.position + God.wren.transform.forward );


            // cant connect if not placed!
            if ( !canPlace ) {


                tv1 = God.wren.transform.position - targetManager.currentTarget.transform.position;
                oHeightDiff = heightDiff;
                heightDiff = God.wren.transform.position.y - targetManager.currentTarget.transform.position.y;

                if ( heightDiff > 0 ) {
                    God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Swoop , "" );
                } else {
                    God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Back , "" );
                }

                // make sure we arent *too* high up or *too* low

                float fHeight = targetManager.currentTarget.transform.position.y;

                if ( fHeight > God.wren.transform.position.y + maxHeightAboveBelow ) {
                    fHeight = Mathf.Lerp( fHeight , God.wren.transform.position.y + maxHeightAboveBelow , .1f );
                } else if ( fHeight < God.wren.transform.position.y - maxHeightAboveBelow ) {
                    fHeight = Mathf.Lerp( fHeight , God.wren.transform.position.y - maxHeightAboveBelow , .1f );
                }


                // if (divingOrNot)
                // {
                targetManager.currentTarget.transform.position = new Vector3(
                    God.wren.transform.position.x ,
                    fHeight ,
                    God.wren.transform.position.z
                );


                targetManager.currentTarget.transform.position +=
                    Vector3.Scale( God.wren.transform.forward , new Vector3( 1 , 0 , 1 ) ).normalized * 1.2f *
                    Mathf.Abs( targetManager.currentTarget.transform.position.y - God.wren.transform.position.y );

                //}


                if ( heightDiff < 0 && oHeightDiff > 0 ) {
                    OnTargetHit();
                    t += amountProgressPerHit;
                    canPlace = true;
                    divingOrNot = false;

                } else if ( heightDiff > 0 && oHeightDiff < 0 ) {
                    OnTargetHit();
                    t += amountProgressPerHit;
                    canPlace = true;
                    divingOrNot = true;
                }

            }


            if ( canPlace ) {
                if ( Vector3.Dot( God.wren.transform.forward , Vector3.up ) > .4f && !divingOrNot ) {

                    PlaceSwoopTarget( 1 );
                    canPlace = false;
                }

                if ( Vector3.Dot( God.wren.transform.forward , Vector3.up ) < -.4f && divingOrNot ) {
                    PlaceSwoopTarget( -1 );
                    canPlace = false;
                }

            }

            //  God.interfaceTutorial.ShowProgress( t );
            // Set back to normal;


            if ( InterfaceTutorial.SkipPressed() ) {
                break;
            }


            yield return null;


        }


        DeactivatePointer();
        targetManager.EraseAllTargets();
        God.interfaceTutorial.FadeFullGroupCoroutine( 1 , 0 );


        // after wee have completed
        // God.wren.physics.lockX = false;
    }


    /**
_     _____ _____ _____    ___  ____    ____  ___ ____ _   _ _____   ____  _____ ___  _   _ _____ _   _  ____ _____
| |   | ____|  ___|_   _|  / _ \|  _ \  |  _ \|_ _/ ___| | | |_   _| / ___|| ____/ _ \| | | | ____| \ | |/ ___| ____|
| |   |  _| | |_    | |   | | | | |_) | | |_) || | |  _| |_| | | |   \___ \|  _|| | | | | | |  _| |  \| | |   |  _|
| |___| |___|  _|   | |   | |_| |  _ <  |  _ < | | |_| |  _  | | |    ___) | |__| |_| | |_| | |___| |\  | |___| |___
|_____|_____|_|     |_|    \___/|_| \_\ |_| \_\___\____|_| |_| |_|   |____/|_____\__\_\\___/|_____|_| \_|\____|_____|

*/
    public bool placeLeftOrRight;

    private IEnumerator LeftRightSequence()
    {
        float t = 0;


        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Forward , "" );
        God.interfaceTutorial.FadeFullGroupCoroutine( 0 , 1 );


        PlaceLRHitTarget();


        while (t < 1) {


            tv1 = God.wren.transform.position - targetManager.currentTarget.transform.position;

            targetManager.currentTarget.transform.position = new Vector3(
                targetManager.currentTarget.transform.position.x , God.wren.transform.position.y ,
                targetManager.currentTarget.transform.position.z );

            // turn wren towards target in xz plane
            float upOrDown = Vector3.Dot( God.wren.transform.up , tv1 );
            float leftOrRight = Vector3.Dot( God.wren.transform.right , tv1 );

            if ( leftOrRight > 0 ) {
                God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Left , "" );
            } else {
                God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Right , "" );
            }


            if ( tv1.magnitude < hitTargetRadius ) {
                t += amountProgressPerHit;

                if ( t < 1 ) {
                    OnTargetHit();
                    PlaceLRHitTarget();

                }


            } else {


                // maybe need some new way here?
                if ( Vector3.Dot( God.wren.transform.forward , tv1.normalized ) > .4f ) {

                    print( "PLACING" );
                    DeactivatePointer();
                    PlaceLRHitTarget();
                }


            }

            //  God.interfaceTutorial.ShowProgress( t );


            if ( InterfaceTutorial.SkipPressed() ) {
                break;
            }

            yield return null;


        }

        DeactivatePointer();
        targetManager.EraseAllTargets();

        God.interfaceTutorial.FadeFullGroupCoroutine( 1 , 0 );


        //  hitTarget.SetActive(false);

    }

    // set back to normal params


    /**
          _____ ____  _____ _____   _____ _     ___ ____ _   _ _____   ____  _____ ____ _____ ___ ___  _   _
         |  ___|  _ \| ____| ____| |  ___| |   |_ _/ ___| | | |_   _| / ___|| ____/ ___|_   _|_ _/ _ \| \ | |
         | |_  | |_) |  _| |  _|   | |_  | |    | | |  _| |_| | | |   \___ \|  _|| |     | |  | | | | |  \| |
         |  _| |  _ <| |___| |___  |  _| | |___ | | |_| |  _  | | |    ___) | |__| |___  | |  | | |_| | |\  |
         |_|   |_| \_\_____|_____| |_|   |_____|___\____|_| |_| |_|   |____/|_____\____| |_| |___\___/|_| \_|

*/
    public float maxDistanceFreeflightFromTarget = 50;


    private IEnumerator FreeFlightSection()
    {
        float t = 0;


        God.wren.physics.showDebugForces = true;


        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Gentle , "" );
        God.interfaceTutorial.FadeFullGroupCoroutine( 0 , 1 );

        PlaceFreeFlightTarget();
        // ActivatePointer();

        while (t < 1) {


            tv1 = God.wren.transform.position - targetManager.currentTarget.transform.position;

            if ( tv1.magnitude > maxDistanceFreeflightFromTarget ) {
                targetManager.currentTarget.transform.position =
                    God.wren.transform.position - tv1.normalized * maxDistanceFreeflightFromTarget;
            }

            if ( tv1.magnitude < hitTargetRadius ) {

                print( "htittt" );
                t += amountProgressPerHit;

                OnTargetHit();
                PlaceFreeFlightTarget();

            } else {

                if ( Vector3.Dot( God.wren.transform.forward , tv1 ) > .4f ) {
                    DeactivatePointer();
                    PlaceFreeFlightTarget();
                }


                // TODO do we need helpers here?
                //if (Vector3.Dot(God.wren.transform.forward, tv1) > .4f) { PlaceLRHitTarget(); }
            }

            //   God.interfaceTutorial.ShowProgress( t );


            if ( InterfaceTutorial.SkipPressed() ) {
                break;
            }

            yield return null;


        }


        DeactivatePointer();
        targetManager.EraseAllTargets();

        God.interfaceTutorial.FadeFullGroupCoroutine( 1 , 0 );


    }

    // set back to normal params


    /**
          _____ _        _    ____    ____  _____ ___  _   _ _____ _   _  ____ _____
         |  ___| |      / \  |  _ \  / ___|| ____/ _ \| | | | ____| \ | |/ ___| ____|
         | |_  | |     / _ \ | |_) | \___ \|  _|| | | | | | |  _| |  \| | |   |  _|
         |  _| | |___ / ___ \|  __/   ___) | |__| |_| | |_| | |___| |\  | |___| |___
         |_|   |_____/_/   \_\_|     |____/|_____\__\_\\___/|_____|_| \_|\____|_____|

*/

    // Only tells you to stop once you are out of stamina 
    public bool staminaLowHit;

    public float addPerLowStamHit = .2f;

    private IEnumerator FlapSequence()
    {


        float t = 0;
        God.interfaceTutorial.groupContainer.alpha = 1;
        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Flap , "" );


        bool flapStart = false;

        while (t < 1) {

            //            print(flapStart);


            if ( God.wren.stats.stamina < staminaCutoff ) {
                if ( staminaLowHit == false ) {
                    t += addPerLowStamHit;
                    staminaLowHit = true;
                    God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Release , "" );
                }
            }

            if ( God.wren.stats.stamina > .95f ) {

                if ( staminaLowHit == true ) {

                    God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Flap , "" );
                }

                staminaLowHit = false;
            }


            // print(flapStart);

            if ( God.input.l2 > .5f && God.input.r2 > .5f ) {
                if ( flapStart == false ) {
                    // God.interfaceTutorial.FadeFullGroupCoroutine( 1 , 0 );
                    flapStart = true;
                }
            } else {

                if ( flapStart ) {
                    // t += .1f;
                    // DO GOOD FLAP FEEDBACK here

                    //God.interfaceTutorial.FadeFullGroupCoroutine( 0 , 1 );
                    flapStart = false;
                }
            }


            // God.interfaceTutorial.ShowProgress( t );

            if ( InterfaceTutorial.SkipPressed() ) {
                break;
            }

            yield return null;


        }


        DeactivatePointer();
        targetManager.EraseAllTargets();
        God.interfaceTutorial.FadeFullGroupCoroutine( 1 , 0 );

    }


    /*
     * WIGGGLE
     *
     *
     */

    private IEnumerator WiggleSequence()
    {

        float t = 0;


        God.interfaceTutorial.groupContainer.alpha = 1;

        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.LeftStick , "" );


        //  God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.LeftStick );
        while (t < 1) {
            if ( God.input.left.magnitude > .1f ) {
                t += .01f;
            }

            God.interfaceTutorial.ShowProgress( t );

            if ( InterfaceTutorial.SkipPressed() ) {
                break;
            }

            yield return null;
        }

        God.interfaceTutorial.SmallSectionComplete();

        t = 0;

        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.RightStick , "" );

        while (t < 1) {
            if ( God.input.right.magnitude > .1f ) {
                t += .01f;
            }

            God.interfaceTutorial.ShowProgress( t );

            if ( InterfaceTutorial.SkipPressed() ) {
                break;
            }

            yield return null;
        }

        God.interfaceTutorial.SmallSectionComplete();

        t = 0;
        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.L2 , "" );

        while (t < 1) {

            if ( Mathf.Abs( God.input.l2Vel ) > .001f ) {
                t += .03f;
            }

            if ( God.input.l2 > .5f ) {
                t += .002f;
            }

            God.interfaceTutorial.ShowProgress( t );

            if ( InterfaceTutorial.SkipPressed() ) {
                break;
            }

            yield return null;
        }

        God.interfaceTutorial.SmallSectionComplete();

        t = 0;
        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.R2 , "" );

        while (t < 1) {

            if ( Mathf.Abs( God.input.r2Vel ) > .001f ) {
                t += .03f;
            }

            if ( God.input.r2 > .5f ) {
                t += .002f;
            }

            God.interfaceTutorial.ShowProgress( t );

            if ( InterfaceTutorial.SkipPressed() ) {
                break;
            }

            yield return null;
        }

        print( "setting to none" );
        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.None );
        print( "hasSetNone" );

        God.interfaceTutorial.SmallSectionComplete();


    }


    private IEnumerator WiggleSequence2( float speed )
    {

        float t = 0;

        God.interfaceTutorial.groupContainer.alpha = 1;
        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Wiggle , "" );


        //  God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.LeftStick );
        while (t < 1) {
            if ( God.input.left.magnitude > .1f || God.input.right.magnitude > .1f ||
                 Mathf.Abs( God.input.l2Vel ) > .001f || God.input.l2 > .5f || Mathf.Abs( God.input.r2Vel ) > .001f ||
                 God.input.r2 > .5f ) {
                t += .002f * speed;
            }

            God.interfaceTutorial.ShowProgress( t );

            if ( InterfaceTutorial.SkipPressed() ) {
                break;
            }

            yield return null;
        }


    }


    private IEnumerator FlapQuickSequence()
    {


        float t = 0;

        print( "YOOOO" );
        God.interfaceTutorial.groupContainer.alpha = 1; //FadeFullGroupCoroutine( 0 , 1 );
        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Flap , "" );

        // bool flapStart = false;

        while (t < 1) {

            //            print(flapStart);


            if ( God.wren.stats.stamina < staminaCutoff ) {

                t += 2;
            }


            if ( InterfaceTutorial.SkipPressed() ) {
                break;
            }

            yield return null;


        }


        DeactivatePointer();
        targetManager.EraseAllTargets();
        God.interfaceTutorial.FadeFullGroupCoroutine( 1 , 0 );

    }


    /**
          ____ _____ ___  ____    ____  _____ ___  _   _ _____ _   _  ____ _____
         / ___|_   _/ _ \|  _ \  / ___|| ____/ _ \| | | | ____| \ | |/ ___| ____|
         \___ \ | || | | | |_) | \___ \|  _|| | | | | | |  _| |  \| | |   |  _|
          ___) || || |_| |  __/   ___) | |__| |_| | |_| | |___| |\  | |___| |___
         |____/ |_| \___/|_|     |____/|_____\__\_\\___/|_____|_| \_|\____|_____|

*/
    private IEnumerator StopSequence()
    {
        float t = 0;

        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Hold , "" );
        //StartCoroutine(FadeGroup(groupContainer, 0, 1));
        God.interfaceTutorial.FadeFullGroupCoroutine( 0 , 1 );

        while (t < 1) {
            if ( God.wren.physics.rb.velocity.magnitude < 2 ) {
                t += .01f;
            }

            God.interfaceTutorial.ShowProgress( t );

            if ( InterfaceTutorial.SkipPressed() ) {
                break;
            }

            yield return null;
        }

        God.interfaceTutorial.FadeFullGroupCoroutine( 1 , 0 );

        DeactivatePointer();
        targetManager.EraseAllTargets();
        God.interfaceTutorial.ShowProgress( 0 );
    }


    /**
      ____ _____     _______   ____  _____ ____ _____ ___ ___  _   _
     |  _ \_ _\ \   / / ____| / ___|| ____/ ___|_   _|_ _/ _ \| \ | |
     | | | | | \ \ / /|  _|   \___ \|  _|| |     | |  | | | | |  \| |
     | |_| | |  \ V / | |___   ___) | |__| |___  | |  | | |_| | |\  |
     |____/___|  \_/  |_____| |____/|_____\____| |_| |___\___/|_| \_|

*/
    private IEnumerator DiveSequence()
    {

        float t = 0;

        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.Dive );
        //StartCoroutine(FadeGroup(groupContainer, 0, 1));
        God.interfaceTutorial.FadeFullGroupCoroutine( 0 , 1 );

        while (t < 1) {

            float v = Mathf.Abs( Vector3.Dot( God.wren.physics.rb.velocity , Vector3.up ) );

            if ( v > diveCutoff ) {

                t += diveMultiplier * Mathf.Pow( v - diveCutoff , 2 );
            }

            God.interfaceTutorial.ShowProgress( t );

            if ( InterfaceTutorial.SkipPressed() ) {
                // skipped : down on the ground under us , like the dive would have ended
                God.wren.Crash( God.wren.transform.position );
                break;
            }

            yield return null;
        }


        God.interfaceTutorial.FadeFullGroupCoroutine( 1 , 0 );

        DeactivatePointer();
        targetManager.EraseAllTargets();
        God.interfaceTutorial.ShowProgress( 0 );


    }


    /**
_     _ _   _   _      _
| |   (_) | | | | | ___| |_ __   ___ _ __ ___
| |   | | | | |_| |/ _ \ | '_ \ / _ \ '__/ __|
| |___| | | |  _  |  __/ | |_) |  __/ |  \__ \
|_____|_|_| |_| |_|\___|_| .__/ \___|_|  |___/
                          |_|
*/
    private void OnBirdAllSetUp()
    {
        God.wren.canMove = false;
        God.audio.Play( God.sounds.smallSuccessSound , 1f , GameAudio.TutorialChirp );
    }


    /**
          ____  _        _    ____ _____   _____  _    ____   ____ _____ _____   _   _ _____ _     ____  _____ ____  ____
         |  _ \| |      / \  / ___| ____| |_   _|/ \  |  _ \ / ___| ____|_   _| | | | | ____| |   |  _ \| ____|  _ \/ ___|
         | |_) | |     / _ \| |   |  _|     | | / _ \ | |_) | |  _|  _|   | |   | |_| |  _| | |   | |_) |  _| | |_) \___ \
         |  __/| |___ / ___ \ |___| |___    | |/ ___ \|  _ <| |_| | |___  | |   |  _  | |___| |___|  __/| |___|  _ < ___) |
         |_|   |_____/_/   \_\____|_____|   |_/_/   \_\_| \_\\____|_____| |_|   |_| |_|_____|_____|_|   |_____|_| \_\____/

*/
    private void PlaceSwoopTarget( int upDown )
    {
        targetManager.SetTarget( God.wren.transform.position + Vector3.forward * 50 + Vector3.up * (float)upDown * 20 ,
            2 );
        ActivatePointer();
    }


    private void PlaceHitTarget()
    {

        float forwardOrBack = Vector3.Dot( God.wren.transform.forward , Vector3.forward ) > 0 ? 1 : -1;
        targetManager.SetTarget(
            God.wren.transform.position + Vector3.forward * 100 * forwardOrBack +
            Vector3.up * (placeUpOrDown ? 10 : -10) , 1 );
        placeUpOrDown = !placeUpOrDown;
        ActivatePointer();
    }


    private void PlaceLRHitTarget()
    {
        var flatWrenForward = Vector3.Scale( God.wren.transform.forward , new Vector3( 1 , 0 , 1 ) );
        var flatWrenRight = Vector3.Scale( God.wren.transform.right , new Vector3( 1 , 0 , 1 ) );

        float leftOrRight = Vector3.Dot( flatWrenForward , Vector3.right );

        if ( leftOrRight > 0 ) {
            targetManager.SetTarget( God.wren.transform.position + flatWrenForward * 100 + flatWrenRight * -20 , 0 );
        } else {
            targetManager.SetTarget( God.wren.transform.position + flatWrenForward * 100 + flatWrenRight * 20 , 0 );
        }


        placeLeftOrRight = !placeLeftOrRight;
        ActivatePointer();

    }


    private void PlaceFreeFlightTarget()
    {
        targetManager.SetTarget(
            God.wren.transform.position + 100 * Vector3.Scale( God.wren.transform.forward * 3 + Random.onUnitSphere ,
                new Vector3( 1f , .2f , 1f ) ) , 0 );
        ActivatePointer();
    }


    /**
_______     _______ _   _ _____ ____
| ____\ \   / / ____| \ | |_   _/ ___|
|  _|  \ \ / /|  _| |  \| | | | \___ \
| |___  \ V / | |___| |\  | | |  ___) |
|_____|  \_/  |_____|_| \_| |_| |____/

*/
    public void OnFirstShot()
    {
    }

    public void OnBirdBackShown()
    {
        God.interfaceTutorial.TutorialSectionComplete();
        //God.interfaceTutorial.groupSticks.SetActive(false);
        God.cameraManager.cinematicManager.SetCamera( cameraCloseBack.info , 1 );
    }

    public void OnBirdZoomOutStart()
    {
    }

    public void OnBirdZoomOutEnd()
    {
    }

    public void OnRotateToFrontStart()
    {
    }

    public void OnRotateToFrontEnd()
    {
    }

    public void OnPushLeftInstructions()
    {
    }

    public void OnPushRightInstructions()
    {
    }

    public void OnHoldInstructions()
    {
    }

    public void OnDiveInstructions()
    {
    }


    public void DoWrenSplosition()
    {

        God.wren.bird.Explode();
        God.wren.shards.SpendAllShards();
        God.wren.bird.drawSkeleton = true;
        God.audio.Play( God.sounds.texturalHitClips );

    }

    public void PostSplosion()
    {

        God.postController.SetPostParameters( postSplosionPostParameters );
    }


    public override void OnComplete()
    {
        base.OnComplete();
        God.wren.parameters.LoadPhysics( fullPhysics );
        God.interfaceTutorial.TutorialSectionComplete();
        stateManager.OnTutorialEnd( this );
    }


    /*



    CARDS FUNCTIONS



    */


    // Cards

    // public static bool 
    public void OnTutorialCardTriggered( CardType cardType , Transform target = null , bool pause = true )
    {
        TryShowCard( cardType , target: target , pause: pause );
    }

    public enum CardType
    {
        None ,

        RevealIsland ,
        FlyCloseToGround ,

        // activities
        ActivityRings ,
        ActivityWindTunnel ,
        ActivitySpeedGate ,
        ActivityButterflies ,
        ActivityBigBird ,

        // takeoff
        TakeOff ,

        // custom
        CycleThroughTriggers = 100 ,
        TutorialEnd          = 101
    }

    private Dictionary<CardType , bool> _cardShown = new();

    public void GetCardInfo( CardType type , out string title , out string text )
    {
        title = "";
        text = "";

        switch (type) {
            case CardType.RevealIsland:
                title = "Bird Island";
                text = "Welcome to Bird Island. Fly around freely and explore.";
                break;

            case CardType.FlyCloseToGround:
                title = "Ground";
                text = "Fly close to the ground to gain speed.";
                break;

            case CardType.ActivityRings:
                title = "Rings";
                text = "Rings give you a boost when you fly through them.";
                break;
            case CardType.ActivityWindTunnel:
                title = "Wind Tunnel";
                text = "Take a ride on a wind tunnel. Tuck your wings (L and R triggers) to go faster.";
                break;
            case CardType.ActivitySpeedGate:
                title = "Speed Gate";
                text = "Fly through a speed gate as fast as you can.";
                break;
            case CardType.ActivityButterflies:
                title = "Butterflies";
                text = "Collect butterflies to eat.";
                break;
            case CardType.ActivityBigBird:
                title = "Big Bird";
                text = "Follow the giant bird. Get close to hear its song.";
                break;
            case CardType.CycleThroughTriggers:
                title = "Activities";
                text = "Find activities around the map.";
                break;
            case CardType.TutorialEnd:
                title = "Gate";
                text = "Enter the mountain gate to finish the demo.";
                break;
            case CardType.TakeOff:
                title = "Take Off";
                text = "Press X to Take Off.";
                break;
        }
    }

    public void TryShowCard( CardType cardType , float delay = 0 , Transform target = null , bool pause = false )
    {
        if ( _cardShown == null ) {
            _cardShown = new Dictionary<CardType , bool>();
        }

        if ( _showingCard || (_cardShown.ContainsKey( cardType ) && _cardShown[cardType]) ) {
            return;
        }

        SetCardInfo( cardType );

        _cardShown[cardType] = true;

        if ( cardType == CardType.RevealIsland ) {
            StartCoroutine( ShowTutorialStartCardSequence() );
        } else {
            StartCoroutine( ShowCardSequence( delay , target , pause ) );
        }
    }

    private void SetCardInfo( CardType type )
    {
        GetCardInfo( type , out string title , out string text );
        cardTitle.text = title;
        cardText.text = text;
        cardFlyOnGround.SetActive( type == CardType.FlyCloseToGround );
    }

    private bool _showingCard = false;

    private IEnumerator ShowCardSequence( float delay = 0 , Transform target = null , bool pause = false )
    {
        const float TIMESCALE_LOW = 0.001f;

        _showingCard = true;

        bool wait = true;
        groupCard.alpha = 0;
        groupXToContinue.alpha = 0;

        groupCard.gameObject.SetActive( true );
        groupXToContinue.gameObject.SetActive( true );

        if ( target ) {
            God.wren.cameraWork.objectTargeted = target;
        }

        if ( delay > 0 ) {
            yield return God.interfaceTutorial.WaitWithCheat( delay );
        }

        God.interfaceTutorial.FadeFullGroupCoroutine( 0 , 1 );

        float t = 1;
        float prevTimescale = Time.timeScale;

        while (pause && t > 0) {
            t -= Time.unscaledDeltaTime * 1.2f;
            Time.timeScale = Mathf.Lerp( TIMESCALE_LOW , prevTimescale , t );

            yield return null;
        }

        groupXToContinue.alpha = 1;

        yield return God.interfaceTutorial.WaitWithCheat( 0.4f );

        bool lastX = God.input.x;
        wait = true;

        while (wait) {
            if ( !lastX && God.input.x ) {
                wait = false;
            }

            lastX = God.input.x;
            yield return null;
        }

        t = 0;

        while (pause && t < 1) {
            t += Time.unscaledDeltaTime * .5f;
            groupCard.alpha = 1 - t;
            Time.timeScale = Mathf.Lerp( TIMESCALE_LOW , prevTimescale , Mathf.Clamp01( t ) );

            yield return null;
        }

        if ( target ) {
            God.wren.cameraWork.objectTargeted = null;
        }

        Time.timeScale = 1;
        groupCard.alpha = 0;
        groupXToContinue.alpha = 0;

        _showingCard = false;
    }

    private IEnumerator ShowTutorialStartCardSequence()
    {
        _showingCard = true;

        groupCard.alpha = 0;
        groupXToContinue.alpha = 0;
        // cinematicCamera.mode = CinematicCameraHandler.Mode.Disabled;
        groupXToContinue.gameObject.SetActive( true );

        SetCardInfo( CardType.RevealIsland );

        groupCard.gameObject.SetActive( true );
        groupXToContinue.gameObject.SetActive( true );

        God.wren.physics.rb.isKinematic = true;

        God.interfaceTutorial.FadeFullGroupCoroutine( 0 , 1 );

        yield return God.interfaceTutorial.WaitWithCheat( 2.5f );

        groupXToContinue.alpha = 1;

        bool wait = true , lastX = God.input.x;

        while (wait) {
            if ( !lastX && God.input.x ) {
                wait = false;
            }

            lastX = God.input.x;
            yield return null;
        }

        SetCardInfo( CardType.CycleThroughTriggers );

        //   cinematicCamera.mode = CinematicCameraHandler.Mode.Activities;

        groupXToContinue.alpha = 0;
        yield return God.interfaceTutorial.WaitWithCheat( 2.5f );
        groupXToContinue.alpha = 1;

        wait = true;

        while (wait) {
            if ( !lastX && God.input.x ) {
                wait = false;
            }

            lastX = God.input.x;
            yield return null;
        }

        SetCardInfo( CardType.FlyCloseToGround );

        groupXToContinue.alpha = 0;
        yield return God.interfaceTutorial.WaitWithCheat( 2.5f );
        groupXToContinue.alpha = 1;

        wait = true;

        while (wait) {
            if ( !lastX && God.input.x ) {
                wait = false;
            }

            lastX = God.input.x;
            yield return null;
        }

        SetCardInfo( CardType.TutorialEnd );

        //   cinematicCamera.mode = CinematicCameraHandler.Mode.TutorialEnd;

        groupXToContinue.alpha = 0;
        yield return God.interfaceTutorial.WaitWithCheat( 1.5f );
        groupXToContinue.alpha = 1;

        wait = true;

        while (wait) {
            if ( !lastX && God.input.x ) {
                wait = false;
            }

            lastX = God.input.x;
            yield return null;
        }

        God.wren.physics.rb.isKinematic = false;

        //  cinematicCamera.mode = CinematicCameraHandler.Mode.Disabled;
        groupCard.alpha = 0;
        groupXToContinue.alpha = 0;

        _showingCard = false;
    }

    public void TryEndDemo( System.Action<bool> cb = null )
    {
        StartCoroutine( EndDemoSequence( cb ) );
    }

    private IEnumerator EndDemoSequence( System.Action<bool> cb = null )
    {
        groupEnd.alpha = 1;

        God.wren.physics.rb.isKinematic = true;

        bool wait = true;

        while (wait) {
            if ( God.input.squarePressed ) {
                wait = false;
            }

            if ( God.input.xPressed ) {
                wait = false;
                cb?.Invoke( true );
            }

            yield return null;
        }

        // cancel
        God.wren.physics.rb.isKinematic = false;
        groupEnd.alpha = 0;
        cb?.Invoke( false );
    }


    /*


    CHEATS


    */


    public void CheckCheats()
    {
        if ( Application.isEditor ) {

            // tab to autocomplete
            if ( tutSequence != null && Input.GetKeyDown( KeyCode.Tab ) ) {
                StopCoroutine( tutSequence );
                OnComplete();
                //God.wren.PhaseShift(ender.transform.position + Vector3.down * 180);
            }

            if ( Input.GetKeyDown( KeyCode.LeftAlt ) ) {
                // wind tunnel 1
                if ( Input.GetKeyDown( KeyCode.Alpha1 ) ) {
                    God.wren.PhaseShift( new Vector3( -5012 , 183 , -544 ) );
                }

                // wind tunnel 2
                if ( Input.GetKeyDown( KeyCode.Alpha2 ) ) {
                    God.wren.PhaseShift( new Vector3( -3859 , 287 , -1337 ) );
                }

                // portal
                if ( Input.GetKeyDown( KeyCode.Alpha3 ) ) {
                    God.wren.PhaseShift( new Vector3( -5150 , 507 , -659 ) );
                }
            }

            if ( Input.GetKeyDown( KeyCode.O ) ) {
                TryShowCard( CardType.ActivityRings );
            }

            if ( Input.GetKeyDown( KeyCode.P ) ) {
                _cardShown = new Dictionary<CardType , bool>();
            }
        }
    }
}