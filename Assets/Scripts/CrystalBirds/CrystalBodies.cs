using System.Collections.Generic;
using System.Threading.Tasks;
using LivingBirds;
using UnityEngine;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// Crystal bodies for the winged things. Their minds stay their own , with the cave , the nests , the hive and the waves they know: a bat still falls out of its hanging and flips to land , a bee still dances.
// Only what you see is one of the crystal birds. Which one: Crystal , on the WingedHome. Empty: the list down here.
public class CrystalBodies
{
    static readonly string[] NAMES = { "Umbrella bat" , "Scissor swallow" , "Flying fish" , "Manta" , "Amber bee" };
    static readonly CrystalBirdSO[] found = new CrystalBirdSO[5];
    public static CrystalBirdSO For( WingedHome h )
    {
        if ( h.crystal != null ) return h.crystal; int k = (int)h.Kind;
        return found[k] != null ? found[k] : found[k] = Resources.Load<CrystalBirdSO>( "DesignConfigs/GemBirds/" + NAMES[k] );
    }

    class One { public CrystalBird b; public CrystalBirdSO q; public Winged w; public Pose1 was , now; public float size , shown = 1f , far , look; public int frame; public bool fresh = true; }
    struct Pose1 { public Vector3 pos , fwd , up; public float phase , beat , foldL , foldR; }
    // they are drawn with y a thousand up , where there is no ground to feel for
    const double HIGH = 1000;

    readonly Dictionary<Winged , One> all = new Dictionary<Winged , One>();
    readonly List<One> today = new List<One>();
    readonly List<Winged> gone = new List<Winged>();
    readonly CrystalFlock nowhere = new CrystalFlock( 1 );
    readonly CrystalBirdDraw draw = new CrystalBirdDraw();
    double late; int steps , frame;
    public int count;

    public void Begin( float dt )
    {
        frame++; today.Clear(); late += dt; steps = Mathf.Min( 6 , (int)( late / H ) ); late = Min( late - steps * H , H );
    }

    // false: there is no crystal bird for it , so somebody else has to draw it
    public bool Add( WingedHome h , Winged w , float look , Vector3 eye )
    {
        CrystalBirdSO q = For( h ); if ( q == null ) return false;
        float far = ( w.pos - eye ).magnitude; if ( w.span * w.size / Mathf.Max( .3f , far ) < .0022f ) return true;
        One o; if ( !all.TryGetValue( w , out o ) || o.q != q ) all[w] = o = new One { w = w , q = q , b = CrystalBird.Lent( q , nowhere , 1 + all.Count * 7 ) };
        if ( o.frame != frame - 1 ) o.fresh = true;
        o.frame = frame; o.far = far; o.look = look; o.size = w.span * w.size / (float)( 2 * Max( .4 , q.halfWide ) ); today.Add( o ); return true;
    }

    static V3 V( Vector3 a ) { return new V3( a ); }
    void Step( One o )
    {
        Winged w = o.w; o.was = o.now; o.now = new Pose1 { pos = w.pos , fwd = w.fwd , up = w.up , phase = w.phase , beat = w.beat , foldL = w.foldL , foldR = w.foldR };
        int n = steps; if ( o.fresh ) { o.fresh = false; o.was = o.now; n = System.Math.Max( n , 40 ); }
        if ( Mathf.Abs( o.now.phase - o.was.phase ) > 1.5f ) o.was.phase = o.now.phase;
        Bat bat = w as Bat; bool still = w.foldL > .8f && w.foldR > .8f; double s = 1.0 / o.size;
        for ( int i = 1; i <= n; i++ ) {
            float t = (float)i / n; V3 z = Nrm( Mix( V( o.was.fwd ) , V( o.now.fwd ) , t ) ) , y = Square( Mix( V( o.was.up ) , V( o.now.up ) , t ) , z );
            CrystalBird.Pose a = new CrystalBird.Pose { turned = new M3( Cross( y , z ) , y , z ) , at = Mix( V( o.was.pos ) , V( o.now.pos ) , t ) * s , look = o.look };
            a.at.y += HIGH; a.phase = Mathf.Lerp( o.was.phase , o.now.phase , t ) - .25; a.beat = o.now.beat; a.shutL = Mathf.Lerp( o.was.foldL , o.now.foldL , t ); a.shutR = Mathf.Lerp( o.was.foldR , o.now.foldR , t );
            if ( bat != null ) { a.hangs = Sm( .45 , .9 , -z.y ) * Sm( .35 , .9 , Min( a.shutL , a.shutR ) ); a.feet = .20 * w.span * s; if ( w.limbs && w.footHoldL + w.footHoldR > .5f ) a.feet = -( w.footL.z * w.footHoldL + w.footR.z * w.footHoldR ) / ( w.footHoldL + w.footHoldR ) * w.span * s; a.rests = a.hangs; }
            else { a.rests = still && w.beat < .1f ? 1 : 0; a.feet = w is Bee ? .10 * w.span * w.size * s : 0; }
            o.b.Follows( a );
        }
        float d = o.far / Mathf.Max( .05f , w.span * w.size ) , to = d < 4f ? 4f : d < 8f ? 3f : d < 18f ? 2f : 1f; o.shown = Mathf.MoveTowards( o.shown , to , n * (float)H * 1.6f );
    }

    public void Draw( int layer )
    {
        count = today.Count;
        if ( today.Count > 0 && draw.Ready() ) {
            if ( today.Count < 6 ) foreach ( One o in today ) Step( o ); else Parallel.ForEach( today , Step );
            draw.Begin();
            // exactly where it is this very moment , though its crystals are up to a sixtieth behind
            foreach ( One o in today ) { V3 p = o.b.p; Vector3 at = o.w.pos - new Vector3( (float)( p.x * o.size ) , 0f , (float)( p.z * o.size ) ); o.b.floor = o.b.floorWas = o.w.pos.y - p.y * o.size; draw.Bird( o.b , at , o.size , 0 , o.shown , o.far < 40f ); }
            draw.Draw( layer );
        }
        if ( frame % 300 == 0 ) { gone.Clear(); foreach ( var x in all ) if ( x.Value.frame < frame - 300 ) gone.Add( x.Key ); foreach ( Winged w in gone ) all.Remove( w ); }
    }
    public void Dispose() { draw.Dispose(); }
}
}
