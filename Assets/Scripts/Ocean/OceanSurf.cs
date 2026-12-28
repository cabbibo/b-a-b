using UnityEngine;
using WrenUtils;
// ( just these : Crest has a [Range] of its own )
using OceanRenderer = Crest.OceanRenderer;
using ShapeFFT = Crest.ShapeFFT;

/*

    Riding the sea

    Get close to the water with your wings flat to it and going the way the waves go , and the wave
    carries you : it holds you just off the surface , lifts you as it rises , and pushes you hardest
    down its front .

    Duck under for a moment and you pop out faster ( PopBoost ) . Ride , duck , pop , ride is the
    fastest way across .

    WrenPhysics.OceanForces asks this for its forces . Untick On to go back to the old ones and compare .

    Everything pushes at the middle of the bird , so waves never roll or twist you .

*/
public class OceanSurf : MonoBehaviour
{

    [Tooltip( "Off = the old ocean forces , exactly as they were" )]
    public bool on = true;


    [Header( "Riding" )]
    [Tooltip( "How high above the water you start to feel it , metres" )]
    public float feelHeight = 16;

    [Tooltip( "Push forward when you're really on a wave" )]
    public float surfPush = 24;

    [Tooltip( "How much of that you get between waves ( the front of a wave gives all of it )" )]
    [Range( 0 , 1 )] public float pushBetweenWaves = .3f;

    [Tooltip( "How steep the front has to be for the full push . .3 = about 17 degrees" )]
    public float fullPushSlope = .3f;

    [Tooltip( "Fastest a wave can take you , times your normal top speed" )]
    public float surfTopSpeed = 1.4f;

    [Tooltip( "How flat to the water your wings have to be : nothing below x , all of it above y . 1 = perfectly flat , .87 = 30 degrees off" )]
    public Vector2 wingsFlat = new Vector2( .75f , .96f );

    [Tooltip( "How much you have to be going its way : nothing below x , all of it above y . 0 = across it , 1 = straight along" )]
    public Vector2 withTheWave = new Vector2( 0 , .75f );

    [Tooltip( "Seconds for a wave to catch you" )]
    public float catchTime = .35f;

    [Tooltip( "Seconds for it to let you go" )]
    public float letGoTime = .7f;


    [Header( "Wind off the water" )]
    [Tooltip( "A steady push the way the waves are going , when you're not going against them" )]
    public float seaWind = 1;


    [Header( "The cushion" )]
    [Tooltip( "The height it holds you at , metres" )]
    public float rideHeight = 2.6f;

    [Tooltip( "How hard it holds you there" )]
    public float cushion = 10;

    [Tooltip( "How closely you go up and down with the wave" )]
    public float rideTheHeave = 6;

    [Tooltip( "The most it can lift you with" )]
    public float mostLift = 60;

    [Tooltip( "How much it pulls you back down when you drift up off a wave ( 0 = not at all )" )]
    [Range( 0 , 1 )] public float stickToTheWave = .3f;

    [Tooltip( "Push both sticks this far down and the cushion gives way and lets you dive" )]
    [Range( 0 , 1 )] public float stickToDive = .6f;


    [Header( "Diving under" )]
    [Tooltip( "How much speed the water takes each second , wings open . The old one was .5" )]
    public float waterDrag = .2f;

    [Tooltip( "And with your wings tucked" )]
    public float waterDragTucked = .06f;

    [Tooltip( "How much speed hitting the water costs ( .05 = 5% )" )]
    [Range( 0 , 1 )] public float hitCost = .03f;

    [Tooltip( "The most the water can float you up with" )]
    public float mostFloat = 12;

    [Tooltip( "How quickly the water curves you back up when your wings are open , without costing speed ( radians a second )" )]
    public float dolphinArc = 3;

    [Tooltip( "How steeply it aims you out . .4 = about 24 degrees" )]
    [Range( 0 , 1 )] public float leaveClimb = .42f;

