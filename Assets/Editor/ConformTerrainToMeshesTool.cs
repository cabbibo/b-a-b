using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using UnityEditor;
using UnityEditor.TerrainTools;
using UnityEditorInternal;
using UnityEngine;

/// <summary>
/// Terrain brush that pulls the heightmap up/down onto whatever colliders sit above it.
/// For every heightmap texel under the brush it fires a top-down ray on the chosen layers;
/// wherever it hits, that becomes the target height. Wherever it misses, the existing terrain
/// height is the target, so the painted patch always melts back into the surrounding terrain.
///
/// Smooth Amount blurs that target field before it is blended in:
///   0 -> the terrain lands exactly on the raycast surface (with strength at 1)
///   1 -> a heavily blurred version of it, i.e. a soft mound that follows the mesh loosely
/// </summary>
/// Ported from Snow Angel ( Unity 6 overlay tool ) to the Unity 2022 TerrainPaintTool:
/// no overlay icons, settings load on entering the tool, brush preview drawn in OnSceneGUI.
internal class ConformTerrainToMeshesTool : TerrainPaintTool<ConformTerrainToMeshesTool>
{
    const string k_ToolName = "Conform To Meshes";
    const string k_PrefsPrefix = "ConformTerrainToMeshesTool.";

    // Box blur applied this many times to approximate a gaussian.
    const int k_BlurIterations = 3;
    // Cap on the extra ring of samples taken around the brush so the blur has something to pull from.
    const int k_MaxPadTexels = 64;
    // Guard against someone painting with a huge brush on a 4k heightmap and locking up the editor.
    const int k_MaxSamplesPerTerrain = 1024 * 1024;

    enum ConformMode
    {
        Both,
        RaiseOnly,
        LowerOnly,
    }

    // which side of the mesh the terrain meets : its top ( rays down ) or its underside ( rays up )
    enum ConformSurface
    {
        Top,
        Bottom,
    }

    [SerializeField] ConformSurface m_Surface = ConformSurface.Top;
    // rays hit a convex version of each mesh, so the terrain bridges dents / arches instead of going inside
    [SerializeField] bool m_ConvexHull;
    readonly Dictionary<MeshCollider, MeshCollider> m_HullProxies = new Dictionary<MeshCollider, MeshCollider>();

    [SerializeField] int m_LayerMask = ~0;
    [SerializeField] float m_SmoothAmount = 0.25f;
    [SerializeField] float m_SmoothScale = 1f;
    [SerializeField] float m_HeightOffset;
    [SerializeField] ConformMode m_Mode = ConformMode.Both;
    [SerializeField] bool m_IgnoreTerrainColliders = true;
    [SerializeField] bool m_HitTriggers;
    [SerializeField] bool m_HitBackfaces;
    [SerializeField] float m_RayStartAbove = 50f;
    [SerializeField] AnimationCurve m_Falloff = new AnimationCurve(
        new Keyframe(0f, 1f, 0f, 0f),
        new Keyframe(1f, 0f, 0f, 0f));

    bool m_ShowControls = true;
    bool m_StrokeActive;
    readonly HashSet<TerrainData> m_UndoRecordedThisStroke = new HashSet<TerrainData>();

