using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Collision for QuillGPURenderer : a plain mesh for a MeshCollider , from the same strokes it draws , but coarse :
// one of the bake's LODs for each stroke's line , few sides round it , small strokes left out. Made at bake time and
// kept inside the bake asset , so PhysX ( the bird's rigidbody , raycasts , triggers ) sees the painting itself ,
// with no other meshes needed. Each renderer has its own collider , so pieces move / copy with their collision.
public static class QuillGPUCollision
{
    public enum Mode { Tubes, Drawn, DrawnDecimated, Voxel }

    [System.Serializable]
    public struct Settings
    {
        public Mode mode;
        public float decimateError; // Drawn Decimated + Voxel : strokes' own units
        public float voxelSize;     // Voxel : strokes' own units
        public int lod;           // which of the bake's LODs the lines follow
        public int sides;         // round strokes : sides round them ( cube + ribbon strokes are always boxes )
        public float minStrokeSize; // in the strokes' own units : smaller strokes get no collision
        public float thickness;     // x the painted width
        public float simplify;      // points within this x the stroke's width of the line between their neighbours go ( a straight brick = one box )
        public float simplifyMax;   // .. but never more than this ( strokes' own units ) : fat strokes stay on their line
        public bool wholeStrokes;   // Drawn : one piece per stroke , not per segment ( no seams to keep , so it decimates further )
    }

    const float RibbonThickness = .15f; // a ribbon's collision is a slab this thick , x its width

    public static Mesh Build(QuillGPUBake bake, Settings s, string name)
    {
        var q = bake.source;
        var verts = new List<Vector3>();
        var tris = new List<int>();

        if (q != null && bake.segmentCount > 0 && s.mode != Mode.Tubes)
        {
            // the drawn surface , a segment at a time
            float error = s.mode == Mode.DrawnDecimated ? s.decimateError : 0;
            QuillGPURenderer.DrawnSegments(bake, s.lod, s.minStrokeSize, s.wholeStrokes, (g, brush, across, starts, ends, rings) =>
                AddDrawn(rings, brush, across, starts, ends, error, s.thickness > 0 ? s.thickness : 1, verts, tris));

            // voxel : that surface filled solid on a grid , its outside rebuilt ( one skin over every stroke ) , then decimated
            if (s.mode == Mode.Voxel && s.voxelSize > 0)
            {
                float used = QuillGPUVoxel.Remesh(verts, tris, s.voxelSize);
                if (used > s.voxelSize * 1.01f) Debug.Log($"[QuillGPUCollision] {name} : voxels {used / s.voxelSize:0.0}x bigger than asked ( past {QuillGPUVoxel.MaxFaces:N0} faces )");
                if (s.decimateError > 0) Decimate(verts, tris, s.decimateError);
            }
        }
        else if (q != null && bake.segmentCount > 0)
        {
            int L = bake.lodCount;
            int lod = Mathf.Clamp(s.lod, 0, L - 1);
            int sides = Mathf.Max(3, s.sides);
            var segs = bake.Segments();
            var segPoints = bake.SegmentPoints();
            var lodStarts = bake.LodStarts();
            var kept = bake.Kept();
            var pts = new List<int>();

            for (int g = 0; g < bake.segmentCount; g++)
            {
                if (segs[g].strokeSize < s.minStrokeSize) continue;

                pts.Clear();
                for (int k = lodStarts[g * L + lod]; k < lodStarts[g * L + lod + 1]; k++) pts.Add(kept[k]);
                if (pts.Count < 2) continue;
                if (s.simplify > 0 && pts.Count > 2) Simplify(q, pts, s.simplify, s.simplifyMax > 0 ? s.simplifyMax : float.MaxValue);

                int first = segPoints[g * 4 + 2], last = segPoints[g * 4 + 3];
                var brush = (QuillStrokes.Brush)q.strokeBrushes[segs[g].stroke];
                AddStroke(q, pts, first, last, brush, sides, bake.ellipseFlatten, bake.radius * s.thickness, verts, tris);
            }
        }

        var mesh = new Mesh { name = name };
        Write(mesh, verts, tris);
        return mesh;
    }