    [Tooltip( "How much of your weight the water takes when you're tucked" )]
    [Range( 0 , 1 )] public float waterCarriesYou = .8f;

    public PopBoost pop = new PopBoost();

    [Tooltip( "Leaving through the front of a wave is worth this much more" )]
    public float popOffTheFront = .35f;

    [Tooltip( "0 = you leave the way you're pointing , 1 = you shoot out flat along the water" )]
    [Range( 0 , 1 )] public float popFlat = .55f;

    [Tooltip( "Fastest a pop can take you , times your normal top speed" )]
    public float popTopSpeed = 2;


    [Header( "Reading the waves" )]
    [Tooltip( "Seconds of sea it remembers when it works out which way the waves are going" )]
    public float waveMemory = 3;


    // WHAT'S HAPPENING ( for sound , particles and debugging )

    [Header( "Data" )]
    [Tooltip( "0 = not on a wave , 1 = really on one" )]
    public float riding;
    public bool    under;
    public float   depth;
    public Vector3 waveDirection; // flat
    public float   waveSpeed;
    public float   front;         // 0 - 1 , how much you're on the front of a wave
    public float   seaLift;       // how fast the sea itself is going up here

    // where , how fast you were going , how hard you hit ( metres a second into the water )
    public System.Action<Vector3 , Vector3 , float> OnDive;
    // where , how fast you were going , what the pop's worth ( metres a second )
    public System.Action<Vector3 , Vector3 , float> OnPop;


    Vector2       seen;
    float         seenAmount;
    OceanRenderer sea;
    Vector3       lastPosition;
    bool          started;
    float         popClimb;

    float   lastWater;
    float   waterRise; // how fast the water under you is coming up , with you moving over it
    float   crossing;  // how much of that is you moving
    Vector2 smoothSlope;


    // WrenPhysics calls this once a physics step
    public Vector3 Forces( WrenPhysics bird , OceanInfoManager water )
    {
        float dt = Time.fixedDeltaTime;

        if ( !water.hasOcean ) {
            Forget();
            return Vector3.zero;
        }

        if ( sea != OceanRenderer.Instance ) {
            Forget();
            sea       = OceanRenderer.Instance;
            lastWater = water.height;
            StartFromTheScene();
        }

        Vector3 position = bird.rb.position;
        Vector3 vel      = bird.rb.velocity;
        float   speed    = vel.magnitude;

        // moved by something that isn't flying ( a warp , a rewind ) : that's not a dive or a pop
        if ( started && ( position - lastPosition ).magnitude > speed * dt * 3 + 5 ) {
            under     = position.y < water.height;
            riding    = waterRise = crossing = 0;
            lastWater = water.height;
            pop.Clear();
        }

        lastPosition = position;

        // ( a little gap between going in and coming out , so sitting right on the surface doesn't flicker )
        float height = position.y - water.height;
        bool  wasUnder = under;
        under   = started ? ( under ? height < .15f : height < 0 ) : height < 0;
        started = true;
        depth   = under ? Mathf.Max( -height , 0 ) : 0;


        Vector3 force = Vector3.zero;

        ReadTheWaves( water , vel , height , dt );

        if ( under ) {
            if ( !wasUnder ) {
                pop.Enter();
                force -= vel * hitCost / dt;
                OnDive?.Invoke( position , vel , Mathf.Max( waterRise - vel.y , 0 ) );
            }

            pop.Inside( depth , dt );
            force += InTheWater( bird , vel );
        } else {
            if ( wasUnder ) {
                popClimb   = speed > .1f ? Mathf.Clamp01( vel.y / speed ) * ( 1 - popFlat ) : 0;
                float gain = pop.Leave( 1 + popOffTheFront * front , speed , bird.maxSpeed * popTopSpeed );
                OnPop?.Invoke( position , vel , gain );
            }

            force += OnTheWater( bird , water , vel , speed , height , dt );
        }

        force += PopPush( vel , speed , dt );

        return force;
    }


