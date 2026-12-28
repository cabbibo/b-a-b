#ifndef WINGED_CORE
#define WINGED_CORE

// How the five winged things bend and what they're painted like. The phone page is made from this same file.
// WINGED_KIND: 0 bat , 1 swallow , 2 flying fish , 3 manta , 4 bee

struct WingedMoment
{
    float phase , beat , foldL , foldR;
    float lift , pose , turn , luck;
    float time;
    // bats: where a hand or foot is going , from the middle of the body in wing spans , and how much ( 0 = nowhere )
    float4 handL , handR , footL , footR;
};

static const float W_TAU = 6.2831853;

float WSat( float x ) { return clamp( x , 0.0 , 1.0 ); }
float2 WTurn( float2 p , float a ) { float c = cos( a ) , s = sin( a ); return float2( p.x * c - p.y * s , p.x * s + p.y * c ); }

// A wing is a line that bends. Walk out along it from the shoulder , adding up the angle as you go ,
// and each bit is a little later in the beat than the bit before it.
float WBend( float q , float root , float tip , float lag , float curl , float raise , float beat , float phase )
{
    return raise * ( 1.0 - .35 * q ) + curl * q * q + beat * ( root + tip * q ) * sin( W_TAU * ( phase - lag * q ) );
}

void WArm( float s , float root , float tip , float lag , float curl , float raise , float beat , float phase , out float2 p , out float an )
{
    p = float2( 0.0 , 0.0 );
    float ds = s / 6.0;
    for ( int i = 0; i < 6; i++ ) {
        float a = WBend( ( float( i ) + .5 ) * ds , root , tip , lag , curl , raise , beat , phase );
        p += ds * float2( cos( a ) , sin( a ) );
    }
    an = WBend( s , root , tip , lag , curl , raise , beat , phase );
}

// ── A bat's bones ────────────────────────────────────────────────────────────────────────────────────
// Upper arm , forearm , three fingers , thigh , shin , foot. Each has one length and keeps it: a joint is found by bending
// the elbow or the knee until the hand or the foot gets there , and if it can't get there it stops short.
// Skin is stretched over whatever the bones do.
struct WBones
{
    float3 sho , elb , wri;             // arm
    float3 t3 , t4 , t5;                // finger ends , front to back
    float3 thumb;                       // which way the thumb points
    float3 hip , kne , ank , toe;       // leg
    float3 pal;                         // which way the sole faces
    float3 tail;                        // end of the tail
    float  shut , grab;
};

static const float WB_ARM = .088 , WB_FORE = .152 , WB_D3 = .262 , WB_D4 = .228 , WB_D5 = .195;
static const float WB_THIGH = .070 , WB_SHIN = .088 , WB_FOOT = .040;
static const float3 WB_SHO = float3( .034 , .012 , .062 ) , WB_HIP = float3( .020 , .0 , -.098 );

float3 WUnit( float3 v ) { return v / max( length( v ) , .0001 ); }
// out along the wing by an angle in its plane , with the plane raised
float3 WOut( float inward , float raised ) { return float3( cos( inward ) * cos( raised ) , cos( inward ) * sin( raised ) , sin( inward ) ); }

// two bones , root to end , with the joint toward the pole
void WJoint( float3 root , float3 goal , float la , float lb , float3 pole , out float3 mid , out float3 end )
{
    float3 d = goal - root;
    float  l = length( d );
    float3 n = d / max( l , .0001 );
    l = clamp( l , abs( la - lb ) + .003 , ( la + lb ) * .9985 );
    end = root + n * l;
    float x = ( la * la - lb * lb + l * l ) / ( 2.0 * l );
    float h = sqrt( max( la * la - x * x , 0.0 ) );
    float3 q = pole - n * dot( pole , n );
    mid = root + n * x + WUnit( q ) * h;
}

