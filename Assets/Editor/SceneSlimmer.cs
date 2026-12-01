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
                 "cubemaps and pooled AudioSources that runtime scripts saved into them, and moving meshes made " +
                 "in the editor (crystal clusters etc) out of the scenes into Assets/Meshes/SceneMeshes.\n\n" +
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

                int moved = MoveSceneMeshesToAssets( scene );

                if ( moved > 0 ) {
                    Debug.Log( "[SceneSlimmer] " + paths[i] + " : moved " + moved + " meshes into " + MeshFolder( scene ) );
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


    /*
     * Meshes made in the editor (CrystalCluster's combined clusters, anything else built by a
     * script) live INSIDE the scene file as text, which Unity re-reads every time the scene
     * opens : TutorialIsland was 127 MB of them. Saved as .asset files they're the very same
     * meshes, but load from Unity's fast binary cache. Meshes marked DontSave (rebuilt at
     * runtime anyway) are left alone.
     */
    static int MoveSceneMeshesToAssets( UnityEngine.SceneManagement.Scene scene )
    {
        var meshes = new List<Mesh>();
        var names  = new Dictionary<Mesh , string>();

        foreach ( var root in scene.GetRootGameObjects() ) {
            foreach ( var f in root.GetComponentsInChildren<MeshFilter>( true ) ) {
                Collect( f.sharedMesh , f.gameObject.name , meshes , names );
            }

            foreach ( var c in root.GetComponentsInChildren<MeshCollider>( true ) ) {
                Collect( c.sharedMesh , c.gameObject.name , meshes , names );
            }
        }

        if ( meshes.Count == 0 ) {
            return 0;
        }

        string folder = MeshFolder( scene );
        EnsureFolder( folder );

        AssetDatabase.StartAssetEditing();

        try {
            for ( int i = 0; i < meshes.Count; i++ ) {
                string safe = string.Join( "_" , names[meshes[i]].Split( System.IO.Path.GetInvalidFileNameChars() ) );
                string path = AssetDatabase.GenerateUniqueAssetPath( folder + "/" + safe + ".asset" );

                // the same object becomes the asset, so everything pointing at it still does
                AssetDatabase.CreateAsset( meshes[i] , path );
            }
        }
        finally {
            AssetDatabase.StopAssetEditing();
        }

        AssetDatabase.SaveAssets();
        return meshes.Count;
    }

    static void Collect( Mesh m , string owner , List<Mesh> meshes , Dictionary<Mesh , string> names )
    {
        if ( m == null || names.ContainsKey( m ) ) return;
        if ( EditorUtility.IsPersistent( m ) ) return;                    // already an asset
        if ( ( m.hideFlags & HideFlags.DontSave ) != 0 ) return;          // rebuilt at runtime

        meshes.Add( m );
        names[m] = string.IsNullOrEmpty( m.name ) ? owner : m.name;
    }

    static string MeshFolder( UnityEngine.SceneManagement.Scene scene )
    {
        return "Assets/Meshes/SceneMeshes/" + scene.name;
    }

    static void EnsureFolder( string folder )
    {
        string[] parts = folder.Split( '/' );
        string   now   = parts[0];

        for ( int i = 1; i < parts.Length; i++ ) {
            string next = now + "/" + parts[i];

            if ( !AssetDatabase.IsValidFolder( next ) ) {
                AssetDatabase.CreateFolder( now , parts[i] );
            }

            now = next;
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
