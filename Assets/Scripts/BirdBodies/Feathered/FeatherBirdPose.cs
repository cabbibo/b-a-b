using UnityEngine;

// Where the bones of a feathered bird are , from what the body says it is doing ( BirdPosture ). The same bones as your
// bird's ( FullBird.UpdateBody ) , held by the living birds' flapping , landing and sitting instead of by your hands.
internal static class FeatherBirdPose
{
    // a place and three directions , the directions as long as one unit of this bird
    internal struct Bone { public Vector3 p , r , u , f; public Bone( Vector3 at , Quaternion q , float k , float side = 1 ) { p = at; r = q * Vector3.right * ( k * side ); u = q * Vector3.up * k; f = q * Vector3.forward * k; } }

    internal const int HEAD = 0 , NECK = 1 , CHEST = 2 , SPINE = 3 , HIP = 4 , TAILROOT = 5 , TAIL = 6 , WING = 9 , BODY = 17 , COUNT = 19;    // three tails; four for the left wing , four for the right; the body at each shoulder

    internal struct Held { public float foldL , foldR , k , size; public Quaternion head; }

    // spread and shut , seen from above
    static readonly float[] OPEN = { 16 , -14 , 10 , 30 } , SHUT = { 70 , -56 , 94 , 99 } , TWIST = { .3f , .6f , 1 , 1.25f };
    static readonly Quaternion[] _wing = new Quaternion[4];

    internal static Held Bones( FeatherBirdSO P , BirdPosture p , Bone[] o )
    {
        float size = p.half / P.Span , k = FeatherBirdSO.SCALE * size , sit = p.sit;
        Quaternion M = p.rotation;
        float hunch = sit * P.hunch;

        // the middle of the body is where the wings are carried , so the rest hangs off that
        Vector3 hip = p.position + M * new Vector3( 0 , 0 , -( P.hipToSpine + P.spineToShoulder * .45f ) * k );
        Vector3 spine = hip + M * new Vector3( 0 , 0 , P.hipToSpine * k );            Quaternion qSpine = M * Quaternion.Euler( -hunch * .4f , 0 , 0 );
        Vector3 chest = spine + qSpine * new Vector3( 0 , 0 , P.spineToShoulder * k ); Quaternion qChest = qSpine * Quaternion.Euler( -hunch * .6f , 0 , 0 );

        // the head keeps level and looks about: the neck does a third of it , and reaches up when it stands
        float up = P.neckUp * Mathf.Max( sit , Mathf.Clamp01( p.neck ) * .5f ) , level = p.headLevel + hunch;
        Vector3 neck = chest + qChest * new Vector3( 0 , 0 , P.shoulderToNeck * ( 1 - .12f * sit ) * k ); Quaternion qNeck = qChest * Quaternion.Euler( -up + level * .35f , p.headTurn * .35f , 0 );
        Vector3 head = neck + qNeck * new Vector3( 0 , 0 , P.neckToHead * ( 1 - .15f * sit ) * k );       Quaternion qHead = qNeck * Quaternion.Euler( up + level * .65f , p.headTurn * .65f , 0 );

        o[HEAD] = new Bone( head , qHead , k ); o[NECK] = new Bone( neck , qNeck , k ); o[CHEST] = new Bone( chest , qChest , k );
        o[SPINE] = new Bone( spine , qSpine , k ); o[HIP] = new Bone( hip , M , k );

        Held h = new Held { k = k , size = size , head = qHead };
        for ( int i = 0; i < 2; i++ ) {
            float s = i == 1 ? 1 : -1;
            BirdWingPose w = i == 1 ? p.right : p.left;
            float f = Mathf.Clamp01( w.fold * Mathf.Max( 1 , sit ) ) , lift = Mathf.Max( 0 , w.fold - .05f ) * ( 1 - sit ) * 2;
            Vector3 q = chest + qChest * new Vector3( s * P.shoulderWidth * k * Mathf.Lerp( 1 , .92f , f * sit ) , .25f * k * ( 1 - sit * .4f ) , 0 );
            for ( int j = 0; j < 4; j++ ) {
                float high  = j == 0 ? w.shoulder : j == 1 ? Mathf.Lerp( w.shoulder , w.tip , .30f ) : j == 2 ? Mathf.Lerp( w.shoulder , w.tip , .75f ) : w.tip + ( w.tip - w.shoulder ) * .25f;
                float swept = Mathf.Lerp( OPEN[j] , SHUT[j] , f ) - w.forward * ( j > 0 ? 1 : .5f );
                float twist = ( TWIST[j] * ( w.push * 12 - lift * 16 ) - 4 ) * ( 1 - sit );
                _wing[j] = qChest * Quaternion.Euler( 0 , 0 , s * high ) * Quaternion.Euler( twist , 0 , 0 ) * Quaternion.Euler( 0 , s * swept , 0 );
                q += ( j > 0 ? _wing[j - 1] : qChest ) * new Vector3( s * P.arm[j] * k * ( j == 3 ? Mathf.Lerp( 1 , .8f , f ) : 1 ) , 0 , 0 );
                o[WING + i * 4 + j] = new Bone( q , _wing[j] , k , -s );
            }
            o[BODY + i] = new Bone( chest + qChest * new Vector3( s * P.shoulderWidth * k * Mathf.Lerp( 1 , .80f , sit ) , 0 , 0 ) , qChest , k );
            if ( i == 1 ) h.foldR = f; else h.foldL = f;
        }

        Vector3 root = hip + M * new Vector3( 0 , 0 , -P.hipToTail * k ); Quaternion qRoot = M * Quaternion.Euler( p.tailAngle + hunch * .5f , 0 , 0 );
        float fan = Mathf.Lerp( P.tailShut , P.tailOpen , Mathf.Clamp01( p.tailSpread ) ) * P.tailFan + Mathf.Max( 0 , p.tailSpread - 1 ) * 20;
        o[TAILROOT] = new Bone( root , qRoot , k );
        for ( int i = 0; i < 3; i++ ) o[TAIL + i] = new Bone( root , qRoot * Quaternion.Euler( i == 1 ? 0 : 3 , ( 1 - i ) * fan , 0 ) , k );
        return h;
    }
}
