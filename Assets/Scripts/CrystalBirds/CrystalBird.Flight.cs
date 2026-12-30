using System;
using System.Collections.Generic;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// Flying. Two wings that each make their own lift , a tail that corrects , and a weight that has to be held up.
public partial class CrystalBird
{
    const double G0 = 15;

    double sl , vy , r , phi , pp , th , qq , u , CL = 1;        // slipping aside , climbing , turning , bank and how fast it rolls , nose and how fast it tips , what it steers , lift asked of the wings
    double br , flap , stall , dive , tl , ph , g1 = 1 , g2 = 1; // brake , effort , stalled , wings half shut , which way a beat pushes , where in the beat it is
    bool   bout = true;                                          // beating , or letting itself sink
    double up;                                                   // just off the ground
    int    way2;
    Urge   want;

    struct Felt { public double phi , pp , vy , s , head; }
    readonly List<Felt> past = new List<Felt>();

    // the air where a wing is: eddies , gusts , and what another bird has just been through
    V3 Air( V3 a )
    {
        double t = S.clock , k = S.wind * ( .35 + .65 * T.nerves ) * ( a.y < 1.2 ? .35 + .5 * a.y / 1.2 : 1 ) , x = a.x * .55 , y = a.z * .55;
        V3 w = new V3( .9 * Sin( y * 1.1 + t * .9 ) + .5 * Sin( x * 2.3 - t * 1.7 ) , .95 * Sin( x * 1.3 + t * 1.15 + 2 * Sin( y * .7 ) ) + .65 * Sin( y * 2.1 - t * 1.9 + 1.3 ) + .35 * Sin( x * 4.7 + t * 3.1 ) , .8 * Sin( x * .9 - t * .8 + 2 ) ) * k;
        foreach ( CrystalFlock.Gust g in S.gusts ) {
            if ( !g.set ) { g.set = true; g.o = S.birds[0].p; }
            double n = ( g.t - .22 - Dot( a - g.o , Nrm( g.d.OnGround ) ) / 8 ) / 1.3 , f = g.k * Sm( 0 , .12 , n ) * ( 1 - Sm( .35 , 1 , n ) );
            w = Add( w , g.d + V3.up * ( .45 * Sin( n * 9 ) + .55 ) , f );
        }
        // down in the middle , up at the edges
        foreach ( CrystalBird b in S.birds ) if ( b != this && !b.down ) {
            V3 d = a - b.p; double back = -Dot( d , Fwd( b.head ) );
            if ( back <= .6 || back >= 8 ) continue;
            double e = Abs( Dot( d , b.Right() ) ) / b.q.halfWide;
            if ( e < 2 && Abs( d.y ) < 1.6 ) w = Add( w , V3.up , 1.5 * b.flap * Exp( -back / 5 ) * ( 1 - Abs( d.y ) / 1.6 ) * ( e < .9 ? -1 : 1.1 * Exp( -( e - 1.1 ) * ( e - 1.1 ) * 4 ) ) );
        }
        return w;
    }

    void InTheAir()
    {
        if ( Swum() ) { posing = false; return; }
        if ( falling != null ) { Sink(); return; }          // it has let go over the place it wants
        posing = false;
        double vy0 = vy;
        Fly_();
        if ( !down ) {
            Calm( 6 ); over = 0;
            if ( unrolled != 0 ) { flip = unrolled; unrolled *= 1 - Ease( 7 ); if ( Abs( unrolled ) < 1 ) unrolled = 0; }
            Going(); Scare( new Posture() ); Frightened();
            wave = 0; showing = null;
            Flourish( vy0 );
        }
        else { going = null; over = 0; mz = null; fa = 0; aside = null; apart1 = 0; }
    }