    Vector3 OnTheWater( WrenPhysics bird , OceanInfoManager water , Vector3 vel , float speed , float height , float dt )
    {
        // how close
        float near = 1 - Mathf.Clamp01( height / feelHeight );
        near = near * near * ( 3 - 2 * near );

        // wings along the surface
        float flat = ( Vector3.Dot( bird.leftWing.up , water.leftWingNormal ) + Vector3.Dot( bird.rightWing.up , water.rightWingNormal ) ) / 2;
        flat = Mathf.SmoothStep( 0 , 1 , Mathf.InverseLerp( wingsFlat.x , wingsFlat.y , flat ) );

        // asking to go in
        float tuck  = ( bird.tuckAmountL + bird.tuckAmountR ) / 2;
        float stick = ( bird.twistValL + bird.twistValR ) / 2 / Mathf.Max( bird.fastestTwistAngle , 1 );
        float dive  = Mathf.Max( Mathf.Clamp01( tuck * 1.5f ) , Mathf.SmoothStep( 0 , 1 , Mathf.InverseLerp( stickToDive * .4f , stickToDive , stick ) ) );

        // going its way
        Vector3 heading = new Vector3( vel.x , 0 , vel.z ).normalized;
        float   with    = Mathf.SmoothStep( 0 , 1 , Mathf.InverseLerp( withTheWave.x , withTheWave.y , Vector3.Dot( heading , waveDirection ) ) );

        float target = near * flat * with * ( 1 - tuck );
        riding += ( target - riding ) * ( 1 - Mathf.Exp( -dt / Mathf.Max( target > riding ? catchTime : letGoTime , .001f ) ) );


        Vector3 force = waveDirection * seaWind * near * with;

        // the push , along the surface , running out as you get to its top speed
        float   top     = Mathf.Max( bird.maxSpeed * surfTopSpeed , 1 );
        float   room    = Mathf.Clamp01( ( top - speed ) / ( top * .25f ) );
        Vector3 along   = Vector3.ProjectOnPlane( heading , water.normal ).normalized;
        force += along * surfPush * riding * room * Mathf.Lerp( pushBetweenWaves , 1 , front );

        // the cushion : the water coming up at you lifts you before you touch it
        float hold  = Mathf.Clamp01( 2 - height / rideHeight * .5f ) * Mathf.Lerp( .35f , 1 , flat ) * ( 1 - dive );
        float lift  = cushion * ( rideHeight - height ) + rideTheHeave * ( waterRise - vel.y );
        if ( lift < 0 ) lift *= stickToTheWave * riding;
        force += Vector3.up * Mathf.Clamp( lift , -mostLift * .25f , mostLift ) * hold;

        return force;
    }


    Vector3 InTheWater( WrenPhysics bird , Vector3 vel )
    {
        riding = 0;

        Vector3 force = Vector3.zero;

        float tuck = ( bird.tuckAmountL + bird.tuckAmountR ) / 2;

        // ( float uses the numbers you already had : oceanBoyancyForce )
        float up = Mathf.Min( bird.oceanBoyancyForceMultiplier * depth / Mathf.Max( bird.oceanBoyancyForceMaxHeight , .01f ) , mostFloat );

        // tucking makes you heavy in the air . In here the water carries most of that , or you'd never come back up
        up -= ( bird.leftWingGravityForce.y + bird.rightWingGravityForce.y ) * waterCarriesYou;

        // the arc of a dolphin : with your wings open the water turns you up and out without slowing you
        // down . Stay tucked to stay under
        float speed = vel.magnitude;
        if ( speed > .1f ) {
            Vector3 going = vel / speed;
            Vector3 upish = Vector3.ProjectOnPlane( Vector3.up , going );
            float   left  = Mathf.Clamp01( ( leaveClimb - going.y ) / .3f ); // done turning once you're climbing this much
            force += upish.normalized * speed * dolphinArc * left * ( 1 - tuck );
        }

        return force + Vector3.up * up - vel * Mathf.Lerp( waterDrag , waterDragTucked , tuck );
    }


