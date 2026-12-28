using UnityEngine;

// The body of one flock bird. A brain calls SetPose() whenever it has something new to say; between calls
// the wings keep beating. There is no Update here: BirdBodyRenderer steps and draws every bird in one loop.
//
//   var body = gameObject.AddComponent<BirdBody>();
//   body.species = raven;
//   body.SetPose( new BirdBodyPose { position = p , velocity = v , facing = v , effort = .5f , motion = BirdMotion.Flapping } );
//
// It never moves this GameObject and draws nothing until it has been given a pose.
public partial class BirdBody : MonoBehaviour
{
    public BirdSpeciesSO species;
    [Tooltip( "On top of the species' own wingspan. For young birds , or fading one in." )]
    public float scale = 1;

    // Something to watch while perched. Null = look about.
    [System.NonSerialized] public Transform watch;

    // Where the middle of the body was drawn this frame, lift and all.
    public Vector3    DrawnPosition { get; private set; }
    public Quaternion DrawnRotation { get; private set; }

    public BirdBodyPose Pose { get { return _pose; } }

    private BirdBodyPose _pose;
    private bool     _has;
    private float    _sinceSet;

    private float _seed , _phase , _amp , _sit , _legs , _fold , _spread = .4f , _turn , _bank , _pitch;
    private float _heave , _heaveVel;
    private float _look , _lookTo , _lookTimer , _clock;
    private Vector3 _facing = Vector3.forward , _slip;
    private bool _wasPerched;

    // what the renderer reads
    internal Matrix4x4 matrix;
    internal Vector4 beat , body , stand , more , land , step , odd , feet;
    internal bool Ready { get { return _has && species != null; } }

    public void SetPose( BirdBodyPose pose )
    {
        if ( pose.facing.sqrMagnitude < 1e-6f ) pose.facing = pose.velocity.sqrMagnitude > 1e-6f ? pose.velocity : _facing;
        _pose     = pose;
        _sinceSet = 0;

        if ( _has ) return;
        // first word from the brain: start in that pose instead of easing into it
        _has        = true;
        _seed       = Random.value;
        _phase      = Random.value;
        _clock      = Random.value * 50f;
        _facing     = pose.facing.normalized;
        _wasPerched = pose.motion == BirdMotion.Perched;
        _sit = _legs = _wasPerched ? 1 : 0;
        _amp = _wasPerched || pose.motion == BirdMotion.Gliding ? 0 : 1;
        if ( species != null && _wasPerched ) { _pitch = species.standing.upright; _fold = species.standing.foldWings ? 1 : 0; }
    }

    private void OnEnable()  { BirdBodyRenderer.Add( this ); }
    private void OnDisable() { BirdBodyRenderer.Remove( this ); _leaving = -1; Off(); }

    private static float Ease( float from , float to , float rate , float dt ) { return Mathf.Lerp( from , to , 1 - Mathf.Exp( -rate * dt ) ); }
    private static float Smooth( float x ) { return x * x * ( 3 - 2 * x ); }

    // The push of the downstroke. Same curve as BirdStroke() in the shader.
    private static float Push( float phase , float down )
    {
        phase -= Mathf.Floor( phase );
        if ( phase >= down ) return 0;
        float l = Mathf.Sin( Mathf.PI * Mathf.Pow( phase / down , .85f ) );
        return l * l;
    }

