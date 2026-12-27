using System.Collections.Generic;
using UnityEngine;

/*

    The thinking part of targeting : where the stick points , what it's closest to , and when you've let go.
    No scene , no drawing , so it can be tested on its own ( WrenTargetingSystem does the rest ).

    Screen positions are measured from the middle of the screen in SCREEN HEIGHTS , so .5 is the top edge and a circle
    is a circle on any screen shape.

*/
[System.Serializable]
public class TargetingAim
{
    public enum Result { Aiming , LockOn , Missed , LetGo }

    // something you could target , where it is on screen
    public struct Spot
    {
        public int     id; // never 0 , 0 is "nothing"
        public Vector2 at;
    }

    [Header( "The circle you have to leave" )]
    [Tooltip( "How big it is ( in screen heights )" )]
    [Range( .05f , .4f )] public float circleRadius = .15f;

    [Tooltip( "How far you push the stick to get out of it ( 1 = all the way )" )]
    [Range( .1f , .9f )] public float circleStick = .45f;

    [Header( "The pointer" )]
    [Tooltip( "How near the edge of the screen a full push gets you ( 1 = right to the edge )" )]
    [Range( .3f , 1f )] public float reach = .85f;

    [Tooltip( "Things further than this from the pointer are never picked ( in screen heights ). Big = always the closest , however far" )]
    public float pickRange = .6f;

    [Tooltip( "Something else has to be this much closer before the pick jumps to it" )]
    [Range( 0 , .5f )] public float stickiness = .12f;

    [Header( "Letting go" )]
    [Tooltip( "Come back into the circle and stay this long ( seconds ) and the pick is forgotten. Shorter than this is your two thumbs not letting go at quite the same moment , and you still get it" )]
    public float changeOfMind = .25f;

    [Tooltip( "Stick falling back faster than this ( full pushes a second ) = it's springing back , so the pick stops changing on the way in" )]
    public float letGoSpeed = 4;


    [System.NonSerialized] public Vector2 pointer; // on screen
    [System.NonSerialized] public bool    outside; // out of the circle
    [System.NonSerialized] public bool    everOut; // it's left the circle at some point since it opened
    [System.NonSerialized] public int     pick;    // id of what you'd get if you let go now

    Vector2 stickAtOpen;
    bool    ready; // the stick is aiming now , not still finishing the turn you were in
    float   lastPush;
    float   sinceOutside;


    public void Open( Vector2 stick )
    {
        stickAtOpen = stick;
        lastPush = stick.magnitude;
        ready = false;
        outside = everOut = false;
        pick = 0;
        pointer = Vector2.zero;
        sinceOutside = 1000;
    }


    public Result Step( Vector2 stick , bool letGo , List<Spot> spots , float aspect , float dt )
    {
        stick = Vector2.ClampMagnitude( stick , 1 );
        float push = stick.magnitude;

        // you were probably flying with this stick a moment ago : it starts aiming once it's been to the middle , or has
        // clearly gone somewhere new
        if ( !ready && ( push < .2f || ( stick - stickAtOpen ).magnitude > .35f ) ) {
            ready = true;
            lastPush = push;
        }

        if ( ready ) {
            bool fallingBack = ( push - lastPush ) < -letGoSpeed * dt;

            pointer = PointerAt( stick , aspect );
            outside = push > circleStick;
            everOut |= outside;

            if ( outside && !fallingBack ) {
                pick = Closest( spots );
                sinceOutside = 0;
            } else {
                sinceOutside += dt;
                if ( sinceOutside > changeOfMind || !Has( spots , pick ) ) {
                    pick = 0;
                }
            }
        }

        lastPush = push;

        if ( !letGo ) return Result.Aiming;
        if ( pick != 0 ) return Result.LockOn;
        return sinceOutside <= changeOfMind ? Result.Missed : Result.LetGo; // ( out there , but nothing to get )
    }


    // inside the circle for the first part of the push , then out toward the edge of the screen
    public Vector2 PointerAt( Vector2 stick , float aspect )
    {
        float push = stick.magnitude;
        if ( push < .0001f ) return Vector2.zero;

        Vector2 dir = stick / push;

        // an oval that fits the screen , so sideways goes further than up
        float high = .5f * reach;
        float wide = high * aspect;
        float edge = 1 / Mathf.Sqrt( dir.x * dir.x / ( wide * wide ) + dir.y * dir.y / ( high * high ) );

        float r = push < circleStick
            ? circleRadius * push / circleStick
            : Mathf.Lerp( circleRadius , edge , ( push - circleStick ) / ( 1 - circleStick ) );

        return dir * r;
    }


    int Closest( List<Spot> spots )
    {
        int   best = 0;
        float bestDistance = pickRange;

        for ( int i = 0; i < spots.Count; i++ ) {
            float d = ( spots[i].at - pointer ).magnitude;

            if ( d > pickRange ) continue;
            if ( spots[i].id == pick ) d *= 1 - stickiness;

            if ( d < bestDistance || best == 0 ) {
                bestDistance = d;
                best = spots[i].id;
            }
        }

        return best;
    }


    static bool Has( List<Spot> spots , int id )
    {
        for ( int i = 0; i < spots.Count; i++ ) {
            if ( spots[i].id == id ) return true;
        }

        return false;
    }
}
