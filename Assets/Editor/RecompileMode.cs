using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

/*

    Recompile mode , the toolbar button left of Full Screen ( PerfToolbar ) , click to go round :

        Default     - Unity's own : saving a script recompiles ( Auto Refresh on ) , Hot Reload stopped
        Hot Reload  - Hot Reload's server running , patching code as you save ( Auto Refresh off , like it wants )
        On Force    - nothing recompiles till you press Recompile ( Auto Refresh off , Hot Reload stopped )

    Recompile - picks up whatever's changed and recompiles the scripts , whichever mode

    Auto Refresh is the Preferences / Asset Pipeline one ( kAutoRefreshMode : 0 off , 1 on ) , kept to the mode every
    so often ( Hot Reload puts it back when it stops ). Hot Reload's package isn't auto referenced , so it's found by name

*/
[InitializeOnLoad]
public static class RecompileMode
{
    public enum Mode { Default , HotReload , OnForce }

    public static readonly string[] names = { "Default" , "Hot Reload" , "On Force" };

    public static Mode mode
    {
        get => (Mode)EditorPrefs.GetInt( "Bird.RecompileMode" , 0 );
        set => EditorPrefs.SetInt( "Bird.RecompileMode" , (int)value );
    }

    static double nextCheck;

    static RecompileMode()
    {
        EditorApplication.update += Keep;
    }


    // the toolbar button : the next one round
    public static void Next()
    {
        Pick( (Mode)( ( (int)mode + 1 ) % names.Length ) );
    }

    public static void Pick( Mode m )
    {
        mode = m;

        if ( m == Mode.HotReload ) {
            if ( !HotReloadRunning ) CallHotReload( "StartAsync" );
        } else {
            CallHotReload( "StopAsync" ); // ( nothing if it's not going )
        }

        SetAutoRefresh();
    }

    public static void ForceRecompile()
    {
        AssetDatabase.Refresh();
        CompilationPipeline.RequestScriptCompilation();
    }


    static void Keep()
    {
        if ( EditorApplication.timeSinceStartup < nextCheck ) return;
        nextCheck = EditorApplication.timeSinceStartup + 1;

        SetAutoRefresh();
    }

    static void SetAutoRefresh()
    {
        // Default with Hot Reload going anyway ( started from its own window ) : that's its to say
        if ( mode == Mode.Default && HotReloadRunning ) return;

        int want = mode == Mode.Default ? 1 : 0;

        if ( EditorPrefs.GetInt( "kAutoRefreshMode" , 1 ) != want ) EditorPrefs.SetInt( "kAutoRefreshMode" , want );
        if ( EditorPrefs.GetInt( "kAutoRefresh" , 1 ) != want ) EditorPrefs.SetInt( "kAutoRefresh" , want );
    }


    // Hot Reload , by name

    static Type cliType , patcherType;

    public static bool HotReloadInstalled => CliType != null;

    static Type CliType => cliType ??= Find( "SingularityGroup.HotReload.Editor.Cli.HotReloadCli" );

    public static bool HotReloadRunning
    {
        get {
            patcherType ??= Find( "SingularityGroup.HotReload.Editor.EditorCodePatcher" );
            var p = patcherType?.GetProperty( "Running" , BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic );
            try {
                return p != null && (bool)p.GetValue( null );
            } catch {
                return false;
            }
        }
    }

    static void CallHotReload( string method )
    {
        var m = CliType?.GetMethod( method , BindingFlags.Static | BindingFlags.Public , null , Type.EmptyTypes , null );
        if ( m == null ) {
            if ( method == "StartAsync" ) Debug.LogWarning( "Recompile Mode : couldn't find Hot Reload to start it" );
            return;
        }

        try {
            m.Invoke( null , null );
        } catch ( Exception e ) {
            Debug.LogWarning( "Recompile Mode : Hot Reload " + method + " : " + ( e.InnerException?.Message ?? e.Message ) );
        }
    }

    static Type Find( string fullName )
    {
        foreach (var a in AppDomain.CurrentDomain.GetAssemblies()) {
            var t = a.GetType( fullName );
            if ( t != null ) return t;
        }

        return null;
    }
}
