using System.Linq;
using System.Reflection;
using Unity.Jobs.LowLevel.Unsafe;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

/*

    Lite : while playing , the editor does as little as it can on top of the game.
    Toolbar button next to Full Screen ( green while on ). Kept between plays , everything put back when play stops.

        Scene view    - draws nothing ( no layers , no gizmos ) : it's the island rendered a second time
        Game view     - no gizmos ( every OnDrawGizmos stops ) , no stats
        Selection     - cleared , so no inspector repaints every frame ( given back after )
        Profiler      - not recording
        Logs          - no stack traces for logs / warnings ( errors keep theirs )
        Jobs          - no job debugger , no leak detection

    Not done by this : C# Debug vs Release ( the bug icon bottom right , needs a recompile , set it before playing :
    the button goes yellow while it's Debug ) , and the editor itself. Perf Build is the real nothing-extra.

*/
[InitializeOnLoad]
public static class LiteMode
{
    public static bool on
    {
        get => EditorPrefs.GetBool( "Perf.LiteMode" , false );
        set {
            EditorPrefs.SetBool( "Perf.LiteMode" , value );
            if ( !Application.isPlaying ) return;
            if ( value ) Apply();
            else PutBack();
        }
    }

    public static bool debugCode => CompilationPipeline.codeOptimization == CodeOptimization.Debug;

    // ( kept : entering play reloads scripts , and if Unity dies mid play the scene view's still put back next time )
    static bool applied
    {
        get => EditorPrefs.GetBool( "Lite.applied" , false );
        set => EditorPrefs.SetBool( "Lite.applied" , value );
    }

    static LiteMode()
    {
        EditorApplication.playModeStateChanged += s => {
            if ( s == PlayModeStateChange.EnteredPlayMode && on ) Apply();
            if ( s == PlayModeStateChange.ExitingPlayMode || s == PlayModeStateChange.EnteredEditMode ) PutBack();
        };

        // ( still on from a play that never stopped properly )
        EditorApplication.delayCall += () => { if ( !Application.isPlaying ) PutBack(); };
    }

    public static void Toggle() => on = !on;

    static readonly System.Type gameViewType = typeof( Editor ).Assembly.GetType( "UnityEditor.GameView" );
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    static void Apply()
    {
        if ( applied ) return;
        applied = true;

        // scene views : nothing drawn
        EditorPrefs.SetInt( "Lite.layers" , Tools.visibleLayers );
        Tools.visibleLayers = 0;

        var sceneGizmos = SceneView.sceneViews.Cast<SceneView>().Select( v => v.drawGizmos ? 1 : 0 ).ToArray();
        SessionState.SetIntArray( "Lite.sceneGizmos" , sceneGizmos );
        foreach (SceneView v in SceneView.sceneViews) v.drawGizmos = false;

        // game views : no gizmos , no stats
        var gameViews = Resources.FindObjectsOfTypeAll( gameViewType );
        SessionState.SetIntArray( "Lite.gameGizmos" , gameViews.Select( g => GetBool( g , "m_Gizmos" ) ? 1 : 0 ).ToArray() );
        SessionState.SetIntArray( "Lite.gameStats" , gameViews.Select( g => GetBool( g , "m_Stats" ) ? 1 : 0 ).ToArray() );
        foreach (var g in gameViews) {
            SetBool( g , "m_Gizmos" , false );
            SetBool( g , "m_Stats" , false );
        }

        // nothing selected : no inspectors
        SessionState.SetIntArray( "Lite.selection" , Selection.instanceIDs );
        Selection.objects = new Object[0];

        // profiler off
        SessionState.SetBool( "Lite.profiler" , UnityEditorInternal.ProfilerDriver.enabled );
        UnityEditorInternal.ProfilerDriver.enabled = false;

        // no stack traces on logs / warnings
        SessionState.SetInt( "Lite.logTrace" , (int)Application.GetStackTraceLogType( LogType.Log ) );
        SessionState.SetInt( "Lite.warnTrace" , (int)Application.GetStackTraceLogType( LogType.Warning ) );
        Application.SetStackTraceLogType( LogType.Log , StackTraceLogType.None );
        Application.SetStackTraceLogType( LogType.Warning , StackTraceLogType.None );

        // jobs : no debugger , no leak detection
        SessionState.SetBool( "Lite.jobDebugger" , JobsUtility.JobDebuggerEnabled );
        SessionState.SetInt( "Lite.leaks" , (int)Unity.Collections.NativeLeakDetection.Mode );
        JobsUtility.JobDebuggerEnabled = false;
        Unity.Collections.NativeLeakDetection.Mode = Unity.Collections.NativeLeakDetectionMode.Disabled;

        if ( debugCode ) {
            Debug.LogWarning( "[Lite] C# is in Debug mode ( slower ) . Click the bug icon bottom right → Release , before playing" );
        }

        SceneView.RepaintAll();
    }

    static void PutBack()
    {
        if ( !applied ) return;
        applied = false;

        Tools.visibleLayers = EditorPrefs.GetInt( "Lite.layers" , ~0 );

        var sceneGizmos = SessionState.GetIntArray( "Lite.sceneGizmos" , new int[0] );
        var views = SceneView.sceneViews.Cast<SceneView>().ToArray();
        for ( int i = 0; i < views.Length && i < sceneGizmos.Length; i++ ) views[i].drawGizmos = sceneGizmos[i] == 1;

        var gameViews = Resources.FindObjectsOfTypeAll( gameViewType );
        var gameGizmos = SessionState.GetIntArray( "Lite.gameGizmos" , new int[0] );
        var gameStats = SessionState.GetIntArray( "Lite.gameStats" , new int[0] );
        for ( int i = 0; i < gameViews.Length; i++ ) {
            if ( i < gameGizmos.Length ) SetBool( gameViews[i] , "m_Gizmos" , gameGizmos[i] == 1 );
            if ( i < gameStats.Length ) SetBool( gameViews[i] , "m_Stats" , gameStats[i] == 1 );
        }

        UnityEditorInternal.ProfilerDriver.enabled = SessionState.GetBool( "Lite.profiler" , false );

        Application.SetStackTraceLogType( LogType.Log , (StackTraceLogType)SessionState.GetInt( "Lite.logTrace" , (int)StackTraceLogType.ScriptOnly ) );
        Application.SetStackTraceLogType( LogType.Warning , (StackTraceLogType)SessionState.GetInt( "Lite.warnTrace" , (int)StackTraceLogType.ScriptOnly ) );

        JobsUtility.JobDebuggerEnabled = SessionState.GetBool( "Lite.jobDebugger" , true );
        Unity.Collections.NativeLeakDetection.Mode = (Unity.Collections.NativeLeakDetectionMode)SessionState.GetInt( "Lite.leaks" , (int)Unity.Collections.NativeLeakDetectionMode.Enabled );

        // the selection back , once the scene's back ( after play stops )
        var ids = SessionState.GetIntArray( "Lite.selection" , new int[0] );
        EditorApplication.delayCall += () => Selection.instanceIDs = ids;

        SceneView.RepaintAll();
    }

    static bool GetBool( Object o , string field )
    {
        var f = o.GetType().GetField( field , Private );
        return f != null && (bool)f.GetValue( o );
    }

    static void SetBool( Object o , string field , bool value )
    {
        var f = o.GetType().GetField( field , Private );
        if ( f != null ) f.SetValue( o , value );
        ( o as EditorWindow )?.Repaint();
    }
}
