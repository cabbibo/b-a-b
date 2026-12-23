using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

/*

    HALT MCP : the toolbar button just left of play ( red while on )

    On : nothing the MCP ( Claude ) sends gets run. Each command's kept , in order , as it comes in
    Off : Replay them all ( in order , one after another ) , Discard them , or stay halted

    How : MCP for Unity's TransportCommandDispatcher queues every command ( both transports ) and runs them
    from ProcessQueue , which does nothing while its _processingFlag is 1 . So we hold that at 1 ( reflection ,
    the package is in PackageCache , no editing it ) and read what's queued
    Still waiting when replayed : run through the dispatcher's own ProcessCommand , so the caller gets its answer
    Given up on ( the websocket waits 30s ) or from before a recompile : sent in again , the answer just logged

*/
[InitializeOnLoad]
public static class HaltMcp
{
    const string HaltedKey = "HaltMcp.Halted";
    const string SavedKey  = "HaltMcp.Saved";

    static Type        dispatcher;
    static FieldInfo   flagField , pendingField , lockField;
    static MethodInfo  processCommand , removePending , executeJson;

    static ToolbarButton button;

    // what's been sent , in order : its json , and its id in the dispatcher's queue ( empty once that's gone )
    class Saved
    {
        public string json;
        public string id;
    }

    static readonly List<Saved>     saved = new List<Saved>();
    static readonly HashSet<string> seenIds = new HashSet<string>();

    static bool replaying;

    static bool halted
    {
        get => SessionState.GetBool( HaltedKey , false );
        set => SessionState.SetBool( HaltedKey , value );
    }

    static HaltMcp()
    {
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies()) {
            dispatcher = asm.GetType( "MCPForUnity.Editor.Services.Transport.TransportCommandDispatcher" );
            if ( dispatcher != null ) break;
        }

        if ( dispatcher == null ) return; // ( no MCP for Unity : the button says so )

        const BindingFlags any = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        flagField = dispatcher.GetField( "_processingFlag" , any );
        pendingField = dispatcher.GetField( "Pending" , any );
        lockField = dispatcher.GetField( "PendingLock" , any );
        processCommand = dispatcher.GetMethod( "ProcessCommand" , any );
        removePending = dispatcher.GetMethod( "RemovePending" , any );
        executeJson = dispatcher.GetMethod( "ExecuteCommandJsonAsync" , any );

        if ( flagField == null || pendingField == null || lockField == null || processCommand == null || removePending == null ||
             executeJson == null ) {
            Debug.LogWarning( "[Halt MCP] MCP for Unity's dispatcher has changed : can't halt it" );
            dispatcher = null;
            return;
        }

        // kept through a recompile ( the queue itself isn't : those get sent in again )
        foreach (var json in SessionState.GetString( SavedKey , "" ).Split( '\u001e' )) {
            if ( json.Length > 0 ) saved.Add( new Saved { json = json , id = "" } );
        }

        // halted before a recompile : straight back on , before the dispatcher's first tick
        if ( halted ) flagField.SetValue( null , 1 );