    // into mesh : 16 bit indices , in parts of up to 65536 vertices ( a submesh each , with its baseVertex ) so big ones
    // don't need 32 bit ( half the index memory ). A MeshCollider takes all its submeshes as one. Vertices a part shares
    // with the part before are copied into it
    public static void Write(Mesh mesh, IList<Vector3> v, IList<int> t)
    {
        var verts = new List<Vector3>(v.Count);
        var parts = new List<List<int>>();
        var bases = new List<int>();
        var remap = new Dictionary<int, int>();
        List<int> part = null;

        for (int i = 0; i + 2 < t.Count; i += 3)
        {
            if (part == null || verts.Count - bases[^1] + 3 > 65536)
            {
                parts.Add(part = new List<int>());
                bases.Add(verts.Count);
                remap.Clear();
            }

            for (int k = 0; k < 3; k++)
            {
                if (!remap.TryGetValue(t[i + k], out int j)) { j = verts.Count - bases[^1]; remap[t[i + k]] = j; verts.Add(v[t[i + k]]); }
                part.Add(j);
            }
        }

        mesh.Clear();
        mesh.indexFormat = IndexFormat.UInt16;
        mesh.SetVertices(verts);
        mesh.subMeshCount = Mathf.Max(1, parts.Count);
        for (int p = 0; p < parts.Count; p++) mesh.SetTriangles(parts[p], p, false, bases[p]);
        mesh.RecalculateBounds();
    }

    // every part's triangles
    public static long Triangles(Mesh m)
    {
        long n = 0;
        if (m != null) for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i) / 3;
        return n;
    }

