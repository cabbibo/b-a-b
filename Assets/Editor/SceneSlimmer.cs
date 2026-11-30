using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;


/*
 *
 * One-off clean up for the junk runtime scripts were saving into the scenes :
 *
 *   - TerrainPainter textures (~117 MB in every island)
 *   - SkyboxUpdater's reflection cubemap (134 MB in TheEther and BaseScene, 2 MB per island)
 *   - AudioPlayer's pooled sources (106,600 GameObjects in BaseScene, 200 in God.prefab)
 *
 * The scripts no longer save any of that, so re-saving each scene drops what's already in
 * there. Opens every scene under FINAL_SCENES on its own, re-saves it, then puts your open
 * scenes back.
 *
 */
public static class SceneSlimmer
{
    const string SceneFolder = "Assets/Scenes/FINAL_SCENES";
    const string GodPrefab   = "Assets/Resources/Prefabs/God.prefab";


    [MenuItem( "Tools/Wren/Slim Scenes (strip saved runtime junk)" )]
    public static void Run()
    {
        var guids = AssetDatabase.FindAssets( "t:Scene" , new[] { SceneFolder } );
        var paths = new List<string>();

        foreach ( var g in guids ) {
            paths.Add( AssetDatabase.GUIDToAssetPath( g ) );
        }

        if ( !EditorUtility.DisplayDialog( "Slim Scenes" ,
                 "Re-save " + paths.Count + " scenes under " + SceneFolder + " and God.prefab, dropping the textures, " +
                 "cubemaps and pooled AudioSources that runtime scripts saved into them.\n\n" +
                 "Big scenes take a while to open. Commit first if you want an easy undo." ,
                 "Slim them" , "Cancel" ) ) {
            return;
        }

        if ( !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() ) {
            return;
        }

        var setup = EditorSceneManager.GetSceneManagerSetup();

        try {
            SlimGodPrefab();

            for ( int i = 0; i < paths.Count; i++ ) {
                if ( EditorUtility.DisplayCancelableProgressBar( "Slim Scenes" , paths[i] , (float)i / paths.Count ) ) {
                    break;
                }

                long before = FileSize( paths[i] );

                var scene = EditorSceneManager.OpenScene( paths[i] , OpenSceneMode.Single );

                // a runtime cubemap stuck in the lighting settings (not a real asset)
                if ( RenderSettings.customReflection != null && !EditorUtility.IsPersistent( RenderSettings.customReflection ) ) {
                    RenderSettings.customReflection = null;
                }

                EditorSceneManager.MarkSceneDirty( scene );
                EditorSceneManager.SaveScene( scene );

                Debug.Log( "[SceneSlimmer] " + paths[i] + " : " + Mb( before ) + " -> " + Mb( FileSize( paths[i] ) ) );
            }
        }
        finally {
            EditorUtility.ClearProgressBar();

            if ( setup != null && setup.Length > 0 ) {
                EditorSceneManager.RestoreSceneManagerSetup( setup );
            }
        }
    }


    // the God prefab's own saved set of pooled AudioSources
    static void SlimGodPrefab()
    {
        var root = PrefabUtility.LoadPrefabContents( GodPrefab );
        int removed = 0;

        try {
            foreach ( var player in root.GetComponentsInChildren<AudioPlayer>( true ) ) {
                if ( player.sourceHolder == null ) continue;

                Transform holder = player.sourceHolder.transform;

                for ( int i = holder.childCount - 1; i >= 0; i-- ) {
                    GameObject child = holder.GetChild( i ).gameObject;

                    if ( child.name != "New Game Object" && child.name != "Pooled AudioSource" ) continue;
                    if ( child.transform.childCount != 0 ) continue;
                    if ( child.GetComponents<Component>().Length != 2 || child.GetComponent<AudioSource>() == null ) continue;

                    Object.DestroyImmediate( child );
                    removed++;
                }
            }

            if ( removed > 0 ) {
                PrefabUtility.SaveAsPrefabAsset( root , GodPrefab );
            }
        }
        finally {
            PrefabUtility.UnloadPrefabContents( root );
        }

        Debug.Log( "[SceneSlimmer] God.prefab : removed " + removed + " saved pooled AudioSources" );
    }


    static long FileSize( string assetPath )
    {
        var f = new System.IO.FileInfo( assetPath );
        return f.Exists ? f.Length : 0;
    }

    static string Mb( long bytes )
    {
        return ( bytes / 1048576f ).ToString( "0.0" ) + " MB";
    }
}
