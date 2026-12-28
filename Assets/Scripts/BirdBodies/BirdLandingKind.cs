using System.Collections.Generic;
using UnityEngine;

// The ways a bird can come down. Pick one per species in BirdSpeciesSO.landing , then tune it with the numbers there.
public enum BirdLandingKind
{
    Swoop,          // under the branch , up at it , rear up and brake ( owls , hawks )
    Float,          // from above on big slow beats , sinking the last stretch with the legs hanging ( owls , soft )
    DropIn,         // from just above , looking straight down , feet out at the last moment , wings shut at once ( crows )
    Flutter,        // fast little beats almost to a standstill , then a short drop ( songbirds )
    SetDown,        // hovers above , lowers itself straight down , wings stop dead ( hummingbirds )
    LongLegs,       // glides in , neck out , legs swing forward , one more flap once it stands ( herons )
    RunOut,         // steep cupped glide , flare , runs it off ( geese )
    Whiffle,        // the same , but first rolls over on its back to lose height , head held upright ( geese )
    StallDrop,      // legs hanging , wings high , stalls , drops the last bit and hops ( vultures )
    Butterfly,      // wanders down , touches , wings clap shut
    Ski,            // on water: a long shallow glide on bowed wings , feet out in front , skims along on them , then the breast goes in ( geese , swans , ducks )
}

// What is particular to each kind: the pose of every part laid out against the time left. The numbers in
// BirdSpeciesSO.Landing scale these. Taken from photo series of a barn owl , a magpie , a great blue heron
// and geese , and from studies of vultures , hawks , pigeons , finches and hummingbirds.
public class BirdLandingShape
{
    // ── seconds left , for a landing that brakes for .95 s. Longer and shorter ones stretch ──
    public static readonly float[] T = { 0 , .08f , .16f , .25f , .36f , .48f , .64f , .84f , 1.05f , 1.4f };

    public float[] rear , fan , tail , wings , legs , lift , raise;      // shares of the numbers in Landing
    public float[] down;            // legs let out , 0 to 1. null = as they reach
    public float[] tuck;            // wings drawn in. null = none
    public float[] neck;            // 1 = stretched out , 2 = and raised. null = leave it

    // the moments it has its wings at the top , last one at the touch , and how big the beat after each is.
    // Before the first it flies as it likes. One entry = beats all the way in.
    public float[] beats = { 0 } , sizes = { .8f };
    public bool  glides;            // no beat between the first two
    public float glideAt = 0 , glideSize = 0;       // where in a beat the wings are held meanwhile: .5 = bowed down
    public float pace = 1.5f;       // how much faster than ordinary it beats , for those that beat all the way
    public float gazeDown = 44;

    // braking: share of it at the start ( 1 ) , and late ( 0 ). Those that hang in the air have it done early
    public bool brakesEarly;
    public float drops;             // the last stretch: 0 = lowers itself , 1 = falls

    // ── after the touch , in shares of settleSeconds * 2/3 ──
    public float half = .36f;                       // wings drawn in this far while it finds its balance
    public float foldFrom = .30f , foldTo = .98f;
    public float flapFrom , flapTo; public int flaps;   // full beats after touching
    public float dips = 1;                          // small half beats for balance
    public float sizeAfter = .7f , raiseEnd = .24f;
    public float sitFrom = .55f , sitTo = 1.25f;
    public bool  hops;                              // hops off its speed instead of running
    public bool  skis;                              // slides it off on its feet , over water
    public float sways = 1 , shuffles = 1;

    // a smooth line through a row of numbers
    public static float Read( float[] y , float t )
    {
        int n = T.Length - 1;
        if ( t <= T[0] ) return y[0];
        if ( t >= T[n] ) return y[n];
        int i = 0; while ( t > T[i + 1] ) i++;
        float h = T[i + 1] - T[i] , u = ( t - T[i] ) / h , u2 = u * u , u3 = u2 * u;
        float a = i == 0     ? ( y[1] - y[0] ) / h     : ( y[i + 1] - y[i - 1] ) / ( T[i + 1] - T[i - 1] );
        float b = i == n - 1 ? 0                       : ( y[i + 2] - y[i] )     / ( T[i + 2] - T[i] );
        return y[i] * ( 2 * u3 - 3 * u2 + 1 ) + h * a * ( u3 - 2 * u2 + u ) + y[i + 1] * ( 3 * u2 - 2 * u3 ) + h * b * ( u3 - u2 );
    }

    private static float[] R( params float[] v ) { return v; }

