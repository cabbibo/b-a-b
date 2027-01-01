using System.Collections;
using UnityEngine;
using WrenUtils;

/*

    Teaches one WrenCanDo ability : shows its controller hint on the tutorial canvas (same
    setup as the compass / ping tutorial), fills the progress bar as the player uses it, and
    is done after `usesToComplete` goes. Only uses the PLAYER makes count (Wren.UsesOf).

    Each go : the hint fades in ("TAP" + the ability, big), you do it once, it fades out,
    waits `waitBetween` seconds, then fades back in to practice again.
    With a second hint text (Hover : CONTINUE) a go is two taps : HOVER, then CONTINUE.

    Run by an IslandTutorialStateManager, which gives you the ability, starts this if it
    isn't learned yet, and saves it as learned when this finishes.

    Islands :  Mountain = Disintegrate   Shipwreck = Boost      Temple = Rewind
               Forest   = Hover          Lighthouse = Magnetize Cave   = PlaceBeacon
               Valley   = Targeting      (Tutorial Island teaches Take Off with TakeOffTutorial)

    Targeting is more than a tap , so its goes work differently : AbilityTutorial.Targeting.cs

*/
public partial class AbilityTutorial : TutorialCoroutine
{
    public WrenCanDo.Ability ability;

    [Tooltip( "Number of times to do it to complete" )]
    public int usesToComplete = 3;

    [Tooltip( "After each go the hint fades out, then comes back after this many seconds" )]
    public float waitBetween = 5;

    [Tooltip( "Shown with the controller hint. Empty = the ability's name" )]
    public string hintText;

    [Tooltip( "Makes each go two taps : after the first, the hint changes to this (Hover : CONTINUE). Empty = Hover gets CONTINUE, everything else is one tap" )]
    public string secondHintText;

    [Tooltip( "Seconds before the hint comes up" )]
    public float startWait = 1;

    [Tooltip( "Magnetize : keep the hint up this many seconds after you leave the range of a magnetizable shard. 0 = gone the moment you leave" )]
    public float nearGrace = 0;

    public int uses;


    public override bool ConditionsForCompleted()
    {
        return God.wrenCanDo.HasLearned( ability );
    }


    // STATE MACHINE FOR TUTORIAL
    public override IEnumerator TutorialSequence()
    {
        uses = 0;

        // not while you're on the ground ( Take Off's is about being on the ground )
        waitingToBegin = true;
        while (ability != WrenCanDo.Ability.TakeOff && God.wren != null && God.wren.physics.onGround) {
            yield return null;
        }
        waitingToBegin = false;

        God.interfaceTutorial.ShowContinue( false );
        God.interfaceTutorial.ShowText();

        God.interfaceTutorial.ShowProgress( 0 );
        God.interfaceTutorial.SetBGFade( 0 );

        yield return God.interfaceTutorial.WaitWithCheat( startWait );

        if ( ability == WrenCanDo.Ability.Targeting ) {
            yield return TargetingGoes();
        } else {
            yield return CheckForUses();
        }

        OnComplete();
    }


    public override void OnComplete()
    {
        base.OnComplete();
        God.interfaceTutorial.SetControllerHint( InterfaceTutorial.ControllerHint.None );
        God.interfaceTutorial.TutorialSectionComplete();
        stateManager.OnTutorialEnd( this );
    }


