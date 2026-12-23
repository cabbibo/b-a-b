using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Sounds : MonoBehaviour
{
    public AudioClip[] ringHitSounds;
    public AudioClip[] pointCollectedSounds;
    public AudioClip   collectableCollected;
    public AudioClip   enterPlatform;
    public AudioClip   exitPlatform;

    public AudioClip   scoreSound;
    public AudioClip[] collectableCanCarrySounds;
    public AudioClip[] collectableCantCarrySounds;
    public AudioClip[] collectableCarryingLoops;
    public AudioClip[] collectableDroppedSounds;
    public AudioClip[] collectablePickedUpSounds;

    public AudioClip onGroundLoop;


    public AudioClip raceEndSound;

    public AudioClip[] backgroundSounds;

    public AudioClip enterRacePlatformClip;
    public AudioClip racePlatformWaitingLoop;
    public AudioClip enterRaceClip;

    public AudioClip raceFinishLoop;

    public AudioClip eatClip;


    public AudioClip hurtClip;
    public AudioClip hitGroundClip;
    public AudioClip takeoffClip;
    public AudioClip toggleMenuClip;
    public AudioClip menuSelectClip;
    public AudioClip teleportClip;

    public AudioClip skimGroundClip;


    public AudioClip dropParticlesLoop;

    public AudioClip[] flapSounds;
    public AudioClip   waterFillingLoop;
    public AudioClip   waterFilledSound;
    public AudioClip   carryingWaterLoop;
    public AudioClip   waterDroppedSound;
    public AudioClip   waterHitSound;


    public AudioClip maxHealthReachedClip;
    public AudioClip healthRegainedClip;
    public AudioClip maxStaminaReachedClip;

    public AudioClip newAgeClip;


    public AudioClip deathClip;
    public AudioClip rebirthLoop;

    public AudioClip CollectablePointCollected;
    public AudioClip CollectableCollected;


    public AudioClip tutorialSuccessSound;
    public AudioClip tutorialSectionStartSound;

    public AudioClip smallSuccessSound;
    public AudioClip largeSuccessSound;


    public AudioClip smallFailSound;
    public AudioClip largeFailSound;


    [Header( "ACTIVITY FEEDBACK SOUNDS" )]
    public AudioClip inActivityFullExitedClip;

    public AudioClip activityReEnterClip;
    public AudioClip activityEnterClip;
    public AudioClip inActivityExitBeginClip;
    public AudioClip activityAreaExitedClip;

    public AudioClip leavingActivityWhileInActivityLoop;


    public AudioClip activitySuccessClip;
    public AudioClip activityFailClip;

    public AudioClip activityDiscoverClip;
    public AudioClip activityStartClip;
    public AudioClip whileInActivityLoop;


    public AudioClip[] texturalHitClips;


    public AudioClip[] tuiCallClips;

    public AudioClip[] birdFlapClips;

    // barrel roll sound?

    [Header( "Button Press Sounds" )]
    public AudioClip interfacePingClip;

    public AudioClip boostClip;
    public AudioClip magnetizeClip;
    public AudioClip disintegrateClip;
    public AudioClip rewindClip;
    public AudioClip hoverClip;


    public AudioClip crystalTogetherClip;
    public AudioClip crystalApartClip;

    [Header( "Crystal Drop" )]
    public AudioClip crystalDropOnDropOffClip;         // the bird drops its crystals off
    public AudioClip crystalDropOnNewPointFilledClip;  // a point lights ( a dropper's own Lit Sound wins )
    public AudioClip crystalDropOnAllPointsFilledClip; // the last one lights : every point full

    [Header( "Race" )] // ( empty : the older sounds above play instead , where there was one )
    public AudioClip raceRingHitClip;                 // through a ring ( else Ring Hit Sounds )
    public AudioClip raceRingMissedClip;              // Relaxed : missed one , put back into it
    public AudioClip raceStartedClip;                 // through the first ring
    public AudioClip raceFinishedClip;                // through the last ( else Race End Sound )
    public AudioClip raceFailedClip;                  // out of time , or left it
    public AudioClip raceCollectablePickedUpClip;     // a time pickup ( else Point Collected Sounds )
    public AudioClip raceNewHighScoreClip;            // finished , beating your best ( instead of Race Finished )
}