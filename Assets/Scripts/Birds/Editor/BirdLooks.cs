using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LivingBirds
{
// Bird Island > Birds > Look. Twelve living birds can wear Wes's painted birds or the models they had before.
// Wes's are in Resources/DesignConfigs/BirdBodies/Wes: every stroke is one of Wes's own , same shape and colour , moved
// like a feather. The old presets are untouched , so this goes back and forth as often as you like.
public static class BirdLooks
{
    const string LIVING = "Assets/Resources/DesignConfigs/LivingBirds/" , BODIES = "Assets/Resources/DesignConfigs/BirdBodies/";
    const string WES = "Bird Island/Birds/Look: Wes's painted birds" , OLD = "Bird Island/Birds/Look: the old models" , SHOW = "Bird Island/Birds/Show all of Wes's birds here";

    // living bird , Wes's bird , the model it had
    static readonly string[,] _who = {
        { "Raven"       , "ScaleCrow"  , "Raven"     } ,
        { "Quetzal"     , "ForestBird" , "Quetzal"   } ,
        { "Macaw"       , "Green"      , "Macaw"     } ,
        { "Finch"       , "Red"        , "Finch"     } ,
        { "Peregrine"   , "Blue"       , "Peregrine" } ,
        { "Hummingbird" , "Yellow"     , "Ruby"      } ,
        { "Dove"        , "Sand"       , "Dove"      } ,
        { "Kestrel"     , "Brown"      , "Kestrel"   } ,
        { "Starling"    , "Grey"       , "Starling"  } ,
        { "Tern"        , "ReefBird"   , "Tern"      } ,
        { "Peacock"     , "LongGold"   , "Peacock"   } ,
        { "Albatross"   , "Gold"       , "Albatross" } ,
    };

    static BirdSpeciesSO Wes( int i ) { return AssetDatabase.LoadAssetAtPath<BirdSpeciesSO>( BODIES + "Wes/" + _who[i , 1] + ".asset" ); }
    static BirdSpeciesSO Old( int i ) { return AssetDatabase.LoadAssetAtPath<BirdSpeciesSO>( BODIES + _who[i , 2] + "/" + _who[i , 2] + ".asset" ); }
    static LivingBirdSO  Bird( int i ) { return AssetDatabase.LoadAssetAtPath<LivingBirdSO>( LIVING + _who[i , 0] + ".asset" ); }

    static void Wear( bool wes )
    {
        for ( int i = 0; i < _who.GetLength( 0 ); i++ ) {
            LivingBirdSO b = Bird( i );
            BirdSpeciesSO from = wes ? Old( i ) : Wes( i ) , to = wes ? Wes( i ) : Old( i );
            if ( b == null || to == null || b.body == to ) continue;
            if ( b.body != null && b.body != from ) continue;       // you gave it something else , that stays
            Undo.RecordObject( b , "Bird look" );
            b.body = to;
            EditorUtility.SetDirty( b );
        }
        AssetDatabase.SaveAssets();
    }

    static bool Wearing( bool wes )
    {
        int n = 0;
        for ( int i = 0; i < _who.GetLength( 0 ); i++ ) {
            LivingBirdSO b = Bird( i );
            if ( b != null && b.body != null && b.body == ( wes ? Wes( i ) : Old( i ) ) ) n++;
        }
        return n > _who.GetLength( 0 ) / 2;
    }

    // Change it before pressing Play: birds already flying keep the body they hatched with.
    [MenuItem( WES , false , 60 )] static void WearWes() { Wear( true ); }
    [MenuItem( OLD , false , 61 )] static void WearOld() { Wear( false ); }
    [MenuItem( WES , true )] static bool CanWes() { Menu.SetChecked( WES , Wearing( true ) );  return !Application.isPlaying; }
    [MenuItem( OLD , true )] static bool CanOld() { Menu.SetChecked( OLD , Wearing( false ) ); return !Application.isPlaying; }

    // All twelve in a row , flapping , gliding , hovering , and landing over and over. Press Play. Delete it when done.
    [MenuItem( SHOW , false , 62 )]
    static void Show()
    {
        var go = new GameObject( "Wes's birds" );
        Undo.RegisterCreatedObjectUndo( go , "Wes's birds" );
        if ( SceneView.lastActiveSceneView != null ) go.transform.position = SceneView.lastActiveSceneView.pivot;
        var p = go.AddComponent<BirdBodyPreview>();
        p.species = new BirdSpeciesSO[_who.GetLength( 0 )];
        for ( int i = 0; i < p.species.Length; i++ ) p.species[i] = Wes( i );
        EditorSceneManager.MarkSceneDirty( go.scene );
        Selection.activeGameObject = go;
        EditorGUIUtility.PingObject( go );
    }
}
}
