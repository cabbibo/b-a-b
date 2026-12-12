using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// ------------------------------------------------------------------------------------------------
// Bird Island / Perf Captures
//
// Opens the csv files PerfCapture writes ( F10 in game ) and shows :
//   - a top down MAP of where you flew , colored by any metric  ( where is it slow )
//   - a TIMELINE of that metric , scrub + shift drag to pick a range
//   - HOTSPOTS : the worst places , and which systems got more expensive there
//   - the selected FRAME broken down by system
//   - a SUMMARY table of every system ( avg / p95 / max / share of frame ) , optionally vs another capture
//   - the path drawn in the Scene view on the real island
// ------------------------------------------------------------------------------------------------

public class PerfCaptureWindow : EditorWindow
{
    [MenuItem( "Bird Island/Perf Captures" )]
    public static void Open()
    {
        GetWindow<PerfCaptureWindow>( "Perf Captures" ).Show();
    }

    // ---------------------------------------------------------------- data

    private class Channel
    {
        public string kind , category , label , name;
        public float[] v;

        // stats over the current range / scene filter
        public float avg , p95 , max , overFrac;
    }

    private class Capture
    {
        public string path , fileName;
        public string[] info;
        public string[] scenes;
        public int rows;
        public float[] t , x , y , z , fx , fz;
        public int[] scene;
        public bool[] mark;
        public List<Channel> ch = new List<Channel>();
        public Dictionary<string , Channel> byName = new Dictionary<string , Channel>();
        public Channel frame;

        public Channel Get( string n )
        {
            byName.TryGetValue( n , out var c );
            return c;
        }
    }

    private static Capture Load( string path )
    {
        var inv = CultureInfo.InvariantCulture;
        var lines = File.ReadAllLines( path );
        var cap = new Capture { path = path , fileName = Path.GetFileName( path ) };

        int li = 0;
        cap.info   = lines[li++].Split( ',' );
        cap.scenes = lines[li++].Split( ',' ).Skip( 1 ).ToArray();
        var head = lines[li++].Split( ',' );

        int n = lines.Length - li;
        while ( n > 0 && string.IsNullOrWhiteSpace( lines[li + n - 1] ) ) {
            n--;
        }

        cap.rows  = n;
        cap.t     = new float[n];
        cap.x     = new float[n];
        cap.y     = new float[n];
        cap.z     = new float[n];
        cap.fx    = new float[n];
        cap.fz    = new float[n];
        cap.scene = new int[n];
        cap.mark  = new bool[n];

        const int Fixed = 8;
        for ( int k = Fixed; k < head.Length; k++ ) {
            var p = head[k].Split( '|' );
            var c = new Channel {
                kind     = p.Length > 0 ? p[0] : "" ,
                category = p.Length > 1 ? p[1] : "" ,
                label    = p.Length > 2 ? p[2] : head[k] ,
                name     = p.Length > 3 ? p[3] : head[k] ,
                v        = new float[n]
            };
            cap.ch.Add( c );
            cap.byName[c.name] = c;
        }

        for ( int r = 0; r < n; r++ ) {
            var s = lines[li + r];
            int col = 0 , start = 0;
            for ( int i = 0; i <= s.Length; i++ ) {
                if ( i < s.Length && s[i] != ',' ) {
                    continue;
                }

                float f = 0;
                int len = i - start;
                if ( !( len == 1 && s[start] == '0' ) ) {
                    float.TryParse( s.AsSpan( start , len ) , NumberStyles.Float , inv , out f );
                }

                switch ( col ) {
                    case 0: cap.t[r]     = f; break;
                    case 1: cap.x[r]     = f; break;
                    case 2: cap.y[r]     = f; break;
                    case 3: cap.z[r]     = f; break;
                    case 4: cap.fx[r]    = f; break;
                    case 5: cap.fz[r]    = f; break;
                    case 6: cap.scene[r] = (int)f; break;
                    case 7: cap.mark[r]  = f > 0; break;
                    default:
                        if ( col - Fixed < cap.ch.Count ) {
                            cap.ch[col - Fixed].v[r] = f;
                        }

                        break;
                }

                col++;
                start = i + 1;
            }
        }

        cap.frame = cap.Get( "frame.ms" ) ?? cap.ch.FirstOrDefault();
        return cap;
    }

    // ---------------------------------------------------------------- state

    private string[] files = new string[0];
    private int fileIndex = -1 , compareIndex = -1;
    private Capture cap , cmp;

    private string metric = "frame.ms";
    private float targetFps = 60;
    private int sceneFilter = -1; // -1 = all
    private int rangeA , rangeB;  // inclusive row range
    private int selected = -1;
    private bool mapUseMax = true;
    private float hotspotCell = 60;
    private bool drawInScene = true;
    private bool showCode = true , showUnity = true , showScript = true , showCounts = true;
    private string tableFilter = "";

    private Texture2D mapTex;
    private bool mapDirty = true , statsDirty = true;
    private float mapMinX , mapMinZ , mapSize;
    private const int MapN = 256;
    private float[] cellVal;
    private int[] cellCount , cellRow;

    private Vector2 tableScroll , leftScroll;

    private struct Hotspot
    {
        public float cx , cz , avg;
        public int frames , worstRow;
        public string why;
    }

    private readonly List<Hotspot> hotspots = new List<Hotspot>();
    private int hoverHotspot = -1;

    private float budgetMs => 1000f / Mathf.Max( 1 , targetFps );

    private void OnEnable()
    {
        wantsMouseMove = true;
        RefreshFiles();
        SceneView.duringSceneGui += OnSceneGUI;
    }

