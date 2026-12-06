using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace LivingCallGraph
{
    /// <summary>
    /// The graph on the CPU side. Nodes are "Type.Method" (overloads, lambdas, coroutines and
    /// local functions are folded into their owning method). Edges are directed caller -> callee.
    /// </summary>
    public class CallGraphData
    {
        public readonly List<string> nodeKeys = new List<string>();
        public readonly List<string> nodeTypes = new List<string>();
        public readonly List<bool> nodeIsEntry = new List<bool>();
        public readonly List<string> nodeOuter = new List<string>();   // outermost type name (for file lookup)
        public readonly List<int> nodeGroup = new List<int>();         // file group
        public readonly List<string> groupFiles = new List<string>();  // asset path (or type name if no file found)

        public readonly List<int> edgeSrc = new List<int>();
        public readonly List<int> edgeDst = new List<int>();
        public readonly List<bool> edgeRuntime = new List<bool>();

        public readonly Dictionary<string, int> keyToNode = new Dictionary<string, int>();
        readonly Dictionary<long, int> edgeLookup = new Dictionary<long, int>();
        readonly Dictionary<string, int> suffixLookup = new Dictionary<string, int>();

        public int NodeCount => nodeKeys.Count;
        public int EdgeCount => edgeSrc.Count;

        public int GetOrAddNode(string key, bool isEntry, string outer = null)
        {
            if (keyToNode.TryGetValue(key, out int id))
            {
                if (isEntry) nodeIsEntry[id] = true;
                return id;
            }
            id = nodeKeys.Count;
            nodeKeys.Add(key);
            int dot = key.LastIndexOf('.');
            nodeTypes.Add(dot > 0 ? key.Substring(0, dot) : key);
            nodeIsEntry.Add(isEntry);
            nodeOuter.Add(outer ?? nodeTypes[id]);
            keyToNode[key] = id;
            return id;
        }

        public int FindEdge(int src, int dst)
        {
            return edgeLookup.TryGetValue(((long)src << 32) | (uint)dst, out int e) ? e : -1;
        }

        public int AddEdge(int src, int dst, bool runtime)
        {
            if (src == dst || src < 0 || dst < 0) return -1;
            long k = ((long)src << 32) | (uint)dst;
            if (edgeLookup.TryGetValue(k, out int e)) return e;
            e = edgeSrc.Count;
            edgeSrc.Add(src);
            edgeDst.Add(dst);
            edgeRuntime.Add(runtime);
            edgeLookup[k] = e;
            return e;
        }

        /// <summary>Builds the lookup used to match profiler names (which may or may not include namespaces).</summary>
        public void BuildSuffixLookup()
        {
            suffixLookup.Clear();
            for (int i = 0; i < nodeKeys.Count; i++)
            {
                string k = nodeKeys[i];
                suffixLookup[k] = i;
                // register "B.C.Method", "C.Method" (need at least Type.Method)
                int idx = 0;
                while (true)
                {
                    idx = k.IndexOf('.', idx);
                    if (idx < 0) break;
                    idx++;
                    string suffix = k.Substring(idx);
                    if (suffix.IndexOf('.') < 0) break;
                    if (!suffixLookup.ContainsKey(suffix)) suffixLookup[suffix] = i;
                }
            }
        }

        public int FindNode(string normalizedKey)
        {
            if (normalizedKey == null) return -1;
            if (suffixLookup.TryGetValue(normalizedKey, out int id)) return id;
            // profiler name may carry more namespace than we do: strip leading segments
            int idx = 0;
            while (true)
            {
                idx = normalizedKey.IndexOf('.', idx);
                if (idx < 0) return -1;
                idx++;
                string suffix = normalizedKey.Substring(idx);
                if (suffix.IndexOf('.') < 0) return -1;
                if (suffixLookup.TryGetValue(suffix, out id)) return id;
            }
        }
    }

    /// <summary>Turns reflection members and profiler sample names into the same "Type.Method" key.</summary>
    public static class CallGraphNames
    {
        public static string FromMethod(MethodBase m)
        {
            var segs = new List<string>();
            Type t = m.DeclaringType;
            var chain = new List<string>();
            while (t != null)
            {
                chain.Add(CleanSegment(t.Name));
                if (t.DeclaringType == null && !string.IsNullOrEmpty(t.Namespace))
                    chain.AddRange(t.Namespace.Split('.').Reverse());
                t = t.DeclaringType;
            }
            chain.Reverse();
            segs.AddRange(chain);
            return Build(segs, m.Name.Replace(".", "#"));
        }

        public static string OuterTypeName(MethodBase m)
        {
            Type t = m.DeclaringType;
            while (t != null && t.DeclaringType != null) t = t.DeclaringType;
            return t == null ? null : CleanSegment(t.Name);
        }

        public static string FromProfiler(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf('.') < 0) return null;
            int bang = s.IndexOf('!');
            if (bang >= 0) s = s.Substring(bang + 1);
            int paren = s.IndexOf('(');
            if (paren >= 0) s = s.Substring(0, paren);
            int space = s.IndexOf(' ');
            if (space >= 0) s = s.Substring(0, space);
            s = s.Replace("::", ".").Replace('/', '.').Replace('+', '.');
            s = s.Replace("..ctor", ".#ctor").Replace("..cctor", ".#cctor");
            var parts = s.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) return null;
            var segs = new List<string>(parts.Length - 1);
            for (int i = 0; i < parts.Length - 1; i++) segs.Add(CleanSegment(parts[i]));
            return Build(segs, parts[parts.Length - 1]);
        }

        static string CleanSegment(string s)
        {
            int tick = s.IndexOf('`');
            if (tick > 0) s = s.Substring(0, tick);
            int lt = s.IndexOf('<');
            if (lt > 0) s = s.Substring(0, lt); // Foo<T> -> Foo (but keep compiler-generated "<X>d__1")
            return s;
        }

        static string Angle(string s)
        {
            if (!s.StartsWith("<")) return null;
            int gt = s.IndexOf('>');
            return gt > 1 ? s.Substring(1, gt - 1) : "";
        }

        // Folds compiler-generated names into their owner:
        //   Bird.<Fly>d__12.MoveNext  -> Bird.Fly
        //   Bird.<>c.<Awake>b__3_0    -> Bird.Awake
        //   Bird.<Awake>g__Local|3_0  -> Bird.Awake
        static string Build(List<string> segs, string method)
        {
            int firstGen = segs.FindIndex(x => x.StartsWith("<"));
            string owner = null;
            int typeLen = segs.Count;
            if (firstGen >= 0)
            {
                typeLen = firstGen;
                for (int k = firstGen; k < segs.Count && string.IsNullOrEmpty(owner); k++) owner = Angle(segs[k]);
                if (string.IsNullOrEmpty(owner)) owner = Angle(method);
            }
            else if (method.StartsWith("<"))
            {
                owner = Angle(method);
            }
            if (string.IsNullOrEmpty(owner)) owner = method;
            if (typeLen == 0) return null;
            return string.Join(".", segs.GetRange(0, typeLen)) + "." + owner;
        }
    }

    /// <summary>Static "possible" call graph from IL.</summary>
    public static class CallGraphBuilder
    {
        static readonly HashSet<string> UnityMessages = new HashSet<string>
        {
            "Awake","Start","Update","FixedUpdate","LateUpdate","OnEnable","OnDisable","OnDestroy",
            "OnCollisionEnter","OnCollisionStay","OnCollisionExit","OnCollisionEnter2D","OnCollisionStay2D","OnCollisionExit2D",
            "OnTriggerEnter","OnTriggerStay","OnTriggerExit","OnTriggerEnter2D","OnTriggerStay2D","OnTriggerExit2D",
            "OnControllerColliderHit","OnParticleCollision","OnParticleTrigger","OnGUI","OnValidate","OnDrawGizmos","OnDrawGizmosSelected",
            "OnRenderObject","OnWillRenderObject","OnPreRender","OnPostRender","OnRenderImage","OnBecameVisible","OnBecameInvisible",
            "OnApplicationQuit","OnApplicationPause","OnApplicationFocus","OnAnimatorMove","OnAnimatorIK",
            "OnMouseDown","OnMouseUp","OnMouseEnter","OnMouseExit","OnMouseOver","OnMouseDrag","Reset"
        };

        static OpCode[] oneByte, twoByte;

        static void InitOpCodes()
        {
            if (oneByte != null) return;
            oneByte = new OpCode[256];
            twoByte = new OpCode[256];
            foreach (var f in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (!(f.GetValue(null) is OpCode op)) continue;
                ushort v = (ushort)op.Value;
                if (v < 0x100) oneByte[v] = op;
                else if ((v & 0xff00) == 0xfe00) twoByte[v & 0xff] = op;
            }
        }

        static bool IsAccessor(MethodBase m)
        {
            if (!m.IsSpecialName) return false;
            string n = m.Name;
            return n.StartsWith("get_") || n.StartsWith("set_") || n.StartsWith("add_") || n.StartsWith("remove_") || n.StartsWith("op_");
        }

        static IEnumerable<Type> SafeTypes(Assembly a)
        {
            try { return a.GetTypes(); }
            catch (ReflectionTypeLoadException e) { return e.Types.Where(t => t != null); }
        }

        public static CallGraphData Build(string assemblyNames, bool includeAccessors, bool pruneIsolated, bool keepIsolatedMessages = false)
        {
            InitOpCodes();
            var names = new HashSet<string>(assemblyNames.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()));
            var asms = new HashSet<Assembly>(AppDomain.CurrentDomain.GetAssemblies().Where(a => names.Contains(a.GetName().Name)));

            var g = new CallGraphData();
            var toScan = new List<(MethodBase m, int node)>();
            const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

            // pass 1: nodes
            var allTypes = new List<Type>();
            foreach (var a in asms)
                foreach (var t in SafeTypes(a))
                {
                    allTypes.Add(t);
                    bool unityType = typeof(UnityEngine.Object).IsAssignableFrom(t);
                    IEnumerable<MethodBase> methods;
                    try { methods = t.GetMethods(F).Cast<MethodBase>().Concat(t.GetConstructors(F)); }
                    catch { continue; }
                    foreach (var m in methods)
                    {
                        if (!includeAccessors && IsAccessor(m)) continue;
                        string key = CallGraphNames.FromMethod(m);
                        if (key == null) continue;
                        bool entry = unityType && UnityMessages.Contains(m.Name);
                        toScan.Add((m, g.GetOrAddNode(key, entry, CallGraphNames.OuterTypeName(m))));
                    }
                }

            // pass 2: edges from IL
            foreach (var (m, node) in toScan)
            {
                foreach (var callee in Callees(m))
                {
                    if (callee.DeclaringType == null || !asms.Contains(callee.DeclaringType.Assembly)) continue;
                    if (!includeAccessors && IsAccessor(callee)) continue;
                    string key = CallGraphNames.FromMethod(callee);
                    if (key != null && g.keyToNode.TryGetValue(key, out int dst)) g.AddEdge(node, dst, false);
                }

                // virtual dispatch: base method -> override
                if (m is MethodInfo mi && mi.IsVirtual)
                {
                    MethodInfo b = null;
                    try { b = mi.GetBaseDefinition(); } catch { }
                    if (b != null && b != mi && b.DeclaringType != null && asms.Contains(b.DeclaringType.Assembly)
                        && g.keyToNode.TryGetValue(CallGraphNames.FromMethod(b) ?? "", out int bn))
                        g.AddEdge(bn, node, false);
                }
            }

            // interface dispatch: interface method -> implementation
            foreach (var t in allTypes)
            {
                if (t.IsInterface || t.IsAbstract && t.IsSealed) continue;
                Type[] ifaces;
                try { ifaces = t.GetInterfaces(); } catch { continue; }
                foreach (var it in ifaces)
                {
                    if (!asms.Contains(it.Assembly)) continue;
                    InterfaceMapping map;
                    try { map = t.GetInterfaceMap(it); } catch { continue; }
                    for (int i = 0; i < map.InterfaceMethods.Length; i++)
                    {
                        string a = CallGraphNames.FromMethod(map.InterfaceMethods[i]);
                        string b = CallGraphNames.FromMethod(map.TargetMethods[i]);
                        if (a != null && b != null && g.keyToNode.TryGetValue(a, out int an) && g.keyToNode.TryGetValue(b, out int bn))
                            g.AddEdge(an, bn, false);
                    }
                }
            }

            if (pruneIsolated) g = Prune(g, keepIsolatedMessages);
            g.BuildSuffixLookup();
            AssignFiles(g);
            return g;
        }

        // type name -> .cs file: MonoScript main classes first, then any other declarations found in the file text
        static void AssignFiles(CallGraphData g)
        {
            var map = new Dictionary<string, string>();
            var paths = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".cs")) continue;
                paths.Add(path);
                var c = AssetDatabase.LoadAssetAtPath<MonoScript>(path)?.GetClass();
                if (c != null && !map.ContainsKey(c.Name)) map[c.Name] = path;
            }
            var rx = new Regex(@"\b(?:class|struct|interface|record|enum)\s+([A-Za-z_]\w*)");
            foreach (var path in paths)
            {
                string text;
                try { text = File.ReadAllText(path); } catch { continue; }
                foreach (Match m in rx.Matches(text))
                    if (!map.ContainsKey(m.Groups[1].Value)) map[m.Groups[1].Value] = path;
            }

            var fileToGroup = new Dictionary<string, int>();
            g.nodeGroup.Clear();
            g.groupFiles.Clear();
            for (int i = 0; i < g.NodeCount; i++)
            {
                string file = map.TryGetValue(g.nodeOuter[i], out var p) ? p : g.nodeOuter[i];
                if (!fileToGroup.TryGetValue(file, out int grp))
                {
                    grp = g.groupFiles.Count;
                    g.groupFiles.Add(file);
                    fileToGroup[file] = grp;
                }
                g.nodeGroup.Add(grp);
            }
        }

        static CallGraphData Prune(CallGraphData g, bool keepEntries)
        {
            var deg = new int[g.NodeCount];
            for (int e = 0; e < g.EdgeCount; e++) { deg[g.edgeSrc[e]]++; deg[g.edgeDst[e]]++; }
            var remap = new int[g.NodeCount];
            var o = new CallGraphData();
            for (int i = 0; i < g.NodeCount; i++)
                remap[i] = (deg[i] > 0 || (keepEntries && g.nodeIsEntry[i])) ? o.GetOrAddNode(g.nodeKeys[i], g.nodeIsEntry[i], g.nodeOuter[i]) : -1;
            for (int e = 0; e < g.EdgeCount; e++)
                o.AddEdge(remap[g.edgeSrc[e]], remap[g.edgeDst[e]], g.edgeRuntime[e]);
            return o;
        }

        static IEnumerable<MethodBase> Callees(MethodBase m)
        {
            byte[] il;
            try { il = m.GetMethodBody()?.GetILAsByteArray(); } catch { yield break; }
            if (il == null) yield break;
            Type[] typeArgs = null, methodArgs = null;
            try
            {
                if (m.DeclaringType != null && m.DeclaringType.IsGenericType) typeArgs = m.DeclaringType.GetGenericArguments();
                if (m.IsGenericMethod) methodArgs = m.GetGenericArguments();
            }
            catch { }

            int pos = 0;
            while (pos < il.Length)
            {
                OpCode op;
                byte b = il[pos++];
                if (b == 0xFE) { if (pos >= il.Length) yield break; op = twoByte[il[pos++]]; }
                else op = oneByte[b];

                int operandSize;
                switch (op.OperandType)
                {
                    case OperandType.InlineNone: operandSize = 0; break;
                    case OperandType.ShortInlineBrTarget:
                    case OperandType.ShortInlineI:
                    case OperandType.ShortInlineVar: operandSize = 1; break;
                    case OperandType.InlineVar: operandSize = 2; break;
                    case OperandType.InlineI8:
                    case OperandType.InlineR: operandSize = 8; break;
                    case OperandType.InlineSwitch:
                        if (pos + 4 > il.Length) yield break;
                        operandSize = 4 + 4 * BitConverter.ToInt32(il, pos); break;
                    default: operandSize = 4; break;
                }

                if (op.OperandType == OperandType.InlineMethod && pos + 4 <= il.Length)
                {
                    MethodBase callee = null;
                    try { callee = m.Module.ResolveMethod(BitConverter.ToInt32(il, pos), typeArgs, methodArgs); } catch { }
                    if (callee != null) yield return callee;
                }
                pos += operandSize;
            }
        }
    }
}