    static class Styles
    {
        public static readonly GUIContent controls = EditorGUIUtility.TrTextContent("Conform To Meshes Controls");
        public static readonly GUIContent description = EditorGUIUtility.TrTextContent(
            "Raises or lowers the Terrain onto the colliders above it. Each heightmap sample under the brush " +
            "is raycast straight down against the selected layers; hits become the target height, misses keep " +
            "the current terrain height so the edges blend away.\n\n" +
            "Smooth Amount blurs the target before it is applied: 0 sits exactly on the mesh, 1 is a soft mound.");
        public static readonly GUIContent layers = EditorGUIUtility.TrTextContent("Conform To Layers",
            "Only colliders on these layers are raycast against. Leave the Terrain's own layer out of this.");
        public static readonly GUIContent smoothAmount = EditorGUIUtility.TrTextContent("Smooth Amount",
            "0 = terrain lands exactly on the raycast surface. 1 = heavily blurred, soft blend.");
        public static readonly GUIContent smoothScale = EditorGUIUtility.TrTextContent("Smooth Scale",
            "Multiplies the blur radius, which is otherwise relative to the brush size.");
        public static readonly GUIContent heightOffset = EditorGUIUtility.TrTextContent("Height Offset (m)",
            "World units added to mesh hits only. Negative values sink the terrain under the mesh. " +
            "Samples that miss every mesh keep their current height, so this does not shift the whole brush area.");
        public static readonly GUIContent ignoreTerrainColliders = EditorGUIUtility.TrTextContent("Ignore Terrain Colliders",
            "Treat hits on a TerrainCollider as misses. Keep this on unless you really want to conform one terrain to another.");
        public static readonly GUIContent mode = EditorGUIUtility.TrTextContent("Mode",
            "Restrict the brush to only pushing the terrain up, or only down.");
        public static readonly GUIContent surface = EditorGUIUtility.TrTextContent("Surface",
            "Top : terrain meets the top of the mesh ( rays down ). Bottom : terrain meets its underside ( rays up ).");
        public static readonly GUIContent convexHull = EditorGUIUtility.TrTextContent("Convex Hull",
            "Rays hit a convex hull of each mesh instead of the mesh itself, so the terrain bridges over dents, " +
            "holes and arches rather than going inside them.");
        public static readonly GUIContent hitTriggers = EditorGUIUtility.TrTextContent("Hit Triggers", "Include trigger colliders.");
        public static readonly GUIContent hitBackfaces = EditorGUIUtility.TrTextContent("Hit Backfaces",
            "Include backfaces. Useful for open/inverted meshes.");
        public static readonly GUIContent rayStartAbove = EditorGUIUtility.TrTextContent("Ray Start Above",
            "Rays start this far above the tallest of (terrain top, cursor). Raise it if meshes float high above the terrain.");
        public static readonly GUIContent falloff = EditorGUIUtility.TrTextContent("Brush Falloff",
            "Blend weight from the centre of the brush (0) to its edge (1).");
    }

    public override string GetName() => k_ToolName;
    public override string GetDescription() => Styles.description.text;

    public override void OnEnterToolMode()
    {
        base.OnEnterToolMode();
        LoadSettings();
    }

    public override void OnExitToolMode()
    {
        EndStroke();
        SaveSettings();
        base.OnExitToolMode();
    }

    #region GUI

    void OnToolSettingsGUI(Terrain terrain, IOnInspectorGUI editContext)
    {
        EditorGUI.BeginChangeCheck();

        m_ShowControls = EditorGUILayout.Foldout(m_ShowControls, Styles.controls, true);
        if (m_ShowControls)
        {
            EditorGUILayout.BeginVertical("GroupBox");

            int concatenated = InternalEditorUtility.LayerMaskToConcatenatedLayersMask(m_LayerMask);
            concatenated = EditorGUILayout.MaskField(Styles.layers, concatenated, InternalEditorUtility.layers);
            m_LayerMask = InternalEditorUtility.ConcatenatedLayersMaskToLayerMask(concatenated);

            m_Surface = (ConformSurface)EditorGUILayout.EnumPopup(Styles.surface, m_Surface);
            m_ConvexHull = EditorGUILayout.Toggle(Styles.convexHull, m_ConvexHull);

            m_SmoothAmount = EditorGUILayout.Slider(Styles.smoothAmount, m_SmoothAmount, 0f, 1f);
            m_SmoothScale = EditorGUILayout.Slider(Styles.smoothScale, m_SmoothScale, 0.1f, 4f);
            m_HeightOffset = EditorGUILayout.FloatField(Styles.heightOffset, m_HeightOffset);
            m_Mode = (ConformMode)EditorGUILayout.EnumPopup(Styles.mode, m_Mode);
            m_Falloff = EditorGUILayout.CurveField(Styles.falloff, m_Falloff, Color.green, new Rect(0f, 0f, 1f, 1f));

            m_IgnoreTerrainColliders = EditorGUILayout.Toggle(Styles.ignoreTerrainColliders, m_IgnoreTerrainColliders);
            m_HitTriggers = EditorGUILayout.Toggle(Styles.hitTriggers, m_HitTriggers);
            m_HitBackfaces = EditorGUILayout.Toggle(Styles.hitBackfaces, m_HitBackfaces);
            m_RayStartAbove = EditorGUILayout.FloatField(Styles.rayStartAbove, m_RayStartAbove);

            EditorGUILayout.EndVertical();
        }

        if (EditorGUI.EndChangeCheck())
            SaveSettings();
    }

