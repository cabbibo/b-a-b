using System.Collections.Generic;
using UnityEngine;

// The body's half of a take-off that BirdLaunch flies. It gets down over its feet with the wings going up behind it ,
// the ankles open last , the feet hang on until the legs are dead straight , trail , and only then are put away.
// Runners go two steps to every wingbeat , each foot staying where it was put while the bird goes over it.
// Taken from film: a grey heron's whole hop , a Laysan albatross running off the sea , a condor's first beats , and
// from studies of finches , doves , geese and ducks.
public partial class BirdBody
{
    // What it sits on. Give it one if it only ever stood there: a take-off wants to know what it runs or jumps from.
    public BirdPerch On { get { return _on; } set { if ( _on == value ) return; if ( _on != null ) _on.sitting.Remove( this ); _on = value; if ( _on != null ) { if ( !_on.sitting.Contains( this ) ) _on.sitting.Add( this ); _stance = _on.Hold( DrawnPosition ); } } }

    // What its feet and breast do to the water. Whoever draws water empties this list.
    public struct Splash { public Vector3 at , way; public float size; }        // size 1 = one running foot of a bird this big
    public readonly List<Splash> splashes = new List<Splash>();
    private void Wet( Vector3 at , Vector3 way , float size ) { if ( splashes.Count < 24 ) splashes.Add( new Splash { at = at , way = way , size = size } ); }

    private BirdLaunch _off;
    private float _gaitWas , _late0 , _late1 , _nod;

