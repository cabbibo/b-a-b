using System.Collections.Generic;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// What a bird is like. Worked out from its asset , and then every bird is a little different from the next.
public class Traits
{
    public double speed , quick , react , gain , tol , wobble , waste , lead , keen , uneven , lean , tail , height , climb , rise , sink , hold , slope , drift;
    public double nerves , moody , jumpy , doubt , dwell , nosy , social , catching , tidy , nerve , room , hungryIn , meal , tiredIn , restIn , airFor , sitFor , sway , brisk , peck , breath;
    public readonly double[] born = new double[7];

    // the ones that differ from bird to bird: quick , moody , jumpy , doubt , brisk , dwell , keen , gain , waste
    public Traits( CrystalBirdSO b , double[] vary )
    {
        Flight f = b.flight; Mind m = b.mind; Ground g = b.ground;
        speed = f.speed; quick = f.quick * vary[0]; react = f.noticesAfter; gain = f.corrects * vary[7]; tol = f.letsGo; wobble = f.wobbles; waste = b.beat.glides * vary[8]; lead = f.rollsOutEarly; keen = f.turnsTight * vary[6];
        uneven = b.beat.uneven; lean = f.tucksInTurns; tail = f.steersWithTail; height = f.height; climb = f.climbs; rise = f.fastestUp; sink = f.fastestDown; hold = f.holdsHeight; slope = f.glideSlope; drift = f.drifts;
        nerves = Max( .02 , m.nerves ); moody = m.moods * vary[1]; jumpy = m.jumpy * vary[2]; doubt = m.doubts * vary[3]; dwell = m.takesItsTime * vary[5]; nosy = m.nosy; social = m.sociable; catching = m.catches; tidy = m.preens; nerve = m.fleesWithin; room = m.keepsApart;
        hungryIn = m.hungryAfter; meal = m.mealFills; tiredIn = m.tiredAfter; restIn = m.rests; airFor = m.staysUp; sitFor = m.staysDown;
        sway = g.shifts; brisk = g.walksFast * vary[4]; peck = g.peck; breath = g.breathes;
        born[0] = m.hungry; born[1] = m.scared; born[2] = m.curious; born[3] = m.tired; born[4] = m.lonely; born[5] = m.playful; born[6] = m.restless;
    }
}

// something a bird can look at
public interface ISeen { V3 At { get; } }
public class Spot : ISeen { public V3 p; public V3 At { get { return p; } } }
public class Crumbs : Spot { public double left = 1.2 , wait , hit = -9; public double? deep; }      // deep: under the water , as a height below its top
public class Bright : Spot { public double t , seen; }                 // something new lying about
public class Visitor : Spot { public double v , t , trust; }           // you

public enum Gaze { Far , Ahead , Food , You , Fright , Mate , Bright , Self , Sleep , Away , Spot }

// what a bird would like the air to do for it , this moment
public class Urge
{
    public double psi , alt , sp , vy , bank , land , D = 99 , nose , firm = 1;
    public double? br , vt;
    public bool   work;
}

// A mind with no states in it. Seven drives , each with a weight that never stops moving. What the bird looks at , where it goes , how fast ,
// how high and how it holds itself all come from the whole mix at once.
public class CrystalMind
{
    public const int HUNGRY = 0 , SCARED = 1 , CURIOUS = 2 , TIRED = 3 , LONELY = 4 , PLAYFUL = 5 , RESTLESS = 6;
    public static readonly string[] names = { "Hungry" , "Scared" , "Curious" , "Tired" , "Lonely" , "Playful" , "Restless" };

    // slow noise at four speeds on top of each other: a flicker , a whim , a mood and a kind of day
    static readonly double[] TAUS = { 1.3 , 5 , 19 , 64 } , AMP = { .07 , .13 , .18 , .17 };

