using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/*

    Builds the standard set of presets into Assets/GameStatePresets.
    Runs automatically the first time the presets window opens with no presets,
    or from the "Regenerate Defaults" button in that window.

*/
public static class GameStatePresetDefaults
{
    public const string Folder = "Assets/GameStatePresets";

    // Ether completes an island when crystals > crystalsNeededForIslandCompletion (1000 in BaseScene)
    private const int CompletedCrystals = 1001;

    // Islands whose tutorial teaches magnetize (see DesertIsland / IslandIsland TutorialStateManagers)
    private static readonly int[] MagnetizeIslands = { 2 , 4 };


    public static void RegenerateWithPrompt()
    {
        if ( EditorUtility.DisplayDialog( "Regenerate default presets?" ,
                "This resets the built-in presets in " + Folder + " to their original values. Your own custom presets are left alone." ,
                "Regenerate" , "Cancel" ) ) {
            CreateAll();
        }
    }


    public static void CreateAll()
    {
        if ( !AssetDatabase.IsValidFolder( Folder ) ) {
            AssetDatabase.CreateFolder( "Assets" , Path.GetFileName( Folder ) );
        }

        Make( "00 VERY BEGINNING" , 0 ,
            "Brand new save. Tutorial island, nothing learned." ,
            p =>
            {
                p.scene = GameStatePreset.GameScene.TutorialIsland;
            } );

        Make( "01 FLYING TUTORIAL COMPLETE" , 1 ,
            "Flight learned, spawns at the wind tunnel (TunnelStart) where the take off / ping tutorials begin." ,
            p =>
            {
                PostFlying( p );
                p.scene = GameStatePreset.GameScene.TutorialIsland;
                p.spawnMode = GameStatePreset.SpawnMode.AtObjectNamed;
                p.spawnObjectName = "TunnelStart";
            } );

        Make( "01b COLLECT TUTORIAL COMPLETE" , 1 ,
            "All start crystals collected (ping / collect tutorial done) on Tutorial Island, portal to the Ether open. Spawns at the portal." ,
            p =>
            {
                p.fullBody = true; // ( every start crystal collected )
                PostFlying( p );
                p.abilities.hasLearnedPing = true;
                p.abilities.hasLearnedTakeOff = true;
                p.scene = GameStatePreset.GameScene.TutorialIsland;
                p.spawnMode = GameStatePreset.SpawnMode.AtPortal;
                p.portalIndex = 0;
            } );

        Make( "02 Ether Tutorial Step 1 - Walking" , 2 ,
            "Tutorial island done, first arrival in the Ether. Plays the post tutorial island cut scene, then the walking tutorial." ,
            p =>
            {
                PostTutorialIsland( p );
                p.scene = GameStatePreset.GameScene.TheEther;
            } );

        Make( "03 Ether Tutorial Step 2 - Walking Done" , 3 ,
            "Walking learned in the Ether, all island portals available, no islands done yet." ,
            p =>
            {
                PostWalking( p );
                p.scene = GameStatePreset.GameScene.TheEther;
            } );

        for ( int i = 0; i < GameStatePreset.NumIslands; i++ ) {
            int island = i;
            string islandName = GameStatePreset.IslandNames[island];
            var islandScene = GameStatePreset.SceneForIsland( island );

            Make( $"{10 + island} {islandName} - First Visit" , 10 + island ,
                $"Ether tutorial done, first time arriving on {islandName} ({islandScene}). No islands completed." ,
                p =>
                {
                    PostWalking( p );
                    p.scene = islandScene;
                    ArriveThroughPortal( p );
                } );

            Make( $"{20 + island} {islandName} - Complete" , 20 + island ,
                $"On {islandName} ({islandScene}) with it already completed ({CompletedCrystals} crystals). Other islands untouched." ,
                p =>
                {
                    PostWalking( p );
                    p.scene = islandScene;
                    ArriveThroughPortal( p );
                    p.islandsCompleted[island] = true;
                    p.crystalsCollectedPerIsland[island] = CompletedCrystals;

                    if ( Array.IndexOf( MagnetizeIslands , island ) >= 0 ) {
                        p.abilities.hasLearnedMagnetize = true;
                    }
                } );
        }

        Make( "30 WHOLE GAME COMPLETE" , 30 ,
            "Every island complete, game finished, everything learned. In the Ether." ,
            p =>
            {
                PostWalking( p );
                p.abilities.SetAll( true );
                p.scene = GameStatePreset.GameScene.TheEther;
                p.gameFinished = true;
                p.islandDiscovered = true;

                for ( int i = 0; i < GameStatePreset.NumIslands; i++ ) {
                    p.islandsCompleted[i] = true;
                    p.crystalsCollectedPerIsland[i] = CompletedCrystals;
                }
            } );

        Make( "40 Activity Prefab Workspace" , 40 ,
            "Activity workspace scene with every ability unlocked." ,
            p =>
            {
                PostWalking( p );
                p.abilities.SetAll( true );
                p.scene = GameStatePreset.GameScene.ActivityPrefabWorkspace;
            } );

        Make( "41 Bird Prefab Workspace" , 41 ,
            "Bird workspace scene with every ability unlocked." ,
            p =>
            {
                PostWalking( p );
                p.abilities.SetAll( true );
                p.scene = GameStatePreset.GameScene.BirdPrefabWorkspace;
            } );

        Make( "42 New Birds Test" , 42 ,
            "The living birds on their island , with every ability unlocked." ,
            p =>
            {
                PostWalking( p );
                p.abilities.SetAll( true );
                p.scene = GameStatePreset.GameScene.NewBirdsTest;
            } );

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }


    // Same as coming in from an Ether portal (biome 0 / quest 0): spawn at the island's one portal + fly-in
    private static void ArriveThroughPortal( GameStatePreset p )
    {
        p.spawnMode = GameStatePreset.SpawnMode.AtPortal;
        p.portalIndex = 0;
        p.currentBiomeID = 0;
        p.currentQuestID = 0;
    }

    private static void PostFlying( GameStatePreset p )
    {
        p.gameStarted = true;
        p.abilities.hasLearnedFlight = true;
        p.abilities.ping = true;
        p.abilities.takeOff = true;
    }

    private static void PostTutorialIsland( GameStatePreset p )
    {
        PostFlying( p );
        p.tutorialFinished = true;
        p.tutorialIslandFinished = true;
        p.abilities.hasLearnedPing = true;
        p.abilities.hasLearnedTakeOff = true;
    }

    private static void PostWalking( GameStatePreset p )
    {
        PostTutorialIsland( p );
        p.abilities.hasLearnedWalk = true;
    }


    // Creates the asset, or resets an existing one in place so references / GUIDs survive
    private static void Make( string name , int order , string description , Action<GameStatePreset> configure )
    {
        var fresh = ScriptableObject.CreateInstance<GameStatePreset>();
        fresh.sortOrder = order;
        fresh.description = description;
        configure( fresh );

        string path = $"{Folder}/{name}.asset";
        var existing = AssetDatabase.LoadAssetAtPath<GameStatePreset>( path );

        if ( existing != null ) {
            EditorUtility.CopySerialized( fresh , existing );
            existing.name = name;
            EditorUtility.SetDirty( existing );
            UnityEngine.Object.DestroyImmediate( fresh );
        } else {
            fresh.name = name;
            AssetDatabase.CreateAsset( fresh , path );
        }
    }
}
