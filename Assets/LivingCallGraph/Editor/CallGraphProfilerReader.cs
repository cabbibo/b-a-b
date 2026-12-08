using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEditor.Profiling;
using UnityEditorInternal;

namespace LivingCallGraph
{
    [StructLayout(LayoutKind.Sequential)]
    public struct GpuEvent
    {
        public int node;   // callee node that fired
        public int edge;   // caller->callee edge, or -1 if no mapped caller
        public float t;    // recorded: ms from the first call in the frame. on the GPU: 0..1 sweep position
        public float w;    // intensity
    }

    public struct NodeTime
    {
        public int node;
        public float totalMs;  // including everything it called
        public float selfMs;   // minus the time spent in other mapped methods
        public int calls;
    }

    /// <summary>One captured game frame: every mapped call in order + how long each method took.</summary>
    public class FrameRecord
    {
        public int profilerFrame;
        public float frameMs;     // whole frame (CPU)
        public float codeMs;      // time inside your methods (top level calls only, so nothing is counted twice)
        public GpuEvent[] events;
        public NodeTime[] times;
        public long Bytes => 64 + events.Length * 16L + times.Length * 16L;

        public bool TryGetTime(int node, out NodeTime t)
        {
            foreach (var x in times) if (x.node == node) { t = x; return true; }
            t = default;
            return false;
        }
    }

    /// <summary>
    /// Reads a recorded profiler frame (main thread) and turns every sample that maps to a graph node
    /// into an event, in chronological order. Parent = nearest mapped ancestor sample, so
    /// "OnCollisionEnter -> Explode -> Brighten" becomes a chain of edge activations.
    /// With Deep Profile on, every managed call is a sample; without it only Unity messages are.
    /// </summary>
    public class CallGraphProfilerReader
    {
        readonly Dictionary<int, int> markerToNode = new Dictionary<int, int>();
        int[] stackRemaining = new int[512];
        int[] stackNode = new int[512];   // nearest mapped node at or above this level
        int[] stackOwn = new int[512];    // node of the sample at this level (-1 if unmapped)
        readonly List<GpuEvent> events = new List<GpuEvent>();

        // per-node accumulators, sized to the graph
        float[] total, self;
        int[] calls, onStack;
        readonly List<int> touched = new List<int>();

        public void ClearCache() => markerToNode.Clear();

        public bool Read(int frame, CallGraphData g, out FrameRecord rec, out bool edgesAdded)
        {
            edgesAdded = false;
            rec = null;
            if (frame < 0 || frame < ProfilerDriver.firstFrameIndex || frame > ProfilerDriver.lastFrameIndex) return false;

            if (total == null || total.Length != g.NodeCount)
            {
                int n = System.Math.Max(1, g.NodeCount);
                total = new float[n]; self = new float[n]; calls = new int[n]; onStack = new int[n];
            }
            events.Clear();
            touched.Clear();
            float codeMs = 0f;
            double firstStart = -1;

            using (var v = ProfilerDriver.GetRawFrameDataView(frame, 0))
            {
                if (v == null || !v.valid) return false;
                int count = v.sampleCount;
                float frameMs = v.frameTimeMs;

                if (count > 1)
                {
                    int depth = 0;
                    stackRemaining[0] = v.GetSampleChildrenCount(0);
                    stackNode[0] = -1;
                    stackOwn[0] = -1;

                    for (int i = 1; i < count; i++)
                    {
                        while (depth > 0 && stackRemaining[depth] == 0)
                        {
                            if (stackOwn[depth] >= 0) onStack[stackOwn[depth]]--;
                            depth--;
                        }
                        stackRemaining[depth]--;
                        int parentNode = stackNode[depth];

                        int marker = v.GetSampleMarkerId(i);
                        if (!markerToNode.TryGetValue(marker, out int node))
                        {
                            node = g.FindNode(CallGraphNames.FromProfiler(v.GetSampleName(i)));
                            markerToNode[marker] = node;
                        }

                        if (node >= 0)
                        {
                            int edge = -1;
                            if (parentNode >= 0 && parentNode != node)
                            {
                                edge = g.FindEdge(parentNode, node);
                                if (edge < 0) { edge = g.AddEdge(parentNode, node, true); edgesAdded = true; }
                            }
                            double start = v.GetSampleStartTimeMs(i);
                            if (firstStart < 0) firstStart = start;
                            events.Add(new GpuEvent { node = node, edge = edge, t = (float)(start - firstStart), w = 1 });

                            float ms = v.GetSampleTimeMs(i);
                            if (calls[node] == 0) touched.Add(node);
                            calls[node]++;
                            if (onStack[node] == 0) total[node] += ms; // recursion: don't count the inner call twice
                            self[node] += ms;
                            if (parentNode >= 0) self[parentNode] -= ms;
                            else codeMs += ms;
                        }

                        depth++;
                        if (depth >= stackRemaining.Length)
                        {
                            System.Array.Resize(ref stackRemaining, depth * 2);
                            System.Array.Resize(ref stackNode, depth * 2);
                            System.Array.Resize(ref stackOwn, depth * 2);
                        }
                        stackRemaining[depth] = v.GetSampleChildrenCount(i);
                        stackNode[depth] = node >= 0 ? node : parentNode;
                        stackOwn[depth] = node;
                        if (node >= 0) onStack[node]++;
                    }
                }

                var times = new NodeTime[touched.Count];
                for (int k = 0; k < touched.Count; k++)
                {
                    int nd = touched[k];
                    times[k] = new NodeTime { node = nd, totalMs = total[nd], selfMs = System.Math.Max(0f, self[nd]), calls = calls[nd] };
                    total[nd] = self[nd] = 0; calls[nd] = 0; onStack[nd] = 0;
                }

                rec = new FrameRecord
                {
                    profilerFrame = frame,
                    frameMs = frameMs,
                    codeMs = codeMs,
                    events = events.ToArray(),
                    times = times,
                };
            }
            return true;
        }
    }
}