    readonly CrystalBird b;
    readonly Chance r;
    readonly double[,] n = new double[7 , 4];
    readonly double[] w = new double[7] , st = new double[7] , s0 = new double[7];
    public readonly double[] x = new double[7] , push = new double[7];         // how much of each , and what leans on it from outside
    public double food , rest , alone , stay , full;                            // needs , that fill up by themselves
    public double shock , used , go , set , step , psi , pk , pkT , pkL , shake , air , down;
    public V3     from; public bool hasFrom;                                    // where the fright came from
    public Spot   spot;
    public CrystalBird mate;
    public readonly double[] stretch = new double[2];
    public double pSide;
    double noise , shakeIn , stT , stA , stL , stB , swoop , near;
    readonly int[] stS = new int[2];
    int  side = 1;
    bool sure;
    V3   sv; bool hasSv;

    // what it is looking at
    public Gaze look; public double lookFor , lookYaw , lookPitch;
    ISeen lookAt; V3 lookP; bool lookHasP;

    Traits T { get { return b.T; } }

    public CrystalMind( CrystalBird b )
    {
        this.b = b; r = b.rnd;
        for ( int i = 0; i < 7; i++ ) for ( int o = 0; o < 4; o++ ) n[i , o] = G();
        for ( int i = 0; i < 7; i++ ) x[i] = Cl( T.born[i] + .25 * r.Next() );
        food = r.Next() * .6; rest = r.Next() * .4; alone = r.Next() * .3; stay = r.Next() * .5;
        psi = r.Next() * 360;
        look = Gaze.Far; lookFor = .5;
        shakeIn = 4 + 8 * r.Next();
        stT = 5 + 18 * r.Next();
        noise = 8 + 30 * r.Next();
        swoop = r.Next() * 9;
        for ( int i = 0; i < 7; i++ ) w[i] = x[i];
    }

    double G() { double u = Max( 1e-6 , r.Next() ) , v = r.Next(); return Sqrt( -2 * System.Math.Log( u ) ) * Cos( TAU * v ); }

    public void LookAway( double yaw , double pitch , double t ) { look = Gaze.Far; lookFor = t; lookYaw = yaw; lookPitch = pitch; lookAt = null; lookHasP = false; }

    // ── how much it wants each thing , this moment
    public void Drives( CrystalFlock S )
    {
        const double dt = H;
        bool up = !b.down && !b.sub;
        Visitor you = S.you;
        if ( full > 0 ) full -= dt; else food = Cl( food + dt / ( T.hungryIn * 1.7 ) );
        rest = Cl( rest + ( up ? dt / T.tiredIn * ( .35 + .9 * b.amp ) : -dt / T.restIn * ( .4 + .8 * x[3] ) ) );
        stay = Cl( stay + ( up ? -dt / T.airFor : dt / T.sitFor ) );
        near = 1e9; mate = null;
        foreach ( CrystalBird a in S.birds ) if ( a != b ) { double d = ( a.p - b.p ).Length; if ( d < near ) { near = d; mate = a; } }
        alone = Cl( alone + ( near < 7 ? -dt / 6 : near < 14 ? 0 : dt / 24 ) );

        // what is around it
        for ( int i = 0; i < 7; i++ ) st[i] = S.lean[i];
        if ( you != null ) {
            double yd = ( b.p - you.p ).Flat , reach = T.nerve * ( 1 - .45 * x[0] ) * ( 1 - .35 * you.trust ) , c = Cl( you.v / 9 );
            st[1] += 1.1 * Sm( reach * ( .7 + .9 * c ) , reach * .18 , yd );
            st[2] += .75 * Sm( 16 , 3 , yd ) * Exp( -you.t / 9 );
        }
        foreach ( CrystalBird a in S.birds ) if ( a != b ) {
            double d = ( a.p - b.p ).Length , f = a.mind.x[1];
            if ( f > .5 ) st[1] += T.catching * Max( 0 , f - .45 - .9 * Max( 0 , a.mind.used - .15 ) ) * Sm( 12 , 2 , d );      // fright is catching , but not for ever
            if ( d < 9 ) st[5] += .30 * a.mind.x[5] * T.catching;
        }
        noise -= dt;
        if ( noise < 0 ) { noise = ( 16 + 46 * r.Next() ) / T.nerves; shock = Max( shock , ( .25 + .6 * r.Next() * r.Next() ) * T.jumpy * T.nerves ); from = b.p + Fwd( r.Next() * 360 ) * 6; hasFrom = true; }
        used += ( x[1] - used ) * dt / 2.6; shock *= Exp( -dt / 1.1 ); st[1] += shock;
        if ( S.bright != null ) { double d = ( S.bright.p - b.p ).Flat; st[2] += .55 * Sm( 15 , 2 , d ) * Exp( -S.bright.seen / 14 ) * T.nosy; }

        s0[0] = T.meal != 0 ? food * food * food * .62 : food * food * .74; s0[3] = rest * rest * .78; s0[4] = alone * .62 * T.social; s0[6] = stay * stay * .75;
        for ( int i = 0; i < 7; i++ ) {
            double z = 0;
            for ( int o = 0; o < 4; o++ ) { double t = TAUS[o]; n[i , o] += -n[i , o] * dt / t + Sqrt( 2 * dt / t ) * G(); z += n[i , o] * AMP[o] * ( o < 2 ? T.nerves : 1 ); }
            push[i] *= Exp( -dt / 7 );
            double to = Cl( T.born[i] + s0[i] + st[i] + push[i] + z * T.moody * ( i == 1 ? .5 : 1 ) ) , k = i == 1 ? ( to > x[1] ? 14 : .42 ) : to > x[i] ? 1.5 : .8;
            x[i] += ( to - x[i] ) * ( 1 - Exp( -dt * k ) );
        }
        x[3] *= 1 - .6 * dt * Max( 0 , x[1] - .4 );
        double s = .10;
        for ( int i = 0; i < 7; i++ ) s += x[i] * x[i];
        for ( int i = 0; i < 7; i++ ) w[i] = x[i] * x[i] / s;
    }

