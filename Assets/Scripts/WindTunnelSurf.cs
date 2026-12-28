using UnityEngine;
using WrenUtils;

/*

    The Surf feel of a WindTunnel.

    Everything is a push you get once a physics step , so it's the same at any frame rate. Outside a tunnel ( and more than a
    few seconds after popping out of one ) this does nothing at all.

        the current     pushes you along till you're going Wind Speed , never slows you down if you're faster
        the bends       turn you with them , so whichever way you're pointing in the tunnel stays the way you're pointing in it
        hands off       it lines you up and holds you in. The more you use the sticks the more it lets go
        dive in         a kick for how squarely you dropped into it
        pop out         time in it fills up a pop , you get it as you cross the edge , whichever way you're flying
        come back       for a moment after , a small lean back towards it so the next dive is right there

*/
public partial class WindTunnel
{

    [Header( "Surf : riding it" )]
    [Tooltip( "How fast it carries you ( flying about on your own tops out around 35 )" )]
    public float windSpeed = 68;

    [Tooltip( "How fast it carries you with your wings tucked" )]
    public float tuckedWindSpeed = 72;

    [Tooltip( "How quickly it gets you up to that. Higher = more of a shove" )]
    public float catchUp = 1.5f;

    [Tooltip( "The most it ever pushes" )]
    public float maxPush = 45;

    [Tooltip( "How much its bends turn you with them. 1 = all the way , 0 = steer every bend yourself" )]
    [Range( 0 , 1 )] public float followBends = 1;

    [Tooltip( "Hands off the sticks : how fast it turns you to face down it ( degrees a second )" )]
    public float lineUp = 40;

    [Tooltip( "Hands off the sticks : how hard it keeps you from drifting out. Using the sticks lets go of it" )]
    public float hold = 14;

    [Tooltip( "Hands off the sticks : how much of your weight it carries while you're tucked , so you don't just fall out" )]
    [Range( 0 , 1 )] public float carryWeight = .85f;

    [Tooltip( "The wind's at least this wide ( radius ) , however thin the tunnel's drawn" )]
    public float thinnest = 6;


    [Header( "Surf : dive in , pop out" )]
    [Tooltip( "Speed you get for diving straight in ( less for sliding in sideways )" )]
    public float diveKick = 10;

    [Tooltip( "Speed you get for popping out , with a full one" )]
    public float popSpeed = 36;

    [Tooltip( "Seconds in the wind to fill up a pop ( through the middle. The edge fills slower )" )]
    public float popFillTime = .8f;

    [Tooltip( "Seconds the kick and the pop take to push you" )]
    public float popTime = .35f;

    [Tooltip( "Pops shrink to nothing as you get up to this , so a chain of them can't run away" )]
    public float popTopSpeed = 135;

    [Tooltip( "After a pop , how hard you lean back towards the tunnel" )]
    public float comeBack = 10;

    [Tooltip( "How long that lasts ( seconds )" )]
    public float comeBackTime = 2.5f;

    [Tooltip( "And how far from the edge it reaches ( meters ). Past half of it , it fades out" )]
    public float comeBackReach = 60;


    [Header( "Surf : what crossing the edge feels like" )]
    [Tooltip( "Empty = the boost sound" )]
    public AudioClip edgeSound;

    [Range( 0 , 1 )] public float edgeVolume = .6f;

    [Tooltip( "Controller rumble. 0 = none" )]
    [Range( 0 , 1 )] public float edgeRumble = .5f;

    [Tooltip( "How many skim particles a full pop throws off" )]
    public int edgeParticles = 60;


    // where you are , for anything that wants to show it
    [System.NonSerialized] public bool  riding;   // in the wind
    [System.NonSerialized] public float popReady; // how full your pop is , 0 to 1


    // where a spot is in the tunnel
    struct Spot
    {
        public float   along;   // baked points from the start
        public Vector3 center;
        public Vector3 forward;
        public float   radius;  // of the wind , there
        public Vector3 outward; // away from the center , length 1 ( or 0 right on it )
        public float   out01;   // 0 center , 1 edge , more past it
        public float   outside; // how far past the edge
        public bool    pastEnd;
    }

    const float turnLimit = 240; // degrees a second. ( the closest spot can jump , on a hairpin )

    bool    tracking; // last is from the step before this one
    Spot    last;
    float   sinceOut = 1000;
    float   kickLeft; // speed still to give , and how fast
    float   kickRate;