    //                                     touch   .08     .16     .25     .36     .48     .64     .84    1.05   cruise
    private static readonly Dictionary<BirdLandingKind,BirdLandingShape> All = new Dictionary<BirdLandingKind,BirdLandingShape> {
        { BirdLandingKind.Swoop , new BirdLandingShape {
            rear  = R( .88f ,  .96f ,   1f  ,  .95f ,  .80f ,  .64f ,  .47f ,  .26f ,  .08f ,   0  ),
            fan   = R( 2.2f , 2.3f  , 2.35f , 2.2f  , 1.8f  , 1.3f  ,  .8f  ,  .55f ,  .4f  , .35f ),
            tail  = R( .75f ,  .9f  ,   1f  ,   1f  ,  .8f  ,  .5f  ,  .15f , -.22f , -.2f  ,   0  ),
            wings = R( .55f ,  .75f ,   1f  ,  .95f ,  .75f ,  .7f  ,  .5f  ,  .2f  ,   0   ,   0  ),
            legs  = R( .66f ,  .97f ,   1f  ,  .72f ,  .28f ,  .04f ,   0   ,   0   ,   0   ,   0  ),
            lift  = R( .55f ,  .8f  ,   1f  ,  .8f  ,  .45f ,  .25f ,  .1f  ,   0   ,   0   ,   0  ),
            raise = R(  1f  ,  .8f  ,  .25f ,   0   ,  .10f ,  .15f ,   0   ,   0   ,   0   ,   0  ),
            beats = R( 1.4f , .84f , .56f , .28f , 0 ) , sizes = R( 0 , .7f , .85f , 1 ) , glides = true ,
        } },
        { BirdLandingKind.Float , new BirdLandingShape {
            rear  = R( .72f ,  .76f ,  .82f ,  .9f  ,   1f  ,   1f  ,  .92f ,  .7f  ,  .4f  ,   0  ),
            fan   = R( 2.1f , 2.2f  , 2.3f  , 2.3f  , 2.3f  , 2.2f  , 1.9f  , 1.4f  ,  .8f  , .35f ),
            tail  = R( .6f  ,  .7f  ,  .8f  ,  .9f  ,   1f  ,   1f  ,  .8f  ,  .5f  ,  .2f  ,   0  ),
            wings = R( .3f  ,  .4f  ,  .5f  ,  .6f  ,  .65f ,  .6f  ,  .5f  ,  .3f  ,  .1f  ,   0  ),
            legs  = R( .30f ,  .34f ,  .36f ,  .34f ,  .30f ,  .28f ,  .22f ,  .10f ,   0   ,   0  ),
            down  = R(  1f  ,   1f  ,   1f  ,   1f  ,   1f  ,   1f  ,  .85f ,  .5f  ,  .15f ,   0  ),
            lift  = R( .6f  ,  .7f  ,  .8f  ,  .8f  ,  .8f  ,  .7f  ,  .5f  ,  .3f  ,  .1f  ,   0  ),
            raise = R( .9f  ,  .8f  ,  .7f  ,  .6f  ,  .55f ,  .5f  ,  .4f  ,  .2f  ,   0   ,   0  ),
            pace  = 1.15f , sizes = R( .85f ) , brakesEarly = true , gazeDown = 60 , foldFrom = .2f , foldTo = .8f , raiseEnd = .4f , sways = .6f , sitFrom = .42f , sitTo = 1.0f ,
        } },
        { BirdLandingKind.DropIn , new BirdLandingShape {
            rear  = R( .42f ,  .82f ,   1f  ,   1f  ,  .95f ,  .88f ,  .72f ,  .5f  ,  .25f ,   0  ),
            fan   = R( .6f  ,  .9f  , 1.3f  , 1.2f  ,  .8f  ,  .55f ,  .45f ,  .4f  ,  .35f , .35f ),
            tail  = R(  0   ,  .55f ,   1f  ,   1f  ,  .9f  ,  .7f  ,  .5f  ,  .3f  ,  .1f  ,   0  ),
            wings = R( .1f  ,  .2f  ,  .6f  ,  .8f  ,  .5f  ,  .4f  ,  .3f  ,  .2f  ,   0   ,   0  ),
            legs  = R( .52f ,  .95f ,  .8f  ,  .35f ,  .08f ,   0   ,   0   ,   0   ,   0   ,   0  ),
            down  = R(  1f  ,   1f  ,  .95f ,  .6f  ,  .35f ,  .25f ,  .15f ,  .05f ,   0   ,   0  ),
            lift  = R( .3f  ,  .5f  ,  .7f  ,  .5f  ,  .3f  ,  .2f  ,  .1f  ,   0   ,   0   ,   0  ),
            raise = R(  1f  ,  .8f  ,  .3f  ,   0   ,  .2f  ,  .2f  ,  .1f  ,   0   ,   0   ,   0  ),
            pace  = 1.35f , sizes = R( 1f ) , gazeDown = 62 ,
            half = .5f , foldFrom = .02f , foldTo = .42f , dips = .25f , raiseEnd = .2f , sitFrom = .12f , sitTo = .6f , sways = .35f , shuffles = .6f ,
        } },
        { BirdLandingKind.Flutter , new BirdLandingShape {
            rear  = R( .74f ,  .9f  ,   1f  ,   1f  ,   1f  ,  .95f ,  .85f ,  .65f ,  .35f ,   0  ),
            fan   = R( 1.4f , 1.8f  ,   2f  ,   2f  , 1.8f  , 1.5f  , 1.1f  ,  .7f  ,  .45f , .35f ),
            tail  = R( .3f  ,  .8f  ,   1f  ,   1f  ,   1f  ,  .8f  ,  .5f  ,  .3f  ,  .1f  ,   0  ),
            wings = R( .2f  ,  .5f  ,  .8f  ,   1f  ,   1f  ,  .9f  ,  .7f  ,  .4f  ,  .1f  ,   0  ),
            legs  = R( .60f ,  .9f  ,   1f  ,  .7f  ,  .35f ,  .1f  ,   0   ,   0   ,   0   ,   0  ),
            lift  = R( .4f  ,  .6f  ,  .8f  ,  .8f  ,  .6f  ,  .4f  ,  .2f  ,  .1f  ,   0   ,   0  ),
            raise = R( .8f  ,  .6f  ,  .3f  ,  .2f  ,  .2f  ,  .2f  ,  .1f  ,   0   ,   0   ,   0  ),
            pace  = 1.7f , sizes = R( 1f ) , brakesEarly = true , drops = .6f , gazeDown = 55 ,
            half = .6f , foldFrom = 0 , foldTo = .24f , dips = 0 , raiseEnd = .1f , sitFrom = .08f , sitTo = .36f , sways = .3f , shuffles = .5f ,
        } },
        { BirdLandingKind.SetDown , new BirdLandingShape {
            rear  = R( .92f ,   1f  ,   1f  ,   1f  ,   1f  ,   1f  ,   1f  ,  .9f  ,  .6f  , .15f ),
            fan   = R( 1f   , 1.4f  , 1.6f  , 1.6f  , 1.5f  , 1.4f  , 1.2f  , 1f    ,  .7f  , .4f  ),
            tail  = R( .3f  ,  .7f  ,   1f  ,   1f  ,  .8f  ,  .6f  ,  .5f  ,  .5f  ,  .3f  ,   0  ),
            wings = R(  0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0  ),
            legs  = R( .30f ,  .5f  ,  .55f ,  .5f  ,  .4f  ,  .2f  ,   0   ,   0   ,   0   ,   0  ),
            down  = R(  1f  ,   1f  ,   1f  ,   1f  ,  .9f  ,  .5f  ,  .1f  ,   0   ,   0   ,   0  ),
            lift  = R(  0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0  ),
            raise = R(  0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0  ),
            pace  = 1.1f , sizes = R( .95f ) , brakesEarly = true , gazeDown = 40 ,
            half = .5f , foldFrom = 0 , foldTo = .19f , dips = 0 , sizeAfter = 0 , raiseEnd = .1f , sitFrom = .13f , sitTo = .36f , sways = .15f , shuffles = .7f ,
        } },
        { BirdLandingKind.LongLegs , new BirdLandingShape {
            rear  = R(  1f  ,  .98f ,  .86f ,  .72f ,  .56f ,  .42f ,  .32f ,  .22f ,  .1f  ,   0  ),
            fan   = R( 1.6f , 1.7f  , 1.7f  , 1.6f  , 1.4f  , 1.2f  ,  .9f  ,  .7f  ,  .5f  , .35f ),
            tail  = R( .6f  ,  .8f  ,   1f  ,   1f  ,  .8f  ,  .6f  ,  .4f  ,  .2f  ,  .1f  ,   0  ),
            wings = R(  1f  ,  .8f  ,  .4f  ,  .4f  ,  .6f  ,  .4f  ,  .1f  ,   0   ,   0   ,   0  ),
            legs  = R( .50f ,  .95f ,   1f  ,  .8f  ,  .4f  ,  .05f , -.1f  , -.2f  , -.2f  ,   0  ),
            down  = R(  1f  ,   1f  ,   1f  ,   1f  ,   1f  ,  .92f ,  .72f ,  .5f  ,  .25f ,   0  ),
            lift  = R( .6f  ,  .7f  ,  .8f  ,  .6f  ,  .4f  ,  .3f  ,  .2f  ,  .1f  ,   0   ,   0  ),
            raise = R(  1f  ,  .8f  ,  .4f  ,  .3f  ,  .5f  ,  .5f  ,  .4f  ,  .2f  ,   0   ,   0  ),
            neck  = R(  2f  , 1.95f , 1.8f  , 1.55f , 1.3f  , 1.1f  ,   1f  ,  .95f ,  .7f  ,   0  ),
            beats = R( 1.7f , .66f , .33f , 0 ) , sizes = R( 0 , .8f , 1 ) , glides = true , gazeDown = 6 ,
            half = .16f , flaps = 1 , flapFrom = .05f , flapTo = .46f , foldFrom = .80f , foldTo = 1.5f , dips = 0 , sizeAfter = 1 , raiseEnd = .8f ,
            sitFrom = 1.05f , sitTo = 1.7f , sways = .5f , shuffles = .8f ,
        } },
        { BirdLandingKind.RunOut  , Goose() },
        { BirdLandingKind.Whiffle , Goose() },
        { BirdLandingKind.Ski , Skier() },
        { BirdLandingKind.StallDrop , new BirdLandingShape {
            rear  = R( .72f ,  .9f  ,   1f  ,   1f  ,  .85f ,  .62f ,  .4f  ,  .24f ,  .12f , .05f ),
            fan   = R( 1.8f ,   2f  , 2.1f  , 2.1f  , 1.9f  , 1.6f  , 1.3f  , 1f    ,  .8f  , .5f  ),
            tail  = R( .6f  ,  .9f  ,   1f  ,   1f  ,  .9f  ,  .7f  ,  .5f  ,  .3f  ,  .2f  ,   0  ),
            wings = R( .4f  ,  .5f  ,  .8f  ,   1f  ,  .8f  ,  .5f  ,  .3f  ,  .1f  ,   0   ,   0  ),
            legs  = R( .55f ,  .9f  ,   1f  ,  .8f  ,  .5f  ,  .3f  ,  .15f ,  .05f ,   0   ,   0  ),
            down  = R(  1f  ,   1f  ,   1f  ,   1f  ,   1f  ,   1f  ,  .92f ,  .72f ,  .45f ,   0  ),
            lift  = R( .7f  ,  .9f  ,   1f  ,   1f  ,  .8f  ,  .5f  ,  .3f  ,  .2f  ,  .1f  ,   0  ),
            raise = R(  1f  ,  .9f  ,  .5f  ,  .3f  ,  .5f  ,  .6f  ,  .4f  ,  .2f  ,  .1f  ,   0  ),
            neck  = R( 1.5f , 1.3f  , 1f    , 1f    , 1f    , 1f    , 1f    , 1f    , 1f    ,   0  ),
            beats = R( 2.4f , .74f , .37f , 0 ) , sizes = R( 0 , .85f , 1 ) , glides = true , drops = 1 , gazeDown = 40 ,
            half = .24f , flaps = 1 , flapFrom = .30f , flapTo = .86f , foldFrom = .78f , foldTo = 1.35f , dips = 0 , sizeAfter = .55f , raiseEnd = .9f ,
            sitFrom = .98f , sitTo = 1.5f , sways = .6f ,
        } },
        { BirdLandingKind.Butterfly , new BirdLandingShape {
            rear  = R( .6f  ,  .8f  ,   1f  ,   1f  ,  .9f  ,  .8f  ,  .7f  ,  .6f  ,  .5f  , .3f  ),
            fan   = R( .4f  ,  .4f  ,  .4f  ,  .4f  ,  .4f  ,  .4f  ,  .4f  ,  .4f  ,  .4f  , .4f  ),
            tail  = R(  0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0  ),
            wings = R(  0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0  ),
            legs  = R( .20f ,  .3f  ,  .3f  ,  .3f  ,  .2f  ,  .1f  ,   0   ,   0   ,   0   ,   0  ),
            down  = R(  1f  ,   1f  ,   1f  ,   1f  ,  .7f  ,  .3f  ,   0   ,   0   ,   0   ,   0  ),
            lift  = R(  0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0  ),
            raise = R(  0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0  ),
            pace  = 1.35f , sizes = R( 1f ) , brakesEarly = true , gazeDown = 10 ,
            half = 0 , foldFrom = 0 , foldTo = .5f , dips = 0 , sizeAfter = .9f , raiseEnd = .1f , sitFrom = .02f , sitTo = .30f , sways = .5f , shuffles = 0 ,
        } },
    };