    private IEnumerator CheckForUses()
    {
        var ui = God.interfaceTutorial;

        string text = string.IsNullOrEmpty( hintText ) ? DefaultText( ability ) : hintText;
        string text2 = string.IsNullOrEmpty( secondHintText ) ? DefaultSecondText( ability ) : secondHintText;
        bool   hintShowing = false;
        bool   onSecondTap = false;

        ui.groupContainer.alpha = 0;

        // a scene saved before this field existed can have 0, which would finish straight away
        if ( usesToComplete < 1 ) {
            usesToComplete = 3;
        }

        int usesSeen = God.wren.UsesOf( ability );

        while (uses < usesToComplete) {

            // only goes made while the hint is up ( or fading in ) count. Looked at first, before anything can hide the
            // hint : magnetizing pulls the shard in, so it's out of range ( no hint ) the moment you've done it
            int usesNow = God.wren.UsesOf( ability );
            bool used = hintShowing && usesNow != usesSeen;
            usesSeen = usesNow;

            if ( !used ) {

                // like TakeOffTutorial : only show the hint while you could actually do it
                // (once you're mid-go, e.g. hovering, keep showing CONTINUE)
                bool wantHint = onSecondTap || CanUseNow();

                // hovered on your own while the hint was away : pick up at CONTINUE
                if ( !hintShowing && ability == WrenCanDo.Ability.Hover && !string.IsNullOrEmpty( text2 ) ) {
                    onSecondTap = God.wren.physics.hovering;
                }

                if ( wantHint && !hintShowing ) {
                    ui.SetControllerHint( HintFor( ability ) , onSecondTap ? text2 : text , false );
                    hintShowing = true; // ( a go while it fades in counts )
                    yield return ui.FadeGroup( ui.groupContainer , ui.groupContainer.alpha , 1 );
                    continue;
                }

                if ( !wantHint && hintShowing ) {
                    ui.SetControllerHint( InterfaceTutorial.ControllerHint.None );
                    hintShowing = false;
                }

                // only in the way ( blocking activities ) while the hint is up : e.g. leaving the
                // Lighthouse mid magnetize tutorial mustn't lock every activity on the other islands
                waitingToBegin = !hintShowing;

                yield return null;
                continue;
            }

            // first of two taps : swap the word (HOVER -> CONTINUE), the go isn't done yet
            if ( !onSecondTap && !string.IsNullOrEmpty( text2 ) ) {
                onSecondTap = true;
                ui.SetControllerHint( HintFor( ability ) , text2 , false );
                continue;
            }

            onSecondTap = false;
            uses++;

            OnTargetHit();
            ui.ShowProgress( (float)uses / usesToComplete );
            stateManager.OnProgress( this , (float)uses / usesToComplete );

            // fade out, rest, then (if there are more to do) fade back in for another go
            yield return ui.FadeGroup( ui.groupContainer , 1 , 0 );
            ui.SetControllerHint( InterfaceTutorial.ControllerHint.None );
            hintShowing = false;

            if ( uses < usesToComplete ) {
                yield return ui.WaitWithCheat( waitBetween );
            }
        }

        // OnComplete's TutorialSectionComplete shows the finished state
        ui.groupContainer.alpha = 1;
    }


    // OnTargetHit expects a target to clear, there isn't one here : just the reward
    public new void OnTargetHit()
    {
        God.audio.PlayBasedOnWrenSpeed( God.sounds.texturalHitClips[Random.Range( 0 , God.sounds.texturalHitClips.Length )] );
        God.wren.shards.CollectShards( shardsPerTargetHit , Random.Range( 0 , 10f ) , God.wren.transform.position );
        God.particleSystems.Emit( God.particleSystems.smallSuccessParticleSystem , God.wren.transform.position + God.wren.transform.forward * 5f , 100 );
    }


    bool CanUseNow()
    {
        var wren = God.wren;

        bool inControl = wren.canMove && wren.state.inInterface == false &&
                         !( God.sceneController != null && God.sceneController.inLoadingTransition );

        if ( !inControl ) {
            return false;
        }

        switch (ability) {
            case WrenCanDo.Ability.TakeOff: return wren.physics.onGround;
            case WrenCanDo.Ability.Hover:   return !wren.physics.onGround;
            case WrenCanDo.Ability.Boost:   return !wren.physics.onGround && wren.shards.numShards > 0;
            case WrenCanDo.Ability.Targeting: return !wren.physics.onGround && !God.instance.inCutScene;
            // only pops up when you're close to something you can magnetize
            case WrenCanDo.Ability.Magnetize: return Shard.AnyCanMagnetize( nearGrace );
            default:                        return true;
        }
    }


    public static InterfaceTutorial.ControllerHint HintFor( WrenCanDo.Ability a )
    {
        switch (a) {
            case WrenCanDo.Ability.TakeOff:      return InterfaceTutorial.ControllerHint.TakeOff;
            case WrenCanDo.Ability.Hover:        return InterfaceTutorial.ControllerHint.Hover;
            case WrenCanDo.Ability.Boost:        return InterfaceTutorial.ControllerHint.Boost;
            case WrenCanDo.Ability.Ping:         return InterfaceTutorial.ControllerHint.Ping;
            case WrenCanDo.Ability.Disintegrate: return InterfaceTutorial.ControllerHint.Disintegrate;
            case WrenCanDo.Ability.Targeting:    return InterfaceTutorial.ControllerHint.Target;
            case WrenCanDo.Ability.Magnetize:    return InterfaceTutorial.ControllerHint.Magnetize;
            case WrenCanDo.Ability.PlaceBeacon:  return InterfaceTutorial.ControllerHint.Beacon;
            case WrenCanDo.Ability.Rewind:       return InterfaceTutorial.ControllerHint.Rewind;
            default:                             return InterfaceTutorial.ControllerHint.Carry;
        }
    }


    static string DefaultText( WrenCanDo.Ability a )
    {
        switch (a) {
            case WrenCanDo.Ability.TakeOff:     return "TAKE OFF";
            case WrenCanDo.Ability.PlaceBeacon: return "PLACE BEACON";
            case WrenCanDo.Ability.Rewind:      return "REWIND";
            default:                            return a.ToString().ToUpper();
        }
    }


    static string DefaultSecondText( WrenCanDo.Ability a )
    {
        return a == WrenCanDo.Ability.Hover ? "CONTINUE" : null;
    }
}
