using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

// ------------------------------------------------------------------------------------------------
// PerfReport : turns a capture into a short markdown log you can read ( or hand to someone /
// Claude ) without opening the huge csv. Written next to every capture as *_report.md , and the
// Perf Captures window can regenerate it for older captures.
//
// Pure data in , string out : safe to run on a background thread.
// ------------------------------------------------------------------------------------------------

public static class PerfReport
{
    public class Col
    {
        public string kind , category , label , name;
        public float[] v;

        // filled while building
        public float avg , p50 , p95 , max;
    }

    public class Data
    {
        public string   fileName = "";
        public string[] info     = new string[0];
        public string[] scenes   = new string[0];
        public int      rows;
        public float[]  t , x , y , z;
        public int[]    scene;
        public bool[]   mark;
        public List<Col> cols = new List<Col>();
        public float    targetFps = 60;
    }

    private static readonly CultureInfo inv = CultureInfo.InvariantCulture;

    private static string F( float v )
    {
        float a = Math.Abs( v );
        if ( a >= 100000 ) {
            return ( v / 1000000f ).ToString( "0.00" , inv ) + "M";
        }

        if ( a >= 1000 ) {
            return ( v / 1000f ).ToString( "0.0" , inv ) + "k";
        }

        return a >= 10 ? v.ToString( "0.0" , inv ) : v.ToString( "0.00" , inv );
    }

    private static string Fs( string format , params object[] a ) => string.Format( inv , format , a );

