using UnityEngine;

// The small things. Watch any real bird that's sitting down: it stabs at the ground and looks up again , tidies a
// wing , stretches , shakes , flicks its tail , and no two of them stand alike. And on foot one foot goes in front
// of the other. The brain says which ( BirdBodyPose.mood ) , this turns it into necks , wings and legs.
public partial class BirdBody
{
    private BirdBodyMood _mood;
    private float _run;
    private bool  _tall;

    private void StepMood( bool perched , float dt )
    {
        BirdBodyMood m = _pose.mood;
        if ( !perched ) { m.peck = m.preen = m.stretch = m.shake = m.flick = m.lean = m.walk = m.dance = m.fan = 0; }
        m.lean = Ease( _mood.lean , m.lean , 5 , dt );
        _mood  = m;
        _tall  = species.standing.neckUp > 40;

        // ── walking: the planted foot stays where it is on the ground , so the legs go by distance , not by time ──
        float leg = Mathf.Max( .03f , species.standing.legLength ) , size = Mathf.Max( .01f , species.wingspan * .5f * scale );
        _run = Ease( _run , m.walk / size , m.walk > 0 ? 14 : 9 , dt );
        if ( _run < .01f ) return;
        float swing = Mathf.Min( .62f , .2f + .056f * _run / Mathf.Sqrt( leg ) );               // longer steps when it hurries
        float on    = Mathf.Clamp01( _run / ( leg * .8f + .05f ) );
        _gait += Mathf.Min( 8 , _run / ( 4 * Mathf.Sin( swing ) * leg ) ) * dt;
        float c = 2 * Mathf.PI * _gait , sin = Mathf.Sin( c );
        _split = swing * on * ( .35f * Mathf.Asin( sin ) + .45f * sin );
        _step  = -.3f * leg * on * Mathf.Cos( c );
    }

    // the leg that's out in front has further to go
    private float LegsApart { get { return _run < .01f ? 0 : species.standing.legLength * ( 1 / Mathf.Cos( _split ) - 1 ); } }

    // body: bows to eat. Long legs have to tip further
    private float Nod
    {
        get {
            float l = species.standing.legLength , up = species.standing.upright;
            float bow = _mood.tips ? 62 : _tall ? l > .4f ? 38 : l > .28f ? 26 : 14 : Mathf.Min( 34 , up * .7f + 8 );
            return _mood.lean * 9 - _mood.peck * bow - _mood.stretch * 10;
        }
    }

    // head: down to eat , into the feathers to preen , and it nods along when it walks
    private float HeadDown
    {
        get {
            if ( _pose.motion != BirdMotion.Perched ) return 0;
            return _mood.peck * ( _mood.tips ? 20 : 42 + species.standing.neckUp * 1.05f ) - Mathf.Abs( _mood.preen ) * 30
                 + ( _run < .01f ? 0 : 7 * Mathf.Sin( 4 * Mathf.PI * _gait ) * Mathf.Clamp01( _run ) );
        }
    }

    private float Glance( float to )
    {
        float p = Mathf.Abs( _mood.preen );
        to *= 1 - Mathf.Min( 1 , _mood.peck * 1.5f );
        if ( _mood.fan > .3f ) to *= .4f;
        return Mathf.Lerp( to , 138 * Mathf.Sign( _mood.preen ) , p );
    }

    private float Opened   { get { return Mathf.Clamp01( _mood.stretch * .62f + _mood.shake * .12f + _mood.dance * .8f + _mood.fan * .08f ); } }
    private float TailOpen { get { return .5f * _mood.shake + .45f * _mood.flick + 2.55f * _mood.fan + .9f * _mood.dance + .5f * _mood.stretch; } }
    private float TailUp   { get { return .32f * _mood.flick + 1.5f * _mood.fan + .4f * _mood.dance; } }
    private float Waddle   { get { return ( _mood.shake > 0 && _mood.fan < .1f ? 4 * Mathf.Sin( _clock * 42 ) * _mood.shake : 0 ) + ( _run < .01f ? 0 : 4 * Mathf.Sin( 2 * Mathf.PI * _gait ) * Mathf.Clamp01( _run ) ); } }
}
