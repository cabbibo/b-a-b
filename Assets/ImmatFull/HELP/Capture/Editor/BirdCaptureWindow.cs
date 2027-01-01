using System.IO;
using UnityEditor;
using UnityEngine;

/*

    F12 ( Bird Island > Capture > Bird Capture ) : BirdCapture's settings , any time.

    Playing : F12 opens the menu in the game ( and this window , if it's open , has the same buttons ).
    Edit mode : this window , to set things up before playing , and the controller's PS button takes a
    screenshot of the game camera ( ScreenshotToolbar's ).

*/
public class BirdCaptureWindow : EditorWindow
{
    BirdCaptureSettings settings;
    Vector2             scroll;


    [MenuItem( "Bird Island/Capture/Bird Capture _F12" )]
    static void Open()
    {
        if ( Application.isPlaying && BirdCapture.instance != null ) {
            BirdCapture.instance.ToggleMenu();
            return;
        }

        GetWindow<BirdCaptureWindow>( "Bird Capture" ).Show();
    }


    void OnGUI()
    {
        bool live = Application.isPlaying && BirdCapture.instance != null;

        if ( !live && settings == null ) settings = BirdCaptureSettings.Load();
        BirdCaptureSettings s = live ? BirdCapture.instance.settings : settings;

        scroll = EditorGUILayout.BeginScrollView( scroll );

        if ( live ) {
            BirdCapture.instance.DrawControls();
        } else {
            EditorGUILayout.HelpBox( "Play , then F12 for the menu in the game. Here : the same settings , and the PS button takes a screenshot of the game camera.", MessageType.None );

            GUILayout.BeginHorizontal();
            if ( GUILayout.Button( "Screenshot" , GUILayout.Height( 28 ) ) ) ScreenshotToolbar.Take();
            if ( GUILayout.Button( "Open Captures Folder" , GUILayout.Height( 28 ) ) ) {
                Directory.CreateDirectory( LiveCapture.Folder );
                EditorUtility.RevealInFinder( LiveCapture.Folder + "/" );
            }
            GUILayout.EndHorizontal();
        }

        if ( s.Draw( live && BirdCapture.instance.Recording ) ) s.Save();

        EditorGUILayout.EndScrollView();
    }


    // play mode starting or stopping : read the settings again ( the game may have changed them )
    void OnEnable()  => EditorApplication.playModeStateChanged += Changed;
    void OnDisable() => EditorApplication.playModeStateChanged -= Changed;

    void Changed( PlayModeStateChange c )
    {
        settings = null;
        Repaint();
    }


    void OnInspectorUpdate()
    {
        if ( Application.isPlaying ) Repaint();
    }


    // ---------------------------------------------------------------- the PS button , in edit mode

    static bool psWasDown;

    [InitializeOnLoadMethod]
    static void ListenForPs()
    {
        EditorApplication.update += () => {
            if ( Application.isPlaying ) { psWasDown = false; return; } // BirdCapture has it

            bool down = false;

            foreach ( var pad in UnityEngine.InputSystem.Gamepad.all ) {
                var b = CaptureGamepadOverlay.PsButton( pad );
                if ( b != null && b.isPressed ) down = true;
            }

            if ( down && !psWasDown ) EditorApplication.delayCall += ScreenshotToolbar.Take;
            psWasDown = down;
        };
    }
}