// Everything on its right side: the left is the same with x turned round
void WBatBones( float side , WingedMoment m , out WBones o )
{
    float4 hand = side < 0.0 ? m.handL : m.handR;
    float4 foot = side < 0.0 ? m.footL : m.footR;
    hand.x *= side; foot.x *= side;
    float up   = sin( W_TAU * m.phase );
    float heave = -.022 * up * m.beat;
    float fold = side < 0.0 ? m.foldL : m.foldR;
    // the hand closes on the way up and opens on the way down
    float rising = max( 0.0 , cos( W_TAU * ( m.phase - .1 ) ) ) * m.beat;
    float f = WSat( fold + .10 * rising );
    float g = WSat( fold + .42 * rising );          // the hand folds more than the arm does
    f = f * f * ( 3.0 - 2.0 * f ); g = g * g * ( 3.0 - 2.0 * g );
    float loose = ( m.luck - .5 ) * 2.0;

    o.sho = WB_SHO + float3( -.004 * f , heave , 0.0 );
    float a1 = WBend( .10 , .62 , .42 , .13 , -.38 , m.lift + .12 , m.beat , m.phase );
    float a2 = WBend( .38 , .62 , .42 , .13 , -.38 , m.lift + .12 , m.beat , m.phase );
    float a3 = WBend( .78 , .62 , .42 , .13 , -.38 , m.lift + .12 , m.beat , m.phase );
    // spread , and shut like a cloak: elbows by the hips , wrists by the chin , fingers back across the belly
    float over = side * .012;                         // one wing lies over the other
    float3 h = WUnit( lerp( WOut( -.58 , a1 ) , float3( .52 , -.42 + .05 * loose , -.78 ) , f ) );
    float3 r = WUnit( lerp( WOut( .30 , a2 ) , float3( -.20 , -.26 + .04 * loose , .95 ) , f ) );
    o.elb = o.sho + h * WB_ARM;
    o.wri = o.elb + r * WB_FORE;
    o.grab = hand.w;
    if ( hand.w > 0.0 ) {
        float3 goal = lerp( o.wri , hand.xyz , smoothstep( 0.0 , 1.0 , hand.w ) );
        float3 e , w;
        WJoint( o.sho , goal , WB_ARM , WB_FORE , o.elb - o.sho + float3( .05 , .02 , -.05 ) , e , w );
        o.elb = e; o.wri = w;
    }
    float3 fore = WUnit( o.wri - o.elb );
    float3 d3 = WUnit( lerp( WOut( -.24 , a3 ) , float3( -.27 , -.05 - over , -.96 ) , g ) );
    float3 d4 = WUnit( lerp( WOut( -.86 , a3 - .06 ) , float3( -.09 , -.03 - over , -.99 ) , g ) );
    float3 d5 = WUnit( lerp( WOut( -1.40 , a3 - .16 ) , float3( .13 , .05 , -.98 ) , g ) );
    if ( hand.w > 0.0 ) {
        // standing on it: the fingers fold back along the forearm and stick out behind
        float3 b = -fore;
        float  k = hand.w * .92;
        d3 = WUnit( lerp( d3 , b + float3( .34 , -.10 , -.10 ) , k ) );
        d4 = WUnit( lerp( d4 , b + float3( .30 , -.16 , -.30 ) , k ) );
        d5 = WUnit( lerp( d5 , b + float3( .18 , -.20 , -.52 ) , k ) );
    }
    o.t3 = o.wri + d3 * WB_D3;
    o.t4 = o.wri + d4 * WB_D4;
    o.t5 = o.wri + d5 * WB_D5;
    o.thumb = WUnit( lerp( fore * .5 + float3( .1 , .25 , .85 ) , WUnit( hand.xyz - o.elb ) , hand.w ) );
    o.shut = g;

    // legs trail out behind and spread the skin , or reach
    o.hip = WB_HIP + float3( 0.0 , heave * .6 , 0.0 );
    float swim = m.beat * ( .035 * sin( W_TAU * ( m.phase - .22 ) ) );
    float3 rest = o.hip + float3( .062 - .035 * f + .01 * loose , -.012 + swim , -.150 );
    float3 way  = WUnit( float3( .30 - .2 * f , -.05 , -1.0 ) );
    float  w = smoothstep( 0.0 , 1.0 , foot.w );
    if ( foot.w > 0.0 ) {
        float3 d = foot.xyz - o.hip;
        way  = WUnit( lerp( way , WUnit( d ) , w ) );
        rest = lerp( rest , foot.xyz - way * WB_FOOT , w );
    }
    WJoint( o.hip , rest , WB_THIGH , WB_SHIN , float3( 1.0 , .75 , .25 ) , o.kne , o.ank );
    if ( foot.w > 0.0 ) way = WUnit( lerp( way , foot.xyz - o.ank , w ) );
    o.toe = o.ank + way * WB_FOOT;
    o.pal = WUnit( float3( .1 , -1.0 , .2 ) - way * dot( float3( .1 , -1.0 , .2 ) , way ) );
    o.tail = float3( 0.0 , -.006 + swim * .7 , -.128 ) + WUnit( float3( 0.0 , lerp( -.10 , o.ank.y - o.hip.y , .6 ) , o.ank.z - o.hip.z ) ) * .085;
}

// The wing's skin. From the body out to the fifth finger it hangs between arm and leg; past that it's a fan from the wrist
float3 WBatSkin( float s , float c , WBones o , WingedMoment m )
{
    float push = cos( W_TAU * ( m.phase - .13 * s ) ) * m.beat;
    if ( s <= .42 ) {
        float u = s / .42;
        float ue = WB_ARM / ( WB_ARM + WB_FORE );
        float3 flank = o.hip + float3( -.006 , .004 , .012 ) , pit = o.sho - float3( .012 , 0.0 , 0.0 );
        float3 lead = u < ue ? lerp( pit , o.elb , u / ue ) : lerp( o.elb , o.wri , ( u - ue ) / ( 1.0 - ue ) );
        float3 fifth = lerp( o.wri , o.t5 , c );
        // down the flank , down the leg
        float3 body = c < .52 ? lerp( pit , flank , c / .52 ) + float3( .012 * sin( 6.0 * c ) , 0.0 , 0.0 ) : c < .75 ? lerp( flank , o.kne , ( c - .52 ) / .23 ) : lerp( o.kne , o.ank , ( c - .75 ) / .25 );
        float3 trail = lerp( o.ank , o.t5 , u );
        trail = lerp( trail , o.elb , ( .30 - .14 * o.shut ) * sin( 3.14159 * u ) );
        float3 p = lerp( lead , trail , c ) + lerp( body , fifth , u ) - lerp( lerp( pit , o.ank , c ) , lerp( o.wri , o.t5 , c ) , u );
        float belly = sin( 3.14159 * c ) * sin( 3.14159 * u );
        p.y += ( .030 - .040 * push ) * belly * ( 1.0 - o.shut ) - .016 * o.shut * belly;
        return p;
    }
    float t = ( s - .42 ) / .58;
    float k = t < .48 ? t / .48 : ( t - .48 ) / .52;
    float3 a = t < .48 ? o.t5 : o.t4 , b = t < .48 ? o.t4 : o.t3;
    float3 da = a - o.wri , db = b - o.wri;
    float  l = lerp( length( da ) , length( db ) , k );
    float3 d = WUnit( lerp( da , db , k ) );
    float  dip = sin( 3.14159 * k );
    float3 p = o.wri + d * ( l * c * ( 1.0 - .17 * dip * c * ( 1.0 - .6 * o.shut ) ) );
    // fingers bend a little , and the skin between them bellies
    float3 n = WUnit( cross( db , da ) + float3( 0.0 , .0004 , 0.0 ) );
    p -= n * ( c * ( 1.0 - c ) * ( .055 + .05 * push ) * ( 1.0 - .75 * o.shut ) );
    p += n * ( dip * sin( 3.14159 * c ) * ( .016 - .022 * push + .012 * o.shut ) );
    return p;
}

