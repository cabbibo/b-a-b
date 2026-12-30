using System;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// Under the water. The same bird , the same seven drives , only that what holds it up now is all round it: nothing has to be beaten to stay up , everything has to be pushed to go on.
// A fish flicks its tail a few times and lets itself run out. A manta rows , slowly , and leans into where it is going. Both come up when they have wound themselves up enough , and out.
// The top of the water is at 0 , as the ground is for the others , and down is below that.
public partial class CrystalBird
{
    public bool   sub;                              // it is under the water
    public double bed;                              // how deep the water is here. 0: nobody said , so there is no end to it
    public double leaps { get { return wat == null ? 0 : wat.run; } }      // 1: going down to have room for it , 2: on its way out
    public bool AtSea { get { return sub || out1 != null; } }
    Fly?   out1;                                    // out of the water for one leap , and this is how
    Water  wat;

    class Water
    {
        public double[] o = new double[3];
        public V3     v;
        public double s , A , go = 1 , ph , E = .4 , rs , rest , wind , rt , pw = 1 , y0 = -3 , c , cs = 1 , fl , fs = 1 , bite , in_ = 9 , al , lone , more , ring , away , up9 , top , ty , tp , tk;
        public int    run , lp;
        public bool   was , kick;
    }
    Water Fresh() { return new Water { v = v , ph = rnd.Next() * 6 , wind = .5 * rnd.Next() , lone = rnd.Next() * 2 - 1 }; }

    public static bool Swims( CrystalBirdSO q ) { return q.swims != Swim.StaysOnTop; }
    bool Dives { get { return S.wet && Swims( q ) && WaterHome; } }
    // the ground , for whatever hangs from it. For one that goes in there is none
    double Under( V3 at ) { return Swims( q ) || diving ? -1e3 : Low( at ); }
    Fly  flies { get { return out1 ?? q.flies; } }

    double Wishing( Water Z , int i , double tau ) { double[] o = Z.o; o[i] += -o[i] * H / tau + Sqrt( 2 * H / tau ) * ( rnd.Next() + rnd.Next() + rnd.Next() - 1.5 ) * 2; return o[i]; }
    static V3 Nose( double h , double p ) { return new V3( Sin( h * RAD ) * Cos( p * RAD ) , Sin( p * RAD ) , Cos( h * RAD ) * Cos( p * RAD ) ); }
    double Long1 { get { return q.halfLong; } }

    // it begins down there
    public void Begin()
    {
        if ( !Dives ) return;
        Water Z = wat = Fresh(); InTheWater w = q.water;
        down = false; sub = true; p.y = -Mix( w.deep.x , Deepest , .2 + .6 * rnd.Next() ); Z.s = T.speed * w.swimSpeed * .8; Z.v = Fwd( head ) * Z.s; v = Z.v; vy = 0; th = 0; before = p;
        AtRest( false ); for ( int i = 0; i < 2; i++ ) fl[i].x = q.swims == Swim.LikeAFish ? 1 : 0;
    }
    double Deepest { get { return Max( .5 , Min( q.water.deep.y , ( bed == 0 ? 99 : bed ) - 1.2 ) ); } }

    // ── in. It keeps the way it had , and the water takes the rest
    void GoIn()
    {
        double hit1 = Max( 0 , -vy ) , s = Hyp( s0 , vy ) , big = q.swims == Swim.LikeAManta ? 1.5 : .8; Water Z = wat ?? ( wat = Fresh() ); V3 at = p.OnGround;
        sub = true; down = false; up = 0; out1 = null; mz = null; fa = 0; falling = null; going = null; hasAt2 = false; flip = 0; over = 0; aside = null; apart1 = 0; unrolled = 0; posing = false;
        Z.top = Max( 0 , p.y ); Z.v = new V3( v.x , vy , v.z ); Z.s = s * .9; Z.in_ = 0; Z.wind = .25 * rnd.Next() * mind.x[5]; Z.run = 0; Z.rt = 0; Z.go = 0; Z.y0 = -( .5 + .36 * hit1 ); th = Math.Atan2( vy , Max( .4 , s0 ) ) / RAD; qq = 0;
        if ( hit1 > .3 ) { S.Splash( at , (int)Round( 3 + 1.5 * hit1 * big ) , ( .5 + .22 * hit1 ) * big ); S.Ring( at , ( 1.3 + .2 * hit1 ) * big , 1.9 ); }
        S.Bubbles( new V3( at.x , -.3 , at.z ) , (int)Round( 4 + 1.6 * hit1 * big ) , .5 * q.halfWide * big , Z.v );
    }

