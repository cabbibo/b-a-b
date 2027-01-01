using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WrenCanDo : MonoBehaviour
{
    public bool takeOff;
    public bool hover;
    public bool boost;
    public bool ping;
    public bool disintegrate;

    [Tooltip( "Hold D-Up , aim with the right stick , let go to lock onto a bird. Tap D-Up to let go of it" )]
    public bool targeting; // ( took call's place )
    public bool magnetize;
    public bool placeBeacon;
    public bool rewind;

    public bool carry;


    public bool hasLearnedFlight;
    public bool hasLearnedTakeOff;
    public bool hasLearnedHover;
    public bool hasLearnedBoost;
    public bool hasLearnedPing;
    public bool hasLearnedDisintegrate;

    public bool hasLearnedTargeting;
    public bool hasLearnedMagnetize;
    public bool hasLearnedPlaceBeacon;
    public bool hasLearnedRewind;

    public bool hasLearnedCarry;

    public bool hasLearnedWalk;


    // Things we're trying out , all off unless you switch them on. Not saved , not reset , and no tutorial teaches them , so
    // they're never part of anyone's progress. See WrenExperiments for the buttons
    [Header( "Experimental" )]
    [Tooltip( "Tap D-Up with nothing targeted to call , like it used to ( flip takes the tap while that's on )" )]
    public bool oldCall;

    [Tooltip( "Press D-Right a beat longer to start drawing a tunnel of air behind you , again to stop. Anyone can fly back through it" )]
    public bool wake;

    [Tooltip( "Tap D-Up with nothing targeted to whip round and keep your speed" )]
    public bool flip;

    [Tooltip( "Double tap D-Right and only you slow down , again to stop" )]
    public bool slowTime;


    public void SaveState()
    {
        PlayerPrefs.SetInt( "takeOff" , takeOff ? 1 : 0 );
        PlayerPrefs.SetInt( "hover" , hover ? 1 : 0 );
        PlayerPrefs.SetInt( "boost" , boost ? 1 : 0 );
        PlayerPrefs.SetInt( "ping" , ping ? 1 : 0 );
        PlayerPrefs.SetInt( "disintegrate" , disintegrate ? 1 : 0 );

        PlayerPrefs.SetInt( "targeting" , targeting ? 1 : 0 );
        PlayerPrefs.SetInt( "magnetize" , magnetize ? 1 : 0 );
        PlayerPrefs.SetInt( "placeBeacon" , placeBeacon ? 1 : 0 );
        PlayerPrefs.SetInt( "rewind" , rewind ? 1 : 0 );

        PlayerPrefs.SetInt( "carry" , carry ? 1 : 0 );


        PlayerPrefs.SetInt( "hasLearnedFlight" , hasLearnedFlight ? 1 : 0 );

        PlayerPrefs.SetInt( "hasLearnedTakeOff" , hasLearnedTakeOff ? 1 : 0 );
        PlayerPrefs.SetInt( "hasLearnedHover" , hasLearnedHover ? 1 : 0 );
        PlayerPrefs.SetInt( "hasLearnedBoost" , hasLearnedBoost ? 1 : 0 );
        PlayerPrefs.SetInt( "hasLearnedPing" , hasLearnedPing ? 1 : 0 );
        PlayerPrefs.SetInt( "hasLearnedDisintegrate" , hasLearnedDisintegrate ? 1 : 0 );

        PlayerPrefs.SetInt( "hasLearnedTargeting" , hasLearnedTargeting ? 1 : 0 );
        PlayerPrefs.SetInt( "hasLearnedMagnetize" , hasLearnedMagnetize ? 1 : 0 );
        PlayerPrefs.SetInt( "hasLearnedPlaceBeacon" , hasLearnedPlaceBeacon ? 1 : 0 );
        PlayerPrefs.SetInt( "hasLearnedRewind" , hasLearnedRewind ? 1 : 0 );

        PlayerPrefs.SetInt( "hasLearnedCarry" , hasLearnedCarry ? 1 : 0 );
        PlayerPrefs.SetInt( "hasLearnedWalk" , hasLearnedWalk ? 1 : 0 );


    }

    public void LoadState()
    {
        takeOff = PlayerPrefs.GetInt( "takeOff" , 0 ) == 1;
        hover = PlayerPrefs.GetInt( "hover" , 0 ) == 1;
        boost = PlayerPrefs.GetInt( "boost" , 0 ) == 1;
        ping = PlayerPrefs.GetInt( "ping" , 0 ) == 1;
        disintegrate = PlayerPrefs.GetInt( "disintegrate" , 0 ) == 1;

        // a save from when this was call : you had that , so you've got this. Its tutorial's new though , so that isn't learned
        targeting = PlayerPrefs.GetInt( "targeting" , PlayerPrefs.GetInt( "call" , 0 ) ) == 1;
        magnetize = PlayerPrefs.GetInt( "magnetize" , 0 ) == 1;
        placeBeacon = PlayerPrefs.GetInt( "placeBeacon" , 0 ) == 1;
        rewind = PlayerPrefs.GetInt( "rewind" , 0 ) == 1;

        carry = PlayerPrefs.GetInt( "carry" , 0 ) == 1;

        hasLearnedFlight = PlayerPrefs.GetInt( "hasLearnedFlight" , 0 ) == 1;
        hasLearnedTakeOff = PlayerPrefs.GetInt( "hasLearnedTakeOff" , 0 ) == 1;
        hasLearnedHover = PlayerPrefs.GetInt( "hasLearnedHover" , 0 ) == 1;
        hasLearnedBoost = PlayerPrefs.GetInt( "hasLearnedBoost" , 0 ) == 1;
        hasLearnedPing = PlayerPrefs.GetInt( "hasLearnedPing" , 0 ) == 1;
        hasLearnedDisintegrate = PlayerPrefs.GetInt( "hasLearnedDisintegrate" , 0 ) == 1;

        hasLearnedTargeting = PlayerPrefs.GetInt( "hasLearnedTargeting" , 0 ) == 1;
        hasLearnedMagnetize = PlayerPrefs.GetInt( "hasLearnedMagnetize" , 0 ) == 1;
        hasLearnedPlaceBeacon = PlayerPrefs.GetInt( "hasLearnedPlaceBeacon" , 0 ) == 1;
        hasLearnedRewind = PlayerPrefs.GetInt( "hasLearnedRewind" , 0 ) == 1;

        hasLearnedCarry = PlayerPrefs.GetInt( "hasLearnedCarry" , 0 ) == 1;
        hasLearnedWalk = PlayerPrefs.GetInt( "hasLearnedWalk" , 0 ) == 1;


    }


    // Every ability, so tutorials / the state panel can ask about "an ability" instead of a
    // particular bool. Can = it's switched on, HasLearned = its tutorial is done.
    // Scenes save these as numbers , so keep the order. Targeting has the number call had.
    public enum Ability { TakeOff , Hover , Boost , Ping , Disintegrate , Targeting , Magnetize , PlaceBeacon , Rewind , Carry }

    public bool Can( Ability a )
    {
        switch (a) {
            case Ability.TakeOff:      return takeOff;
            case Ability.Hover:        return hover;
            case Ability.Boost:        return boost;
            case Ability.Ping:         return ping;
            case Ability.Disintegrate: return disintegrate;
            case Ability.Targeting:    return targeting;
            case Ability.Magnetize:    return magnetize;
            case Ability.PlaceBeacon:  return placeBeacon;
            case Ability.Rewind:       return rewind;
            default:                   return carry;
        }
    }

    public void SetCan( Ability a , bool v )
    {
        switch (a) {
            case Ability.TakeOff:      takeOff = v; break;
            case Ability.Hover:        hover = v; break;
            case Ability.Boost:        boost = v; break;
            case Ability.Ping:         ping = v; break;
            case Ability.Disintegrate: disintegrate = v; break;
            case Ability.Targeting:    targeting = v; break;
            case Ability.Magnetize:    magnetize = v; break;
            case Ability.PlaceBeacon:  placeBeacon = v; break;
            case Ability.Rewind:       rewind = v; break;
            default:                   carry = v; break;
        }
    }

    public bool HasLearned( Ability a )
    {
        switch (a) {
            case Ability.TakeOff:      return hasLearnedTakeOff;
            case Ability.Hover:        return hasLearnedHover;
            case Ability.Boost:        return hasLearnedBoost;
            case Ability.Ping:         return hasLearnedPing;
            case Ability.Disintegrate: return hasLearnedDisintegrate;
            case Ability.Targeting:    return hasLearnedTargeting;
            case Ability.Magnetize:    return hasLearnedMagnetize;
            case Ability.PlaceBeacon:  return hasLearnedPlaceBeacon;
            case Ability.Rewind:       return hasLearnedRewind;
            default:                   return hasLearnedCarry;
        }
    }

    public void SetLearned( Ability a , bool v )
    {
        switch (a) {
            case Ability.TakeOff:      hasLearnedTakeOff = v; break;
            case Ability.Hover:        hasLearnedHover = v; break;
            case Ability.Boost:        hasLearnedBoost = v; break;
            case Ability.Ping:         hasLearnedPing = v; break;
            case Ability.Disintegrate: hasLearnedDisintegrate = v; break;
            case Ability.Targeting:    hasLearnedTargeting = v; break;
            case Ability.Magnetize:    hasLearnedMagnetize = v; break;
            case Ability.PlaceBeacon:  hasLearnedPlaceBeacon = v; break;
            case Ability.Rewind:       hasLearnedRewind = v; break;
            default:                   hasLearnedCarry = v; break;
        }
    }


    public void ResetState()
    {

        takeOff = false;
        hover = false;
        boost = false;
        ping = false;
        disintegrate = false;

        targeting = false;
        magnetize = false;
        placeBeacon = false;
        rewind = false;

        carry = false;

        hasLearnedFlight = false;
        hasLearnedTakeOff = false;

        hasLearnedHover = false;
        hasLearnedBoost = false;
        hasLearnedPing = false;
        hasLearnedDisintegrate = false;

        hasLearnedTargeting = false;
        hasLearnedMagnetize = false;
        hasLearnedPlaceBeacon = false;
        hasLearnedRewind = false;

        hasLearnedCarry = false;
        hasLearnedWalk = false;


    }
}