    void FixedUpdate()
    {
        if ( feel != Feel.Surf ) {
            Forget();
            return;
        }

        var wren = God.wren;
        var physics = wren != null ? wren.physics : null;

        // parked , landed , in a cutscene. ( pushes would pile up and go off all at once after )
        if ( physics == null || !wren.canMove || physics.onGround || physics.hovering || physics.rb.isKinematic ||
             curve == null || curve.bakedPoints == null || curve.bakedPoints.Length < 2 ) {
            Forget();
            return;
        }

        var experiments = wren.experiments;
        if ( experiments != null && experiments.flip != null && experiments.flip.flipping ) return; // it's flying the bird
        bool slowed = experiments != null && experiments.slowTime != null && experiments.slowTime.Slowed;

        Vector3 velocity = slowed ? experiments.slowTime.RealVelocity : physics.rb.velocity;
        var here = Find( physics.rb.position );
        var input = wren.input;

        float hands = Mathf.Max(
            new Vector2( input.leftX , input.leftY ).magnitude ,
            new Vector2( input.rightX , input.rightY ).magnitude );

        // teleported : start again
        float went = tracking ? Vector3.Distance( here.center , last.center ) : 0;
        if ( went > velocity.magnitude * Time.fixedDeltaTime * 4 + 5 ) Forget();

        Vector3 weight = physics.leftWingGravityForce + physics.rightWingGravityForce;

        Vector3 push = Surf( here , velocity , weight , hands , ( input.left2 + input.right2 ) / 2 , Time.fixedDeltaTime ,
            out Quaternion turn );

        // straight onto the rigidbody : physics.AddForce remembers where the bird was when you called it , and by the time that's
        // used it's a meter behind you , so every sideways push would also spin you
        physics.rb.AddForce( push , ForceMode.Acceleration );
        if ( turn != Quaternion.identity ) physics.rb.rotation = turn * physics.rb.rotation;
    }

    void OnDisable()
    {
        Forget();
    }

    void Forget()
    {
        tracking = false;
        riding = false;
        popReady = 0;
        kickLeft = 0;
        sinceOut = 1000;
    }


    // one physics step : what to add to your speed ( as an acceleration ) , and how much to turn you
    Vector3 Surf( Spot here , Vector3 velocity , Vector3 weight , float hands , float tuck , float dt , out Quaternion turn )
    {
        turn = Quaternion.identity;

        float speed = velocity.magnitude;
        float downIt = Vector3.Dot( velocity , here.forward );
        float outSpeed = Vector3.Dot( velocity , here.outward );

        float letGo = Smooth( .15f , .7f , hands );
        float inWind = here.pastEnd ? 0 : 1 - Smooth( .75f , 1.1f , here.out01 );


        // crossing the edge ( in and out are a little apart , so skating along it isn't in out in out )
        if ( !riding && !here.pastEnd && here.out01 < .95f ) {
            riding = true;
            popReady = 0;

            // only if you've really been out of it
            if ( sinceOut > .4f ) {
                float square = Mathf.Clamp01( -outSpeed / 15 ) * Mathf.Clamp01( ( popTopSpeed - speed ) / 20 );
                Kick( diveKick * square );
                if ( square > .15f ) Edge( square * .5f , .8f );
            }
        } else if ( riding && ( here.pastEnd || here.out01 > 1.05f ) ) {
            riding = false;
            sinceOut = 0;

            float pop = popReady * Mathf.Clamp01( ( popTopSpeed - speed ) / 20 );
            popReady = 0;

            if ( pop > .15f ) {
                Kick( popSpeed * pop );
                Edge( pop , 1.2f );
            }
        }

        if ( riding ) {
            // ( going down it , not across or up it )
            float with = Mathf.Clamp01( downIt / ( windSpeed * .4f ) );
            popReady = Mathf.Min( 1 , popReady + dt / Mathf.Max( .01f , popFillTime ) * with * Mathf.Lerp( 1 , .4f , here.out01 ) );
        } else {
            sinceOut += dt;
        }

        // just popped out : still with it a little
        float near = 1 - Smooth( .5f , 1 , here.outside / Mathf.Max( 1 , comeBackReach ) );
        float lean = riding || here.pastEnd || downIt < 0
            ? 0
            : near * Smooth( .2f , .6f , sinceOut ) * ( 1 - Smooth( comeBackTime * .7f , comeBackTime , sinceOut ) );
        lean *= 1 - letGo * Mathf.Clamp01( outSpeed / 15 ); // ( steering away : off you go )


        Vector3 push = Vector3.zero;

        // the current. ( flying into it it's only a headwind , it slows you down but you can still get through )
        float want = Mathf.Lerp( windSpeed , tuckedWindSpeed , tuck ) - downIt;
        float into = Smooth( 0 , .5f , -downIt / Mathf.Max( speed , .01f ) );
        float most = Mathf.Lerp( maxPush , maxPush * .25f * Mathf.Clamp01( ( -downIt - 15 ) / 20 ) , into );
        push += here.forward * Mathf.Clamp( want * catchUp , 0 , most ) * inWind;

        // the bends
        if ( tracking && dt > 0 ) {
            float with = Mathf.Max( inWind , lean ) * followBends;
            float bend = Mathf.Min( Vector3.Angle( last.forward , here.forward ) , turnLimit * dt ) * with;
            Vector3 axis = Vector3.Cross( last.forward , here.forward );

            if ( bend > .0001f && axis.sqrMagnitude > 1e-12f ) {
                turn = Quaternion.AngleAxis( bend , axis.normalized );
                push += ( turn * velocity - velocity ) / dt;
            }
        }

        // hands off
        float easy = inWind * ( 1 - letGo );

        if ( easy > 0 && dt > 0 ) {
            if ( downIt > 0 ) {
                push += ( Vector3.RotateTowards( velocity , here.forward * speed , lineUp * Mathf.Deg2Rad * dt * easy , 0 ) - velocity ) / dt;
            }

            // ( the middle's free , it only starts past half way out )
            float drift = Mathf.Max( 0 , outSpeed ) * 2 * Mathf.Clamp01( here.out01 * 2 - .5f );
            push -= here.outward * Mathf.Min( hold , hold * Smooth( .5f , 1 , here.out01 ) + drift ) * easy;
            push -= weight * carryWeight * easy;
        }

        push -= here.outward * comeBack * lean;

        // the kick , the way you're going
        if ( kickLeft > 0 && dt > 0 && speed > .01f ) {
            float now = Mathf.Min( kickLeft , kickRate * dt );
            kickLeft -= now;
            push += velocity / speed * now / dt;
        }

        last = here;
        tracking = true;
        return push;
    }


