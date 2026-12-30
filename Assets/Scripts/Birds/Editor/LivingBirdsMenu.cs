using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LivingBirds
{
// Bird Island > Birds. Making birds , and putting them in a scene.
public static class LivingBirdsMenu
{
    const string FOLDER = "Assets/Resources/DesignConfigs/LivingBirds";

    public static List<LivingBirdSO> All()
    {
        return AssetDatabase.FindAssets( "t:LivingBirdSO" ).Select( g => AssetDatabase.LoadAssetAtPath<LivingBirdSO>( AssetDatabase.GUIDToAssetPath( g ) ) )
                            .Where( b => b != null ).OrderBy( b => b.kind.wingspan ).ToList();
    }

    [MenuItem( "Bird Island/Birds/Put living birds in this scene" )]
    static void Put()
    {
        Birdscape b = Object.FindObjectOfType<Birdscape>();
        if ( b == null ) {
            var go = new GameObject( "Living birds" );
            Undo.RegisterCreatedObjectUndo( go , "Living birds" );
            b = go.AddComponent<Birdscape>();
            Terrain t = Terrain.activeTerrain;
            if ( t != null ) {
                b.terrain = t;
                go.transform.position = t.transform.position + Vector3.Scale( t.terrainData.size , new Vector3( .5f , 0f , .5f ) );
                b.reach   = Mathf.Min( 300f , t.terrainData.size.x * .5f );
            }
            foreach ( LivingBirdSO bird in All() ) b.birds.Add( new Birdscape.Living { bird = bird , howMany = HowMany( bird.kind ) } );
            EditorSceneManager.MarkSceneDirty( go.scene );
        }
        Selection.activeGameObject = b.gameObject;
        EditorGUIUtility.PingObject( b );
    }

    public static int HowMany( BirdKind k )
    {
        switch ( k.company ) {
            case Company.Murmuration: return 40;
            case Company.Crowd:       return 16;
            case Company.Line:        return 9;
            case Company.Loose:       return 6;
            case Company.Pair:        return 4;
            default:                  return k.wingspan < 1f ? 10 : 3;
        }
    }

    [MenuItem( "Bird Island/Birds/Make the starter birds again" )]
    static void Starters()
    {
        Directory.CreateDirectory( FOLDER );
        foreach ( BirdKind k in BirdKinds.Starters() ) {
            string path = FOLDER + "/" + k.name + ".asset";
            if ( AssetDatabase.LoadAssetAtPath<LivingBirdSO>( path ) != null ) continue;     // yours stay as you left them
            LivingBirdSO b = ScriptableObject.CreateInstance<LivingBirdSO>();
            b.kind = k;
            AssetDatabase.CreateAsset( b , path );
        }
        AssetDatabase.SaveAssets();
        EditorUtility.FocusProjectWindow();
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<Object>( FOLDER );
    }

    public static LivingBirdSO Copy( LivingBirdSO from )
    {
        string path = AssetDatabase.GenerateUniqueAssetPath( FOLDER + "/" + from.kind.name + " cousin.asset" );
        LivingBirdSO b = Object.Instantiate( from );
        b.kind.name = from.kind.name + " cousin";
        Directory.CreateDirectory( FOLDER );
        AssetDatabase.CreateAsset( b , path );
        AssetDatabase.SaveAssets();
        Selection.activeObject = b;
        return b;
    }
}

// The toolbar's "Open Scene" can only play scenes that are ticked in Build Settings, so tick this one , once.
// ( The Steam demo picks its own scenes and leaves it out. )
[InitializeOnLoad]
public static class NewBirdsTestScene
{
    const string PATH = "Assets/Scenes/USEFUL_SCENES/new birds test.unity";

    static NewBirdsTestScene() { EditorApplication.delayCall += Tick; }

    static void Tick()
    {
        if ( Application.isPlaying || !File.Exists( PATH ) || EditorBuildSettings.scenes.Any( s => s.path == PATH ) ) return;
        EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append( new EditorBuildSettingsScene( PATH , true ) ).ToArray();
        Debug.Log( "[Living birds] added \"new birds test\" to Build Settings , so it can be played with the wren." );
    }
}

[CustomEditor( typeof( LivingBirdSO ) )]
public class LivingBirdSOEditor : Editor
{
    public override void OnInspectorGUI()
    {
        LivingBirdSO b = (LivingBirdSO)target;
        serializedObject.Update();

        EditorGUILayout.HelpBox( InWords( b.kind ) , MessageType.None );

        EditorGUILayout.PropertyField( serializedObject.FindProperty( "body" ) );
        SerializedProperty p = serializedObject.FindProperty( "kind" ) , end = p.GetEndProperty();
        p.NextVisible( true );
        while ( !SerializedProperty.EqualContents( p , end ) ) { EditorGUILayout.PropertyField( p , true ); if ( !p.NextVisible( false ) ) break; }
        foreach ( string n in new[] { "crystals" , "crystalsForFollowingHome" , "crystalType" , "fullness" } ) EditorGUILayout.PropertyField( serializedObject.FindProperty( n ) );
        serializedObject.ApplyModifiedProperties();

        GUILayout.Space( 8 );
        if ( GUILayout.Button( "Make another like this" ) ) LivingBirdsMenu.Copy( b );
        Birdscape s = FindObjectOfType<Birdscape>();
        if ( s == null ) return;
        if ( GUILayout.Button( Application.isPlaying ? "Release one now" : "Add to " + s.gameObject.scene.name ) ) {
            Birdscape.Living l = s.birds.Find( q => q.bird == b );
            if ( l == null ) {
                Undo.RecordObject( s , "Add bird" );
                l = new Birdscape.Living { bird = b , howMany = LivingBirdsMenu.HowMany( b.kind ) };
                s.birds.Add( l );
                EditorUtility.SetDirty( s );
            }
            if ( Application.isPlaying ) s.Release( l , 1 );
        }
    }

    // the numbers , read back to you as a bird
    static string InWords( BirdKind k )
    {
        var eats = new List<string>();
        if ( ( k.eats & Food.SipFlowers ) != 0 )      eats.Add( "drinks from flowers" );
        if ( ( k.eats & Food.PeckGround ) != 0 )      eats.Add( "pecks the ground" );
        if ( ( k.eats & Food.WadeShallows ) != 0 )    eats.Add( "wades in the shallows" );
        if ( ( k.eats & Food.CatchInsects ) != 0 )    eats.Add( "catches insects in the air" );
        if ( ( k.eats & Food.PounceOnMeadow ) != 0 )  eats.Add( "hunts low over the meadow" );
        if ( ( k.eats & Food.ScavengeCarrion ) != 0 ) eats.Add( "looks for dead things" );
        if ( ( k.eats & Food.DiveForFish ) != 0 )     eats.Add( k.hovers ? "hangs over the water and drops on fish" : "dives for fish" );
        if ( ( k.eats & Food.HuntBirds ) != 0 )       eats.Add( "falls on other birds" );
        if ( ( k.eats & Food.PickTrees ) != 0 )       eats.Add( "eats in the trees" );
        if ( ( k.eats & Food.ClimbTrunks ) != 0 )     eats.Add( "hammers at trunks" );
        if ( ( k.eats & Food.DabbleWater ) != 0 )     eats.Add( "feeds on the water" );
        if ( eats.Count == 0 )                        eats.Add( "never eats , and wants company" );
        var ways = new List<string>();
        if ( k.jerk > .3f )   ways.Add( k.jerk > .8f ? "frantic" : "jumpy" );
        if ( k.bounce > .5f ) ways.Add( "bounces along" );
        if ( k.glide > .4f )  ways.Add( "hardly flaps" );
        if ( k.walks > .5f )  ways.Add( "would rather walk" );
        if ( k.burst > .6f )  ways.Add( "goes up like a firework" );
        if ( k.still > .6f )  ways.Add( "sits very still" );
        if ( k.dance > 0f )   ways.Add( "dances" );
        if ( k.fan > 0f )     ways.Add( "fans its tail" );
        if ( k.restsOn == 0 ) ways.Add( "never comes down" );
        string with = k.company == Company.Alone ? "Keeps to itself." : k.company == Company.Loose ? "Likes a few others about." : k.company == Company.Murmuration ? "Pours about in a big flock."
                    : k.company == Company.Line ? "Flies in a V." : k.company == Company.Pair ? "Always two of them." : "Stands about in a crowd.";
        string you  = "Lets you within " + k.nerve.ToString( "0" ) + " , then keeps ahead for " + k.breath.ToString( "0" ) + " seconds."
                    + ( k.nosy > .6f ? " Comes to you when it's bored." : "" ) + ( k.dodge > .7f ? " Jinks at the last moment." : "" );
        return k.name + " " + string.Join( " , " , eats ) + " every " + k.hungryAfter.ToString( "0" ) + " seconds or so. " + with
             + ( ways.Count > 0 ? " It " + ( ways[0].StartsWith( "f" ) && k.jerk > .8f || ways[0] == "jumpy" ? "is " : "" ) + string.Join( " , " , ways ) + "." : "" ) + "\n" + you;
    }
}

[CustomEditor( typeof( Birdscape ) )]
public class BirdscapeEditor : Editor
{
    string found;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        Birdscape b = (Birdscape)target;
        GUILayout.Space( 8 );

        if ( !Application.isPlaying && GUILayout.Button( "What does this land offer?" ) ) {
            b.ReadLand();
            found = b.Land == null ? "No terrain here." : string.Join( "\n" , b.Land.places.GroupBy( p => p.offer ).OrderByDescending( g => g.Count() ).Select( g => g.Count() + "  " + ObjectNames.NicifyVariableName( g.Key.ToString() ) ) );
            // kinds that would go hungry here
            if ( b.Land != null ) foreach ( Birdscape.Living l in b.birds ) if ( l.bird != null && !Feeds( b.Land , l.bird.kind ) ) found += "\n\nNothing here for a " + l.bird.kind.name + " to eat.";
            SceneView.RepaintAll();
        }
        if ( !string.IsNullOrEmpty( found ) ) EditorGUILayout.HelpBox( found , MessageType.None );
        if ( Application.isPlaying && b.Land != null ) { EditorGUILayout.HelpBox( ( b.who == Birdscape.Who.TheOlderBirds || b.New == null || b.New.garden == null ? b.all.Count + " birds" : b.New.garden.homes.Sum( h => h.Many ) + " crystal birds" ) , MessageType.None ); Repaint(); }
    }

    static bool Feeds( BirdLand land , BirdKind k )
    {
        bool Has( Offer o ) => land.places.Exists( p => p.offer == o );
        return ( k.eats & Food.SipFlowers ) != 0 && Has( Offer.Flower ) || ( k.eats & ( Food.PeckGround | Food.PounceOnMeadow ) ) != 0 && Has( Offer.Ground )
            || ( k.eats & Food.WadeShallows ) != 0 && Has( Offer.Shallows ) || ( k.eats & Food.CatchInsects ) != 0 && Has( Offer.Insects ) || ( k.eats & Food.ScavengeCarrion ) != 0 && Has( Offer.Carrion );
    }
}
}