#if UNITY_EDITOR
    // a collision mesh asset : Write , then not readable , so a build keeps no CPU copy of it , just PhysX's prebaked one
    // ( fine as every renderer is scaled the same on all axes ). The editor still reads it ( Score , Remove Buried ) , but
    // only writes it while readable , so that goes on for the write
    public static void WriteAsset(Mesh mesh, IList<Vector3> v, IList<int> t)
    {
        Readable(mesh, true);
        Write(mesh, v, t);
        Readable(mesh, false);
        UnityEditor.EditorUtility.SetDirty(mesh);
    }

    public static void Readable(Mesh mesh, bool on)
    {
        var so = new UnityEditor.SerializedObject(mesh);
        so.FindProperty("m_IsReadable").boolValue = on;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
#endif

    // a closed tube along the points : boxes for cube + ribbon strokes , n sides for round ones , capped where the stroke ends
    static void AddStroke(QuillStrokes q, List<int> pts, int first, int last, QuillStrokes.Brush brush, int sides, float ellipseFlatten, float r,
                           List<Vector3> verts, List<int> tris)
    {
        bool box = brush == QuillStrokes.Brush.Cube || brush == QuillStrokes.Brush.Ribbon;
        int n = box ? 4 : sides;
        float flatY = brush == QuillStrokes.Brush.Ribbon ? RibbonThickness : brush == QuillStrokes.Brush.Ellipse ? ellipseFlatten : 1;
        // corners out at 1 / cos( half a side ) , so the flat sides touch the painted width instead of cutting inside it
        // ( a box : 1.414 , at 45 degrees ) , and a side , not a corner , facing up ( walkable tops , not ridges )
        float scale = 1 / Mathf.Cos( Mathf.PI / n );
        float offset = Mathf.PI / n;
        int baseVert = verts.Count;

        Vector3 startFwd = Vector3.forward, endFwd = Vector3.forward;

        for (int p = 0; p < pts.Count; p++)
        {
            int i = pts[p];
            Vector3 c = q.positions[i];
            Vector3 fwd = q.positions[Mathf.Min(i + 1, last)] - q.positions[Mathf.Max(i - 1, first)];
            fwd = fwd.sqrMagnitude > 1e-14f ? fwd.normalized : Vector3.forward;
            if (p == 0) startFwd = fwd;
            endFwd = fwd;

            Vector3 up = q.normals[i];
            if (up.sqrMagnitude < 1e-12f || Mathf.Abs(Vector3.Dot(up.normalized, fwd)) > .999f) up = Mathf.Abs(fwd.y) > .99f ? Vector3.forward : Vector3.up;
            Vector3 rit = Vector3.Cross(up, fwd).normalized;
            up = Vector3.Cross(fwd, rit);

            // boxes : the widest painted point this ring stands in for ( from the one before to the one after ) : capped
            // brushes taper to 0 at their ends , and a straight brick down to its two ends would be a box squashed to a line
            // round strokes : the mean over the same points ( the max made tapering strokes ( the maze ) fat all along )
            int from = p > 0 ? pts[p - 1] : i, to = p < pts.Count - 1 ? pts[p + 1] : i;
            float wMax = 0, wSum = 0;
            for (int k = from; k <= to; k++) { wMax = Mathf.Max(wMax, q.widths[k]); wSum += q.widths[k]; }
            float wRing = box ? wMax : wSum / (to - from + 1);
            float w = Mathf.Max(wRing * r * (brush == QuillStrokes.Brush.Ribbon ? 2 : 1), 1e-5f);
            for (int j = 0; j < n; j++)
            {
                float a = offset + j * Mathf.PI * 2 / n;
                verts.Add(c + (rit * Mathf.Cos(a) + up * Mathf.Sin(a) * flatY) * w * scale);
            }

            if (p == 0) continue;

            // sides between this ring and the last
            int r0 = baseVert + (p - 1) * n, r1 = baseVert + p * n;
            for (int j = 0; j < n; j++)
            {
                int j1 = (j + 1) % n;
                Vector3 outward = verts[r1 + j] - c;
                AddTri(verts, tris, r0 + j, r0 + j1, r1 + j, outward);
                AddTri(verts, tris, r0 + j1, r1 + j1, r1 + j, outward);
            }
        }

        // caps where the whole stroke starts / ends ( not at cuts between segments : the next one carries on )
        if (pts[0] == first) Cap(verts, tris, baseVert, n, -startFwd);
        if (pts[pts.Count - 1] == last) Cap(verts, tris, baseVert + (pts.Count - 1) * n, n, endFwd);
    }

    // one segment of the drawn surface : its rings welded ( the seam of a tube , a box's doubled corners ) , capped where
    // the stroke starts / ends , decimated if asked , ribbons both sides ( PhysX doesn't hit back faces )
    static readonly List<Vector3> lv = new();
    static readonly List<int> lt = new();

    static void AddDrawn(List<Vector3> rings, QuillStrokes.Brush brush, int across, bool starts, bool ends, float error, float thickness,
                         List<Vector3> verts, List<int> tris)
    {
        bool ribbon = brush == QuillStrokes.Brush.Ribbon;
        bool square = brush == QuillStrokes.Brush.Cube;
        int n = ribbon ? 2 : square ? 4 : across - 1; // ( a box's ring has each corner twice , a tube's first point again at the end )
        int rows = rings.Count / across;
        if (rows < 2) return;

        lv.Clear(); lt.Clear();
        for (int row = 0; row < rows; row++)
            for (int c = 0; c < n; c++) lv.Add(rings[row * across + (square ? c * 2 : c)]);

        // thickness : each ring scaled round its middle
        if (thickness != 1)
            for (int row = 0; row < rows; row++)
            {
                Vector3 mid = RingCenter(lv, row * n, n);
                for (int c = 0; c < n; c++) lv[row * n + c] = mid + (lv[row * n + c] - mid) * thickness;
            }

        // same quads , same winding as the renderer draws
        for (int row = 0; row < rows - 1; row++)
        {
            for (int c = 0; c < (ribbon ? 1 : n); c++)
            {
                int id1 = row * n + c, id2 = row * n + (c + 1) % n, id3 = id1 + n, id4 = id2 + n;
                if (!ribbon) { lt.Add(id1); lt.Add(id2); lt.Add(id4); lt.Add(id1); lt.Add(id4); lt.Add(id3); }
                else { lt.Add(id1); lt.Add(id4); lt.Add(id2); lt.Add(id1); lt.Add(id3); lt.Add(id4); }
            }
        }

        if (!ribbon)
        {
            if (starts) Cap(lv, lt, 0, n, RingCenter(lv, 0, n) - RingCenter(lv, n, n));
            if (ends) Cap(lv, lt, (rows - 1) * n, n, RingCenter(lv, (rows - 1) * n, n) - RingCenter(lv, (rows - 2) * n, n));
        }

        if (error > 0) Decimate(lv, lt, error);

        int baseVert = verts.Count;
        verts.AddRange(lv);
        for (int k = 0; k < lt.Count; k += 3)
        {
            tris.Add(baseVert + lt[k]); tris.Add(baseVert + lt[k + 1]); tris.Add(baseVert + lt[k + 2]);
            if (ribbon) { tris.Add(baseVert + lt[k]); tris.Add(baseVert + lt[k + 2]); tris.Add(baseVert + lt[k + 1]); }
        }
    }

    static Vector3 RingCenter(List<Vector3> v, int start, int n)
    {
        Vector3 c = Vector3.zero;
        for (int j = 0; j < n; j++) c += v[start + j];
        return c / n;
    }

    // quadric edge collapse ( Garland + Heckbert ) on one small piece : edges collapse cheapest first while the moved
    // point stays within error of the planes it stood for. Fixed error in meters , so a small stroke ( all of it within
    // the error ) goes down to a few triangles and a big one keeps its shape. Passes of non-touching collapses ( simple ,
    // and the pieces are small ) ; a collapse that would flip or flatten a triangle is skipped
    static void Decimate(List<Vector3> v, List<int> t, float error)
    {
        int nv = v.Count, nf = t.Count / 3;
        var Q = new double[nv * 10];
        var alive = new bool[nf];
        var edgeUse = new Dictionary<long, int>();

        for (int f = 0; f < nf; f++)
        {
            int a = t[f * 3], b = t[f * 3 + 1], c = t[f * 3 + 2];
            Vector3 nrm = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            alive[f] = a != b && b != c && a != c;
            if (!alive[f] || nrm.sqrMagnitude < 1e-24f) continue;
            nrm.Normalize();
            float d = -Vector3.Dot(nrm, v[a]);
            AddPlane(Q, a, nrm, d, 1); AddPlane(Q, b, nrm, d, 1); AddPlane(Q, c, nrm, d, 1);
            for (int e = 0; e < 3; e++)
            {
                long key = EdgeKey(t[f * 3 + e], t[f * 3 + (e + 1) % 3], nv);
                edgeUse[key] = edgeUse.TryGetValue(key, out int u) ? u + 1 : 1;
            }
        }

        // open edges ( a ribbon's outline ) : planes standing up along them , so the outline stays put
        for (int f = 0; f < nf; f++)
        {
            if (!alive[f]) continue;
            Vector3 nrm = Vector3.Cross(v[t[f * 3 + 1]] - v[t[f * 3]], v[t[f * 3 + 2]] - v[t[f * 3]]);
            if (nrm.sqrMagnitude < 1e-24f) continue;
            for (int e = 0; e < 3; e++)
            {
                int a = t[f * 3 + e], b = t[f * 3 + (e + 1) % 3];
                if (edgeUse[EdgeKey(a, b, nv)] != 1) continue;
                Vector3 side = Vector3.Cross(v[b] - v[a], nrm);
                if (side.sqrMagnitude < 1e-24f) continue;
                side.Normalize();
                float d = -Vector3.Dot(side, v[a]);
                AddPlane(Q, a, side, d, 10); AddPlane(Q, b, side, d, 10);
            }
        }

        double limit = (double)error * error;
        var locked = new bool[nv];
        var faceStart = new int[nv + 1];
        var faceList = new int[nf * 3];
        var edges = new List<long>();
        var costs = new List<(double cost, int a, int b, Vector3 to)>();

        for (int pass = 0; pass < 64; pass++)
        {
            // which faces each point is in
            System.Array.Clear(faceStart, 0, faceStart.Length);
            for (int f = 0; f < nf; f++) if (alive[f]) for (int e = 0; e < 3; e++) faceStart[t[f * 3 + e] + 1]++;
            for (int i = 0; i < nv; i++) faceStart[i + 1] += faceStart[i];
            var fill = (int[])faceStart.Clone();
            for (int f = 0; f < nf; f++) if (alive[f]) for (int e = 0; e < 3; e++) faceList[fill[t[f * 3 + e]]++] = f;

            edges.Clear();
            for (int f = 0; f < nf; f++) if (alive[f]) for (int e = 0; e < 3; e++) edges.Add(EdgeKey(t[f * 3 + e], t[f * 3 + (e + 1) % 3], nv));
            edges.Sort();

            costs.Clear();
            for (int k = 0; k < edges.Count; k++)
            {
                if (k > 0 && edges[k] == edges[k - 1]) continue;
                int a = (int)(edges[k] / nv), b = (int)(edges[k] % nv);
                Vector3 mid = (v[a] + v[b]) * .5f;
                double ca = Error(Q, a, b, v[a]), cb = Error(Q, a, b, v[b]), cm = Error(Q, a, b, mid);
                if (ca <= cb && ca <= cm) costs.Add((ca, a, b, v[a]));
                else if (cb <= cm) costs.Add((cb, a, b, v[b]));
                else costs.Add((cm, a, b, mid));
            }
            costs.Sort((x, y) => x.cost.CompareTo(y.cost));

            System.Array.Clear(locked, 0, nv);
            int collapsed = 0;
            foreach (var (cost, a, b, to) in costs)
            {
                if (cost > limit) break;
                if (locked[a] || locked[b] || Flips(v, t, alive, faceStart, faceList, a, b, to)) continue;

                // b into a
                v[a] = to;
                for (int j = 0; j < 10; j++) Q[a * 10 + j] += Q[b * 10 + j];
                for (int x = faceStart[b]; x < faceStart[b + 1]; x++)
                {
                    int f = faceList[x];
                    if (!alive[f]) continue;
                    for (int e = 0; e < 3; e++) if (t[f * 3 + e] == b) t[f * 3 + e] = a;
                    if (t[f * 3] == t[f * 3 + 1] || t[f * 3 + 1] == t[f * 3 + 2] || t[f * 3] == t[f * 3 + 2]) alive[f] = false;
                }
                // it and everything round it sit out the rest of this pass ( their face lists are stale now )
                foreach (int p in new[] { a, b })
                    for (int x = faceStart[p]; x < faceStart[p + 1]; x++)
                        for (int e = 0; e < 3; e++) locked[t[faceList[x] * 3 + e]] = true;
                locked[a] = locked[b] = true;
                collapsed++;
            }
            if (collapsed == 0) break;
        }

        // keep the faces still standing + the points they use
        var remap = new int[nv];
        for (int i = 0; i < nv; i++) remap[i] = -1;
        var nvList = new List<Vector3>();
        var ntList = new List<int>();
        for (int f = 0; f < nf; f++)
        {
            if (!alive[f]) continue;
            for (int e = 0; e < 3; e++)
            {
                int i = t[f * 3 + e];
                if (remap[i] < 0) { remap[i] = nvList.Count; nvList.Add(v[i]); }
                ntList.Add(remap[i]);
            }
        }
        v.Clear(); v.AddRange(nvList);
        t.Clear(); t.AddRange(ntList);
    }

    static long EdgeKey(int a, int b, int nv) => a < b ? (long)a * nv + b : (long)b * nv + a;

    static void AddPlane(double[] Q, int i, Vector3 n, float d, double w)
    {
        int o = i * 10;
        Q[o] += w * n.x * n.x; Q[o + 1] += w * n.x * n.y; Q[o + 2] += w * n.x * n.z; Q[o + 3] += w * n.x * d;
        Q[o + 4] += w * n.y * n.y; Q[o + 5] += w * n.y * n.z; Q[o + 6] += w * n.y * d;
        Q[o + 7] += w * n.z * n.z; Q[o + 8] += w * n.z * d;
        Q[o + 9] += w * d * d;
    }

    // squared distance sum from p to the planes a + b stood for
    static double Error(double[] Q, int a, int b, Vector3 p)
    {
        double x = p.x, y = p.y, z = p.z;
        int i = a * 10, j = b * 10;
        double q0 = Q[i] + Q[j], q1 = Q[i + 1] + Q[j + 1], q2 = Q[i + 2] + Q[j + 2], q3 = Q[i + 3] + Q[j + 3];
        double q4 = Q[i + 4] + Q[j + 4], q5 = Q[i + 5] + Q[j + 5], q6 = Q[i + 6] + Q[j + 6];
        double q7 = Q[i + 7] + Q[j + 7], q8 = Q[i + 8] + Q[j + 8], q9 = Q[i + 9] + Q[j + 9];
        return q0 * x * x + 2 * q1 * x * y + 2 * q2 * x * z + 2 * q3 * x
             + q4 * y * y + 2 * q5 * y * z + 2 * q6 * y
             + q7 * z * z + 2 * q8 * z + q9;
    }

    // would moving a + b to p turn any of their other triangles over ( or squash it flat )
    static bool Flips(List<Vector3> v, List<int> t, bool[] alive, int[] faceStart, int[] faceList, int a, int b, Vector3 p)
    {
        foreach (int s in new[] { a, b })
        {
            for (int x = faceStart[s]; x < faceStart[s + 1]; x++)
            {
                int f = faceList[x];
                if (!alive[f]) continue;
                int i0 = t[f * 3], i1 = t[f * 3 + 1], i2 = t[f * 3 + 2];
                bool hasA = i0 == a || i1 == a || i2 == a, hasB = i0 == b || i1 == b || i2 == b;
                if (hasA && hasB) continue; // goes away
                Vector3 p0 = v[i0], p1 = v[i1], p2 = v[i2];
                Vector3 before = Vector3.Cross(p1 - p0, p2 - p0);
                if (before.sqrMagnitude < 1e-24f) continue; // already flat ( a tapered tip's ring is all one point ) : no side to flip
                if (i0 == s) p0 = p; else if (i1 == s) p1 = p; else p2 = p;
                Vector3 after = Vector3.Cross(p1 - p0, p2 - p0);
                if (after.sqrMagnitude < before.sqrMagnitude * 1e-4f) return true;
                if (Vector3.Dot(before.normalized, after.normalized) < .2f) return true;
            }
        }
        return false;
    }

    // Douglas-Peucker , but the tolerance is x the stroke's own width : thin wiggly strokes keep their shape ,
    // fat straight ones ( bricks ) go down to their ends
    static readonly List<int> keep = new();
    static readonly Stack<(int, int)> spans = new();

    static void Simplify(QuillStrokes q, List<int> pts, float tolerance, float maxTolerance)
    {
        float width = 0;
        foreach (int i in pts) width += q.widths[i];
        float tol = Mathf.Min(tolerance * width / pts.Count, maxTolerance);

        var keepFlags = new bool[pts.Count];
        keepFlags[0] = keepFlags[pts.Count - 1] = true;
        spans.Clear();
        spans.Push((0, pts.Count - 1));

        while (spans.Count > 0)
        {
            var (a, b) = spans.Pop();
            Vector3 pa = q.positions[pts[a]], pb = q.positions[pts[b]];
            float worst = tol;
            int at = -1;
            for (int k = a + 1; k < b; k++)
            {
                float d = DistanceToSegment(q.positions[pts[k]], pa, pb);
                if (d > worst) { worst = d; at = k; }
            }
            if (at < 0) continue;
            keepFlags[at] = true;
            spans.Push((a, at));
            spans.Push((at, b));
        }

        keep.Clear();
        for (int k = 0; k < pts.Count; k++) if (keepFlags[k]) keep.Add(pts[k]);
        pts.Clear();
        pts.AddRange(keep);
    }

    static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float t = ab.sqrMagnitude > 0 ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0;
        return Vector3.Distance(p, a + ab * t);
    }

    static void Cap(List<Vector3> verts, List<int> tris, int ring, int n, Vector3 outward)
    {
        for (int j = 1; j < n - 1; j++) AddTri(verts, tris, ring, ring + j, ring + j + 1, outward);
    }

    // facing out ( PhysX raycasts don't hit back faces )
    static void AddTri(List<Vector3> verts, List<int> tris, int a, int b, int c, Vector3 outward)
    {
        if (Vector3.Dot(Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]), outward) < 0) (b, c) = (c, b);
        tris.Add(a); tris.Add(b); tris.Add(c);
    }

#if UNITY_EDITOR
    // build it into the bake asset ( replacing the one there )
    public static void BakeInto( QuillGPUBake bake , Settings s )
    {
        var mesh = Build( bake , s , bake.name + " collision" );

        if ( bake.collisionMesh != null ) {
            WriteAsset( bake.collisionMesh , mesh.vertices , mesh.triangles );
            Object.DestroyImmediate( mesh );
        } else {
            UnityEditor.AssetDatabase.AddObjectToAsset( mesh , bake );
            bake.collisionMesh = mesh;
            Readable( mesh , false );
        }

        bake.collisionSettings = s;
        UnityEditor.EditorUtility.SetDirty( bake.collisionMesh );
        UnityEditor.EditorUtility.SetDirty( bake );
        UnityEditor.AssetDatabase.SaveAssetIfDirty( bake );
    }
#endif
}