    private void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
    }

    private void OnFocus()
    {
        RefreshFiles();
    }

    private void RefreshFiles()
    {
        string folder = PerfCapture.Folder;
        string current = cap != null ? cap.path : null;
        string currentCmp = cmp != null ? cmp.path : null;

        files = Directory.Exists( folder )
            ? Directory.GetFiles( folder , "*.csv" ).OrderByDescending( File.GetLastWriteTime ).ToArray()
            : new string[0];

        fileIndex    = current != null ? Array.IndexOf( files , current ) : -1;
        compareIndex = currentCmp != null ? Array.IndexOf( files , currentCmp ) : -1;

        if ( cap == null && files.Length > 0 ) {
            LoadIndex( 0 );
        }

        Repaint();
    }

    private void LoadIndex( int i )
    {
        try {
            cap = Load( files[i] );
            fileIndex   = i;
            rangeA      = 0;
            rangeB      = cap.rows - 1;
            selected    = -1;
            sceneFilter = -1;
            if ( cap.Get( metric ) == null ) {
                metric = "frame.ms";
            }

            if ( cap.info.Length > 6 && float.TryParse( cap.info[6] , NumberStyles.Float , CultureInfo.InvariantCulture , out float tf ) && tf > 0 ) {
                targetFps = tf;
            }
        } catch ( Exception e ) {
            Debug.LogError( "[Perf] couldn't read " + files[i] + " : " + e.Message );
            cap = null;
        }

        mapDirty = statsDirty = true;
    }

    private void LoadCompare( int i )
    {
        compareIndex = i;
        cmp = null;
        if ( i >= 0 ) {
            try {
                cmp = Load( files[i] );
            } catch ( Exception e ) {
                Debug.LogError( "[Perf] couldn't read " + files[i] + " : " + e.Message );
            }
        }

        statsDirty = true;
    }

    private bool InFilter( Capture c , int r )
    {
        if ( c == cap && ( r < rangeA || r > rangeB ) ) {
            return false;
        }

        if ( sceneFilter < 0 ) {
            return true;
        }

        // compare captures by scene NAME since indices differ between files
        string want = cap.scenes.Length > sceneFilter ? cap.scenes[sceneFilter] : null;
        int si = c.scene[r];
        return si < c.scenes.Length && c.scenes[si] == want;
    }

    // ---------------------------------------------------------------- gui

    private void OnGUI()
    {
        DrawToolbar();

        if ( cap == null ) {
            EditorGUILayout.HelpBox(
                "No captures yet.\n\nIn play mode press F9 to open the perf overlay and F10 to start / stop recording " +
                "( F8 drops a bookmark ). Captures are saved to :\n" + PerfCapture.Folder , MessageType.Info );
            return;
        }

        if ( statsDirty ) {
            ComputeStats( cap );
            if ( cmp != null ) {
                ComputeStats( cmp );
            }

            ComputeHotspots();
            statsDirty = false;
        }

        if ( mapDirty ) {
            BuildMap();
            mapDirty = false;
        }

        var full = new Rect( 0 , 44 , position.width , position.height - 44 );
        float timelineH = 130;
        float leftW = Mathf.Min( full.height - timelineH - 10 , position.width * 0.45f );

        var mapRect  = new Rect( 6 , full.y + 4 , leftW , leftW );
        var timeRect = new Rect( 6 , mapRect.yMax + 6 , position.width - 12 , timelineH );
        var rightRect = new Rect( mapRect.xMax + 8 , full.y + 4 , position.width - mapRect.xMax - 14 , mapRect.height );

        DrawMap( mapRect );
        DrawTimeline( timeRect );

        GUILayout.BeginArea( rightRect );
        DrawRight( rightRect.width );
        GUILayout.EndArea();
    }

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal( EditorStyles.toolbar );

        var names = files.Select( f => Path.GetFileNameWithoutExtension( f ) ).ToArray();
        int ni = EditorGUILayout.Popup( fileIndex , names , EditorStyles.toolbarPopup , GUILayout.Width( 260 ) );
        if ( ni != fileIndex && ni >= 0 ) {
            LoadIndex( ni );
        }

        GUILayout.Label( "vs" , GUILayout.Width( 18 ) );
        var cmpNames = new[] { "(nothing)" }.Concat( names ).ToArray();
        int ci = EditorGUILayout.Popup( compareIndex + 1 , cmpNames , EditorStyles.toolbarPopup , GUILayout.Width( 220 ) ) - 1;
        if ( ci != compareIndex ) {
            LoadCompare( ci );
        }

        if ( GUILayout.Button( "Refresh" , EditorStyles.toolbarButton , GUILayout.Width( 60 ) ) ) {
            RefreshFiles();
        }

        if ( GUILayout.Button( "Folder" , EditorStyles.toolbarButton , GUILayout.Width( 50 ) ) ) {
            Directory.CreateDirectory( PerfCapture.Folder );
            EditorUtility.RevealInFinder( PerfCapture.Folder + "/" );
        }

        if ( cap != null && GUILayout.Button( new GUIContent( "Report" , "Write the readable _report.md for this capture , copy it to the clipboard and open it" ) , EditorStyles.toolbarButton , GUILayout.Width( 55 ) ) ) {
            WriteReport();
        }

        GUILayout.FlexibleSpace();

        if ( cap != null ) {
            GUILayout.Label( cap.info.Length > 3 ? cap.info[1] + "  " + cap.info[2] + "  " + cap.info[3] : "" , EditorStyles.miniLabel );
        }

        EditorGUILayout.EndHorizontal();

        if ( cap == null ) {
            return;
        }

        EditorGUILayout.BeginHorizontal( EditorStyles.toolbar );

        // metric picker , grouped by kind / category
        if ( GUILayout.Button( "Metric : " + Label( metric ) , EditorStyles.toolbarDropDown , GUILayout.Width( 300 ) ) ) {
            var menu = new GenericMenu();
            foreach (var c in cap.ch) {
                string path = c.kind == "Frame" ? "Frame/" + c.label : c.kind + "/" + c.category + "/" + c.label.Replace( '/' , '∕' );
                string n = c.name;
                menu.AddItem( new GUIContent( path ) , n == metric , () => SetMetric( n ) );
            }

            menu.ShowAsContext();
        }

        var sceneNames = new[] { "all scenes" }.Concat( cap.scenes.Select( s => s.Replace( '/' , '∕' ) ) ).ToArray();
        int sf = EditorGUILayout.Popup( sceneFilter + 1 , sceneNames , EditorStyles.toolbarPopup , GUILayout.Width( 220 ) ) - 1;
        if ( sf != sceneFilter ) {
            sceneFilter = sf;
            mapDirty = statsDirty = true;
        }

        GUILayout.Label( "target fps" , GUILayout.Width( 62 ) );
        float tf = EditorGUILayout.FloatField( targetFps , EditorStyles.toolbarTextField , GUILayout.Width( 36 ) );
        if ( tf != targetFps ) {
            targetFps = Mathf.Max( 1 , tf );
            mapDirty = statsDirty = true;
        }

        bool mx = GUILayout.Toggle( mapUseMax , mapUseMax ? "map : worst" : "map : average" , EditorStyles.toolbarButton , GUILayout.Width( 90 ) );
        if ( mx != mapUseMax ) {
            mapUseMax = mx;
            mapDirty = true;
        }

        bool ds = GUILayout.Toggle( drawInScene , "draw in scene view" , EditorStyles.toolbarButton , GUILayout.Width( 120 ) );
        if ( ds != drawInScene ) {
            drawInScene = ds;
            SceneView.RepaintAll();
        }

        if ( rangeA > 0 || rangeB < cap.rows - 1 ) {
            if ( GUILayout.Button( "clear range" , EditorStyles.toolbarButton , GUILayout.Width( 80 ) ) ) {
                rangeA = 0;
                rangeB = cap.rows - 1;
                mapDirty = statsDirty = true;
            }
        }

        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();
    }

    private void SetMetric( string n )
    {
        metric = n;
        mapDirty = statsDirty = true;
        Repaint();
        SceneView.RepaintAll();
    }

    private string Label( string n )
    {
        var c = cap?.Get( n );
        return c == null ? n : ( c.kind == "Frame" ? c.label : c.category + " / " + c.label );
    }

    private void WriteReport()
    {
        WriteReport( cap , targetFps );
        ShowNotification( new GUIContent( "report copied + saved" ) );
    }

    // write the _report.md for a capture file , copy it to the clipboard and open it ( toolbar uses this )
    public static void ReportFor( string csvPath , float fps )
    {
        WriteReport( Load( csvPath ) , fps );
    }

    private static void WriteReport( Capture cap , float targetFps )
    {
        var d = new PerfReport.Data {
            fileName  = cap.fileName ,
            info      = cap.info ,
            scenes    = cap.scenes ,
            rows      = cap.rows ,
            t         = cap.t ,
            x         = cap.x ,
            y         = cap.y ,
            z         = cap.z ,
            scene     = cap.scene ,
            mark      = cap.mark ,
            targetFps = targetFps
        };

        foreach (var c in cap.ch) {
            d.cols.Add( new PerfReport.Col { kind = c.kind , category = c.category , label = c.label , name = c.name , v = c.v } );
        }

        string text = PerfReport.Build( d );
        string path = PerfCapture.ReportPath( cap.path );
        File.WriteAllText( path , text );
        EditorGUIUtility.systemCopyBuffer = text;
        EditorUtility.OpenWithDefaultApp( path );
        Debug.Log( "[Perf] report copied to clipboard + saved : " + path );
    }

    // ---------------------------------------------------------------- colors

    // dark blue -> green -> yellow -> red. t = 1 means "at the threshold"
    private static Color Ramp( float t )
    {
        t = Mathf.Max( 0 , t );
        if ( t < 0.5f ) {
            return Color.Lerp( new Color( 0.15f , 0.25f , 0.55f ) , new Color( 0.3f , 0.8f , 0.45f ) , t / 0.5f );
        }

        if ( t < 1f ) {
            return Color.Lerp( new Color( 0.3f , 0.8f , 0.45f ) , new Color( 1f , 0.85f , 0.25f ) , ( t - 0.5f ) / 0.5f );
        }

        return Color.Lerp( new Color( 1f , 0.85f , 0.25f ) , new Color( 1f , 0.2f , 0.2f ) , Mathf.Clamp01( ( t - 1f ) / 0.6f ) );
    }

    // what value counts as "bad" for the current metric
    private float Threshold( Channel c )
    {
        if ( c == null ) {
            return 1;
        }

        if ( c.kind == "Frame" ) {
            return budgetMs;
        }

        return Mathf.Max( c.p95 , c.kind == "Count" || c.kind == "Memory" ? 1 : 0.05f );
    }

    private string ThresholdText( Channel c )
    {
        return c != null && c.kind == "Frame"
            ? "yellow = budget " + budgetMs.ToString( "0.0" ) + " ms , red = 1.6x"
            : "yellow = this metric's worst 5% of frames";
    }

    // ---------------------------------------------------------------- stats

    private void ComputeStats( Capture c )
    {
        var idx = new List<int>( c.rows );
        for ( int r = 0; r < c.rows; r++ ) {
            if ( InFilter( c , r ) ) {
                idx.Add( r );
            }
        }

        var tmp = new float[idx.Count];
        float budget = budgetMs;
        foreach (var ch in c.ch) {
            double sum = 0;
            float max = 0;
            int over = 0;
            for ( int i = 0; i < idx.Count; i++ ) {
                float v = ch.v[idx[i]];
                tmp[i] = v;
                sum += v;
                if ( v > max ) {
                    max = v;
                }

                if ( v > budget ) {
                    over++;
                }
            }

            ch.avg = idx.Count > 0 ? (float)( sum / idx.Count ) : 0;
            ch.max = max;
            ch.overFrac = idx.Count > 0 ? over / (float)idx.Count : 0;
            if ( idx.Count > 0 ) {
                Array.Sort( tmp );
                ch.p95 = tmp[Mathf.Min( tmp.Length - 1 , (int)( tmp.Length * 0.95f ) )];
            } else {
                ch.p95 = 0;
            }
        }
    }

    // the worst places to be , and which systems are more expensive there than usual
    private void ComputeHotspots()
    {
        hotspots.Clear();
        var m = cap.Get( metric );
        if ( m == null ) {
            return;
        }

        var cells = new Dictionary<(int , int) , List<int>>();
        for ( int r = 0; r < cap.rows; r++ ) {
            if ( !InFilter( cap , r ) ) {
                continue;
            }

            var key = ( Mathf.FloorToInt( cap.x[r] / hotspotCell ) , Mathf.FloorToInt( cap.z[r] / hotspotCell ) );
            if ( !cells.TryGetValue( key , out var list ) ) {
                cells[key] = list = new List<int>();
            }

            list.Add( r );
        }

        var code = cap.ch.Where( c => c.kind == "Code" || c.kind == "Unity" || c.kind == "Script" ).ToList();
        var ranked = new List<Hotspot>();
        foreach (var kv in cells) {
            if ( kv.Value.Count < 20 ) {
                continue;
            }

            double s = 0;
            int worst = kv.Value[0];
            foreach (int r in kv.Value) {
                s += m.v[r];
                if ( m.v[r] > m.v[worst] ) {
                    worst = r;
                }
            }

            ranked.Add( new Hotspot {
                cx = ( kv.Key.Item1 + 0.5f ) * hotspotCell ,
                cz = ( kv.Key.Item2 + 0.5f ) * hotspotCell ,
                avg = (float)( s / kv.Value.Count ) ,
                frames = kv.Value.Count ,
                worstRow = worst ,
                why = Why( kv.Value , code )
            } );
        }

        ranked.Sort( ( a , b ) => b.avg.CompareTo( a.avg ) );
        hotspots.AddRange( ranked.Take( 8 ) );
    }

    // systems whose average in these frames is most above their average everywhere
    private string Why( List<int> rows , List<Channel> code )
    {
        var excess = new List<(float , string)>();
        foreach (var c in code) {
            if ( c.name == "unity.PlayerLoop" || c.name == "unity.EditorLoop" || c.category == "Wait" || c.category == "Perf tools" ) {
                continue;
            }

            double s = 0;
            foreach (int r in rows) {
                s += c.v[r];
            }

            float here = (float)( s / rows.Count );
            float d = here - c.avg;
            if ( d > 0.05f ) {
                excess.Add( ( d , c.label + " +" + d.ToString( "0.00" ) ) );
            }
        }

        excess.Sort( ( a , b ) => b.Item1.CompareTo( a.Item1 ) );
        return excess.Count == 0 ? "nothing stands out ( probably GPU / fill )" : string.Join( "   " , excess.Take( 3 ).Select( e => e.Item2 ) );
    }

    // ---------------------------------------------------------------- map

    private void BuildMap()
    {
        var m = cap.Get( metric );
        if ( m == null ) {
            return;
        }

        float minX = float.MaxValue , maxX = float.MinValue , minZ = float.MaxValue , maxZ = float.MinValue;
        for ( int r = 0; r < cap.rows; r++ ) {
            if ( !InFilter( cap , r ) ) {
                continue;
            }

            minX = Mathf.Min( minX , cap.x[r] );
            maxX = Mathf.Max( maxX , cap.x[r] );
            minZ = Mathf.Min( minZ , cap.z[r] );
            maxZ = Mathf.Max( maxZ , cap.z[r] );
        }

        if ( minX > maxX ) {
            minX = maxX = minZ = maxZ = 0;
        }

        float size = Mathf.Max( maxX - minX , maxZ - minZ , 10 ) * 1.08f;
        mapMinX = ( minX + maxX ) * 0.5f - size * 0.5f;
        mapMinZ = ( minZ + maxZ ) * 0.5f - size * 0.5f;
        mapSize = size;

        cellVal   = new float[MapN * MapN];
        cellCount = new int[MapN * MapN];
        cellRow   = new int[MapN * MapN];

        for ( int r = 0; r < cap.rows; r++ ) {
            if ( !InFilter( cap , r ) ) {
                continue;
            }

            int i = CellIndex( cap.x[r] , cap.z[r] );
            if ( i < 0 ) {
                continue;
            }

            float v = m.v[r];
            if ( cellCount[i] == 0 || ( mapUseMax ? v > cellVal[i] : false ) ) {
                if ( mapUseMax ) {
                    cellVal[i] = v;
                }

                cellRow[i] = r;
            }

            if ( !mapUseMax ) {
                cellVal[i] += v;
                if ( v > m.v[cellRow[i]] ) {
                    cellRow[i] = r;
                }
            }

            cellCount[i]++;
        }

        if ( !mapUseMax ) {
            for ( int i = 0; i < cellVal.Length; i++ ) {
                if ( cellCount[i] > 0 ) {
                    cellVal[i] /= cellCount[i];
                }
            }
        }

        if ( mapTex == null ) {
            mapTex = new Texture2D( MapN , MapN , TextureFormat.RGBA32 , false ) { filterMode = FilterMode.Point , wrapMode = TextureWrapMode.Clamp , hideFlags = HideFlags.HideAndDontSave };
        }

        float th = Threshold( m );
        var px = new Color32[MapN * MapN];
        var empty = new Color32( 24 , 24 , 28 , 255 );
        for ( int i = 0; i < px.Length; i++ ) {
            px[i] = empty;
        }

        // paint each visited cell , plus a 1 cell halo so thin paths stay readable
        for ( int pass = 0; pass < 2; pass++ ) {
            for ( int cz = 0; cz < MapN; cz++ ) {
                for ( int cx = 0; cx < MapN; cx++ ) {
                    int i = cz * MapN + cx;
                    if ( cellCount[i] == 0 ) {
                        continue;
                    }

                    Color c = Ramp( cellVal[i] / th );
                    if ( pass == 0 ) {
                        Color halo = c * 0.35f;
                        halo.a = 1;
                        for ( int dz = -1; dz <= 1; dz++ ) {
                            for ( int dx = -1; dx <= 1; dx++ ) {
                                int x2 = cx + dx , z2 = cz + dz;
                                if ( x2 < 0 || z2 < 0 || x2 >= MapN || z2 >= MapN || cellCount[z2 * MapN + x2] > 0 ) {
                                    continue;
                                }

                                px[z2 * MapN + x2] = halo;
                            }
                        }
                    } else {
                        px[i] = c;
                    }
                }
            }
        }

        mapTex.SetPixels32( px );
        mapTex.Apply( false );
    }

    private int CellIndex( float x , float z )
    {
        int cx = Mathf.FloorToInt( ( x - mapMinX ) / mapSize * MapN );
        int cz = Mathf.FloorToInt( ( z - mapMinZ ) / mapSize * MapN );
        if ( cx < 0 || cz < 0 || cx >= MapN || cz >= MapN ) {
            return -1;
        }

        return cz * MapN + cx;
    }

    private Vector2 MapToScreen( Rect r , float x , float z )
    {
        return new Vector2( r.x + ( x - mapMinX ) / mapSize * r.width , r.yMax - ( z - mapMinZ ) / mapSize * r.height );
    }

    private Vector2 ScreenToWorld( Rect r , Vector2 p )
    {
        return new Vector2( mapMinX + ( p.x - r.x ) / r.width * mapSize , mapMinZ + ( r.yMax - p.y ) / r.height * mapSize );
    }

    private void DrawMap( Rect r )
    {
        var m = cap.Get( metric );
        if ( mapTex != null ) {
            GUI.DrawTexture( r , mapTex );
        }

        // hotspot boxes
        for ( int h = 0; h < hotspots.Count; h++ ) {
            var hs = hotspots[h];
            var a = MapToScreen( r , hs.cx - hotspotCell * 0.5f , hs.cz + hotspotCell * 0.5f );
            var b = MapToScreen( r , hs.cx + hotspotCell * 0.5f , hs.cz - hotspotCell * 0.5f );
            var box = Rect.MinMaxRect( a.x , a.y , b.x , b.y );
            var col = h == hoverHotspot ? Color.white : new Color( 1 , 1 , 1 , 0.35f );
            DrawFrame( box , col );
            GUI.Label( new Rect( box.x + 2 , box.y , 30 , 16 ) , ( h + 1 ).ToString() , EditorStyles.whiteMiniLabel );
        }

        // bookmarks
        for ( int i = 0; i < cap.rows; i++ ) {
            if ( cap.mark[i] && InFilter( cap , i ) ) {
                var p = MapToScreen( r , cap.x[i] , cap.z[i] );
                EditorGUI.DrawRect( new Rect( p.x - 3 , p.y - 3 , 6 , 6 ) , Color.white );
                GUI.Label( new Rect( p.x + 4 , p.y - 8 , 40 , 16 ) , "mark" , EditorStyles.whiteMiniLabel );
            }
        }

        // selected frame + heading
        if ( selected >= 0 ) {
            var p = MapToScreen( r , cap.x[selected] , cap.z[selected] );
            var dir = new Vector2( cap.fx[selected] , -cap.fz[selected] ).normalized;
            Handles.color = Color.white;
            Handles.DrawAAPolyLine( 3 , p , p + dir * 18 );
            EditorGUI.DrawRect( new Rect( p.x - 4 , p.y - 4 , 8 , 8 ) , Color.white );
            EditorGUI.DrawRect( new Rect( p.x - 2 , p.y - 2 , 4 , 4 ) , Color.black );
        }

        // legend + scale
        GUI.Label( new Rect( r.x + 4 , r.y + 2 , r.width , 16 ) ,
            Label( metric ) + "  ( " + ( mapUseMax ? "worst frame per spot" : "average per spot" ) + " )" , EditorStyles.whiteMiniLabel );
        GUI.Label( new Rect( r.x + 4 , r.y + 16 , r.width , 16 ) , ThresholdText( m ) , EditorStyles.whiteMiniLabel );
        GUI.Label( new Rect( r.x + 4 , r.yMax - 16 , r.width , 16 ) , mapSize.ToString( "0" ) + " m across , north up" , EditorStyles.whiteMiniLabel );

        // hover + click
        var e = Event.current;
        if ( r.Contains( e.mousePosition ) && cellCount != null ) {
            var w = ScreenToWorld( r , e.mousePosition );
            int i = CellIndex( w.x , w.y );
            if ( i >= 0 && cellCount[i] > 0 ) {
                string tip = string.Format( "{0:0.00}  ( {1} frames )  at {2:0} , {3:0}" , cellVal[i] , cellCount[i] , w.x , w.y );
                var tr = new Rect( e.mousePosition.x + 12 , e.mousePosition.y - 4 , 260 , 18 );
                EditorGUI.DrawRect( tr , new Color( 0 , 0 , 0 , 0.8f ) );
                GUI.Label( tr , tip , EditorStyles.whiteMiniLabel );

                if ( e.type == EventType.MouseDown && e.button == 0 ) {
                    Select( cellRow[i] );
                    e.Use();
                }
            }

            if ( e.type == EventType.MouseMove ) {
                Repaint();
            }
        }
    }

    private static void DrawFrame( Rect r , Color c )
    {
        EditorGUI.DrawRect( new Rect( r.x , r.y , r.width , 1 ) , c );
        EditorGUI.DrawRect( new Rect( r.x , r.yMax - 1 , r.width , 1 ) , c );
        EditorGUI.DrawRect( new Rect( r.x , r.y , 1 , r.height ) , c );
        EditorGUI.DrawRect( new Rect( r.xMax - 1 , r.y , 1 , r.height ) , c );
    }

    private void Select( int row )
    {
        selected = row;
        Repaint();
        SceneView.RepaintAll();
    }

    // ---------------------------------------------------------------- timeline

    private bool dragging , dragRange;
    private int dragStart;

    private void DrawTimeline( Rect r )
    {
        EditorGUI.DrawRect( r , new Color( 0.12f , 0.12f , 0.14f ) );
        var m = cap.Get( metric );
        var f = cap.frame;
        if ( m == null || cap.rows == 0 ) {
            return;
        }

        float top = m.kind == "Frame" ? Mathf.Max( budgetMs * 2 , m.p95 * 1.2f ) : Mathf.Max( m.p95 * 2 , 0.01f );
        float th  = Threshold( m );
        int W = Mathf.Max( 1 , (int)r.width );

        for ( int px = 0; px < W; px++ ) {
            int a = (int)( (long)px * cap.rows / W );
            int b = Mathf.Max( a + 1 , (int)( (long)( px + 1 ) * cap.rows / W ) );
            float mx = 0 , fmx = 0;
            bool any = false , inRange = false;
            for ( int i = a; i < b && i < cap.rows; i++ ) {
                if ( sceneFilter >= 0 && !InFilterScene( i ) ) {
                    continue;
                }

                any = true;
                if ( m.v[i] > mx ) {
                    mx = m.v[i];
                }

                if ( f != null && f.v[i] > fmx ) {
                    fmx = f.v[i];
                }

                if ( i >= rangeA && i <= rangeB ) {
                    inRange = true;
                }
            }

            if ( !any ) {
                continue;
            }

            if ( !inRange ) {
                EditorGUI.DrawRect( new Rect( r.x + px , r.y , 1 , r.height ) , new Color( 0 , 0 , 0 , 0.35f ) );
            }

            if ( f != null && m != f ) {
                float fh = Mathf.Min( 1 , fmx / ( budgetMs * 2 ) ) * r.height;
                EditorGUI.DrawRect( new Rect( r.x + px , r.yMax - fh , 1 , fh ) , new Color( 1 , 1 , 1 , 0.08f ) );
            }

            float h = Mathf.Min( 1 , mx / top ) * r.height;
            var c = Ramp( mx / th );
            if ( !inRange ) {
                c *= 0.5f;
            }

            EditorGUI.DrawRect( new Rect( r.x + px , r.yMax - h , 1 , h ) , c );
        }

        // threshold line
        float ty = r.yMax - Mathf.Min( 1 , th / top ) * r.height;
        EditorGUI.DrawRect( new Rect( r.x , ty , r.width , 1 ) , new Color( 1 , 1 , 1 , 0.4f ) );
        GUI.Label( new Rect( r.x + 2 , ty - 14 , 200 , 16 ) , th.ToString( "0.00" ) + ( m.kind == "Frame" ? " ms budget" : " (p95)" ) , EditorStyles.whiteMiniLabel );
        GUI.Label( new Rect( r.x + 2 , r.y , 400 , 16 ) , "top " + top.ToString( "0.00" ) + "   click = pick frame , shift drag = pick range" , EditorStyles.whiteMiniLabel );

        // marks + scene changes
        int lastScene = -1;
        for ( int i = 0; i < cap.rows; i++ ) {
            float x = r.x + i / (float)cap.rows * r.width;
            if ( cap.mark[i] ) {
                EditorGUI.DrawRect( new Rect( x , r.y , 1 , r.height ) , Color.white );
            }

            if ( cap.scene[i] != lastScene ) {
                lastScene = cap.scene[i];
                EditorGUI.DrawRect( new Rect( x , r.y , 1 , r.height ) , new Color( 0.5f , 0.8f , 1f , 0.5f ) );
                string sn = lastScene < cap.scenes.Length ? cap.scenes[lastScene] : "?";
                GUI.Label( new Rect( x + 2 , r.yMax - 16 , 300 , 16 ) , sn , EditorStyles.whiteMiniLabel );
            }
        }

        if ( selected >= 0 ) {
            float x = r.x + selected / (float)cap.rows * r.width;
            EditorGUI.DrawRect( new Rect( x - 1 , r.y , 2 , r.height ) , new Color( 1 , 1 , 1 , 0.9f ) );
        }

        // input
        var e = Event.current;
        int RowAt( float mx ) => Mathf.Clamp( (int)( ( mx - r.x ) / r.width * cap.rows ) , 0 , cap.rows - 1 );

        if ( e.type == EventType.MouseDown && e.button == 0 && r.Contains( e.mousePosition ) ) {
            dragging  = true;
            dragRange = e.shift;
            dragStart = RowAt( e.mousePosition.x );
            if ( !dragRange ) {
                Select( dragStart );
            }

            e.Use();
        } else if ( e.type == EventType.MouseDrag && dragging ) {
            int row = RowAt( e.mousePosition.x );
            if ( dragRange ) {
                rangeA = Mathf.Min( dragStart , row );
                rangeB = Mathf.Max( dragStart , row );
            } else {
                Select( row );
            }

            e.Use();
            Repaint();
        } else if ( e.type == EventType.MouseUp && dragging ) {
            dragging = false;
            if ( dragRange ) {
                mapDirty = statsDirty = true;
            }

            e.Use();
        }
    }

    private bool InFilterScene( int r )
    {
        string want = cap.scenes.Length > sceneFilter ? cap.scenes[sceneFilter] : null;
        int si = cap.scene[r];
        return si < cap.scenes.Length && cap.scenes[si] == want;
    }

    // ---------------------------------------------------------------- right side

    private void DrawRight( float width )
    {
        leftScroll = EditorGUILayout.BeginScrollView( leftScroll );

        DrawOverview();
        GUILayout.Space( 6 );
        DrawHotspots();
        GUILayout.Space( 6 );
        DrawSelectedFrame();
        GUILayout.Space( 6 );
        DrawTable( width );

        EditorGUILayout.EndScrollView();
    }

    private void DrawOverview()
    {
        var f   = cap.frame;
        var cpu = cap.Get( "frame.cpuMain" );
        var gpu = cap.Get( "frame.gpu" );
        var rt  = cap.Get( "frame.cpuRender" );
        if ( f == null ) {
            return;
        }

        int n = 0;
        for ( int r = 0; r < cap.rows; r++ ) {
            if ( InFilter( cap , r ) ) {
                n++;
            }
        }

        EditorGUILayout.LabelField( "OVERVIEW" , EditorStyles.boldLabel );
        EditorGUILayout.LabelField( string.Format( "{0} frames , {1:0}s   avg {2:0.0} ms ( {3:0} fps )   p95 {4:0.0}   worst {5:0.0}   over budget {6:0}%" ,
            n , cap.rows > 0 ? cap.t[Mathf.Min( rangeB , cap.rows - 1 )] - cap.t[rangeA] : 0 , f.avg , 1000 / Mathf.Max( 0.01f , f.avg ) , f.p95 , f.max , f.overFrac * 100 ) );

        if ( cpu != null || gpu != null ) {
            float c = cpu != null ? cpu.avg : 0 , g = gpu != null ? gpu.avg : 0 , t = rt != null ? rt.avg : 0;
            string bound = g > c * 1.1f && g > t ? "GPU bound" : t > c ? "render thread bound" : "CPU bound";
            EditorGUILayout.LabelField( string.Format( "CPU main {0:0.0}   render thread {1:0.0}   GPU {2}   →  mostly {3}" ,
                c , t , g > 0 ? g.ToString( "0.0" ) : "n/a" , bound ) );
        }

        if ( cmp != null && cmp.frame != null ) {
            float d = f.avg - cmp.frame.avg;
            var old = GUI.color;
            GUI.color = d > 0.2f ? new Color( 1 , 0.5f , 0.45f ) : d < -0.2f ? new Color( 0.5f , 1 , 0.55f ) : Color.white;
            EditorGUILayout.LabelField( string.Format( "vs {0} : avg {1:0.0} ms ( {2}{3:0.00} ms )" , cmp.fileName , cmp.frame.avg , d >= 0 ? "+" : "" , d ) );
            GUI.color = old;
        }
    }

    private void DrawHotspots()
    {
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField( "HOTSPOTS  ( worst " + Label( metric ) + " by place )" , EditorStyles.boldLabel );
        GUILayout.Label( "cell m" , GUILayout.Width( 40 ) );
        float hc = EditorGUILayout.FloatField( hotspotCell , GUILayout.Width( 40 ) );
        if ( hc != hotspotCell && hc >= 5 ) {
            hotspotCell = hc;
            statsDirty = true;
        }

        EditorGUILayout.EndHorizontal();

        if ( hotspots.Count == 0 ) {
            EditorGUILayout.LabelField( "  not enough frames in one place yet" , EditorStyles.miniLabel );
        }

        var m = cap.Get( metric );
        float th = Threshold( m );
        hoverHotspot = -1;
        for ( int h = 0; h < hotspots.Count; h++ ) {
            var hs = hotspots[h];
            var rect = EditorGUILayout.GetControlRect( false , 30 );
            if ( rect.Contains( Event.current.mousePosition ) ) {
                hoverHotspot = h;
                EditorGUI.DrawRect( rect , new Color( 1 , 1 , 1 , 0.06f ) );
            }

            var c = Ramp( hs.avg / th );
            EditorGUI.DrawRect( new Rect( rect.x , rect.y + 2 , 4 , rect.height - 4 ) , c );
            GUI.Label( new Rect( rect.x + 8 , rect.y , rect.width , 16 ) ,
                string.Format( "{0}.  {1:0.00} avg   at {2:0} , {3:0}   {4} frames" , h + 1 , hs.avg , hs.cx , hs.cz , hs.frames ) , EditorStyles.boldLabel );
            GUI.Label( new Rect( rect.x + 22 , rect.y + 14 , rect.width , 16 ) , hs.why , EditorStyles.miniLabel );

            if ( Event.current.type == EventType.MouseDown && rect.Contains( Event.current.mousePosition ) ) {
                Select( hs.worstRow );
                if ( drawInScene ) {
                    FrameSceneView();
                }

                Event.current.Use();
            }
        }

        if ( Event.current.type == EventType.MouseMove ) {
            Repaint();
        }
    }

    private void DrawSelectedFrame()
    {
        EditorGUILayout.LabelField( "SELECTED FRAME" , EditorStyles.boldLabel );
        if ( selected < 0 ) {
            EditorGUILayout.LabelField( "  click the map or timeline" , EditorStyles.miniLabel );
            return;
        }

        int r = selected;
        string sn = cap.scene[r] < cap.scenes.Length ? cap.scenes[cap.scene[r]] : "?";
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField( string.Format( "  t {0:0.0}s   frame {1:0.0} ms   at {2:0} , {3:0} , {4:0}   {5}" ,
            cap.t[r] , cap.frame != null ? cap.frame.v[r] : 0 , cap.x[r] , cap.y[r] , cap.z[r] , sn ) );
        if ( GUILayout.Button( "show in scene" , GUILayout.Width( 100 ) ) ) {
            FrameSceneView();
        }

        EditorGUILayout.EndHorizontal();

        var list = cap.ch.Where( c => ( c.kind == "Code" || c.kind == "Script" || ( c.kind == "Unity" && c.name != "unity.PlayerLoop" ) ) && c.v[r] > 0.02f && c.category != "Perf tools" )
                      .OrderByDescending( c => c.v[r] ).Take( 14 ).ToList();
        float max = Mathf.Max( budgetMs * 0.5f , list.Count > 0 ? list[0].v[r] : 0 );
        foreach (var c in list) {
            var rect = EditorGUILayout.GetControlRect( false , 16 );
            float v = c.v[r];
            float typical = c.avg;
            var col = v > typical * 2 && v > 0.2f ? new Color( 1 , 0.45f , 0.35f ) : new Color( 0.45f , 0.65f , 1f );
            EditorGUI.DrawRect( new Rect( rect.x , rect.y + 2 , rect.width * 0.5f * Mathf.Clamp01( v / max ) , rect.height - 4 ) , col * new Color( 1 , 1 , 1 , 0.45f ) );
            GUI.Label( rect , "  " + c.label + ( c.kind == "Code" ? "" : "  (" + c.kind.ToLower() + ")" ) , EditorStyles.miniLabel );
            GUI.Label( new Rect( rect.xMax - 150 , rect.y , 150 , rect.height ) ,
                string.Format( "{0:0.00} ms   usually {1:0.00}" , v , typical ) , EditorStyles.miniLabel );

            if ( Event.current.type == EventType.MouseDown && rect.Contains( Event.current.mousePosition ) ) {
                SetMetric( c.name );
                Event.current.Use();
            }
        }
    }

    private void DrawTable( float width )
    {
        EditorGUILayout.LabelField( "EVERY SYSTEM  ( click a row to map it )" , EditorStyles.boldLabel );
        EditorGUILayout.BeginHorizontal();
        showCode   = GUILayout.Toggle( showCode   , "our code" , EditorStyles.miniButtonLeft );
        showScript = GUILayout.Toggle( showScript , "scripts"  , EditorStyles.miniButtonMid );
        showUnity  = GUILayout.Toggle( showUnity  , "engine"   , EditorStyles.miniButtonMid );
        showCounts = GUILayout.Toggle( showCounts , "counts"   , EditorStyles.miniButtonRight );
        tableFilter = EditorGUILayout.TextField( tableFilter , EditorStyles.toolbarSearchField );
        EditorGUILayout.EndHorizontal();

        float frameAvg = cap.frame != null ? Mathf.Max( 0.01f , cap.frame.avg ) : 1;
        bool hasCmp = cmp != null;

        var rows = cap.ch.Where( c =>
                ( c.kind == "Code" && showCode ) || ( c.kind == "Script" && showScript ) || ( c.kind == "Unity" && showUnity ) ||
                ( ( c.kind == "Count" || c.kind == "Memory" ) && showCounts ) )
            .Where( c => string.IsNullOrEmpty( tableFilter ) || c.label.IndexOf( tableFilter , StringComparison.OrdinalIgnoreCase ) >= 0 ||
                         c.category.IndexOf( tableFilter , StringComparison.OrdinalIgnoreCase ) >= 0 )
            .OrderByDescending( c => c.kind == "Count" || c.kind == "Memory" ? -1 : c.avg ).ThenBy( c => c.label ).ToList();

        var hdr = EditorGUILayout.GetControlRect( false , 16 );
        float nameW = width - ( hasCmp ? 330 : 250 );
        GUI.Label( new Rect( hdr.x , hdr.y , nameW , 16 ) , "system" , EditorStyles.miniBoldLabel );
        float cx = hdr.x + nameW;
        foreach (var hname in hasCmp ? new[] { "avg" , "p95" , "max" , "share" , "vs" } : new[] { "avg" , "p95" , "max" , "share" }) {
            GUI.Label( new Rect( cx , hdr.y , 60 , 16 ) , hname , EditorStyles.miniBoldLabel );
            cx += hname == "vs" ? 80 : 60;
        }

        foreach (var c in rows) {
            if ( c.max == 0 ) {
                continue;
            }

            var rect = EditorGUILayout.GetControlRect( false , 16 );
            bool isMs = c.kind == "Code" || c.kind == "Unity" || c.kind == "Script";
            if ( c.name == metric ) {
                EditorGUI.DrawRect( rect , new Color( 0.3f , 0.5f , 1f , 0.25f ) );
            }

            if ( isMs ) {
                float share = c.avg / frameAvg;
                EditorGUI.DrawRect( new Rect( rect.x , rect.y + 3 , nameW * Mathf.Clamp01( share * 2 ) , rect.height - 6 ) ,
                    Ramp( c.avg / ( budgetMs * 0.1f ) ) * new Color( 1 , 1 , 1 , 0.35f ) );
            }

            GUI.Label( new Rect( rect.x , rect.y , nameW , 16 ) , " " + c.label + "   " + c.category , EditorStyles.miniLabel );
            float x = rect.x + nameW;
            GUI.Label( new Rect( x , rect.y , 60 , 16 ) , Fmt( c.avg ) , EditorStyles.miniLabel ); x += 60;
            GUI.Label( new Rect( x , rect.y , 60 , 16 ) , Fmt( c.p95 ) , EditorStyles.miniLabel ); x += 60;
            GUI.Label( new Rect( x , rect.y , 60 , 16 ) , Fmt( c.max ) , EditorStyles.miniLabel ); x += 60;
            GUI.Label( new Rect( x , rect.y , 60 , 16 ) , isMs ? ( c.avg / frameAvg * 100 ).ToString( "0.0" ) + "%" : "" , EditorStyles.miniLabel ); x += 60;

            if ( hasCmp ) {
                var o = cmp.Get( c.name );
                if ( o != null ) {
                    float d = c.avg - o.avg;
                    var old = GUI.color;
                    bool worse = d > Mathf.Max( 0.05f , o.avg * 0.1f );
                    bool better = d < -Mathf.Max( 0.05f , o.avg * 0.1f );
                    if ( isMs ) {
                        GUI.color = worse ? new Color( 1 , 0.5f , 0.45f ) : better ? new Color( 0.5f , 1 , 0.55f ) : Color.white;
                    }

                    GUI.Label( new Rect( x , rect.y , 80 , 16 ) , ( d >= 0 ? "+" : "" ) + Fmt( d ) , EditorStyles.miniLabel );
                    GUI.color = old;
                } else {
                    GUI.Label( new Rect( x , rect.y , 80 , 16 ) , "new" , EditorStyles.miniLabel );
                }
            }

            if ( Event.current.type == EventType.MouseDown && rect.Contains( Event.current.mousePosition ) ) {
                SetMetric( c.name );
                Event.current.Use();
            }
        }
    }

    private static string Fmt( float v )
    {
        float a = Mathf.Abs( v );
        return a >= 100000 ? ( v / 1000000f ).ToString( "0.00" ) + "M" : a >= 1000 ? ( v / 1000f ).ToString( "0.0" ) + "k" : a >= 10 ? v.ToString( "0.0" ) : v.ToString( "0.00" );
    }

    // ---------------------------------------------------------------- scene view

    private void FrameSceneView()
    {
        var sv = SceneView.lastActiveSceneView;
        if ( sv == null || selected < 0 ) {
            return;
        }

        var p = new Vector3( cap.x[selected] , cap.y[selected] , cap.z[selected] );
        var fwd = new Vector3( cap.fx[selected] , 0 , cap.fz[selected] );
        if ( fwd.sqrMagnitude < 0.001f ) {
            fwd = Vector3.forward;
        }

        sv.LookAt( p , Quaternion.LookRotation( fwd.normalized + Vector3.down * 0.35f ) , 40 );
        sv.Repaint();
    }

    private void OnSceneGUI( SceneView sv )
    {
        if ( !drawInScene || cap == null || cap.rows < 2 ) {
            return;
        }

        var m = cap.Get( metric );
        if ( m == null ) {
            return;
        }

        float th = Threshold( m );
        int step = Mathf.Max( 1 , cap.rows / 4000 );

        for ( int i = step; i < cap.rows; i += step ) {
            int a = i - step;
            if ( !InFilter( cap , a ) || !InFilter( cap , i ) || cap.scene[a] != cap.scene[i] ) {
                continue;
            }

            var pa = new Vector3( cap.x[a] , cap.y[a] , cap.z[a] );
            var pb = new Vector3( cap.x[i] , cap.y[i] , cap.z[i] );
            if ( ( pa - pb ).sqrMagnitude > 2500 ) {
                continue; // teleport / respawn
            }

            float v = 0;
            for ( int k = a; k <= i; k++ ) {
                v = Mathf.Max( v , m.v[k] );
            }

            Handles.color = Ramp( v / th );
            Handles.DrawAAPolyLine( v > th ? 6 : 3 , pa , pb );
        }

        for ( int i = 0; i < cap.rows; i++ ) {
            if ( cap.mark[i] && InFilter( cap , i ) ) {
                var p = new Vector3( cap.x[i] , cap.y[i] , cap.z[i] );
                Handles.color = Color.white;
                Handles.DrawWireDisc( p , Vector3.up , 3 );
                Handles.Label( p + Vector3.up * 3 , "mark  " + cap.t[i].ToString( "0.0" ) + "s" );
            }
        }

        for ( int h = 0; h < hotspots.Count; h++ ) {
            var hs = hotspots[h];
            int r = hs.worstRow;
            var p = new Vector3( cap.x[r] , cap.y[r] , cap.z[r] );
            Handles.color = Ramp( hs.avg / th );
            Handles.DrawWireDisc( p , Vector3.up , hotspotCell * 0.5f );
            Handles.Label( p + Vector3.up * 6 , "hotspot " + ( h + 1 ) + "  " + hs.avg.ToString( "0.00" ) + "\n" + hs.why );
        }

        if ( selected >= 0 ) {
            var p = new Vector3( cap.x[selected] , cap.y[selected] , cap.z[selected] );
            Handles.color = Color.white;
            Handles.SphereHandleCap( 0 , p , Quaternion.identity , 2 , EventType.Repaint );
            Handles.DrawAAPolyLine( 3 , p , p + new Vector3( cap.fx[selected] , 0 , cap.fz[selected] ) * 10 );
            Handles.Label( p + Vector3.up * 3 , Label( metric ) + "  " + m.v[selected].ToString( "0.00" ) +
                ( cap.frame != null ? "\nframe " + cap.frame.v[selected].ToString( "0.0" ) + " ms" : "" ) );
        }
    }
}