float3 WAlong( float3 a , float3 b , float3 c , float3 d , float t , out float3 dir )
{
    // along three bones , with the corners rounded only as much as a joint is thick
    if ( t < .3333 ) { dir = b - a; return lerp( a , b , t * 3.0 ); }
    if ( t < .6667 ) { dir = c - b; return lerp( b , c , t * 3.0 - 1.0 ); }
    dir = d - c; return lerp( c , d , t * 3.0 - 2.0 );
}

void WBat( float4 a , float4 b , float4 n , WingedMoment m , out float3 P , out float3 N )
{
    P = b.xyz; N = n.xyz;
    float side = a.y , s = a.z , c = a.w;
    float up = sin( W_TAU * m.phase );
    if ( a.x < .5 ) {
        // fur and ears. The body heaves against the beat , and the neck bends to look
        float h = smoothstep( .055 , .115 , P.z );
        if ( n.w > .5 && n.w < 1.5 ) { P.x += .006 * sin( m.time * 13.0 + side ) * ( 1.0 - m.beat ); h = 1.0; }
        float2 nk = float2( .004 , .07 );
        float nod = 1.0 * m.pose * h , look = .85 * m.turn * h;
        P.yz = nk + WTurn( P.yz - nk , -nod ); N.yz = WTurn( N.yz , -nod );
        P.xz = float2( 0.0 , .07 ) + WTurn( P.xz - float2( 0.0 , .07 ) , -look ); N.xz = WTurn( N.xz , -look );
        P.y -= .022 * up * m.beat * ( 1.0 - .5 * abs( P.z ) );
        P.xy *= 1.0 + .03 * sin( m.time * 5.0 + m.luck * 40.0 ) * ( 1.0 - m.beat ) * smoothstep( .12 , .0 , abs( P.z ) );
        return;
    }
    WBones o;
    WBatBones( side , m , o );
    if ( a.x < 1.5 ) {
        P = WBatSkin( s , c , o , m );
        float e = .02;
        float s1 = s > .5 ? s - e : s + e , c1 = c > .5 ? c - e : c + e;
        if ( s > .40 && s < .5 ) s1 = s + e;
        float3 ps = ( WBatSkin( s1 , max( c , .03 ) , o , m ) - WBatSkin( s , max( c , .03 ) , o , m ) ) * ( s1 > s ? 1.0 : -1.0 );
        float3 pc = ( WBatSkin( s , c1 , o , m ) - P ) * ( c1 > c ? 1.0 : -1.0 );
        N = cross( pc , ps );
        N = dot( N , N ) > 1e-12 ? normalize( N ) : float3( 0.0 , 1.0 , 0.0 );
    } else if ( a.x < 2.5 ) {
        // the skin between the legs , round the tail , which goes with both of them
        WBones q;
        WBatBones( -side , m , q );
        o.tail = ( o.tail + q.tail ) * .5;
        float3 leg = c < .4 ? lerp( o.hip , o.kne , c / .4 ) : lerp( o.kne , o.ank , ( c - .4 ) / .6 );
        float3 mid = lerp( float3( 0.0 , .004 , -.1 ) , o.tail , c );
        P = lerp( mid , leg , s );
        P = lerp( P , float3( 0.0 , .0 , -.11 ) , .22 * c * c * sin( 3.14159 * s ) );
        P.y -= .012 * sin( 3.14159 * s ) * c;
        N = WUnit( cross( o.ank - o.hip , o.tail - o.ank ) + float3( 0.0 , .0002 , 0.0 ) );
    } else if ( a.x < 3.5 ) {
        // limbs. n.w says which: 3 arm , 4 leg
        float3 dir , at;
        bool arm = n.w < 3.5;
        if ( arm ) at = WAlong( o.sho , o.elb , o.wri , o.wri + o.thumb * .034 , s , dir );
        else       at = WAlong( o.hip , o.kne , o.ank , o.ank + ( o.toe - o.ank ) * .45 , s , dir );
        dir = WUnit( dir );
        float3 x = WUnit( cross( dir , float3( .31 , .9 , .3 ) ) ) , y = cross( x , dir );
        N = x * b.x + y * b.y;
        P = at + N * b.w;
    } else {
        // toes: five hooks , open when it's reaching and shut on whatever it has
        float hold = side < 0.0 ? m.footL.w : m.footR.w;
        float shut = smoothstep( .93 , 1.0 , hold );
        float3 d = WUnit( o.toe - o.ank );
        float3 x = WUnit( cross( d , o.pal ) );
        float fan = c * lerp( .34 + .16 * smoothstep( .1 , .8 , hold ) , .30 , shut );
        float curl = s * lerp( .5 , 2.5 , shut );
        float3 ray = WUnit( d * cos( fan ) + x * sin( fan ) );
        float l = WB_FOOT * .62;
        P = o.ank + ( o.toe - o.ank ) * .42 + x * ( c * .0035 ) + ray * ( l * sin( curl ) / max( curl , .01 ) * s ) + o.pal * ( l * ( 1.0 - cos( curl ) ) / max( curl , .01 ) * s );
        N = x * b.x + cross( ray , x ) * b.y;
        P += N * b.w * ( 1.0 - .75 * s );
    }
    P.x *= side; N.x *= side;
}

