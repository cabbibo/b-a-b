using UnityEditor;
using UnityEngine;

// AuthoredCloud's buttons , and GameObject/Clouds/Authored Cloud to make one
[CustomEditor( typeof(AuthoredCloud) )]
public class AuthoredCloudEditor : Editor
{
    const string HeavenPost = "Assets/Resources/ISLANDS/Mountain/MountainPost.asset";

    static int   count  = 24;
    static float spread = 60;

    public override void OnInspectorGUI()
    {
        var cloud = (AuthoredCloud)target;

        using ( new GUILayout.HorizontalScope() ) {
            if ( GUILayout.Button( "Add Blob" ) ) Selection.activeGameObject = AddBlob( cloud , Vector3.zero , 25 , 1 );
            if ( GUILayout.Button( "Add Carving Blob" ) ) Selection.activeGameObject = AddBlob( cloud , Vector3.zero , 20 , -1 );
        }

        using ( new GUILayout.HorizontalScope() ) {
            if ( GUILayout.Button( "Scatter Blobs" ) ) Scatter( cloud , count , spread );
            count = EditorGUILayout.IntField( count , GUILayout.Width( 40 ) );
            GUILayout.Label( "over" , GUILayout.Width( 32 ) );
            spread = EditorGUILayout.FloatField( spread , GUILayout.Width( 40 ) );
            GUILayout.Label( "m" , GUILayout.Width( 16 ) );
        }

        if ( cloud.testBird == null && GUILayout.Button( "Add Test Bird ( drag it through to push )" ) ) {
            var bird = new GameObject( "Test Bird" );
            Undo.RegisterCreatedObjectUndo( bird , "Add Test Bird" );
            bird.tag = "EditorOnly";
            bird.transform.SetParent( cloud.transform , false );
            bird.transform.position = cloud.WorldBounds.center + Vector3.up * cloud.WorldBounds.extents.y * 1.5f;
            Undo.RecordObject( cloud , "Add Test Bird" );
            cloud.testBird = bird.transform;
            Selection.activeGameObject = bird;
        }

        if ( cloud.Ready ) {
            var   r  = cloud.Resolution;
            float mb = cloud.Voxels * 12f / 1048576f; // ( 2 + 2 + 8 bytes , and 24 more while it's being pushed )
            EditorGUILayout.HelpBox( r.x + " x " + r.y + " x " + r.z + " voxels , " + mb.ToString( "0" ) + " MB"
                + ( cloud.Moving ? " + " + ( mb * 2 ).ToString( "0" ) + " while it's settling" : " , asleep" ) , MessageType.None );
        } else {
            EditorGUILayout.HelpBox( "Nothing to draw yet : add some blobs" , MessageType.Info );
        }

        EditorGUI.BeginChangeCheck();
        DrawDefaultInspector();
        if ( EditorGUI.EndChangeCheck() ) cloud.Rebake();
    }

    static GameObject AddBlob( AuthoredCloud cloud , Vector3 at , float radius , float amount )
    {
        var go = new GameObject( amount < 0 ? "Carve" : "Blob" );
        Undo.RegisterCreatedObjectUndo( go , "Add Blob" );
        go.transform.SetParent( cloud.transform , false );
        go.transform.localPosition = at;
        go.transform.localScale = Vector3.one * radius;
        go.AddComponent<AuthoredCloudBlob>().amount = amount;
        return go;
    }

    // a flat bottomed heap , smaller toward the top and the sides
    static void Scatter( AuthoredCloud cloud , int n , float across )
    {
        for ( int i = 0; i < n; i++ ) {
            Vector2 c = Random.insideUnitCircle;
            float   h = Random.value * ( 1 - c.sqrMagnitude );
            float   r = across * Random.Range( .22f , .4f ) * ( 1 - .35f * h );
            AddBlob( cloud , new Vector3( c.x * across , h * across * .8f , c.y * across * .65f ) , r , 1 );
        }
    }

    [MenuItem( "GameObject/Clouds/Authored Cloud" , false , 20 )]
    static void Make( MenuCommand command )
    {
        var go = new GameObject( "Authored Cloud" );
        Undo.RegisterCreatedObjectUndo( go , "Authored Cloud" );
        GameObjectUtility.SetParentAndAlign( go , command.context as GameObject );
        if ( command.context == null && SceneView.lastActiveSceneView != null ) go.transform.position = SceneView.lastActiveSceneView.pivot;

        var cloud = go.AddComponent<AuthoredCloud>();
        cloud.lookFrom = AssetDatabase.LoadAssetAtPath<PostParameters>( HeavenPost );
        cloud.seed = Random.Range( 0 , 100 );
        Scatter( cloud , 40 , 80 );
        cloud.Rebake();
        Selection.activeGameObject = go;
    }
}