    private bool Depart( float dt )
    {
        BirdLaunch L = _pose.launch;
        if ( L == null ) { if ( _off != null ) Departed(); return false; }
        if ( L != _off ) Departing( L );
        BirdSpeciesSO s = species; float size = Half , c = L.Ready , u = L.Thrust , air = L.Air , effort = _pose.effort;
        BirdTakeOffKind kind = L.Kind; bool runs = kind == BirdTakeOffKind.Run , up = air >= 0;
        const float D = Mathf.Deg2Rad;
        _clock += dt; StepMood( false , dt );
        float light = 1 / Mathf.Sqrt( Mathf.Clamp( size , .1f , 2 ) );             // small ones are quick about everything
        Vector3 v = _pose.velocity; float climb = v.sqrMagnitude > .01f ? Mathf.Asin( Mathf.Clamp( v.y / v.magnitude , -1 , 1 ) ) * Mathf.Rad2Deg : 0;

        // ── the body: down , then along the push , then over into flight ──
        float pitch , stand0 = s.standing.upright;
        if      ( kind == BirdTakeOffKind.Spring ) pitch = !up ? Mathf.Lerp( Mathf.Lerp( stand0 , stand0 * .35f , Mathf.SmoothStep( 0 , 1 , c * 1.4f ) ) , 58 , u ) : Mathf.Lerp( 62 , 5 , Mathf.SmoothStep( 0 , 1 , ( air - .12f ) / .95f ) );
        else if ( kind == BirdTakeOffKind.Leap )   pitch = !up ? Mathf.Lerp( Mathf.Lerp( stand0 , stand0 * .38f , Mathf.SmoothStep( 0 , 1 , c * 1.4f ) ) , 34 , u ) : Mathf.Lerp( 34 , 3 , Mathf.SmoothStep( 0 , 1 , air / .8f ) );
        else if ( kind == BirdTakeOffKind.Drop )   pitch = !up ? Mathf.Lerp( Mathf.Lerp( stand0 , stand0 * .2f - 14 , Mathf.SmoothStep( 0 , 1 , c * 1.2f ) ) , -26 , u ) : L.Falling ? Mathf.Lerp( -30 , climb * .85f , air / .2f ) : climb + 16 * Hump( -L.FallLeft , 0 , .6f );
        else if ( runs )                           pitch = !up ? Mathf.Lerp( Mathf.Lerp( stand0 , 2 , Mathf.SmoothStep( 0 , 1 , c * 1.3f ) ) , 7 , u ) : Mathf.Lerp( 11 , 4 , air );
        else                                       pitch = Mathf.Lerp( stand0 , s.hoverPitch , u ) * ( up ? 1 - Mathf.SmoothStep( 0 , 1 , ( air - .3f ) / .9f ) : 1 );
        _pitch = Ease( _pitch , pitch , ( up || c < 1 ? 11 : 20 ) * light , dt );
        _gaze  = Ease( _gaze , 0 , 8 , dt ); _fixed = 1; _roll = Ease( _roll , 0 , 14 , dt );
        bool necky = s.standing.neckUp > 10 || s.standing.neckDrawnIn > 0;
        // the neck pulls in as it gets down and shoots out with the push
        _neck  = Ease( _neck , !necky ? 0 : !up ? Mathf.Lerp( Mathf.Lerp( 2 , .55f , c * 1.3f ) , 1 , Mathf.Clamp01( u * 2 ) ) : s.standing.neckDrawnIn > 0 ? 1 - Mathf.SmoothStep( 0 , 1 , ( air - .5f ) / .7f ) : 1 - Mathf.Clamp01( air ) , 14 , dt );

        // ── wings ──
        float freq = s.flapsPerSecond * Mathf.Lerp( 1.1f , 1.4f , effort ) * Mathf.Lerp( 1.22f , 1 , Mathf.SmoothStep( 0 , 1 , ( air - .4f ) / .9f ) ) , rate = 0 , amp , fold;
        float open = kind == BirdTakeOffKind.Lift ? Mathf.SmoothStep( 0 , 1 , c * 3 ) : Mathf.SmoothStep( 0 , 1 , ( c - ( runs ? .25f : .42f ) ) / .5f );
        bool beating;
        if ( kind == BirdTakeOffKind.Drop ) {
            beating = up && L.FallLeft < -.38f;
            amp  = !up ? .25f : L.Falling ? .30f : beating ? 1.15f : .16f;
            fold = !up ? 1 - .42f * open : L.Falling ? .60f - .1f * Mathf.Clamp01( air * 3 ) : 0;
        } else {
            beating = kind == BirdTakeOffKind.Lift ? c > .25f : runs ? c >= 1 : L.Seconds > L.Off - .022f * Mathf.Sqrt( size );
            amp  = ( runs ? Mathf.Lerp( .75f , 1.12f , u ) : kind == BirdTakeOffKind.Lift ? .95f : 1.28f ) * Mathf.Lerp( Mathf.Sqrt( L.Strength ) , 1 , .3f );
            if ( up ) amp = Mathf.Lerp( amp , Mathf.Lerp( .8f , 1.1f , effort ) , Mathf.SmoothStep( 0 , 1 , ( air - .5f ) / .7f ) );
            fold = 1 - open;
        }
        // close to the ground the wings bend at the wrist on the way down , or they would sweep through it
        if ( runs && _on != null && !_on.water ) fold = Mathf.Max( fold , .52f * Hump( _phase - Mathf.Floor( _phase ) , .08f , .78f ) );
        else if ( runs && up && air < .9f ) fold = .30f * ( 1 - air / .9f ) * Hump( _phase - Mathf.Floor( _phase ) , .08f , .78f );
        if ( !s.standing.foldWings ) fold = 0;
        _fold = Ease( _fold , fold , Mathf.Clamp( 5 / Mathf.Max( .02f , L.Crouch ) , 12 , 60 ) , dt );
        _amp  = Ease( _amp , amp , up && kind != BirdTakeOffKind.Drop ? 6 : Mathf.Clamp( 4 / Mathf.Max( .02f , L.Crouch ) , 10 , 50 ) , dt );
        if ( c > .3f ) _sit = Mathf.MoveTowards( _sit , 0 , dt / Mathf.Max( .02f , L.Crouch * .5f ) );
        if ( runs && !up && c >= 1 ) { _phase += L.Gait - _gaitWas; }
        else if ( beating ) rate = freq;
        else if ( !up || kind == BirdTakeOffKind.Drop ) {                   // to the top , and wait there
            float top = Mathf.Ceil( _phase - .02f ); _phase = kind == BirdTakeOffKind.Drop && up ? Ease( _phase , Mathf.Round( _phase ) , 10 , dt ) : Mathf.MoveTowards( _phase , top , dt * .16f / Mathf.Max( .02f , L.Crouch ) );
        }
        _gaitWas = L.Gait;
        float w = 2 * Mathf.PI * Mathf.Max( .3f , freq ) , g = s.flap.lift * w * w * .5f , going = up && beating ? 1 : 0;
        int steps = Mathf.Clamp( Mathf.CeilToInt( w * dt / .5f ) , 1 , 8 ); float h = Mathf.Min( dt , .1f ) / steps;
        for ( int i = 0; i < steps; i++ ) {
            _phase += rate * h;
            float p = Push( _phase , s.flap.downShare ) / ( .5f * s.flap.downShare );
            _heaveVel += ( g * _amp * going * ( p - 1 ) - _heaveVel * w * .28f - _heave * w * w * .07f ) * h; _heave += _heaveVel * h;
        }
        _spread  = Ease( _spread , !up ? Mathf.Lerp( .1f , 1.1f , u ) : L.Falling ? .15f : kind == BirdTakeOffKind.Drop && !beating ? 1.2f : Mathf.Lerp( 1.1f , .45f , air ) , 12 , dt );
        _tail    = Ease( _tail , up || runs ? 0 : .30f * u , 10 , dt );
        _ahead   = Ease( _ahead , up && air < .25f && !runs ? .22f : 0 , 10 , dt );
        _lift    = Ease( _lift , 0 , 6 , dt ); _raise = Ease( _raise , 0 , 8 , dt );
        _oddFold = Ease( _oddFold , 0 , 6 , dt ); _oddRaise = Ease( _oddRaise , 0 , 6 , dt ); _look = Ease( _look , 0 , 8 , dt ); _lookTo = 0;
        // it leans the way it is going , and for a beat or two that wing does less
        float lean = _leanTo * ( up ? Mathf.Exp( -air * 2.6f ) : u );
        _oddBeat = Ease( _oddBeat , -.35f * lean , 14 , dt );
        _bank    = Ease( _bank , _pose.bank + 20 * lean , 12 , dt );
        _turn    = Ease( _turn , Mathf.Clamp( _bank * D , -1 , 1 ) * ( up ? 1 : .4f ) , 8 , dt );
        _upset   = 0; _opened = 0; _open = 0;

        // ── where it is ──
        Vector3 f = up ? _pose.facing.normalized : L.Way; f.y *= ( 1 - Mathf.Clamp01( Mathf.Max( Smooth( _sit ) , _pitch / 40f ) ) ) * ( kind == BirdTakeOffKind.Drop ? 0 : Mathf.Clamp01( air * 1.6f ) );
        if ( new Vector2( f.x , f.z ).sqrMagnitude > 1e-4f ) _facing = Vector3.Slerp( _facing , f.normalized , 1 - Mathf.Exp( -dt * ( up ? 7 : 5 * c * light ) ) ).normalized;
        float keep = Mathf.Clamp01( air * 5 ) * ( 1 - .8f * _legs );
        _nod = _heave == 0 ? 0 : Mathf.Clamp( _heaveVel * keep * 3 , -6 , 6 );
        LieOn( _on , _on == null ? 0 : ( _on.water ? 1 : runs ? .8f : 0 ) * ( 1 - Mathf.Clamp01( air * 3 ) ) , dt );
        if ( _on != null ) _along = ( _on.Moved( _stance ) - _leftMoved ) * ( runs || _on.water ? 0 : 1 );         // over water it is in the path already
        else _along *= Mathf.Exp( -dt * 5 );
        Place( _pose.position + _pose.velocity * Mathf.Min( _sinceSet , .1f ) + _along , _heave * keep );

        // ── legs ──
        PerchLoad = up ? 0 : runs ? 1 - u : c < 1 ? 1 - .45f * Hump( c , 0 , .7f ) : 1 + 2.4f * L.Strength * u;
        PerchPush = up ? Vector3.zero : L.Way * ( -.8f * u );
        if ( runs && !up && c >= 1 ) RunLegs( L , size , u );
        else for ( int i = 0; i < 2; i++ ) {
            Foot q = _feet[i]; float ang , splay , len , bend , sole , shut;
            if ( q.holds && ( _on == null || air > ( i == 0 ? _late0 : _late1 ) ) ) q.holds = false;
            if ( q.holds ) {
                q.now = q.rest + _on.Moved( q.rest ); Leg( i , q.now , out ang , out splay , out len );
                if ( len > Reach * .992f && ( u > .5f || up ) ) q.holds = false;        // pushed off to the last bit , toes last
                else { q.ang = ang; q.splay = splay; q.bend = Bent( len ); q.shut = Ease( q.shut , 0 , 20 , dt ); q.sole = _pitch * D + 1.0f * Mathf.SmoothStep( 0 , 1 , ( len / Reach - .72f ) / .28f ) * u; continue; }
            }
            if ( !up ) continue;
            // straight out behind , along the way it came
            float nose = Mathf.Asin( Mathf.Clamp( ( DrawnRotation * Vector3.forward ).y , -1 , 1 ) ) * Mathf.Rad2Deg;
            float back = Mathf.Clamp( 88 + nose - climb , 20 , 100 );
            Hang( q , _legs , ( back - 8 * Mathf.Sin( air * 9 + i ) ) * D , Reach * .985f , 0 , out ang , out bend , out sole , out shut );
            float quick = kind == BirdTakeOffKind.Lift ? 6 : 13;
            q.ang = Ease( q.ang , ang , quick , dt ); q.bend = Ease( q.bend , bend , quick , dt ); q.sole = Ease( q.sole , sole , 10 , dt ); q.shut = Ease( q.shut , shut , 8 , dt ); q.splay = Ease( q.splay , 0 , 8 , dt );
        }
        if ( up ) {
            if ( !_shoutOff ) { _shoutOff = true; if ( _on != null && _on.water ) for ( int i = 0; i < 2; i++ ) Wet( FootAt( i ) , L.Way * L.RunSpeed , 1.3f ); }
            if ( air > ( runs ? .30f : .14f ) + .16f * Mathf.Sqrt( size ) ) _legs = Mathf.MoveTowards( _legs , 0 , dt * 2.1f * light );
            if ( _on != null && air > Mathf.Max( _late0 , _late1 ) ) { _on.sitting.Remove( this ); _on = null; }
        }
        Send( Smooth( _sit ) ); body.w = Mathf.Clamp( _heave * keep , -.2f , .2f );
        _sinceSet += dt;
        return true;
    }
    private bool _shoutOff;