    private static BirdLandingShape Goose()
    {
        return new BirdLandingShape {
            rear  = R( .58f ,  .88f ,   1f  ,   1f  ,  .92f ,  .74f ,  .46f ,  .16f , -.06f ,   0  ),
            fan   = R( 1.7f ,   2f  , 2.1f  ,   2f  , 1.7f  , 1.3f  ,  .9f  ,  .6f  ,  .45f , .35f ),
            tail  = R( .7f  ,   1f  ,   1f  ,   1f  ,  .8f  ,  .6f  ,  .3f  ,  .1f  ,   0   ,   0  ),
            wings = R( .5f  ,  .6f  ,  .9f  ,   1f  ,  .8f  ,  .6f  ,  .4f  ,  .2f  ,   0   ,   0  ),
            legs  = R( .62f ,  .95f ,   1f  ,  .75f ,  .4f  ,  .1f  ,   0   ,   0   ,   0   ,   0  ),
            down  = R(  1f  ,   1f  ,   1f  ,   1f  ,  .95f ,  .8f  ,  .5f  ,  .2f  ,   0   ,   0  ),
            lift  = R( .4f  ,  .6f  ,  .8f  ,  .8f  ,  .6f  ,  .4f  ,  .2f  ,   0   ,   0   ,   0  ),
            raise = R(  1f  ,  .8f  ,  .3f  ,  .1f  ,  .3f  ,  .3f  ,  .1f  ,   0   ,   0   ,   0  ),
            tuck  = R(  0   ,   0   ,   0   ,   0   ,   0   ,   0   ,  .04f ,  .16f ,  .30f , .22f ),
            neck  = R( 1.1f , 1f    , 1f    , 1f    , 1f    , 1f    , 1f    , 1f    , 1f    ,   0  ),
            beats = R( 2.2f , .78f , .52f , .26f , 0 ) , sizes = R( 0 , .8f , .95f , 1 ) , glides = true , glideAt = .5f , glideSize = .55f , gazeDown = 12 ,
            half = .22f , flaps = 1 , flapFrom = .05f , flapTo = .42f , foldFrom = .55f , foldTo = 1.15f , dips = 0 , sizeAfter = .55f , raiseEnd = .7f ,
            sitFrom = .8f , sitTo = 1.4f , sways = .4f ,
        };
    }

