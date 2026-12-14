using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;

public class TakeOffTutorial : TutorialCoroutine
{
    public int numTimesTakenOff;
    public int numTimesTakenOffToComplete = 3;


    public bool oWrenOnGround;
    public bool wrenOnGround;


    public override IEnumerator TutorialSequence()
    {

        numTimesTakenOff = 0;


        yield return CheckForTakeOff();

        stateManager.OnTutorialEnd( this );

        OnComplete();


    }

    public override bool ConditionsForCompleted()
    {
        return God.wrenCanDo.hasLearnedTakeOff;
    }


    public override void OnComplete()
    {
        base.OnComplete();
       // God.interfaceTutorial.TutorialSectionComplete();
        stateManager.OnTutorialEnd( this );
    }


    public InterfaceTutorial.ControllerHint tmpHint;
    public string                           tmpHintText;

    private IEnumerator CheckForTakeOff()
    {


        God.interfaceTutorial.FadeFullGroupCoroutine( 0 , 1 ); //StartCoroutine(FadeGroup(groupContainer, 0, 1));

        /*
         * Only what the PLAYER does counts :
         *  - the TAKE OFF hint shows while you're on the ground AND in control. A cutscene or a
         *    portal putting the bird down (bird frozen) doesn't show it.
         *  - a take off only counts when you pressed for it (Wren.playerTakeOffCount), not when
         *    a cutscene / scene start / script calls TakeOff for you.
         */
        bool hintShowing = false;
        int  takeOffsSeen = God.wren.playerTakeOffCount;

        while (numTimesTakenOff < numTimesTakenOffToComplete) {

            oWrenOnGround = wrenOnGround;
            wrenOnGround = God.wren.physics.onGround;

            // inCutScene : set the moment a cut scene starts, before canMove goes false a frame later
            bool inControl = God.wren.canMove && !God.instance.inCutScene &&
                             !( God.sceneController != null && God.sceneController.inLoadingTransition );

            bool wantHint = wrenOnGround && inControl;

            if ( wantHint && !hintShowing ) {

                tmpHint = God.interfaceTutorial.currentHint;
                tmpHintText = God.interfaceTutorial.currentHintText;

                God.interfaceTutorial.FadeInIfOff();
                God.interfaceTutorial.SetControllerHint(
                    InterfaceTutorial.ControllerHint.TakeOff ,
                    "TAKE OFF"
                );

                hintShowing = true;

            } else if ( !wantHint && hintShowing ) {

                God.interfaceTutorial.SetControllerHint( tmpHint , tmpHintText );
                hintShowing = false;

            }


            if ( God.wren.playerTakeOffCount != takeOffsSeen ) {

                takeOffsSeen = God.wren.playerTakeOffCount;

                stateManager.OnProgress( this , (float)numTimesTakenOff / (float)numTimesTakenOffToComplete );

                numTimesTakenOff++;
            }

            yield return null;
        }

        if ( hintShowing ) {
            God.interfaceTutorial.SetControllerHint( tmpHint , tmpHintText );
        }


    }
}