#if UNITY_EDITOR || DEVELOPMENT_BUILD || PERF_TOOLS
#define PERF_ON
#endif

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.PlayerLoop;

// ------------------------------------------------------------------------------------------------
// Perf : the measuring core for the perf overlay + capture tools.
//
// Everything numeric we track is a "channel" ( one float per frame ):
//
//   Frame   - frame time, cpu main / render thread, gpu        ( FrameTimingManager )
//   Code    - our own samplers, SELF time in ms                ( Perf.Sampler + using )
//   Unity   - built in engine markers, INCLUSIVE ms            ( ProfilerRecorder )
//   Script  - unity's automatic "Foo.Update() [Invoke]" markers, inclusive ms ( discovered )
//   Count   - draw calls, batches, our own counters ( birds alive etc )
//   Memory  - gc alloc per frame
//
// How to time something :
//
//     static readonly PerfSampler s_tick = Perf.Sampler( "PreyManager.TickBirds" , "Birds" );
//     void TickBirds(){
//         using var _p = s_tick.Auto();
//         ...
//
// Cost :
//   - Shipping build ( not development , no PERF_TOOLS define ) : Auto() compiles to nothing.
//   - Editor / dev build , overlay + capture off : one profiler marker begin / end ( ~20ns ).
//   - Overlay or capture on : + two timestamps per scope. The overlay shows this overhead.
//
// Marker names are "Type.Method" so LivingCallGraph maps them onto its nodes too.
// ------------------------------------------------------------------------------------------------

public enum PerfKind
{
    Frame,
    Code,
    Unity,
    Script,
    Count,
    Memory
}

public class PerfChannel
{
    public string   name;     // unique id, also the csv column
    public string   label;    // short name for display
    public string   category;
    public PerfKind kind;
    public int      index;

    // last finished frame
    public float value;

    // windowed stats for display ( refreshed every Perf.refreshInterval )
    public float shownAvg;
    public float shownPeak;
    public bool  everNonZero;

    internal float  pending; // counters add into this during the frame

    internal double winSum;
    internal float  winPeak;
    internal int    winFrames;
}

public sealed class PerfSampler : PerfChannel
{
    public ProfilerMarker marker;

    internal long selfTicks;
    internal long totalTicks;
    internal int  callsThisFrame;
    internal long workThisFrame;

    public float totalMs;   // inclusive, last frame
    public int   calls;     // last frame
    public long  work;      // last frame, optional "how much stuff" ( eg compute elements )

    public PerfScope Auto()
    {
        return new PerfScope( this );
    }

    // optional, eg number of elements a compute dispatch touched
    public void AddWork( long amount )
    {
#if PERF_ON
        if ( Perf.collecting ) {
            workThisFrame += amount;
        }
#endif
    }
}

public readonly struct PerfScope : IDisposable
{
#if PERF_ON
    private readonly PerfSampler sampler;
    private readonly bool        timed;
#endif

    public PerfScope( PerfSampler s )
    {
#if PERF_ON
        sampler = s;
        s.marker.Begin();
        timed = Perf.Begin( s );
#endif
    }

    public void Dispose()
    {
#if PERF_ON
        if ( timed ) {
            Perf.End( sampler );
        }

        sampler.marker.End();
#endif
    }
}

public static class Perf
{
    public static readonly List<PerfChannel> channels = new List<PerfChannel>();
    private static readonly Dictionary<string , PerfChannel> byName = new Dictionary<string , PerfChannel>();
    private static readonly List<PerfSampler> samplers = new List<PerfSampler>();
    private static readonly List<PerfChannel> counters = new List<PerfChannel>();

    // fired once per frame ( at the start of the next frame ) after every channel has its value
    public static event Action OnFrame;

    // true while someone ( overlay / capture ) wants numbers
    public static bool collecting { get; private set; }
    private static int collectRequests;

    public static float refreshInterval = 0.5f;
    public static int   frameCount; // frames measured since collecting started

    // fixed frame channels
    public static PerfChannel frameMs;
    public static PerfChannel cpuMainMs;
    public static PerfChannel cpuRenderMs;
    public static PerfChannel gpuMs;
    public static PerfChannel presentWaitMs;
    public static PerfChannel codeSelfMs;   // sum of all Code channels
    public static PerfChannel overheadMs;   // estimated cost of our own timing

