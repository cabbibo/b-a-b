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
        public float t;    // 0..1 position inside the frame (order or real time)
        public float w;    // intensity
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
        int[] stackNode = new int[512];
        readonly List<double> starts = new List<double>();

        public int LastSampleCount { get; private set; }

        public void ClearCache() => markerToNode.Clear();

        public bool Read(int frame, CallGraphData g, List<GpuEvent> outEvents, bool orderTime, out bool edgesAdded)
        {
            edgesAdded = false;
            outEvents.Clear();
            starts.Clear();
            if (frame < 0 || frame < ProfilerDriver.firstFrameIndex || frame > ProfilerDriver.lastFrameIndex) return false;

            using (var v = ProfilerDriver.GetRawFrameDataView(frame, 0))
            {
                if (v == null || !v.valid) return false;
                int n = v.sampleCount;
                LastSampleCount = n;
                if (n <= 1) return true;

                int depth = 0;
                stackRemaining[0] = v.GetSampleChildrenCount(0);
                stackNode[0] = -1;

                for (int i = 1; i < n; i++)
                {
                    while (depth > 0 && stackRemaining[depth] == 0) depth--;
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
                        outEvents.Add(new GpuEvent { node = node, edge = edge, t = 0, w = 1 });
                        starts.Add(v.GetSampleStartTimeMs(i));
                    }

                    depth++;
                    if (depth >= stackRemaining.Length)
                    {
                        System.Array.Resize(ref stackRemaining, depth * 2);
                        System.Array.Resize(ref stackNode, depth * 2);
                    }
                    stackRemaining[depth] = v.GetSampleChildrenCount(i);
                    stackNode[depth] = node >= 0 ? node : parentNode;
                }
            }

            // timestamps -> 0..1 sweep positions
            int c = outEvents.Count;
            if (c == 0) return true;
            double first = starts[0], last = starts[c - 1];
            double span = System.Math.Max(last - first, 1e-6);
            for (int k = 0; k < c; k++)
            {
                var e = outEvents[k];
                e.t = orderTime ? (k + 1f) / (c + 1f) : 0.02f + 0.96f * (float)((starts[k] - first) / span);
                outEvents[k] = e;
            }
            return true;
        }
    }
}
