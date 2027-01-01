using System;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;

namespace LivingBirds
{
// Every bird in the game , in one place , whoever moves and draws it: living birds , painted flocks , flocks on curves ,
// bats and bees , the older PreyManager birds. Nothing had to move: each of those is an IBirdHost ( BirdHosts.cs ).
//
//   Areas that switch on      BirdManager.Activate( "Oasis" );       from then on its birds are there. It's saved
//                             BirdManager.Deactivate( "Oasis" );   BirdManager.IsActive( "Oasis" )
//                             on a UnityEvent: drag this object in and pick ActivateArea
//   Looking at them           Bird Island > Birds > Bird manager     ( or ShowOnly , detail and BirdWatch , below )
//
// The areas are on this component , so an island that has some needs one. Everything else works without it.
[DefaultExecutionOrder( -300 )]     // before anything in an area that's off can wake up
public class BirdManager : MonoBehaviour , IPersistentState
{
    [Tooltip( "Painted areas you can switch on from the game. Easier in Bird Island > Birds > Bird manager." )]
    public List<BirdArea> areas = new List<BirdArea>();

    static readonly List<BirdManager> all = new List<BirdManager>();

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    static void Forget() { all.Clear(); hosts = null; only.Clear(); muted.Clear(); onlyBirds.Clear(); mutedBirds.Clear(); wasFiltering = false; detail = -1; }

    // The one in the open island.
    public static BirdManager Here => all.Count > 0 ? all[0] : Application.isPlaying ? null : FindObjectOfType<BirdManager>();

    // ── Areas ────────────────────────────────────────────────────────────────────────────────────

    // The birds of this area can be here from now on. False if no open island has an area called that.
    public static bool Activate( string area )   => Switch( area , true );
    public static bool Deactivate( string area ) => Switch( area , false );
    public static bool IsActive( string area )   { foreach ( BirdManager m in all ) foreach ( BirdArea a in m.areas ) if ( a.Is( area ) ) return a.on; return false; }

    // The same , for a UnityEvent.
    public void ActivateArea( string area )   => Switch( area , true );
    public void DeactivateArea( string area ) => Switch( area , false );

    static bool Switch( string area , bool on )
    {
        bool any = false;
        foreach ( BirdManager m in all ) foreach ( BirdArea a in m.areas ) if ( a.Is( area ) ) { any = true; m.Set( a , on , true ); }
        if ( !any ) {
            var names = new List<string>();
            foreach ( BirdManager m in all ) foreach ( BirdArea a in m.areas ) names.Add( a.name );
            Debug.LogWarning( "[Birds] nothing here is called \"" + area + "\". " + ( names.Count > 0 ? "There is: " + string.Join( " , " , names ) : "No open scene has a bird manager with areas." ) );
        }
        return any;
    }

    // Can the birds painted with this be here? Yes , unless it's the paint of an area that's off.
    public static bool Allows( PaintedOn paint , UnityEngine.SceneManagement.Scene of )
    {
        if ( !BirdArea.IsArea( paint ) ) return Biomes.PaintedBiomes.Allows( paint , of );
        BirdManager here = all.Find( m => m.gameObject.scene == of ) ?? ( all.Count > 0 ? all[0] : null );
        BirdArea a = here != null ? here.areas.Find( q => q.paint == paint ) : null;
        return a == null || a.on;
    }

    public void Set( BirdArea a , bool on , bool save )
    {
        if ( save ) {
            a.byTask = false;
            if ( a.remember ) { PlayerPrefs.SetInt( Key( a ) , on ? 1 : 0 ); PlayerPrefs.Save(); }
        }
        if ( a.on == on ) return;
        a.on = on;
        Things( a , on );
        if ( on ) a.onActivated.Invoke();
    }

    static void Things( BirdArea a , bool on )
    {
        foreach ( GameObject g in a.alsoThese ) {
            if ( g == null || g.activeSelf == on ) continue;
            if ( !on ) foreach ( BirdRespawn r in g.GetComponentsInChildren<BirdRespawn>() ) r.TakeAll();       // its birds live elsewhere in the scene
            g.SetActive( on );
        }
    }

    string Key( BirdArea a ) => "BirdArea_" + gameObject.scene.name + "_" + a.name.Trim();

    // -1 nothing saved , 0 off , 1 on
    public int  Saved( BirdArea a )  => PlayerPrefs.GetInt( Key( a ) , -1 );
    public void ForgetSaved( BirdArea a ) { PlayerPrefs.DeleteKey( Key( a ) ); PlayerPrefs.Save(); }

