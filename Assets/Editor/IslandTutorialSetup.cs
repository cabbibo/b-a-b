using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;

/*

    Bird Island > State > Add Ability Tutorial To Open Island

    For every open island scene : adds an "Ability Tutorial" object (IslandTutorialStateManager
    + AbilityTutorial) under the island's Scene object, sets the ability from the scene name,
    and hooks the manager's Initialize into the Scene's OnLoadEvent. Islands that already have
    one get repaired instead (hooked up, right ability, uses > 0). Undo-able; save the scene afterwards.

*/
public static class IslandTutorialSetup
{
    // scene name -> what that island teaches
    static readonly Dictionary<string , WrenCanDo.Ability> IslandAbility = new Dictionary<string , WrenCanDo.Ability>
    {
        { "MountainIsland" , WrenCanDo.Ability.Disintegrate } ,
        { "DesertIsland" , WrenCanDo.Ability.Boost } , // shipwreck
        { "CanyonIsland" , WrenCanDo.Ability.Rewind } , // temple
        { "TreeIsland" , WrenCanDo.Ability.Hover } , // forest / treehouse
        { "IslandIsland" , WrenCanDo.Ability.Magnetize } , // lighthouse
        { "CaveIsland" , WrenCanDo.Ability.PlaceBeacon } ,
        { "ValleyIsland" , WrenCanDo.Ability.Targeting } ,
    };


    [MenuItem( "Bird Island/State/Add Ability Tutorial To Open Island" )]
    static void AddToOpenIslands()
    {
        int added = 0;

        for ( int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++ ) {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt( i );

            if ( !scene.isLoaded || !IslandAbility.TryGetValue( scene.name , out var ability ) ) {
                continue;
            }

            var roots = scene.GetRootGameObjects();
            var island = roots.Length > 0 ? roots[0].GetComponent<WrenUtils.Scene>() : null;

            if ( island == null ) {
                Debug.LogWarning( $"[IslandTutorialSetup] {scene.name} : the top object has no Scene component, skipped" );
                continue;
            }

            var existing = island.GetComponentInChildren<IslandTutorialStateManager>( true );

            if ( existing != null ) {
                Repair( island , existing , ability );
                added++;
                continue;
            }

            var go = new GameObject( "Ability Tutorial (" + ability + ")" );
            Undo.RegisterCreatedObjectUndo( go , "Add Ability Tutorial" );
            go.transform.SetParent( island.transform , false );

            var tutorial = go.AddComponent<AbilityTutorial>();
            var manager = go.AddComponent<IslandTutorialStateManager>();

            tutorial.ability = ability;
            tutorial.stateManager = manager;
            manager.tutorial = tutorial;

            Undo.RecordObject( island , "Add Ability Tutorial" );
            UnityEventTools.AddVoidPersistentListener( island.OnLoadEvent , manager.Initialize );

            EditorSceneManager.MarkSceneDirty( scene );
            Selection.activeGameObject = go;
            added++;

            Debug.Log( $"[IslandTutorialSetup] {scene.name} : added the {ability} tutorial. Save the scene." , go );
        }

        if ( added == 0 ) {
            Debug.Log( "[IslandTutorialSetup] Nothing added : open an island scene (Mountain, Desert, Canyon, Tree, IslandIsland, Cave, Valley)." );
        }
    }


    // an island that already has a manager (e.g. the Lighthouse's older one) : make sure it runs
    static void Repair( WrenUtils.Scene island , IslandTutorialStateManager manager , WrenCanDo.Ability ability )
    {
        var tutorial = manager.tutorial != null ? manager.tutorial : ( manager as IslandIslandTutorialStateManager )?.magnetizeTutorial;

        if ( tutorial == null ) {
            Debug.LogWarning( $"[IslandTutorialSetup] {island.gameObject.scene.name} : {manager.name} has no tutorial, set one" , manager );
            return;
        }

        Undo.RecordObjects( new Object[] { island , manager , tutorial } , "Repair Ability Tutorial" );

        manager.tutorial = tutorial;
        tutorial.stateManager = manager;
        tutorial.ability = ability;

        if ( tutorial.usesToComplete < 1 ) {
            tutorial.usesToComplete = 3;
        }

        bool hooked = false;

        for ( int i = 0; i < island.OnLoadEvent.GetPersistentEventCount(); i++ ) {
            if ( island.OnLoadEvent.GetPersistentTarget( i ) == manager && island.OnLoadEvent.GetPersistentMethodName( i ) == "Initialize" ) {
                hooked = true;
            }
        }

        if ( !hooked ) {
            UnityEventTools.AddVoidPersistentListener( island.OnLoadEvent , manager.Initialize );
        }

        EditorUtility.SetDirty( island );
        EditorUtility.SetDirty( manager );
        EditorUtility.SetDirty( tutorial );
        EditorSceneManager.MarkSceneDirty( island.gameObject.scene );
        Selection.activeGameObject = manager.gameObject;

        Debug.Log( $"[IslandTutorialSetup] {island.gameObject.scene.name} : repaired the {ability} tutorial" +
                   ( hooked ? "" : " (hooked it to the island's On Load Event)" ) + ". Save the scene." , manager );
    }
}
