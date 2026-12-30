using static CrystalBirds.CM;

namespace CrystalBirds
{
// Only the body , lent to somebody who already has a mind: the bats in their cave , the swallows at their nests , the bees ( CrystalBodies ).
// They say where it is , which way round , how it beats and how far each wing is shut. What the crystals make of that is the same as for every other bird.
public partial class CrystalBird
{
    // How somebody holds it , in its own meters
    public struct Pose
    {
        public V3 at; public M3 turned;                         // turned: its right , its top , its front
        public double phase , beat , shutL , shutR;             // phase: 0 with the wings at the top
        public double rests , hangs , look;                     // 0 to 1. look: -1 to 1 , left to right
        public double feet;                                     // how far its feet are from its middle: behind it when it hangs , under it when it stands. 0: never mind
    }

    bool lent; double rests1 , hangs1 , shift; int says;
    // How high the ground under it is , in its own meters. Up there it is wherever it sits
    double Bottom { get { return lent && p.y > 100 ? down ? p.y - lift : 0 : 0; } }
    // high up there is nothing round it that it could bump into
    public static CrystalBird Lent( CrystalBirdSO q , CrystalFlock S , int seed , double high = 1000 )
    {
        CrystalBird b = new CrystalBird( q , S , new V3( 0 , high , 0 ) , 0 , false , seed ); b.lent = true; b.mind.x[1] = 0; return b;
    }

    // one sixtieth of a second
    public void Follows( Pose a )
    {
        if ( seen != q.changed ) Read();
        before = p; floorWas = floor; V3 was = v; p = a.at; if ( says++ == 0 ) before = p; else v = ( p - before ) * ( 1 / H ); clock += H;
        double go = v.Length; if ( go > 60 ) v = v * ( 60 / go ); V3 pull = ( v - was ) * ( 1 / H ); double l = pull.Length; if ( l > 60 ) pull = pull * ( 60 / l );
        ac = Mix( ac , pull , Ease( 26 ) ); s0 = Min( go , T.speed * 1.5 );
        rests1 += ( Cl( a.rests ) - rests1 ) * Ease( 11 ); hangs1 = Cl( a.hangs ); down = rests1 > .55; sits = down ? sits + H : 0;
        ph = a.phase; flap += ( Cl( a.beat ) - flap ) * Ease( 14 ); amp = flap; am[0] = am[1] = flap; u = 0; CL = 1; br = 0; shk = 0; flip = over = 0; rises = 0;
        fl[0].x = Cl( a.shutR ); fl[1].x = Cl( a.shutL ); fl[0].v = fl[1].v = 0;
        for ( int i = 0; i < 2; i++ ) { ex[i].x = 1; ld[i].To( .3 * flap ); hit[i] = 0; }
        M3 M = a.turned; double flat = M.z.Flat; if ( flat > .15 ) head = YawTo( M.z );
        yaw = head; pitch = Math2( M.z.y , flat ); roll = 0; th = pitch; phi = 0;
        // the way it sits is drawn upright. Whoever hangs is turned that way , back outward
        if ( hangs1 > 0 ) {
            // and swings with whoever hangs there
            double y1 = M.y.Flat > .15 ? YawTo( M.y ) + 180 : head; M3 up1 = new M3( -M.x , -M.z , -M.y ) * Seat.Turned( kind.seat.w ); double k = Sm( .15 , .95 , hangs1 );
            V3 z = Nrm( Mix( M.z , up1.z , k ) ) , y = Square( Mix( M.y , up1.y , k ) , z ); if ( k > .5 ) { y = Nrm( Mix( M.y , up1.y , k ) ); z = Square( Mix( M.z , up1.z , k ) , y ); }
            M = new M3( Cross( y , z ) , y , z ); if ( k > .5 ) head = yaw = y1;
        }
        else if ( rests1 > .01 && kind.seat.w.Length > 1e-6 ) M = M * Seat.Turned( kind.seat.w * rests1 );
        if ( fig == null && hangs1 == 0 ) M = M * Rot( 0 , q.ground.stands * rests1 , 0 );
        R = M; hy.x = yaw + 60 * a.look; hy.v = 0; hp.x = hp.v = 0;
        o = Add( p , Mix( a.turned.y , -a.turned.z , hangs1 ) , shift );
        tw.To( 0 ); ty.To( 0 ); te.To( 0 ); tf.To( down ? 0 : .15 ); cr.To( 0 ); op.To( .3 * Sin( clock * T.breath ) * rests1 ); al.To( .3 );
        if ( fig == null ) for ( int i = 0; i < 2; i++ ) {
            // legs: laid back in the air , under it when it stands
            Feet f = q.feet; int s = i == 0 ? 1 : -1; V3 h = At3( s * f.apart , f.hipUp , f.hipForward ) , back = f.longLegs ? Add( h , Nrm( At3( s * ( f.apart + .015 ) , f.hipUp - f.trailLow , f.hipForward - f.length ) - h ) , f.length ) : At3( s * f.apart * .8 , f.hipUp - .16 , f.hipForward - .42 );
            feet[i].p = Mix( back , Add( h - a.turned.y * Dot( h - p , a.turned.y ) , a.turned.y , -lift ) , rests1 ); feet[i].t = 1; feet[i].on = false;
        }
        StonesStep();
        Seats( a );
    }
    void SignsOfOthers()
    {
        Figure f = fig.so; sk.w = f.turnsFast; sk.z = f.turnsSoftly; sk.To( Max( rests1 , hangs1 ) );
        for ( int i = 0; i < 2; i++ ) { Spring s = kk[i]; s.w = f.shutsFast * 1.4; s.z = f.shutsSoftly; s.To( Cl( fl[i].x ) + ( down ? .012 * Sin( clock * T.breath + i * .4 ) : 0 ) ); deep[i] = flap * f.beats; }
        fa1 = flap; shown1 = 0; double fast = down ? v.Length : 0; wk1 += ( Sm( .08 , .7 , fast ) - wk1 ) * Ease( 10 ); step1 += fast * H / 1.25; gone1 += v.Length * H;
    }
    // whatever shape it is , its feet are where theirs were: the top of it at the ceiling , or the bottom of it on the ground
    void Seats( Pose a )
    {
        double to = 0 , best = -99; bool hung = hangs1 > .5; V3 up1 = hung ? -a.turned.z : -a.turned.y;
        if ( hung || rests1 > .3 && a.feet > 0 ) {
            if ( fig != null ) for ( int i = 0; i < held1.Length; i++ ) { double x = Dot( held1[i].p2 - o , up1 ); best = Max( best , Max( x , x + Dot( held1[i].d2 , up1 ) * fig.all[i].L * fig.so.longer ) ); }
            else for ( int i = 0; i < B.Length; i++ ) best = Max( best , Max( Dot( B[i].o - o , up1 ) , Dot( B[i].o - o , up1 ) + Dot( B[i].d , up1 ) * kind.stones[i].cut.L ) );
            to = hung ? a.feet - best : ( best - a.feet ) * rests1;
        }
        shift += ( to - shift ) * Ease( 9 );
    }
}
}
