using System.Collections.Generic;
using UnityEngine;

// Voxel remesh for QuillGPUCollision : a triangle soup ( every stroke's drawn tube , overlapping ) -> one closed skin round
// all of it. Sparse : each column of voxels the triangles pass over keeps only its solid runs ( from y to y ) , so a fat
// stroke costs its outside , not its inside.
//
//   1. shell : every voxel a triangle passes through ( points sampled over it , half a voxel apart )
//   2. fill  : each column straight up through the voxels' middles , crossing the triangles : going in through a
//              downward-facing one , out through an upward-facing one ; where it's inside any tube goes solid
//              ( columns that don't come out even , an open edge , keep just the shell )
//   3. skin  : surface nets - a point in each cube of 8 voxels that's part in part out ( the average of where its edges
//              cross ) , a quad round each solid / empty pair , facing the empty side
//
// ( tried on the temple : for compact pieces the skin is many more triangles than the drawn strokes ( Column1 74k -> 830k
//   at .5m ) and sits about half a voxel out , so the drawn surface ( decimated ) wins there )
public static class QuillGPUVoxel
{
    const int Bits = 21, Off = 1 << 20;
    static long ColKey(int x, int z) => ((long)(x + Off) << Bits) | (long)(z + Off);
    static long CubeKey(int x, int y, int z) => ((long)(x + Off) << (Bits * 2)) | ((long)(y + Off) << Bits) | (long)(z + Off);

    public const int MaxFaces = 4000000; // ( past this the voxels get bigger : memory )

    // returns the voxel size used ( bigger than asked if the skin would be past MaxFaces )
    public static float Remesh(List<Vector3> verts, List<int> tris, float size)
    {
        if (tris.Count == 0) return size;

        // the skin's about the triangles' area ( halved : they overlap , and the inside goes ) in voxel faces
        double area = 0;
        for (int t = 0; t < tris.Count; t += 3)
            area += Vector3.Cross(verts[tris[t + 1]] - verts[tris[t]], verts[tris[t + 2]] - verts[tris[t]]).magnitude * .5;
        double faces = area * .5 / (size * size) * 1.5; // ( 1.5 : stair steps )
        if (faces > MaxFaces) size *= (float)System.Math.Sqrt(faces / MaxFaces);

        float inv = 1 / size;
        var cols = new Dictionary<long, List<int>>(); // shell voxels' y per column , then runs ( pairs y0 y1 )

        // 1. shell
        for (int t = 0; t < tris.Count; t += 3)
        {
            Vector3 a = verts[tris[t]] * inv, b = verts[tris[t + 1]] * inv, c = verts[tris[t + 2]] * inv;
            float longest = Mathf.Max((b - a).magnitude, Mathf.Max((c - b).magnitude, (a - c).magnitude));
            int n = Mathf.Max(1, Mathf.CeilToInt(longest * 2));
            for (int i = 0; i <= n; i++)
                for (int j = 0; j <= n - i; j++)
                {
                    Vector3 p = a + (b - a) * ((float)i / n) + (c - a) * ((float)j / n);
                    long k = ColKey(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.z));
                    if (!cols.TryGetValue(k, out var ys)) cols[k] = ys = new List<int>();
                    ys.Add(Mathf.FloorToInt(p.y));
                }
        }

        // shell ys -> runs
        var runs = new Dictionary<long, List<int>>(cols.Count);
        foreach (var kv in cols)
        {
            var ys = kv.Value;
            ys.Sort();
            var r = new List<int>();
            foreach (int y in ys)
            {
                if (r.Count > 0 && y <= r[r.Count - 1] + 1) r[r.Count - 1] = Mathf.Max(r[r.Count - 1], y);
                else { r.Add(y); r.Add(y); }
            }
            runs[kv.Key] = r;
        }
        cols = null;