void WSwallow( float4 a , float4 b , float4 n , WingedMoment m , out float3 P , out float3 N )
{
    P = b.xyz; N = n.xyz;
    float side = a.y , s = a.z , c = a.w;
    float up = sin( W_TAU * m.phase );
    if ( a.x < .5 ) {
        P.y -= .014 * up * m.beat;
        // the head turns by itself
        float h = smoothstep( .07 , .12 , P.z );
        P.xz = lerp( P.xz , WTurn( P.xz - float2( 0.0 , .07 ) , -m.turn * .9 ) + float2( 0.0 , .07 ) , h );
        return;
    }
    if ( a.x > 2.5 ) {
        // tail: a short square fan
        float open = .1 + .62 * m.pose;
        float an = ( c * open + .02 ) * side;
        float notch = 1.0 - .1 * ( 1.0 - c );
        P = b.xyz + float3( sin( an ) * b.w * s * notch + side * .012 * s , -.02 * s * s * m.pose * 2.0 , -cos( an ) * b.w * s * notch );
        N = normalize( float3( side * .25 * c , 1.0 , 0.0 ) );
        return;
    }
    float fold = side < 0.0 ? m.foldL : m.foldR;
    float rising = max( 0.0 , cos( W_TAU * ( m.phase - .06 ) ) ) * m.beat;
    float f = WSat( fold + .26 * rising );
    float2 p; float an;
    WArm( s , .72 , .3 , .1 , -.2 , m.lift + .05 , m.beat , m.phase , p , an );
    // sweep: the hand swings back from the wrist
    float sw = f * 1.15;
    float2 q = float2( p.x * .5 , b.z );
    float2 wrist = float2( .17 , .06 );
    float h = smoothstep( .2 , .5 , s );
    q = lerp( q , wrist + WTurn( q - wrist , -sw ) , h );
    q.x *= 1.0 - .25 * f;
    float push = cos( W_TAU * ( m.phase - .1 * s ) ) * m.beat;
    float3 open3 = float3( .028 + q.x , .016 + p.y * .5 + .012 * sin( 3.14159 * c ) - .02 * push * c * s , q.y );
    float3 openN = normalize( float3( -sin( an ) , cos( an ) , .2 * cos( 3.14159 * c ) - .3 * push * c ) );
    float3 shut3 = float3( .047 - .03 * s + .006 * c , .024 - .035 * c * ( 1.0 - s ) , .075 - .33 * s - .045 * c );
    float3 shutN = normalize( float3( 1.0 , .5 - c , 0.0 ) );
    float k = smoothstep( .6 , 1.0 , f );
    P = lerp( open3 , shut3 , k );
    N = normalize( lerp( openN , shutN , k ) );
    P.x *= side; N.x *= side;
}

// Swimming: a wave that grows toward the tail
float WFishWave( float z , WingedMoment m )
{
    float t = WSat( ( .3 - z ) / .9 );
    return m.beat * ( .018 + .135 * t * t ) * sin( W_TAU * ( m.phase - .62 * t ) );
}

void WFish( float4 a , float4 b , float4 n , WingedMoment m , out float3 P , out float3 N )
{
    P = b.xyz; N = n.xyz;
    float side = a.y , s = a.z , c = a.w;
    float2 hinge = float2( 0.0 , .13 );                // the body tips about its shoulders and the wings don't
    if ( a.x > .5 && a.x < 2.5 ) {
        bool back = a.x > 1.5;
        float fold = side < 0.0 ? m.foldL : m.foldR;
        if ( back ) fold = WSat( fold * 1.7 );          // the back pair opens after the front pair
        float open = n.x , shut = 1.5 + .1 * c;
        float an = lerp( open , shut , fold );
        float len = b.w * s;
        float dr = back ? -.12 : .02;                   // a little droop behind , a little raise in front
        float bend = m.lift * 1.5 + dr + ( .2 * s * s + .03 * sin( m.time * 21.0 + c * 7.0 + m.luck * 40.0 ) * s ) * ( 1.0 - fold );
        float3 root = b.xyz;
        root.yz = hinge + WTurn( root.yz - hinge , m.pose );
        root.x = root.x + ( back ? .0 : .008 );
        float3 d = float3( cos( an ) * cos( bend ) , sin( bend ) * ( 1.0 - fold ) , -sin( an ) );
        // shut , they lie along the flank and tip up with it
        float3 along = d;
        along.yz = lerp( d.yz , WTurn( d.yz , m.pose ) , fold );
        along.x += .05 * fold * ( 1.0 - s );
        P = root + along * len;
        P.x += fold * .012;
        // pleats
        float pleat = sin( c * 3.14159 * 14.0 );
        P.y += .006 * pleat * s * ( 1.0 - .5 * fold );
        N = normalize( lerp( float3( .12 * pleat - sin( bend ) , 1.0 , .3 * pleat ) , float3( 1.0 , .3 , 0.0 ) , fold ) );
        P.x *= side; N.x *= side;
        return;
    }
    float w = WFishWave( P.z , m );
    P.yz = hinge + WTurn( P.yz - hinge , m.pose );
    N.yz = WTurn( N.yz , m.pose );
    P.x += w;
    if ( a.x > 2.5 ) N = float3( 1.0 , 0.0 , .2 );
}