    public static string Build( Data d )
    {
        var sb = new StringBuilder( 16 * 1024 );
        int n = d.rows;
        float budget = 1000f / Math.Max( 1 , d.targetFps );

        var byName = new Dictionary<string , Col>();
        foreach (var c in d.cols) {
            byName[c.name] = c;
            Stats( c , Enumerable.Range( 0 , n ) , out c.avg , out c.p50 , out c.p95 , out c.max );
        }

        Col Get( string s ) => byName.TryGetValue( s , out var c ) ? c : null;
        var frame  = Get( "frame.ms" );
        var cpu    = Get( "frame.cpuMain" );
        var render = Get( "frame.cpuRender" );
        var gpu    = Get( "frame.gpu" );
        var code   = Get( "frame.code" );
        var over   = Get( "frame.perfOverhead" );

        bool IsMs( Col c ) => c.kind == "Code" || c.kind == "Unity" || c.kind == "Script";
        bool Skip( Col c ) => c.category == "Perf tools" || c.name == "unity.PlayerLoop";

        var ours    = d.cols.Where( c => c.kind == "Code" && !Skip( c ) ).ToList();
        var engine  = d.cols.Where( c => c.kind == "Unity" && !Skip( c ) ).ToList();
        var scripts = d.cols.Where( c => c.kind == "Script" ).ToList();
        var counts  = d.cols.Where( c => c.kind == "Count" || c.kind == "Memory" ).ToList();
        var blame   = d.cols.Where( c => IsMs( c ) && !Skip( c ) && c.category != "Wait" && c.name != "unity.EditorLoop" ).ToList();

        // for "what's worse here" also look at gpu time , so gpu heavy places don't read as "nothing stands out"
        var placeBlame = new List<Col>( blame );
        if ( gpu != null && gpu.max > 0 ) {
            placeBlame.Add( gpu );
        }

        string Info( int i ) => d.info.Length > i ? d.info[i] : "?";
        float seconds = n > 0 ? d.t[n - 1] - d.t[0] : 0;

        // ------------------------------------------------ header
        sb.AppendLine( "# Perf capture report" );
        sb.AppendLine();
        sb.AppendLine( Fs( "- file: `{0}`" , d.fileName ) );
        sb.AppendLine( Fs( "- recorded: {0} , {1}" , Info( 1 ) , Info( 2 ) ) );
        sb.AppendLine( Fs( "- gpu: {0} , quality: {1} , resolution: {2} , targetFrameRate: {3} , vSyncCount: {4}" , Info( 3 ) , Info( 4 ) , Info( 5 ) , Info( 6 ) , Info( 7 ) ) );
        sb.AppendLine( Fs( "- length: {0:0.0}s , {1} frames , budget {2:0.0} ms ( {3:0} fps )" , seconds , n , budget , d.targetFps ) );
        sb.AppendLine( Fs( "- scenes: {0}" , string.Join( " → " , d.scenes ) ) );
        if ( Info( 2 ) == "editor" ) {
            sb.AppendLine( "- NOTE: recorded in the editor. Editor overhead inflates CPU numbers; compare relative costs, confirm absolutes in a development build." );
        }

        sb.AppendLine( "- units: ms unless noted. \"self\" = time inside a system minus nested measured systems. Engine rows are inclusive (they contain our code)." );
        sb.AppendLine();

        if ( n == 0 || frame == null ) {
            sb.AppendLine( "No frames recorded." );
            return sb.ToString();
        }

        // ------------------------------------------------ overview
        int overBudget = 0 , hitches = 0;
        for ( int r = 0; r < n; r++ ) {
            if ( frame.v[r] > budget ) {
                overBudget++;
            }

            if ( frame.v[r] > budget * 2 ) {
                hitches++;
            }
        }

        var all = Enumerable.Range( 0 , n );
        float p99 = Percentile( frame.v , all , 0.99f );

        sb.AppendLine( "## Overview" );
        sb.AppendLine();
        sb.AppendLine( Fs( "- frame: avg {0} ( {1:0} fps ) , median {2} , p95 {3} , p99 {4} , worst {5}" , F( frame.avg ) , 1000 / Math.Max( 0.01f , frame.avg ) , F( frame.p50 ) , F( frame.p95 ) , F( p99 ) , F( frame.max ) ) );
        sb.AppendLine( Fs( "- over budget: {0:0.0}% of frames , hitches (>2x budget): {1}" , 100f * overBudget / n , hitches ) );
        if ( cpu != null ) {
            sb.AppendLine( Fs( "- cpu main: avg {0} p95 {1} | render thread: avg {2} p95 {3} | gpu: {4}" ,
                F( cpu.avg ) , F( cpu.p95 ) , render != null ? F( render.avg ) : "?" , render != null ? F( render.p95 ) : "?" ,
                gpu != null && gpu.max > 0 ? "avg " + F( gpu.avg ) + " p95 " + F( gpu.p95 ) : "not available" ) );
        }

        sb.AppendLine( "- verdict: " + Verdict( frame , cpu , render , gpu , budget ) );
        if ( code != null ) {
            float tools = ours.Count == 0 ? 0 : d.cols.Where( c => c.category == "Perf tools" ).Sum( c => c.avg );
            sb.AppendLine( Fs( "- our measured code (self, all systems): avg {0} p95 {1} ( perf tools themselves: {2} , timing overhead est: {3} )" ,
                F( code.avg - tools ) , F( code.p95 ) , F( tools ) , over != null ? F( over.avg ) : "?" ) );
        }

        var cats = ours.GroupBy( c => c.category ).Select( g => ( g.Key , g.Sum( c => c.avg ) ) ).OrderByDescending( g => g.Item2 ).ToList();
        if ( cats.Count > 0 ) {
            sb.AppendLine( "- our code by category (avg self): " + string.Join( " , " , cats.Select( c => c.Key + " " + F( c.Item2 ) ) ) );
        }

        sb.AppendLine();

        // ------------------------------------------------ per scene
        if ( d.scenes.Length > 1 ) {
            sb.AppendLine( "## By scene" );
            sb.AppendLine();
            sb.AppendLine( "| scene | seconds | avg frame | p95 | over budget | top systems (avg) |" );
            sb.AppendLine( "|---|---|---|---|---|---|" );
            for ( int s = 0; s < d.scenes.Length; s++ ) {
                int si = s;
                var rows = all.Where( r => d.scene[r] == si ).ToList();
                if ( rows.Count < 10 ) {
                    continue;
                }

                Stats( frame , rows , out float a , out _ , out float p , out _ );
                int ob = rows.Count( r => frame.v[r] > budget );
                float secs = rows.Sum( r => frame.v[r] ) / 1000f;
                var top = blame.Where( c => c.kind != "Unity" ).Select( c => ( c , Avg( c.v , rows ) ) ).OrderByDescending( x => x.Item2 ).Take( 4 )
                               .Select( x => x.c.label + " " + F( x.Item2 ) );
                sb.AppendLine( Fs( "| {0} | {1:0} | {2} | {3} | {4:0}% | {5} |" , d.scenes[s] , secs , F( a ) , F( p ) , 100f * ob / rows.Count , string.Join( ", " , top ) ) );
            }

            sb.AppendLine();
        }

        // ------------------------------------------------ engine
        if ( engine.Count > 0 ) {
            sb.AppendLine( "## Engine breakdown (inclusive)" );
            sb.AppendLine();
            sb.AppendLine( "| marker | avg | p95 | max |" );
            sb.AppendLine( "|---|---|---|---|" );
            foreach (var c in engine.OrderByDescending( c => c.avg )) {
                if ( c.max < 0.05f ) {
                    continue;
                }

                sb.AppendLine( Fs( "| {0} | {1} | {2} | {3} |" , c.label , F( c.avg ) , F( c.p95 ) , F( c.max ) ) );
            }

            sb.AppendLine();
        }

        // ------------------------------------------------ our systems
        if ( ours.Count > 0 ) {
            // how much each system rises in slow frames vs normal frames : finds spiky systems
            var slow = all.Where( r => frame.v[r] > budget * 1.5f ).ToList();
            var fine = all.Where( r => frame.v[r] <= budget ).ToList();

            sb.AppendLine( "## Our systems (self ms, top 40 by avg)" );
            sb.AppendLine();
            sb.AppendLine( "| system | category | avg | p95 | max | share of frame | in slow frames vs normal |" );
            sb.AppendLine( "|---|---|---|---|---|---|---|" );
            foreach (var c in ours.OrderByDescending( c => c.avg ).Take( 40 )) {
                if ( c.max < 0.01f ) {
                    continue;
                }

                string spike = slow.Count >= 5 && fine.Count >= 5 ? F( Avg( c.v , slow ) ) + " vs " + F( Avg( c.v , fine ) ) : "-";
                sb.AppendLine( Fs( "| {0} | {1} | {2} | {3} | {4} | {5:0.0}% | {6} |" , c.label , c.category , F( c.avg ) , F( c.p95 ) , F( c.max ) ,
                    100 * c.avg / Math.Max( 0.01f , frame.avg ) , spike ) );
            }

            sb.AppendLine();
        }

        if ( scripts.Count > 0 ) {
            sb.AppendLine( "## Every script, unity auto markers (inclusive, top 25)" );
            sb.AppendLine();
            sb.AppendLine( "| script method | avg | p95 | max |" );
            sb.AppendLine( "|---|---|---|---|" );
            foreach (var c in scripts.OrderByDescending( c => c.avg ).Take( 25 )) {
                sb.AppendLine( Fs( "| {0} | {1} | {2} | {3} |" , c.label , F( c.avg ) , F( c.p95 ) , F( c.max ) ) );
            }

            sb.AppendLine();
        }

        // ------------------------------------------------ counts
        if ( counts.Count > 0 ) {
            sb.AppendLine( "## Counts and memory" );
            sb.AppendLine();
            sb.AppendLine( "| counter | avg | p95 | max |" );
            sb.AppendLine( "|---|---|---|---|" );
            foreach (var c in counts) {
                sb.AppendLine( Fs( "| {0} | {1} | {2} | {3} |" , c.label , F( c.avg ) , F( c.p95 ) , F( c.max ) ) );
            }

            var gc = Get( "stat.GC Allocated In Frame" );
            if ( gc != null && gc.avg > 0.5f ) {
                int allocFrames = all.Count( r => gc.v[r] > 0 );
                sb.AppendLine();
                sb.AppendLine( Fs( "GC: {0:0}% of frames allocate managed memory (avg {1} KB/frame). Steady per-frame allocation leads to GC.Collect hitches." ,
                    100f * allocFrames / n , F( gc.avg ) ) );
            }

            sb.AppendLine();
        }

        // ------------------------------------------------ hitches
        var worst = new List<int>();
        foreach (int r in all.OrderByDescending( r => frame.v[r] )) {
            if ( frame.v[r] <= budget * 1.25f || worst.Count >= 15 ) {
                break;
            }

            if ( worst.All( w => Math.Abs( d.t[w] - d.t[r] ) > 0.5f ) ) {
                worst.Add( r );
            }
        }

        if ( worst.Count > 0 ) {
            sb.AppendLine( "## Worst frames (spaced ≥0.5s apart)" );
            sb.AppendLine();
            sb.AppendLine( "| t (s) | scene | position | frame | cpu / gpu | biggest costs this frame (usual avg) |" );
            sb.AppendLine( "|---|---|---|---|---|---|" );
            foreach (int r in worst.OrderBy( r => d.t[r] )) {
                var top = blame.Where( c => c.v[r] > 0.05f )
                               .OrderByDescending( c => c.v[r] )
                               .Take( 5 ).Select( c => Fs( "{0} {1} ({2})" , c.label , F( c.v[r] ) , F( c.avg ) ) );
                sb.AppendLine( Fs( "| {0:0.0} | {1} | {2:0},{3:0},{4:0} | {5} | {6} / {7} | {8} |" , d.t[r] , SceneName( d , r ) ,
                    d.x[r] , d.y[r] , d.z[r] , F( frame.v[r] ) , cpu != null ? F( cpu.v[r] ) : "?" , gpu != null ? F( gpu.v[r] ) : "?" ,
                    string.Join( ", " , top ) ) );
            }

            sb.AppendLine();
        }

        // ------------------------------------------------ hotspots
        const float cell = 60;
        var cells = new Dictionary<(int , int , int) , List<int>>();
        for ( int r = 0; r < n; r++ ) {
            var k = ( (int)Math.Floor( d.x[r] / cell ) , (int)Math.Floor( d.z[r] / cell ) , d.scene[r] );
            if ( !cells.TryGetValue( k , out var l ) ) {
                cells[k] = l = new List<int>();
            }

            l.Add( r );
        }

        var spots = cells.Where( kv => kv.Value.Count >= 20 )
                         .Select( kv => ( kv.Key , rows: kv.Value , avg: Avg( frame.v , kv.Value ) ) )
                         .OrderByDescending( s => s.avg ).Take( 8 ).ToList();
        if ( spots.Count > 0 ) {
            sb.AppendLine( Fs( "## Hotspots by place ({0:0} m cells, ≥20 frames, by avg frame time)" , cell ) );
            sb.AppendLine();
            sb.AppendLine( "| center x,z | scene | frames | avg frame | p95 | systems above their usual here |" );
            sb.AppendLine( "|---|---|---|---|---|---|" );
            foreach (var s in spots) {
                float p = Percentile( frame.v , s.rows , 0.95f );
                sb.AppendLine( Fs( "| {0:0},{1:0} | {2} | {3} | {4} | {5} | {6} |" , ( s.Key.Item1 + 0.5f ) * cell , ( s.Key.Item2 + 0.5f ) * cell ,
                    SceneName( d , s.rows[0] ) , s.rows.Count , F( s.avg ) , F( p ) , Excess( placeBlame , s.rows ) ) );
            }

            sb.AppendLine();
        }

        // ------------------------------------------------ bookmarks
        var marks = all.Where( r => d.mark[r] ).ToList();
        if ( marks.Count > 0 ) {
            sb.AppendLine( "## Bookmarks (F8) , ±1s around each" );
            sb.AppendLine();
            sb.AppendLine( "| t (s) | scene | position | avg / worst frame | systems above their usual |" );
            sb.AppendLine( "|---|---|---|---|---|" );
            foreach (int m in marks) {
                var win = all.Where( r => Math.Abs( d.t[r] - d.t[m] ) <= 1 ).ToList();
                sb.AppendLine( Fs( "| {0:0.0} | {1} | {2:0},{3:0},{4:0} | {5} / {6} | {7} |" , d.t[m] , SceneName( d , m ) , d.x[m] , d.y[m] , d.z[m] ,
                    F( Avg( frame.v , win ) ) , F( win.Max( r => frame.v[r] ) ) , Excess( placeBlame , win ) ) );
            }

            sb.AppendLine();
        }

        // ------------------------------------------------ timeline
        sb.AppendLine( "## Timeline (5s buckets)" );
        sb.AppendLine();
        sb.AppendLine( "| t (s) | scene | avg frame | worst | top system (self avg) |" );
        sb.AppendLine( "|---|---|---|---|---|" );
        int startRow = 0;
        for ( int r = 1; r <= n; r++ ) {
            if ( r < n && d.t[r] - d.t[startRow] < 5 ) {
                continue;
            }

            var b = Enumerable.Range( startRow , r - startRow ).ToList();
            var top = ours.Select( c => ( c , Avg( c.v , b ) ) ).OrderByDescending( x => x.Item2 ).FirstOrDefault();
            sb.AppendLine( Fs( "| {0:0} | {1} | {2} | {3} | {4} |" , d.t[startRow] , SceneName( d , startRow ) , F( Avg( frame.v , b ) ) ,
                F( b.Max( i => frame.v[i] ) ) , top.c != null ? top.c.label + " " + F( top.Item2 ) : "-" ) );
            startRow = r;
        }

        return sb.ToString();
    }