    // ── what it is looking at: one thing at a time , drawn from all the things it could care about
    readonly Gaze[]   ok = new Gaze[11];
    readonly double[] ow = new double[11];
    readonly ISeen[]  oo = new ISeen[11];
    int on;
    void Or( Gaze g , double weight , ISeen o = null ) { ok[on] = g; ow[on] = weight; oo[on] = o; on++; }

    public void Attend( CrystalFlock S )
    {
        lookFor -= H;
        double f = x[1];
        if ( shock > .35 && look != Gaze.Fright && hasFrom ) { look = Gaze.Fright; lookFor = .35 + .7 * r.Next(); lookP = from; lookHasP = true; lookAt = null; lookYaw = lookPitch = 0; return; }
        if ( lookFor > 0 ) return;
        Visitor you = S.you; Crumbs fd = Food( S );
        on = 0;
        Or( Gaze.Far , .22 + .5 * x[6] ); Or( Gaze.Ahead , b.down ? .12 : .7 );
        if ( fd != null ) Or( Gaze.Food , 1.5 * x[0] * x[0] * Sm( 14 , 1 , ( fd.p - b.p ).Length ) , fd );
        if ( you != null ) Or( Gaze.You , ( 1.5 * f + .9 * x[2] ) * Sm( 22 , 4 , ( you.p - b.p ).Length ) , you );
        else if ( hasFrom && f > .3 ) Or( Gaze.Fright , 1.2 * f , new Spot { p = from } );
        if ( mate != null ) Or( Gaze.Mate , .15 + .8 * x[4] + .5 * x[5] , mate );
        if ( S.bright != null ) Or( Gaze.Bright , 1.1 * x[2] * x[2] , S.bright );
        if ( b.down ) { Or( Gaze.Self , ( 1 - f ) * ( 1 - f ) * ( .16 + .45 * x[3] ) * T.tidy ); Or( Gaze.Sleep , Max( 0 , x[3] - .5 ) * 2.6 * ( 1 - f ) * ( 1 - f ) ); Or( Gaze.Away , go * 1.5 ); }
        else if ( spot != null ) Or( Gaze.Spot , 2.2 * set , spot );
        double s = 0;
        for ( int i = 0; i < on; i++ ) { if ( ok[i] == look ) ow[i] *= .7; s += ow[i]; }
        double u = r.Next() * s; int c = 0;
        for ( int i = 0; i < on; i++ ) { u -= ow[i]; if ( u <= 0 ) { c = i; break; } }
        double calm = System.Math.Pow( 1 - Cl( f * 1.15 ) , 1.6 ) , e = -System.Math.Log( Max( .02 , r.Next() ) );
        look = ok[c]; lookAt = oo[c]; lookHasP = lookAt != null; if ( lookHasP ) lookP = lookAt.At;
        lookFor = .16 + ( .25 + 1.25 * calm ) * e * T.dwell / T.nerves * ( look == Gaze.Self ? 1.9 : look == Gaze.Sleep ? 3.2 : look == Gaze.Food ? 1.2 : look == Gaze.Away ? .7 : 1 );
        lookYaw = ( r.Next() - .5 ) * 2 * ( b.down ? 115 : 48 ); lookPitch = ( r.Next() - .4 ) * 34;
        if ( look == Gaze.Self ) pSide = r.Next() < .5 ? -1 : 1;
    }

