using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;


// ------------------------------------------------------------------------------------------------
// PerfCapture : records every Perf channel, every frame, along with where the bird is.
// Start / Stop from the overlay ( F7 ) or code. Saves a csv that the
// "Window / BE A BIRD / Perf Captures" editor window turns into maps + graphs.
//
// While recording it only writes floats into preallocated arrays. The file is written
// on a background thread after you stop , so saving never hitches the game.
// ------------------------------------------------------------------------------------------------

public static class PerfCapture
{
    public static bool   recording   { get; private set; }
    public static float  seconds     => recording ? Time.unscaledTime - startTime : 0;
    public static int    frames      => rows;
    public static int    marks       { get; private set; }
    public static string lastSaved   { get; private set; }
    public static string status      { get; private set; } = "";

    public static float maxMinutes = 20;

    // fixed columns at the start of every row , then one per channel
    private const int Fixed     = 8; // time , x , y , z , fx , fz , scene , mark
    private const int ChunkRows = 1024;
    private const int Headroom  = 256; // room for channels that show up mid capture

    private static List<float[]> chunks;
    private static int   stride;
    private static int   rows;
    private static float startTime;
    private static bool[] used;

    private static readonly List<string> sceneNames = new List<string>();
    private static int  sceneIndex;
    private static bool sceneDirty;
    private static bool pendingMark;

    private static Transform target;
    private static float     nextTargetSearch;

    public static string Folder
    {
        get
        {
#if UNITY_EDITOR
            return Path.GetFullPath( Path.Combine( Application.dataPath , "../PerfCaptures" ) );
#else
            // the toolbar's Perf Build runs us with -perfCaptures <project>/PerfCaptures , so they land next to the editor's
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf( args , "-perfCaptures" );
            if ( i >= 0 && i + 1 < args.Length ) {
                return args[i + 1];
            }

            return Path.Combine( Application.persistentDataPath , "PerfCaptures" );
#endif
        }
    }

    public static void Toggle()
    {
        if ( recording ) {
            Stop();
        } else {
            Start();
        }
    }

    public static void Start()
    {
        if ( recording ) {
            return;
        }

        stride = Fixed + Perf.channels.Count + Headroom;
        chunks = new List<float[]>();
        for ( int i = 0; i < 8; i++ ) {
            chunks.Add( new float[ChunkRows * stride] ); // ~2 minutes at 60fps up front
        }

        used       = new bool[stride];
        rows       = 0;
        marks      = 0;
        startTime  = Time.unscaledTime;
        sceneNames.Clear();
        sceneDirty = true;
        target     = null;

        SceneManager.sceneLoaded   += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;

        Application.quitting += OnQuit; // also fires when leaving play mode in the editor

        Perf.RequestCollect();
        Perf.OnFrame += Record;
        recording = true;
        status    = "recording";
    }

    public static void Stop()
    {
        Stop( false );
    }

    private static void OnQuit()
    {
        Stop( true ); // write right away , a background save might not finish before we're gone
    }

    private static void Stop( bool saveNow )
    {
        if ( !recording ) {
            return;
        }

        Application.quitting -= OnQuit;

        recording = false;
        Perf.OnFrame -= Record;
        Perf.ReleaseCollect();
        SceneManager.sceneLoaded   -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;

        Save( saveNow );
    }

    // drop a bookmark into the capture ( "it felt hitchy right here" )
    public static void Mark()
    {
        if ( recording ) {
            pendingMark = true;
        }
    }

    private static void OnSceneLoaded( Scene s , LoadSceneMode m ) => sceneDirty = true;
    private static void OnSceneUnloaded( Scene s ) => sceneDirty = true;

