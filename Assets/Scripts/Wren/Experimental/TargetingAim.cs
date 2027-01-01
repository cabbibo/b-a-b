using System.Collections.Generic;
using UnityEngine;

/*

    The thinking part of targeting : where the stick points , which bird that is , how long you've held it there , and when
    you've let go. No scene , no drawing , so it can be tested on its own ( WrenTargetingSystem does the rest ).

    There's one circle in the middle of the screen and only what's inside it can be picked. The stick moves the pointer round
    inside it ( all the way out = the edge ). The bird the pointer's on fills up , and once it's full you've got it when you
    let go of the button. In the middle that's nearly at once , out at the edge you really have to hold it there.

    Nothing empties straight away , so a wobble doesn't cost you anything , and a full one stays yours till another one's full
    or you point at nothing for a moment.

    Screen positions are measured from the middle of the screen in SCREEN HEIGHTS , so .5 is the top edge and a circle
    is a circle on any screen shape.

*/
[System.Serializable]
public class TargetingAim
{
    public enum Result { Aiming , LockOn , Nothing }

    // something you could target , where it is on screen
    public struct Spot
    {
        public int     id; // never 0 , 0 is "nothing"
        public Vector2 at;
    }

    [Header( "The circle ( only what's in it can be picked )" )]
    [Tooltip( "How big it is ( in screen heights , .5 = touches the top and the bottom )" )]
    [Range( .1f , .5f )] public float circleRadius = .3f;

    [Tooltip( "One you've started on can drift this much further out before it's lost ( 1 = not at all )" )]
    [Range( 1 , 1.5f )] public float leeway = 1.12f;

    [Header( "How long you hold it there" )]
    [Tooltip( "For a bird right in the middle ( seconds )" )]
    public float holdInTheMiddle = .2f;

    [Tooltip( "For one at the edge of the circle ( seconds )" )]
    public float holdAtTheEdge = 1.6f;

    [Tooltip( "How that grows on the way out. 1 = evenly , 2 = most of the circle's quick and only the edge is slow" )]
    [Range( 1 , 4 )] public float holdCurve = 2;

    [Tooltip( "When you've already got one full , another one takes at least this long ( seconds )" )]
    public float holdToSwap = .4f;

    [Tooltip( "How long a full one takes to empty while you're not on it ( seconds )" )]
    public float emptiesIn = .9f;

    [Header( "The pointer" )]
    [Tooltip( "1 = straight. More = finer near the middle , and the edge needs a full push" )]
    [Range( 1 , 3 )] public float stickCurve = 1.3f;

    [Tooltip( "It goes to the bird closest to the pointer , but never one further off than this ( in screen heights )" )]
    public float pickRange = .14f;

    [Tooltip( "How much closer another one has to be before the pointer leaves the one it's on ( 0 = as soon as it's closer )" )]
    [Range( 0 , .8f )] public float stickiness = .4f;

    [Header( "Letting go" )]
    [Tooltip( "Point at nothing for this long and the one you had full is forgotten ( seconds )" )]
    public float changeOfMind = .6f;

    [Tooltip( "Stick falling back faster than this ( full pushes a second ) = it's springing home because your thumb's off it. Everything waits a moment" )]
    public float letGoSpeed = 4;

    [Tooltip( "That moment ( seconds )" )]
    public float letGoWait = .12f;


    const float Almost = .85f; // let go this close to full and you get it


    [System.NonSerialized] public Vector2 pointer; // on screen
    [System.NonSerialized] public int     on;      // id of the one the pointer's on , filling up ( 0 = none )
    [System.NonSerialized] public int     pick;    // id of what you'd get if you let go now ( 0 = nothing yet )
    [System.NonSerialized] public bool    everAimed; // the stick's been used since it opened

    readonly Dictionary<int , float> held = new(); // how full each one is , 0 to 1
    readonly List<int>               ids  = new();

    Vector2 stickAtOpen;
    bool    ready; // the stick is aiming now , not still finishing the turn you were in
    float   fading; // how far out the stick was , coming in no faster than letGoSpeed
    float   sinceSpring;
    float   nothingFor;
    float   gone;


    public void Open( Vector2 stick )
    {
        stickAtOpen = stick;
        fading = stick.magnitude;
        ready = everAimed = false;
        on = pick = 0;
        pointer = Vector2.zero;
        sinceSpring = 1000;
        nothingFor = gone = 0;
        held.Clear();
    }