    internal void Step( float dt )
    {
        BirdSpeciesSO s = species;
        BirdMotion    m = _pose.motion;
        float effort = Mathf.Clamp01( _pose.effort );
        bool perched = m == BirdMotion.Perched , landing = m == BirdMotion.Landing , hovering = m == BirdMotion.Hovering;
        bool flapping = !perched && m != BirdMotion.Gliding;
        _clock    += dt;
        if ( StepLanding( dt ) ) { _sinceSet += dt; return; }       // the full landing looks after itself: BirdBodyLanding.cs
        StepMood( perched , dt );                                   // eating , preening , walking: BirdBodyMood.cs

        // ── wingbeat ──
        float freq = s.flapsPerSecond * ( effort < .5f ? Mathf.Lerp( .72f , 1f , effort * 2 ) : Mathf.Lerp( 1f , 1.6f , effort * 2 - 1 ) );
        if ( landing ) freq *= 1.3f;
        freq *= 1 + .08f * Mathf.Sin( _clock * 1.7f + _seed * 40f );                // nobody keeps perfect time

        float down = Mathf.Clamp( s.flap.downShare , .05f , .95f );
        float k = _phase - Mathf.Floor( _phase ) , rate = freq;
        if ( s.flap.holdAtTop > 0 ) { float d = Mathf.Min( k , 1 - k ); rate *= 1 - .78f * Mathf.Exp( -d * d / .004f ) * s.flap.holdAtTop; }

        float ampTo = flapping ? Mathf.Lerp( .75f , 1.1f , effort ) : 0;
        if ( hovering ) ampTo = .95f;
        if ( _mood.tuck > .5f ) ampTo = 0;
        // a glide begins at the top of a beat, never in the middle of one
        if ( !flapping && !perched && _amp > .05f && k < .9f && _mood.tuck < .5f ) ampTo = .8f;
        else if ( !flapping ) rate = 0;
        if ( perched ) _leaving = -1;
        else if ( _wasPerched && s.landing.full && _leaving < 0 ) Leave();
        bool leaving = _leaving >= 0;
        Vector3 pulled = Vector3.zero;
        if ( leaving ) {
            Vector3 to = _pose.position + _pose.velocity * Mathf.Min( _sinceSet , .25f ) , drawn = to;
            Leaving( dt , ref drawn , ref rate , freq );
            pulled = drawn - to;
            ampTo  = 1.3f * _kick;
        }

        // ── the body rides the stroke: pushed up on the way down , sinking while the wings reset ──
        // small steps, so a fast beat stays steady at a low frame rate
        float w = 2 * Mathf.PI * Mathf.Max( .3f , freq );
        int steps = Mathf.Clamp( Mathf.CeilToInt( w * dt / .5f ) , 1 , 8 );
        float h = Mathf.Min( dt , .1f ) / steps , g = s.flap.lift * w * w * .5f;
        for ( int i = 0; i < steps; i++ ) {
            _phase += rate * h;
            float l = Push( _phase , down ) / ( .5f * down );
            _heaveVel += ( g * _amp * ( l - 1 ) - _heaveVel * w * .28f - _heave * w * w * .07f ) * h;
            _heave    += _heaveVel * h;
        }
        if ( _phase > 64 ) _phase -= 64;
        _amp = Ease( _amp , ampTo , perched || leaving || _mood.tuck > .5f ? 14 : freq * ( ampTo > _amp ? 3.2f : 1.5f ) , dt );
        float keep = ( 1 - Smooth( _sit ) ) * ( 1 - .8f * _legs );        // feet out: steady, so it doesn't sink through the branch
        float heave = _heave * keep;

        // ── standing up and taking off ──
        _sit  = Mathf.MoveTowards( _sit  , perched ? 1 : 0 , dt / ( perched ? .35f : leaving ? Crouch * .7f : .2f ) );
        bool standing = perched || landing || ( leaving && _leaving < Crouch * 1.5f );
        _legs = Mathf.MoveTowards( _legs , standing ? 1 : 0 , dt * ( standing ? 4f : 2.2f ) );
        float sit = Smooth( _sit );
        // shut before they come down , up before they open: otherwise they sweep through the branch
        _fold = Ease( _fold , ( perched || ( leaving && _sit > .2f ) ) && s.standing.foldWings ? 1 - Opened : _mood.tuck * .86f , perched || _mood.tuck > .5f ? 16 : leaving ? 22 : 7 , dt );

        float pitchTo = perched ? s.standing.upright + Nod : landing ? s.landPitch : hovering ? s.hoverPitch : leaving ? LeavePitch( freq ) : 0;
        _pitch = Ease( _pitch , pitchTo , perched ? _mood.peck > .02f ? 30 : 9 : leaving ? 14 : 1f / Mathf.Max( .05f , s.heaviness ) , dt );

        float lean = 1 - Mathf.Exp( -dt / Mathf.Max( .03f , s.heaviness ) );
        _bank = Mathf.Lerp( _bank , perched ? Waddle : _pose.bank + ( leaving ? 24 * _leanTo * Hump( _leaving / Crouch , .8f , 4.5f ) : 0 ) , perched && _mood.shake > 0 ? 1 : leaving ? 1 - Mathf.Exp( -dt * 12 ) : lean );
        _turn = Mathf.Lerp( _turn , perched ? _mood.stretch * 1.1f * Mathf.Sign( _mood.preen ) : Mathf.Clamp( _pose.bank * Mathf.Deg2Rad * 1.1f , -1 , 1 ) , lean );

        float spreadTo = perched ? .05f + TailOpen : hovering || landing ? 1 : .35f + Mathf.Abs( _turn ) * .6f + ( flapping ? .1f : 0 );
        _spread = Ease( _spread , perched ? spreadTo : Mathf.Clamp01( spreadTo ) , 6 , dt );

        // ── which way it points ──
        Vector3 f = _pose.facing.normalized;
        // hovering , landing and standing birds are held level; their pitch comes from the species
        f.y *= 1 - Mathf.Clamp01( Mathf.Max( sit , _pitch / 40f ) );
        if ( new Vector2( f.x , f.z ).sqrMagnitude < 1e-4f ) f = new Vector3( _facing.x , f.y , _facing.z );
        _facing = Vector3.Slerp( _facing , f.normalized , 1 - Mathf.Exp( -dt * ( leaving ? 7 : 14 ) ) ).normalized;
        float nod = heave == 0 ? 0 : Mathf.Clamp( _heaveVel * keep * 3f , -6 , 6 );
        float nose = _pitch + nod;
        Quaternion rot = Quaternion.LookRotation( _facing , Vector3.up )
                       * Quaternion.AngleAxis( -_bank , Vector3.forward )
                       * Quaternion.AngleAxis( -nose , Vector3.right );

        // ── where it is ──
        float size = s.wingspan * .5f * scale;
        Vector3 at = _pose.position + ( perched ? Vector3.zero : _pose.velocity * Mathf.Min( _sinceSet , .25f ) );
        if ( perched ) {
            Vector3 flat = new Vector3( _facing.x , 0 , _facing.z );
            Quaternion level = Quaternion.LookRotation( flat.sqrMagnitude > 1e-6f ? flat : Vector3.forward , Vector3.up );
            at += level * s.StandOffset( _pitch ) * size;
        }
        // position means the feet once perched, so ease over the change instead of jumping
        if ( perched != _wasPerched || _handed ) { _handed = false;  _slip = Vector3.ClampMagnitude( DrawnPosition - at , size * 1.5f ); _wasPerched = perched; if ( !perched && !leaving ) _phase = .8f; if ( leaving ) _slip = Vector3.zero; }   // leave on an upstroke
        _slip *= Mathf.Exp( -dt * 9 );
        at += _slip + pulled;

        DrawnPosition = at + Vector3.up * ( heave * size );
        DrawnRotation = rot;
        _sinceSet    += dt;

        // ── looking about ──
        Look( s , rot , dt );

        float flare  = landing ? 25 : 0;
        float legAng = Mathf.Lerp( 80 , nose - flare - _reachLeg , Smooth( _legs ) );
        float open   = s.standing.openWings <= 0 ? 0 : _opened * s.standing.openWings * Smooth( .5f + .5f * Mathf.Sin( _clock * .9f + _seed * 20f ) );
        if ( perched && s.standing.foldWings ) open = Mathf.Min( 1 , _mood.stretch * .4f + _mood.dance * .78f );

        matrix = Matrix4x4.TRS( DrawnPosition , rot , Vector3.one * size );
        beat   = new Vector4( _phase , _amp , _fold , _turn );
        body   = new Vector4( _spread , _seed , sit , Mathf.Clamp( heave , -.2f , .2f ) );
        stand  = new Vector4( _look * Mathf.Deg2Rad , ( nose + _gaze + HeadDown ) * Mathf.Deg2Rad , legAng * Mathf.Deg2Rad , Smooth( _legs ) );
        more   = new Vector4( _raise > 0 || leaving ? -Mathf.Max( 0 , Raised ) : open , 1 , HeadDown != 0 ? 1 : Smooth( Mathf.Clamp01( _pitch / 15f ) ) , _lift );
        land   = new Vector4( _ahead , _tail + TailUp , _stretch + LegsApart , _foot );
        step   = new Vector4( _split , _step , _neck , _roll * Mathf.Deg2Rad );
        odd    = new Vector4( _oddFold , _oddBeat , _oddRaise , 0 );
        feet   = Vector4.zero;
        if ( !s.landing.full || perched ) return;
        // each leg on its own while it leaves , and until both are away
        LeavingLegs( dt , nose , flare );
        Foot r = _feet[0] , q = _feet[1];
        float longer = Mathf.Max( r.len , q.len ) , fr = r.holds ? nose * Mathf.Deg2Rad - r.ang : _foot , fl = q.holds ? nose * Mathf.Deg2Rad - q.ang : _foot;
        stand.z = ( r.ang + q.ang ) * .5f; land.z = longer - s.standing.legLength; land.w = ( fr + fl ) * .5f;
        step.x  = ( r.ang - q.ang ) * .5f; step.y = q.len - r.len;
        odd.w   = ( fr - fl ) * .5f; feet.x = r.splay; feet.y = q.splay;
    }

