using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LivingBirds
{
// Bird Island > Birds > Bird manager
//
// Birds   every kind in the open scene. Tick Only to see one kind , or a few together. Click a name to look at it: follow one ,
//         look at its flock or at all of them , from any distance and in any level of detail , or put some out in front of you
// Areas   painted places whose birds are there once the game switches them on
// In the scene   every bird in a list: mute , solo , pause , follow one , and see what it's thinking ( BirdManagerWindow.Scene.cs )
public partial class BirdManagerWindow : EditorWindow
{
    [MenuItem( "Bird Island/Birds/Bird manager" , false , -20 )]
    public static void Open()
    {
        var w = GetWindow<BirdManagerWindow>( "Bird manager" );
        w.minSize = new Vector2( 340 , 300 );
        w.Show();
    }

    // straight to the areas that switch on
    public static void OpenAreas() { Open(); GetWindow<BirdManagerWindow>( "Bird manager" ).tab = 1; }

    // one line of the list
    class Kind
    {
        public string name;
        public int    count , near , living;
        public readonly List<BirdGroup> groups = new List<BirdGroup>();
        public readonly List<Source>    from   = new List<Source>();
    }

    // where a kind comes from , when you're not playing
    struct Source { public string what; public int count; public Object thing; }

    [SerializeField] int          tab;
    [SerializeField] List<string> only = new List<string>();
    [SerializeField] string       picked = "";
    [SerializeField] int          detail = -1 , motion;
    [SerializeField] bool         homes , sideBySide = true;
    [SerializeField] float        howFar = 30f;
    [SerializeField] Vector2      listAt , pageAt;

    readonly List<Kind>      kinds  = new List<Kind>();
    readonly List<BirdGroup> groups = new List<BirdGroup>();
    readonly List<BirdPick>  birds  = new List<BirdPick>();
    double lookAgain , drawn;

    private void OnEnable()
    {
        Push();
        EditorApplication.playModeStateChanged += Played;
        SceneView.duringSceneGui += Homes;
        SceneView.duringSceneGui += Rings;
    }

    private void OnDisable()
    {
        EditorApplication.playModeStateChanged -= Played;
        SceneView.duringSceneGui -= Homes;
        SceneView.duringSceneGui -= Rings;
        Shut();
    }

    private void OnDestroy()        // closed: everything as the game has it
    {
        BirdManager.ShowOnly( null );
        BirdManager.Hide( null );
        BirdManager.ShowEveryBird();
        BirdManager.GoOn();
        BirdManager.detail = -1;
        BirdWatch.Stop();
    }

    void Played( PlayModeStateChange c )
    {
        if ( c == PlayModeStateChange.EnteredPlayMode ) Push();
        lookAgain = sceneAgain = 0;
        kinds.Clear(); sorts.Clear();
        hasOne = following = false;
    }

    void Push() { BirdManager.ShowOnly( only ); BirdManager.Hide( mutes ); BirdManager.pauseAll = allPaused; BirdManager.PauseKinds( pauses ); BirdManager.detail = detail; }

    private void Update()
    {
        if ( tab == SCENE ) { KeepUp(); if ( EditorApplication.timeSinceStartup - drawn > ( hasOne ? .06 : .5 ) ) { drawn = EditorApplication.timeSinceStartup; Repaint(); if ( hasOne || lit != "" ) SceneView.RepaintAll(); } return; }
        bool moving = tab == 0 && ( BirdWatch.Watching || ( specimen != null && specimen.Works ) );
        double now = EditorApplication.timeSinceStartup;
        if ( now > lookAgain || ( moving && now - drawn > .03 ) ) { drawn = now; Repaint(); }
    }

    // ── who's there ──────────────────────────────────────────────────────────────────────────────
    void Look()
    {
        if ( EditorApplication.timeSinceStartup < lookAgain ) return;
        lookAgain = EditorApplication.timeSinceStartup + ( Application.isPlaying ? .3 : 1 );
        kinds.Clear();
        if ( Application.isPlaying ) {
            BirdManager.Groups( groups );
            foreach ( BirdGroup g in groups ) {
                Kind k = Of( g.kind );
                k.count += g.count;
                if ( g.state == "living" ) k.living += g.count; else if ( g.state == "near" ) k.near += g.count;
                k.groups.Add( g );
            }
        } else FromTheScene();
        kinds.Sort( ( a , b ) => string.CompareOrdinal( a.name , b.name ) );
    }

    Kind Of( string name )
    {
        Kind k = kinds.Find( q => q.name == name );
        if ( k == null ) kinds.Add( k = new Kind { name = name } );
        return k;
    }

    void FromTheScene()
    {
        void Add( string kind , string what , int count , Object thing )
        {
            Kind k = Of( kind );
            k.count += count;
            k.from.Add( new Source { what = what , count = count , thing = thing } );
        }
        foreach ( Birdscape s in FindObjectsOfType<Birdscape>() ) foreach ( Birdscape.Living l in s.birds ) if ( l.bird != null ) Add( l.bird.kind.name , "Living" , l.howMany , s );
        foreach ( PaintedBirds p in FindObjectsOfType<PaintedBirds>() ) foreach ( PaintedBirds.Row r in p.birds ) if ( r.bird != null ) Add( r.bird.kind.name , "Painted , " + PaintedBirds.PaintName( r.paintedOn ) , r.howMany , p );
        foreach ( BirdRoute q in FindObjectsOfType<BirdRoute>() ) if ( q.bird != null ) Add( q.bird.kind.name , "On a curve , " + q.name , q.howMany * q.flocks , q );
        foreach ( BirdRespawn r in FindObjectsOfType<BirdRespawn>() ) if ( r.bird != null && r.howMany > 0 ) Add( r.bird.kind.name , "Comes back , " + r.name , r.howMany , r );
        foreach ( WingedHome h in FindObjectsOfType<WingedHome>() ) Add( WingedHost.KindOf( h ) , h.name , h.howMany , h );
        foreach ( PreyManager m in FindObjectsOfType<PreyManager>() ) if ( m.managerConfig != null ) Add( PreyHost.KindOf( m ) , "PreyManager , " + m.name , m.maxPray , m );
    }

    // ── the window ───────────────────────────────────────────────────────────────────────────────
    private void OnGUI()
    {
        tab = GUILayout.Toolbar( tab , new[] { "Birds" , "Areas" , "In the scene" } , GUILayout.Height( 24 ) );
        if ( tab == 1 ) {
            pageAt = EditorGUILayout.BeginScrollView( pageAt );
            BirdAreasGUI.All();
            EditorGUILayout.EndScrollView();
            return;
        }

        if ( tab == SCENE ) { InTheScene(); return; }

        if ( Event.current.type == EventType.Layout ) Look();       // the list can't change between layout and drawing
        if ( kinds.Count == 0 ) {
            EditorGUILayout.HelpBox( Application.isPlaying ? "No birds yet." : "No birds in the open scene." , MessageType.None );
        } else List();

        pageAt = EditorGUILayout.BeginScrollView( pageAt );
        Kind k = kinds.Find( q => q.name == picked );
        if ( k != null ) {
            GUILayout.Label( k.name , EditorStyles.boldLabel );
            if ( Application.isPlaying ) { Watch( k ); GUILayout.Space( 6 ); PutOut( k ); GUILayout.Space( 6 ); Flocks( k ); }
            else { CloseUp( k ); GUILayout.Space( 6 ); Sources( k ); }
        } else if ( kinds.Count > 0 ) EditorGUILayout.HelpBox( "Click a name to look at that kind." , MessageType.None );
        EditorGUILayout.EndScrollView();
    }

    void List()
    {
        using ( new EditorGUILayout.HorizontalScope() ) {
            GUILayout.Label( kinds.Sum( k => k.count ).ToString( "N0" ) + " birds , " + kinds.Count + " kinds" );
            GUILayout.FlexibleSpace();
            using ( new EditorGUI.DisabledScope( only.Count == 0 ) ) if ( GUILayout.Button( "Show everybody" , GUILayout.Width( 110 ) ) ) { only.Clear(); Push(); }
        }
        using ( new EditorGUILayout.HorizontalScope() ) {
            GUILayout.Label( "Only" , EditorStyles.miniLabel , GUILayout.Width( 30 ) );
            GUILayout.Label( "Kind" , EditorStyles.miniLabel );
            GUILayout.Label( "Birds" , EditorStyles.miniLabel , GUILayout.Width( 56 ) );
            GUILayout.Label( Application.isPlaying ? "Close to you" : "" , EditorStyles.miniLabel , GUILayout.Width( 78 ) );
        }
        listAt = EditorGUILayout.BeginScrollView( listAt , GUILayout.Height( Mathf.Clamp( kinds.Count * 21f + 6f , 48f , position.height * .36f ) ) );
        foreach ( Kind k in kinds ) using ( new EditorGUILayout.HorizontalScope() ) {
            bool was = only.Contains( k.name ) , now = GUILayout.Toggle( was , "" , GUILayout.Width( 30 ) );
            if ( now != was ) { if ( now ) only.Add( k.name ); else only.Remove( k.name ); Push(); }
            bool on = picked == k.name;
            if ( GUILayout.Toggle( on , k.name , EditorStyles.miniButton ) != on ) picked = on ? "" : k.name;
            GUILayout.Label( k.count.ToString( "N0" ) , GUILayout.Width( 56 ) );
            GUILayout.Label( Application.isPlaying && k.near + k.living > 0 ? ( k.near + k.living ).ToString( "N0" ) : "" , GUILayout.Width( 78 ) );
        }
        EditorGUILayout.EndScrollView();
    }

    // ── looking , while you play ─────────────────────────────────────────────────────────────────
    static Vector3 Here() { if ( BirdManager.You( out Vector3 you ) ) return you; Camera c = Camera.main; return c != null ? c.transform.position : Vector3.zero; }

    void Watch( Kind k )
    {
        Vector3 here = Here();
        using ( new EditorGUILayout.HorizontalScope() ) {
            if ( GUILayout.Button( "Follow one" ) ) FollowOne( k.groups.OrderBy( g => ( g.middle - here ).magnitude - g.radius ) );
            if ( GUILayout.Button( "Another" ) )    FollowOne( k.groups.OrderBy( g => Random.value ) );
            if ( GUILayout.Button( "Its flock" ) )  ItsFlock( k , here );
            if ( GUILayout.Button( "All of them" ) ) BirdWatch.LookAtAll( k.name );
        }
        using ( new EditorGUILayout.HorizontalScope() ) {
            if ( GUILayout.Button( "The one in the middle of my view" ) && BirdWatch.InTheMiddle( out BirdPick p ) && BirdWatch.Follow( p ) ) picked = BirdWatch.Now.kind;
            using ( new EditorGUI.DisabledScope( !BirdWatch.Watching ) ) if ( GUILayout.Button( "Give the camera back" ) ) BirdWatch.Stop();
        }

        if ( BirdWatch.Watching ) {
            BirdWatch.distance = Mathf.Exp( EditorGUILayout.Slider( "Closer / further" , Mathf.Log( BirdWatch.distance ) , Mathf.Log( .3f ) , Mathf.Log( 4000f ) ) );
            BirdWatch.turn = Mathf.Repeat( EditorGUILayout.Slider( "Round it" , Mathf.DeltaAngle( 0f , BirdWatch.turn ) , -180f , 180f ) , 360f );
            BirdWatch.tilt = EditorGUILayout.Slider( "From above" , BirdWatch.tilt , -80f , 85f );
            using ( new EditorGUILayout.HorizontalScope() ) {
                BirdWatch.goesRound = GUILayout.Toggle( BirdWatch.goesRound , "Go round slowly" );
                if ( BirdWatch.OneBird ) {
                    BirdWatch.turnsWithIt = GUILayout.Toggle( BirdWatch.turnsWithIt , "Stay behind it" );
                    BirdWatch.wakesThem   = GUILayout.Toggle( BirdWatch.wakesThem , new GUIContent( "Bring it to life" , "Its flock lives as if you were near , but isn't scared of you. Off = it stays the simple far version." ) );
                }
            }
            string far = BirdWatch.distance.ToString( BirdWatch.distance < 10f ? "0.0" : "N0" ) + " away";
            if ( BirdWatch.OneBird ) {
                Camera c = Camera.main;
                float seen = c != null ? BirdWatch.Now.size / ( Mathf.Max( .01f , BirdWatch.distance ) * 2f * Mathf.Tan( c.fieldOfView * .5f * Mathf.Deg2Rad ) ) : 1f;
                far += " , detail " + ( ( detail >= 0 ? detail : BirdManager.LevelOf( seen * Mathf.Lerp( .35f , 1f , PerfController.detail ) ) ) + 1 ) + " of 4\n" + BirdWatch.Now.doing;
            }
            EditorGUILayout.HelpBox( far , MessageType.None );
        }

        int d = EditorGUILayout.Popup( "Detail" , detail + 1 , new[] { "By distance , as in the game" , "1  close up" , "2" , "3" , "4  far away" } ) - 1;
        if ( d != detail ) { detail = d; Push(); }
    }

    void FollowOne( IEnumerable<BirdGroup> from )
    {
        foreach ( BirdGroup g in from ) {
            birds.Clear();
            g.host.Birds( g.what , birds , 300 );
            for ( int t = 0; t < 8 && birds.Count > 0; t++ ) {
                BirdPick p = birds[Random.Range( 0 , birds.Count )];
                if ( !( BirdWatch.OneBird && p.Same( BirdWatch.Pick ) && birds.Count > 1 ) && BirdWatch.Follow( p ) ) return;
            }
        }
    }

    void ItsFlock( Kind k , Vector3 here )
    {
        if ( k.groups.Count == 0 ) return;
        int i = BirdWatch.Watching ? k.groups.FindIndex( g => g.what == BirdWatch.Pick.group ) : -1;
        BirdWatch.Look( i >= 0 ? k.groups[i] : k.groups.OrderBy( g => ( g.middle - here ).magnitude - g.radius ).First() );
    }

    static readonly int[] some = { 1 , 10 , 100 , 1000 , 10000 };
    void PutOut( Kind k )
    {
        LivingBirdSO b = Settings( k.name );
        if ( b == null ) return;
        using ( new EditorGUILayout.HorizontalScope() ) {
            GUILayout.Label( "Put out" , GUILayout.Width( 50 ) );
            foreach ( int n in some ) if ( GUILayout.Button( n.ToString( "N0" ) ) ) {
                Camera  c  = Camera.main;
                Vector3 at = Here();
                if ( c != null ) { Vector3 f = c.transform.forward; f.y = 0f; at += f.normalized * ( 25f + Mathf.Sqrt( n ) * 1.5f ); }
                BirdCrowds.PutOut( b , n , at );
            }
            using ( new EditorGUI.DisabledScope( !BirdCrowds.AnyGuests ) ) if ( GUILayout.Button( "Take back" ) ) BirdCrowds.TakeBack();
        }
    }

    void Flocks( Kind k )
    {
        const int MOST = 12;
        Vector3 here = Here();
        GUILayout.Label( k.groups.Count == 1 ? "1 group" : k.groups.Count.ToString( "N0" ) + " groups" + ( k.groups.Count > MOST ? " , the nearest " + MOST : "" ) , EditorStyles.miniLabel );
        foreach ( BirdGroup g in k.groups.OrderBy( g => ( g.middle - here ).magnitude - g.radius ).Take( MOST ) ) using ( new EditorGUILayout.HorizontalScope() ) {
            GUILayout.Label( new GUIContent( g.count + "  " + g.name , g.name ) , GUILayout.MinWidth( 60 ) );
            GUILayout.Label( g.state + " , " + Mathf.Max( 0f , ( g.middle - here ).magnitude ).ToString( "N0" ) + " away" , EditorStyles.miniLabel , GUILayout.Width( 130 ) );
            if ( GUILayout.Button( "Look" , EditorStyles.miniButton , GUILayout.Width( 42 ) ) ) BirdWatch.Look( g );
            if ( GUILayout.Button( new GUIContent( "Scene" , "Show it in the Scene view" ) , EditorStyles.miniButton , GUILayout.Width( 46 ) ) ) InScene( g );
        }
    }

    static void InScene( BirdGroup g )
    {
        if ( g.from != null ) Selection.activeObject = g.from;
        if ( SceneView.lastActiveSceneView != null ) SceneView.lastActiveSceneView.Frame( new Bounds( g.middle , Vector3.one * Mathf.Max( 4f , g.radius * 1.4f ) ) , false );
    }

    // ── when you're not playing ──────────────────────────────────────────────────────────────────
    void Sources( Kind k )
    {
        foreach ( Source s in k.from ) using ( new EditorGUILayout.HorizontalScope() ) {
            GUILayout.Label( s.count.ToString( "N0" ) + "  " + s.what );
            if ( s.thing != null && GUILayout.Button( "Select" , EditorStyles.miniButton , GUILayout.Width( 50 ) ) ) { Selection.activeObject = s.thing; EditorGUIUtility.PingObject( s.thing ); }
        }
        LivingBirdSO b = Settings( k.name );
        if ( b != null && GUILayout.Button( "Open its settings" ) ) { Selection.activeObject = b; EditorGUIUtility.PingObject( b ); }
        bool h = EditorGUILayout.ToggleLeft( "Show in the Scene view where painted flocks would live" , homes );
        if ( h != homes ) { homes = h; SceneView.RepaintAll(); }
        EditorGUILayout.HelpBox( "Press Play to follow one , look at whole flocks , or put some out." , MessageType.None );
    }

    static List<LivingBirdSO> known;
    static LivingBirdSO Settings( string kind )
    {
        if ( known == null || known.Any( b => b == null ) ) known = LivingBirdsMenu.All();
        return known.Find( b => b.kind.name == kind );
    }
    private void OnProjectChange() { known = null; }

    // The bird itself , in every level of detail it has , or as far away as you like.
    BirdSpecimen         specimen;
    PreviewRenderUtility view;
    double               stepped;
    Vector2              look = new Vector2( 145f , 22f );
    float                zoom = 1f;

    void Shut()
    {
        specimen?.Destroy(); specimen = null;
        view?.Cleanup();     view = null;
    }

    static readonly BirdMotion[] motions = { BirdMotion.Flapping , BirdMotion.Gliding , BirdMotion.Hovering , BirdMotion.Perched };

    void CloseUp( Kind k )
    {
        LivingBirdSO b = Settings( k.name );
        BirdSpeciesSO body = b != null ? b.body : null;
        if ( body == null ) { EditorGUILayout.HelpBox( "This one only shows while you play." , MessageType.None ); return; }
        if ( specimen == null || specimen.species != body ) { specimen?.Destroy(); specimen = new BirdSpecimen( body ); }
        if ( !specimen.Works ) { EditorGUILayout.HelpBox( body.name + " has no shape or no material to show." , MessageType.None ); return; }

        using ( new EditorGUILayout.HorizontalScope() ) {
            motion     = EditorGUILayout.Popup( motion , new[] { "Flapping" , "Gliding" , "Hovering" , "Standing" } , GUILayout.Width( 90 ) );
            sideBySide = GUILayout.Toggle( sideBySide , "Every detail" , EditorStyles.miniButtonLeft );
            sideBySide = !GUILayout.Toggle( !sideBySide , "From far away" , EditorStyles.miniButtonRight );
        }
        if ( !sideBySide ) howFar = Mathf.Exp( EditorGUILayout.Slider( "How far" , Mathf.Log( howFar ) , 0f , Mathf.Log( 1500f ) ) );

        Rect r = GUILayoutUtility.GetRect( 200 , 190 , GUILayout.ExpandWidth( true ) );
        Event e = Event.current;
        if ( r.Contains( e.mousePosition ) ) {
            if ( e.type == EventType.MouseDrag )   { look += new Vector2( e.delta.x , e.delta.y ) * .6f; look.y = Mathf.Clamp( look.y , -85f , 85f ); e.Use(); }
            if ( e.type == EventType.ScrollWheel && sideBySide ) { zoom = Mathf.Clamp( zoom * Mathf.Exp( -e.delta.y * .05f ) , .4f , 5f ); e.Use(); }
        }
        if ( e.type == EventType.Repaint && r.width > 10f ) Draw( r );

        if ( sideBySide ) using ( new EditorGUILayout.HorizontalScope() )
            for ( int i = 0; i < specimen.Levels; i++ ) GUILayout.Label( "Detail " + ( i + 1 ) + "\n" + Triangles( specimen.Level( i ) ).ToString( "N0" ) + " triangles" , EditorStyles.centeredGreyMiniLabel , GUILayout.Width( ( position.width - 24f ) / specimen.Levels ) , GUILayout.Height( 28 ) );
        else {
            int l = BirdManager.LevelOf( Seen() );
            EditorGUILayout.HelpBox( howFar.ToString( "N0" ) + " away , detail " + ( l + 1 ) + " of 4" + ( l > specimen.Levels - 1 ? ". In a big flock that's a flat picture of it." : "" ) , MessageType.None );
        }
    }

    const float LENS = 60f;
    float Seen() => specimen.species.wingspan / ( howFar * 2f * Mathf.Tan( LENS * .5f * Mathf.Deg2Rad ) );
    static long Triangles( Mesh m ) { long n = 0; for ( int i = 0; i < m.subMeshCount; i++ ) n += m.GetIndexCount( i ) / 3; return n; }

    void Draw( Rect r )
    {
        if ( view == null ) {
            view = new PreviewRenderUtility();
            view.camera.nearClipPlane = .02f;
            view.camera.farClipPlane  = 4000f;
            view.camera.clearFlags    = CameraClearFlags.SolidColor;
            view.lights[0].intensity  = 1.2f;
            view.lights[0].transform.rotation = Quaternion.Euler( 48f , 30f , 0f );
            view.lights[1].intensity  = .5f;
            view.ambientColor         = new Color( .45f , .5f , .58f );
        }
        double now = EditorApplication.timeSinceStartup;
        specimen.Step( (float)( now - stepped ) , motions[Mathf.Clamp( motion , 0 , 3 )] );
        stepped = now;

        view.BeginPreview( r , GUIStyle.none );
        Camera c = view.camera;
        c.backgroundColor = new Color( .5f , .62f , .7f );
        Quaternion q = Quaternion.Euler( look.y , look.x , 0f );
        c.transform.rotation = q;
        if ( sideBySide ) {
            // the birds stand in a row across the picture , however it's turned
            int   n    = specimen.Levels;
            float wide = 1.25f;
            c.fieldOfView = 24f;
            float half = Mathf.Tan( c.fieldOfView * .5f * Mathf.Deg2Rad );
            c.transform.position = q * Vector3.back * ( Mathf.Max( wide * n * .5f / ( half * r.width / r.height ) , .62f / half ) / zoom );
            for ( int i = 0; i < n; i++ ) Put( i , q * Vector3.right * ( ( i - ( n - 1 ) * .5f ) * wide ) );
        } else {
            c.fieldOfView = LENS;
            c.transform.position = q * Vector3.back * ( howFar / Mathf.Max( .01f , specimen.species.wingspan ) );
            Put( Mathf.Min( BirdManager.LevelOf( Seen() ) , specimen.Levels - 1 ) , Vector3.zero );
        }
        c.Render();
        GUI.DrawTexture( r , view.EndPreview() , ScaleMode.StretchToFill , false );
    }

    void Put( int level , Vector3 at )
    {
        Mesh m = specimen.Level( level );
        for ( int s = 0; s < m.subMeshCount; s++ ) view.DrawMesh( m , specimen.At( at ) , specimen.Paint , s , specimen.block );
    }

    // Rings on the land where each painted flock would have its home. The same places it gets when you play.
    class Ring { public Vector3 at; public string kind; public float size; }
    readonly List<Ring> rings = new List<Ring>();
    string ringsOf = "";

    void Homes( SceneView v )
    {
        if ( !homes || tab != 0 || Application.isPlaying || Event.current.type != EventType.Repaint ) return;
        PaintedBirds p = FindObjectOfType<PaintedBirds>();
        if ( p == null || !p.Where( out Terrain t , out IslandData island ) ) return;
        // only worked out again when something about it has changed
        string now = p.GetInstanceID() + " " + p.seed + string.Join( "|" , p.birds.Select( b => b.bird == null ? "" : b.bird.GetInstanceID() + "," + b.howMany + "," + b.together + "," + (int)b.paintedOn + "," + Stamp( PaintedBirds.Map( island , b.paintedOn , out _ ) ) ) );
        if ( now != ringsOf ) { ringsOf = now; Settle( p , t , island ); }
        Handles.zTest = UnityEngine.Rendering.CompareFunction.LessEqual;
        foreach ( Ring q in rings ) {
            if ( !BirdManager.Shows( q.kind ) ) continue;
            Handles.color = Color.HSVToRGB( Mathf.Abs( q.kind.GetHashCode() % 997 ) / 997f , .75f , 1f );
            Handles.DrawWireDisc( q.at , Vector3.up , q.size );
            Handles.DrawLine( q.at , q.at + Vector3.up * q.size );
        }
    }

    static string Stamp( Texture2D t ) => t == null ? "" : t.GetInstanceID() + "." + t.updateCount;

    void Settle( PaintedBirds p , Terrain t , IslandData island )
    {
        rings.Clear();
        Vector3 from = island != null ? island.transform.position : t.transform.position , size = t.terrainData.size;
        uint number = 0;
        foreach ( PaintedBirds.Row r in p.birds ) {
            number++;
            if ( r.bird == null || r.howMany <= 0 ) continue;
            Texture2D map = PaintedBirds.Map( island , r.paintedOn , out int channel );
            if ( r.paintedOn != PaintedOn.Everywhere && ( map == null || !map.isReadable ) ) continue;
            CrowdWays w = CrowdWays.Of( r.bird.kind , r.bird.body , r.together );
            int flocks = Mathf.CeilToInt( r.howMany / (float)w.together );
            foreach ( Vector3 h in CrowdPaint.Settle( PaintedBirds.Read( r.paintedOn == PaintedOn.Everywhere ? null : map , channel ) , flocks , (uint)Mathf.Max( 1 , p.seed ) * 131u + number * 17u , from , size ).at.Take( 600 ) ) {
                Vector3 at = h;
                at.y = t.transform.position.y + t.SampleHeight( at ) + 1f;
                rings.Add( new Ring { at = at , kind = r.bird.kind.name , size = Mathf.Clamp( size.x * .006f , 3f , 20f ) } );
            }
        }
    }
}
}