    public Crumbs Food( CrystalFlock S )
    {
        Crumbs f = null; double d = 1e9;
        foreach ( Crumbs o in S.food ) { double e = ( o.p - b.p ).Flat + ( o.left <= 0 ? 99 : 0 ); if ( e < d && e < 30 ) { d = e; f = o; } }
        return f;
    }

    // where the head should point , as a yaw and a pitch in the world
    public void Look( out double yaw , out double pitch )
    {
        double y = b.yaw;
        yaw = y; pitch = 0;
        switch ( look ) {
            case Gaze.Far:   yaw = y + lookYaw * .8; pitch = lookPitch * .6; break;
            case Gaze.Ahead: yaw = y + b.turnTo * .45; pitch = b.down ? 0 : -6; break;
            case Gaze.Self:  yaw = y + pSide * 142; pitch = -38 + 10 * Sin( b.clock * 21 ) * Cl( Sin( b.clock * 3.1 ) * 2 ); break;
            case Gaze.Sleep: yaw = y + 18 * side; pitch = -30; break;
            case Gaze.Away:  yaw = psi; pitch = 12 + 16 * go; break;
            default:
                if ( lookAt != null || lookHasP ) { V3 d = ( lookAt != null ? lookAt.At : lookP ) - b.Eye(); yaw = YawTo( d ); pitch = System.Math.Atan2( d.y , d.Flat ) / RAD; }
                break;
        }
        if ( pkT > 0 ) pitch = Mix( pitch , -72 , pk );
    }