    void Kick( float speed )
    {
        kickLeft += speed;
        kickRate = kickLeft / Mathf.Max( .02f , popTime );
    }


    void Edge( float amount , float pitch )
    {
        var clip = edgeSound != null ? edgeSound : God.sounds.boostClip;
        if ( clip != null ) God.audio.Play( clip , pitch , edgeVolume * amount );

        if ( edgeRumble > 0 ) God.input.SetVibration( 0 , edgeRumble * amount , .1f + .15f * amount );

        var particles = God.feedbackSystems != null ? God.feedbackSystems.skimParticles : null;
        if ( particles != null ) {
            particles.transform.position = God.wren.transform.position;
            particles.Emit( Mathf.RoundToInt( edgeParticles * amount ) );
        }
    }


    // the closest spot on the curve , smoothly between its baked points
    Spot Find( Vector3 pos )
    {
        var points = curve.bakedPoints;
        int count = points.Length;

        int closest = 0;
        float closestDist = float.MaxValue;
        for ( int i = 0; i < count; i++ ) {
            float d = ( points[i] - pos ).sqrMagnitude;
            if ( d < closestDist ) {
                closestDist = d;
                closest = i;
            }
        }

        // the piece before it or the one after , whichever's closer
        var s = new Spot();
        closestDist = float.MaxValue;
        for ( int i = Mathf.Max( 0 , closest - 1 ); i <= Mathf.Min( count - 2 , closest ); i++ ) {
            Vector3 piece = points[i + 1] - points[i];
            float t = Vector3.Dot( pos - points[i] , piece ) / Mathf.Max( piece.sqrMagnitude , 1e-9f );
            float clamped = Mathf.Clamp01( t );
            float d = ( points[i] + piece * clamped - pos ).sqrMagnitude;

            if ( d < closestDist ) {
                closestDist = d;
                s.along = i + clamped;
                s.pastEnd = !curve.closed && ( i == 0 && t < 0 || i == count - 2 && t > 1 );
            }
        }

        int a = Mathf.Min( (int)s.along , count - 2 );
        float between = s.along - a;

        s.center = Vector3.Lerp( points[a] , points[a + 1] , between );
        s.forward = Vector3.Lerp( curve.bakedDirections[a] , curve.bakedDirections[a + 1] , between ).normalized;
        s.radius = Mathf.Max( thinnest , Mathf.Lerp( curve.bakedWidths[a] , curve.bakedWidths[a + 1] , between ) , .01f );

        Vector3 off = pos - s.center;
        off -= s.forward * Vector3.Dot( off , s.forward );
        float r = off.magnitude;

        s.outward = r > .001f ? off / r : Vector3.zero;
        s.out01 = r / s.radius;
        s.outside = Mathf.Max( 0 , r - s.radius );

        closestPos = s.center; // ( the gizmo's )
        return s;
    }


    static float Smooth( float from , float to , float v )
    {
        v = Mathf.Clamp01( ( v - from ) / ( to - from ) );
        return v * v * ( 3 - 2 * v );
    }


    // for the ping's arrows : how hard it blows from outside edge ( -1 ) to edge ( 0 ) to centre ( 1 ) , as x along it , y in ,
    // z how many radiuses outside the edge it reaches
    public Vector3 WindAcross( float v )
    {
        if ( feel == Feel.Old ) {
            return new Vector3(
                forwardsForceCurve.Evaluate( v ) * tunnelForwardForce * tuckForwardForceMultiplier ,
                inwardsForceCurve.Evaluate( v ) * tunnelInForce * tuckInForceMultiplier ,
                outerRange );
        }

        return new Vector3( windSpeed * .5f * ( 1 - Smooth( .75f , 1.1f , 1 - v ) ) , 0 , 1 );
    }

}