    float since;

    private void OnEnable()
    {
        all.Add( this );
        since = Time.unscaledTime;
        foreach ( BirdArea a in areas ) {
            int saved = a.remember ? Saved( a ) : -1;
            a.byTask = false;
            a.on = saved >= 0 ? saved == 1 : a.starts == BirdArea.Starts.On;
            Things( a , a.on );
        }
        Loop.Wake();
    }

    private void OnDisable() { all.Remove( this ); }

    private void Update()
    {
        // the level's own main task ( MainTask.cs ). Given a moment , because the last level's can still be in there
        if ( Time.unscaledTime - since < 1.5f || !MainTask.OnALevel ) return;
        foreach ( BirdArea a in areas ) {
            if ( a.starts != BirdArea.Starts.OffUntilTheMainTaskIsDone || MainTask.Done == a.on ) continue;
            if ( MainTask.Done ? Saved( a ) != 0 || !a.remember : a.byTask ) { Set( a , MainTask.Done , false ); a.byTask = MainTask.Done; }
        }
    }

    // Bird Island > Scene State , and the state presets
    public void ResetSavedState()    { foreach ( BirdArea a in areas ) { ForgetSaved( a ); if ( Application.isPlaying ) { a.byTask = false; Set( a , a.starts == BirdArea.Starts.On , false ); } } }
    public void CompleteSavedState() { foreach ( BirdArea a in areas ) SaveAs( a , true ); }
    public void RandomizeSavedState( System.Random random ) { foreach ( BirdArea a in areas ) SaveAs( a , random.NextDouble() < .5 ); }

    void SaveAs( BirdArea a , bool on )
    {
        if ( Application.isPlaying ) { Set( a , on , true ); return; }
        if ( !a.remember ) return;
        PlayerPrefs.SetInt( Key( a ) , on ? 1 : 0 );
        PlayerPrefs.Save();
    }

    // ── Everybody ────────────────────────────────────────────────────────────────────────────────
    static List<IBirdHost> hosts;
    public static IReadOnlyList<IBirdHost> Hosts => hosts ??= new List<IBirdHost> { new LivingHost() , new CrowdHost() , new WingedHost() , new PreyHost() , new CrystalBirds.CrystalHost() , new CrystalBirds.CrystalSkyHost() };

    // A new sort of bird with its own code: hand its host in once , and the manager and its window know it.
    public static void Join( IBirdHost h )  { _ = Hosts; if ( !hosts.Contains( h ) ) hosts.Add( h ); }
    public static void Leave( IBirdHost h ) { hosts?.Remove( h ); }

    public static void Groups( List<BirdGroup> into )
    {
        into.Clear();
        foreach ( IBirdHost h in Hosts ) h.Groups( into );
    }

    // ── Who shows ────────────────────────────────────────────────────────────────────────────────
    static readonly HashSet<string> only = new HashSet<string>();
    static bool wasFiltering;

    // Only these kinds are drawn. The others carry on with their lives , you just don't see them. Nothing = everybody.
    public static void ShowOnly( IEnumerable<string> kinds )
    {
        only.Clear();
        if ( kinds != null ) foreach ( string k in kinds ) only.Add( k );
        if ( Application.isPlaying ) Loop.Wake();
    }

    // The other way round: everybody but these. And the same two for single birds ( the thing in BirdPick.bird ).
    static readonly HashSet<string> muted = new HashSet<string>();
    static readonly HashSet<object> mutedBirds = new HashSet<object>() , onlyBirds = new HashSet<object>();
    public static void Hide( IEnumerable<string> kinds )
    {
        muted.Clear();
        if ( kinds != null ) foreach ( string k in kinds ) muted.Add( k );
        if ( Application.isPlaying ) Loop.Wake();
    }
    public static bool IsMuted( object bird ) => mutedBirds.Contains( bird );
    public static bool IsSolo( object bird )  => onlyBirds.Contains( bird );
    public static void Mute( object bird , bool on ) { if ( on ) mutedBirds.Add( bird ); else mutedBirds.Remove( bird ); if ( Application.isPlaying ) Loop.Wake(); }
    public static void Solo( object bird , bool on ) { if ( on ) onlyBirds.Add( bird );  else onlyBirds.Remove( bird );  if ( Application.isPlaying ) Loop.Wake(); }
    public static void ShowEveryBird() { mutedBirds.Clear(); onlyBirds.Clear(); }
    public static bool AnyBirds => mutedBirds.Count + onlyBirds.Count > 0;

