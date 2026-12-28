using UnityEngine;

// Legs. Two bones and a foot , and no bone ever changes its length: the thigh is up inside the feathers , the upper
// bone you see comes down and back to the ankle ( the joint that looks like a knee the wrong way round ) , the lower
// one goes down and forward to the toes. A leg gets longer by opening its ankle and shorter by closing it , and when
// something is out of reach the body has to go there.
//
// In flight they are laid back under the tail , trail out behind , or are folded up against the belly with the toes
// shut ( BirdSpeciesSO.standing.legsInFlight ). Coming out , the hip goes first , then the ankle opens , then the toes.
public partial class BirdBody
{
    // 0 = right , 1 = left
    private class Foot
    {
        public Vector3 rest , from;     // what it holds , at rest , and where it was before that
        public Vector3 now;             // where it is
        public float   t = 1 , all = .1f , lift;        // the step it is making: 1 = standing
        public float   apart , fore;    // where it likes to stand: from the middle , ahead. half wingspans
        public float   ang , bend , splay , sole , shut;        // the leg as drawn , radians. ang: hip to foot , 0 = straight down , + = behind. bend: the ankle , 0 = straight. sole: how the foot is turned. shut: the toes
        public bool    slips , holds , lost;
    }
    private readonly Foot[] _feet = { new Foot() , new Foot() };
    private float _catch;               // 1 = the legs still hang where the last thing left them

    private float Upper { get { return species.standing.legBones.x * species.standing.legLength; } }
    private float Lower { get { return species.standing.legBones.y * species.standing.legLength; } }
    private float Reach { get { return species.LegReach; } }
    private const float SHUT = 1.35f;
    internal float legsOut;             // 0 = put away , 1 = out and about to hold something. Then nothing may lag behind

    // how far the ankle closes to bring the foot this near , and the other way round
    private float Bent( float len ) { float a = Upper , b = Lower; len = Mathf.Clamp( len , Reach * .30f , Reach ); return Mathf.Acos( Mathf.Clamp( ( len * len - a * a - b * b ) / ( 2 * a * b ) , -1 , 1 ) ); }
    private float Span( float bend ) { float a = Upper , b = Lower; return Mathf.Sqrt( a * a + b * b + 2 * a * b * Mathf.Cos( bend ) ); }
    // the lower bone's own direction
    private float Low( Foot f ) { return f.ang + Mathf.Atan2( Lower * Mathf.Sin( f.bend ) , Upper + Lower * Mathf.Cos( f.bend ) ) - f.bend; }

    private void Carried( out float ang , out float bend )
    {
        BirdLegs c = species.standing.legsInFlight;
        ang  = c == BirdLegs.Folded ? -.2f : c == BirdLegs.Trailing ? 1.33f : 1.48f;
        bend = c == BirdLegs.Folded ? 2.85f : c == BirdLegs.Trailing ? .12f : .45f;
    }

    // In the air. way: 0 = carried , 1 = let right out , pointing that way , that long , toes that open.
    private void Hang( Foot f , float way , float ang , float len , float open , out float a , out float b , out float sole , out float shut )
    {
        float ca , cb; Carried( out ca , out cb );
        float hip = Smooth( Mathf.Clamp01( way * 1.45f ) ) , ankle = Smooth( Mathf.Clamp01( way * 1.45f - .45f ) );
        a = Mathf.Lerp( ca , ang , hip ); b = Mathf.Lerp( cb , Bent( len ) , ankle );
        if ( species.standing.legsInFlight == BirdLegs.Trailing ) b += .75f * Mathf.Sin( Mathf.PI * Mathf.Clamp01( way ) );       // long legs bend as they swing through
        float keepA = f.ang , keepB = f.bend; f.ang = a; f.bend = b;
        float low = Low( f ); f.ang = keepA; f.bend = keepB;
        shut = Mathf.Lerp( SHUT , .10f , open ); sole = Mathf.Lerp( low , Mathf.Max( low , _pitch * Mathf.Deg2Rad - 1.0f ) - .35f , open );
    }

