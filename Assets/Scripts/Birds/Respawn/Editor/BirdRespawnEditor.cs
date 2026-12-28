using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LivingBirds
{
[CustomEditor( typeof( BirdRespawn ) )]
[CanEditMultipleObjects]
public class BirdRespawnEditor : Editor
{
    public override void OnInspectorGUI()
    {
        BirdRespawn r = (BirdRespawn)target;
        serializedObject.Update();
        SerializedProperty p = serializedObject.GetIterator();
        for ( bool first = true; p.NextVisible( first ); first = false ) {
            if ( p.name == "m_Script" ) continue;
            if ( p.name == "paintedOn" && r.comesBack != BirdRespawn.Where.OnPaintedGround ) continue;
            EditorGUILayout.PropertyField( p , true );
        }
        serializedObject.ApplyModifiedProperties();

        if ( r.howMany > 0 && r.bird == null ) EditorGUILayout.HelpBox( "Choose a bird , so it knows which kind to bring." , MessageType.Info );
        GUILayout.Space( 8f );
        if ( !Application.isPlaying ) { EditorGUILayout.HelpBox( "Press Play for the buttons that send them away and bring them back." , MessageType.None ); return; }

        GUILayout.Label( r.Here + " here , " + r.Away + " away" , EditorStyles.boldLabel );
        GUILayout.BeginHorizontal();
        if ( GUILayout.Button( "Send them away" ) )  foreach ( Object o in targets ) ( (BirdRespawn)o ).TakeAll();
        if ( GUILayout.Button( "Bring one back" ) )  foreach ( Object o in targets ) ( (BirdRespawn)o ).BringOneBack();
        if ( GUILayout.Button( "Bring all back" ) )  foreach ( Object o in targets ) ( (BirdRespawn)o ).BringBack();
        GUILayout.EndHorizontal();
        if ( GUILayout.Button( "Bring everyone on the island back" ) ) BirdRespawn.BringEveryoneBack();
    }

    public override bool RequiresConstantRepaint() => Application.isPlaying;

    [MenuItem( "Bird Island/Birds/New place birds come back to" )]
    static void New()
    {
        var go = new GameObject( "Birds come back here" );
        Undo.RegisterCreatedObjectUndo( go , "Birds come back here" );
        Vector3 at = SceneView.lastActiveSceneView != null ? SceneView.lastActiveSceneView.pivot : Vector3.zero;
        Terrain t = Terrain.activeTerrain;
        if ( t != null ) at.y = t.transform.position.y + t.SampleHeight( at );
        go.transform.position = at;
        BirdRespawn r = go.AddComponent<BirdRespawn>();
        // penguins to begin with , because they can't get back up by themselves
        r.bird = LivingBirdsMenu.All().FirstOrDefault( b => b.kind.name == "Penguin" );
        if ( r.bird != null ) r.howMany = 12;
        EditorSceneManager.MarkSceneDirty( go.scene );
        Selection.activeGameObject = go;
        EditorGUIUtility.PingObject( go );
    }
}
}
