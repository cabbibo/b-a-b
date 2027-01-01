using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/*

    Bird Island > Build > DNA Audit

    Which StreamingAssets .dna files are actually used , by what , and in which builds.
    Reads the scene / prefab files as text , so it sees every scene , loaded or not.

        DNA/<saveName>.dna            a Form's saved buffer. Read at load when a Form has that saveName
                                      and alwaysRemake is off ( Form._Embody ). Status :
            Demo        a demo scene ( SteamDemoBuild.DemoScenes ) or a prefab it uses / a Resources prefab
            Build       a scene ticked in Build Settings ( or its prefabs ) , but not the demo
            Elsewhere   only scenes / prefabs that are in no build
            RemakeOnly  every Form with that name has alwaysRemake on , so it's never read
            Orphan      nothing has that name ( God's SaveAllForms / FullRebuild rename every Form ,
                        the old files stay behind )

        Terrain/<Island>_<Painter>.dna   TerrainPainter's editable data. Only the painter reads it , and only
                                      in the editor ( runInPlayMode is off everywhere ) , so builds never need it.
                                      Orphan when no scene has both an <Island> and a <Painter> object.

        Missing     a demo / build scene has a Form with a saveName but no file : that Form gets rebuilt at
                    every load ( slow ) and tries to write the file inside the build.

    Delete moves the ticked files ( + .meta ) to the Recycle Bin , so it can be undone from there.
    Scenes with unsaved changes are read as they are on disk.

*/
public class DnaAuditWindow : EditorWindow
{
    public enum Status { Demo , Build , Elsewhere , RemakeOnly , Orphan , Missing }

    public class User
    {
        public string asset;     // scene or prefab path
        public string obj;       // GameObject name ( or "prefab override" )
        public bool remake;      // alwaysRemake on : never read
    }

    public class Dna
    {
        public string name;
        public string path;      // empty when Missing
        public long bytes;
        public bool terrain;
        public Status status;
        public List<User> users = new List<User>();
        public bool ticked;
    }

    static readonly string[] DemoScenes = { "BaseScene" , "TutorialIsland" , "TheEther" };
    const string DnaFolder = "Assets/StreamingAssets/DNA/";
    const string TerrainFolder = "Assets/StreamingAssets/Terrain/";

    List<Dna> list = new List<Dna>();
    List<string> skipped = new List<string>();
    Vector2 scroll;
    bool[] show = { true , true , true , true , true , true };
    bool showTerrain = true;
    string open;


    [MenuItem( "Bird Island/Build/DNA Audit" )]
    public static void Open()
    {
        GetWindow<DnaAuditWindow>( "DNA Audit" ).Show();
    }