    // how full this one is , 0 to 1
    public float Held( int id ) => held.TryGetValue( id , out float h ) ? h : 0;

    // in the circle , so it can be picked. One you've started on has a little leeway
    public bool Inside( int id , Vector2 at )
    {
        bool started = id == on || id == pick || Held( id ) > 0;
        return at.magnitude <= circleRadius * ( started ? leeway : 1 );
    }

    // seconds to fill one that's there on screen
    public float HoldFor( Vector2 at )
    {
        float out01 = Mathf.Clamp01( at.magnitude / Mathf.Max( .01f , circleRadius ) );
        return Mathf.Max( .01f , Mathf.Lerp( holdInTheMiddle , holdAtTheEdge , Mathf.Pow( out01 , holdCurve ) ) );
    }


    public Result Step( Vector2 stick , bool letGo , List<Spot> spots , float dt )
    {
        stick = Vector2.ClampMagnitude( stick , 1 );
        float push = stick.magnitude;

        // you were probably flying with this stick a moment ago : it starts aiming once it's been to the middle , or has
        // clearly gone somewhere new. Till then the pointer waits in the middle
        if ( !ready && ( push < .2f || ( stick - stickAtOpen ).magnitude > .35f ) ) {
            ready = true;
            fading = push;
        }

        // ( it has to fall a good way at that speed , a shaky thumb isn't letting go )
        fading = Mathf.Max( push , fading - letGoSpeed * dt );
        sinceSpring = ready && fading - push > .3f ? 0 : sinceSpring + dt;

        // ( your thumbs never come off at quite the same moment , so what you had mustn't change on the way home )
        if ( sinceSpring >= letGoWait ) {
            if ( ready ) {
                pointer = PointerAt( stick );
                everAimed |= push > .35f;
            }

            Fill( spots , dt );
        }

        // it's gone , or out of the circle : a moment's grace , then you haven't got it any more
        gone = pick != 0 && !There( spots , pick ) ? gone + dt : 0;
        if ( gone > .25f ) {
            pick = 0;
        }

        if ( !letGo ) return Result.Aiming;
        if ( pick == 0 && Held( on ) >= Almost ) pick = on;
        return pick != 0 ? Result.LockOn : Result.Nothing;
    }


    void Fill( List<Spot> spots , float dt )
    {
        on = Closest( spots , out Vector2 at );

        ids.Clear();
        ids.AddRange( held.Keys );
        foreach ( int id in ids ) {
            if ( id == on ) continue;
            float h = held[id] - dt / Mathf.Max( .01f , emptiesIn );
            if ( h > 0 ) held[id] = h;
            else held.Remove( id );
        }

        if ( on == 0 ) {
            nothingFor += dt;
            if ( nothingFor > changeOfMind ) pick = 0;
            return;
        }

        nothingFor = 0;

        float takes = HoldFor( at );
        if ( pick != 0 && pick != on ) takes = Mathf.Max( takes , holdToSwap );

        held[on] = Mathf.Min( 1 , Held( on ) + dt / takes );
        if ( held[on] >= 1 ) pick = on;
    }


    // the whole push stays inside the circle
    public Vector2 PointerAt( Vector2 stick )
    {
        float push = Mathf.Clamp01( stick.magnitude );
        return stick.normalized * ( circleRadius * Mathf.Pow( push , stickCurve ) );
    }


    int Closest( List<Spot> spots , out Vector2 at )
    {
        int   best = 0;
        float bestDistance = 0;
        at = Vector2.zero;

        for ( int i = 0; i < spots.Count; i++ ) {
            if ( !Inside( spots[i].id , spots[i].at ) ) continue;

            float d = ( spots[i].at - pointer ).magnitude;
            if ( d > pickRange * ( spots[i].id == on ? 1.25f : 1 ) ) continue;

            if ( spots[i].id == on ) d *= 1 - stickiness;
            if ( best != 0 && d >= bestDistance ) continue;

            bestDistance = d;
            best = spots[i].id;
            at = spots[i].at;
        }

        return best;
    }


    bool There( List<Spot> spots , int id )
    {
        for ( int i = 0; i < spots.Count; i++ ) {
            if ( spots[i].id == id ) return Inside( id , spots[i].at );
        }

        return false;
    }
}