void WManta( float4 a , float4 b , float4 n , WingedMoment m , out float3 P , out float3 N )
{
    P = b.xyz; N = n.xyz;
    float side = a.y , s = a.z , c = a.w;
    float up = sin( W_TAU * ( m.phase + .06 ) );
    float heave = -.03 * up * m.beat;
    if ( a.x < .5 ) { P.y += heave; return; }
    if ( a.x > 2.5 && a.x < 3.5 ) {
        float t = s;
        P.y += heave * ( 1.0 - t ) + .05 * t * sin( m.time * .9 - t * 3.0 + m.luck * 9.0 );
        P.x += .05 * t * sin( m.time * .7 - t * 2.4 + m.luck * 20.0 ) - m.turn * .12 * t * t;
        return;
    }
    if ( a.x > 3.5 ) {
        // the two horns. Rolled into points when it travels , open like hands when it eats
        float open = WSat( m.pose );
        float roll = lerp( 5.2 , .9 , open );
        float l = lerp( .1 , .125 , open ) * s;
        float wide = lerp( .02 , .05 , open ) * ( 1.0 - .55 * s * s );
        float an = ( c - .5 ) * roll;
        float3 dir = normalize( float3( lerp( .1 , -.12 , open ) , lerp( -.1 , -.42 , open ) , 1.0 ) );
        P = float3( .083 , -.008 , .178 ) + dir * l + float3( cos( an ) * wide * .5 , sin( an ) * wide , 0.0 );
        P.y += heave;
        N = float3( cos( an ) , sin( an ) , 0.0 );
        P.x *= side; N.x *= side;
        return;
    }
    // the outside wing does the work in a turn , the inside one holds
    float work = 1.0 - .8 * max( 0.0 , m.turn * side );
    float flip = 1.0 + .5 * max( 0.0 , -m.turn * side );
    // out of the water: the tips are only skin , they hang back from wherever it goes ( foldL ) and sweep back ( foldR )
    float droop = 1.15 * m.foldL , sweep = m.foldR;
    float2 p; float an;
    float t2 = max( 0.0 , ( s - .1 ) / .9 );
    WArm( t2 , .16 , .92 , .34 , .1 - droop , m.lift , m.beat * work * flip , m.phase , p , an );
    float x = min( s , .1 ) * .5 + p.x * .45;
    float top = a.x < 1.5 ? 1.0 : -1.0;
    // thick in the middle , thin as paper at the tips
    float prof = pow( 4.0 * c * ( 1.0 - c ) , .62 ) * ( 1.1 - .35 * c );
    float thick = ( .062 * exp( -s * s * 26.0 ) + .021 * ( 1.0 - s ) ) * prof * ( top > 0.0 ? 1.0 : .72 );
    // the back edge trails after the front one
    float2 pt; float ant;
    WArm( t2 , .16 , .92 , .34 , .1 - droop , m.lift , m.beat * work * flip , m.phase - .1 * c , pt , ant );
    // both halves meet in the middle , so nothing slides sideways there
    float mid = smoothstep( 0.0 , .12 , s );
    P = float3( x - sin( ant ) * thick * top * mid , pt.y * .45 + cos( ant ) * thick * top + heave , b.z - .3 * sweep * s * s );
    P.x *= 1.0 - .16 * sweep * s;
    float dz = -( 1.0 - 2.0 * c ) * .5 * ( .35 + exp( -s * s * 9.0 ) );
    N = normalize( float3( -sin( ant ) * top * mid + s * exp( -s * s * 12.0 ) * 1.6 , cos( ant ) * top , -dz ) );
    P.x *= side; N.x *= side;
}

void WBee( float4 a , float4 b , float4 n , WingedMoment m , out float3 P , out float3 N )
{
    P = b.xyz; N = n.xyz;
    float side = a.y , s = a.z , c = a.w;
    if ( a.x < .5 ) {
        // the tail end pumps
        if ( n.w < .5 ) { float bend = s * s * ( .10 + .05 * sin( m.time * 7.0 + m.luck * 30.0 ) ); P.y -= bend; }
        return;
    }
    if ( a.x > 2.5 ) {
        // legs: tucked up to travel , hanging to land
        float t = s * ( 1.0 - m.pose ) * .8;
        P.y += t * .24; P.z -= t * .16;
        P.x += side * .02 * sin( m.time * 9.0 + b.w * 2.0 ) * s;
        return;
    }
    float fold = side < 0.0 ? m.foldL : m.foldR;
    float3 hinge = float3( .06 , .12 , .06 );
    float l = s * .5 , sw;
    float2 q;
    if ( a.x < 1.5 ) { sw = 1.15 * sin( W_TAU * m.phase ) * m.beat - .1; q = float2( l , b.z ); }
    else             { sw = ( c * 2.0 - 1.0 ) * 1.2 * m.beat - .1;       q = float2( l , 0.0 ); }
    // the blur the eye sees is the whole sweep; the wing itself is somewhere in it
    q = WTurn( q , sw * ( 1.0 - fold ) );
    float3 open3 = hinge + float3( q.x , .05 + .1 * abs( sw ) * s , q.y );
    float3 shut3 = hinge + float3( .02 + .16 * s - b.z * .5 , .06 - .02 * s , -l * 1.05 + b.z * .3 );
    P = lerp( open3 , shut3 , smoothstep( .3 , 1.0 , fold ) );
    N = float3( 0.0 , 1.0 , 0.0 );
    P.x *= side;
}