    private static string Verdict( Col frame , Col cpu , Col render , Col gpu , float budget )
    {
        if ( frame.avg <= budget * 0.9f && frame.p95 <= budget * 1.1f ) {
            return "comfortably within budget on average; look at the hitch list for spikes.";
        }

        float c = cpu != null ? cpu.avg : 0 , r = render != null ? render.avg : 0 , g = gpu != null ? gpu.avg : 0;
        if ( g > 0 && g > c * 1.1f && g > r ) {
            return Fs( "GPU bound (gpu {0} vs cpu {1}). CPU-side work won't help much; look at shaders, overdraw, compute passes, resolution, post.", F( g ) , F( c ) );
        }

        if ( r > c ) {
            return Fs( "render thread bound (render {0} vs main {1}). Too many draw calls / set pass calls / batches.", F( r ) , F( c ) );
        }

        return Fs( "CPU main thread bound (main {0}{1}). The system tables below say where it goes.", F( c ) , g > 0 ? " vs gpu " + F( g ) : "" );
    }

    private static string SceneName( Data d , int r )
    {
        int s = d.scene[r];
        if ( s < 0 || s >= d.scenes.Length ) {
            return "?";
        }

        // "BaseScene+MountainIsland" -> "MountainIsland" keeps tables narrow
        string n = d.scenes[s];
        int plus = n.LastIndexOf( '+' );
        return plus >= 0 ? n.Substring( plus + 1 ) : n;
    }