    private static void Record()
    {
        if ( Time.unscaledTime - startTime > maxMinutes * 60 ) {
            Stop( false );
            return;
        }

        int chunk = rows / ChunkRows;
        if ( chunk >= chunks.Count ) {
            chunks.Add( new float[ChunkRows * stride] );
        }

        float[] a = chunks[chunk];
        int o = ( rows % ChunkRows ) * stride;

        if ( sceneDirty ) {
            sceneDirty = false;
            sceneIndex = SceneIndex( LoadedScenes() );
        }

        Transform t = FindTarget();
        Vector3 p = t != null ? t.position : Vector3.zero;
        Vector3 f = t != null ? t.forward : Vector3.forward;

        a[o + 0] = Time.unscaledTime - startTime;
        a[o + 1] = p.x;
        a[o + 2] = p.y;
        a[o + 3] = p.z;
        a[o + 4] = f.x;
        a[o + 5] = f.z;
        a[o + 6] = sceneIndex;
        a[o + 7] = pendingMark ? 1 : 0;

        if ( pendingMark ) {
            marks++;
            pendingMark = false;
        }

        var ch = Perf.channels;
        int n = Mathf.Min( ch.Count , stride - Fixed );
        for ( int i = 0; i < n; i++ ) {
            float v = ch[i].value;
            a[o + Fixed + i] = v;
            if ( v != 0 ) {
                used[Fixed + i] = true;
            }
        }

        rows++;
    }

    private static Transform FindTarget()
    {
        if ( target != null || Time.unscaledTime < nextTargetSearch ) {
            return target != null ? target : CameraFallback();
        }

        nextTargetSearch = Time.unscaledTime + 2;

        // God.instance searches the scene when missing , so only try every couple seconds
        var god = WrenUtils.God.instance;
        if ( god != null && WrenUtils.God.wren != null ) {
            target = WrenUtils.God.wren.transform;
        }

        return target != null ? target : CameraFallback();
    }

    private static Transform CameraFallback()
    {
        var c = Camera.main;
        return c != null ? c.transform : null;
    }

    private static string LoadedScenes()
    {
        var sb = new StringBuilder();
        for ( int i = 0; i < SceneManager.sceneCount; i++ ) {
            var s = SceneManager.GetSceneAt( i );
            if ( !s.isLoaded ) {
                continue;
            }

            if ( sb.Length > 0 ) {
                sb.Append( '+' );
            }

            sb.Append( s.name );
        }

        return sb.ToString();
    }

    private static int SceneIndex( string s )
    {
        int i = sceneNames.IndexOf( s );
        if ( i >= 0 ) {
            return i;
        }

        sceneNames.Add( s );
        return sceneNames.Count - 1;
    }

    // ---------------------------------------------------------------- saving

    private static void Save( bool saveNow )
    {
        if ( rows == 0 ) {
            status = "nothing recorded";
            return;
        }

        // snapshot everything the background thread needs
        var ch = Perf.channels;
        int n = Mathf.Min( ch.Count , stride - Fixed );
        var cols   = new List<int>();
        var header = new List<string>();
        for ( int i = 0; i < n; i++ ) {
            if ( !used[Fixed + i] ) {
                continue;
            }

            var c = ch[i];
            cols.Add( Fixed + i );
            header.Add( Clean( c.kind.ToString() ) + "|" + Clean( c.category ) + "|" + Clean( c.label ) + "|" + Clean( c.name ) );
        }

        var info = string.Join( "," ,
            "# PerfCapture v1" ,
            DateTime.Now.ToString( "yyyy-MM-dd HH:mm:ss" , CultureInfo.InvariantCulture ) ,
            Application.isEditor ? "editor" : ( Debug.isDebugBuild ? "development build" : "build" ) ,
            Clean( SystemInfo.graphicsDeviceName ) ,
            Clean( QualitySettings.names[QualitySettings.GetQualityLevel()] ) ,
            Screen.width + "x" + Screen.height ,
            Application.targetFrameRate.ToString( CultureInfo.InvariantCulture ) ,
            QualitySettings.vSyncCount.ToString( CultureInfo.InvariantCulture ) );

        var scenes = "# scenes," + string.Join( "," , sceneNames.ConvertAll( Clean ) );

        string first = sceneNames.Count > 0 ? sceneNames[0] : "capture";
        string mainScene = first.Contains( "+" ) ? first.Substring( first.LastIndexOf( '+' ) + 1 ) : first;
        Directory.CreateDirectory( Folder );
        string path = Path.Combine( Folder , "perf_" + DateTime.Now.ToString( "yyyyMMdd_HHmmss" ) + "_" + Clean( mainScene ) + ".csv" );

        var sceneList = sceneNames.ToArray();
        float fps     = Application.targetFrameRate > 0 ? Application.targetFrameRate : 60;
        var data   = chunks;
        int nRows  = rows;
        int stride_ = stride;
        status = "saving...";

        Action write = () => {
            try {
                Write( path , info , scenes , header , cols , data , nRows , stride_ );
                lastSaved = path;
                status    = "saved " + Path.GetFileName( path );

                // the short readable summary next to it ( this is the one to share )
                File.WriteAllText( ReportPath( path ) , PerfReport.Build( ReportData( path , info , sceneList , header , cols , data , nRows , stride_ , fps ) ) );
                status += " + report";
            } catch ( Exception e ) {
                status = "save failed : " + e.Message;
            }
        };

        if ( saveNow ) {
            write();
        } else {
            Task.Run( write );
        }

        chunks = null;
    }