void WingedVertex( float4 a , float4 b , float4 n , WingedMoment m , out float3 P , out float3 N )
{
#if WINGED_KIND == 0
    WBat( a , b , n , m , P , N );
#elif WINGED_KIND == 1
    WSwallow( a , b , n , m , P , N );
#elif WINGED_KIND == 2
    WFish( a , b , n , m , P , N );
#elif WINGED_KIND == 3
    WManta( a , b , n , m , P , N );
#else
    WBee( a , b , n , m , P , N );
#endif
}

// ── Paint ────────────────────────────────────────────────────────────────────────────────────────────

float WHash( float2 p ) { return frac( sin( dot( p , float2( 41.3 , 289.1 ) ) ) * 43758.5453 ); }
float WNoise( float2 p )
{
    float2 i = floor( p ) , f = frac( p );
    f = f * f * ( 3.0 - 2.0 * f );
    return lerp( lerp( WHash( i ) , WHash( i + float2( 1.0 , 0.0 ) ) , f.x ) , lerp( WHash( i + float2( 0.0 , 1.0 ) ) , WHash( i + float2( 1.0 , 1.0 ) ) , f.x ) , f.y );
}
// a drawn line: 1 on it , 0 off it , w wide , soft by its own size on screen
float WLine( float d , float w , float px ) { return 1.0 - smoothstep( w - px , w + px , abs( d ) ); }

struct WingedPaint
{
    float3 paint;
    float  thin;        // how much light comes through from behind
    float  shine;
    float  glow;
    float  alpha;
};