    void OnGUI()
    {
        using ( new EditorGUILayout.HorizontalScope( EditorStyles.toolbar ) ) {
            if ( GUILayout.Button( "Scan" , EditorStyles.toolbarButton , GUILayout.Width( 60 ) ) ) Rescan();
            if ( GUILayout.Button( "Save Report" , EditorStyles.toolbarButton , GUILayout.Width( 80 ) ) && list.Count > 0 ) SaveReport();
            GUILayout.FlexibleSpace();
            showTerrain = GUILayout.Toggle( showTerrain , "Terrain" , EditorStyles.toolbarButton );
            for ( int i = 0; i < show.Length; i++ ) show[i] = GUILayout.Toggle( show[i] , ( (Status)i ).ToString() , EditorStyles.toolbarButton );
        }

        if ( list.Count == 0 ) {
            EditorGUILayout.HelpBox( "Scan reads every scene and prefab for Form saveNames and matches them to the .dna files in StreamingAssets." , MessageType.Info );
            return;
        }

        // totals per status , DNA and Terrain apart
        var sb = new StringBuilder();
        foreach ( bool terrain in new[] { false , true } ) {
            sb.Append( terrain ? "Terrain  " : "DNA  " );
            foreach ( var g in list.Where( d => d.terrain == terrain ).GroupBy( d => d.status ).OrderBy( g => g.Key ) ) {
                sb.Append( g.Key + " " + g.Count() + " ( " + MB( g.Sum( d => d.bytes ) ) + " )   " );
            }
            sb.Append( "\n" );
        }
        if ( skipped.Count > 0 ) sb.Append( "Couldn't read ( git LFS pointer / binary ) : " + string.Join( " , " , skipped ) );
        EditorGUILayout.HelpBox( sb.ToString().TrimEnd() , MessageType.None );

        using ( new EditorGUILayout.HorizontalScope() ) {
            if ( GUILayout.Button( "Tick Orphans" ) ) foreach ( var d in list ) d.ticked = d.status == Status.Orphan;
            if ( GUILayout.Button( "Tick Orphans + RemakeOnly" ) ) foreach ( var d in list ) d.ticked = d.status == Status.Orphan || d.status == Status.RemakeOnly;
            if ( GUILayout.Button( "Untick All" ) ) foreach ( var d in list ) d.ticked = false;

            var ticked = list.Where( d => d.ticked && !string.IsNullOrEmpty( d.path ) ).ToList();
            using ( new EditorGUI.DisabledScope( ticked.Count == 0 ) ) {
                if ( GUILayout.Button( "Delete " + ticked.Count + " ( " + MB( ticked.Sum( d => d.bytes ) ) + " )" ) ) Delete( ticked );
            }
        }

        scroll = EditorGUILayout.BeginScrollView( scroll );
        foreach ( var d in list ) {
            if ( !show[(int)d.status] || ( d.terrain && !showTerrain ) ) continue;

            using ( new EditorGUILayout.HorizontalScope() ) {
                using ( new EditorGUI.DisabledScope( string.IsNullOrEmpty( d.path ) ) ) {
                    d.ticked = EditorGUILayout.Toggle( d.ticked , GUILayout.Width( 16 ) );
                }
                bool isOpen = open == d.name;
                if ( GUILayout.Button( ( isOpen ? "▾ " : "▸ " ) + d.name , EditorStyles.label , GUILayout.Width( 260 ) ) ) open = isOpen ? null : d.name;
                GUILayout.Label( d.status.ToString() , GUILayout.Width( 80 ) );
                GUILayout.Label( MB( d.bytes ) , GUILayout.Width( 70 ) );
                GUILayout.Label( Summary( d ) , EditorStyles.miniLabel );
                if ( !string.IsNullOrEmpty( d.path ) && GUILayout.Button( "Show" , EditorStyles.miniButton , GUILayout.Width( 40 ) ) ) {
                    EditorGUIUtility.PingObject( AssetDatabase.LoadMainAssetAtPath( d.path ) );
                }
            }

            if ( open == d.name ) {
                foreach ( var u in d.users ) {
                    using ( new EditorGUILayout.HorizontalScope() ) {
                        GUILayout.Space( 24 );
                        GUILayout.Label( u.obj + ( u.remake ? "   ( alwaysRemake )" : "" ) , GUILayout.Width( 240 ) );
                        if ( GUILayout.Button( u.asset , EditorStyles.linkLabel ) ) {
                            EditorGUIUtility.PingObject( AssetDatabase.LoadMainAssetAtPath( u.asset ) );
                        }
                    }
                }
            }
        }
        EditorGUILayout.EndScrollView();
    }


    void Rescan()
    {
        EditorUtility.DisplayProgressBar( "DNA Audit" , "Reading scenes and prefabs" , 0 );
        try { list = Scan( out skipped ); }
        finally { EditorUtility.ClearProgressBar(); }
    }


    static string Summary( Dna d )
    {
        if ( d.users.Count == 0 ) return "";
        var assets = d.users.Select( u => Path.GetFileNameWithoutExtension( u.asset ) ).Distinct().ToList();
        return string.Join( " , " , assets.Take( 4 ) ) + ( assets.Count > 4 ? " +" + ( assets.Count - 4 ) : "" );
    }