    public static string ReportPath( string csvPath )
    {
        return Path.Combine( Path.GetDirectoryName( csvPath ) , Path.GetFileNameWithoutExtension( csvPath ) + "_report.md" );
    }

    private static PerfReport.Data ReportData( string path , string info , string[] sceneList , List<string> header , List<int> cols ,
        List<float[]> data , int nRows , int stride_ , float fps )
    {
        var d = new PerfReport.Data {
            fileName  = Path.GetFileName( path ) ,
            info      = info.Split( ',' ) ,
            scenes    = sceneList ,
            rows      = nRows ,
            t         = new float[nRows] ,
            x         = new float[nRows] ,
            y         = new float[nRows] ,
            z         = new float[nRows] ,
            scene     = new int[nRows] ,
            mark      = new bool[nRows] ,
            targetFps = fps
        };

        for ( int k = 0; k < cols.Count; k++ ) {
            var p = header[k].Split( '|' );
            d.cols.Add( new PerfReport.Col { kind = p[0] , category = p[1] , label = p[2] , name = p[3] , v = new float[nRows] } );
        }

        for ( int r = 0; r < nRows; r++ ) {
            float[] a = data[r / ChunkRows];
            int o = ( r % ChunkRows ) * stride_;
            d.t[r]     = a[o + 0];
            d.x[r]     = a[o + 1];
            d.y[r]     = a[o + 2];
            d.z[r]     = a[o + 3];
            d.scene[r] = (int)a[o + 6];
            d.mark[r]  = a[o + 7] > 0;
            for ( int k = 0; k < cols.Count; k++ ) {
                d.cols[k].v[r] = a[o + cols[k]];
            }
        }

        return d;
    }

    private static void Write( string path , string info , string scenes , List<string> header , List<int> cols ,
        List<float[]> data , int nRows , int stride_ )
    {
        var inv = CultureInfo.InvariantCulture;
        using var w = new StreamWriter( path , false , new UTF8Encoding( false ) , 1 << 16 );

        w.WriteLine( info );
        w.WriteLine( scenes );
        w.Write( "time,x,y,z,fx,fz,scene,mark" );
        foreach (var h in header) {
            w.Write( ',' );
            w.Write( h );
        }

        w.WriteLine();

        for ( int r = 0; r < nRows; r++ ) {
            float[] a = data[r / ChunkRows];
            int o = ( r % ChunkRows ) * stride_;

            for ( int k = 0; k < Fixed; k++ ) {
                if ( k > 0 ) {
                    w.Write( ',' );
                }

                WriteFloat( w , a[o + k] , inv );
            }

            foreach (var c in cols) {
                w.Write( ',' );
                WriteFloat( w , a[o + c] , inv );
            }

            w.WriteLine();
        }
    }

    private static void WriteFloat( StreamWriter w , float v , CultureInfo inv )
    {
        if ( v == 0 ) {
            w.Write( '0' );
        } else {
            w.Write( v.ToString( "0.####" , inv ) );
        }
    }

    private static string Clean( string s )
    {
        return string.IsNullOrEmpty( s ) ? "" : s.Replace( ',' , ' ' ).Replace( '|' , '/' ).Replace( '\n' , ' ' );
    }
}
