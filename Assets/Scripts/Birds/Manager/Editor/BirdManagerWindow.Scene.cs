using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CrystalBirds;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LivingBirds
{
using CrystalShape = CrystalBirds.CrystalShape;     // ( there's another one )

// Bird Island > Birds > Birds in the scene   ( a tab of the bird manager )
//
// Every kind , and under each its birds. Works while you play , and for the crystal birds while you edit too.
//   Click a kind or a bird    it's ringed in the Scene view
//   Click it in the Scene view  the same ( BirdManagerWindow.Click.cs )
//   Double click              the Scene view goes there , and stays with it if it's one bird. You can still turn and zoom
//   M , S                     mute , solo. For kinds and for single birds
//   P                         pause , to have a good look. For kinds , for single birds , and for everybody at the top
//   Shape                     what a crystal kind is cut like
// Under the list: what the bird you clicked is doing , with its forces drawn on it in the Scene view.
public partial class BirdManagerWindow
{
    [MenuItem( "Bird Island/Birds/Birds in the scene ( mute , solo , pause , follow )" , false , -19 )]
    public static void OpenScene() { Open(); GetWindow<BirdManagerWindow>( "Bird manager" ).tab = SCENE; }

    const int SCENE = 2 , ROWS = 200 , RINGS = 400;

    // one bird of the list , and what it was up to when we last looked
    class One { public BirdPick pick; public string name , doing; }
    class Sort
    {
        public string name;
        public int    count;
        public CrystalBirdSO so;
        public readonly List<BirdGroup> groups = new List<BirdGroup>();
        public readonly List<One>       ones   = new List<One>();
    }

    [SerializeField] List<string> pauses = new List<string>();
    [SerializeField] bool    allPaused;
    [SerializeField] List<string> mutes = new List<string>() , unfolded = new List<string>();
    [SerializeField] string  lit = "";
    [SerializeField] bool    arrows = true , everything;
    [SerializeField] Vector2 sceneAt , factsAt;

    readonly List<Sort>      sorts = new List<Sort>();
    readonly List<BirdGroup> found = new List<BirdGroup>();
    readonly List<BirdPick>  picks = new List<BirdPick>();
    readonly List<CrystalBird.Reading> flying = new List<CrystalBird.Reading>() , feels = new List<CrystalBird.Reading>();
    BirdPick one;
    [NonSerialized] bool hasOne , following;       // ( or they'd still be true after a recompile , when the bird is gone )
    double   sceneAgain;

    // ── who's there ──────────────────────────────────────────────────────────────────────────────
    static Vector3 Eye() { SceneView v = SceneView.lastActiveSceneView; return v != null ? v.camera.transform.position : Here(); }

    static bool FliesWhileYouEdit( IBirdHost h ) => h is CrystalHost || h is CrystalSkyHost;

    void LookInScene()
    {
        if ( EditorApplication.timeSinceStartup < sceneAgain ) return;
        sceneAgain = EditorApplication.timeSinceStartup + .5;
        sorts.Clear(); found.Clear();
        // the others only have birds while you play
        foreach ( IBirdHost h in BirdManager.Hosts ) if ( Application.isPlaying || FliesWhileYouEdit( h ) ) h.Groups( found );
        foreach ( BirdGroup g in found ) {
            Sort s = sorts.Find( q => q.name == g.kind );
            if ( s == null ) sorts.Add( s = new Sort { name = g.kind } );
            s.count += g.count;
            s.groups.Add( g );
            if ( g.what is CrystalBirdGarden.Home home ) s.so = home.kind;
            if ( g.what is CrystalSky.Kin kin ) s.so = kin.q;
        }
        sorts.Sort( ( a , b ) => string.CompareOrdinal( a.name , b.name ) );

        Vector3 eye = Eye();
        foreach ( Sort s in sorts ) {
            s.groups.Sort( ( a , b ) => ( a.middle - eye ).sqrMagnitude.CompareTo( ( b.middle - eye ).sqrMagnitude ) );
            if ( !unfolded.Contains( s.name ) ) continue;
            foreach ( BirdGroup g in s.groups ) {
                if ( s.ones.Count >= ROWS ) break;
                picks.Clear();
                g.host.Birds( g.what , picks , ROWS - s.ones.Count );
                int n = 0;
                foreach ( BirdPick p in picks ) {
                    n++;
                    if ( p.host.Where( p , out BirdSpot at ) ) s.ones.Add( new One { pick = p , name = g.name + "  " + n , doing = First( at.doing ) } );
                }
            }
        }
    }

    static string First( string s ) => string.IsNullOrEmpty( s ) ? "" : s.Split( '\n' )[0];

    // ── the tab ──────────────────────────────────────────────────────────────────────────────────
    void InTheScene()
    {
        if ( Event.current.type == EventType.Layout ) LookInScene();

        using ( new EditorGUILayout.HorizontalScope() ) {
            GUILayout.Label( sorts.Sum( s => s.count ).ToString( "N0" ) + " birds , " + sorts.Count + " kinds" );
            GUILayout.FlexibleSpace();
            Color was = GUI.backgroundColor; if ( allPaused ) GUI.backgroundColor = PAUSED;
            bool all = GUILayout.Toggle( allPaused , new GUIContent( "Pause everybody" , "Every bird stops where it is. Single birds and kinds that are paused stay paused when you switch this off" ) , GUI.skin.button , GUILayout.Width( 115 ) );
            GUI.backgroundColor = was;
            if ( all != allPaused ) { allPaused = all; Changed(); }
            using ( new EditorGUI.DisabledScope( !BirdManager.Filtering ) ) if ( GUILayout.Button( "Show everybody" , GUILayout.Width( 110 ) ) ) { only.Clear(); mutes.Clear(); BirdManager.ShowEveryBird(); Changed(); }
        }
        if ( sorts.Any( s => s.so != null ) ) using ( new EditorGUILayout.HorizontalScope() ) {
            GUILayout.Label( new GUIContent( "Cut every crystal bird as" , "Low poly: as they were. Natural crystal: uneven , like they grew that way. Gemstone: cut by a jeweller , the same on every side.\nYou see it up close. Far ones stay simple." ) );
            foreach ( CrystalShape c in Enum.GetValues( typeof( CrystalShape ) ) ) if ( GUILayout.Button( ObjectNames.NicifyVariableName( c.ToString() ) , EditorStyles.miniButton ) ) Cut( AllCrystal() , c );
        }
        ClickToggle();
        if ( sorts.Count == 0 ) { EditorGUILayout.HelpBox( Application.isPlaying ? "No birds yet." : "No crystal birds are flying in the Scene view. The other sorts of bird are only here while you play." , MessageType.None ); return; }

        sceneAt = EditorGUILayout.BeginScrollView( sceneAt , GUILayout.ExpandHeight( true ) );
        foreach ( Sort s in sorts ) Kindred( s );
        EditorGUILayout.EndScrollView();

        if ( hasOne ) Facts();
        else EditorGUILayout.HelpBox( "Click a bird here or in the Scene view = ring it. Double click = go there , and follow it if it's one bird. M = mute , S = solo , P = pause." , MessageType.None );
    }

    static readonly Color MUTED = new Color( 1f , .55f , .45f ) , SOLO = new Color( 1f , .9f , .35f ) , PAUSED = new Color( .5f , .8f , 1f ) , LIT = new Color( .4f , .75f , 1f , .28f );

    static bool Small( bool on , string what , Color c , string tip )
    {
        Color was = GUI.backgroundColor;
        if ( on ) GUI.backgroundColor = c;
        bool now = GUILayout.Toggle( on , new GUIContent( what , tip ) , EditorStyles.miniButton , GUILayout.Width( 22 ) );
        GUI.backgroundColor = was;
        return now;
    }

    // a line you can click: 0 not , 1 once , 2 twice
    static int Clicked( string text , string right , bool isLit , bool faint , int indent )
    {
        Rect r = GUILayoutUtility.GetRect( 60 , 18 , GUILayout.ExpandWidth( true ) );
        if ( isLit ) EditorGUI.DrawRect( r , LIT );
        r.xMin += indent;
        using ( new EditorGUI.DisabledScope( faint ) ) {
            GUI.Label( r , new GUIContent( text , text ) );
            if ( right != "" ) GUI.Label( new Rect( r.x + r.width * .5f , r.y , r.width * .5f , r.height ) , right , EditorStyles.miniLabel );
        }
        Event e = Event.current;
        if ( e.type != EventType.MouseDown || e.button != 0 || !r.Contains( e.mousePosition ) ) return 0;
        e.Use();
        return e.clickCount > 1 ? 2 : 1;
    }

    void Kindred( Sort s )
    {
        bool open = unfolded.Contains( s.name );
        using ( new EditorGUILayout.HorizontalScope() ) {
            Rect f = GUILayoutUtility.GetRect( 14 , 18 , GUILayout.Width( 14 ) );
            if ( EditorGUI.Foldout( f , open , "" ) != open ) { if ( open ) unfolded.Remove( s.name ); else unfolded.Add( s.name ); sceneAgain = 0; }
            Toggled( mutes , s.name , "M" , MUTED , "Mute: don't show this kind" );
            Toggled( only , s.name , "S" , SOLO , "Solo: only show this kind ( and the others you solo )" );
            Toggled( pauses , s.name , "P" , PAUSED , "Pause: all of this kind stop where they are" );
            int c = Clicked( s.name , s.count.ToString( "N0" ) , lit == s.name && !hasOne , !BirdManager.Shows( s.name ) , 4 );
            if ( c > 0 ) { lit = lit == s.name && !hasOne && c == 1 ? "" : s.name; hasOne = following = false; SceneView.RepaintAll(); }
            if ( c == 2 && s.groups.Count > 0 ) { InScene( s.groups[0] ); }
            if ( s.so != null ) {
                var cut = (CrystalShape)EditorGUILayout.EnumPopup( s.so.shape , GUILayout.Width( 112 ) );
                if ( cut != s.so.shape ) Cut( new[] { s.so } , cut );
            } else GUILayout.Space( 115 );
        }
        if ( !open ) return;
        foreach ( One o in s.ones ) using ( new EditorGUILayout.HorizontalScope() ) {
            GUILayout.Space( 22 );
            // a far painted bird is only a number on the graphics card
            using ( new EditorGUI.DisabledScope( o.pick.bird == null ) ) {
                string tip = o.pick.bird == null ? "Too far away to be a bird of its own. Come closer , or mute its kind." : "";
                bool m = o.pick.bird != null && BirdManager.IsMuted( o.pick.bird ) , so = o.pick.bird != null && BirdManager.IsSolo( o.pick.bird );
                if ( Small( m , "M" , MUTED , tip ) != m )  { BirdManager.Mute( o.pick.bird , !m ); Changed(); }
                if ( Small( so , "S" , SOLO , tip ) != so ) { BirdManager.Solo( o.pick.bird , !so ); Changed(); }
                bool pa = o.pick.bird != null && BirdManager.IsPaused( o.pick.bird );
                if ( Small( pa , "P" , PAUSED , tip ) != pa ) { BirdManager.Pause( o.pick.bird , !pa ); Changed(); }
            }
            int c = Clicked( o.name , o.doing , hasOne && one.Same( o.pick ) , !BirdManager.Shows( s.name , o.pick.bird ) , 4 );
            if ( c > 0 ) { one = o.pick; hasOne = true; lit = s.name; if ( following ) following = false; SceneView.RepaintAll(); }
            if ( c == 2 ) Follow();
        }
        if ( s.count > s.ones.Count && s.ones.Count >= ROWS ) GUILayout.Label( "        and " + ( s.count - s.ones.Count ).ToString( "N0" ) + " more. These are the nearest." , EditorStyles.miniLabel );
    }

    void Toggled( List<string> list , string name , string what , Color c , string tip )
    {
        bool on = list.Contains( name );
        if ( Small( on , what , c , tip ) == on ) return;
        if ( on ) list.Remove( name ); else list.Add( name );
        Changed();
    }

    void Changed() { Push(); SceneView.RepaintAll(); Repaint(); }

    static IEnumerable<CrystalBirdSO> AllCrystal() => AssetDatabase.FindAssets( "t:CrystalBirdSO" ).Select( g => AssetDatabase.LoadAssetAtPath<CrystalBirdSO>( AssetDatabase.GUIDToAssetPath( g ) ) ).Where( b => b != null );

    static void Cut( IEnumerable<CrystalBirdSO> who , CrystalShape c )
    {
        CrystalBirdSO[] all = who.ToArray();
        Undo.RecordObjects( all , "Shape of birds" );
        foreach ( CrystalBirdSO b in all ) { b.shape = c; EditorUtility.SetDirty( b ); }
        SceneView.RepaintAll();
    }

    // ── the one you clicked ──────────────────────────────────────────────────────────────────────
    void Follow()
    {
        SceneView v = SceneView.lastActiveSceneView;
        if ( v == null || !one.host.Where( one , out BirdSpot s ) ) return;
        following = true;
        v.LookAt( s.pos , v.rotation , Mathf.Max( .5f , s.size * 2.5f ) , v.orthographic , true );
    }

    // every frame , so it's as smooth as the bird
    void KeepUp()
    {
        if ( !following || !hasOne ) return;
        SceneView v = SceneView.lastActiveSceneView;
        if ( v == null || !one.host.Where( one , out BirdSpot s ) ) { following = false; return; }
        v.pivot = s.pos;
        v.Repaint();
    }

    void Facts()
    {
        if ( !one.host.Where( one , out BirdSpot s ) ) { EditorGUILayout.HelpBox( "That one isn't there any more." , MessageType.None ); if ( Event.current.type == EventType.Repaint ) { hasOne = following = false; } return; }
        EditorGUI.DrawRect( GUILayoutUtility.GetRect( 10 , 1 , GUILayout.ExpandWidth( true ) ) , new Color( 0f , 0f , 0f , .4f ) );
        using ( new EditorGUILayout.HorizontalScope() ) {
            GUILayout.Label( s.kind , EditorStyles.boldLabel );
            GUILayout.FlexibleSpace();
            if ( one.bird != null ) {
                bool pa = BirdManager.IsPaused( one.bird );
                if ( GUILayout.Toggle( pa , "Pause" , GUI.skin.button , GUILayout.Width( 60 ) ) != pa ) { BirdManager.Pause( one.bird , !pa ); Changed(); }
            }
            if ( GUILayout.Button( following ? "Stop following" : "Follow" , GUILayout.Width( 100 ) ) ) { if ( following ) following = false; else Follow(); }
            if ( Application.isPlaying && GUILayout.Button( new GUIContent( "In the game" , "Follow it with the game's own camera. Give it back in the Birds tab." ) , GUILayout.Width( 90 ) ) ) BirdWatch.Follow( one );
        }
        if ( !string.IsNullOrEmpty( s.doing ) ) GUILayout.Label( s.doing , EditorStyles.wordWrappedMiniLabel );
        factsAt = EditorGUILayout.BeginScrollView( factsAt , GUILayout.Height( Mathf.Clamp( position.height * .42f , 120f , 460f ) ) );
        if ( one.bird is CrystalBird b ) {
            b.Tells( flying , feels );
            bool a = EditorGUILayout.ToggleLeft( "Arrows in the Scene view:  green where it goes , red what pushes it , blue where it wants to go" , arrows );
            if ( a != arrows ) { arrows = a; SceneView.RepaintAll(); }
            GUILayout.Label( "Flying" , EditorStyles.miniBoldLabel );
            foreach ( CrystalBird.Reading r in flying ) Bar( r );
            GUILayout.Space( 4 );
            GUILayout.Label( "Feels like" , EditorStyles.miniBoldLabel );
            foreach ( CrystalBird.Reading r in feels ) Bar( r );
        }
        if ( one.bird != null ) {
            everything = EditorGUILayout.Foldout( everything , "Every value it has" , true );
            if ( everything ) Everything( one.bird );
        } else GUILayout.Label( "It's one of a far flock , so it has no thoughts of its own yet." , EditorStyles.wordWrappedMiniLabel );
        EditorGUILayout.EndScrollView();
    }

    static void Bar( CrystalBird.Reading r )
    {
        Rect  q = GUILayoutUtility.GetRect( 100 , 16 , GUILayout.ExpandWidth( true ) );
        float w = Mathf.Min( 140f , q.width * .42f );
        GUI.Label( new Rect( q.x , q.y , w , q.height ) , r.what , EditorStyles.miniLabel );
        GUI.Label( new Rect( q.xMax - 52f , q.y , 52f , q.height ) , r.is_.ToString( "0.00" ) + r.unit , EditorStyles.miniLabel );
        var   bar = new Rect( q.x + w , q.y + 4f , Mathf.Max( 10f , q.width - w - 58f ) , 8f );
        EditorGUI.DrawRect( bar , new Color( 0f , 0f , 0f , .25f ) );
        float At( double v ) => bar.x + bar.width * Mathf.Clamp01( (float)( ( v - r.from ) / Math.Max( 1e-6 , r.to - r.from ) ) );
        float zero = At( 0 ) , now = At( r.is_ );
        EditorGUI.DrawRect( new Rect( Mathf.Min( zero , now ) , bar.y , Mathf.Max( 1f , Mathf.Abs( now - zero ) ) , bar.height ) , r.is_ < 0 ? new Color( 1f , .6f , .35f ) : new Color( .4f , .8f , 1f ) );
    }

    static readonly Dictionary<Type , FieldInfo[]> fields = new Dictionary<Type , FieldInfo[]>();
    static void Everything( object it )
    {
        Type t = it.GetType();
        if ( !fields.TryGetValue( t , out FieldInfo[] fs ) ) fields[t] = fs = t.GetFields( BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic )
            .Where( f => f.FieldType.IsPrimitive || f.FieldType.IsEnum || f.FieldType == typeof( string ) || f.FieldType == typeof( Vector3 ) || f.FieldType == typeof( Vector2 ) || f.FieldType == typeof( Quaternion ) || f.FieldType.Name == "V3" ).OrderBy( f => f.Name , StringComparer.Ordinal ).ToArray();
        foreach ( FieldInfo f in fs ) {
            object v = f.GetValue( it );
            string s = v is float a ? a.ToString( "0.###" ) : v is double d ? d.ToString( "0.###" ) : v is V3 p ? p.ToUnity.ToString( "0.##" ) : v == null ? "" : v.ToString();
            Rect r = GUILayoutUtility.GetRect( 100 , 14 , GUILayout.ExpandWidth( true ) );
            GUI.Label( new Rect( r.x , r.y , r.width * .5f , r.height ) , f.Name , EditorStyles.miniLabel );
            GUI.Label( new Rect( r.x + r.width * .5f , r.y , r.width * .5f , r.height ) , s , EditorStyles.miniLabel );
        }
    }

    // ── the Scene view ───────────────────────────────────────────────────────────────────────────
    void Rings( SceneView v )
    {
        if ( tab != SCENE || Event.current.type != EventType.Repaint ) return;
        Handles.zTest = UnityEngine.Rendering.CompareFunction.Always;
        Vector3 toYou = -v.camera.transform.forward;

        if ( hasOne ) {
            if ( !one.host.Where( one , out BirdSpot s ) ) return;
            Handles.color = SOLO;
            Handles.DrawWireDisc( s.pos , toYou , Mathf.Max( s.size * .75f , HandleUtility.GetHandleSize( s.pos ) * .12f ) , 2f );
            if ( !following ) Handles.Label( s.pos + v.camera.transform.up * s.size , s.kind + "\n" + First( s.doing ) , EditorStyles.whiteLabel );
            if ( !arrows || !( one.bird is CrystalBird b ) ) return;
            float k = CrystalHost.Size( one );
            Arrow( s.pos , b.Going_.ToUnity * ( k * .25f ) , new Color( .4f , 1f , .45f ) );
            Arrow( s.pos , b.Pushed.ToUnity * ( k * .1f ) , new Color( 1f , .4f , .35f ) );
            if ( b.WantsTo( out V3 way ) ) Arrow( s.pos , way.ToUnity * ( k * .25f ) , new Color( .4f , .7f , 1f ) );
            return;
        }

        Sort of = sorts.Find( q => q.name == lit );
        if ( of == null ) return;
        Handles.color = LIT + new Color( 0f , 0f , 0f , .6f );
        int left = RINGS;
        foreach ( BirdGroup g in of.groups ) {
            if ( left <= 0 ) { Handles.DrawWireDisc( g.middle , toYou , g.radius ); continue; }
            picks.Clear();
            g.host.Birds( g.what , picks , left );
            left -= picks.Count;
            foreach ( BirdPick p in picks ) if ( p.host.Where( p , out BirdSpot s ) ) Handles.DrawWireDisc( s.pos , toYou , Mathf.Max( s.size * .7f , HandleUtility.GetHandleSize( s.pos ) * .07f ) , 1.5f );
        }
    }

    static void Arrow( Vector3 from , Vector3 way , Color c )
    {
        float l = way.magnitude;
        if ( l < 1e-3f ) return;
        Handles.color = c;
        Handles.DrawLine( from , from + way , 3f );
        Handles.ConeHandleCap( 0 , from + way , Quaternion.LookRotation( way ) , Mathf.Min( l * .3f , HandleUtility.GetHandleSize( from ) * .15f ) , EventType.Repaint );
    }
}
}