    Vector3 PopPush( Vector3 vel , float speed , float dt )
    {
        float sinceLeft = pop.sinceLeft;
        float push      = pop.Push( dt );
        if ( push <= 0 || under || speed < .1f ) return Vector3.zero;

        Vector3 going = vel / speed;
        if ( going.y <= popClimb ) return going * push;

        // turn towards the flatter way without losing any speed , then push
        Vector3 flatter = new Vector3( going.x , 0 , going.z ).normalized * Mathf.Sqrt( 1 - popClimb * popClimb ) + Vector3.up * popClimb;
        Vector3 to      = Vector3.Slerp( going , flatter , dt / Mathf.Max( pop.over - sinceLeft , dt ) );
        return ( to - going ) * speed / dt + to * push;
    }


    /*

        Which way are the waves going ?

        All you can see is the water under you going up and down while you fly over it , and most of that
        is you crossing the waves . Take that part out and what's left is the sea itself going up and down .
        Up in front of a slope and down behind it means the slope's moving : over a few seconds that adds up to
        the way the waves are going and how fast .

    */
    void ReadTheWaves( OceanInfoManager water , Vector3 vel , float height , float dt )
    {
        Vector3 n = water.normal;
        if ( n.y < .1f ) return;

        // ( the water's height arrives once a frame and the bird moves once a physics step , so one step's
        // change on its own is jumpy . Everything here gets smoothed by the same amount , so it still lines up )
        float ease   = 1 - Mathf.Exp( -dt / .06f );
        var   slope  = new Vector2( -n.x / n.y , -n.z / n.y );
        float change = Mathf.Clamp( ( water.height - lastWater ) / dt , -80 , 80 );
        lastWater    = water.height;

        waterRise   += ( change - waterRise ) * ease;
        crossing    += ( Vector2.Dot( slope , new Vector2( vel.x , vel.z ) ) - crossing ) * ease;
        smoothSlope += ( slope - smoothSlope ) * ease;
        seaLift      = waterRise - crossing;

        float keep = Mathf.Exp( -dt / Mathf.Max( waveMemory , .01f ) );
        seen       = seen * keep - smoothSlope * ( waterRise - crossing ) * dt;
        seenAmount = seenAmount * keep + smoothSlope.sqrMagnitude * dt;

        Vector2 travel = seenAmount > .000001f ? seen / seenAmount : Vector2.zero;
        waveSpeed = travel.magnitude;
        if ( waveSpeed > .1f ) waveDirection = new Vector3( travel.x , 0 , travel.y ) / waveSpeed;

        float steep = -( slope.x * waveDirection.x + slope.y * waveDirection.z );
        front += ( Mathf.SmoothStep( 0 , 1 , ( steep + .05f ) / Mathf.Max( fullPushSlope , .01f ) ) - front ) * ( 1 - Mathf.Exp( -dt / .12f ) );
    }

    // so it doesn't have to guess for the first few seconds
    void StartFromTheScene()
    {
        foreach ( var waves in FindObjectsByType<ShapeFFT>( FindObjectsSortMode.None ) ) {
            // ( rivers and lakes have a spline . The sea doesn't )
            if ( waves.GetComponent<Crest.Spline.Spline>() != null ) continue;

            Vector2 way   = waves.PrimaryWaveDirection;
            waveDirection = new Vector3( way.x , 0 , way.y );
            seen          = way * 30 * .02f;
            seenAmount    = .02f;
            return;
        }
    }

    void Forget()
    {
        sea        = null;
        seen       = Vector2.zero;
        seenAmount = 0;
        waveSpeed  = riding = front = depth = waterRise = crossing = seaLift = 0;
        smoothSlope = Vector2.zero;
        waveDirection = Vector3.zero;
        under      = started = false;
        pop.Clear();
    }

    void OnDisable()
    {
        Forget();
    }

}