    public static bool Filtering => only.Count > 0 || muted.Count > 0 || AnyBirds;
    public static bool Shows( string kind ) => !muted.Contains( kind ) && ( only.Count == 0 || only.Contains( kind ) );
    // one bird on its own is seen even when its kind isn't in the list
    public static bool Shows( string kind , object bird ) => onlyBirds.Count > 0 ? bird != null && onlyBirds.Contains( bird ) : Shows( kind ) && ( bird == null || !mutedBirds.Contains( bird ) );

    // ── Who holds still ──────────────────────────────────────────────────────────────────────────
    // Everybody , a kind or one bird , stopped in the middle of whatever it was doing so you can look at it. The rest go on.
    static readonly HashSet<string> pausedKinds = new HashSet<string>();
    static readonly HashSet<object> pausedBirds = new HashSet<object>();
    public static bool pauseAll;
    public static void PauseKinds( IEnumerable<string> kinds ) { pausedKinds.Clear(); if ( kinds != null ) foreach ( string k in kinds ) pausedKinds.Add( k ); }
    public static void Pause( object bird , bool on ) { if ( on ) pausedBirds.Add( bird ); else pausedBirds.Remove( bird ); }
    public static bool IsPaused( object bird ) => pausedBirds.Contains( bird );
    public static void GoOn() { pauseAll = false; pausedKinds.Clear(); pausedBirds.Clear(); }

    public static bool Pausing => pauseAll || pausedKinds.Count + pausedBirds.Count > 0;
    // no bird: is the whole kind paused
    public static bool Paused( string kind , object bird ) => pauseAll || pausedKinds.Contains( kind ) || ( bird != null && pausedBirds.Contains( bird ) );

    // ── How finely ───────────────────────────────────────────────────────────────────────────────

    // How big on screen ( wingspan over screen height ) a bird is before it gets the next finer shape. Four steps.
    public static readonly float[] LEVELS = { .22f , .045f , .021f };
    static readonly float[] middle = { .3f , .1f , .03f , .01f };       // well inside each step
    static readonly int[]   most   = { 1500 , 12000 , 60000 , int.MaxValue };

    // -1 = by how big they are on screen , as in the game. 0 = everybody in the finest .. 3 = everybody in the simplest.
    public static int detail = -1;
    static int spentAt , spent;

    public static int LevelOf( float seen ) => seen > LEVELS[0] ? 0 : seen > LEVELS[1] ? 1 : seen > LEVELS[2] ? 2 : 3;

    // Everything that picks a shape by how big a bird looks asks this first. A whole island in the finest shape would stop the
    // graphics card , so past so many birds it's by size again.
    public static float Seen( float seen , int birds = 1 )
    {
        if ( detail < 0 ) return seen;
        if ( spentAt != Time.frameCount ) { spentAt = Time.frameCount; spent = 0; }
        if ( spent + birds > most[Mathf.Min( detail , 3 )] ) return seen;
        spent += birds;
        return middle[Mathf.Min( detail , 3 )];
    }

    // ── You ──────────────────────────────────────────────────────────────────────────────────────
    static Birdscape scape;

    // The local wren , or what's standing in for it in a test scene.
    public static bool You( out Vector3 at )
    {
        at = Vector3.zero;
        Wren wren = God.instance != null ? God.wren : null;
        if ( wren != null ) { at = wren.transform.position; return true; }
        if ( scape == null ) scape = FindObjectOfType<Birdscape>();
        if ( scape == null || scape.standIn == null ) return false;
        at = scape.standIn.position;
        return true;
    }

    // Tells the ones that can't ask who shows. Only there while there's something to tell.
    [DefaultExecutionOrder( -290 )]
    class Loop : MonoBehaviour
    {
        static Loop it;
        internal static void Wake()
        {
            if ( it != null || !Application.isPlaying ) return;
            it = new GameObject( "Bird manager loop" ) { hideFlags = HideFlags.HideInHierarchy }.AddComponent<Loop>();
            DontDestroyOnLoad( it.gameObject );
        }
        private void LateUpdate()
        {
            if ( !Filtering && !wasFiltering ) return;
            foreach ( IBirdHost h in Hosts ) h.Filter();
            wasFiltering = Filtering;
        }
    }
}
}
