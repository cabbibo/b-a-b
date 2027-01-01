using UnityEngine;
using WrenUtils;

/*

    Targeting , and the experimental abilities : wake , flip , slow time.

    Targeting's a real ability now ( WrenCanDo > Targeting ) : City Ruins gives it to you and teaches it , and it's saved.
    Switch the others on in WrenCanDo > Experimental ( also in the Game State window ). They aren't saved and no tutorial
    knows about them. All off , this does nothing at all.

    This part reads the buttons and keeps the four in order. Each one's own settings are on its own component :
    WrenTargetingSystem , WrenWake , WrenFlip , WrenSlowTime.

    Both thumbs live on the sticks and the shoulders + stick clicks are taken. So targeting is the only one you hold ( aim with
    the other stick , let go to lock on ). The rest you just press : your thumb goes back and they carry on by themselves.
    Out of the box :

        D-Up      hold       : targeting
                  tap        : let go of what you've targeted. With nothing targeted : flip , or the old call if only that's on
        D-Right   tap        : magnetize , like always
                  double tap : slow time             press a beat longer : start / stop a wake

*/
public class WrenExperiments : MonoBehaviour
{
    public enum Button
    {
        None , DUp , DDown , DLeft , DRight , Triangle , Square , Circle , X , L1 , R1 , L3 , R3
    }

    public enum Press
    {
        Tap , ABeatLonger , DoubleTap
    }

    [System.Serializable]
    public class Binding
    {
        public Button button;
        public Press  press;

        public Binding( Button button , Press press )
        {
            this.button = button;
            this.press = press;
        }
    }

    public Wren wren;

    // The D-pad shares : what's already on a direction moves out of the way ( see AbilityPressed ). On any other button , what's
    // there already happens as well.
    [Header( "Buttons ( the D-pad shares nicely , anywhere else you get both )" )]
    [Tooltip( "Held. You aim with the stick on the other side from it" )]
    public Button  targetingButton = Button.DUp;
    public Binding slowTimeButton  = new( Button.DRight , Press.DoubleTap );
    public Binding flipButton      = new( Button.DUp , Press.Tap );
    public Binding wakeButton      = new( Button.DRight , Press.ABeatLonger );

    [Tooltip( "How long 'a beat longer' is ( seconds )" )]
    public float beat = .2f;

    [Tooltip( "The second tap of a double tap has to come within this ( seconds )" )]
    public float doubleTap = .35f;

    [System.NonSerialized] public WrenTargetingSystem targeting;
    [System.NonSerialized] public WrenWake            wake;
    [System.NonSerialized] public WrenFlip            flip;
    [System.NonSerialized] public WrenSlowTime        slowTime;

    // what each button did this frame
    class State
    {
        public bool  down;
        public bool  pressed;
        public bool  released;
        public bool  tapped;     // let go before a beat
        public bool  beatPassed; // the moment it's been down a beat
        public bool  doubled;    // the second press of a double tap
        public bool  second;     // this press is that second one , it's nothing else till it's let go
        public float heldFor;
        public float sinceTap = 1000;
    }

    bool tapUsed; // this frame's tap of targeting's button let go of something , so it isn't also a flip or a call

    readonly State[] states = new State[System.Enum.GetValues( typeof( Button ) ).Length];


    void Awake()
    {
        for ( int i = 0; i < states.Length; i++ ) {
            states[i] = new State();
        }

        if ( wren == null ) wren = GetComponent<Wren>();

        targeting = GetComponent<WrenTargetingSystem>();
        wake = GetComponent<WrenWake>();
        flip = GetComponent<WrenFlip>();
        slowTime = GetComponent<WrenSlowTime>();
    }


    bool TargetingOn => targeting != null && targeting.isActiveAndEnabled && God.wrenCanDo.targeting;
    bool WakeOn      => wake != null && wake.isActiveAndEnabled && God.wrenCanDo.wake;
    bool FlipOn      => flip != null && flip.isActiveAndEnabled && God.wrenCanDo.flip;
    bool SlowTimeOn  => slowTime != null && slowTime.isActiveAndEnabled && God.wrenCanDo.slowTime;


    // local bird only , from Wren.Update , before it looks at its own buttons. allowed = you could use an ability right now
    public void ReadButtons( bool allowed )
    {
        tapUsed = false;

        for ( int i = 1; i < states.Length; i++ ) {
            if ( allowed ) Read( states[i] , Down( (Button)i ) );
            else Ignore( states[i] , Down( (Button)i ) );
        }

        if ( !allowed ) {
            return;
        }

        bool inAir = !wren.physics.onGround;

        if ( TargetingOn ) {
            var s = states[(int)targetingButton];
            if ( s.beatPassed && !( s.second && DoubleTapOn( targetingButton ) ) ) targeting.Open( OnTheLeft( targetingButton ) );
            if ( s.released ) targeting.LetGo();
            if ( Tapped( targetingButton ) ) tapUsed = targeting.Tap();
        }

        if ( FlipOn && inAir && Fired( flipButton ) && !( tapUsed && flipButton.button == targetingButton ) ) flip.Flip();
        if ( WakeOn && inAir && Fired( wakeButton ) ) wake.Toggle();

        if ( SlowTimeOn && inAir && Fired( slowTimeButton ) ) {
            slowTime.Toggle();

            // the first tap of the two let go of what you had , get it back
            if ( TargetingOn && slowTimeButton.press == Press.DoubleTap && slowTimeButton.button == targetingButton ) targeting.TakeBack();
        }
    }