    // ── out , as fast as it was coming. From here on it is a thing in the air again
    void GoOut()
    {
        Water Z = wat; V3 v1 = Z.v; bool fish = q.swims == Swim.LikeAFish; double up1 = Max( 1.5 , v1.y ) , P = fish ? Cl( ( up1 - 3.1 ) / 2.3 , .4 , 1.6 ) : ( up1 - 5.2 ) / 2.7;
        sub = false; s0 = v1.Flat; sl = 0; vy = up1; if ( s0 > .3 ) head = YawTo( v1 ); r = 0; p.y = Max( p.y , .03 ); v = new V3( v1.x , up1 , v1.z );
        out1 = fish ? Fly.LeapsAndGlides : Fly.RollsLikeAManta; fa = 1;
        mz = new Turn_ { k = out1.Value , s = rnd.Next() < .5 ? -1 : 1 , st = 1 , T = 9 , g = 1 , hasG = true , a = 1 };
        mz.y = new Wish_ { o = new double[5] , out_ = true , lift = 1 , pow = P , turn = rnd.Next() * ( .6 + .9 * mind.x[5] ) , keeps = s0 };
        mind.stay *= .25; bout = false; up = .3;
        V3 at = p.OnGround; double n = fish ? 5 + 4 * P : 12 + 7 * Max( 0 , P ); S.Splash( at , (int)Round( n ) , fish ? 1.1 + .8 * P : 2 + .7 * Max( 0 , P ) ); S.Bubbles( new V3( at.x , -.4 , at.z ) , fish ? 6 : 14 , .4 * q.halfWide , v1 * .5 );
        Z.wind = 0; Z.run = 0; Z.more = Max( 0 , Z.more - 1 );
        // one goes , and the others can't help it
        foreach ( CrystalBird a in S.birds ) if ( a != this && a.sub && a.wat != null && ( a.p - p ).Length < 11 ) a.wat.wind += ( .22 + .5 * rnd.Next() ) * T.catching * .6;
    }

    // nobody swims through anybody
    V3 RoomToSwim()
    {
        V3 o1 = V3.zero; double far = 1.5 * q.halfWide;
        foreach ( CrystalBird c in S.birds ) { if ( c == this || !c.sub ) continue; V3 d = p - c.p; double l = Sqrt( d.x * d.x + d.y * 1.4 * d.y * 1.4 + d.z * d.z ); if ( l == 0 ) l = .01; if ( l < far ) o1 = Add( o1 , new V3( d.x / l , d.y / l * .9 , d.z / l ) , Math.Pow( 1 - l / far , 1.5 ) ); }
        return o1;
    }