    void Delete( List<Dna> ticked )
    {
        var used = ticked.Where( d => d.status == Status.Demo || d.status == Status.Build ).ToList();
        string msg = "Move " + ticked.Count + " .dna files ( " + MB( ticked.Sum( d => d.bytes ) ) + " ) to the Recycle Bin?";
        if ( used.Count > 0 ) msg += "\n\n" + used.Count + " of them are USED by a build scene : those Forms will rebuild at load instead.";

        if ( !EditorUtility.DisplayDialog( "DNA Audit" , msg , "Move to Recycle Bin" , "Cancel" ) ) return;

        var failed = new List<string>();
        AssetDatabase.MoveAssetsToTrash( ticked.Select( d => d.path ).ToArray() , failed );
        foreach ( var f in failed ) Debug.LogWarning( "DNA Audit: couldn't move " + f + " to the Recycle Bin." );
        Debug.Log( "DNA Audit: moved " + ( ticked.Count - failed.Count ) + " files to the Recycle Bin." );
        Rescan();
    }


    void SaveReport()
    {
        Directory.CreateDirectory( "PerfAudit" );
        string path = "PerfAudit/dna_audit_" + System.DateTime.Now.ToString( "yyyyMMdd_HHmm" ) + ".md";
        var sb = new StringBuilder( "# DNA Audit " + System.DateTime.Now + "\n\n| status | MB | file | used by |\n|---|---|---|---|\n" );
        foreach ( var d in list.OrderBy( d => d.status ).ThenByDescending( d => d.bytes ) ) {
            sb.AppendLine( "| " + d.status + " | " + ( d.bytes / 1048576.0 ).ToString( "0.0" ) + " | " + ( d.terrain ? "Terrain/" : "DNA/" ) + d.name
                + " | " + string.Join( " ; " , d.users.Select( u => Path.GetFileNameWithoutExtension( u.asset ) + ":" + u.obj + ( u.remake ? "(remake)" : "" ) ) ) + " |" );
        }
        File.WriteAllText( path , sb.ToString() );
        EditorUtility.RevealInFinder( path );
    }


    // ---- scanning ( static , so BuildStrip etc. can use it ) ----

    // DNA/ names a build of these scenes reads ( BuildStrip keeps just these )
    public static HashSet<string> UsedBy( string[] scenes )
    {
        // only read the build's own scenes and prefabs , + Resources prefabs ( can be spawned by name )
        var inBuild = new HashSet<string>( AssetDatabase.GetDependencies( scenes , true ) );
        inBuild.UnionWith( AssetDatabase.FindAssets( "t:Prefab" ).Select( AssetDatabase.GUIDToAssetPath ).Where( p => p.Contains( "/Resources/" ) ) );

        List<string> skipped , sources;
        Dictionary<string , HashSet<string>> objNames;
        var users = ReadUsers( out skipped , out sources , out objNames , inBuild );
        foreach ( var s in skipped ) Debug.LogWarning( "DNA Audit: couldn't read " + s + " , DNA its Forms use may get left out." );

        return new HashSet<string>( users.Where( kv => kv.Value.Any( u => !u.remake ) ).Select( kv => kv.Key ) );
    }


    // saveName -> Forms with it , from every scene and prefab file
    static Dictionary<string , List<User>> ReadUsers( out List<string> skipped , out List<string> sources , out Dictionary<string , HashSet<string>> objNames , HashSet<string> only = null )
    {
        skipped = new List<string>();

        sources = AssetDatabase.FindAssets( "t:Scene" ).Concat( AssetDatabase.FindAssets( "t:Prefab" ) )
            .Select( AssetDatabase.GUIDToAssetPath ).Distinct()
            .Where( p => p.StartsWith( "Assets/" ) && !p.StartsWith( "Assets/_StrippedForBuild/" ) ).ToList();

        var users = new Dictionary<string , List<User>>();       // saveName -> Forms with it
        objNames = new Dictionary<string , HashSet<string>>();    // asset -> every GameObject name in it ( for Terrain )

        if ( only != null ) sources = sources.Where( only.Contains ).ToList();

        try {
            for ( int i = 0; i < sources.Count; i++ ) {
                string asset = sources[i];
                if ( i % 20 == 0 ) EditorUtility.DisplayProgressBar( "DNA Audit" , asset , i / (float)sources.Count );

                var parsed = Parse( asset );
                if ( parsed == null ) { skipped.Add( asset ); continue; }
                objNames[asset] = parsed.names;
                foreach ( var f in parsed.forms ) Add( users , f.name , new User { asset = asset , obj = f.obj , remake = f.remake } );
            }
        }
        finally { EditorUtility.ClearProgressBar(); }

        return users;
    }