    // ── in the air: one push made of all of them
    public Urge Steer( CrystalFlock S )
    {
        air += H; down = 0;
        psi += ( n[6 , 0] * 26 + n[6 , 1] * 22 ) * H * T.drift;
        V3 home = S.home + b.strays , hd = home - b.p; double hr = hd.Flat;
        V3 V = Fwd( psi ) * ( .25 + 1.0 * w[6] );
        double alt = T.height * ( .75 + .35 * n[6 , 2] + .5 * x[6] ) , sp = T.speed * ( .86 + .18 * x[6] + .10 * n[6 , 1] ) , bank = 36 + 18 * x[5];
        if ( hr > 15 ) { V = V + ( hd * ( 1 / hr ) ) * ( Sm( 15 , 27 , hr ) * ( 1.6 + 1.2 * S.going ) ); if ( hr > 20 ) psi += Wrap( YawTo( hd ) - psi ) * Ease( .8 ); }

        // away from what frightened it
        Visitor you = S.you;
        bool nearYou = you != null && ( you.p - b.p ).Length < 16;
        if ( ( nearYou || hasFrom ) && x[1] > .2 ) {
            V3 d = ( b.p - ( nearYou ? you.p : from ) ).OnGround; double l = Max( .6 , d.Flat );
            V = Add( V , d * ( 1 / l ) , 1.9 * w[1] * Sm( 20 , 4 , l ) );
            alt += 4.2 * x[1] * x[1]; sp *= 1 + .45 * x[1]; bank += 26 * x[1];
        }
        // the others: toward the middle of them , and the way they are going
        int many = 0;
        foreach ( CrystalBird a in S.birds ) if ( a != b && !a.down ) many++;
        if ( many > 0 ) {
            V3 c = V3.zero , v = V3.zero; double part = 1.0 / many;
            foreach ( CrystalBird a in S.birds ) if ( a != b && !a.down ) {
                c = Add( c , a.p , part ); v = Add( v , a.v , part );
                V3 away = b.p - a.p; double far = away.Length;
                if ( far < T.room ) V = Add( V , away.OnGround * ( 1 / Max( .4 , far ) ) , 1.5 * ( 1 - far / T.room ) );
            }
            V3 d = ( c - b.p ).OnGround; double l = d.Flat , vl = v.Flat; if ( l == 0 ) l = 1; if ( vl == 0 ) vl = 1;
            V = Add( V , d * ( 1 / l ) , 1.5 * w[4] * Sm( 2.5 , 8 , l ) );
            V = Add( V , v.OnGround * ( 1 / vl ) , 1.2 * w[4] );
            alt = Mix( alt , c.y , .6 * w[4] );
            if ( mate != null && !mate.down && x[5] > .35 ) { V3 e = ( Add( mate.p , mate.v , .35 ) - b.p ).OnGround; double m = e.Flat; if ( m == 0 ) m = 1; V = Add( V , e * ( 1 / m ) , 1.5 * w[5] * Sm( 1.2 , 4 , m ) ); sp *= 1 + .18 * x[5]; }
        }
        // round what it wants a better look at
        if ( S.going > 0 ) sp *= 1 + ( S.fast - 1 ) * S.going;
        Spot th = you != null && x[1] < .5 ? (Spot)you : S.round ?? S.bright;
        if ( th != null && x[2] > .2 ) {
            V3 d = ( th.p - b.p ).OnGround; double l = d.Flat; if ( l == 0 ) l = 1;
            double R = 3.6 + 2.5 * x[1];
            V3 t = new V3( d.z / l * side , 0 , -d.x / l * side );
            V = Add( V , Add( t , d * ( 1 / l ) , Cl( ( l - R ) / 3 , -1 , 1 ) ) , 1.35 * w[2] );
            alt = Mix( alt , 2.3 + 1.6 * x[1] , .85 * w[2] ); sp *= 1 - .24 * w[2];
        }
        Crumbs fd = Food( S );
        if ( fd != null && x[0] > .2 ) { V3 d = ( fd.p - b.p ).OnGround; double l = d.Flat; if ( l == 0 ) l = 1; V = Add( V , d * ( 1 / l ) , 1.5 * w[0] ); alt = Mix( alt , 2.4 , .8 * w[0] ); }

        // playing: swerves and swoops , none the same size
        swoop += H * ( 1.5 + .9 * n[5 , 0] );
        double pl = x[5] * x[5] , vy = 0;
        if ( pl > .05 ) { double s = Sin( swoop + 1.7 * n[5 , 1] ); V = Add( V , b.Right() , 1.15 * w[5] * Sin( swoop * .61 + 2 * n[5 , 2] ) ); vy = 4.6 * pl * s; sp *= 1 + .15 * pl; }
        alt *= 1 - .35 * w[3]; sp *= 1 - .16 * x[3];

        // coming down is a lean that grows , with doubt in it
        double want = 1.15 * x[3] + ( fd != null ? 1.05 * x[0] : 0 ) + .35 * x[2] * ( th != null ? 1 : 0 ) + .10 - 1.35 * x[1] - .62 * x[6] - .42 * x[5] - .25 * x[4] * ( many > 0 ? 1 : 0 ) + S.settle - 1.6 * S.going;
        set = Cl( set + ( want * .42 * Sm( 2.5 , 7 , air ) - .13 * set ) * H + .20 * T.doubt * T.nerves * ( sure ? .45 : 1 ) * Sqrt( H ) * G() + ( sure ? .12 * H : 0 ) , 0 , 1 );
        if ( b.aloft > ( spot == null ? 2 : 6 ) ) { set = Min( set , .40 ); spot = null; }          // first down to where the others fly , then down to the ground
        sure = spot != null && set > .5;
        if ( x[1] > .62 ) set *= 1 - 3.5 * H;
        if ( spot == null && set > .42 ) spot = Place( S , fd , th );
        if ( spot != null && set < .18 ) spot = null;
        double land = 0 , D = 99;
        if ( spot != null ) {
            foreach ( CrystalBird a in S.birds ) if ( a != b && !a.down && a.mind.set > .7 && a.p.y < b.p.y ) {
                V3 e = ( spot.p - a.p ).OnGround; double l = e.Flat; if ( l == 0 ) l = .1;
                if ( l < T.room && ( spot.p - b.p ).Flat > 3 ) spot.p = Add( spot.p , e * ( 1 / l ) , ( T.room - l ) * Ease( 3 ) );
            }
            V3 d = ( spot.p - b.p ).OnGround; D = d.Flat; land = Sm( .18 , .62 , set );
            V3 f = Fwd( b.head ); double dd = Dot( d , f ) / ( D == 0 ? 1 : D );
            if ( D < 1.6 && b.p.y > b.lift + 3.4 ) spot = set > .5 ? Place( S , fd , th ) : null;
            else if ( D < 1.6 && dd < .6 ) spot = new Spot { p = ( b.p + f * ( .9 + b.s0 * .25 ) ).OnGround };
            else if ( D > 1.5 && D < 5 && dd < .15 ) { V3 q = b.p + f * ( 4.5 + b.s0 * .5 ); if ( ( q - S.home ).Flat < 22 ) spot = new Spot { p = q.OnGround }; }
            V = Mix( V , d * ( 1 / ( D == 0 ? 1 : D ) ) , Cl( land * 1.2 ) * .92 );
            alt = Mix( alt , Min( alt , b.lift + Max( 0 , D - 1.1 ) * T.slope ) , land );
            sp  = Mix( sp , Min( sp , 2.0 + D * 1.05 ) , land );
        }
        if ( T.nerves < 1 ) { if ( !hasSv ) { sv = V; hasSv = true; } sv = Mix( sv , V , Ease( Mix( .42 / ( 1 - T.nerves ) , 40 , land ) ) ); V = sv; }
        return new Urge { psi = V.Length > .05 ? YawTo( V ) : b.head , alt = alt , sp = sp , vy = vy , bank = bank , land = land , D = D };
    }