    // ── one sixtieth of a second under water
    void SwimOn()
    {
        const double h = H; InTheWater w = q.water; CrystalMind m = mind; double[] x = m.x; Water Z = wat ?? ( wat = Fresh() ); bool fish = q.swims == Swim.LikeAFish; double sp = T.speed * w.swimSpeed , bed1 = bed == 0 ? 99 : bed;
        Z.in_ += h;
        m.set = 0; m.spot = null; Urge W = m.Steer( S ); m.set = 0; m.spot = null; W.land = 0; want = W; falling = null;
        double oy1 = Wishing( Z , 0 , fish ? 6 : 11 ) , om = Wishing( Z , 1 , 1.5 ) , oc = Wishing( Z , 2 , fish ? 3 : 6 ); Crumbs fd = m.Food( S ); Spot th1 = S.you != null && x[1] < .5 ? (Spot)S.you : S.bright;
        // tired , it hangs there. Told to , it does so for a while
        if ( Z.rest > 0 ) Z.rest -= h;
        double rs = Z.rs += ( Cl( Max( Sm( .46 , .80 , x[3] ) * ( 1 - 1.6 * x[1] ) , Z.rest > 0 ? 1 : 0 ) ) * ( Z.run != 0 ? 0 : 1 ) - Z.rs ) * Ease( 1.1 );
        Z.E += ( Cl( .26 + .42 * x[6] + .44 * x[5] + 1.0 * Max( 0 , x[1] - .25 ) + .16 * om - .32 * x[3] , .05 , 1.35 ) * ( 1 - .9 * rs ) - Z.E ) * Ease( x[1] > .6 ? 8 : 1.4 ); double E = Z.E;
        // ── how deep
        double d0 = w.deep.x , d1 = Deepest , y = -Mix( Min( d0 , d1 ) , d1 , Cl( .45 + .30 * oy1 + .34 * x[3] - .22 * x[5] ) ) , psi = W.psi;
        if ( fd != null && x[0] > .2 && fd.deep != null ) y = Mix( y , fd.deep.Value , Cl( 1.5 * x[0] ) * Sm( 13 , 5 , ( fd.p - p ).Flat ) );
        if ( th1 != null && x[2] > .25 ) y = Mix( y , -.75 - .4 * ( 1 - x[2] ) , Cl( 1.2 * x[2] ) );
        // ── a fright: it bends like a bow , and is somewhere else. Down , or straight out of the water
        if ( x[1] > .62 && !Z.was ) {
            Z.was = true; Z.c = .0001; Z.cs = rnd.Next() < .5 ? -1 : 1; Z.away = m.hasFrom ? YawTo( p - m.from ) + ( rnd.Next() - .5 ) * 70 : head + Z.cs * 110; Z.cs = Wrap( Z.away - head ) > 0 ? 1 : -1;
            if ( rnd.Next() < .25 + .6 * w.leaps ) Z.wind += 1; Z.lp = 0;
        }
        else if ( x[1] < .4 ) Z.was = false;
        if ( Z.was && Z.wind < 1 ) y = Mix( y , -d1 , .8 );
        double bow = 0;
        if ( Z.c > 0 ) {
            Z.c += h / ( fish ? .34 : 1.1 ); bow = Sin( PI * Cl( Z.c ) ) * Sm( 1.05 , .5 , Z.c ); psi = Z.away;
            if ( Z.c > .42 && !Z.kick ) { Z.kick = true; Z.s += fish ? .55 * T.speed : .35 * T.speed; Z.A = 1.2; S.Bubbles( p , fish ? 3 : 6 , .4 * q.halfWide , Z.v * -.6 ); }
            if ( Z.c >= 1 ) { Z.c = 0; Z.kick = false; }
        }
        // ── with the others: a place against the road the first one swam , closer than they fly
        CrystalBird lead = S.birds[0];
        if ( lead != this && Z.run == 0 ) {
            int i = S.birds.IndexOf( this ) - 1 , n = S.birds.Count; Z.lone += -Z.lone * h / 8 + Sqrt( 2 * h / 8 ) * ( rnd.Next() + rnd.Next() + rnd.Next() - 1.5 ) * 1.3;
            double to = Cl( w.shoals * ( S.keepUp > 0 ? 2 : Sm( -.9 , .7 , Z.lone + 1.2 * ( x[4] - .2 ) ) ) * ( 1 - x[1] ) * ( lead.sub ? 1 : .4 ) ); Z.al += ( to - Z.al ) * Ease( .8 );
            double g = ( q.halfWide * .72 + .25 ) * q.flockRoom , hd = lead.head; V3 o1 = CrystalFlock.Shaped( q.flocks ) ? CrystalFlock.Place( q.flocks , i , S.clock , n ) : new V3( ( i % 2 != 0 ? 1 : -1 ) * ( .8 + .35 * ( i / 2 ) ) , .5 * Sin( i * 2.4 ) , -.7 - .55 * i ) , f = Fwd( hd ) , R1 = new V3( Cos( hd * RAD ) , 0 , -Sin( hd * RAD ) );
            V3 Q = Add( Add( Add( lead.p , f , o1.z * g + .35 * lead.s0 ) , R1 , o1.x * g ) , V3.up , o1.y * g * .8 ) , d = Q - p; double l = d.Flat , A = Z.al * Sm( .2 , 1 , l / ( 1.2 * g ) + .25 );
            double e1 = YawTo( d ) , far = Sm( .6 * g , 2.6 * g , l ); psi = psi + Wrap( hd + Wrap( e1 - hd ) * Mix( .25 , 1 , far ) - psi ) * A; y = Mix( y , Min( -.5 , Q.y ) , A * .9 ); Z.up9 = Z.al * Cl( ( l * Cos( Wrap( e1 - head ) * RAD ) - .2 * g ) * .35 , -.5 , .9 );
        }
        else { Z.al *= 1 - Ease( 2 ); Z.up9 = 0; }
        // ── winding itself up to come out. It goes down first , to have room for it
        if ( Z.run == 0 ) {
            Z.wind = Max( 0 , Z.wind + h * ( w.leaps * ( .015 + .11 * x[5] + .07 * x[6] + .05 * om ) * ( 1 - rs ) + ( Z.more > 0 ? .45 : 0 ) - ( rs > .6 ? .2 : 0 ) ) );
            if ( Z.wind >= 1 && Z.in_ > 1.1 && Z.lp == 0 ) { Z.run = 1; Z.rt = 0; Z.pw = Cl( .62 + .5 * rnd.Next() + .15 * om + ( x[1] > .6 ? .2 : 0 ) , .5 , 1.25 ); Z.y0 = Min( p.y - .4 , -( fish ? 1.5 : 3.2 ) - ( fish ? .7 : 1.3 ) * Z.pw ); Z.y0 = Max( Z.y0 , -d1 - .8 ); }
        }
        double vs = sp * Mix( .10 , .50 + 1.0 * E , 1 - rs ) * ( 1 + Z.up9 ) * ( 1 + .5 * S.going * S.fast ); double? pitch1 = null; bool all = false;
        if ( Z.run != 0 ) {
            Z.rt += h; all = true;
            if ( Z.run == 1 ) { y = Z.y0; vs = sp * 1.15; if ( p.y < Z.y0 + .45 || Z.rt > 3.5 ) { Z.run = 2; Z.rt = 0; Z.A = Max( Z.A , .8 ); } }
            else {
                vs = T.speed * ( fish ? .98 + .24 * Z.pw : 1.42 + .32 * Z.pw ); pitch1 = fish ? 23 + 17 * Z.pw : 54 + 15 * Z.pw; psi = head + 10 * om;
                V3 hm1 = S.home - p; if ( hm1.Flat > 13 ) psi = head + Cl( Wrap( YawTo( hm1 ) - head ) , -90 , 90 ); if ( Z.rt > 4.5 ) { Z.run = 0; Z.wind = .4; }
            }
        }
        // ── eating: straight through it , and round again
        Z.bite -= h;
        if ( fd != null && fd.deep != null && x[0] > .15 && Z.run == 0 ) {
            V3 d = new V3( fd.p.x , fd.deep.Value , fd.p.z ) - p; double l = d.Length; if ( l < 3.5 ) pitch1 = Cl( Math.Atan2( d.y , Max( .4 , d.Flat ) ) / RAD , -50 , 50 );
            if ( l < ( fish ? .95 : 1.5 ) + .35 * Long1 * .5 && Z.bite < 0 ) { Z.bite = fish ? .45 : .9; fd.left -= fish ? .26 : .45; m.food = Max( 0 , m.food - ( T.meal != 0 ? T.meal : .17 ) ); fd.hit = S.clock; if ( !fish && Z.lp == 0 && p.y < -3.3 ) Z.lp = 1 + (int)Floor( 1.6 * rnd.Next() ); }
        }
        // over backwards and round , mouth open , through the thick of it
        if ( !fish && Z.lp == 0 && Z.run == 0 && rs < .4 && x[1] < .4 && p.y < -3.4 && rnd.Next() < h * .05 * x[5] * 2 ) Z.lp = 1;
        // ── the strokes
        double hi = Mix( 1.02 , 1.30 , w.glides ) , lo1 = Mix( .94 , .66 , w.glides ); if ( all || Z.c > 0 || x[1] > .6 ) Z.go = 1; else if ( Z.go > 0 ) { if ( Z.s > vs * hi ) Z.go = 0; } else if ( Z.s < vs * lo1 ) Z.go = 1;
        double Ato = Z.go > 0 ? Cl( .42 + .5 * vs / sp + ( all ? .25 : 0 ) , .3 , 1.25 ) : .10 + .12 * rs; Z.A += ( Ato - Z.A ) * Ease( Z.go > 0 ? ( fish ? 10 : 2.4 ) : ( fish ? 4.5 : 1.6 ) ); double push1;
        if ( fish ) { double f = w.strokes * ( .50 + .72 * Cl( Z.s / sp , .1 , 2.4 ) ) * ( 1 - .45 * rs ); Z.ph += f * h * TAU; push1 = Z.go * Z.A * ( 1 + .6 * Cos( 2 * Z.ph ) ); }
        else {
            double f = w.strokes * ( .72 + .55 * Cl( vs / sp , .1 , 2.4 ) ) * ( all ? 1.5 : 1 ); if ( Z.go > 0 || Z.A > .25 ) ph += f * h; else { double g = .17 + Round( ph - .17 ); ph += ( g - ph ) * Ease( 1.6 ); }
            push1 = Z.go * Z.A * ( .35 + 2.4 * Max( 0 , Push( ph ) ) );
        }
        double rr = Abs( r ); Z.s = Max( .04 , Z.s + ( Max( 0 , vs * hi * 1.3 - Z.s ) * ( fish ? 4 : 1.5 ) * push1 - ( fish ? .085 : .05 ) * Z.s * Z.s * ( 1 + rr / 160 ) - .14 * Z.s - ( Z.s > vs * 1.6 && !all ? .6 * ( Z.s - vs * 1.6 ) : 0 ) ) * h );
        // ── which way. A fish turns on the spot; the big one leans , and the lean takes it round
        V3 hm = RoomToSwim(); if ( p.y > -.55 && Z.run == 0 ) hm.y = Min( hm.y , 0 ); double e = Wrap( psi + ( fish ? 26 : 14 ) * oc * ( 1 - Cl( Z.al * 1.2 ) ) - head ); V3 side = Right(); e += Cl( Dot( hm , side ) * 70 , -70 , 70 );
        if ( fish ) {
            r += ( Cl( e * ( 2.4 + 3 * x[1] ) , -( 80 + 190 * E ) , 80 + 190 * E ) * ( 1 - .6 * rs ) - r ) * Ease( 7 ); head += ( r + bow * Z.cs * 420 * ( Z.c < .45 ? 1 : 0 ) ) * h;
            // it shows its side for a moment , and the light flashes on it
            if ( !( Z.fl > 0 ) && Z.run == 0 && rnd.Next() < h * ( .03 + .22 * x[5] * x[5] ) ) { Z.fl = 1; Z.fs = rnd.Next() < .5 ? -1 : 1; } Z.fl = Max( 0 , Z.fl - h / .62 );
            double sf = Sin( PI * Z.fl ) , ph1 = Cl( r * .13 , -30 , 30 ) + Z.fs * 78 * sf * sf; phi += ( ph1 - phi ) * Ease( Z.fl > 0 ? 13 : 6 ); pp = 0;
        }
        else { double to = Z.lp != 0 ? 0 : Cl( e * 1.15 , -54 , 54 ) * ( 1 - .4 * rs ); pp += ( ( to - phi ) * 5.5 - pp * 4 ) * h; phi += pp * h; r += ( phi * ( .50 + .42 * Cl( Z.s / sp , 0 , 1.6 ) ) + bow * Z.cs * 60 - r ) * Ease( 2.6 ); head += r * h * ( Z.lp != 0 ? .2 : 1 ); }
        // ── up and down: it points where it wants to go
        if ( pitch1 == null ) { double lim = fish ? 46 : 32; y += 1.2 * hm.y; pitch1 = Cl( Math.Atan2( ( y - p.y ) * 1.15 , Max( 1.1 , Z.s * 1.1 ) ) / RAD , -lim , lim ) * ( 1 - .7 * rs ); if ( Z.in_ < 1.0 && p.y > -1.6 ) pitch1 = Min( pitch1.Value , th * ( 1 - Z.in_ * .5 ) ); }
        double pt = pitch1.Value;
        if ( Z.run == 0 ) { if ( p.y > -.75 && pt > 0 ) pt *= Sm( -.25 , -.75 , p.y ); if ( bed != 0 && p.y < -bed1 + 1.6 ) pt = Max( pt , 30 * Sm( 1.6 , .7 , p.y + bed1 ) ); }
        if ( Z.lp != 0 ) { double v1 = fish ? 300 : 62 + 16 * Z.s; qq += ( v1 - qq ) * Ease( 2.6 ); th += qq * h; Z.s += ( Max( Z.s , 2.7 ) - Z.s ) * Ease( 2 ); Z.go = 1; if ( th >= 360 ) { th -= 360; Z.lp--; } }
        else { double kk1 = fish ? 70 : 15 , c = fish ? 12.5 : 6.2; qq += ( Wrap( pt - th ) * kk1 - qq * c ) * h; th += qq * h; }
        // ── and the water lets it slip a little before it follows
        Z.v = Mix( Z.v , Nose( head , th ) * Z.s , Ease( Z.in_ < .5 ? 2.2 : fish ? 7 : 2.8 ) ); Z.v = Add( Z.v , hm , ( fish ? 3.2 : 1.8 ) * h );
        double sw1 = .16 * Exp( p.y * .45 ) , c0 = S.clock , bob = .05 * rs * Sin( clock * 1.3 + luck * 9 ) , heave = fish ? 0 : -.22 * flap * q.halfWide * .4 * Sin( TAU * ( ph - .05 ) ) * w.strokes * 2.2; V3 swell = new V3( sw1 * Cos( c0 * 1.1 + p.z * .3 ) , sw1 * Sin( c0 * 1.1 + p.x * .3 ) , 0 );
        v = Z.v; p = new V3( p.x + ( Z.v.x + swell.x ) * h , p.y + ( Z.v.y + swell.y + bob + heave ) * h , p.z + Z.v.z * h ); s0 = Z.v.Flat; vy = Z.v.y; sl = Dot( Z.v , side );
        Z.top = Max( 0 , Z.top - Max( 2.5 , -vy ) * h );
        if ( Z.run == 0 && p.y > -.22 && Z.top == 0 ) { p.y += ( -.22 - p.y ) * Ease( 9 ); if ( ( Z.ring -= h ) < 0 ) { Z.ring = .7; S.Ring( p.OnGround , .7 * ( fish ? 1 : 1.8 ) , 1.3 ); } }
        if ( bed != 0 && p.y < -bed1 + .6 ) p.y = -bed1 + .6;
        // ── what the body makes of it. Fins folded to go fast , out to stop , to turn , and to stay where it is
        bout = true; stall *= 1 - Ease( 5 ); dive = 0; u = 0; CL += ( 1 - CL ) * Ease( 4 );
        if ( fish ) {
            double open = Cl( .55 * rs + .30 * ( 1 - Z.go ) * Sm( 1 , .4 , Z.s / sp ) + .22 * Cl( rr / 220 ) ) , scull = .35 * rs + .18 * ( 1 - Z.go ) * Sm( 1.1 , .5 , Z.s / sp );
            for ( int i = 0; i < 2; i++ ) fl[i].To( Cl( 1 - open * ( 1 + .25 * Sin( clock * 2.1 + i * 2 ) ) - .25 * Cl( r * ( i == 1 ? -1 : 1 ) / 200 ) , .2 , 1 ) );
            flap += ( scull - flap ) * Ease( 4 ); am[0] = flap; am[1] = flap * .92; ph += 1.5 * h * ( flap > .05 ? 1 : 0 ); br *= 1 - Ease( 5 );
        }
        else {
            double fold = Z.run == 2 && p.y > -1 ? .25 : 0; for ( int i = 0; i < 2; i++ ) fl[i].To( fold );
            flap += ( ( Z.go > 0 || Z.A > .3 ? Z.A * .95 : .06 ) - flap ) * Ease( 3.2 ); for ( int i = 0; i < 2; i++ ) am[i] = flap * ( 1 - .30 * ( i == 0 ? 1 : -1 ) * Cl( phi / 50 ) ); br *= 1 - Ease( 3 );
        }
        amp = flap;
        double A1 = fish ? Z.A * Mix( .55 , 1 , Sm( .2 , 1 , Z.s / sp ) ) + .10 * rs : 0; wag = fish ? -5.5 * A1 * Sin( Z.ph + .35 ) + bow * Z.cs * 16 : 0;
        Z.ty = fish ? 36 * A1 * Sin( Z.ph - 1.15 ) - r * .10 - bow * Z.cs * 58 * ( Z.c < .5 ? 1 : -.6 ) : -r * .42 + 5 * Sin( clock * .9 + luck * 9 ); Z.tp = fish ? 0 : -qq * .35 + 9 * flap * Sin( TAU * ( ph - .34 ) );
        for ( int i = 0; i < 2; i++ ) { ex[i].To( Cl( 1 - .10 * Max( 0 , r * ( i == 1 ? 1 : -1 ) / 90 ) , .4 , 1.05 ) ); } for ( int i = 0; i < 2; i++ ) ld[i].To( 0 );
        tw.To( Cl( r * .08 , -20 , 20 ) ); ty.To( fish ? Z.ty * .8 : Z.ty ); te.To( fish ? 0 : Z.tp ); tf.To( Cl( .30 + .35 * rs + .25 * Cl( rr / 200 ) ) ); op.To( 0 ); al.To( Cl( x[1] * .7 + x[2] * .4 ) ); cr.To( 0 ); sq.To( 0 );
        if ( all && rnd.Next() < h * ( fish ? 5 : 9 ) && Z.run == 2 ) S.Bubbles( Add( p , Fwd( head ) , -.4 * Long1 ) , 1 , .35 , V3.zero );
        else if ( rnd.Next() < h * .10 ) S.Bubbles( Add( p , Nose( head , th ) , .45 * Long1 ) , 1 + (int)Floor( 2 * rnd.Next() ) , .12 , V3.zero );
        if ( Z.run == 2 && p.y > -.02 && Z.v.y > 1 ) GoOut(); else if ( p.y > -.05 ) p.y = Min( p.y , Z.run != 0 ? .2 : Z.top - .05 );
    }
    double wag;