    // How a leg has to stand to put its foot there: which way , how far out to the side , and how far off that is.
    // Exactly the way the shader takes it apart again.
    private void Leg( int i , Vector3 target , out float ang , out float splay , out float len )
    {
        Vector3 d = ( target - DrawnPosition ) / Half , hip = species.standing.hip;
        d = new Vector3( Vector3.Dot( d , DrawnRotation * Vector3.right ) - ( i == 0 ? hip.x : -hip.x ) , Vector3.Dot( d , DrawnRotation * Vector3.up ) - hip.y , Vector3.Dot( d , DrawnRotation * Vector3.forward ) - hip.z );
        len   = Mathf.Max( .001f , d.magnitude );
        splay = Mathf.Asin( Mathf.Clamp( d.x / len , -.95f , .95f ) );
        ang   = Mathf.Atan2( -d.z , -d.y );
    }
    // and the other way: where a point down the leg is now. 1 = the foot
    private Vector3 FootAt( int i ) { Foot f = _feet[i]; return OnLeg( i , f.ang , Span( f.bend ) , 0 ); }
    private Vector3 AnkleAt( int i ) { Foot f = _feet[i]; return OnLeg( i , f.ang , Upper , Low( f ) + f.bend - f.ang ); }
    private Vector3 KneeAt( int i ) { Vector3 h = species.standing.hip; return DrawnPosition + DrawnRotation * new Vector3( i == 0 ? h.x : -h.x , h.y , h.z ) * Half; }
    private Vector3 OnLeg( int i , float ang , float far , float off )
    {
        float sp = _feet[i].splay , y = -Mathf.Cos( off ) * far , z = -Mathf.Sin( off ) * far , x = -y * Mathf.Sin( sp ) , c = Mathf.Cos( ang ) , s = Mathf.Sin( ang );
        y *= Mathf.Cos( sp );
        return KneeAt( i ) + DrawnRotation * new Vector3( x , y * c - z * s , y * s + z * c ) * Half;
    }

    // take hold of where the foot is
    private void Grip( int i )
    {
        Foot f = _feet[i]; float ang , splay , len; Leg( i , f.now , out ang , out splay , out len );
        float air = f.holds ? 0 : 1;
        f.ang = ang; f.splay = splay; f.bend = Bent( len );
        f.sole = _pitch * Mathf.Deg2Rad + .35f * air; f.shut = .4f * air;
    }

    // Nothing stretches: if a foot that has hold of something , or is about to , is further than the leg is long , the body goes along.
    private Vector3 WithinReach( Vector3 at , Quaternion rot )
    {
        float most = Reach * Half * .985f; Vector3 h = species.standing.hip , start = at;
        for ( int k = 0; k < 4; k++ ) for ( int i = 0; i < 2; i++ ) {
            Foot f = _feet[i]; bool going = !f.holds && f.t < 1;
            if ( !f.holds && !going ) continue;
            Vector3 d = ( going ? f.rest + _on.Moved( f.rest ) - Vector3.up * ( _sink * ( _on.water ? Deep : 0 ) * Half ) : f.now ) - at - rot * new Vector3( i == 0 ? h.x : -h.x , h.y , h.z ) * Half; float far = d.magnitude;
            if ( far > most ) at += d * ( ( far - most ) / far * ( going ? f.t * f.t : 1 ) );
        }
        return at - start;
    }
    private Vector3 _pull;

    private Quaternion Tilted() { return Quaternion.LookRotation( _facing , Vector3.up ) * Quaternion.AngleAxis( -_bank - _sideDown , Vector3.forward ) * Quaternion.AngleAxis( -_pitch - _nod - _noseUp , Vector3.right ); }

    // legs for a bird that just stands or flies , with nothing worked out foot by foot
    private void SimpleLegs( bool perched , float nose , float flare , float dt )
    {
        _catch *= Mathf.Exp( -dt * 11 ); if ( _catch < .002f ) _catch = 0;
        float stand = species.standing.legLength;
        for ( int i = 0; i < 2; i++ ) {
            Foot f = _feet[i]; float sd = i == 0 ? 1 : -1 , ang , bend , sole , shut;
            // on foot the planted leg stays where it is on the ground; the one that's out in front has further to go
            float swing = _split * sd , up = Mathf.Max( 0 , _step * sd ) , len = perched ? stand / Mathf.Cos( swing ) - up : Reach * .86f;
            Hang( f , _legs , ( nose - flare ) * Mathf.Deg2Rad + swing , len , Smooth( _legs ) , out ang , out bend , out sole , out shut );
            if ( perched ) { float flat = Smooth( _legs ); sole = Mathf.Lerp( sole , nose * Mathf.Deg2Rad + 1.6f * up / Mathf.Max( .02f , stand ) , flat ); shut = Mathf.Lerp( SHUT , 1.5f * up / Mathf.Max( .02f , stand ) , flat ); }
            f.ang = Mathf.Lerp( ang , f.ang , _catch ); f.bend = Mathf.Lerp( bend , f.bend , _catch ); f.sole = Mathf.Lerp( sole , f.sole , _catch ); f.shut = Mathf.Lerp( shut , f.shut , _catch );
            f.splay = Mathf.Lerp( 0 , f.splay , _catch ); f.holds = perched;
        }
    }

    // hands the legs to the shader. The other halves of these belong to the rest of the body
    private void SendLegs()
    {
        Foot r = _feet[0] , l = _feet[1];
        stand.z = r.ang; stand.w = l.ang; land.z = r.bend; land.w = l.bend; step.x = r.sole; step.y = l.sole;
        odd.w = r.shut; feet = new Vector4( r.splay , l.splay , l.shut , 0 );
        legsOut = Mathf.Clamp01( 1.3f * ( 1 - Mathf.Min( r.shut , l.shut ) / SHUT ) );
    }
}