    public static float nsPerScope; // measured once

    private static int  mainThreadId;
    private static int  scopesThisFrame;
    private static long lastFrameStamp;
    private static float nextRefresh;
    private static readonly double msPerTick = 1000.0 / Stopwatch.Frequency;

    // scope stack for self time
    private const int MaxDepth = 256;
    private static readonly PerfSampler[] stack      = new PerfSampler[MaxDepth];
    private static readonly long[]        stackStart = new long[MaxDepth];
    private static readonly long[]        stackChild = new long[MaxDepth];
    private static int depth;

    static Perf()
    {
        frameMs       = AddChannel( "frame.ms"       , "Frame"          , "Frame" , PerfKind.Frame );
        cpuMainMs     = AddChannel( "frame.cpuMain"  , "CPU main"       , "Frame" , PerfKind.Frame );
        cpuRenderMs   = AddChannel( "frame.cpuRender", "CPU render"     , "Frame" , PerfKind.Frame );
        gpuMs         = AddChannel( "frame.gpu"      , "GPU"            , "Frame" , PerfKind.Frame );
        presentWaitMs = AddChannel( "frame.presentWait", "Present wait" , "Frame" , PerfKind.Frame );
        codeSelfMs    = AddChannel( "frame.code"     , "Our code"       , "Frame" , PerfKind.Frame );
        overheadMs    = AddChannel( "frame.perfOverhead", "Perf overhead", "Frame" , PerfKind.Frame );
    }

    // ---------------------------------------------------------------- public api

    public static PerfSampler Sampler( string name , string category )
    {
        return Sampler( name , ShortLabel( name ) , category );
    }

    public static PerfSampler Sampler( string name , string label , string category )
    {
        if ( byName.TryGetValue( name , out var existing ) && existing is PerfSampler es ) {
            return es;
        }

        var s = new PerfSampler {
            name     = name ,
            label    = label ,
            category = category ,
            kind     = PerfKind.Code ,
            marker   = new ProfilerMarker( name )
        };

        Register( s );
        samplers.Add( s );
        return s;
    }

    // a sampler per type, eg for Cycle.WhileLiving. cached by the caller.
    public static PerfSampler ForType( Type t , string method , string category )
    {
        return Sampler( t.FullName + "." + method , t.Name , category );
    }

    public static PerfChannel Counter( string name , string category )
    {
        if ( byName.TryGetValue( "count." + name , out var existing ) ) {
            return existing;
        }

        var c = AddChannel( "count." + name , name , category , PerfKind.Count );
        counters.Add( c );
        return c;
    }

    // add to a counter for this frame ( several managers can all add their birds ). cleared every frame.
    public static void AddCount( PerfChannel c , float v )
    {
        if ( collecting ) {
            c.pending += v;
        }
    }

    public static PerfChannel Find( string name )
    {
        byName.TryGetValue( name , out var c );
        return c;
    }

    // overlay / capture call these. collecting flips at the next frame boundary so scopes never straddle it.
    public static void RequestCollect()
    {
        collectRequests++;
        EnsureHooked();
    }

    public static void ReleaseCollect()
    {
        collectRequests = Mathf.Max( 0 , collectRequests - 1 );
    }

    // ---------------------------------------------------------------- scope timing

    internal static bool Begin( PerfSampler s )
    {
        if ( !collecting || depth >= MaxDepth || Thread.CurrentThread.ManagedThreadId != mainThreadId ) {
            return false;
        }

        stack[depth]      = s;
        stackChild[depth] = 0;
        stackStart[depth] = Stopwatch.GetTimestamp();
        depth++;
        return true;
    }

    internal static void End( PerfSampler s )
    {
        long now = Stopwatch.GetTimestamp();

        if ( depth <= 0 || stack[depth - 1] != s ) {
            // something unbalanced ( shouldn't happen with using ) , just drop this frame's stack
            depth = 0;
            return;
        }

        depth--;
        long elapsed = now - stackStart[depth];
        s.totalTicks += elapsed;
        s.selfTicks  += elapsed - stackChild[depth];
        s.callsThisFrame++;

        if ( depth > 0 ) {
            stackChild[depth - 1] += elapsed;
        }

        scopesThisFrame++;
    }