    private void Departing( BirdLaunch L )
    {
        _off = L; _leaving = -1; _wasLanding = false; _hasMid = false; _shoutOff = false; _legs = 1; _shook = -1;
        if ( _on == null ) { _on = new BirdPerch( _pose.position - Vector3.up * species.StandHeight * scale ); _stance = _on.at; }
        _leftMoved = _on.Moved( _stance ); _along = Vector3.zero; _slip = Vector3.zero;
        _phase = Mathf.Floor( _phase + .2f ) + .80f; _balance = 0; _flap = 0; _flapAmp = 0; _threat = 0; _heave = _heaveVel = 0; _gaitWas = L.Gait;
        for ( int i = 0; i < 2; i++ ) {
            Foot f = _feet[i];
            if ( _since < 0 ) { f.now = FootAt( i ); f.rest = f.now - _on.Moved( f.now ); }
            else if ( f.t < 1 ) f.rest = f.now - _on.Moved( f.rest );
            f.t = 1; f.holds = true; f.slips = f.lost = false;
        }
        _since = -1; _readyFor = -1;
        // it pushes off last with the outside foot
        _about = Angle( Flat( _facing ) , Flat( _pose.launch.Way ) );
        float side = Mathf.Abs( _about ) > 12 ? Mathf.Sign( _about ) : Habits.lead , split = Any( .005f , .03f ) * Mathf.Sqrt( Half );
        _late0 = side > 0 ? 0 : split; _late1 = side > 0 ? split : 0;
        _leanTo = Mathf.Clamp( _about / 60 , -1 , 1 );
        for ( int i = 0; i < _on.sitting.Count; i++ ) {
            BirdBody b = _on.sitting[i]; if ( b == this ) continue;
            Vector3 d = b.Stance - DrawnPosition; d.y = 0;
            float near = 1 - d.magnitude / ( ( Half + b.Half ) * 1.1f );
            if ( near > 0 ) { _leanTo += ( Vector3.Dot( d , Right( Flat( _facing ) ) ) > 0 ? -.6f : .6f ) * near; b._duck = Mathf.Max( b._duck , near + .3f ); b._rollVel += Any( -50 , 50 ); b._watchAt = DrawnPosition; b._watchFor = .8f; }
        }
    }