    // ── what it was asked to do , in the water's own terms
    bool low1;
    void Told()
    {
        if ( !Dives ) { if ( low1 ) { low1 = false; lift = q.ground.height; } return; }
        low1 = true; lift = Min( q.ground.height , .3 );
        if ( down ) GoIn();                         // it sat on top of it until now
        Water Z = wat ?? ( wat = Fresh() ); CrystalMind m = mind; Wish Q = wish; bool A = asks;
        if ( flyFor > 0 ) { flyFor -= H; Z.more = Max( Z.more , 1 ); if ( flyFor <= 0 ) Z.more = 0; }
        if ( Q == Wish.Fright ) { m.x[1] = Max( m.x[1] , .98 ); m.shock = 1.1; m.from = Add( p , Fwd( head + 60 * rnd.Next() - 30 ) , 4 ); m.hasFrom = true; }
        else if ( Q == Wish.Eat ) { m.food = 1; m.push[0] = 1; Z.rest = 0; if ( S.food.Count > 0 ) { Crumbs f = S.food[0]; f.p = Add( p.OnGround , Fwd( head + 20 ) , 5 ); f.deep = Max( p.y - .4 , -( bed == 0 ? 9 : bed ) + 2 ); f.left = 1.2; f.wait = 0; } }
        else if ( Q == Wish.Show ) { if ( q.swims == Swim.LikeAFish ) { Z.fl = 1; Z.more = 2; } else if ( p.y < -3.2 ) Z.lp = 2; else { Z.more = 1; m.x[5] = Max( m.x[5] , .8 ); } }
        wish = Wish.None;
        if ( asks ) { asks = false; Z.more = 1; Z.rest = 0; }
        if ( ask != Ask.None ) { if ( stroll != null ) { Z.rest = 0; m.push[6] = .8; } else if ( Q == Wish.None && !A ) { Z.rest = 9; Z.more = 0; Z.run = 0; Z.wind = 0; } ask = Ask.None; }
        stroll = null; way3 = null; after = false; stay = 0; m.go = 0;
    }
    // out of the water , now
    public void Leap() { if ( wat != null && sub ) { wat.wind = 1.1; wat.in_ = 9; } }