    void Fly_()
    {
        const double h = H;
        Flight M = q.flight;
        Urge W = mind.Steer( S );
        Come( W );
        want = W;
        double s = Max( .6 , s0 ) , arm = q.halfWide * .55 , hh = p.y - lift;
        V3 Rt = Right();
        double[] x = mind.x;

        // reflexes work on what it felt a moment ago
        past.Add( new Felt { phi = phi , pp = pp , vy = vy , s = s , head = head } );
        if ( past.Count > 40 ) past.RemoveAt( 0 );
        int lag = Math.Max( 1 , (int)Round( T.react / H ) );
        Felt was = past[Math.Max( 0 , past.Count - 1 - lag )];
        double e = Wrap( W.psi - was.head );
        if ( Abs( e ) > 120 ) { if ( way2 == 0 ) way2 = e > 0 ? 1 : -1; e = Abs( e ) * way2; } else way2 = 0;
        turnTo = e;
        double bk = W.bank * ( W.land != 0 ? Mix( 1 , .85 , W.land ) : 1 ) , pT = Cl( ( e - ( r + was.phi * .5 ) * T.lead ) * T.keen , -bk , bk ) * Cl( .15 + s / T.speed * 1.1 ) + T.wobble * T.nerves * Noise( 1.1 );
        double er = pT - was.phi , dead = T.tol * ( 1 - Cl( Abs( e ) / 40 ) );
        er = Abs( er ) < dead ? 0 : er - Sign( er ) * dead;
        double uT = Cl( ( er * T.gain - was.pp * .17 * T.gain ) / 28 , -1 , 1 );
        u += ( uT - u ) * Ease( 16 * T.quick );

        // how much holding up it needs
        double vT = Cl( ( W.alt - p.y - was.vy * .25 ) * T.climb , -T.sink * ( 1 + W.land * ( .6 + .7 * Sm( 5 , 1.5 , W.D ) ) ) , T.rise ) + W.vy;
        if ( W.vt != null ) vT = Mix( vT , W.vt.Value , W.land );
        double slowing = W.br ?? Sm( .95 , .55 , W.sp / T.speed ) * Sm( 5 , 1.4 , W.D ) * W.land;
        br += ( Max( slowing , x[1] > .8 && s > T.speed * 1.2 ? .4 : 0 ) - br ) * Ease( 5 );
        double ay = ( vT - was.vy ) * T.hold * ( W.firm == 0 ? 1 : W.firm ) , c = Cos( phi * RAD ) , qd = ( s / T.speed ) * ( s / T.speed ) , ge = .34 * Exp( -Max( 0 , hh ) / ( .42 * q.halfWide ) ) , need = ( G0 + ay ) / ( G0 * Max( .12 , qd ) * Max( .5 , c ) ) , top = 1.55 + .5 * br;

        // beats come in bouts , because it lets itself sink and slow a little before it bothers. What a beat gives is a push: mostly up when it is slow , mostly forward when it is not
        double dr = .055 * qd * ( 1 - .4 * ge ) + .05 * CL * CL * qd + .62 * br * ( .25 + qd ) + .05 * Abs( u ) , lf = Min( need , top ) * qd * Max( .5 , c ) * ( 1 + ge ) , Nv = Max( 0 , 1 + ay / G0 - lf ) / Max( .6 , c );
        double dn = W.work ? 0 : W.land * Sm( 5 , 2 , W.D ) * Sm( -.6 , .6 , -vT ) , Nf = Max( 0 , dr * .9 * ( 1 - br ) * ( 1 - dn ) + ( W.sp * ( 1 - .55 * br ) - s ) * .14 + Max( 0 , vy ) / Max( 3 , s ) * .6 ) , lack = Hyp( Nv , Nf ) / M.push;
        tl += ( Math.Atan2( Nf , Nv + .05 ) - tl ) * Ease( 8 );
        if ( bout ? lack < .07 - T.waste * .05 + .12 * dn : lack > .27 - T.waste * .17 ) bout = !bout;
        double fT = bout ? Cl( Max( ( .42 + T.waste * .20 ) * ( 1 - .75 * dn ) , lack * 1.02 ) , 0 , 1.2 ) : 0;
        flap += ( fT - flap ) * Ease( bout ? 9 : 5 ); amp = flap;

        double hz = q.beat.perSecond * ( 1 + .28 * Cl( lack ) + .35 * br + .25 * x[1] ) * ( 1 + .07 * Noise( 3 ) ) , beat = Floor( ph );
        float[] phrase = q.beat.phrase , strong = q.beat.strong;
        if ( bout || flap > .12 ) ph += hz * h * ( phrase.Length > 0 ? phrase[Turn( beat , phrase.Length )] : 1 );
        else { double g = .17 + Round( ph - .17 ); ph += ( g - ph ) * Ease( 4 ); }
        if ( Floor( ph ) != beat ) {
            double st = strong.Length > 0 ? strong[Turn( Floor( ph ) , strong.Length )] : 1;
            bool hang = q.beat.hangs.Length > 0;
            g1 = st * ( 1 + ( rnd.Next() - .5 ) * T.uneven * ( hang ? .35 : 1 ) );
            g2 = st * ( 1 + ( rnd.Next() - .5 ) * T.uneven * ( hang ? .35 : 1 ) ) * ( strong.Length > 0 && !hang ? .94 : 1 );
        }
        CL += ( Cl( need , .15 , top ) - CL ) * Ease( 9 );
        stall += ( Sm( 0 , .7 , need - top ) * ( 1 - .6 * Cl( flap ) ) - stall ) * Ease( 6 );

        // each wing on its own: its own air , its own reach , its own beat
        double L0 = 0 , L1 = 0;
        for ( int i = 0; i < 2; i++ ) {
            int sd = i == 0 ? 1 : -1;
            V3 a = Air( Add( p , Rt , sd * arm ) );
            double va = Max( .3 , s - Cl( r * RAD * sd * arm * .8 , -.24 * s , .24 * s ) - Dot( a , Fwd( head ) ) * .5 ) , k = va / T.speed;
            // the inner wing draws in and flattens , the outer one reaches and beats deeper
            double eT = 1 - T.lean * Max( 0 , u * sd ) * .42 + .06 * Max( 0 , -u * sd ) - dive * .55 - .20 * Cl( -a.y * .5 ) * ( 1 - flap ) + .03 * Noise( 5 + i * 3 );
            ex[i].To( Cl( eT , .35 , 1.08 ) );
            am[i] = flap * ( i == 0 ? g1 : g2 ) * ( 1 - u * sd * .38 );
            double Lf = .5 * G0 * ( k * k * CL * ( 1 - .42 * stall ) * ( 1 + ge ) * ( .35 + .65 * ex[i].x ) + 1.15 * a.y * k / T.speed * 3.1 * M.wind + am[i] * M.push * Cos( tl ) * Max( 0 , Push( ph - ( i == 1 ? .012 : 0 ) ) ) / .30 );
            ld[i].To( Cl( Lf / ( .5 * G0 ) - 1 , -1.2 , 2.4 ) );
            if ( i == 0 ) L0 = Lf; else L1 = Lf;
        }
        // roll: the difference between the two , what it does about it , and the air holding it back
        pp += ( ( L1 - L0 ) / G0 * M.rollPower * .55 + u * M.rollPower * .95 * ( .4 + .6 * Min( 1.2 , s / T.speed ) ) - pp * M.rollStops ) * h;
        // tipped too far over , it drops the turn and rights itself first , or it would only wind itself in tighter
        double ov = Max( 0 , Abs( phi ) - 54 );
        if ( ov > 0 ) pp -= Sign( phi ) * Min( 1 , ov / 16 ) * M.rollPower * 1.5 * h;
        phi += pp * h;
        if ( Abs( phi ) > 88 ) { phi = Cl( phi , -88 , 88 ); pp *= .5; }
        // turning follows the bank late , so it slips first; the reaching wing drags the nose the wrong way , and the tail puts that right
        double tn = Math.Tan( Cl( phi , -75 , 75 ) * RAD ) , rT = G0 * tn / Max( 2.4 , s ) / RAD - u * 7 * ( 1 - T.tail * .6 );
        r += ( rT - r ) * Ease( M.noseFollows );
        head += r * h;
        sl += ( G0 * tn * .55 - s * r * RAD * .55 - sl * 2.2 + Dot( Air( p ) , Rt ) * 1.2 * M.wind ) * h;
        double thr = flap * M.push * Sin( tl ) * Max( 0 , Push( ph ) ) / .30;
        s0 = Cl( s + ( G0 * ( thr - dr ) - G0 * vy / Max( 3 , s ) * .75 + Dot( Air( p ) , Fwd( head ) ) * .4 * M.wind ) * h , .5 , T.speed * 2 );
        vy += ( ( L0 + L1 ) * Max( .2 , Cos( phi * RAD ) ) - G0 - vy * .35 ) * h;
        dive += ( Cl( ( -vT - 2.6 ) / 3 + ( x[5] > .5 && vT < -1 ? .3 : 0 ) ) * ( 1 - W.land ) - dive ) * Ease( 5 );
        // nose: along the path , plus what the wings ask for , plus the brake
        double nose = Math.Atan2( vy , Max( 1.8 , s ) ) / RAD * .72 + ( CL - 1 ) * 10 + br * 34 + 2 + 4 * Lift( ph + .16 ) * flap + W.nose;
        qq += ( ( nose - th ) * 60 * T.quick - qq * 9 ) * h; th += qq * h;
        tw.To( -u * 30 * T.tail - pp * .10 ); ty.To( -sl * 7 * T.tail + r * .12 );
        te.To( -br * 22 + -qq * .10 - 6 * Push( ph ) * flap - 4 * CL + 4 );
        tf.To( Cl( .10 + .95 * br + Abs( u ) * .5 + Abs( sl ) * .12 + .5 * stall + .25 * Max( 0 , CL - 1 ) ) );
        v = Add( Fwd( head ) * s0 , Rt , sl ) + V3.up * vy; p = Add( p , v , h );
        foreach ( Spring f in fl ) f.To( 0 );
        op.To( 0 ); al.To( Cl( x[1] * .7 + x[2] * .4 ) ); cr.To( 0 ); sq.To( 0 );

        if ( aloft > .3 && p.y < lift + .6 ) { p.y += ( lift + .6 - p.y ) * Ease( 6 ); vy = Max( vy , .4 ); }      // that isn't the ground yet: the air holds it
        // the ground comes up
        if ( p.y <= lift + .02 && vy <= .6 && !( aloft > .3 ) ) {
            if ( up == 0 ) Touch();
            else if ( p.y < lift ) { p.y = lift; double was2 = vy; vy = Max( 0 , -vy * .35 ) + .25; if ( was2 < -.4 && S.wet ) S.Ring( p , 1.1 , 1 ); }
        }
        if ( up != 0 && ( up -= h ) < 0 ) up = 0;
    }
    static int Turn( double beat , int n ) { return (int)( ( ( beat % n ) + n ) % n ); }

