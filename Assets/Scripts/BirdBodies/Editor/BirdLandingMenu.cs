using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BirdLandingMenu
{
    // An object that makes birds land on a crooked branch , one after the other. Press Play to watch. Delete it when done.
    [MenuItem( "Bird Island/Birds/Watch landings here" )]
    static void Watch()
    {
        BirdLandingPreview p = Object.FindObjectOfType<BirdLandingPreview>();
        if ( p == null ) {
            GameObject go = new GameObject( "Watch landings" );
            Undo.RegisterCreatedObjectUndo( go , "Watch landings" );
            if ( SceneView.lastActiveSceneView != null ) go.transform.position = SceneView.lastActiveSceneView.pivot;
            p = go.AddComponent<BirdLandingPreview>();
            EditorSceneManager.MarkSceneDirty( go.scene );
        }
        Selection.activeGameObject = p.gameObject;
        EditorGUIUtility.PingObject( p );
    }
}
