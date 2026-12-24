using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Unity.VisualScripting;
using UnityEngine.Events;
using UnityEngine.UI;
using WrenUtils;


public class TutorialCoroutine : MonoBehaviour
{
    public bool debug;
    public bool hasStarted;
    public bool hasFinished;

    public TargetManager targetManager;

    public Coroutine tutSequence;

    public int shardsPerTargetHit = 10;

    public Transform startPosition;

    public TutorialStateManager stateManager;

    public List<GameObject> onlyPreObjects = new();
    public List<GameObject> preObjects     = new();
    public List<GameObject> postObjects    = new();
    public List<GameObject> duringObjects  = new();

    public UnityEvent preEvent    = new();
    public UnityEvent duringEvent = new();
    public UnityEvent postEvent   = new(); // called on finsih and when loaded and finsihed
    public UnityEvent finishEvent = new(); // only called when actively finished

    public void CheckState()
    {

        if ( ConditionsForCompleted() ) {
            hasFinished = true;
            hasStarted = true;
            SetPostState();
        } else {
            hasFinished = false;
            hasStarted = false;
            SetPreState();
        }

    }

    public virtual bool ConditionsForCompleted()
    {
        return hasFinished;
    }


    public virtual void SetStartState()
    {

        foreach (var go in onlyPreObjects) go.SetActive( true );
        foreach (var go in preObjects) go.SetActive( true );

        foreach (var go in duringObjects) go.SetActive( true );

        foreach (var go in postObjects) go.SetActive( false );

        duringEvent.Invoke();

    }

    public virtual void SetPreState()
    {


        foreach (var go in onlyPreObjects) go.SetActive( true );
        foreach (var go in preObjects) go.SetActive( true );

        foreach (var go in duringObjects) go.SetActive( false );


        foreach (var go in postObjects) go.SetActive( false );

        preEvent.Invoke();

    }

    public virtual void SetPostState()
    {

        foreach (var go in onlyPreObjects) go.SetActive(false );
        foreach (var go in duringObjects) go.SetActive( false );

        foreach (var go in preObjects) go.SetActive( true );

        foreach (var go in postObjects) go.SetActive( true );

        postEvent.Invoke();


    }


    public virtual void OnComplete()
    {
        if ( tutSequence != null ) {
            StopCoroutine( tutSequence );
            tutSequence = null;
        }


        hasFinished = true;
        hasStarted = true;
        finishEvent.Invoke();
        SetPostState();


    }


    // the tutorial going now ( activities don't start till it's done ). Waiting To Begin : started, but not yet showing
    // anything ( an ability tutorial waiting for you to leave the ground ), so not in the way yet
    static TutorialCoroutine current;
    [System.NonSerialized] public bool waitingToBegin;

    public static bool AnyRunning => current != null && current.isActiveAndEnabled && current.tutSequence != null &&
                                     !current.hasFinished && !current.waitingToBegin;

    // going back : ctrl + shift + left arrow restarts the tutorial from the section before the one going now .
    // A TutorialSequence wraps its parts in if ( Section( n ) ) { ... } ; one that doesn't just starts over
    [System.NonSerialized] public int  section;      // the section going now
    [System.NonSerialized] public int  startSection; // restarted : the sections before this are skipped
    [System.NonSerialized] public bool wentBack;     // restarted by going back ( not the first time through )

    protected bool Section( int n )
    {
        if ( n < startSection ) return false;
        section = n;
        return true;
    }

    public static void CheckBack()
    {
        if ( AnyRunning && InterfaceTutorial.BackPressed() ) current.GoBack();
    }

    public virtual void GoBack()
    {
        if ( tutSequence != null ) StopCoroutine( tutSequence );

        // what the section left up
        if ( targetManager != null ) {
            DeactivatePointer();
            targetManager.EraseAllTargets();
        }
        God.interfaceTutorial.ShowProgress( 0 );

        startSection = Mathf.Max( 0 , section - 1 );
        section = 0;
        wentBack = true;
        tutSequence = StartCoroutine( TutorialSequence() );
    }

    public void JumpStartTutorial()
    {
        current = this;
        section = startSection = 0;
        wentBack = false;

        //print( "JumpSTarting" );
        God.wren.PhaseShift( startPosition );
        hasStarted = true;
        hasFinished = false;
        tutSequence = StartCoroutine( TutorialSequence() );

    }


    public void StartTutorial()
    {
        current = this;
        section = startSection = 0;
        wentBack = false;
        hasStarted = true;
        tutSequence = StartCoroutine( TutorialSequence() );
    }


    public virtual IEnumerator TutorialSequence()
    {
        yield return null;

        hasFinished = true;

    }


    public void ActivatePointer()
    {
        //hitTarget.SetActive(true);
        God.wren.interfaceUtils.interfacePointer.AddPointer( targetManager.currentTarget.transform , 0 ,
            new Vector4( 0 , 0 , 0 , 1 ) );
        God.wren.interfaceUtils.interfacePointer.TurnOnPointer( targetManager.currentTarget.transform );
    }


    public void DeactivatePointer()
    {

        print( "deactivate pointer" );

        if ( targetManager.currentTarget != null ) {
            God.wren.interfaceUtils.RemovePointer( targetManager.currentTarget.transform );
        }

        targetManager.EraseCurrentTarget();
        // hitTarget.SetActive(false);
    }


    public void OnTargetHit()
    {
        God.audio.PlayBasedOnWrenSpeed(
            God.sounds.texturalHitClips[Random.Range( 0 , God.sounds.texturalHitClips.Length )] );
        God.wren.shards.CollectShards( shardsPerTargetHit , Random.Range( 0 , 10f ) , God.wren.transform.position );

        print( "TARGET HIT" );
        God.particleSystems.Emit( God.particleSystems.smallSuccessParticleSystem ,
            God.wren.transform.position + God.wren.transform.forward * 5f , 100 );
        DeactivatePointer();
        targetManager.HitTarget( God.wren.physics.speed );
        //God.particleSystems.transform.position = God.wren.transform.position + God.wren.transform.forward * 5;
        //God.particleSystems.smallSuccessParticleSystem.Play();


    }
}