        // 2. fill : which triangles sit over each column
        var over = new Dictionary<long, List<int>>();
        for (int t = 0; t < tris.Count; t += 3)
        {
            Vector3 a = verts[tris[t]] * inv, b = verts[tris[t + 1]] * inv, c = verts[tris[t + 2]] * inv;
            int x0 = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - .5f), x1 = Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - .5f);
            int z0 = Mathf.FloorToInt(Mathf.Min(a.z, Mathf.Min(b.z, c.z)) - .5f), z1 = Mathf.CeilToInt(Mathf.Max(a.z, Mathf.Max(b.z, c.z)) - .5f);
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                {
                    long k = ColKey(x, z);
                    if (!over.TryGetValue(k, out var list)) over[k] = list = new List<int>();
                    list.Add(t);
                }
        }

        var hits = new List<(float y, int dir)>();
        var fill = new List<int>();
        foreach (var col in over)
        {
            int cx = (int)((col.Key >> Bits) - Off), cz = (int)((col.Key & ((1L << Bits) - 1)) - Off);
            float px = cx + .5f, pz = cz + .5f;
            hits.Clear();
            foreach (int t in col.Value)
            {
                Vector3 a = verts[tris[t]] * inv, b = verts[tris[t + 1]] * inv, c = verts[tris[t + 2]] * inv;
                float d = (b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z);
                if (Mathf.Abs(d) < 1e-12f) continue; // edge on , seen from above
                float u = ((px - a.x) * (c.z - a.z) - (c.x - a.x) * (pz - a.z)) / d;
                float v = ((b.x - a.x) * (pz - a.z) - (px - a.x) * (b.z - a.z)) / d;
                if (u < 0 || v < 0 || u + v > 1) continue;
                float y = a.y + u * (b.y - a.y) + v * (c.y - a.y);
                hits.Add((y, Vector3.Cross(b - a, c - a).y < 0 ? 1 : -1)); // facing down = going in
            }
            if (hits.Count < 2) continue;
            hits.Sort((p, q) => p.y.CompareTo(q.y));
            int sum = 0;
            foreach (var h in hits) sum += h.dir;
            if (sum != 0) continue; // doesn't come out even : just the shell

            fill.Clear();
            int winding = 0;
            for (int i = 0; i < hits.Count - 1; i++)
            {
                winding += hits[i].dir;
                if (winding <= 0) continue;
                int y0 = Mathf.CeilToInt(hits[i].y - .5f), y1 = Mathf.FloorToInt(hits[i + 1].y - .5f);
                if (y1 >= y0) { fill.Add(y0); fill.Add(y1); }
            }
            if (fill.Count == 0) continue;
            if (!runs.TryGetValue(col.Key, out var r)) runs[col.Key] = r = new List<int>();
            r.AddRange(fill);
            Merge(r);
        }
        over = null;

        // 3. skin
        verts.Clear(); tris.Clear();
        var cubeVert = new Dictionary<long, int>();

        bool Solid(int x, int y, int z)
        {
            if (!runs.TryGetValue(ColKey(x, z), out var r)) return false;
            int lo = 0, hi = r.Count / 2 - 1;
            while (lo <= hi)
            {
                int m = (lo + hi) >> 1;
                if (y < r[m * 2]) hi = m - 1;
                else if (y > r[m * 2 + 1]) lo = m + 1;
                else return true;
            }
            return false;
        }

        int CubeVert(int x, int y, int z) // the cube with voxel ( x , y , z ) at its low corner
        {
            long k = CubeKey(x, y, z);
            if (cubeVert.TryGetValue(k, out int id)) return id;
            Vector3 sum = Vector3.zero;
            int count = 0;
            for (int e = 0; e < 12; e++)
            {
                int axis = e / 4, o1 = e & 1, o2 = (e >> 1) & 1;
                int ax = 0, ay = 0, az = 0, bx = 0, by = 0, bz = 0;
                if (axis == 0) { ay = by = o1; az = bz = o2; bx = 1; }
                else if (axis == 1) { ax = bx = o1; az = bz = o2; by = 1; }
                else { ax = bx = o1; ay = by = o2; bz = 1; }
                if (Solid(x + ax, y + ay, z + az) == Solid(x + bx, y + by, z + bz)) continue;
                sum += new Vector3(x + (ax + bx) * .5f, y + (ay + by) * .5f, z + (az + bz) * .5f);
                count++;
            }
            Vector3 p = count > 0 ? sum / count : new Vector3(x + .5f, y + .5f, z + .5f);
            id = verts.Count;
            verts.Add((p + Vector3.one * .5f) * size); // ( voxel x's middle is at x + .5 )
            cubeVert[k] = id;
            return id;
        }

        void Face(int x, int y, int z, int nx, int ny, int nz)
        {
            int ex = Mathf.Min(x, nx), ey = Mathf.Min(y, ny), ez = Mathf.Min(z, nz);
            int c0, c1, c2, c3;
            if (nx != x) { c0 = CubeVert(ex, ey - 1, ez - 1); c1 = CubeVert(ex, ey, ez - 1); c2 = CubeVert(ex, ey, ez); c3 = CubeVert(ex, ey - 1, ez); }
            else if (ny != y) { c0 = CubeVert(ex - 1, ey, ez - 1); c1 = CubeVert(ex - 1, ey, ez); c2 = CubeVert(ex, ey, ez); c3 = CubeVert(ex, ey, ez - 1); }
            else { c0 = CubeVert(ex - 1, ey - 1, ez); c1 = CubeVert(ex, ey - 1, ez); c2 = CubeVert(ex, ey, ez); c3 = CubeVert(ex - 1, ey, ez); }
            Quad(verts, tris, c0, c1, c2, c3, new Vector3(nx - x, ny - y, nz - z));
        }

        foreach (var kv in runs)
        {
            int x = (int)((kv.Key >> Bits) - Off), z = (int)((kv.Key & ((1L << Bits) - 1)) - Off);
            var r = kv.Value;
            for (int i = 0; i < r.Count; i += 2)
            {
                int y0 = r[i], y1 = r[i + 1];
                Face(x, y0, z, x, y0 - 1, z); // bottom , top ( runs are merged : the voxel past each end is empty )
                Face(x, y1, z, x, y1 + 1, z);
                // sides : just the stretches of this run the neighbour column doesn't cover ( not every voxel up a fat run )
                for (int s = 0; s < 4; s++)
                {
                    int nx = x + (s == 0 ? -1 : s == 1 ? 1 : 0), nz = z + (s == 2 ? -1 : s == 3 ? 1 : 0);
                    runs.TryGetValue(ColKey(nx, nz), out var nr);
                    int y = y0;
                    if (nr != null)
                        for (int j = 0; j < nr.Count && y <= y1; j += 2)
                        {
                            if (nr[j + 1] < y) continue;
                            for (int g = y; g < Mathf.Min(nr[j], y1 + 1); g++) Face(x, g, z, nx, g, nz); // gap below this run of theirs
                            y = Mathf.Max(y, nr[j + 1] + 1);
                        }
                    for (int g = y; g <= y1; g++) Face(x, g, z, nx, g, nz);
                }
            }
        }
        return size;
    }

    // sort runs ( y0 y1 pairs ) and join the ones that touch
    static void Merge(List<int> r)
    {
        var pairs = new List<(int, int)>(r.Count / 2);
        for (int i = 0; i < r.Count; i += 2) pairs.Add((r[i], r[i + 1]));
        pairs.Sort();
        r.Clear();
        foreach (var (a, b) in pairs)
        {
            if (r.Count > 0 && a <= r[r.Count - 1] + 1) r[r.Count - 1] = Mathf.Max(r[r.Count - 1], b);
            else { r.Add(a); r.Add(b); }
        }
    }

    static void Quad(List<Vector3> v, List<int> t, int a, int b, int c, int d, Vector3 outward)
    {
        Vector3 n = Vector3.Cross(v[b] - v[a], v[c] - v[a]) + Vector3.Cross(v[c] - v[a], v[d] - v[a]);
        if (Vector3.Dot(n, outward) < 0) { int s = b; b = d; d = s; }
        t.Add(a); t.Add(b); t.Add(c);
        t.Add(a); t.Add(c); t.Add(d);
    }
}