        EditorApplication.update += Update;
    }

    // for PerfToolbar's row
    public static ToolbarButton Button()
    {
        button = new ToolbarButton( Toggle );
        Refresh();
        return button;
    }

    static void Update()
    {
        if ( !halted && !replaying ) return;

        // ( the flag's reset by a recompile : put it back every tick )
        flagField.SetValue( null , 1 );

        if ( halted ) Collect();
    }

    // anything new in the queue gets kept
    static void Collect()
    {
        bool added = false;

        Locked( pending => {
            foreach (DictionaryEntry e in pending) {
                var id = (string)e.Key;
                if ( !seenIds.Add( id ) ) continue;

                var json = Get<string>( e.Value , "CommandJson" ) ?? "";
                if ( TypeOf( json ) == "ping" || json.Trim() == "ping" ) continue;

                saved.Add( new Saved { json = json , id = id } );
                added = true;
            }
        } );

        if ( added ) {
            Save();
            Refresh();
        }
    }

    static void Toggle()
    {
        if ( dispatcher == null || replaying ) return;

        if ( !halted ) {
            halted = true;
            Refresh();
            return;
        }

        if ( saved.Count == 0 ) {
            Release();
            return;
        }

        int pick = EditorUtility.DisplayDialogComplex( "Halt MCP" ,
            saved.Count + " MCP action" + ( saved.Count == 1 ? "" : "s" ) + " held :\n\n" + List( 20 ) ,
            "Replay" , "Stay Halted" , "Discard" );

        if ( pick == 0 ) StartReplay();
        else if ( pick == 2 ) Discard();
    }

    static void StartReplay()
    {
        halted = false;
        replaying = true;
        Refresh();
        EditorApplication.update -= ReplayStep;
        EditorApplication.update += ReplayStep;
    }

    static Task   running;
    static double runningSince;

    // one at a time , in order : the next once the last's done ( async tools too , up to a minute )
    static void ReplayStep()
    {
        if ( running != null && !running.IsCompleted && EditorApplication.timeSinceStartup - runningSince < 60 ) return;
        running = null;

        if ( saved.Count == 0 ) {
            EditorApplication.update -= ReplayStep;
            replaying = false;
            Release();
            return;
        }

        var s = saved[0];
        saved.RemoveAt( 0 );
        Save();
        Refresh();
        runningSince = EditorApplication.timeSinceStartup;

        try {
            // still waiting : run it as the dispatcher would , its caller gets the answer
            object pending = Find( s.id );

            if ( pending != null ) {
                Debug.Log( "[Halt MCP] replaying " + TypeOf( s.json ) );
                Set( pending , "IsExecuting" , true );
                running = Get<Task<string>>( pending , "CompletionSource" + ".Task" );
                processCommand.Invoke( null , new[] { s.id , pending } );
                return;
            }

            // given up on : sent in again ( queued : held by the flag , so found and run here )
            var task = (Task<string>)executeJson.Invoke( null , new object[] { s.json , CancellationToken.None } );
            string type = TypeOf( s.json );
            task.ContinueWith( t => Debug.Log( "[Halt MCP] replayed " + type + " ( nobody waiting ) : " +
                                               ( t.IsCompletedSuccessfully ? Short( t.Result ) : t.Exception?.InnerException?.Message ) ) );

            string newId = null;
            object fresh = null;
            Locked( p => {
                foreach (DictionaryEntry e in p) {
                    if ( !Get<bool>( e.Value , "IsExecuting" ) && Get<string>( e.Value , "CommandJson" ) == s.json ) {
                        newId = (string)e.Key;
                        fresh = e.Value;
                    }
                }
            } );

            if ( fresh != null ) {
                Set( fresh , "IsExecuting" , true );
                processCommand.Invoke( null , new[] { newId , fresh } );
            }

            running = task;
        } catch (Exception e) {
            Debug.LogError( "[Halt MCP] couldn't replay " + TypeOf( s.json ) + " : " + ( e.InnerException ?? e ).Message );
        }
    }

    // still waiting ones are told no
    static void Discard()
    {
        foreach (var s in saved) {
            var pending = Find( s.id );
            if ( pending == null ) continue;

            pending.GetType().GetMethod( "TrySetResult" )?.Invoke( pending , new object[] {
                "{\"status\":\"error\",\"error\":\"Halted in the Unity editor ( HALT MCP ) and discarded by the user\"}" } );
            removePending.Invoke( null , new[] { s.id , pending } );
        }

        Debug.Log( "[Halt MCP] discarded " + saved.Count + " held action" + ( saved.Count == 1 ? "" : "s" ) );
        saved.Clear();
        Save();
        Release();
    }

    static void Release()
    {
        halted = false;
        seenIds.Clear();
        flagField.SetValue( null , 0 );
        Refresh();
    }


    static void Refresh()
    {
        if ( button == null ) return;

        if ( dispatcher == null ) {
            button.text = "HALT MCP";
            button.tooltip = "MCP for Unity not found ( or changed ) : can't halt it";
            button.SetEnabled( false );
            return;
        }

        bool on = halted || replaying;
        button.text = replaying ? "REPLAYING MCP (" + saved.Count + ")" : halted ? "MCP HALTED (" + saved.Count + ")" : "HALT MCP";
        button.style.backgroundColor = on ? new Color( .75f , .12f , .12f ) : new StyleColor( StyleKeyword.Null );
        button.style.color = on ? Color.white : new StyleColor( StyleKeyword.Null );
        button.tooltip = halted
            ? "Nothing from the MCP runs while this is on. Click to replay / discard what's held\n\n" + List( 30 )
            : "Block the MCP ( Claude ) : what it sends is held , to replay or discard after";
    }


    static void Locked( Action<IDictionary> body )
    {
        var gate = lockField.GetValue( null );
        lock (gate) {
            body( (IDictionary)pendingField.GetValue( null ) );
        }
    }

    static object Find( string id )
    {
        if ( string.IsNullOrEmpty( id ) ) return null;
        object found = null;
        Locked( p => found = p.Contains( id ) ? p[id] : null );
        return found;
    }

    // a property , or a property's property ( "A.B" )
    static T Get<T>( object o , string path )
    {
        foreach (var name in path.Split( '.' )) {
            if ( o == null ) return default;
            o = o.GetType().GetProperty( name , BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic )?.GetValue( o );
        }

        return o is T t ? t : default;
    }

    static void Set( object o , string name , object value )
    {
        o.GetType().GetProperty( name , BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic )?.SetValue( o , value );
    }

    static readonly Regex typeRegex = new Regex( "\"type\"\\s*:\\s*\"([^\"]*)\"" );

    static string TypeOf( string json )
    {
        var m = typeRegex.Match( json ?? "" );
        return m.Success ? m.Groups[1].Value : "?";
    }

    static string List( int max )
    {
        var sb = new System.Text.StringBuilder();
        for ( int i = 0; i < saved.Count && i < max; i++ ) sb.AppendLine( ( i + 1 ) + ". " + TypeOf( saved[i].json ) );
        if ( saved.Count > max ) sb.AppendLine( "... " + ( saved.Count - max ) + " more" );
        return sb.ToString();
    }

    static string Short( string s ) => s == null ? "" : s.Length > 200 ? s.Substring( 0 , 200 ) + "..." : s;

    static void Save()
    {
        var parts = new string[saved.Count];
        for ( int i = 0; i < saved.Count; i++ ) parts[i] = saved[i].json;
        SessionState.SetString( SavedKey , string.Join( "\u001e" , parts ) );
    }
}