    // ---------------------------------------------------------------- channels

    private static PerfChannel AddChannel( string name , string label , string category , PerfKind kind )
    {
        var c = new PerfChannel { name = name , label = label , category = category , kind = kind };
        Register( c );
        return c;
    }

    private static void Register( PerfChannel c )
    {
        c.index = channels.Count;
        channels.Add( c );
        byName[c.name] = c;
    }

    private static string ShortLabel( string name )
    {
        // "IMMATERIA.Foo.WhileLiving" -> "Foo.WhileLiving"
        int last = name.LastIndexOf( '.' );
        if ( last <= 0 ) {
            return name;
        }

        int prev = name.LastIndexOf( '.' , last - 1 );
        return prev < 0 ? name : name.Substring( prev + 1 );
    }

    // ---------------------------------------------------------------- frame loop

    private struct PerfFrameTick { }

    private static bool hooked;

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    private static void ResetStatics()
    {
        hooked          = false;
        collecting      = false;
        collectRequests = 0;
        depth           = 0;
        OnFrame         = null;
        StopUnityRecorders();
    }

    private static void EnsureHooked()
    {
        if ( hooked ) {
            return;
        }

        hooked       = true;
        mainThreadId = Thread.CurrentThread.ManagedThreadId;

        var root = PlayerLoop.GetCurrentPlayerLoop();
        for ( int i = 0; i < root.subSystemList.Length; i++ ) {
            if ( root.subSystemList[i].type != typeof( Initialization ) ) {
                continue;
            }

            var subs = new List<PlayerLoopSystem>( root.subSystemList[i].subSystemList );
            subs.RemoveAll( x => x.type == typeof( PerfFrameTick ) ); // domain reload off -> may already be there
            subs.Insert( 0 , new PlayerLoopSystem { type = typeof( PerfFrameTick ) , updateDelegate = FrameBoundary } );
            root.subSystemList[i].subSystemList = subs.ToArray();
            break;
        }

        PlayerLoop.SetPlayerLoop( root );
    }

    // runs at the very start of every frame : closes out the previous frame
    private static void FrameBoundary()
    {
        long now = Stopwatch.GetTimestamp();

        if ( collecting ) {
            CloseFrame( now );
        }

        lastFrameStamp = now;

        bool want = collectRequests > 0;
        if ( want && !collecting ) {
            StartCollecting();
        } else if ( !want && collecting ) {
            StopCollecting();
        }

        depth           = 0;
        scopesThisFrame = 0;
    }

    private static void StartCollecting()
    {
        collecting = true;
        frameCount = 0;

        if ( nsPerScope <= 0 ) {
            Calibrate();
        }

        foreach (var c in channels) {
            c.winSum      = 0;
            c.winPeak     = 0;
            c.winFrames   = 0;
            c.everNonZero = false;
        }

        foreach (var s in samplers) {
            s.selfTicks = s.totalTicks = 0;
            s.callsThisFrame = 0;
            s.workThisFrame  = 0;
        }

        StartUnityRecorders();
        nextRefresh = Time.unscaledTime + refreshInterval;
    }

    private static void StopCollecting()
    {
        collecting = false;
        StopUnityRecorders();
    }

    private static readonly FrameTiming[] timings = new FrameTiming[1];