    void Read( State s , bool down )
    {
        s.pressed = down && !s.down;
        s.released = !down && s.down;
        s.tapped = s.released && s.heldFor < beat;
        s.sinceTap = s.tapped && !s.second ? 0 : s.sinceTap + Time.unscaledDeltaTime;

        s.doubled = s.pressed && s.sinceTap < doubleTap;
        if ( s.pressed ) s.second = s.doubled;

        float before = s.pressed ? 0 : s.heldFor;
        if ( s.pressed ) s.heldFor = 0;
        if ( down ) s.heldFor += Time.unscaledDeltaTime;

        s.beatPassed = down && before < beat && s.heldFor >= beat;
        s.down = down;
    }


    // in a menu , a cut scene : nothing counts , and a button still down when you come back isn't a new press
    static void Ignore( State s , bool down )
    {
        s.pressed = s.released = s.tapped = s.beatPassed = s.doubled = s.second = false;
        s.down = down;
        s.heldFor = s.sinceTap = 1000;
    }


    // A tap goes off the moment you press , unless something's waiting on a long press of the same button. Then it has to see
    // which one you meant , so it goes off when you let go.
    bool Fired( Binding b )
    {
        var s = states[(int)b.button];

        switch (b.press) {
            case Press.ABeatLonger: return s.beatPassed && !( s.second && DoubleTapOn( b.button ) );
            case Press.DoubleTap:   return s.doubled;
            default:                return Tapped( b.button );
        }
    }

    bool Tapped( Button b )
    {
        var s = states[(int)b];
        if ( DoubleTapOn( b ) && s.second ) return false; // ( that's the double tap's )
        return LongPressOn( b ) ? s.tapped : s.pressed;
    }

    bool LongPressOn( Button b ) => On( b , Press.ABeatLonger ) || ( TargetingOn && targetingButton == b );
    bool DoubleTapOn( Button b ) => On( b , Press.DoubleTap );

    bool On( Button b , Press p )
    {
        return ( SlowTimeOn && Is( slowTimeButton , b , p ) ) ||
               ( WakeOn && Is( wakeButton , b , p ) ) ||
               ( FlipOn && Is( flipButton , b , p ) );
    }

    static bool Is( Binding binding , Button b , Press p ) => binding.button == b && binding.press == p;

    static bool OnTheLeft( Button b )
    {
        return b == Button.DUp || b == Button.DDown || b == Button.DLeft || b == Button.DRight || b == Button.L1 || b == Button.L3;
    }


    // Wren asks this about the ability already on a D-pad direction. Nothing experimental on it : exactly what it was.
    // An experiment on its tap takes the button , the ability's back when that's off again.
    public bool AbilityPressed( Button b , bool pressed )
    {
        if ( On( b , Press.Tap ) || ( tapUsed && b == targetingButton ) ) return false;
        return LongPressOn( b ) || DoubleTapOn( b ) ? Tapped( b ) : pressed;
    }


    bool Down( Button b )
    {
        var i = wren.input;

        switch (b) {
            case Button.DUp:      return i.dUp > .5f && !CaptureRig.ClaimsDUp; // ( the Capture window's while it's open )
            case Button.DRight:   return i.dRight > .5f && !CaptureRig.ClaimsDRight;
            case Button.DDown:    return i.dDown > .5f;
            case Button.DLeft:    return i.dLeft > .5f;
            case Button.Triangle: return i.triangle > .5f;
            case Button.Square:   return i.square > .5f;
            case Button.Circle:   return i.circle > .5f;
            case Button.X:        return i.ex > .5f;
            case Button.L1:       return i.left1 > .5f;
            case Button.R1:       return i.right1 > .5f;
            case Button.L3:       return i.left3 > .5f;
            case Button.R3:       return i.right3 > .5f;
            default:              return false;
        }
    }


    bool flippedThisStep;

    // Local bird only , around WrenPhysics.UpdatePhysics. False = something here is flying the bird this step.
    public bool BeforePhysics()
    {
        flippedThisStep = flip != null && flip.flipping;

        if ( slowTime != null ) slowTime.GiveBackSpeed();
        if ( !FrameRate.After && TargetingOn && !flippedThisStep ) targeting.Help( Time.fixedDeltaTime );
        if ( God.wrenCanDo.wake && wake != null && !wren.physics.onGround ) WrenWake.CarryInWakes( wren , wake );


        if ( flippedThisStep ) {
            flip.Step( Time.fixedDeltaTime );
            return false;
        }

        return true;
    }

    public void AfterPhysics()
    {
        if ( FrameRate.After && TargetingOn && !flippedThisStep ) targeting.Help( Time.fixedDeltaTime );
        if ( slowTime != null ) slowTime.TakeSpeed( Time.fixedDeltaTime );
    }


    // hover , rewind , crashing : they set the bird's speed themselves , so it needs its real one back first
    public void StopMoving()
    {
        if ( flip != null ) flip.Cancel();
        if ( slowTime != null ) slowTime.StopNow();
    }
}