    class Parsed
    {
        public System.DateTime time;
        public HashSet<string> names = new HashSet<string>();
        public List<( string name , string obj , bool remake )> forms = new List<( string , string , bool )>();
    }

    // kept between scans , a file is only read again once it changes ( the scenes are ~2 GB of text )
    static readonly Dictionary<string , Parsed> cache = new Dictionary<string , Parsed>();

    // one pass over the file a line at a time : GameObject names , Forms' saveName / alwaysRemake , prefab overrides
    static Parsed Parse( string asset )
    {
        var time = File.GetLastWriteTimeUtc( asset );
        Parsed p;
        if ( cache.TryGetValue( asset , out p ) && p.time == time ) return p;

        p = new Parsed { time = time };
        var goNames = new Dictionary<string , string>();
        var forms = new List<string[]>();     // saveName , owner GameObject id , remake

        string type = null , id = null;
        string saveName = null , owner = null , over = null;
        bool remake = false , overRemake = false;
        var overNames = new List<string>();

        System.Action flush = () => {
            if ( type == "114" && !string.IsNullOrEmpty( saveName ) ) forms.Add( new[] { saveName , owner , remake ? "1" : "0" } );
            if ( type == "1001" ) foreach ( var v in overNames ) forms.Add( new[] { v , null , overRemake ? "1" : "0" } );
            saveName = owner = over = null; remake = overRemake = false; overNames.Clear();
        };

        try {
            using ( var reader = new StreamReader( asset ) ) {
                string line = reader.ReadLine();
                if ( line == null || !line.StartsWith( "%YAML" ) ) return null;

                while ( ( line = reader.ReadLine() ) != null ) {
                    if ( line.StartsWith( "--- !u!" ) ) {
                        flush();
                        int amp = line.IndexOf( " &" );
                        type = amp > 7 ? line.Substring( 7 , amp - 7 ) : null;
                        id = amp > 0 ? line.Substring( amp + 2 ).Split( ' ' )[0] : null;
                        continue;
                    }

                    if ( type == "1" ) {
                        if ( line.StartsWith( "  m_Name: " ) ) { string n = line.Substring( 10 ).Trim(); goNames[id] = n; p.names.Add( n ); }
                    } else if ( type == "114" ) {
                        if ( line.StartsWith( "  saveName: " ) ) saveName = line.Substring( 12 ).Trim();
                        else if ( line.StartsWith( "  alwaysRemake: " ) ) remake = line.EndsWith( "1" );
                        else if ( line.StartsWith( "  m_GameObject: {fileID: " ) ) owner = line.Substring( 25 ).TrimEnd( '}' );
                    } else if ( type == "1001" ) {
                        // prefab instance overrides : "propertyPath: x" then "value: y" on the next line
                        string t = line.TrimStart();
                        if ( t.StartsWith( "propertyPath: " ) ) over = t.Substring( 14 );
                        else if ( over != null && t.StartsWith( "value: " ) ) {
                            string v = t.Substring( 7 ).Trim();
                            if ( over == "saveName" && v.Length > 0 ) overNames.Add( v );
                            else if ( over == "m_Name" ) p.names.Add( v );
                            else if ( over == "alwaysRemake" ) overRemake = v == "1";
                            over = null;
                        }
                    }
                }
                flush();
            }
        }
        catch ( IOException ) { return null; }

        foreach ( var f in forms ) {
            string obj = "prefab override";
            if ( f[1] != null && !goNames.TryGetValue( f[1] , out obj ) ) obj = "?";
            p.forms.Add( ( f[0] , obj , f[2] == "1" ) );
        }

        cache[asset] = p;
        return p;
    }