    public override void OnInspectorGUI(Terrain terrain, IOnInspectorGUI editContext)
    {
        EditorGUILayout.HelpBox(Styles.description.text, MessageType.None);
        editContext.ShowBrushesGUI(0, BrushGUIEditFlags.Size | BrushGUIEditFlags.Opacity, 0);
        OnToolSettingsGUI(terrain, editContext);
    }

    void DrawBrushPreview(IOnSceneGUI editContext)
    {
        if (!editContext.hitValidTerrain || Event.current.type != EventType.Repaint)
            return;

        Vector3 center = editContext.raycastHit.point;
        float radius = editContext.brushSize * 0.5f;

        using (new Handles.DrawingScope(new Color(0.2f, 0.9f, 0.4f, 0.9f)))
            Handles.DrawWireDisc(center, Vector3.up, radius);

        // Second ring showing how far the smoothing reaches past the brush.
        float blur = BlurRadiusWorld(radius);
        if (blur > 0.01f)
        {
            using (new Handles.DrawingScope(new Color(0.2f, 0.9f, 0.4f, 0.35f)))
                Handles.DrawWireDisc(center, Vector3.up, radius + blur);
        }
    }

    public override void OnSceneGUI(Terrain terrain, IOnSceneGUI editContext)
    {
        Event e = Event.current;
        if (e.type == EventType.MouseUp || e.type == EventType.MouseLeaveWindow || e.rawType == EventType.MouseUp)
            EndStroke();

        DrawBrushPreview(editContext);
        editContext.Repaint();
    }

    #endregion

    #region Painting

    public override bool OnPaint(Terrain terrain, IOnPaint editContext)
    {
        if (terrain == null || terrain.terrainData == null || !editContext.hitValidTerrain)
            return false;

        Vector3 center = editContext.raycastHit.point;
        float radius = Mathf.Max(0.001f, editContext.brushSize * 0.5f);
        float strength = Mathf.Clamp01(editContext.brushStrength);
        if (strength <= 0f)
            return false;

        if (!m_StrokeActive)
        {
            m_StrokeActive = true;
            m_UndoRecordedThisStroke.Clear();
        }

        // A brush near a tile border spills onto the neighbours, so hit every terrain it overlaps.
        // The target field is built in world space, so shared edge texels resolve to the same height.
        foreach (Terrain t in Terrain.activeTerrains)
        {
            if (t == null || t.terrainData == null)
                continue;
            if (!OverlapsBrush(t, center, radius))
                continue;

            ConformTerrainUnderBrush(t, center, radius, strength);
        }

        return true;
    }

    static bool OverlapsBrush(Terrain terrain, Vector3 center, float radius)
    {
        Vector3 origin = terrain.transform.position;
        Vector3 size = terrain.terrainData.size;
        return center.x + radius >= origin.x && center.x - radius <= origin.x + size.x
            && center.z + radius >= origin.z && center.z - radius <= origin.z + size.z;
    }

    /// <summary>How far past the brush the smoothing reaches, in world units.</summary>
    float BlurRadiusWorld(float brushRadius)
    {
        return brushRadius * m_SmoothAmount * m_SmoothScale;
    }

