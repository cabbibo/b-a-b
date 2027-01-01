using System.Collections;
using CrystalBirds;
using UnityEngine;
using WrenUtils;

/*

    Teaching targeting. Every other ability is one tap , this one's four things , so the hint follows what you're doing :

        HOLD D-Up              TARGET
        still holding , aim    AIM          ( right stick , till a bird's full )
        let go                 RELEASE      > you've got one , half a go
        a few seconds to fly at it , no hint
        TAP D-Up               LET GO       > that's a go , then a rest and another one

    Let go too early and it's just back to TARGET. Caught the bird , or let it go before being asked : that's the go done too.

    City Ruins hasn't got birds of its own yet , so this brings a small flock that stays in front of you till you've got one
    ( PracticeBirds ) , and they leave when you're done.

*/
public partial class AbilityTutorial
{
    [Header( "Only for targeting" )]
    public string targetText  = "TARGET";
    public string aimText     = "AIM";
    public string releaseText = "RELEASE";
    public string letGoText   = "LET GO";

    [Tooltip( "After you've locked on , how long you get to fly at it before the hint to let go ( seconds )" )]
    public float flyAtIt = 5;

    [Tooltip( "How many birds come along to practice on. 0 = none , if the island's got enough of its own" )]
    public int practiceBirds = 6;

    [Tooltip( "Which ones. Empty = Low over the water ( in a build it has to be set here , or it's left out )" )]
    public CrystalBirdSO practiceKind;

    PracticeBirds flock;


    IEnumerator TargetingGoes()
    {
        var ui = God.interfaceTutorial;

        if ( usesToComplete < 1 ) {
            usesToComplete = 3;
        }

        if ( flock == null && practiceBirds > 0 ) {
            flock = PracticeBirds.Bring( transform , practiceKind , practiceBirds );
        }

        ui.groupContainer.gameObject.SetActive( true );
        ui.groupContainer.alpha = 0;

        bool  hasOne = false; // got one this go , now it's about letting go
        float rest = 0;       // no hints for this long
        int   locksSeen = God.wren.UsesOf( ability );
        var   showing = InterfaceTutorial.ControllerHint.None;

        while (uses < usesToComplete) {

            if ( InterfaceTutorial.SkipPressed() ) {
                break;
            }

            var wren = God.wren;
            var targeting = wren.experiments != null ? wren.experiments.targeting : null;

            if ( targeting == null ) {
                yield return null;
                continue;
            }

            rest -= Time.unscaledDeltaTime;

            int  locks = wren.UsesOf( ability );
            bool locked = locks != locksSeen;
            locksSeen = locks;

            if ( !hasOne && ( locked || ( targeting.Current != null && !targeting.aiming ) ) ) {
                hasOne = true;
                rest = flyAtIt;
                if ( locked ) OnTargetHit();
                ShowTargetingProgress( .5f );
            } else if ( hasOne && targeting.Current == null ) {
                hasOne = false;
                rest = waitBetween;
                uses++;
                OnTargetHit();
                ShowTargetingProgress( 0 );
            }

            if ( flock != null ) {
                flock.fliesAhead = !hasOne;
            }

            // what there is to do right now. Once you're holding it's always up , rest or not
            var want = InterfaceTutorial.ControllerHint.None;

            if ( uses < usesToComplete && CanUseNow() ) {
                if ( targeting.aiming ) {
                    want = targeting.Ready ? InterfaceTutorial.ControllerHint.TargetRelease : InterfaceTutorial.ControllerHint.TargetAim;
                } else if ( rest <= 0 ) {
                    want = hasOne ? InterfaceTutorial.ControllerHint.TargetLetGo : InterfaceTutorial.ControllerHint.Target;
                }
            }

            // one hint to the next changes at once , in and out of nothing fades
            if ( want != InterfaceTutorial.ControllerHint.None && want != showing ) {
                ui.SetControllerHint( want , TargetingText( want ) , false );
                showing = want;
            }

            bool up = want != InterfaceTutorial.ControllerHint.None;
            ui.groupContainer.alpha = Mathf.MoveTowards( ui.groupContainer.alpha , up ? 1 : 0 , Time.unscaledDeltaTime / .35f );

            if ( !up && showing != InterfaceTutorial.ControllerHint.None && ui.groupContainer.alpha <= 0 ) {
                ui.SetControllerHint( InterfaceTutorial.ControllerHint.None );
                showing = InterfaceTutorial.ControllerHint.None;
            }

            // only in the way of other things while there's a hint up
            waitingToBegin = showing == InterfaceTutorial.ControllerHint.None;

            yield return null;
        }

        waitingToBegin = false;

        if ( flock != null ) {
            flock.Leave();
            flock = null;
        }

        // OnComplete's TutorialSectionComplete shows the finished state
        ui.groupContainer.alpha = 1;
    }


    void ShowTargetingProgress( float halfway )
    {
        float t = ( uses + halfway ) / usesToComplete;
        God.interfaceTutorial.ShowProgress( t );
        stateManager.OnProgress( this , t );
    }


    string TargetingText( InterfaceTutorial.ControllerHint hint )
    {
        switch (hint) {
            case InterfaceTutorial.ControllerHint.Target:        return targetText;
            case InterfaceTutorial.ControllerHint.TargetAim:     return aimText;
            case InterfaceTutorial.ControllerHint.TargetRelease: return releaseText;
            default:                                             return letGoText;
        }
    }
}