    // low over the branch as it crouches , nose up as it jumps , then level
    private float LeavePitch( float freq )
    {
        float u = _leaving / Crouch;
        if ( u < .8f ) return species.standing.upright * Mathf.Lerp( .75f , .3f , u ) - 6 * _deep;
        return Mathf.Lerp( 30 , -14 , Mathf.Clamp01( _drop * 1.4f ) ) * _deep * ( 1 - Mathf.Clamp01( ( _leaving - Crouch ) * freq * .7f ) );
    }

    // Birds don't pan. They snap to a new angle and hold it.
    private void Look( BirdSpeciesSO s , Quaternion rot , float dt )
    {
        if ( _pose.motion != BirdMotion.Perched ) { _look = Ease( _look , 0 , 8 , dt ); _lookTo = 0; return; }

        if ( watch != null ) {
            Vector3 to = watch.position - DrawnPosition;
            float yaw = Mathf.DeltaAngle( Mathf.Atan2( _facing.x , _facing.z ) * Mathf.Rad2Deg , Mathf.Atan2( to.x , to.z ) * Mathf.Rad2Deg );
            _lookTo = Mathf.Clamp( yaw , -s.standing.headTurn , s.standing.headTurn );
        } else {
            _lookTimer -= dt;
            if ( _lookTimer <= 0 ) {
                _lookTimer = Mathf.Max( .15f , s.standing.restless * Random.Range( .35f , 2f ) );
                _lookTo    = Random.value < .3f ? 0 : Random.Range( -s.standing.headTurn , s.standing.headTurn );
            }
        }
        _look = Ease( _look , Glance( _lookTo ) , Mathf.Abs( _mood.preen ) > .02f ? 9 : 20 , dt );
    }
}
