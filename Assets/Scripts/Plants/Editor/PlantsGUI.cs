using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Plants
{
// Flowers and grass in the Terrain Painter , in the inspector , and in the menu.
public static class PlantsGUI
{
    public static PaintedPlants Here() => Object.FindObjectOfType<PaintedPlants>();

    public static List<PlantSO> All() => AssetDatabase.FindAssets( "t:PlantSO" ).Select( g => AssetDatabase.LoadAssetAtPath<PlantSO>( AssetDatabase.GUIDToAssetPath( g ) ) )
                                                      .Where( p => p != null ).OrderBy( p => AssetDatabase.GetAssetPath( p ) ).ToList();

    [MenuItem( "Bird Island/Terrain/Flowers and grass/Paint them on this island" )]
    static void Paint()
    {
        if ( Here() == null && Make( null ) == null ) { Debug.LogWarning( "[Plants] there's no island in this scene." ); return; }
        TerrainPaintToolWindow.OpenPlants( 0 );
    }

    // The scene's painted plants , with eight mixes to start from. Change any of them.
    public static PaintedPlants Make( IslandData island )
    {
        if ( island == null ) island = Object.FindObjectOfType<IslandData>();
        if ( island == null ) return null;
        var go = new GameObject( "Flowers and grass" );
        EditorSceneManager.MoveGameObjectToScene( go , island.gameObject.scene );
        Undo.RegisterCreatedObjectUndo( go , "Flowers and grass" );
        go.SetActive( false );
        PaintedPlants p = go.AddComponent<PaintedPlants>();
        p.island = island;
        if ( Crest.OceanRenderer.Instance == null && island.terrain != null ) p.sea = island.terrain.transform.position.y - 3f;       // no sea here: then all of it is land
        Mixes( p );
        go.SetActive( true );
        EditorSceneManager.MarkSceneDirty( go.scene );
        return p;
    }

    public static void Mixes( PaintedPlants p )
    {
        List<PlantSO> all = All();
        void Add( int brush , string plant , float amount )
        {
            PlantSO k = all.Find( q => q.name == plant );
            if ( k != null ) p.plants.Add( new PaintedPlants.Row { plant = k , brush = brush , amount = amount , feeds = k.feeds == PlantFood.Nectar } );
        }
        p.names = new[] { "Meadow" , "Pink" , "Fire" , "Purple" , "Green grass" , "Straw" , "Gold thatch" , "Pale brush" };
        Add( 0 , "Green grass" , .8f ); Add( 0 , "Pink flower" , .35f ); Add( 0 , "Yellow flower" , .4f ); Add( 0 , "Purple flower" , .35f ); Add( 0 , "Red flower" , .2f ); Add( 0 , "Orange flower" , .15f );
        Add( 1 , "Pink flower" , 1.3f );
        Add( 2 , "Orange flower" , 1f ); Add( 2 , "Red flower" , .8f ); Add( 2 , "Yellow flower" , .3f );
        Add( 3 , "Purple flower" , 1.4f ); Add( 3 , "Pink flower" , .15f );
        Add( 4 , "Green grass" , 1.3f );
        Add( 5 , "Straw" , .7f ); Add( 5 , "Loose straw" , .7f );
        Add( 6 , "Gold thatch" , 1f );
        Add( 7 , "Pale brush" , 1f );
    }

    // ── in the Terrain Painter ───────────────────────────────────────────────────────────────────
    public static void BrushNames( List<string> names )
    {
        PaintedPlants p = Here();
        for ( int i = 0; i < names.Count && i < 8; i++ ) names[i] = Name( p , i );
    }

    static string Name( PaintedPlants p , int brush )
    {
        if ( p == null ) return "Mix " + ( brush + 1 );
        if ( brush >= 8 ) return LivingBirds.PaintedBirdsEditor.BIOMES[brush - 8];
        if ( brush < p.names.Length && !string.IsNullOrEmpty( p.names[brush] ) ) return p.names[brush];
        string what = string.Join( " + " , p.plants.Where( r => r.brush == brush && r.plant != null ).Select( r => r.plant.name ) );
        return what != "" ? what : "Mix " + ( brush + 1 ) + "  ( empty )";
    }

    // true = it was set up just now
    public static bool UnderTheBrush( int brush , IslandData island )
    {
        PaintedPlants p = Here();
        if ( p == null ) {
            EditorGUILayout.HelpBox( "Nothing grows on this island yet." , MessageType.None );
            using ( new EditorGUI.DisabledScope( Application.isPlaying ) )
                return GUILayout.Button( "Set up flowers and grass here" , GUILayout.Height( 24 ) ) && Make( island ) != null;
        }
        Mix( p , brush );
        if ( brush < 8 ) EditorGUILayout.LabelField( " " , "Trees and shrubs can also grow in a whole biome: the Biome tab." , EditorStyles.miniLabel );
        if ( p.Waiting > 0 ) EditorGUILayout.LabelField( " " , "growing..." , EditorStyles.miniLabel );
        return false;
    }

    // ── one brush ────────────────────────────────────────────────────────────────────────────────
    static void Dirty( PaintedPlants p )
    {
        EditorUtility.SetDirty( p );
        if ( PrefabUtility.IsPartOfPrefabInstance( p ) ) PrefabUtility.RecordPrefabInstancePropertyModifications( p );
        if ( !Application.isPlaying ) EditorSceneManager.MarkSceneDirty( p.gameObject.scene );
        p.Regrow();
        SceneView.RepaintAll();
    }

    // Where and how one plant grows , under its line. It shows the plant's own numbers until you change one: from then on it has
    // its own here , and the plant itself stays as it is everywhere else.
    static readonly HashSet<string> open = new HashSet<string>();
    public static bool Opens( string which , string says = "grows" , string tip = "How it clumps , where it likes to stand and how it stands there" )
    {
        bool was = open.Contains( which ) , now = GUILayout.Toggle( was , new GUIContent( says , tip ) , EditorStyles.miniButton , GUILayout.Width( 44 ) );
        if ( now != was ) { if ( now ) open.Add( which ); else open.Remove( which ); }
        return now;
    }
    // a slider for the usual ones , and you can type any number you like
    public static float NoLimit( GUIContent what , float v , float usual )
    {
        using ( new EditorGUILayout.HorizontalScope() ) {
            EditorGUILayout.PrefixLabel( what );
            v = GUILayout.HorizontalSlider( v , 0f , Mathf.Max( usual , v ) , GUILayout.MinWidth( 60 ) );
            return Mathf.Max( 0f , EditorGUILayout.FloatField( v , GUILayout.Width( 50 ) ) );
        }
    }
    public static float SizeRandomness( float v ) => NoLimit( new GUIContent( "Size randomness" , "0 = as it is. 1 = from half as big to twice , 2 = from a quarter to four times. Type any number" ) , v , 1f );
    public static bool IsOpen( string which ) => open.Contains( which );

    public static bool Growing( PlantSO plant , ref bool own , ref Growing growing )
    {
        if ( plant == null ) return false;
        Growing g = own ? growing : plant.Grows();
        bool    reset = false;
        EditorGUI.BeginChangeCheck();
        using ( new EditorGUI.IndentLevelScope() ) {
            float S( string name , string tip , float v , float from , float to ) => EditorGUILayout.Slider( new GUIContent( name , tip ) , v , from , to );
            g.selfClumpiness = S( "Self clumpiness" , "0 = they don't care about each other. 1 = tight clumps of this one kind , with room between" , g.selfClumpiness , 0f , 1f );
            using ( new EditorGUI.DisabledScope( g.selfClumpiness <= 0f ) ) g.clumpSize = S( "Clump size" , "How much ground one clump gathers from: about as far as it is from one to the next" , g.clumpSize , 1f , 25f );
            g.noiseDensity   = S( "Noise density" , "0 = the same everywhere. 1 = only in drifts , with bare ground between" , g.noiseDensity , 0f , 1f );
            using ( new EditorGUI.DisabledScope( g.noiseDensity <= 0f ) ) g.noiseSize = S( "Noise size" , "How big a drift is , in units" , g.noiseSize , 4f , 200f );
            g.steepest       = S( "Steepest" , "Doesn't grow on ground steeper than this many degrees" , g.steepest , 0f , 90f );
            g.wantsFlat      = S( "Wants flat" , "0 = any slope up to the steepest is as good. 1 = nearly all of them on flat ground" , g.wantsFlat , 0f , 1f );
            g.matchNormal    = S( "Match normal" , "0 = straight up whatever the ground does , 1 = square to the slope" , g.matchNormal , 0f , 1f );
            g.upNoise        = S( "Up noise" , "Each one tips over a bit its own way. 1 = up to 45 degrees" , g.upNoise , 0f , 1f );
            g.verticalOffset = S( "Vertical offset" , "Up out of the ground , or down into it , in units , for a middle sized one. Bigger ones more , smaller ones less" , g.verticalOffset , -5f , 5f );
            g.sizeNoise      = SizeRandomness( g.sizeNoise );
        }
        bool changed = EditorGUI.EndChangeCheck();
        using ( new EditorGUILayout.HorizontalScope() ) {
            GUILayout.Space( 18 );
            GUILayout.Label( own ? "Its own numbers , only here" : "As the plant itself says" , EditorStyles.miniLabel );
            GUILayout.FlexibleSpace();
            if ( own && GUILayout.Button( new GUIContent( "As the plant says" , "Forget the numbers it has here" ) , EditorStyles.miniButton ) ) reset = true;
            if ( GUILayout.Button( new GUIContent( "The plant" , "Open the plant itself , to change it everywhere" ) , EditorStyles.miniButton ) ) Selection.activeObject = plant;
        }
        if ( !changed && !reset ) return false;
        own = !reset; growing = g;
        return true;
    }

    public static void Mix( PaintedPlants p , int brush )
    {
        using ( new EditorGUILayout.VerticalScope( EditorStyles.helpBox ) ) {
            if ( p.names == null || p.names.Length < 8 ) System.Array.Resize( ref p.names , 8 );
            EditorGUI.BeginChangeCheck();
            string name = brush < 8 ? EditorGUILayout.DelayedTextField( "This mix" , Name( p , brush ) ) : ""; if ( brush >= 8 ) EditorGUILayout.LabelField( "What grows here" , EditorStyles.boldLabel );
            if ( EditorGUI.EndChangeCheck() && brush < 8 ) { Undo.RecordObject( p , "Plant mix" ); p.names[brush] = name.Trim(); Dirty( p ); }
            EditorGUI.BeginChangeCheck();
            float dense = NoLimit( new GUIContent( "Mix density" , "All of this mix at once , everywhere it's painted. Over 1 = thicker than its plants' own amounts. The brush's Density is a share of this." ) , p.Density( brush ) , 4f );
            if ( EditorGUI.EndChangeCheck() ) {
                Undo.RecordObject( p , "Plant mix density" );
                int had = p.density == null ? 0 : p.density.Length;
                int all = brush < 8 ? 8 : 16; if ( had < all ) { System.Array.Resize( ref p.density , all ); for ( int i = had; i < all; i++ ) p.density[i] = 1f; }
                p.density[brush] = Mathf.Round( dense * 100f ) / 100f;
                Dirty( p );
            }

            for ( int i = 0; i < p.plants.Count; i++ ) {
                PaintedPlants.Row r = p.plants[i];
                if ( r.made || r.brush != brush ) continue;
                using ( new EditorGUILayout.HorizontalScope() ) {
                    EditorGUI.BeginChangeCheck();
                    var   plant  = (PlantSO)EditorGUILayout.ObjectField( r.plant , typeof( PlantSO ) , false , GUILayout.MinWidth( 90 ) );
                    float amount = GUILayout.HorizontalSlider( r.amount , 0f , Mathf.Max( 3f , r.amount ) , GUILayout.MinWidth( 60 ) );
                    amount = EditorGUILayout.FloatField( amount , GUILayout.Width( 38 ) );
                    bool feeds = r.feeds;
                    if ( r.plant != null && r.plant.feeds != PlantFood.Nothing )
                        feeds = GUILayout.Toggle( feeds , new GUIContent( r.plant.feeds.ToString().ToLowerInvariant() , "Birds come here for its " + r.plant.feeds.ToString().ToLowerInvariant() + "." ) , GUILayout.Width( 62 ) );
                    else GUILayout.Space( 66 );
                    Opens( "mix " + brush + " " + i );
                    bool gone = GUILayout.Button( "x" , GUILayout.Width( 22 ) );
                    if ( EditorGUI.EndChangeCheck() || gone ) {
                        Undo.RecordObject( p , "Plant mix" );
                        r.plant  = plant;
                        r.amount = Mathf.Max( 0f , Mathf.Round( amount * 100f ) / 100f );
                        r.feeds  = feeds;
                        if ( gone ) p.plants.RemoveAt( i );
                        Dirty( p );
                        if ( gone ) GUIUtility.ExitGUI();
                    }
                }
                bool own = r.own; Growing how = r.growing;
                if ( IsOpen( "mix " + brush + " " + i ) && Growing( r.plant , ref own , ref how ) ) { Undo.RecordObject( p , "How it grows" ); r.own = own; r.growing = how; Dirty( p ); }
            }
            if ( GUILayout.Button( "Add a tree , shrub , flower or grass" ) ) {
                var menu = new GenericMenu();
                menu.AddItem( new GUIContent( "From any model..." ) , false , () => PlantMaker.Open( k => {
                    if ( p == null ) return;
                    Undo.RecordObject( p , "Plant mix" );
                    p.plants.Add( new PaintedPlants.Row { plant = k , brush = brush , amount = 1f , feeds = false } );
                    Dirty( p );
                } ) );
                menu.AddSeparator( "" );
                foreach ( PlantSO k in All() ) {
                    PlantSO pick = k;
                    menu.AddItem( new GUIContent( k.name ) , false , () => {
                        Undo.RecordObject( p , "Plant mix" );
                        p.plants.Add( new PaintedPlants.Row { plant = pick , brush = brush , amount = 1f , feeds = pick.feeds == PlantFood.Nectar } );
                        Dirty( p );
                    } );
                }
                menu.ShowAsContext();
            }
        }
    }
}

[CustomEditor( typeof( PaintedPlants ) )]
public class PaintedPlantsEditor : Editor
{
    static int open;

    public override void OnInspectorGUI()
    {
        PaintedPlants p = (PaintedPlants)target;
        var names = new List<string>( new string[8] );
        PlantsGUI.BrushNames( names );
        using ( new EditorGUILayout.HorizontalScope() ) {
            open = EditorGUILayout.Popup( open , names.ToArray() );
            using ( new EditorGUI.DisabledScope( Application.isPlaying ) )
                if ( GUILayout.Button( "Paint" , GUILayout.Width( 60 ) ) ) TerrainPaintToolWindow.OpenPlants( open );
        }
        PlantsGUI.Mix( p , open );
        GUILayout.Space( 6 );
        serializedObject.Update();
        EditorGUI.BeginChangeCheck();
        foreach ( string n in new[] { "amount" , "bends" , "howFar" , "shadows" , "work" , "island" , "sea" , "seed" } ) EditorGUILayout.PropertyField( serializedObject.FindProperty( n ) );
        if ( EditorGUI.EndChangeCheck() ) { serializedObject.ApplyModifiedProperties(); SceneView.RepaintAll(); }
        EditorGUILayout.HelpBox( p.Drawn.ToString( "N0" ) + " plants in view , " + p.Triangles.ToString( "N0" ) + " triangles in " + p.Calls + " draws\n" + p.Kept.ToString( "N0" ) + " grown round you" , MessageType.None );
        if ( Application.isPlaying ) Repaint();
    }
}
}
