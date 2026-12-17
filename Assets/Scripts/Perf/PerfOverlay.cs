#if UNITY_EDITOR || DEVELOPMENT_BUILD || PERF_TOOLS
#define PERF_ON
#endif

using System.Collections.Generic;
using System.Text;
using UnityEngine;

// ------------------------------------------------------------------------------------------------
// PerfOverlay : in game "what is costing what" panel. Spawns itself in the editor + dev builds.
//
//   F10       cycle : off -> compact -> full -> off
//   Shift+F10 find unity's per script markers ( every MonoBehaviour's Update , no code changes )
//   F7        start / stop recording a capture ( see Window / BE A BIRD / Perf Captures )
//   F8        drop a bookmark into the recording
//
// When it is off it does nothing at all. When it is on , its own cost is shown at the bottom.
// ------------------------------------------------------------------------------------------------

public class PerfOverlay : MonoBehaviour
{
    public enum Mode
    {
        Off,
        Compact,
        Full
    }

    [Header( "Keys" )]
    public KeyCode toggleKey   = KeyCode.F10;
    public KeyCode recordKey   = KeyCode.F7;
    public KeyCode bookmarkKey = KeyCode.F8;

    [Header( "Budget" )]
    [Tooltip( "Frame rate we are aiming for. Everything is colored against this budget." )]
    public float targetFps = 60;

    [Tooltip( "A single system above this many ms ( avg ) shows red , above half of it yellow." )]
    public float hotSystemMs = 1.0f;

    [Header( "Look" )]
    public Mode  mode       = Mode.Off;
    public float uiScale    = 0; // 0 = auto from screen height
    public int   topSystems = 18;
    public bool  showTotalInsteadOfSelf;

    private const int GraphW = 300;
    private const int GraphH = 80;

    private Texture2D  graphTex;
    private Color32[]  graphPixels;
    private Texture2D  white;
    private readonly float[] histFrame = new float[GraphW];
    private readonly float[] histGpu   = new float[GraphW];
    private readonly float[] histCode  = new float[GraphW];
    private int histHead;

    private GUIStyle label;
    private GUIStyle labelRight;
    private GUIStyle header;
    private GUIStyle footer;

    private bool collectingRequested;
    private int  lastRefreshFrame = -1;
    private float nextRefresh;

    private PerfSampler s_gui;
    private PerfSampler s_update;

    // cached display rows , rebuilt a few times a second
    private struct Row
    {
        public string left;
        public string right;
        public float  ms;     // for the bar
        public Color  color;
        public bool   heading;
    }

    private readonly List<Row>         rows    = new List<Row>();
    private readonly List<PerfChannel> sortBuf = new List<PerfChannel>();
    private string headLine  = "";
    private string boundLine = "";
    private Color  boundColor;
    private string footLine  = "";
    private string discoverNote = "";

#if PERF_ON
    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.AfterSceneLoad )]
    private static void Spawn()
    {
        if ( FindObjectOfType<PerfOverlay>() != null ) {
            return;
        }

        var go = new GameObject( "[Perf Overlay]" );
        DontDestroyOnLoad( go );
        go.AddComponent<PerfOverlay>();
    }