    // ── is this moment the water's?
    bool Swum()
    {
        if ( !Dives ) { if ( sub ) { sub = false; out1 = null; p.y = Max( p.y , lift + .1 ); vy = Max( vy , 3 ); fl[0].x = fl[1].x = 0; } return false; }
        if ( !sub ) return false;
        SwimOn(); Calm( 6 ); tip[0] += wag; return true;
    }

    // the tail of one that is made stone by stone: whatever points back , behind the middle , swings about its own root
    double[][] tailWas; int[] tailLinks = new int[0];
    void TailInTheWater()
    {
        Water Z = wat; if ( Z == null ) return;
        double k = Z.tk = Z.tk + ( ( sub ? 1 : 0 ) - Z.tk ) * Ease( sub ? 9 : 5 ); if ( k < .01 ) return;
        V3 w = Add( R.y * ( -Z.ty * RAD * k ) , R.x , -Z.tp * RAD * k ) , f = R.z;
        if ( tailWas == null || tailWas.Length != 60 ) tailWas = new double[60][];
        for ( int i = tailWas.Length - 1; i > 0; i-- ) tailWas[i] = tailWas[i - 1];
        tailWas[0] = new[] { Z.ty , Z.tp }; if ( tailLinks.Length != held1.Length ) tailLinks = new int[held1.Length]; for ( int i = 0; i < tailLinks.Length; i++ ) tailLinks[i] = -1;
        foreach ( int i in fig.order ) {
            Held s = held1[i]; CrystalFigure.One e = fig.all[i]; if ( !s.on || e.side != 0 ) continue; Held P = e.on >= 0 && !e.by && tailLinks[e.on] >= 0 ? held1[e.on] : null;
            if ( P != null ) s.p2 = P.p2 + Frame( P.d2 , P.u2 ) * new V3( e.at.x , e.at.y , e.at.z * fig.all[e.on].L * fig.so.longer );
            double z = Dot( s.p2 - p , f ) / Long1 , back = -Dot( s.d2 , f ); if ( P == null && ( back < .3 || z > -.12 ) ) continue;
            // one made of many goes like a rope: each does what the one before it did a moment ago , and a little more of it
            int m = tailLinks[i] = P != null ? tailLinks[e.on] + 1 : 0 , n = Math.Min( 59 , m * 7 ); while ( tailWas[n] == null ) n--; double g = 1 + .3 * m;
            V3 a = ( m > 0 ? Add( R.y * ( -tailWas[n][0] * RAD * k * g ) , R.x , -tailWas[n][1] * RAD * k * g ) : w ) * ( P != null ? 1 : Sm( .3 , .7 , back ) ); s.d2 = CrystalFigure.Spin( a , s.d2 ); s.u2 = CrystalFigure.Spin( a , s.u2 );
        }
    }

    // in a word , for whoever wants to know
    public string InTheWaterItIs { get { return !sub ? null : wat.run != 0 || wat.wind > .8 ? "about to leap" : wat.rs > .6 ? "resting in the water" : "swimming"; } }
}
}