    private static void CloseFrame( long now )
    {
        frameCount++;

        frameMs.value = (float)( ( now - lastFrameStamp ) * msPerTick );

        FrameTimingManager.CaptureFrameTimings();
        if ( FrameTimingManager.GetLatestTimings( 1 , timings ) > 0 ) {
            cpuMainMs.value     = (float)timings[0].cpuMainThreadFrameTime;
            cpuRenderMs.value   = (float)timings[0].cpuRenderThreadFrameTime;
            gpuMs.value         = (float)timings[0].gpuFrameTime;
            presentWaitMs.value = (float)timings[0].cpuMainThreadPresentWaitTime;
        }

        double codeSum = 0;
        for ( int i = 0; i < samplers.Count; i++ ) {
            var s = samplers[i];
            s.value   = (float)( s.selfTicks * msPerTick );
            s.totalMs = (float)( s.totalTicks * msPerTick );
            s.calls   = s.callsThisFrame;
            s.work    = s.workThisFrame;
            codeSum  += s.value;

            s.selfTicks      = 0;
            s.totalTicks     = 0;
            s.callsThisFrame = 0;
            s.workThisFrame  = 0;
        }

        codeSelfMs.value = (float)codeSum;

        for ( int i = 0; i < counters.Count; i++ ) {
            counters[i].value   = counters[i].pending;
            counters[i].pending = 0;
        }
        overheadMs.value = scopesThisFrame * nsPerScope * 1e-6f;

        ReadUnityRecorders();

        // display windows
        for ( int i = 0; i < channels.Count; i++ ) {
            var c = channels[i];
            c.winSum += c.value;
            c.winFrames++;
            if ( c.value > c.winPeak ) {
                c.winPeak = c.value;
            }

            if ( c.value != 0 ) {
                c.everNonZero = true;
            }
        }

        if ( Time.unscaledTime >= nextRefresh ) {
            nextRefresh = Time.unscaledTime + refreshInterval;
            for ( int i = 0; i < channels.Count; i++ ) {
                var c = channels[i];
                c.shownAvg  = c.winFrames > 0 ? (float)( c.winSum / c.winFrames ) : 0;
                c.shownPeak = c.winPeak;
                c.winSum    = 0;
                c.winPeak   = 0;
                c.winFrames = 0;
            }
        }

        OnFrame?.Invoke();
    }

    // time a pile of empty scopes so the overlay can say how much the timing itself costs
    private static void Calibrate()
    {
        var probe = new PerfSampler { name = "Perf.Calibrate" , marker = new ProfilerMarker( "Perf.Calibrate" ) };
        const int n = 20000;
        long t0 = Stopwatch.GetTimestamp();
        for ( int i = 0; i < n; i++ ) {
            using var _ = probe.Auto();
        }

        long t1 = Stopwatch.GetTimestamp();
        nsPerScope = (float)( ( t1 - t0 ) * msPerTick * 1e6 / n );
        depth = 0;
    }

    // ---------------------------------------------------------------- unity built in recorders

    private struct UnityRec
    {
        public ProfilerRecorder rec;
        public PerfChannel      channel;
        public float            scale; // ns -> ms , bytes -> KB , counts 1
    }

    private static readonly List<UnityRec> unityRecs = new List<UnityRec>();

    // engine markers ( inclusive ). ones that don't exist in this unity version just stay at zero.
    private static readonly string[][] unityMarkers = {
        new[] { "PlayerLoop"                                   , "Player loop"        , "Engine" },
        new[] { "EditorLoop"                                   , "Editor overhead"    , "Engine" },
        new[] { "Update.ScriptRunBehaviourUpdate"              , "Scripts Update"     , "Scripts" },
        new[] { "PreLateUpdate.ScriptRunBehaviourLateUpdate"   , "Scripts LateUpdate" , "Scripts" },
        new[] { "FixedUpdate.ScriptRunBehaviourFixedUpdate"    , "Scripts FixedUpdate", "Scripts" },
        new[] { "Update.ScriptRunDelayedDynamicFrameRate"      , "Coroutines"         , "Scripts" },
        new[] { "FixedUpdate.PhysicsFixedUpdate"               , "Physics"            , "Physics" },
        new[] { "Physics.Processing"                           , "Physics processing" , "Physics" },
        new[] { "PreLateUpdate.DirectorUpdateAnimationBegin"   , "Animation / Timeline begin" , "Animation" },
        new[] { "PreLateUpdate.DirectorUpdateAnimationEnd"     , "Animation / Timeline end"   , "Animation" },
        new[] { "Update.DirectorUpdate"                        , "Timeline update"    , "Animation" },
        new[] { "PreLateUpdate.ParticleSystemBeginUpdateAll"   , "Particles"          , "Particles" },
        new[] { "PostLateUpdate.UpdateAllSkinnedMeshes"        , "Skinned meshes"     , "Rendering" },
        new[] { "PostLateUpdate.UpdateAllRenderers"            , "Update renderers"   , "Rendering" },
        new[] { "PostLateUpdate.FinishFrameRendering"          , "Rendering (main)"   , "Rendering" },
        new[] { "Camera.Render"                                , "Camera.Render"      , "Rendering" },
        new[] { "Shadows.RenderShadowMap"                      , "Shadow maps"        , "Rendering" },
        new[] { "Canvas.SendWillRenderCanvases"                , "UI canvases"        , "UI" },
        new[] { "PostLateUpdate.UpdateAudio"                   , "Audio"              , "Audio" },
        new[] { "GC.Collect"                                   , "GC.Collect"         , "Memory" },
        new[] { "Gfx.WaitForPresentOnGfxThread"                , "Wait for GPU / render thread" , "Wait" },
        new[] { "WaitForTargetFPS"                             , "Wait for vsync / target fps"  , "Wait" },
    };