    void ConformTerrainUnderBrush(Terrain terrain, Vector3 center, float radius, float strength)
    {
        TerrainData data = terrain.terrainData;
        Vector3 origin = terrain.transform.position;
        Vector3 size = data.size;
        int res = data.heightmapResolution;
        float stepX = size.x / (res - 1);
        float stepZ = size.z / (res - 1);

        // Texel range covering the brush circle, in this tile's heightmap index space.
        int x0 = Mathf.FloorToInt((center.x - radius - origin.x) / stepX);
        int x1 = Mathf.CeilToInt((center.x + radius - origin.x) / stepX);
        int y0 = Mathf.FloorToInt((center.z - radius - origin.z) / stepZ);
        int y1 = Mathf.CeilToInt((center.z + radius - origin.z) / stepZ);

        // Texels we are actually allowed to write to on this tile.
        int wx0 = Mathf.Clamp(x0, 0, res - 1);
        int wx1 = Mathf.Clamp(x1, 0, res - 1);
        int wy0 = Mathf.Clamp(y0, 0, res - 1);
        int wy1 = Mathf.Clamp(y1, 0, res - 1);
        if (wx1 < wx0 || wy1 < wy0)
            return;

        int blurTexels = Mathf.RoundToInt(BlurRadiusWorld(radius) / Mathf.Max(stepX, stepZ));
        blurTexels = Mathf.Clamp(blurTexels, 0, res);
        int pad = Mathf.Min(blurTexels * k_BlurIterations, k_MaxPadTexels);

        // Sampled region, deliberately not clamped to the tile: reading past the edge keeps the blur
        // consistent with what the neighbouring tile computes for the same world position.
        int sx0 = x0 - pad;
        int sy0 = y0 - pad;
        int w = (x1 + pad) - sx0 + 1;
        int h = (y1 + pad) - sy0 + 1;
        if (w <= 0 || h <= 0)
            return;

        if ((long)w * h > k_MaxSamplesPerTerrain)
        {
            Debug.LogWarning($"[{k_ToolName}] Brush covers {(long)w * h} heightmap samples on '{terrain.name}'. " +
                             "Reduce the brush size, the smooth amount, or the heightmap resolution.");
            return;
        }

        // World-space Y of the surface we want, per sample.
        float[] target = new float[w * h];
        SampleTargetHeights(terrain, origin, size, res, stepX, stepZ, sx0, sy0, w, h, center, target);

        if (blurTexels > 0)
            BlurInPlace(target, w, h, blurTexels, k_BlurIterations);

        int ww = wx1 - wx0 + 1;
        int wh = wy1 - wy0 + 1;
        float[,] heights = data.GetHeights(wx0, wy0, ww, wh);

        float invRadius = 1f / radius;
        float invSizeY = 1f / size.y;
        bool changed = false;

        for (int y = 0; y < wh; y++)
        {
            float worldZ = origin.z + (wy0 + y) * stepZ;
            float dz = worldZ - center.z;

            for (int x = 0; x < ww; x++)
            {
                float worldX = origin.x + (wx0 + x) * stepX;
                float dx = worldX - center.x;

                float d = Mathf.Sqrt(dx * dx + dz * dz) * invRadius;
                if (d > 1f)
                    continue;

                float weight = Mathf.Clamp01(m_Falloff.Evaluate(d)) * strength;
                if (weight <= 0f)
                    continue;

                int si = (wy0 + y - sy0) * w + (wx0 + x - sx0);
                float targetY = target[si];
                float currentY = origin.y + heights[y, x] * size.y;

                if (m_Mode == ConformMode.RaiseOnly && targetY <= currentY)
                    continue;
                if (m_Mode == ConformMode.LowerOnly && targetY >= currentY)
                    continue;

                float newY = Mathf.Lerp(currentY, targetY, weight);
                heights[y, x] = Mathf.Clamp01((newY - origin.y) * invSizeY);
                changed = true;
            }
        }

        if (!changed)
            return;

        if (m_UndoRecordedThisStroke.Add(data))
            TerrainPaintUtilityEditor.UpdateTerrainDataUndo(data, "Conform Terrain To Meshes");

        data.SetHeights(wx0, wy0, heights);
    }