    public static List<Dna> Scan( out List<string> skipped )
    {
        List<string> sources;
        Dictionary<string , HashSet<string>> objNames;
        var users = ReadUsers( out skipped , out sources , out objNames );

        // what each build pulls in : its scenes + every prefab they depend on , + Resources prefabs ( can be spawned by name )
        var buildScenes = EditorBuildSettings.scenes.Where( s => s.enabled ).Select( s => s.path ).ToArray();
        var demoScenes = EditorBuildSettings.scenes.Select( s => s.path ).Where( p => DemoScenes.Contains( Path.GetFileNameWithoutExtension( p ) ) ).ToArray();
        var resourcePrefabs = sources.Where( p => p.EndsWith( ".prefab" ) && p.Contains( "/Resources/" ) );
        var inDemo = new HashSet<string>( AssetDatabase.GetDependencies( demoScenes , true ).Concat( resourcePrefabs ) );
        var inBuild = new HashSet<string>( AssetDatabase.GetDependencies( buildScenes , true ).Concat( resourcePrefabs ) );

        var result = new List<Dna>();

        foreach ( string file in Directory.GetFiles( DnaFolder , "*.dna" ) ) {
            var d = new Dna { name = Path.GetFileNameWithoutExtension( file ) , path = file.Replace( '\\' , '/' ) , bytes = new FileInfo( file ).Length };
            List<User> u;
            if ( users.TryGetValue( d.name , out u ) ) d.users = u;
            var reading = d.users.Where( x => !x.remake ).ToList();

            if ( d.users.Count == 0 ) d.status = Status.Orphan;
            else if ( reading.Count == 0 ) d.status = Status.RemakeOnly;
            else if ( reading.Any( x => inDemo.Contains( x.asset ) ) ) d.status = Status.Demo;
            else if ( reading.Any( x => inBuild.Contains( x.asset ) ) ) d.status = Status.Build;
            else d.status = Status.Elsewhere;
            result.Add( d );
        }

        // Forms in a build that read a file that isn't there
        var have = new HashSet<string>( result.Select( d => d.name ) );
        foreach ( var kv in users ) {
            if ( have.Contains( kv.Key ) ) continue;
            var reading = kv.Value.Where( x => !x.remake && inBuild.Contains( x.asset ) ).ToList();
            if ( reading.Count > 0 ) result.Add( new Dna { name = kv.Key , path = "" , status = Status.Missing , users = reading } );
        }

        // terrain : <Island>_<Painter>.dna , used where a scene has both objects ( editor only either way )
        foreach ( string file in Directory.GetFiles( TerrainFolder , "*.dna" ) ) {
            string name = Path.GetFileNameWithoutExtension( file );
            var d = new Dna { name = name , path = file.Replace( '\\' , '/' ) , bytes = new FileInfo( file ).Length , terrain = true };
            int cut = name.IndexOf( '_' );
            if ( cut > 0 ) {
                string island = name.Substring( 0 , cut ) , painter = name.Substring( cut + 1 );
                foreach ( var kv in objNames.Where( kv => kv.Key.EndsWith( ".unity" ) && kv.Value.Contains( island ) && kv.Value.Contains( painter ) ) ) {
                    d.users.Add( new User { asset = kv.Key , obj = painter } );
                }
            }
            d.status = d.users.Count == 0 ? Status.Orphan
                     : d.users.Any( x => inDemo.Contains( x.asset ) ) ? Status.Demo
                     : d.users.Any( x => inBuild.Contains( x.asset ) ) ? Status.Build : Status.Elsewhere;
            result.Add( d );
        }

        return result.OrderBy( d => d.terrain ).ThenBy( d => d.status ).ThenByDescending( d => d.bytes ).ToList();
    }


    static void Add( Dictionary<string , List<User>> users , string name , User u )
    {
        List<User> l;
        if ( !users.TryGetValue( name , out l ) ) users[name] = l = new List<User>();
        l.Add( u );
    }

    static string MB( long b ) => ( b / 1048576.0 ).ToString( "0.0" ) + " MB";
}
