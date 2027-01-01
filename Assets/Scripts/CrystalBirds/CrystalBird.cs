using System.Collections.Generic;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// One bird. It is told nothing: its mind says what it would like , and the body works out the rest from what it is made of.
// This part is what it is and how one moment goes. Flight , Ground , Ways ( landing , walking , eating ... ) , Flies and Stones are the rest of it.
public partial class CrystalBird : ISeen
{
    public readonly CrystalBirdSO q;
    public CrystalKind   kind { get; private set; }
    public readonly CrystalFlock  S;
    public readonly Chance        rnd;
    public readonly CrystalMind   mind;
    public Traits T;

    public V3     p , v;                            // where its middle is , and how it goes
    public bool   down;                             // it stands on something
    public double head , yaw , pitch , roll , lift;     // lift: how high its middle is held
    public double clock , luck , amp , s0 , turnTo;
    V3 ac;                                          // how it is being thrown about

    readonly Spring[] fl , ex , ld;                 // for each wing: how far shut , how far out , how much it carries
    readonly double[] am = new double[2];           // how deep it beats
    readonly Spring tw , ty , te , tf;              // tail: twist , aside , up , fan
    readonly Spring hy , hp;                        // head
    readonly Spring sq , op , al , cr;              // squash , breath , alert , crouch
    readonly Spring oy , opp , oz , ta , no , th2;  // what the ways add: turned , tipped , rolled , taller , nose , head thrust
    readonly List<Spring> quickened = new List<Spring>();
    readonly double[] vary = { 1 , 1 , 1 , 1 , 1 , 1 , 1 , 1 , 1 };
    int seen;                                       // which version of the asset it was made from

    public V3 At { get { return p; } }
    Landing land { get { return q.landing; } }
    bool WaterHome { get { return OnWater( q ); } }
    // whoever sits in a tree never lives on the water
    public static bool OnWater( CrystalBirdSO q ) { return !CrystalTree.Off( q.sits ) && !Downhill( q ) && ( q.landing == Landing.SkisOnWater || q.landing == Landing.OpensLikeALily || q.walk == Walk.Plainly && q.sits == Perch.OnTheWater || Swims( q ) ); }
    public static bool Wet( CrystalBirdSO q ) { return OnWater( q ) || !CrystalTree.Off( q.sits ) && !Downhill( q ) && q.ground.walksIntoWater; }

    // The ground isn't flat. How much higher it is somewhere than right under the bird: the slope there , and 0 while it flies high
    public double slopeX , slopeZ;
    public double floor , air;                      // how high the ground under it is in the real world , and what that was smoothed out to while it flies. Only whoever draws them cares
    public float swell , waveIs; public int floats = -1;                 // how much the wave under it lifts it , how high that wave is , and its place in the list of those on the water ( CrystalBirdGarden.Waves )
    public double aloft , top , under , rises; public int branch = -1; public bool coming;                    // how much higher than that it lives up there , and how steeply it goes there , in degrees
    public V3     strays;                           // its own bit away from where the flock is going
    public V3     before;                           // where it was one step ago
    public bool   careful = true;                   // its feathers mind each other. That is most of the work , and nobody sees it from far away
    double Low( V3 at ) { return slopeX * ( at.x - p.x ) + slopeZ * ( at.z - p.z ); }

    Spring Quick( double w , double z ) { Spring s = new Spring( w , z ); quickened.Add( s ); return s; }

    public CrystalBird( CrystalBirdSO kind , CrystalFlock flock , V3 at , double yaw0 , bool isDown , int seed )
    {
        q = kind; S = flock; rnd = new Chance( seed );
        fl = new[] { Quick( 8.6 , .42 ) , Quick( 7.5 , .46 ) }; ex = new[] { Quick( 15 , .5 ) , Quick( 16 , .5 ) }; ld = new[] { Quick( 17 , .32 ) , Quick( 18 , .32 ) };
        tw = Quick( 10 , .38 ); ty = Quick( 9 , .34 ); te = Quick( 11 , .36 ); tf = Quick( 10 , .5 ); hy = Quick( 20 , .72 ); hp = Quick( 19 , .7 );
        sq = Quick( 12 , .28 ); op = Quick( 9 , .5 ); al = Quick( 8 , .55 ); cr = Quick( 11 , .6 );
        oy = new Spring( 15 , .42 ); opp = new Spring( 13 , .45 ); oz = new Spring( 14 , .36 ); ta = new Spring( 13 , .72 ); no = new Spring( 9 , .55 ); th2 = new Spring( 17 , .5 );

        luck = ph = rnd.Next(); clock = luck * 20; amp = .9;
        p = at; yaw = head = sitYaw = hy.x = yaw0; down = isDown;
        Read();
        for ( int i = 0; i < 2; i++ ) { fl[i].x = down ? 1 : 0; ex[i].x = 1; }
        AtRest( down );
        if ( down ) p.y = lift;
        mind = new CrystalMind( this ); before = p;
        s0 = down ? 0 : T.speed;
        v = Fwd( head ) * s0;
        for ( int i = 0; i < 2; i++ ) feet[i] = new Foot { t = 1 };
    }

