using UnityEditor;
using UnityEngine;

// The preview slider at the top of the Level Looks asset , and what keeps it going when you're not playing
[CustomEditor( typeof(LevelLooks) )]
public class LevelLooksEditor : Editor
{
    const string AssetPath = "Assets/Resources/LevelLooks.asset";

    static readonly string[] LevelNames = { "Heaven" , "Temple" , "Desert" , "Tree" , "Lighthouse" , "Cave" , "City" };

    [MenuItem( "Bird Island/Terrain/Level Looks" )]
    static void Open()
    {
        var asset = AssetDatabase.LoadAssetAtPath<LevelLooks>( AssetPath );

        if ( asset == null ) {
            asset = CreateInstance<LevelLooks>();
            AssetDatabase.CreateAsset( asset , AssetPath );
            AssetDatabase.SaveAssets();
        }

        Selection.activeObject = asset;
        EditorGUIUtility.PingObject( asset );
    }

    public override void OnInspectorGUI()
    {
        DrawPreview();
        EditorGUILayout.Space();
        DrawDefaultInspector();

        if ( LevelLooks.Previewing ) {
            SceneView.RepaintAll(); // ( a setting changed )
            Repaint();
        }
    }

    static void DrawPreview()
    {
        int level = Application.isPlaying ? MainTask.Level : MainTaskWatcher.OpenLevel();

        using ( new EditorGUILayout.VerticalScope( EditorStyles.helpBox ) ) {
            EditorGUILayout.LabelField( "Look at it" , level == MainTask.None ? "no level open" : LevelNames[level] , EditorStyles.boldLabel );

            using ( new EditorGUI.DisabledScope( level == MainTask.None ) ) {
                EditorGUI.BeginChangeCheck();
                float amount = EditorGUILayout.Slider( "Before / after" , LevelLooks.Previewing ? LevelLooks.PreviewAmount : MainTask.Amount , 0 , 1 );
                if ( EditorGUI.EndChangeCheck() ) LevelLooks.Preview( amount );

                using ( new EditorGUILayout.HorizontalScope() ) {
                    if ( GUILayout.Button( "Before" ) ) LevelLooks.Preview( 0 );
                    if ( GUILayout.Button( "Play the change" ) ) LevelLooks.Preview( 0 , true );
                    if ( GUILayout.Button( "After" ) ) LevelLooks.Preview( 1 );
                }
            }

            using ( new EditorGUI.DisabledScope( !LevelLooks.Previewing ) ) {
                if ( GUILayout.Button( LevelLooks.Previewing ? "Stop looking ( back to how it really is )" : "Not previewing" ) ) LevelLooks.StopPreview();
            }
        }
    }


    /*
        Edit mode : nothing's running , so this does the watcher's job while the preview's on
    */

    static double lastTime;
    static bool   wasOn;
    static float  shown = -1;

    [InitializeOnLoadMethod]
    static void Hook()
    {
        EditorApplication.update += EditUpdate;
        AssemblyReloadEvents.beforeAssemblyReload += LevelLookDriver.Clear;
        EditorApplication.playModeStateChanged += _ => LevelLookDriver.Clear();
    }

    static void EditUpdate()
    {
        double now   = EditorApplication.timeSinceStartup;
        float  delta = Mathf.Min( (float)( now - lastTime ) , .1f );
        lastTime = now;

        if ( Application.isPlaying ) return;

        int  level = LevelLooks.Previewing ? MainTaskWatcher.OpenLevel() : MainTask.None;
        bool on    = level != MainTask.None;
        if ( !on && !wasOn ) return;

        bool moving = LevelLooks.TickPreview( delta );
        MainTaskWatcher.Apply( LevelLooks.Instance , level , LevelLooks.PreviewAmount , LevelLooks.PreviewAmount >= 1 , LevelLooks.PreviewCenter , LevelLooks.PreviewReach );

        if ( on != wasOn || moving || shown != LevelLooks.PreviewAmount ) {
            shown = LevelLooks.PreviewAmount;
            EditorApplication.QueuePlayerLoopUpdate(); // ( so FlameDarkness picks it up )
            SceneView.RepaintAll();
        }

        wasOn = on;
    }
}