    private static void StartUnityRecorders()
    {
#if PERF_ON
        StopUnityRecorders();

        foreach (var m in unityMarkers) {
            AddUnityRec( m[0] , m[1] , m[2] , PerfKind.Unity , 1e-6f );
        }

        AddUnityRec( "Draw Calls Count"     , "Draw calls" , "Render counts" , PerfKind.Count , 1 );
        AddUnityRec( "Batches Count"        , "Batches"    , "Render counts" , PerfKind.Count , 1 );
        AddUnityRec( "SetPass Calls Count"  , "SetPass"    , "Render counts" , PerfKind.Count , 1 );
        AddUnityRec( "Triangles Count"      , "Triangles"  , "Render counts" , PerfKind.Count , 1 );
        AddUnityRec( "Shadow Casters Count" , "Shadow casters" , "Render counts" , PerfKind.Count , 1 );
        AddUnityRec( "GC Allocated In Frame", "GC alloc KB / frame" , "Memory" , PerfKind.Memory , 1f / 1024f );
        AddUnityRec( "GC Used Memory"       , "GC used MB" , "Memory" , PerfKind.Memory , 1f / ( 1024f * 1024f ) );
        AddUnityRec( "Total Used Memory"    , "Total used MB" , "Memory" , PerfKind.Memory , 1f / ( 1024f * 1024f ) );
#endif
    }

    private static void AddUnityRec( string stat , string label , string category , PerfKind kind , float scale )
    {
        string key = ( kind == PerfKind.Unity || kind == PerfKind.Script ? "unity." : "stat." ) + stat;
        var c = Find( key ) ?? AddChannel( key , label , category , kind );

        var rec = new ProfilerRecorder( stat , 1 , ProfilerRecorderOptions.Default | ProfilerRecorderOptions.StartImmediately );
        unityRecs.Add( new UnityRec { rec = rec , channel = c , scale = scale } );
    }

    private static void ReadUnityRecorders()
    {
        for ( int i = 0; i < unityRecs.Count; i++ ) {
            var u = unityRecs[i];
            u.channel.value = u.rec.Valid ? u.rec.LastValue * u.scale : 0;
        }
    }

    private static void StopUnityRecorders()
    {
        foreach (var u in unityRecs) {
            u.rec.Dispose();
        }

        unityRecs.Clear();
    }

    // Looks for unity's automatic per script markers ( "PreyManager.Update() [Invoke]" ) and records them.
    // These cover EVERY MonoBehaviour without touching its code. Can take a few ms, so only on request.
    // Returns how many it found.
    public static int DiscoverScriptMarkers( int max = 400 )
    {
#if PERF_ON
        if ( !collecting ) {
            return 0;
        }

        var handles = new List<ProfilerRecorderHandle>();
        ProfilerRecorderHandle.GetAvailable( handles );

        int added = 0;
        foreach (var h in handles) {
            var d = ProfilerRecorderHandle.GetDescription( h );
            string n = d.Name;
            if ( n == null || !n.EndsWith( "[Invoke]" ) ) {
                continue;
            }

            string key = "unity." + n;
            bool already = false;
            foreach (var u in unityRecs) {
                if ( u.channel.name == key ) {
                    already = true;
                    break;
                }
            }

            if ( already ) {
                continue;
            }

            string label = n.Replace( " [Invoke]" , "" ).Replace( "()" , "" );
            AddUnityRec( n , label , "Scripts (auto)" , PerfKind.Script , 1e-6f );
            added++;

            if ( added >= max ) {
                break;
            }
        }

        return added;
#else
        return 0;
#endif
    }
}
