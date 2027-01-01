using System.Collections.Generic;
using UnityEngine;
using WrenUtils;

namespace CrystalBirds
{
// The crystal birds closest to you can be targeted ( WrenTargetingSystem ). There are hundreds of them and none is a GameObject , so while you aim the closest ones on
// your screen each get a small empty one that flies along with it , with a Targetable on it. The one you pick keeps its own until you let it go , or eat it.
//
// Nobody has to put this anywhere: it is there as soon as there are crystal birds.
[DefaultExecutionOrder( -50 )]          // before the targeting looks
public class CrystalTargets : MonoBehaviour
{
    public static int   howMany = 10;       // at once
    public static float reach = 140f;       // further than this they can't be , in meters. Big ones a bit further
    public static float nearest = 3f;       // closer than this you have it anyway

    public struct Seen
    {
        public CrystalSky sky; public object one;                                               // of the ones in the air
        public CrystalBirdGarden garden; public CrystalBirdGarden.Home home; public CrystalBird bird;       // or of a garden
        public CrystalBirdSO kind; public Vector3 at; public float far , wide;
        public object Who { get { return sky != null ? one : bird; } }
        // where it is now. No: it isn't anywhere any more
        public bool Still( out Vector3 at )
        {
            if ( sky != null ) return sky.isActiveAndEnabled & sky.Still( one , out at );
            at = Vector3.zero; if ( garden == null || !garden.isActiveAndEnabled || !home.awake || bird.gone || !home.flock.birds.Contains( bird ) ) return false; at = garden.Where( home , bird ); return true;
        }
    }
    class Flag { public Seen s; public Targetable mark; public float freed; public bool On { get { return mark.gameObject.activeSelf; } } }

    static CrystalTargets me; readonly List<Flag> flags = new List<Flag>(); readonly List<Seen> seen = new List<Seen>(); readonly List<Vector2> taken = new List<Vector2>(); float pickAgain; bool was;
    static readonly Dictionary<CrystalBirdSO , Color> colors = new Dictionary<CrystalBirdSO , Color>();

    public static void Wake()
    {
        if ( me != null || !Application.isPlaying ) return;
        var o = new GameObject( "Crystal birds to target" ); o.hideFlags = HideFlags.DontSave; me = o.AddComponent<CrystalTargets>(); colors.Clear();
    }

    void LateUpdate()
    {
        WrenTargetingSystem t = God.instance != null && God.wren != null && God.wren.experiments != null && God.wrenCanDo != null && God.wrenCanDo.targeting ? God.wren.experiments.targeting : null;
        Transform have = t != null ? t.Current : null;
        foreach ( Flag f in flags ) { if ( !f.On ) continue; Vector3 at; if ( t != null && ( t.aiming || have == f.mark.transform ) && f.s.Still( out at ) ) f.mark.transform.position = at; else Off( f ); }
        bool aims = t != null && t.aiming; if ( aims && ( !was || Time.unscaledTime > pickAgain ) ) { pickAgain = Time.unscaledTime + .2f; Picks( God.wren.transform.position , have , t ); } was = aims;
    }
    static void Off( Flag f ) { f.mark.gameObject.SetActive( false ); f.freed = Time.unscaledTime; }

    void Picks( Vector3 you , Transform have , WrenTargetingSystem t )
    {
        Camera cam = God.instance != null && God.camera != null ? God.camera : Camera.main; if ( cam == null ) return; seen.Clear();
        foreach ( CrystalSky s in CrystalSky.flying ) if ( s != null ) s.Near( you , reach , seen );
        foreach ( CrystalBirdGarden g in CrystalBirdGarden.living ) if ( g != null ) foreach ( CrystalBirdGarden.Home h in g.homes ) {
            if ( !h.awake || ( h.Now( g.size ) - you ).sqrMagnitude > ( reach + 120f ) * ( reach + 120f ) ) continue;
            foreach ( CrystalBird b in h.flock.birds ) { if ( b.gone || b.grown < 1 ) continue; Vector3 p = g.Where( h , b ); float d = ( p - you ).magnitude; if ( d < reach ) seen.Add( new Seen { garden = g , home = h , bird = b , at = p , far = d , wide = (float)h.kind.halfWide * 2f * g.Size( h ) , kind = h.kind } ); }
        }
        // the ones that have a mark already count as a little closer , so they don't swap all the time
        // ( and the ones you're holding the pointer on come first , they mustn't lose theirs halfway )
        for ( int i = 0; i < seen.Count; i++ ) { Seen s = seen[i]; Flag f = Of( s.Who ); if ( f != null ) { s.far *= t.Holding( f.mark.transform ) ? 0f : .8f; seen[i] = s; } }
        seen.Sort( ( a , b ) => a.far.CompareTo( b.far ) );

        // only in the targeting circle ( and a little round it , they move ) : nothing else can be picked. From the closest on. Not two so close together on the screen that you couldn't tell which one you point at
        taken.Clear(); var keep = new HashSet<Flag>(); foreach ( Flag f in flags ) if ( f.On && have == f.mark.transform ) { keep.Add( f ); Vector3 v = cam.WorldToViewportPoint( f.mark.transform.position ); taken.Add( new Vector2( v.x * cam.aspect , v.y ) ); }
        foreach ( Seen s in seen ) {
            if ( keep.Count >= howMany ) break; Vector3 v = cam.WorldToViewportPoint( s.at ); if ( v.z <= 0f || v.x < .03f || v.x > .97f || v.y < .03f || v.y > .97f ) continue;
            Vector2 on = new Vector2( v.x * cam.aspect , v.y ); if ( ( on - new Vector2( .5f * cam.aspect , .5f ) ).magnitude > t.aim.circleRadius * 1.35f ) continue;
            if ( taken.Exists( o => ( o - on ).sqrMagnitude < .05f * .05f ) ) continue;
            Flag f = Of( s.Who ) ?? New(); f.s = s; f.mark.transform.position = s.at; f.mark.nearest = nearest; f.mark.isBird = true; f.mark.color = Colored( s.kind ); f.mark.gameObject.SetActive( true ); keep.Add( f ); taken.Add( on );
        }
        foreach ( Flag f in flags ) if ( f.On && !keep.Contains( f ) ) Off( f );
    }
    Flag Of( object who ) { foreach ( Flag f in flags ) if ( f.On && ReferenceEquals( f.s.Who , who ) ) return f; return null; }
    Flag New()
    {
        // one that nobody used for a moment , so its old mark is gone from the screen
        foreach ( Flag f in flags ) if ( !f.On && Time.unscaledTime - f.freed > .6f ) return f;
        var o = new GameObject( "a bird" ); o.SetActive( false ); o.transform.SetParent( transform , false ); var n = new Flag { mark = o.AddComponent<Targetable>() }; flags.Add( n ); return n;
    }
    // light enough to read against the sky
    static Color Colored( CrystalBirdSO q ) { Color c; if ( colors.TryGetValue( q , out c ) ) return c; float h , s , v; Color.RGBToHSV( CrystalTail.Of( q )[0] , out h , out s , out v ); return colors[q] = Color.HSVToRGB( h , Mathf.Min( s , .6f ) , 1f ); }
}
}