    // From two mute swans on film and a study of mallards ( about 9 degrees down , 15 up as the feet touch , then two to
    // six metres on the feet ).
    private static BirdLandingShape Skier()
    {
        BirdLandingShape s = Goose();
        s.rear  = R( .50f ,  .54f ,  .56f ,  .54f ,  .48f ,  .42f ,  .34f ,  .24f ,  .12f ,   0  );
        s.fan   = R( 1.9f , 1.9f  , 1.8f  , 1.7f  , 1.5f  , 1.3f  , 1.1f  ,  .8f  ,  .55f , .35f );
        s.tail  = R( .8f  ,  .8f  ,  .8f  ,  .7f  ,  .6f  ,  .5f  ,  .35f ,  .2f  ,  .1f  ,   0  );
        s.wings = R( .3f  ,  .3f  ,  .3f  ,  .3f  ,  .3f  ,  .2f  ,  .1f  ,   0   ,   0   ,   0  );
        s.legs  = R( 1.12f , 1.18f , 1.18f , 1.08f ,  .9f  ,  .62f ,  .32f ,  .08f ,   0   ,   0  );
        s.down  = R(  1f  ,   1f  ,   1f  ,   1f  ,   1f  ,   1f  ,  .9f  ,  .62f ,  .3f  ,   0  );
        s.raise = R(  0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0   ,   0  );
        s.tuck  = null;
        s.neck  = R( 1.5f , 1.45f , 1.4f  , 1.3f  , 1.2f  , 1.1f  ,   1f  ,   1f  ,   1f  ,   0  );
        s.beats = R( 1.5f , 0 ); s.sizes = R( 0 , .5f ); s.glideAt = .46f; s.glideSize = .62f; s.gazeDown = 8;
        s.flaps = 1; s.flapFrom = .20f; s.flapTo = .62f; s.foldFrom = .70f; s.foldTo = 1.25f; s.sitFrom = .9f; s.sitTo = 1.5f; s.half = .05f;
        s.skis  = true;
        return s;
    }

    public static BirdLandingShape Of( BirdLandingKind kind ) { return All[kind]; }
}