#endif

    private float budgetMs => 1000f / Mathf.Max( 1 , targetFps );

    private void Awake()
    {
        useGUILayout = false;
        instance = this;
        s_gui    = Perf.Sampler( "PerfOverlay.OnGUI"  , "Perf tools" );
        s_update = Perf.Sampler( "PerfOverlay.Update" , "Perf tools" );
    }

    private void OnDisable()
    {
        SetCollect( false );
    }

    private void SetCollect( bool on )
    {
        if ( on == collectingRequested ) {
            return;
        }

        collectingRequested = on;
        if ( on ) {
            Perf.RequestCollect();
        } else {
            Perf.ReleaseCollect();
        }
    }

    private void Update()
    {
        using var _p = s_update.Auto();

        bool shift = Input.GetKey( KeyCode.LeftShift ) || Input.GetKey( KeyCode.RightShift );

        if ( Input.GetKeyDown( toggleKey ) ) {
            if ( shift ) {
                if ( mode == Mode.Off ) {
                    mode = Mode.Full;
                }

                pendingDiscover = 2; // collecting has to be running first
            } else {
                mode = (Mode)( ( (int)mode + 1 ) % 3 );
            }
        }

        if ( Input.GetKeyDown( recordKey ) ) {
            PerfCapture.Toggle();
        }

        if ( Input.GetKeyDown( bookmarkKey ) ) {
            PerfCapture.Mark();
        }

        SetCollect( mode != Mode.Off );

        if ( mode == Mode.Off || !Perf.collecting ) {
            return;
        }

        if ( pendingDiscover > 0 && --pendingDiscover == 0 ) {
            int found = Perf.DiscoverScriptMarkers();
            discoverNote = found > 0 ? "found " + found + " script markers" : "no new script markers found";
        }

        PushHistory();

        if ( Time.unscaledTime >= nextRefresh ) {
            nextRefresh = Time.unscaledTime + Perf.refreshInterval * 0.5f;
            RebuildRows();
        }
    }

    private int pendingDiscover;

    // for the editor toolbar
    public static PerfOverlay instance { get; private set; }

    public void FindScriptMarkers()
    {
        if ( mode == Mode.Off ) {
            mode = Mode.Full;
        }

        pendingDiscover = 2;
    }

    // ---------------------------------------------------------------- graph

    private void PushHistory()
    {
        if ( Perf.frameCount == lastRefreshFrame ) {
            return;
        }

        lastRefreshFrame = Perf.frameCount;

        histFrame[histHead] = Perf.frameMs.value;
        histGpu[histHead]   = Perf.gpuMs.value;
        histCode[histHead]  = Perf.codeSelfMs.value - ( s_gui.value + s_update.value );
        histHead = ( histHead + 1 ) % GraphW;

        if ( graphTex == null ) {
            graphTex = new Texture2D( GraphW , GraphH , TextureFormat.RGBA32 , false ) { filterMode = FilterMode.Point , wrapMode = TextureWrapMode.Clamp };
            graphPixels = new Color32[GraphW * GraphH];
        }

        float budget = budgetMs;
        float top    = budget * 2; // graph shows 0 .. 2x budget
        int budgetY  = Mathf.RoundToInt( GraphH * budget / top );

        var bg     = new Color32( 0 , 0 , 0 , 0 );
        var cCode  = new Color32( 120 , 170 , 255 , 255 );
        var cGpu   = new Color32( 255 , 120 , 255 , 255 );
        var cLine  = new Color32( 255 , 255 , 255 , 120 );

        for ( int x = 0; x < GraphW; x++ ) {
            int i = ( histHead + x ) % GraphW;
            float f = histFrame[i];
            int fh   = Mathf.Clamp( Mathf.RoundToInt( GraphH * f / top ) , 0 , GraphH );
            int ch   = Mathf.Clamp( Mathf.RoundToInt( GraphH * histCode[i] / top ) , 0 , fh );
            int gy   = Mathf.Clamp( Mathf.RoundToInt( GraphH * histGpu[i] / top ) , 0 , GraphH - 1 );
            Color32 cf = Heat32( f / budget );

            for ( int y = 0; y < GraphH; y++ ) {
                Color32 c = bg;
                if ( y < ch ) {
                    c = cCode;
                } else if ( y < fh ) {
                    c = cf;
                }

                if ( y == budgetY ) {
                    c = cLine;
                }

                if ( histGpu[i] > 0 && y == gy ) {
                    c = cGpu;
                }

                graphPixels[y * GraphW + x] = c;
            }
        }

        graphTex.SetPixels32( graphPixels );
        graphTex.Apply( false );
    }

    // green under budget , yellow near it , red over
    public static Color Heat( float t )
    {
        if ( t < 0.75f ) {
            return new Color( 0.35f , 0.85f , 0.45f );
        }

        if ( t < 1.0f ) {
            return Color.Lerp( new Color( 0.35f , 0.85f , 0.45f ) , new Color( 1f , 0.85f , 0.25f ) , ( t - 0.75f ) / 0.25f );
        }

        return Color.Lerp( new Color( 1f , 0.85f , 0.25f ) , new Color( 1f , 0.3f , 0.25f ) , Mathf.Clamp01( ( t - 1f ) / 0.5f ) );
    }

    private static Color32 Heat32( float t ) => Heat( t );

    // ---------------------------------------------------------------- rows

    private void RebuildRows()
    {
        rows.Clear();
        float budget = budgetMs;

        float frame  = Perf.frameMs.shownAvg;
        float cpu    = Perf.cpuMainMs.shownAvg;
        float render = Perf.cpuRenderMs.shownAvg;
        float gpu    = Perf.gpuMs.shownAvg;
        float tools  = s_gui.shownAvg + s_update.shownAvg;
        float code   = Perf.codeSelfMs.shownAvg - tools;

        headLine = string.Format( "{0:0} fps   frame {1:0.0} ms  (peak {2:0.0})   budget {3:0.0} ms" ,
            1000f / Mathf.Max( frame , 0.01f ) , frame , Perf.frameMs.shownPeak , budget );

        // what is limiting us
        if ( gpu > 0 && gpu > cpu * 1.1f && gpu > render * 1.1f && gpu > budget * 0.75f ) {
            boundLine  = string.Format( "GPU bound   gpu {0:0.0}  cpu {1:0.0}  render thread {2:0.0}" , gpu , cpu , render );
            boundColor = Heat( gpu / budget );
        } else if ( render > cpu && render > budget * 0.75f ) {
            boundLine  = string.Format( "Render thread bound   render {0:0.0}  cpu {1:0.0}  gpu {2:0.0}" , render , cpu , gpu );
            boundColor = Heat( render / budget );
        } else if ( cpu > budget * 0.75f ) {
            boundLine  = string.Format( "CPU bound   cpu {0:0.0}  render thread {1:0.0}  gpu {2:0.0}" , cpu , render , gpu );
            boundColor = Heat( cpu / budget );
        } else {
            boundLine  = string.Format( "under budget   cpu {0:0.0}  render thread {1:0.0}  gpu {2}" , cpu , render , gpu > 0 ? gpu.ToString( "0.0" ) : "n/a" );
            boundColor = Heat( Mathf.Max( cpu , gpu ) / budget );
        }

        if ( mode == Mode.Full ) {
            AddEngineRows( budget );
        }

        AddCodeRows( code , mode == Mode.Full ? topSystems : 6 );

        if ( mode == Mode.Full ) {
            AddScriptRows();
            AddCountRows();
        }

        var sb = new StringBuilder();
        sb.AppendFormat( "overlay {0:0.00} ms   timing overhead ~{1:0.00} ms ({2:0} ns/scope)" , tools , Perf.overheadMs.shownAvg , Perf.nsPerScope );
        if ( PerfCapture.recording ) {
            sb.AppendFormat( "\n<color=#ff5555>● REC</color> {0:0}s  {1} frames  {2} marks   F7 stop  F8 mark" , PerfCapture.seconds , PerfCapture.frames , PerfCapture.marks );
        } else {
            sb.Append( "\nF7 record   F10 mode   Shift+F10 find script markers" );
            if ( !string.IsNullOrEmpty( PerfCapture.status ) ) {
                sb.Append( "   " ).Append( PerfCapture.status );
            }
        }

        if ( discoverNote.Length > 0 ) {
            sb.Append( "\n" ).Append( discoverNote );
        }

        footLine = sb.ToString();
    }

    private void AddEngineRows( float budget )
    {
        rows.Add( new Row { left = "WHERE THE FRAME GOES  (engine, inclusive ms)" , heading = true } );
        foreach (var c in Perf.channels) {
            if ( c.kind != PerfKind.Unity || !c.everNonZero || c.name == "unity.PlayerLoop" ) {
                continue;
            }

            if ( c.shownAvg < 0.05f && c.shownPeak < 0.5f ) {
                continue;
            }

            rows.Add( new Row {
                left  = "  " + c.label ,
                right = string.Format( "{0,6:0.00}  pk {1,6:0.00}" , c.shownAvg , c.shownPeak ) ,
                ms    = c.shownAvg ,
                color = c.category == "Wait" ? new Color( 0.6f , 0.6f , 0.6f ) : Heat( c.shownAvg / ( budget * 0.5f ) )
            } );
        }
    }

    private void AddCodeRows( float code , int count )
    {
        // category totals
        var totals = new Dictionary<string , float>();
        sortBuf.Clear();
        foreach (var c in Perf.channels) {
            if ( c.kind != PerfKind.Code || c.category == "Perf tools" || !c.everNonZero ) {
                continue;
            }

            totals.TryGetValue( c.category , out float t );
            totals[c.category] = t + c.shownAvg;
            sortBuf.Add( c );
        }

        rows.Add( new Row { left = string.Format( "OUR CODE  {0:0.00} ms  ({1})" , code , showTotalInsteadOfSelf ? "total" : "self" ) , heading = true } );

        var cats = new List<KeyValuePair<string , float>>( totals );
        cats.Sort( ( a , b ) => b.Value.CompareTo( a.Value ) );
        var sb = new StringBuilder( "  " );
        foreach (var kv in cats) {
            if ( kv.Value < 0.01f ) {
                continue;
            }

            sb.AppendFormat( "{0} {1:0.00}   " , kv.Key , kv.Value );
        }

        rows.Add( new Row { left = sb.ToString() , color = new Color( 0.75f , 0.8f , 1f ) } );

        bool total = showTotalInsteadOfSelf;
        sortBuf.Sort( ( a , b ) => Value( b , total ).CompareTo( Value( a , total ) ) );

        for ( int i = 0; i < Mathf.Min( count , sortBuf.Count ); i++ ) {
            var c = sortBuf[i];
            var s = c as PerfSampler;
            float v = Value( c , total );
            if ( v < 0.005f && c.shownPeak < 0.05f ) {
                break;
            }

            string extra = s != null && s.work > 0 ? "  n " + s.work : s != null && s.calls > 1 ? "  x" + s.calls : "";
            rows.Add( new Row {
                left  = "  " + c.label + extra ,
                right = string.Format( "{0,6:0.00}  pk {1,6:0.00}" , v , c.shownPeak ) ,
                ms    = v ,
                color = Heat( v / hotSystemMs * 0.75f )
            } );
        }
    }

    private static float Value( PerfChannel c , bool total )
    {
        // total ms isn't windowed , use last frame for that view
        return total && c is PerfSampler s ? s.totalMs : c.shownAvg;
    }

    private void AddScriptRows()
    {
        sortBuf.Clear();
        foreach (var c in Perf.channels) {
            if ( c.kind == PerfKind.Script && c.everNonZero ) {
                sortBuf.Add( c );
            }
        }

        if ( sortBuf.Count == 0 ) {
            return;
        }

        sortBuf.Sort( ( a , b ) => b.shownAvg.CompareTo( a.shownAvg ) );
        rows.Add( new Row { left = "EVERY SCRIPT  (unity markers, inclusive ms)" , heading = true } );
        for ( int i = 0; i < Mathf.Min( 10 , sortBuf.Count ); i++ ) {
            var c = sortBuf[i];
            if ( c.shownAvg < 0.01f ) {
                break;
            }

            rows.Add( new Row {
                left  = "  " + c.label ,
                right = string.Format( "{0,6:0.00}  pk {1,6:0.00}" , c.shownAvg , c.shownPeak ) ,
                ms    = c.shownAvg ,
                color = Heat( c.shownAvg / hotSystemMs * 0.75f )
            } );
        }
    }

    private void AddCountRows()
    {
        rows.Add( new Row { left = "COUNTS" , heading = true } );
        var sb = new StringBuilder();
        int onLine = 0;
        foreach (var c in Perf.channels) {
            if ( ( c.kind != PerfKind.Count && c.kind != PerfKind.Memory ) || !c.everNonZero ) {
                continue;
            }

            float v = c.shownAvg;
            string s = v >= 100000 ? ( v / 1000000f ).ToString( "0.00" ) + "M" : v >= 1000 ? ( v / 1000f ).ToString( "0.0" ) + "k" : v.ToString( "0.#" );

            // gc alloc every frame is a smell , call it out
            bool bad = c.name == "stat.GC Allocated In Frame" && v > 1;
            sb.Append( bad ? "<color=#ffaa44>" : "" ).Append( c.label ).Append( ' ' ).Append( s ).Append( bad ? "</color>" : "" ).Append( "    " );

            if ( ++onLine == 3 ) {
                rows.Add( new Row { left = "  " + sb , color = Color.white } );
                sb.Clear();
                onLine = 0;
            }
        }

        if ( sb.Length > 0 ) {
            rows.Add( new Row { left = "  " + sb , color = Color.white } );
        }
    }

    // ---------------------------------------------------------------- drawing

    private void OnGUI()
    {
        var et = Event.current.type;
        if ( mode == Mode.Off || et != EventType.Repaint && et != EventType.MouseDown && et != EventType.MouseUp ) {
            return;
        }

        using var _p = s_gui.Auto();

        if ( white == null ) {
            white = Texture2D.whiteTexture;
        }

        if ( label == null ) {
            label = new GUIStyle( GUI.skin.label ) { fontSize = 12 , richText = true , wordWrap = false , clipping = TextClipping.Clip };
            label.normal.textColor = Color.white;
            labelRight = new GUIStyle( label ) { alignment = TextAnchor.MiddleRight , font = label.font };
            header = new GUIStyle( label ) { fontStyle = FontStyle.Bold };
            footer = new GUIStyle( label ) { wordWrap = true };
        }

        float scale = uiScale > 0 ? uiScale : Mathf.Max( 1 , Screen.height / 1080f );
        var oldMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale( new Vector3( scale , scale , 1 ) );

        const float w    = 460;
        const float line = 16;
        float x = Screen.width / scale - w - 10;
        float y = 10;
        float h = 2 * line + GraphH + 8 + rows.Count * line + 3 * line + 10 + ( mode == Mode.Full ? line + 6 : 0 );
        foreach (var r in rows) {
            if ( r.heading ) {
                h += 2;
            }
        }

        GUI.color = new Color( 0 , 0 , 0 , 0.72f );
        GUI.DrawTexture( new Rect( x - 6 , y - 4 , w + 12 , h ) , white );
        GUI.color = Color.white;

        GUI.Label( new Rect( x , y , w , line + 2 ) , headLine , header );
        y += line;
        GUI.color = boundColor;
        GUI.Label( new Rect( x , y , w , line + 2 ) , boundLine , header );
        GUI.color = Color.white;
        y += line + 2;

        if ( graphTex != null ) {
            GUI.DrawTexture( new Rect( x , y , w , GraphH ) , graphTex );
            GUI.Label( new Rect( x + 2 , y , w , line ) , "<size=10><color=#78aaff>our code</color>  <color=#ff78ff>gpu</color>  line = budget , top = 2x</size>" , label );
        }

        y += GraphH + 6;

        float maxBar = budgetMs * 0.5f;
        foreach (var r in rows) {
            if ( r.heading ) {
                GUI.color = new Color( 1 , 1 , 1 , 0.55f );
                GUI.Label( new Rect( x , y + 2 , w , line ) , r.left , header );
                GUI.color = Color.white;
                y += line + 2;
                continue;
            }

            if ( r.ms > 0 ) {
                float bw = Mathf.Clamp01( r.ms / maxBar ) * w * 0.45f;
                GUI.color = new Color( r.color.r , r.color.g , r.color.b , 0.28f );
                GUI.DrawTexture( new Rect( x , y + 2 , bw , line - 3 ) , white );
            }

            GUI.color = r.color;
            GUI.Label( new Rect( x , y , w - 120 , line + 2 ) , r.left , label );
            if ( r.right != null ) {
                GUI.Label( new Rect( x + w - 130 , y , 130 , line + 2 ) , r.right , labelRight );
            }

            GUI.color = Color.white;
            y += line;
        }

        if ( mode == Mode.Full ) {
            if ( GUI.Button( new Rect( x , y + 2 , 110 , line + 2 ) , showTotalInsteadOfSelf ? "show self" : "show total" ) ) {
                showTotalInsteadOfSelf = !showTotalInsteadOfSelf;
                RebuildRows();
            }

            if ( GUI.Button( new Rect( x + 115 , y + 2 , 150 , line + 2 ) , "find script markers" ) ) {
                pendingDiscover = 1;
            }

            if ( GUI.Button( new Rect( x + 270 , y + 2 , 110 , line + 2 ) , PerfCapture.recording ? "stop rec" : "record" ) ) {
                PerfCapture.Toggle();
            }

            y += line + 6;
        }

        GUI.color = new Color( 1 , 1 , 1 , 0.7f );
        GUI.Label( new Rect( x , y , w , line * 3 ) , footLine , footer );
        GUI.color = Color.white;

        GUI.matrix = oldMatrix;
    }
}
