using UnityEditor;
using UnityEngine;

// Tools / Octahedral Imposter : switch every tree in the open scenes between its old prefab ( mesh LODs ) and its imposter one ,
// each keeping its place , size and anything changed on it. Undo works.
public static class ValleyTreeSwap
{
    const string Folder = "Assets/Prefabs/Models/Extra/Tree/";
    static readonly string[] Trees = { "Oak_01" , "Birch_01" , "Shrub_01" , "cypress_01" };

    [MenuItem( "Tools/Octahedral Imposter/Trees in this scene : use imposters" )]
    static void ToImposters() => Swap( true );

    [MenuItem( "Tools/Octahedral Imposter/Trees in this scene : back to mesh LODs" )]
    static void ToMeshes() => Swap( false );

    static void Swap( bool imposters )
    {
        int done = 0;
        foreach (var name in Trees) {
            var mesh = AssetDatabase.LoadAssetAtPath<GameObject>( Folder + name + ".prefab" );
            var imposter = AssetDatabase.LoadAssetAtPath<GameObject>( Folder + "Imposters/" + name + " Imposter.prefab" );
            if ( mesh == null || imposter == null ) { Debug.LogWarning( "[ValleyTreeSwap] " + name + " is missing a prefab" ); continue; }
            var from = imposters ? mesh : imposter;
            var to = imposters ? imposter : mesh;
            foreach (var lg in Object.FindObjectsByType<LODGroup>( FindObjectsInactive.Include , FindObjectsSortMode.None )) {
                if ( PrefabUtility.GetCorrespondingObjectFromSource( lg.gameObject ) != from ) continue;
                PrefabUtility.ReplacePrefabAssetOfPrefabInstance( lg.gameObject , to , InteractionMode.UserAction );
                done++;
            }
        }
        Debug.Log( $"[ValleyTreeSwap] {done} trees {( imposters ? "use imposters" : "are back to mesh LODs" )}" );
    }
}