    /// <summary>
    /// Fills <paramref name="target"/> with the world-space Y each sample should aim for: the top-down
    /// raycast hit where there is one, otherwise the terrain height that is already there.
    /// </summary>
    void SampleTargetHeights(Terrain terrain, Vector3 origin, Vector3 size, int res, float stepX, float stepZ,
        int sx0, int sy0, int w, int h, Vector3 brushCenter, float[] target)
    {
        int count = w * h;

        // Top : rays come down from above. Bottom : rays come up from below, hitting the underside.
        float topY = Mathf.Max(origin.y + size.y, brushCenter.y) + m_RayStartAbove;
        float bottomY = Mathf.Min(origin.y - size.y, brushCenter.y - m_RayStartAbove);
        bool fromBelow = m_Surface == ConformSurface.Bottom;
        float rayStartY = fromBelow ? bottomY : topY;
        Vector3 rayDir = fromBelow ? Vector3.up : Vector3.down;
        float rayLength = topY - bottomY;

        if (m_ConvexHull)
        {
            SampleHullHeights(terrain, origin, res, stepX, stepZ, sx0, sy0, w, h, rayStartY, rayDir, rayLength, target);
            return;
        }

        var queryParams = new QueryParameters(
            m_LayerMask,
            false,
            m_HitTriggers ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore,
            m_HitBackfaces);

        var commands = new NativeArray<RaycastCommand>(count, Allocator.TempJob);
        var results = new NativeArray<RaycastHit>(count, Allocator.TempJob);

        try
        {
            for (int y = 0; y < h; y++)
            {
                float worldZ = origin.z + (sy0 + y) * stepZ;
                for (int x = 0; x < w; x++)
                {
                    float worldX = origin.x + (sx0 + x) * stepX;
                    commands[y * w + x] = new RaycastCommand(
                        new Vector3(worldX, rayStartY, worldZ), rayDir, queryParams, rayLength);
                }
            }

            RaycastCommand.ScheduleBatch(commands, results, 64, 1, default(JobHandle)).Complete();

            for (int y = 0; y < h; y++)
            {
                float worldZ = origin.z + (sy0 + y) * stepZ;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    float worldX = origin.x + (sx0 + x) * stepX;

                    // Hits on a TerrainCollider are treated as misses, otherwise the offset would shift
                    // the whole brush area instead of only biasing against the meshes we are conforming to.
                    Collider hit = results[i].collider;
                    bool hitMesh = hit != null && !(m_IgnoreTerrainColliders && hit is TerrainCollider);

                    if (hitMesh)
                        target[i] = results[i].point.y + m_HeightOffset;
                    else
                        target[i] = ExistingHeightAt(worldX, worldZ, terrain, origin, res, sx0 + x, sy0 + y);
                }
            }
        }
        finally
        {
            commands.Dispose();
            results.Dispose();
        }
    }

    /// <summary>
    /// Convex Hull version of the sampling : every collider in the brush column is raycast on its own,
    /// with non-convex MeshColliders swapped for a hidden convex copy, so the rays can't reach inside
    /// dents / arches / holes. Nearest hit wins, misses keep the terrain height like before.
    /// </summary>
    void SampleHullHeights(Terrain terrain, Vector3 origin, int res, float stepX, float stepZ,
        int sx0, int sy0, int w, int h, float rayStartY, Vector3 rayDir, float rayLength, float[] target)
    {
        float minX = origin.x + sx0 * stepX;
        float minZ = origin.z + sy0 * stepZ;
        float maxX = origin.x + (sx0 + w - 1) * stepX;
        float maxZ = origin.z + (sy0 + h - 1) * stepZ;
        float midY = rayStartY + rayDir.y * rayLength * 0.5f;

        var column = Physics.OverlapBox(
            new Vector3((minX + maxX) * 0.5f, midY, (minZ + maxZ) * 0.5f),
            new Vector3((maxX - minX) * 0.5f + stepX, rayLength * 0.5f, (maxZ - minZ) * 0.5f + stepZ),
            Quaternion.identity,
            m_LayerMask,
            m_HitTriggers ? QueryTriggerInteraction.Collide : QueryTriggerInteraction.Ignore);

        var hulls = new List<Collider>();

        foreach (Collider c in column)
        {
            if (c.gameObject.hideFlags == HideFlags.HideAndDontSave) // one of our own hull copies
                continue;
            if (m_IgnoreTerrainColliders && c is TerrainCollider)
                continue;

            Collider hull = HullFor(c);
            if (hull != null)
                hulls.Add(hull);
        }

        Physics.SyncTransforms();

        for (int y = 0; y < h; y++)
        {
            float worldZ = origin.z + (sy0 + y) * stepZ;
            for (int x = 0; x < w; x++)
            {
                float worldX = origin.x + (sx0 + x) * stepX;
                var ray = new Ray(new Vector3(worldX, rayStartY, worldZ), rayDir);

                float best = float.MaxValue;
                float hitY = 0f;

                foreach (Collider hull in hulls)
                {
                    if (hull.Raycast(ray, out RaycastHit hit, rayLength) && hit.distance < best)
                    {
                        best = hit.distance;
                        hitY = hit.point.y;
                    }
                }

                int i = y * w + x;

                if (best < float.MaxValue)
                    target[i] = hitY + m_HeightOffset;
                else
                    target[i] = ExistingHeightAt(worldX, worldZ, terrain, origin, res, sx0 + x, sy0 + y);
            }
        }
    }

    /// <summary>Convex colliders as they are, non-convex MeshColliders get a hidden convex copy.</summary>
    Collider HullFor(Collider c)
    {
        var mc = c as MeshCollider;
        if (mc == null || mc.convex)
            return c;
        if (mc.sharedMesh == null)
            return null;

        if (!m_HullProxies.TryGetValue(mc, out MeshCollider proxy) || proxy == null)
        {
            var go = new GameObject("ConformHullProxy") { hideFlags = HideFlags.HideAndDontSave, layer = 2 };
            proxy = go.AddComponent<MeshCollider>();
            proxy.convex = true;
            m_HullProxies[mc] = proxy;
        }

        if (proxy.sharedMesh != mc.sharedMesh)
            proxy.sharedMesh = mc.sharedMesh;

        Transform src = mc.transform;
        proxy.transform.SetPositionAndRotation(src.position, src.rotation);
        proxy.transform.localScale = src.lossyScale;

        return proxy;
    }

    void ClearHullProxies()
    {
        foreach (MeshCollider proxy in m_HullProxies.Values)
        {
            if (proxy != null)
                Object.DestroyImmediate(proxy.gameObject);
        }

        m_HullProxies.Clear();
    }

    /// <summary>
    /// World-space Y of the terrain that is already at this position. Samples the owning tile so that
    /// padding outside <paramref name="terrain"/> still reads sensible values across a tiled terrain.
    /// </summary>
    static float ExistingHeightAt(float worldX, float worldZ, Terrain terrain, Vector3 origin, int res, int ix, int iy)
    {
        if (ix >= 0 && ix < res && iy >= 0 && iy < res)
            return origin.y + terrain.terrainData.GetHeight(ix, iy);

        foreach (Terrain t in Terrain.activeTerrains)
        {
            if (t == null || t.terrainData == null || t == terrain)
                continue;

            Vector3 o = t.transform.position;
            Vector3 s = t.terrainData.size;
            if (worldX < o.x || worldX > o.x + s.x || worldZ < o.z || worldZ > o.z + s.z)
                continue;

            return o.y + t.terrainData.GetInterpolatedHeight((worldX - o.x) / s.x, (worldZ - o.z) / s.z);
        }

        // Nothing there: clamp back onto the tile we are painting so the blur has a continuous value.
        int cx = Mathf.Clamp(ix, 0, res - 1);
        int cy = Mathf.Clamp(iy, 0, res - 1);
        return origin.y + terrain.terrainData.GetHeight(cx, cy);
    }

    /// <summary>Separable sliding-window box blur, so cost is independent of the radius.</summary>
    static void BlurInPlace(float[] values, int w, int h, int radius, int iterations)
    {
        if (radius <= 0)
            return;

        float[] temp = new float[values.Length];
        for (int i = 0; i < iterations; i++)
        {
            BlurAxis(values, temp, w, h, radius, true);
            BlurAxis(temp, values, w, h, radius, false);
        }
    }

    static void BlurAxis(float[] src, float[] dst, int w, int h, int radius, bool horizontal)
    {
        int lineLength = horizontal ? w : h;
        int lineCount = horizontal ? h : w;
        int stride = horizontal ? 1 : w;
        int lineStride = horizontal ? w : 1;
        int window = radius * 2 + 1;

        for (int line = 0; line < lineCount; line++)
        {
            int baseIndex = line * lineStride;

            // Prime the running sum with the clamped left half of the window.
            float sum = src[baseIndex] * (radius + 1);
            for (int i = 1; i <= radius; i++)
                sum += src[baseIndex + Mathf.Min(i, lineLength - 1) * stride];

            for (int i = 0; i < lineLength; i++)
            {
                dst[baseIndex + i * stride] = sum / window;

                int add = Mathf.Min(i + radius + 1, lineLength - 1);
                int remove = Mathf.Max(i - radius, 0);
                sum += src[baseIndex + add * stride] - src[baseIndex + remove * stride];
            }
        }
    }

    void EndStroke()
    {
        m_StrokeActive = false;
        m_UndoRecordedThisStroke.Clear();

        // hull copies only live for a stroke, so they never get in the way of anything else
        ClearHullProxies();
    }

    #endregion

    #region Settings persistence

    void SaveSettings()
    {
        EditorPrefs.SetInt(k_PrefsPrefix + "layerMask", m_LayerMask);
        EditorPrefs.SetFloat(k_PrefsPrefix + "smoothAmount", m_SmoothAmount);
        EditorPrefs.SetFloat(k_PrefsPrefix + "smoothScale", m_SmoothScale);
        EditorPrefs.SetFloat(k_PrefsPrefix + "heightOffset", m_HeightOffset);
        EditorPrefs.SetInt(k_PrefsPrefix + "mode", (int)m_Mode);
        EditorPrefs.SetBool(k_PrefsPrefix + "ignoreTerrainColliders", m_IgnoreTerrainColliders);
        EditorPrefs.SetBool(k_PrefsPrefix + "hitTriggers", m_HitTriggers);
        EditorPrefs.SetBool(k_PrefsPrefix + "hitBackfaces", m_HitBackfaces);
        EditorPrefs.SetFloat(k_PrefsPrefix + "rayStartAbove", m_RayStartAbove);
        EditorPrefs.SetInt(k_PrefsPrefix + "surface", (int)m_Surface);
        EditorPrefs.SetBool(k_PrefsPrefix + "convexHull", m_ConvexHull);
    }

    void LoadSettings()
    {
        m_LayerMask = EditorPrefs.GetInt(k_PrefsPrefix + "layerMask", m_LayerMask);
        m_SmoothAmount = EditorPrefs.GetFloat(k_PrefsPrefix + "smoothAmount", m_SmoothAmount);
        m_SmoothScale = EditorPrefs.GetFloat(k_PrefsPrefix + "smoothScale", m_SmoothScale);
        m_HeightOffset = EditorPrefs.GetFloat(k_PrefsPrefix + "heightOffset", m_HeightOffset);
        m_Mode = (ConformMode)EditorPrefs.GetInt(k_PrefsPrefix + "mode", (int)m_Mode);
        m_IgnoreTerrainColliders = EditorPrefs.GetBool(k_PrefsPrefix + "ignoreTerrainColliders", m_IgnoreTerrainColliders);
        m_HitTriggers = EditorPrefs.GetBool(k_PrefsPrefix + "hitTriggers", m_HitTriggers);
        m_HitBackfaces = EditorPrefs.GetBool(k_PrefsPrefix + "hitBackfaces", m_HitBackfaces);
        m_RayStartAbove = EditorPrefs.GetFloat(k_PrefsPrefix + "rayStartAbove", m_RayStartAbove);
        m_Surface = (ConformSurface)EditorPrefs.GetInt(k_PrefsPrefix + "surface", (int)m_Surface);
        m_ConvexHull = EditorPrefs.GetBool(k_PrefsPrefix + "convexHull", m_ConvexHull);
    }

    #endregion
}