// a: part , side , along , across. b.xyz: where on the body. n.w: which bit
WingedPaint WingedColour( float4 a , float3 b , float bit , float luck , float2 px )
{
    WingedPaint o;
    o.paint = float3( .5 , .5 , .5 ); o.thin = 0.0; o.shine = .1; o.glow = 0.0; o.alpha = 1.0;
    float s = a.z , c = a.w;
#if WINGED_KIND == 0
    float3 fur = lerp( float3( .235 , .135 , .12 ) , float3( .46 , .25 , .15 ) , luck );
    if ( a.x < .5 ) {
        float f = WNoise( float2( c * 46.0 , s * 13.0 ) );
        o.paint = fur * ( .72 + .6 * f );
        o.paint = lerp( o.paint , fur * 1.7 + float3( .1 , .06 , .03 ) , smoothstep( .32 , .6 , abs( c - .5 ) < .17 ? 1.0 - abs( c - .5 ) * 3.0 : 0.0 ) * .7 );
        if ( bit > .5 ) o.paint = float3( .2 , .09 , .1 );
        if ( bit < .5 && s < .06 ) o.paint = float3( .16 , .08 , .08 );
        // a small black eye each side
        float2 e = float2( ( s - .135 ) * .30 , ( abs( c - .5 ) - .30 ) * .15 );
        float eye = bit < .5 ? 1.0 - smoothstep( .0042 , .0056 , length( e ) ) : 0.0;
        o.paint = lerp( o.paint , float3( .02 , .015 , .02 ) , eye );
        o.paint += .8 * eye * ( 1.0 - smoothstep( .0008 , .0018 , length( e - float2( .0008 , .0016 ) ) ) );
        o.shine = .06 + .3 * eye;
    } else if ( a.x > 2.5 ) {
        // bare bones under thin skin: warm , paler toward the claws
        o.paint = lerp( float3( .30 , .13 , .12 ) , float3( .62 , .34 , .26 ) , a.x > 3.5 ? .55 + .45 * s : ( bit < 3.5 ? smoothstep( .3 , .75 , s ) : smoothstep( .1 , .8 , s ) ) );
        if ( a.x > 3.5 ) o.paint = lerp( o.paint , float3( .10 , .07 , .07 ) , smoothstep( .72 , .9 , s ) );
        if ( a.x < 3.5 && bit < 3.5 ) o.paint = lerp( o.paint , float3( .10 , .07 , .07 ) , smoothstep( .88 , .97 , s ) );
        o.shine = .12;
    } else {
        // skin between bones , like leaded glass with a lamp behind it
        float3 skin = lerp( float3( .13 , .05 , .11 ) , float3( .27 , .085 , .10 ) , luck );
        float vein = 0.0;
        if ( a.x < 1.5 ) {
            if ( s > .405 ) {
                // finger bones , with knuckles
                float t = ( s - .42 ) / .58 , w = .016 / max( c , .10 ) , q = px.x / .58;
                float knob = 1.0 + .7 * exp( -( c - .42 ) * ( c - .42 ) * 700.0 ) + .5 * exp( -( c - .72 ) * ( c - .72 ) * 900.0 );
                vein = max( vein , WLine( t , w * knob * .8 , q ) );
                vein = max( vein , WLine( t - .48 , w * knob * .7 , q ) );
                vein = max( vein , WLine( t - 1.0 , w * knob , q ) );
            }
            // little muscles in the skin , running from the arm to the edge
            float fine = abs( frac( s * 16.0 + .25 * sin( c * 5.0 ) ) - .5 );
            float mus = ( s < .42 ? 1.0 : 0.0 ) * ( 1.0 - smoothstep( .05 , .13 , fine ) ) * smoothstep( .08 , .25 , c ) * smoothstep( 1.0 , .75 , c ) * .35;
            float w2 = WNoise( float2( s * 26.0 , c * 7.0 ) );
            skin *= .75 + .5 * w2;
            // the edge of the skin catches the light
            skin *= 1.0 + .5 * smoothstep( .95 , 1.0 , c );
            o.paint = lerp( skin , float3( .5 , .24 , .16 ) , max( vein * .85 , mus ) );
        } else o.paint = skin * ( .8 + .4 * WNoise( float2( s * 9.0 , c * 6.0 ) ) );
        o.thin = 1.0 - .7 * vein; o.shine = .16;
    }
#elif WINGED_KIND == 1
    float3 blue = lerp( float3( .035 , .085 , .24 ) , float3( .05 , .13 , .30 ) , luck );
    float3 rust = float3( .47 , .14 , .055 ) , cream = float3( .80 , .66 , .47 );
    if ( a.x < .5 ) {
        float d = cos( c * W_TAU );                     // 1 on the back , -1 on the belly
        float3 back = blue * ( .8 + .5 * WNoise( float2( c * 30.0 , s * 24.0 ) ) );
        o.paint = lerp( cream * ( .85 + .2 * WNoise( float2( c * 40.0 , s * 30.0 ) ) ) , back , smoothstep( -.05 , .35 , d ) );
        float head = 1.0 - smoothstep( .24 , .34 , s );
        o.paint = lerp( o.paint , rust , head * ( 1.0 - smoothstep( -.2 , .3 , d ) ) );                       // cheeks and throat
        o.paint = lerp( o.paint , blue * .8 , head * smoothstep( .35 , .55 , d ) );                             // cap
        o.paint = lerp( o.paint , float3( .95 , .86 , .66 ) , ( 1.0 - smoothstep( .1 , .135 , s ) ) * smoothstep( .06 , .075 , s ) * smoothstep( .1 , .4 , d ) );   // pale forehead
        o.paint = lerp( o.paint , float3( .74 , .37 , .17 ) , smoothstep( .74 , .8 , s ) * smoothstep( .1 , .4 , d ) );    // rump
        if ( s < .07 ) o.paint = float3( .03 , .03 , .05 );
        float eye = length( float2( ( abs( c - .5 ) - .27 ) * 1.1 , ( s - .165 ) * 1.4 ) );
        o.paint = lerp( o.paint , float3( .01 , .01 , .02 ) , 1.0 - smoothstep( .022 , .03 , eye ) );
        o.shine = .5 * smoothstep( .2 , .6 , d );
    } else {
        float f = a.x < 1.5 ? frac( s * 17.0 + c * 1.6 ) : frac( c * 5.0 );
        float edge = WLine( f - .5 , .5 , .12 ) * ( .55 + .45 * smoothstep( 0.0 , .3 , f ) );
        float cov = a.x < 1.5 ? 1.0 - smoothstep( .32 , .4 , c + .05 * sin( s * 60.0 ) ) : 0.0;
        o.paint = lerp( float3( .085 , .075 , .085 ) * ( .7 + .7 * edge ) , blue * 1.2 , cov );
        o.thin = .45; o.shine = .15 + .4 * cov;
    }
#elif WINGED_KIND == 2
    if ( a.x < .5 || a.x > 2.5 ) {
        float d = bit > .5 ? .3 : cos( c * W_TAU );
        float3 back = float3( .03 , .10 , .30 ) , flank = float3( .62 , .78 , .86 ) , belly = float3( .96 , .94 , .86 );
        float scale = WNoise( float2( s * 60.0 , c * 44.0 ) );
        o.paint = lerp( belly , flank , smoothstep( -.75 , -.25 , d ) );
        o.paint = lerp( o.paint , back , smoothstep( .05 , .42 , d + .1 * scale ) );
        o.paint = lerp( o.paint , float3( .15 , .55 , .62 ) , WLine( d - .12 , .1 , .06 ) * .7 );
        if ( a.x > 2.5 ) { o.paint = lerp( back , float3( .4 , .45 , .5 ) , s * .6 ); o.thin = .5; }
        if ( bit > 2.5 && bit < 3.5 ) o.paint = float3( .01 , .015 , .03 );
        if ( bit > 3.5 ) o.paint = back * 1.3;
        o.shine = .75;
    } else {
        // ribs , spots and a pale edge , as on the real ones , with the colours turned up
        float ribs = 14.0;
        float r = WLine( frac( c * ribs ) - .5 , .10 , px.y * ribs );
        float3 glass = lerp( float3( .10 , .30 , .46 ) , float3( .72 , .40 , .30 ) , smoothstep( .05 , .95 , c * .75 + .25 * luck ) );
        glass = lerp( glass , float3( .86 , .80 , .62 ) , smoothstep( .72 , 1.0 , s ) );
        float2 g = float2( c * ribs , s * 9.0 );
        float2 id = floor( g );
        float sp = length( ( frac( g ) - .5 ) * float2( 1.0 , .8 ) );
        float spot = ( 1.0 - smoothstep( .2 , .27 , sp ) ) * step( .45 , WHash( id + floor( luck * 9.0 ) ) ) * step( .25 , s ) * step( s , .86 );
        o.paint = lerp( glass , float3( .035 , .05 , .12 ) , max( r * .8 , spot ) );
        o.thin = 1.0 - .8 * r; o.shine = .35; o.alpha = .93;
    }
#elif WINGED_KIND == 3
    bool top = a.x < 1.5 || ( a.x > 2.5 && a.x < 3.5 );
    float3 ink = lerp( float3( .022 , .034 , .075 ) , float3( .035 , .05 , .095 ) , luck );
    if ( top ) {
        o.paint = ink * ( .8 + .5 * WNoise( float2( b.x * 60.0 , b.z * 60.0 ) ) );
        // white shoulders
        float sh = smoothstep( .05 , .085 , b.z - .02 - abs( abs( b.x ) - .12 ) * .55 + .015 * WNoise( b.xz * 50.0 ) ) * smoothstep( .035 , .075 , abs( b.x ) ) * ( 1.0 - smoothstep( .19 , .26 , abs( b.x ) ) );
        o.paint = lerp( o.paint , float3( .72 , .76 , .78 ) , sh * .9 * step( a.x , 1.5 ) );
        // a constellation along each wing , different on every one of them
        float2 g = float2( abs( b.x ) * 26.0 , b.z * 26.0 );
        float2 id = floor( g );
        float r = WHash( id + floor( luck * 31.0 ) );
        float d = length( frac( g ) - .5 - ( float2( WHash( id + 7.0 ) , WHash( id + 3.0 ) ) - .5 ) * .5 );
        float star = ( 1.0 - smoothstep( .05 + .09 * r , .10 + .12 * r , d ) ) * step( .74 , r ) * smoothstep( .1 , .3 , s ) * step( a.x , 1.5 );
        o.paint = lerp( o.paint , float3( .55 , .80 , .86 ) , star * .9 );
        o.glow = star * .35;
        o.shine = .22;
    } else {
        float ed = max( smoothstep( .86 , 1.0 , c ) , smoothstep( .72 , .98 , s ) );
        o.paint = lerp( float3( .86 , .88 , .86 ) , float3( .19 , .23 , .3 ) , ed );
        // gills , and its own spots by which people tell them apart
        float gill = 0.0;
        for ( int i = 0; i < 5; i++ ) gill = max( gill , WLine( b.z - .085 + float( i ) * .028 - abs( b.x ) * .35 , .0035 , .002 ) );
        gill *= smoothstep( .03 , .04 , abs( b.x ) ) * ( 1.0 - smoothstep( .075 , .085 , abs( b.x ) ) );
        float2 g = b.xz * 30.0 + luck * 17.0;
        float r = WHash( floor( g ) );
        float sp = ( 1.0 - smoothstep( .12 + .2 * r , .2 + .24 * r , length( frac( g ) - .5 ) ) ) * step( .78 , r ) * ( 1.0 - smoothstep( .1 , .2 , abs( b.x ) ) ) * step( b.z , .02 );
        o.paint = lerp( o.paint , float3( .06 , .07 , .1 ) , max( gill * .8 , sp ) );
        // the mouth
        float mouth = ( 1.0 - smoothstep( .07 , .085 , abs( b.x ) ) ) * ( 1.0 - smoothstep( .02 , .06 , c ) );
        o.paint = lerp( o.paint , float3( .02 , .02 , .035 ) , mouth );
        if ( a.x > 3.5 ) o.paint = lerp( ink * 1.6 , float3( .6 , .64 , .66 ) , step( .5 , c ) * .6 );
        o.shine = .15; o.thin = .25 * smoothstep( .4 , 1.0 , s );
    }
#else
    if ( a.x < .5 ) {
        float3 gold = lerp( float3( .86 , .46 , .07 ) , float3( .95 , .60 , .16 ) , luck );
        float fuzz = WNoise( float2( c * 30.0 , s * 16.0 ) );
        if ( bit < .5 ) {
            float st = smoothstep( .38 , .5 , abs( frac( s * 4.6 + .1 ) - .5 ) * 2.0 );
            o.paint = lerp( float3( .06 , .03 , .025 ) , gold , st * ( 1.0 - smoothstep( .8 , .95 , s ) ) );
            o.shine = .5;
        } else if ( bit < 1.5 ) { o.paint = gold * ( .45 + .75 * fuzz ); o.shine = .05; }
        else {
            o.paint = float3( .09 , .05 , .04 ) + .1 * fuzz;
            float eye = length( float2( abs( c - .5 ) - .25 , ( s - .45 ) * .5 ) );
            o.paint = lerp( o.paint , float3( .015 , .01 , .015 ) , 1.0 - smoothstep( .1 , .12 , eye ) );
            o.shine = .7;
        }
    } else if ( a.x > 2.5 ) { o.paint = float3( .08 , .045 , .03 ); if ( s > .3 && s < .8 ) o.paint = float3( .92 , .62 , .12 ) * .8; }
    else if ( a.x < 1.5 ) {
        float v = max( WLine( c , .06 , px.y ) , WLine( frac( s * 4.0 + c * 1.4 ) - .5 , .05 , px.x * 4.0 ) );
        o.paint = lerp( float3( .95 , .90 , .78 ) , float3( .4 , .24 , .1 ) , v );
        o.thin = 1.0; o.shine = .9; o.alpha = .42 + .4 * v;
    } else {
        o.paint = float3( 1.0 , .96 , .86 );
        o.alpha = .16 * smoothstep( 0.0 , .5 , s ) * ( .7 + .6 * abs( c * 2.0 - 1.0 ) );
        o.thin = 1.0; o.shine = 0.0;
    }
#endif
    return o;
}

#endif