    Spot Place( CrystalFlock S , Crumbs fd , Spot th )
    {
        V3 c; double u = r.Next();
        if ( fd != null && x[0] > .3 && u < .35 + x[0] ) c = fd.p + Fwd( r.Next() * 360 ) * ( .9 + .6 * r.Next() );
        else if ( mate != null && mate.down && u < .4 + x[4] ) c = mate.p + Fwd( r.Next() * 360 ) * ( T.room * ( 1 + .5 * r.Next() ) );
        else if ( th != null && x[2] > .4 ) c = th.p + Fwd( r.Next() * 360 ) * ( 2.4 + 1.2 * r.Next() );
        else c = b.p + Fwd( b.head + ( r.Next() - .5 ) * 80 ) * ( b.s0 * 1.6 + 5 * r.Next() );
        V3 e0 = S.home + b.strays , h = c - e0; double l = h.Flat;
        if ( l > 20 ) c = e0 + h * ( 20 / l );
        foreach ( CrystalBird a in S.birds ) if ( a != b && a.down ) { V3 d = ( c - a.p ).OnGround; double m = d.Flat; if ( m == 0 ) m = .1; if ( m < T.room ) c = Add( c , d * ( 1 / m ) , T.room - m ); }
        if ( S.better != null ) c = S.better( c );
        return new Spot { p = c.OnGround };
    }

    // ── on the ground: leaving builds up , slips back , and tips over
    void Pull( ref V3 V , V3 p , double k , double keep ) { V3 d = ( p - b.p ).OnGround; double l = d.Flat; if ( l == 0 ) l = .01; V = Add( V , d * ( 1 / l ) , k * Cl( ( l - keep ) / .8 , -.5 , 1 ) ); }

