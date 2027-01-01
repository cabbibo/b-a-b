using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CrystalBirds;
using LivingBirds;
using Plants;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Biomes
{
// Bird Island > Biomes > Biome creator
//
// On top: what a biome is made of , and how much of each. Below: what that looks like , as you change it.
// Painting it is in the Terrain Painter's Biome tab. If the workshop is open , a new one gets its own box there.
public class BiomeCreatorWindow : EditorWindow
{
    [MenuItem( "Bird Island/Biomes/Biome creator" , false , 0 )]
    static void Menu() => Open( null );

    public static void Open( BiomeSO b )
    {
        BiomeExamples.MakeIfNone();
        var w = GetWindow<BiomeCreatorWindow>( "Biome creator" );
        w.minSize = new Vector2( 380 , 480 );
        w.all = BiomesGUI.All();
        if ( b != null ) w.now = b; else if ( w.now == null ) w.now = w.all.FirstOrDefault();
        w.shown.old = true;
        w.Show();
    }

    [SerializeField] BiomeSO now;
    [SerializeField] float   split = .5f;
    [SerializeField] Vector2 at;
    [SerializeField] bool    before , hears = true;
    readonly BiomeHearing heard = new BiomeHearing();
    readonly BiomePreview shown = new BiomePreview();
    List<BiomeSO> all = new List<BiomeSO>();
    bool   dragging;
    double drawn;

    private void OnEnable()  { all = BiomesGUI.All(); if ( now == null ) now = all.FirstOrDefault(); Undo.undoRedoPerformed += Undone; shown.old = true; }
    private void OnDisable() { Undo.undoRedoPerformed -= Undone; shown.Clear(); Hush(); heard.Hush(); }
    private void OnBecameInvisible() { heard.Hush(); }
    private void OnProjectChange() { all = BiomesGUI.All(); Repaint(); }
    void Undone() { if ( now != null ) Changed( false ); }

    private void Update()
    {
        // what it sounds like , as long as you're working on it here
        if ( hears && now != null && !Application.isPlaying && UnityEditorInternal.InternalEditorUtility.isApplicationActive ) heard.Hear( now , !before || now.before == BeforeLook.AsItIs ); else heard.Hush();
        if ( EditorApplication.timeSinceStartup - drawn > .033 && now != null ) { drawn = EditorApplication.timeSinceStartup; Repaint(); }
    }

    void Changed( bool dirty = true )
    {
        if ( dirty ) EditorUtility.SetDirty( now );
        now.Changed();
        shown.old = true;
        // the island shows it too
        if ( BiomesGUI.Here() is PaintedBiomes b && b.Find( now ) >= 0 ) BiomesGUI.Dirty( b );
        Repaint();
    }

    public const string FOLDER = "Assets/Prefabs/Biomes";
    public static BiomeSO New( BiomeSO like = null )
    {
        Folder();
        BiomeSO b = like != null ? Instantiate( like ) : CreateInstance<BiomeSO>();
        if ( like == null ) {
            b.color = Color.HSVToRGB( UnityEngine.Random.value , .55f , .85f );
            PlantSO grass = PlantsGUI.All().Find( p => p.name == "Green grass" );
            if ( grass != null ) b.plants.Add( new BiomeSO.Grows { plant = grass , share = 50f } );
            b.activities.Add( new BiomeSO.ToDo() );
        }
        AssetDatabase.CreateAsset( b , AssetDatabase.GenerateUniqueAssetPath( FOLDER + "/" + ( like != null ? like.name : "New biome" ) + ".asset" ) );
        AssetDatabase.SaveAssets();
        BiomeWorkshop.Add( b );
        return b;
    }
    public static void Folder() { if ( !AssetDatabase.IsValidFolder( FOLDER ) ) AssetDatabase.CreateFolder( "Assets/Prefabs" , "Biomes" ); }

    // ── the window ───────────────────────────────────────────────────────────────────────────────
    private void OnGUI()
    {
        using ( new EditorGUILayout.HorizontalScope( EditorStyles.toolbar ) ) {
            int i = all.IndexOf( now ) , to = EditorGUILayout.Popup( i , all.Select( b => b != null ? b.name : "" ).ToArray() , EditorStyles.toolbarPopup );
            if ( to != i && to >= 0 ) { now = all[to]; shown.old = true; GUI.FocusControl( null ); }
            if ( GUILayout.Button( "New" , EditorStyles.toolbarButton , GUILayout.Width( 40 ) ) ) { now = New(); all = BiomesGUI.All(); shown.old = true; GUIUtility.ExitGUI(); }
            using ( new EditorGUI.DisabledScope( now == null ) ) if ( GUILayout.Button( new GUIContent( "Copy" , "A new one that begins like this one" ) , EditorStyles.toolbarButton , GUILayout.Width( 44 ) ) ) { now = New( now ); all = BiomesGUI.All(); GUIUtility.ExitGUI(); }
            if ( GUILayout.Button( new GUIContent( "Paint it" , "In the Terrain Painter , on the island that's open" ) , EditorStyles.toolbarButton , GUILayout.Width( 56 ) ) && now != null ) PaintIt();
            hears = GUILayout.Toggle( hears , new GUIContent( "Sound" , "Hear its loops and its single sounds while you work on it here" ) , EditorStyles.toolbarButton , GUILayout.Width( 48 ) );
            if ( GUILayout.Button( "Workshop" , EditorStyles.toolbarButton , GUILayout.Width( 70 ) ) ) { BiomeWorkshop.Open(); GUIUtility.ExitGUI(); }
        }
        if ( now == null ) { EditorGUILayout.HelpBox( "Make a new biome , or pick one." , MessageType.None ); return; }

        float high = Mathf.Clamp( position.height * split , 140f , position.height - 160f );
        at = EditorGUILayout.BeginScrollView( at , GUILayout.Height( position.height - high - 30f ) );
        Made();
        EditorGUILayout.EndScrollView();

        // drag this to give the picture more or less room
        Rect bar = GUILayoutUtility.GetRect( 10 , 6 , GUILayout.ExpandWidth( true ) );
        EditorGUI.DrawRect( new Rect( bar.x , bar.y + 2 , bar.width , 2 ) , new Color( 0f , 0f , 0f , .35f ) );
        EditorGUIUtility.AddCursorRect( bar , MouseCursor.ResizeVertical );
        Event e = Event.current;
        if ( e.type == EventType.MouseDown && bar.Contains( e.mousePosition ) ) { dragging = true; e.Use(); }
        if ( e.rawType == EventType.MouseUp ) dragging = false;
        if ( dragging && e.type == EventType.MouseDrag ) { split = Mathf.Clamp( 1f - e.mousePosition.y / position.height , .2f , .8f ); e.Use(); }

        using ( new EditorGUILayout.HorizontalScope() ) {
            using ( new EditorGUI.DisabledScope( now.before == BeforeLook.AsItIs ) ) before = GUILayout.Toolbar( before && now.before != BeforeLook.AsItIs ? 1 : 0 , new[] { "Alive" , "Before" } , EditorStyles.miniButton , GUILayout.Width( 120 ) ) == 1;
            GUILayout.Label( "Across" , GUILayout.Width( 44 ) );
            float across = GUILayout.HorizontalSlider( shown.across , 24f , 160f );
            if ( Mathf.Abs( across - shown.across ) > 1f ) { shown.across = across; shown.old = true; }
            GUILayout.Label( Mathf.RoundToInt( shown.across ) + "" , GUILayout.Width( 30 ) );
        }
        Rect r = GUILayoutUtility.GetRect( 100 , 100 , GUILayout.ExpandWidth( true ) , GUILayout.ExpandHeight( true ) );
        shown.Draw( r , now , before && now.before != BeforeLook.AsItIs );
        if ( shown.Says != "" ) GUI.Label( new Rect( r.x + 6 , r.yMax - 20 , r.width - 12 , 18 ) , shown.Says , EditorStyles.whiteMiniLabel );
    }

    void PaintIt()
    {
        PaintedBiomes b = BiomesGUI.Here() ?? BiomesGUI.Make( null );
        if ( b == null ) { EditorUtility.DisplayDialog( "Biomes" , "There's no island in the open scene to paint on." , "OK" ); return; }
        Undo.RecordObject( b , "Add a biome" );
        int brush = b.FindOrAdd( now );
        BiomesGUI.Dirty( b );
        TerrainPaintToolWindow.OpenBiome( brush );
    }

    // ── what it's made of ────────────────────────────────────────────────────────────────────────
    // remembers it for undo only when something is really changed
    void Edit( Action what ) { Undo.RecordObject( now , "Biome" ); what(); Changed(); }

    string Which( BiomeSO.Grows g ) => now.name + " " + g.GetHashCode();

    void Made()
    {
        using ( new EditorGUILayout.HorizontalScope() ) {
            EditorGUI.BeginChangeCheck();
            string name = EditorGUILayout.DelayedTextField( now.name );
            if ( EditorGUI.EndChangeCheck() && name.Trim() != "" && name != now.name ) { string no = AssetDatabase.RenameAsset( AssetDatabase.GetAssetPath( now ) , name.Trim() ); if ( no != "" ) Debug.LogWarning( "[Biomes] " + no ); all = BiomesGUI.All(); }
            Color c = EditorGUILayout.ColorField( GUIContent.none , now.color , false , false , false , GUILayout.Width( 50 ) );
            if ( c != now.color ) Edit( () => now.color = c );
        }
        Colored();

        Group( "What grows" , now.plants , g => g.share , ( g , v ) => g.share = v , g => g.size , ( g , v ) => g.size = v , null , null , g => now.Part( g ) , () => {
            EditorGUI.BeginChangeCheck();
            float v = PlantsGUI.NoLimit( new GUIContent( "How thick" , "1 = as full as its plants like it. Type any number: there's no limit , but every plant costs something" ) , now.plantDensity , 4f );
            if ( EditorGUI.EndChangeCheck() ) Edit( () => now.plantDensity = v );
            EditorGUI.BeginChangeCheck();
            float a = EditorGUILayout.Slider( new GUIContent( "Avoid larger things" , "What has \"space\" on takes up room , in the order of this list: the next ones don't stand under the ones before , and everything with it off under none of them. 0 = everything grows through each other , 1 = just outside their crowns , 2 = twice as far" ) , now.avoidLarger , 0f , 2f );
            if ( EditorGUI.EndChangeCheck() ) Edit( () => now.avoidLarger = a );
        } , g => {
            var p = (PlantSO)EditorGUILayout.ObjectField( g.plant , typeof( PlantSO ) , false , GUILayout.MinWidth( 90 ) );
            if ( p != g.plant ) Edit( () => g.plant = p );
        } , g => {
            using ( new EditorGUI.DisabledScope( g.plant == null ) ) {
                bool takes = GUILayout.Toggle( g.TakesUpSpace , new GUIContent( "space" , "Takes up space: the others keep out from under it , as far as \"Avoid larger things\" says. Off = they grow right through it" ) , EditorStyles.miniButton , GUILayout.Width( 44 ) );
                if ( takes != g.TakesUpSpace ) Edit( () => g.space = takes ? TakesSpace.Yes : TakesSpace.No );
            }
            PlantsGUI.Opens( Which( g ) );
            int i = now.plants.IndexOf( g );
            using ( new EditorGUI.DisabledScope( i == 0 ) ) if ( GUILayout.Button( new GUIContent( "\u2191" , "Up the list: it gets its place before the ones under it" ) , EditorStyles.miniButton , GUILayout.Width( 20 ) ) ) { Edit( () => { now.plants.RemoveAt( i ); now.plants.Insert( i - 1 , g ); } ); GUIUtility.ExitGUI(); }
        } , m => {
            BiomeSO to = now;
            m.AddItem( new GUIContent( "From any model..." ) , false , () => PlantMaker.Open( p => { if ( to == null || to.plants.Exists( g => g.plant == p ) ) return; Undo.RecordObject( to , "Biome" ); to.plants.Add( new BiomeSO.Grows { plant = p , share = 25f } ); to.Changed(); EditorUtility.SetDirty( to ); Repaint(); } ) );
            m.AddSeparator( "" );
            foreach ( PlantSO p in PlantsGUI.All() ) { PlantSO pick = p; m.AddItem( new GUIContent( p.name ) , now.plants.Exists( g => g.plant == p ) , () => Edit( () => now.plants.Add( new BiomeSO.Grows { plant = pick , share = 25f } ) ) ); } } , g => {
            bool own = g.own; Growing how = g.growing;
            if ( PlantsGUI.IsOpen( Which( g ) ) ) using ( new EditorGUI.IndentLevelScope() ) {
                bool under = EditorGUILayout.Toggle( new GUIContent( "Grows under trees" , "It doesn't mind the larger things , whatever \"Avoid larger things\" says" ) , g.growsUnder );
                if ( under != g.growsUnder ) Edit( () => g.growsUnder = under );
            }
            if ( PlantsGUI.IsOpen( Which( g ) ) && PlantsGUI.Growing( g.plant , ref own , ref how ) ) Edit( () => { g.own = own; g.growing = how; } );
        } );

        Group( "Who lives there" , now.birds , l => l.share , ( l , v ) => l.share = v , l => l.size , ( l , v ) => l.size = v , l => l.sizeNoise , ( l , v ) => l.sizeNoise = v , l => now.Part( l ) , () => {
            // kept for 1000 x 1000 , but that's a whole island
            EditorGUI.BeginChangeCheck();
            float v = PlantsGUI.NoLimit( new GUIContent( "How many on 100 x 100" , "All of them together , on that much full paint. Type any number" ) , now.birdsPer / 100f , 20f );
            if ( EditorGUI.EndChangeCheck() ) Edit( () => now.birdsPer = v * 100f );
        } , l => {
            var b = EditorGUILayout.ObjectField( l.bird , typeof( ScriptableObject ) , false , GUILayout.MinWidth( 90 ) ) as ScriptableObject;
            if ( b != l.bird && ( b == null || b is CrystalBirdSO || b is LivingBirdSO ) ) Edit( () => l.bird = b );
        } , null , m => {
            foreach ( CrystalBirdSO b in CrystalBirdMenu.All() ) { ScriptableObject pick = b; m.AddItem( new GUIContent( "Crystal birds/" + b.name[0].ToString().ToUpperInvariant() + "/" + b.name ) , now.birds.Exists( l => l.bird == b ) , () => Edit( () => now.birds.Add( new BiomeSO.Lives { bird = pick , share = 25f } ) ) ); }
            foreach ( LivingBirdSO b in LivingBirdsMenu.All() ) { ScriptableObject pick = b; m.AddItem( new GUIContent( "Living birds/" + b.kind.name ) , now.birds.Exists( l => l.bird == b ) , () => Edit( () => now.birds.Add( new BiomeSO.Lives { bird = pick , share = 25f } ) ) ); }
        } , Here );

        Group( "What there is to do" , now.activities , t => t.share , ( t , v ) => t.share = v , t => t.size , ( t , v ) => t.size = v , t => t.sizeNoise , ( t , v ) => t.sizeNoise = v , t => now.Part( t ) , () => {
            Slide( "How many on 1000 x 1000" , now.activitiesPer , 0f , 40f , v => now.activitiesPer = v );
            var look = (BeforeLook)EditorGUILayout.Popup( new GUIContent( "Until it's done it's" , "It comes to life outward from each thing that gets done" ) , (int)now.before , new[] { "As it always is" , "Without its colors" , "Frozen , nothing moves" , "Bare , nothing's there yet" } );
            if ( look != now.before ) Edit( () => now.before = look );
            if ( now.before == BeforeLook.AsItIs ) return;
            Slide( "How much" , now.howMuch , 0f , 1f , v => now.howMuch = v );
            bool wait = EditorGUILayout.Toggle( "Birds wait for that" , now.birdsWait );
            if ( wait != now.birdsWait ) Edit( () => now.birdsWait = wait );
        } , t => {
            var p = (GameObject)EditorGUILayout.ObjectField( t.prefab , typeof( GameObject ) , false , GUILayout.MinWidth( 90 ) );
            if ( p != t.prefab ) Edit( () => t.prefab = p );
            if ( t.prefab == null ) GUILayout.Label( new GUIContent( "fly to it" , "Without a prefab it's a spot that wakes up when you fly there" ) , EditorStyles.miniLabel , GUILayout.Width( 46 ) );
        } , null , m => {
            m.AddItem( new GUIContent( "A spot to fly to" ) , false , () => Edit( () => now.activities.Add( new BiomeSO.ToDo { share = 25f } ) ) );
            foreach ( string g in AssetDatabase.FindAssets( "t:Prefab" , new[] { "Assets/Prefabs/Activities" } ) ) { string path = AssetDatabase.GUIDToAssetPath( g ); m.AddItem( new GUIContent( path.Substring( "Assets/Prefabs/Activities/".Length ).Replace( ".prefab" , "" ) ) , false , () => Edit( () => now.activities.Add( new BiomeSO.ToDo { prefab = AssetDatabase.LoadAssetAtPath<GameObject>( path ) , share = 25f } ) ) ); }
        } );

        Group( "Which crystals lie about" , now.crystals , g => g.share , ( g , v ) => g.share = v , g => g.size , ( g , v ) => g.size = v , g => g.sizeNoise , ( g , v ) => g.sizeNoise = v , g => now.Part( g ) , () => Slide( "How many on 100 x 100" , now.crystalsPer , 0f , 20f , v => now.crystalsPer = v ) , g => {
            Rect r = GUILayoutUtility.GetRect( 16 , 18 , GUILayout.Width( 16 ) );
            EditorGUI.DrawRect( new Rect( r.x + 1 , r.y + 3 , 13 , 12 ) , CrystalBurst.Typed( g.type ) );
            GUILayout.Label( "Type" , GUILayout.Width( 32 ) );
            float t = EditorGUILayout.FloatField( g.type , GUILayout.MinWidth( 40 ) );
            if ( t != g.type ) Edit( () => g.type = t );
        } , null , m => { for ( int i = 0; i < 8; i++ ) { int type = i; m.AddItem( new GUIContent( "Type " + i ) , now.crystals.Exists( g => g.type == type ) , () => Edit( () => now.crystals.Add( new BiomeSO.Gems { type = type , share = 25f } ) ) ); } } );

        Heard( "Background loops" , now.loops );
        Heard( "Single sounds , one now and then" , now.singles );
        if ( now.singles.Count > 0 ) {
            Vector2 v = EditorGUILayout.Vector2Field( "Seconds between ( least , most )" , now.singlesEvery );
            if ( v != now.singlesEvery ) Edit( () => now.singlesEvery = new Vector2( Mathf.Max( .3f , v.x ) , Mathf.Max( v.x , v.y ) ) );
        }
        GUILayout.Space( 8 );
    }

    // how many of a bird that comes to on the island that's open
    void Here( BiomeSO.Lives l )
    {
        if ( l.bird == null || BiomesGUI.Here() is not PaintedBiomes b ) return;
        float wants = 0f;
        int i = b.Find( now ) , n = i < 0 ? 0 : b.Many( i , l , out wants );
        string s = n == 0 ? "none on this island: " + ( i < 0 || b.Area( i ) <= 0f ? "the biome isn't painted here , or not saved ( Set To Current )" : "there are 0 of them" ) : n.ToString( "N0" ) + " on this island";
        if ( wants > n + 1f ) s += l.bird is CrystalBirdSO ? "  ( " + PaintedBiomes.MOST + " is the most of one crystal bird. Living birds can be thousands )" : "  ( the most there can be )";
        using ( new EditorGUILayout.HorizontalScope() ) { GUILayout.Space( 20 ); GUILayout.Label( s , EditorStyles.miniLabel ); }
    }

    // they follow the biome's one color until you change one
    void Colored()
    {
        BiomeSO.Scheme s = now.Colors;
        GUILayout.Space( 8 );
        using ( new EditorGUILayout.HorizontalScope() ) {
            GUILayout.Label( "Colors of the ground" , EditorStyles.boldLabel );
            GUILayout.FlexibleSpace();
            using ( new EditorGUI.DisabledScope( !s.chosen ) ) if ( GUILayout.Button( new GUIContent( "From its color" , "Forget these , and make them out of the biome's one color again" ) , EditorStyles.miniButton , GUILayout.Width( 96 ) ) ) { Edit( () => now.scheme = default ); GUIUtility.ExitGUI(); }
        }
        EditorGUI.BeginChangeCheck();
        using ( new EditorGUILayout.HorizontalScope() ) {
            Color One( string name , string tip , Color c ) { using ( new EditorGUILayout.VerticalScope() ) { GUILayout.Label( new GUIContent( name , tip ) , EditorStyles.miniLabel ); return EditorGUILayout.ColorField( GUIContent.none , c , true , false , false , GUILayout.MinWidth( 40 ) ); } }
            s.ground = One( "Flat" , "Where it's flat" , s.ground );
            s.steep  = One( "Steep" , "On slopes and cliffs" , s.steep );
            s.shade  = One( "Shade" , "Where no light comes" , s.shade );
            s.lines  = One( "Lines" , "The lines over the ground" , s.lines );
        }
        s.howMuch = EditorGUILayout.Slider( new GUIContent( "How much" , "How much of the ground's own look they cover" ) , s.howMuch , 0f , 1f );
        if ( EditorGUI.EndChangeCheck() ) { s.chosen = true; Edit( () => now.scheme = s ); }
    }

    void Slide( string what , float v , float from , float to , Action<float> set )
    {
        EditorGUI.BeginChangeCheck();
        float n = EditorGUILayout.Slider( what , v , from , to );
        if ( EditorGUI.EndChangeCheck() ) Edit( () => set( n ) );
    }

    static Color Nth( int i ) => Color.HSVToRGB( Mathf.Repeat( .08f + i * .381966f , 1f ) , .55f , .9f );

    // A bar of what's in it , and a line for each: the thing , how much of it , what that comes to.
    void Group<T>( string title , List<T> of , Func<T , float> share , Action<T , float> set , Func<T , float> size , Action<T , float> grow , Func<T , float> random , Action<T , float> vary , Func<T , float> part , Action all , Action<T> what , Action<T> more , Action<GenericMenu> add , Action<T> under = null )
    {
        GUILayout.Space( 8 );
        using ( new EditorGUILayout.HorizontalScope() ) {
            GUILayout.Label( title , EditorStyles.boldLabel );
            GUILayout.FlexibleSpace();
            if ( GUILayout.Button( "Add" , EditorStyles.miniButton , GUILayout.Width( 44 ) ) ) { var m = new GenericMenu(); add( m ); m.ShowAsContext(); }
        }
        if ( of.Count == 0 ) return;
        Rect bar = GUILayoutUtility.GetRect( 50 , 8 , GUILayout.ExpandWidth( true ) );
        EditorGUI.DrawRect( bar , new Color( 0f , 0f , 0f , .25f ) );
        float x = bar.x;
        for ( int i = 0; i < of.Count; i++ ) { float w = bar.width * part( of[i] ); EditorGUI.DrawRect( new Rect( x , bar.y , Mathf.Max( 0f , w - 1f ) , bar.height ) , Nth( i ) ); x += w; }

        rows.Clear();
        for ( int i = 0; i < of.Count; i++ ) {
            T t = of[i];
            rows.Add( EditorGUILayout.BeginVertical() );
            using ( new EditorGUILayout.HorizontalScope() ) {
                Grip( of , i );
                BiomesGUI.Chip( Nth( i ) );
                what( t );
                EditorGUI.BeginChangeCheck();
                float s = GUILayout.HorizontalSlider( share( t ) , 0f , 100f , GUILayout.MinWidth( 70 ) );
                if ( EditorGUI.EndChangeCheck() ) Edit( () => set( t , s ) );
                GUILayout.Label( Mathf.RoundToInt( part( t ) * 100f ) + "%" , GUILayout.Width( 36 ) );
                // drag the word , or type
                float wide = EditorGUIUtility.labelWidth; EditorGUIUtility.labelWidth = 28;
                float big = EditorGUILayout.FloatField( new GUIContent( "Size" , "1 = as it is. From a quarter to three times" ) , size( t ) , GUILayout.Width( 64 ) );
                EditorGUIUtility.labelWidth = wide;
                if ( big != size( t ) ) Edit( () => grow( t , Mathf.Clamp( big , .25f , 3f ) ) );
                if ( random != null ) PlantsGUI.Opens( now.name + title + t.GetHashCode() , "more" , "How much their sizes differ" );
                more?.Invoke( t );
                if ( GUILayout.Button( "x" , EditorStyles.miniButton , GUILayout.Width( 20 ) ) ) { Edit( () => of.RemoveAt( i ) ); GUIUtility.ExitGUI(); }
            }
            if ( random != null && PlantsGUI.IsOpen( now.name + title + t.GetHashCode() ) ) using ( new EditorGUI.IndentLevelScope() ) {
                float r = PlantsGUI.SizeRandomness( random( t ) );
                if ( r != random( t ) ) Edit( () => vary( t , r ) );
            }
            under?.Invoke( t );
            EditorGUILayout.EndVertical();
        }
        Drop( of );
        all();
    }

    // ── dragging a line up or down its list ──────────────────────────────────────────────────────
    readonly List<Rect> rows = new List<Rect>();        // of the list that's being drawn
    object heldIn; int held;

    void Grip( object of , int i )
    {
        Rect r = GUILayoutUtility.GetRect( 12 , 18 , GUILayout.Width( 12 ) );
        GUI.Label( r , new GUIContent( "\u2261" , "Drag it up or down the list" ) );
        EditorGUIUtility.AddCursorRect( r , MouseCursor.Pan );
        int id = GUIUtility.GetControlID( FocusType.Passive );
        Event e = Event.current;
        if ( e.type != EventType.MouseDown || e.button != 0 || !r.Contains( e.mousePosition ) ) return;
        heldIn = of; held = i; GUIUtility.hotControl = id; GUI.FocusControl( null ); e.Use();
    }

    // after the last line: shows where it would go , and puts it there when you let go. Escape = never mind
    void Drop<T>( List<T> of )
    {
        Event e = Event.current;
        if ( heldIn != of || e.type == EventType.Layout ) return;
        int to = rows.FindAll( r => r.center.y < e.mousePosition.y ).Count;
        if ( e.type == EventType.Repaint ) {
            Rect me = rows[Mathf.Min( held , rows.Count - 1 )];
            EditorGUI.DrawRect( me , new Color( .4f , .65f , 1f , .15f ) );
            EditorGUI.DrawRect( new Rect( me.x , to < rows.Count ? rows[to].y - 1 : rows[rows.Count - 1].yMax - 1 , me.width , 2 ) , new Color( .4f , .65f , 1f ) );
        }
        else if ( e.type == EventType.MouseDrag ) { Repaint(); e.Use(); }
        else if ( e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape ) { heldIn = null; GUIUtility.hotControl = 0; e.Use(); }
        else if ( e.rawType == EventType.MouseUp ) {
            heldIn = null; GUIUtility.hotControl = 0; e.Use();
            if ( to > held ) to--;          // it leaves a gap where it was
            if ( to == held || held >= of.Count ) return;
            Edit( () => { T t = of[held]; of.RemoveAt( held ); of.Insert( to , t ); } );
            GUIUtility.ExitGUI();
        }
    }

    // ── sounds ───────────────────────────────────────────────────────────────────────────────────
    static readonly string[] WHEN = { "Always" , "Once it's alive" , "Until it's alive" };

    void Heard( string title , List<BiomeSO.Sound> of )
    {
        GUILayout.Space( 8 );
        using ( new EditorGUILayout.HorizontalScope() ) {
            GUILayout.Label( title , EditorStyles.boldLabel );
            GUILayout.FlexibleSpace();
            if ( GUILayout.Button( "Add" , EditorStyles.miniButton , GUILayout.Width( 44 ) ) ) Edit( () => of.Add( new BiomeSO.Sound() ) );
        }
        if ( of.Count == 0 ) return;
        rows.Clear();
        for ( int i = 0; i < of.Count; i++ ) using ( var row = new EditorGUILayout.HorizontalScope() ) {
            rows.Add( row.rect );
            Grip( of , i );
            BiomeSO.Sound s = of[i];
            using ( new EditorGUI.DisabledScope( s.clip == null ) ) if ( GUILayout.Button( new GUIContent( "▶" , "Listen. Again to stop" ) , EditorStyles.miniButton , GUILayout.Width( 24 ) ) ) Listen( s.clip );
            var c = (AudioClip)EditorGUILayout.ObjectField( s.clip , typeof( AudioClip ) , false , GUILayout.MinWidth( 90 ) );
            if ( c != s.clip ) Edit( () => s.clip = c );
            EditorGUI.BeginChangeCheck();
            float v = GUILayout.HorizontalSlider( s.volume , 0f , 1f , GUILayout.MinWidth( 60 ) );
            if ( EditorGUI.EndChangeCheck() ) Edit( () => s.volume = v );
            var h = (BiomeSO.Heard)EditorGUILayout.Popup( (int)s.heard , WHEN , GUILayout.Width( 104 ) );
            if ( h != s.heard ) Edit( () => s.heard = h );
            if ( GUILayout.Button( "x" , EditorStyles.miniButton , GUILayout.Width( 20 ) ) ) { Edit( () => of.RemoveAt( i ) ); GUIUtility.ExitGUI(); }
        }
        Drop( of );
    }

    // Unity's own way of playing a clip while you edit isn't public
    static AudioClip playing;
    static MethodInfo Audio( string name , params Type[] with ) => typeof( AudioImporter ).Assembly.GetType( "UnityEditor.AudioUtil" )?.GetMethod( name , BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic , null , with , null );
    static void Hush() { Audio( "StopAllPreviewClips" )?.Invoke( null , null ); playing = null; }
    static void Listen( AudioClip c )
    {
        bool again = playing == c;
        Hush();
        if ( again ) return;
        Audio( "PlayPreviewClip" , typeof( AudioClip ) , typeof( int ) , typeof( bool ) )?.Invoke( null , new object[] { c , 0 , false } );
        playing = c;
    }
}
}