    private static string Excess( List<Col> cols , List<int> rows )
    {
        var e = cols.Select( c => ( c , d: Avg( c.v , rows ) - c.avg ) ).Where( x => x.d > 0.05f ).OrderByDescending( x => x.d ).Take( 4 )
                    .Select( x => x.c.label + " +" + F( x.d ) ).ToList();
        return e.Count == 0 ? "nothing stands out" : string.Join( ", " , e );
    }

    private static float Avg( float[] v , List<int> rows )
    {
        if ( rows.Count == 0 ) {
            return 0;
        }

        double s = 0;
        foreach (int r in rows) {
            s += v[r];
        }

        return (float)( s / rows.Count );
    }

    private static float Percentile( float[] v , IEnumerable<int> rows , float p )
    {
        var a = rows.Select( r => v[r] ).ToArray();
        if ( a.Length == 0 ) {
            return 0;
        }

        Array.Sort( a );
        return a[Math.Min( a.Length - 1 , (int)( a.Length * p ) )];
    }

    private static void Stats( Col c , IEnumerable<int> rows , out float avg , out float p50 , out float p95 , out float max )
    {
        var a = rows.Select( r => c.v[r] ).ToArray();
        if ( a.Length == 0 ) {
            avg = p50 = p95 = max = 0;
            return;
        }

        double s = 0;
        foreach (var x in a) {
            s += x;
        }

        Array.Sort( a );
        avg = (float)( s / a.Length );
        p50 = a[a.Length / 2];
        p95 = a[Math.Min( a.Length - 1 , (int)( a.Length * 0.95f ) )];
        max = a[a.Length - 1];
    }
}