    public void Stand( CrystalFlock S , Steps g )
    {
        down += H; air = 0; spot = null; set = 0;
        int all = 0 , up = 0;
        foreach ( CrystalBird a in S.birds ) if ( a != b ) { all++; if ( !a.down ) up++; }
        double fly = all > 0 ? (double)up / all : 0;
        Crumbs fd = Food( S ); double fdD = fd != null ? ( fd.p - b.p ).Flat : 99;
        double want = 1.45 * x[1] + .85 * x[6] + .55 * x[5] + .55 * x[4] * fly + .45 * x[0] * Sm( 3.5 , 8 , fdD ) - .95 * x[3] - .65 * x[0] * Sm( 3 , 1 , fdD ) - .20 + 1.5 * S.going - .4 * S.settle;
        go = Cl( go + ( want * .42 - .17 * go ) * H + .26 * T.doubt * T.nerves * Sqrt( H ) * G() , 0 , 1.02 );
        if ( x[1] > .72 ) go += ( x[1] - .6 ) * 10 * H * T.jumpy;
        if ( down < 1.2 ) go = Min( go * ( 1 - 2 * H ) , .8 );
        psi += ( n[6 , 0] * 20 ) * H;
        Visitor you = S.you;
        if ( you != null || hasFrom && x[1] > .3 ) { double away = YawTo( b.p - ( you != null ? you.p : from ) ); psi += Wrap( away - psi ) * Ease( 3 * x[1] ); }

        // steps: a pull toward things , that has to pile up before a foot moves
        V3 V = V3.zero;
        if ( fd != null ) Pull( ref V , fd.p , 1.5 * x[0] * x[0] , .80 );
        if ( mate != null && mate.down ) Pull( ref V , mate.p , .8 * x[4] , T.room );
        if ( you != null ) Pull( ref V , you.p , .9 * x[2] - 1.5 * x[1] , 2.6 );
        else if ( S.bright != null ) Pull( ref V , S.bright.p , .9 * x[2] * x[2] , 1.7 );
        V = Add( V , Fwd( psi ) , .22 * x[6] + .15 * go );
        foreach ( CrystalBird a in S.birds ) if ( a != b && a.down ) { V3 d = ( b.p - a.p ).OnGround; double l = d.Flat; if ( l == 0 ) l = .1; if ( l < T.room * .8 ) V = Add( V , d * ( 1 / l ) , 2.4 * ( 1 - l / T.room ) ); }
        double m = V.Flat * ( 1 - .7 * x[3] );
        step = Cl( step + ( m * 1.5 - .32 ) * H * T.brisk + .30 * Sqrt( H ) * G() * Cl( m * 2 ) , 0 , 1.05 );

        // pecking: only with its eye on it , in little runs
        if ( pkT > 0 ) {
            pkT -= H; double u = 1 - pkT / pkL; pk = System.Math.Pow( Sin( PI * Cl( u ) ) , 1.4 );
            if ( pkT <= 0 ) { pk = 0; if ( fd != null && fdD < 1.8 ) { fd.left -= .10; food = Max( 0 , food - ( T.meal != 0 ? T.meal : .17 ) ); if ( T.meal != 0 && food < .08 ) full = T.hungryIn * .5; fd.hit = b.clock; } }
        }
        else if ( look == Gaze.Food && fdD < 1.5 && x[0] > .12 && r.Next() < H * ( 1.2 + 4 * x[0] ) * ( 1 - .7 * x[1] ) ) pkL = pkT = T.peck * ( .8 + .5 * r.Next() );

        // a shake , a stretch: when nothing is the matter
        shakeIn -= H * ( 1 - x[1] );
        if ( shakeIn < 0 ) { shakeIn = 9 + 22 * r.Next(); shake = T.nerves; }
        shake = Max( 0 , shake - H / .55 );
        stT -= H * ( 1 - Cl( x[1] * 1.5 ) );
        if ( stT < 0 ) { stT = 12 + 26 * r.Next(); double k = r.Next(); stA = stL = 1.5 + 1.5 * r.Next(); stB = .55 + .5 * r.Next(); stS[0] = k < .35 || k >= .7 ? 1 : 0; stS[1] = k < .35 ? 0 : 1; }
        if ( stA > 0 ) { stA -= H; for ( int i = 0; i < 2; i++ ) stretch[i] = stS[i] * stB * Sm( 0 , .45 , Cl( 1 - stA / stL - ( i == ( side > 0 ? 0 : 1 ) ? 0 : .12 ) ) ) * Sm( 0 , .5 , stA / stL ); }
        else stretch[0] = stretch[1] = 0;
        g.V = V; g.m = m; g.psi = m > .1 ? YawTo( V ) : psi;
    }
}

// where its feet would like to go
public class Steps { public V3 V; public double m , psi; }
}