    // up and away: the ordinary flying has it from here
    private void Departed()
    {
        _off = null; _wasPerched = false; _leaving = -1; _slip = _along; _catch = 1; _nod = 0; _sink = 0;
        if ( _on != null ) { _on.sitting.Remove( this ); _on = null; }
        _feet[0].holds = _feet[1].holds = false;
    }

    // One foot after the other. Put down ahead , it stays there while the bird goes over it , comes off toes last ,
    // and swings through folded with the toes shut.
    private void RunLegs( BirdLaunch L , float size , float u )
    {
        const float D = Mathf.Deg2Rad;
        float v = L.RunSpeed , leg = Reach * size , turn = Mathf.Max( .05f , L.Stride ) , stay = Mathf.Lerp( .56f , .30f , u );
        Vector3 way = L.Way , right = Right( way );
        for ( int i = 0; i < 2; i++ ) {
            Foot f = _feet[i]; float sd = i == 0 ? 1 : -1 , at = L.Gait + ( sd == Habits.lead ? .5f : 0 ); at -= Mathf.Floor( at );
            Vector3 knee = KneeAt( i ) , under = knee + right * ( sd * Mathf.Max( 0 , f.apart * .7f - species.standing.hip.x ) * size );
            float ang , splay , len;
            if ( at < stay ) {
                if ( !f.holds || f.t < 1 ) {
                    float ahead = Mathf.Min( v * stay * .5f / Mathf.Max( .3f , v / ( 2 * turn ) ) , leg * .60f );
                    f.rest = _on.Hold( under + way * ahead ); f.holds = true; f.t = 1; f.now = f.rest + _on.Moved( f.rest );
                    if ( _on.water ) Wet( f.now , way * v , Mathf.Lerp( .7f , 1.15f , u ) );
                }
                f.now = f.rest + _on.Moved( f.rest ); Leg( i , f.now , out ang , out splay , out len );
                float behind = Vector3.Dot( knee - f.now , way ) / leg;
                f.ang = ang; f.splay = splay; f.bend = Bent( len ); f.shut = 0; f.sole = _pitch * D + 1.1f * Mathf.Clamp01( behind * 1.5f );
                if ( len > Reach && behind > 0 ) f.holds = false;
                f.from = f.now - knee; f.all = at;
                if ( f.holds ) continue;
            }
            if ( f.holds ) { f.holds = false; f.from = f.now - knee; f.all = at; }
            float x = Mathf.Clamp01( ( at - f.all ) / Mathf.Max( .05f , 1 - f.all ) );
            float ground = ( _on.Hold( under ) + _on.Moved( under ) ).y - knee.y;
            Vector3 to = way * ( leg * .52f ) + Vector3.up * ( ground + .06f * leg ) + ( under - knee );
            Vector3 rel = Vector3.Lerp( f.from , to , Mathf.SmoothStep( 0 , 1 , x ) ); rel.y += .42f * leg * Mathf.Sin( Mathf.PI * Mathf.Pow( x , .8f ) );
            rel.y = Mathf.Max( rel.y , ground );
            f.now = knee + rel; Leg( i , f.now , out ang , out splay , out len );
            f.ang = ang; f.splay = splay; f.bend = Bent( len ); f.shut = .95f * Mathf.Sin( Mathf.PI * Mathf.Min( 1 , x * 1.1f ) ); f.sole = _pitch * D + Mathf.Lerp( 1.1f , -.45f , Mathf.SmoothStep( 0 , 1 , x ) );
        }
    }
}