    // ── flying with the others. The one in front leaves a road behind it , and each of the rest has a place against that road: so far back , so far out , so high.
    // In a turn the shape bends round with the road , the way a skein does , and none of them has to swing across the sky to keep up
    V3 at2 , at3; bool hasAt2 , hasAt3; int round;
    double along; double? lone;                     // how much it wants to be with them , this moment. It goes along , lets go , does its own thing for a while , and catches up
    void Join( Urge W )
    {
        CrystalBird a = S.birds[0];
        if ( !CrystalFlock.Shaped( q.flocks ) ) return;
        if ( a == this ) {
            if ( S.keepUp <= 0 ) return;
            V3 d0 = p - S.home; double l = d0.Flat; if ( l == 0 ) l = 1; double outw = YawTo( d0 );
            if ( round == 0 ) round = Wrap( head - outw ) > 0 ? 1 : -1;
            W.psi = outw + round * ( 90 + Cl( ( l - Max( 24 , q.halfWide * 8.5 ) ) * 4 , -60 , 60 ) ); W.bank = 15; W.sp = T.speed * .9; W.alt = lift + 4.3 + .5 * Sin( S.clock * .4 ); W.land = 0; W.vt = null;
            return;
        }
        if ( a.down || !S.HasRoad || mind.shock > .5 || a.falling != null || falling != null ) { hasAt2 = false; return; }
        int n = S.birds.Count , i = S.birds.IndexOf( this ) - 1;
        double g = ( q.halfWide * 1.3 + .3 ) * q.flockRoom , hd; V3 at = CrystalFlock.Place( q.flocks , i , S.clock , n ) , t = S.OnRoad( -at.z * g - .12 * a.s0 , out hd ) , f = Fwd( hd ) , side = new V3( Cos( hd * RAD ) , 0 , -Sin( hd * RAD ) );
        V3 Q = Add( t , side , at.x * g ) + V3.up * ( at.y * g );
        Q.y = Max( Q.y , lift + 1.3 + .1 * i );
        double psi0 = W.psi , alt0 = W.alt , sp0 = W.sp , vy00 = W.vy , bank0 = W.bank , land0 = W.land , s00 = s0 , head0 = head; double? br0 = W.br , vt0 = W.vt; V3 p0 = p;
        lone = ( lone ?? rnd.Next() * 2 - 1 ) * ( 1 - H / 7 ) + Sqrt( 2 * H / 7 ) * ( rnd.Next() + rnd.Next() + rnd.Next() - 1.5 ) * 1.6;
        double to = S.keepUp > 0 ? 1 : Sm( -.7 , .8 , lone.Value + 1.5 * ( mind.x[4] - .28 ) + Alone( flies ) + 1.8 * Sm( 3.2 * g , 8 * g , ( Q - p ).Flat ) );
        along += ( to - along ) * Ease( S.keepUp > 0 ? 3 : .9 );
        V3 qv = hasAt2 ? ( Q - at2 ) * ( 1 / H ) : f * a.s0;
        at2 = Q; hasAt2 = true;
        at3 = hasAt3 ? Mix( at3 , qv , Ease( 5 ) ) : qv; hasAt3 = true;
        V3 d = Q - p; double ds = d.Flat , near = Sm( 3.2 * g , .5 * g , ds );
        V3 A = at3.OnGround + d.OnGround * Min( 1.1 , 5.5 / Max( .1 , ds ) ); double sp = A.Flat;
        W.land = 0; W.vt = null; W.psi = YawTo( A );
        double e0 = Wrap( W.psi - head ) , er = Abs( e0 );
        W.psi = head + Cl( e0 * 2.4 , -115 , 115 );
        W.sp = Cl( sp * Mix( .45 , 1 , Sm( 75 , 12 , er ) ) , T.speed * .45 , T.speed * 1.6 );
        W.br = Cl( ( s0 - W.sp - .8 ) / 5 , 0 , .55 );
        s0 += ( W.sp - s0 ) * Ease( 3.2 ); head += e0 * Ease( 2.6 );
        W.alt = Q.y; W.vy = Cl( at3.y , -1.5 , 1.5 ); W.bank = Max( 48 , W.bank );
        if ( along > .5 ) { mind.set = Min( mind.set , .3 ); mind.spot = null; }
        // the last little bit it slips across , as birds do that fly close
        double k = near * 1.9 * H;
        p = new V3( p.x + Cl( d.x , -2 , 2 ) * k , p.y + Cl( d.y , -1 , 1 ) * k * .8 , p.z + Cl( d.z , -2 , 2 ) * k );
        W.land = Mix( land0 , W.land , along ); W.sp = Mix( sp0 , W.sp , along ); W.alt = Mix( alt0 , W.alt , along ); W.vy = Mix( vy00 , W.vy , along ); W.bank = Mix( bank0 , W.bank , along ); if ( br0 != null ) W.br = Mix( br0.Value , W.br.Value , along );
        W.psi = psi0 + Wrap( W.psi - psi0 ) * along; if ( along < .5 ) W.vt = vt0;
        p = Mix( p0 , p , along ); s0 = Mix( s00 , s0 , along ); head = head0 + ( head - head0 ) * along;
    }

    // up and down with them , one after the other
    bool hdWas , hdOn , hdSet; double hdT;
    void Heed()
    {
        CrystalBird a = S.birds[0];
        if ( !CrystalFlock.Shaped( q.flocks ) || a == this ) return;
        if ( !hdSet ) { hdSet = true; hdWas = a.down; }
        if ( a.down != hdWas ) { hdWas = a.down; hdT = .18 + .16 * S.birds.IndexOf( this ) + .25 * rnd.Next(); hdOn = true; }
        if ( !hdOn || ( hdT -= H ) >= 0 ) return;
        if ( a.down ) { if ( down ) hdOn = false; else mind.set = Max( mind.set , .93 ); }
        else if ( !down ) hdOn = false;
        else mind.go = Min( 1.02 , mind.go + 2.2 * H );
    }
}
}