    // no two of them alike
    public void Differ( Chance c )
    {
        for ( int i = 0; i < 9; i++ ) vary[i] = .88 + .24 * c.Next();
        T = new Traits( q , vary );
        s0 = down ? 0 : T.speed; v = down ? V3.zero : Fwd( head ) * s0;
    }

    // you can change the asset while it flies
    void Read()
    {
        kind = CrystalKind.Of( q ); seen = q.changed;
        T = new Traits( q , vary );
        lift = q.ground.height;
        foreach ( Spring s in quickened ) s.w = s.w0 * q.flight.quick;
        Shape();
    }

    public V3 Eye()   { return Add( p , Fwd( head ) , .8 ) + V3.up * ( .15 + .35 * al.x ); }
    public V3 Right() { return new V3( Cos( head * RAD ) , 0 , -Sin( head * RAD ) ); }

    double Noise( double i ) { double t = clock * .9 + luck * 50; return .55 * Sin( t * .83 + i * 2.1 ) + .35 * Sin( t * 1.71 + i * 5.3 ) + .22 * Sin( t * 3.37 + i * 1.3 ); }

    // the land under it is another one now
    public void Elsewhere() { tree = null; floor = air = top = 0; }

    // The bird manager stopped it. If you come closer the small stones still have to grow on it , and hang quietly
    public bool paused;
    public void HoldStill()
    {
        before = p; floorWas = floor;
        if ( kind.figure == null && level > 1 && ( hang == null || hang.level != level ) ) for ( int i = 0; i < 60; i++ ) Swing();
    }

    // one sixtieth of a second
    public void Tick()
    {
        if ( seen != q.changed ) Read();
        before = p;
        bool fresh = Again(); if ( fresh ) tree = null;
        floorWas = floor;
        if ( !Perched || Busy ) { pk.x = 0; tree = null; raised = 0; Moment(); return; }
        GoesToIt( fresh );
        S.hush++; Moment(); S.hush--;               // no rings on the ground: it isn't on the ground
        HasIt();
    }
    void Moment()
    {
        Asked();
        clock += H;
        mind.Drives( S ); mind.Attend( S );
        V3 was = v;
        Waits();
        if ( !OnItsWay && !Busy ) Errands();
        if ( Busy ) Errand_(); else if ( OnItsWay ) GoesDown(); else if ( down ) OnTheGround(); else InTheAir();
        ac = Mix( ac , ( v - was ) * ( 1 / H ) , Ease( 26 ) );
        HoldUp();
        StonesStep();
    }

    // ── how the whole of it is held , this moment
    M3 R = M3.one; V3 o;                            // its three directions , and its middle as it is drawn
    readonly double[] tip = new double[3];          // turned , tipped and rolled on top of that
    double over , flip;                             // right round: about its length , head over heels
    double shk , sway , swv;
    V3 At3( double x , double y , double z ) { return o + R * new V3( x , y , z ); }
    V3 On( V3 u ) { return o + R * u; }

    void HoldUp()
    {
        double gy , gp; mind.Look( out gy , out gp );
        double lim = down ? ( mind.look == Gaze.Self ? 150 : 104 ) : 58 , y = head + Cl( Wrap( gy - head ) , -lim , lim );
        double hx = y + Wrap( hy.x - y );
        hy.x = hx; hy.To( y ); hp.To( Cl( gp , -78 , 60 ) );
        double hm = 560 * T.quick * T.nerves;
        if ( Abs( hy.x - hx ) > hm * H ) { hy.x = hx + Sign( hy.x - hx ) * hm * H; hy.v = Cl( hy.v , -hm , hm ); }
        yaw = head + ( down ? 0 : Cl( -sl * 2 , -10 , 10 ) ); pitch = th + rises; roll = phi + shk * 7;
        yaw += tip[0]; pitch += tip[1] + flip; roll += tip[2] + over;
        R = Rot( yaw , pitch , roll );
        o = Add( p , Right() , down ? phi * .006 : 0 );
        if ( fig == null ) { FeetInTheAir(); o = Add( o , Right() , sway ); }
        HoldOn();
    }
}
}
