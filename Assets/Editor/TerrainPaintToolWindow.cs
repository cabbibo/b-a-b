using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/*

    Bird Island > Terrain Painter

    The wind / biome / food / bird / flower painters as an editor tool : nothing needs to be in the scene.
    Pick a painter, turn on Paint, and paint on the island terrain in the Scene view.

    Same data + files as the old in-scene TerrainPainter :
        reads / writes  Assets/StreamingAssets/Terrain/<IslandData name>_<Painter>.dna   ( the editable data )
        writes          Assets/Terrains/Data/<IslandData name>_<Painter>.exr             ( what the game reads )
    and the same compute shader ( PaintTerrainTool.compute ) + debug materials for the preview.

    A painter can own more than one map : Biome is BiomePainter1 + BiomePainter2 ( 4 biomes each,
    the game still reads them as biomeMap1 / biomeMap2 ), shown and saved together.

    Only works with ONE island scene open ( BaseScene etc are fine ).

    Keys while painting :  hold C = reverse ( paint the opposite way / erase ),  Alt + drag = orbit as usual,
                          Ctrl+Z / Ctrl+Y = undo / redo a stroke ( goes through Unity's undo )

*/
public class TerrainPaintToolWindow : EditorWindow
{
    // one 1024x1024 map of 4 values ( one .dna + one .exr )
    class MapDef
    {
        public string fileName;          // matches the old painter GameObject names, so the files line up
        public string kernel;
        public string[] brushes;         // always 4, one per channel
        public string previewMaterialGUID;
        public int shownBrushes;         // how many channels the preview draws at once
        public string islandDataField;   // the IslandData texture the .exr belongs in
    }

    class PainterDef
    {
        public string label;
        public MapDef[] maps;
    }

    static readonly MapDef WindMap = new MapDef
    {
        fileName = "WindPainter", kernel = "PaintWind",
        brushes = new[] { "Direction (drag the way the wind goes)", "Up / Down (drag up or down on screen)", "Calm (towards no wind)", "Strengthen" },
        previewMaterialGUID = "b28062a47b9743f428b62c303bc77b0a", shownBrushes = 1, islandDataField = "windMap",
    };

    static readonly MapDef BiomeMap1 = new MapDef
    {
        fileName = "BiomePainter1", kernel = "PaintBiome",
        brushes = new[] { "Mountain", "Temple", "Desert", "Forest" },
        previewMaterialGUID = "db82a31ff0626034092ef6b62feaa88c", shownBrushes = 4, islandDataField = "biomeMap1",
    };

    static readonly MapDef BiomeMap2 = new MapDef
    {
        fileName = "BiomePainter2", kernel = "PaintBiome",
        brushes = new[] { "Lighthouse", "Cave", "City", "Extra" },
        previewMaterialGUID = "eb39ff5a1e87e6e4d8145df20bc70e24", shownBrushes = 4, islandDataField = "biomeMap2",
    };

    static readonly MapDef FoodMap = new MapDef
    {
        fileName = "FoodPainter", kernel = "PaintFood",
        brushes = new[] { "Butterflies", "Small Birds", "Big Birds", "Lizards / Water" },
        previewMaterialGUID = "d3bf4db904dc4b148b7113fdaefa2e07", shownBrushes = 4, islandDataField = "foodMap",
    };

    // which bird each brush paints is chosen on the island's Painted Birds ( see BrushNames )
    static readonly MapDef BirdMap1 = new MapDef
    {
        fileName = "BirdPainter1", kernel = "PaintFood",
        brushes = new[] { "Birds 1", "Birds 2", "Birds 3", "Birds 4" },
        previewMaterialGUID = "d3bf4db904dc4b148b7113fdaefa2e07", shownBrushes = 4, islandDataField = "birdMap1",
    };

    static readonly MapDef BirdMap2 = new MapDef
    {
        fileName = "BirdPainter2", kernel = "PaintFood",
        brushes = new[] { "Birds 5", "Birds 6", "Birds 7", "Birds 8" },
        previewMaterialGUID = "d3bf4db904dc4b148b7113fdaefa2e07", shownBrushes = 4, islandDataField = "birdMap2",
    };

    // birds that aren't there until the game switches their area on ( BirdManager.Activate ). Named under the brush
    static readonly MapDef BirdAreas1 = new MapDef
    {
        fileName = "BirdAreas1", kernel = "PaintFood",
        brushes = new[] { "Area 1", "Area 2", "Area 3", "Area 4" },
        previewMaterialGUID = "d3bf4db904dc4b148b7113fdaefa2e07", shownBrushes = 4, islandDataField = "birdAreas1",
    };

    static readonly MapDef BirdAreas2 = new MapDef
    {
        fileName = "BirdAreas2", kernel = "PaintFood",
        brushes = new[] { "Area 5", "Area 6", "Area 7", "Area 8" },
        previewMaterialGUID = "d3bf4db904dc4b148b7113fdaefa2e07", shownBrushes = 4, islandDataField = "birdAreas2",
    };

    // what birds eat , not what you eat ( that's Food )
    static readonly MapDef BirdFoodMap = new MapDef
    {
        fileName = "BirdFood", kernel = "PaintFood",
        brushes = new[] { "Seeds and worms", "Nectar", "Bugs", "Fish" },
        previewMaterialGUID = "d3bf4db904dc4b148b7113fdaefa2e07", shownBrushes = 4, islandDataField = "birdFoodMap",
    };

    // each brush is a mix of plants , chosen under it ( PaintedPlants )
    static readonly MapDef PlantMap1 = new MapDef
    {
        fileName = "PlantPainter1", kernel = "PaintFood",
        brushes = new[] { "Mix 1", "Mix 2", "Mix 3", "Mix 4" },
        previewMaterialGUID = "d3bf4db904dc4b148b7113fdaefa2e07", shownBrushes = 4, islandDataField = "plantMap1",
    };

    static readonly MapDef PlantMap2 = new MapDef
    {
        fileName = "PlantPainter2", kernel = "PaintFood",
        brushes = new[] { "Mix 5", "Mix 6", "Mix 7", "Mix 8" },
        previewMaterialGUID = "d3bf4db904dc4b148b7113fdaefa2e07", shownBrushes = 4, islandDataField = "plantMap2",
    };

    static readonly PainterDef[] Painters =
    {
        new PainterDef { label = "Wind", maps = new[] { WindMap } },
        new PainterDef { label = "Biome", maps = new[] { BiomeMap1, BiomeMap2 } },
        new PainterDef { label = "Food", maps = new[] { FoodMap } },
        new PainterDef { label = "Birds", maps = new[] { BirdMap1, BirdMap2 } },
        new PainterDef { label = "Bird Areas", maps = new[] { BirdAreas1, BirdAreas2 } },
        new PainterDef { label = "Bird Food", maps = new[] { BirdFoodMap } },
        new PainterDef { label = "Flowers / Grass", maps = new[] { PlantMap1, PlantMap2 } },
    };

    const string ComputePath = "Assets/Resources/Shaders/Compute/PaintTerrainTool.compute";
    const int Width = 1024;
    const int Count = Width * Width;
    const int UndoSize = 10;


    // brush settings ( kept between uses )
    int painterIndex = -1;
    bool painting;
    bool showPreview = true;
    bool showPlantValues; // the plants themselves show where they are
    int brush;            // across all the painter's maps : map = brush / 4, channel = brush % 4
    float paintSize = 100;
    float paintOpacity = 1;
    float paintStrength = 1; // -1 while C is held
    float plantDensity = 1;  // flowers and grass : how thick a stroke leaves them


    // loaded state
    class Layer
    {
        public MapDef def;
        public ComputeBuffer buffer;
        public Material preview;
        public int kernel;
        public bool dirty;
        public MaterialPropertyBlock block;
    }

    ComputeShader compute;
    IslandData island;
    int loadedPainter = -1;
    Layer[] layers;

    // one shared history : each entry is a snapshot of one layer after a change
    class UndoEntry
    {
        public int layer;
        public float[] data;
    }

    readonly List<UndoEntry> undoStack = new();
    int undoPos;

    // Unity's own undo ( Ctrl+Z / Ctrl+Y / Edit menu ) records undoPos on this, and we jump there when it changes
    TerrainPaintUndoTracker tracker;

    // brush / stroke
    bool hasHit;
    Vector3 hitPoint;
    Vector3 hitNormal = Vector3.up;
    bool stroking;
    Vector3 paintPosition;
    Vector3 paintDirection;
    Vector2 screenPosition;
    Vector2 screenDirection;

    GUIStyle errorStyle;

    bool Dirty
    {
        get
        {
            if (layers == null)
            {
                return false;
            }

            foreach (var l in layers)
            {
                if (l.dirty)
                {
                    return true;
                }
            }

            return false;
        }
    }

    Layer BrushLayer => layers[brush / 4];
    int BrushChannel => brush % 4;


    [MenuItem("Bird Island/Terrain Painter")]
    public static void Open()
    {
        GetWindow<TerrainPaintToolWindow>("Terrain Painter").Show();
    }

    // straight to one bird's brush , or one area's ( 8 to 15 )
    public static void OpenBirds(int birdBrush)
    {
        var w = GetWindow<TerrainPaintToolWindow>("Terrain Painter");
        w.MaybeSave();
        w.painterIndex = System.Array.FindIndex(Painters, p => p.label == (birdBrush >= 8 ? "Bird Areas" : "Birds"));
        w.brush = Mathf.Clamp(birdBrush % 8, 0, 7);
        w.painting = true;
        w.Show();
    }


    // straight to one of the bird foods , or one of the plant mixes
    public static void OpenFood(int foodBrush) => OpenAt("Bird Food", Mathf.Clamp(foodBrush, 0, 3));
    public static void OpenPlants(int mix) => OpenAt("Flowers / Grass", Mathf.Clamp(mix, 0, 7));

    static void OpenAt(string label, int brush)
    {
        var w = GetWindow<TerrainPaintToolWindow>("Terrain Painter");
        w.MaybeSave();
        w.painterIndex = System.Array.FindIndex(Painters, p => p.label == label);
        w.brush = brush;
        w.painting = true;
        w.Show();
    }


    void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        Camera.onPreCull += DrawPreview;
        EditorSceneManager.sceneClosing += OnSceneClosing;
        EditorSceneManager.sceneOpened += OnSceneOpened;
        Undo.undoRedoPerformed += OnUndoRedo;

        tracker = CreateInstance<TerrainPaintUndoTracker>();
        tracker.hideFlags = HideFlags.HideAndDontSave;
    }

    void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        Camera.onPreCull -= DrawPreview;
        EditorSceneManager.sceneClosing -= OnSceneClosing;
        EditorSceneManager.sceneOpened -= OnSceneOpened;
        Undo.undoRedoPerformed -= OnUndoRedo;

        MaybeSave();
        Release();

        Undo.ClearUndo(tracker);
        DestroyImmediate(tracker);
    }

    void OnSceneClosing(Scene scene, bool removingScene)
    {
        MaybeSave();
        Release();
    }

    void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        Repaint();
    }


    /*
        ------------------------------------------------------------
        Validity : exactly one island scene ( one with an IslandController, BaseScene etc don't count ),
        with exactly one IslandData that has a terrain
        ------------------------------------------------------------
    */

    string FindIsland(out IslandData found)
    {
        found = null;

        var islandScenes = new HashSet<Scene>();

        foreach (var controller in Object.FindObjectsOfType<IslandController>(true))
        {
            islandScenes.Add(controller.gameObject.scene);
        }

        if (islandScenes.Count == 0)
        {
            return "No island scene open ( no IslandController ), nothing to paint.";
        }

        if (islandScenes.Count > 1)
        {
            return islandScenes.Count + " island scenes are open. The terrain painter only works with ONE island scene open : close the others.";
        }

        var islandScene = default(Scene);

        foreach (var s in islandScenes)
        {
            islandScene = s;
        }

        var islands = new List<IslandData>();

        foreach (var data in Object.FindObjectsOfType<IslandData>(true))
        {
            if (data.gameObject.scene == islandScene)
            {
                islands.Add(data);
            }
        }

        if (islands.Count == 0)
        {
            return "No IslandData in " + islandScene.name + ", nothing to paint.";
        }

        if (islands.Count > 1)
        {
            return islands.Count + " IslandData objects in " + islandScene.name + ". Only one is allowed.";
        }

        if (islands[0].terrain == null)
        {
            return "The IslandData ( " + islands[0].name + " ) has no terrain assigned.";
        }

        found = islands[0];
        return null;
    }

    // keeps the loaded data matching the scene + chosen painter, returns false if we can't paint
    bool EnsureLoaded(out string problem)
    {
        problem = FindIsland(out IslandData current);

        if (problem != null || painterIndex < 0)
        {
            if (layers != null)
            {
                Release();
            }

            return false;
        }

        if (layers == null || island != current || loadedPainter != painterIndex)
        {
            Release();
            island = current;
            Load(painterIndex);
        }

        return layers != null;
    }


    /*
        ------------------------------------------------------------
        Window
        ------------------------------------------------------------
    */

    void OnGUI()
    {
        if (errorStyle == null)
        {
            errorStyle = new GUIStyle(EditorStyles.boldLabel) { wordWrap = true, fontSize = 13 };
            errorStyle.normal.textColor = new Color(1f, .25f, .25f);
        }

        SceneDropdown();

        bool ok = EnsureLoaded(out string problem);

        if (problem != null)
        {
            GUILayout.Label("ERROR : " + problem, errorStyle);
            EditorGUILayout.Space();
            GUI.enabled = false;
        }
        else
        {
            FindIsland(out IslandData shown);
            GUILayout.Label("Island : " + shown.name + "  ( " + shown.gameObject.scene.name + " )", EditorStyles.boldLabel);
        }

        // which painter
        string[] labels = new string[Painters.Length];

        for (int i = 0; i < Painters.Length; i++)
        {
            labels[i] = Painters[i].label;
        }

        bool narrow = position.width < 620; // two rows , or the names don't fit
        int picked = GUILayout.SelectionGrid(painterIndex, labels, narrow ? 4 : labels.Length, GUILayout.Height(narrow ? 48 : 26));

        if (picked != painterIndex)
        {
            MaybeSave();
            painterIndex = picked;
            brush = 0;
            GUIUtility.ExitGUI(); // reload next GUI pass
        }

        if (painterIndex < 0)
        {
            EditorGUILayout.HelpBox("Pick a painter.", MessageType.Info);
            GUI.enabled = true;
            return;
        }

        if (!ok)
        {
            GUI.enabled = true;
            return;
        }

        EditorGUILayout.Space();

        // paint on / off
        var old = GUI.backgroundColor;
        GUI.backgroundColor = painting ? new Color(.4f, 1f, .5f) : old;

        if (GUILayout.Button(painting ? "PAINTING ( click to stop )" : "Paint", GUILayout.Height(32)))
        {
            painting = !painting;
            SceneView.RepaintAll();
        }

        GUI.backgroundColor = old;

        bool plants = layers[0].def == PlantMap1;

        if (plants)
        {
            showPlantValues = EditorGUILayout.Toggle("Show Values", showPlantValues);
        }
        else
        {
            showPreview = EditorGUILayout.Toggle("Show Values", showPreview);
        }

        if (layers[0].def == WindMap && GUILayout.Button("Wind up in the air ( Wind Layers )"))
        {
            painting = false;
            WindLayersWindow.Open();
        }

        EditorGUILayout.Space();

        // every brush of every map this painter owns
        var brushNames = new List<string>();

        foreach (var l in layers)
        {
            brushNames.AddRange(l.def.brushes);
        }

        if (layers[0].def == BirdMap1)
        {
            LivingBirds.PaintedBirdsEditor.BrushNames(brushNames); // "Birds 1" becomes "Starling" and so on
        }

        bool areas = layers[0].def == BirdAreas1;

        if (areas)
        {
            LivingBirds.BirdAreasGUI.BrushNames(brushNames);
        }

        if (plants)
        {
            Plants.PlantsGUI.BrushNames(brushNames);
        }

        brush = EditorGUILayout.Popup("Brush", brush, brushNames.ToArray());

        if (areas)
        {
            LivingBirds.BirdAreasGUI.UnderTheBrush(brush);
        }

        if (layers[0].def == BirdMap1)
        {
            LivingBirds.PaintedBirdsEditor.UnderTheBrush(brush); // who lives in it
        }

        if (plants && Plants.PlantsGUI.UnderTheBrush(brush, island))
        {
            Grow(); // set up just now : show it what's painted
        }

        if (layers[0].def == BirdFoodMap)
        {
            LivingBirds.BirdFoodGUI.UnderTheBrush(brush, island);
        }

        // a biome is what grows in it and who lives there
        if (layers[0].def == BiomeMap1)
        {
            if (Plants.PlantsGUI.UnderTheBrush(brush + 8, island))
            {
                Grow();
            }

            LivingBirds.PaintedBirdsEditor.InTheBiome(brush);
        }

        paintSize = EditorGUILayout.Slider("Size", paintSize, 1, 1000);
        paintOpacity = EditorGUILayout.Slider(new GUIContent("Opacity", "How fast a stroke gets there."), paintOpacity, 0, 1);

        if (plants)
        {
            plantDensity = EditorGUILayout.Slider(new GUIContent("Density", "How thick they grow where you paint. 1 = all of the mix, .3 = about a third of it. Painting thinner over thick thins it out."), plantDensity, .05f, 1);
        }

        EditorGUILayout.LabelField("Strength", paintStrength > 0 ? "+1" : "-1 ( C held )");
        EditorGUILayout.HelpBox("Hold C to paint the opposite way. Alt + drag still orbits.", MessageType.None);

        EditorGUILayout.Space();

        GUI.enabled = undoPos > OldestUndoPos();

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Undo  ( Ctrl+Z )"))
            {
                Undo.PerformUndo();
            }

            GUI.enabled = undoPos < undoStack.Count - 1;

            if (GUILayout.Button("Redo  ( Ctrl+Y )"))
            {
                Undo.PerformRedo();
            }
        }

        GUI.enabled = true;

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Reset To Original"))
            {
                Load(painterIndex);
            }

            if (GUILayout.Button("Reset To Flat"))
            {
                Dispatch(BrushLayer, 1);
                PushUndo(brush / 4);
            }
        }

        EditorGUILayout.Space();

        GUI.backgroundColor = Dirty ? new Color(1f, .8f, .3f) : old;

        if (GUILayout.Button(Dirty ? "Set To Current ( unsaved changes )" : "Set To Current", GUILayout.Height(28)))
        {
            Save();
        }

        GUI.backgroundColor = old;

        EditorGUILayout.Space();

        foreach (var l in layers)
        {
            EditorGUILayout.LabelField("Data", DnaPath(l.def).Replace(Application.dataPath, "Assets"), EditorStyles.miniLabel);
            EditorGUILayout.LabelField("Map", ExrAssetPath(l.def), EditorStyles.miniLabel);
        }
    }


    /*
        ------------------------------------------------------------
        Open Scene : swaps the open island scene for another one,
        anything else open ( BaseScene etc ) stays
        ------------------------------------------------------------
    */

    const string IslandScenesFolder = "Assets/Scenes/FINAL_SCENES/Islands";

    void SceneDropdown()
    {
        var paths = new List<string>();
        var names = new List<string> { "Open Scene..." };

        foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { IslandScenesFolder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            paths.Add(path);
            names.Add(Path.GetFileNameWithoutExtension(path));
        }

        GUI.enabled = !Application.isPlaying; // can't open scenes like this in play mode
        int picked = EditorGUILayout.Popup("Scene", 0, names.ToArray());
        GUI.enabled = true;

        if (picked > 0)
        {
            OpenIslandScene(paths[picked - 1]);
            GUIUtility.ExitGUI();
        }

        EditorGUILayout.Space();
    }

    void OpenIslandScene(string path)
    {
        MaybeSave();

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        // the island scenes open right now ( the ones with an IslandController )
        var oldIslands = new HashSet<Scene>();

        foreach (var controller in Object.FindObjectsOfType<IslandController>(true))
        {
            oldIslands.Add(controller.gameObject.scene);
        }

        // open the new one first, so we never close the last open scene
        var opened = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

        foreach (var s in oldIslands)
        {
            if (s != opened)
            {
                EditorSceneManager.CloseScene(s, true);
            }
        }

        SceneManager.SetActiveScene(opened);
        Release();
        Repaint();
    }


    /*
        ------------------------------------------------------------
        Scene view painting
        ------------------------------------------------------------
    */

    void OnSceneGUI(SceneView sceneView)
    {
        if (!painting || !EnsureLoaded(out _))
        {
            return;
        }

        var e = Event.current;
        int id = GUIUtility.GetControlID(FocusType.Passive);

        if (e.type == EventType.Layout)
        {
            HandleUtility.AddDefaultControl(id);
        }

        // hold C to reverse
        if (e.keyCode == KeyCode.C)
        {
            if (e.type == EventType.KeyDown)
            {
                paintStrength = -1;
                e.Use();
                Repaint();
            }
            else if (e.type == EventType.KeyUp)
            {
                paintStrength = 1;
                e.Use();
                Repaint();
            }
        }

        if (e.alt)
        {
            return; // leave navigation alone
        }

        if (e.type == EventType.MouseMove || e.type == EventType.MouseDown || e.type == EventType.MouseDrag)
        {
            TraceBrush(e, sceneView);
            sceneView.Repaint();
        }

        if (e.type == EventType.MouseDown && e.button == 0 && hasHit)
        {
            stroking = true;
            GUIUtility.hotControl = id;

            paintPosition = hitPoint;
            paintDirection = Vector3.zero;
            screenDirection = Vector2.zero;

            e.Use();
        }

        if (e.type == EventType.MouseDrag && e.button == 0 && stroking)
        {
            if (hasHit)
            {
                paintDirection = hitPoint - paintPosition;
                paintPosition = hitPoint;
                Dispatch(BrushLayer, 0);
                GrowWhilePainting(brush / 4);
            }

            e.Use();
        }

        if (e.type == EventType.MouseUp && e.button == 0 && stroking)
        {
            stroking = false;
            GUIUtility.hotControl = 0;

            PushUndo(brush / 4);
            Repaint();

            e.Use();
        }

        if (e.type == EventType.Repaint && hasHit)
        {
            Handles.zTest = CompareFunction.Always;
            Handles.color = paintStrength > 0 ? new Color(1, 1, 1, .9f) : new Color(1, .3f, .3f, .9f);
            Handles.DrawWireDisc(hitPoint, hitNormal, paintSize, 2);
            Handles.color = new Color(Handles.color.r, Handles.color.g, Handles.color.b, .15f * paintOpacity);
            Handles.DrawSolidDisc(hitPoint, hitNormal, paintSize);
        }
    }

    void TraceBrush(Event e, SceneView sceneView)
    {
        // GUIPointToWorldRay knows about display scaling, so no more DisplayScale slider
        Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);

        var newScreen = e.mousePosition * EditorGUIUtility.pixelsPerPoint;
        newScreen.y = sceneView.camera.pixelHeight - newScreen.y;
        screenDirection = newScreen - screenPosition;
        screenPosition = newScreen;

        // only the island's terrain, so trees / props / water don't catch the brush
        var col = island.terrain.GetComponent<TerrainCollider>();
        RaycastHit hit;

        hasHit = col != null ? col.Raycast(ray, out hit, Mathf.Infinity) : Physics.Raycast(ray, out hit);

        if (hasHit)
        {
            hitPoint = hit.point;
            hitNormal = hit.normal;
        }
    }


    /*
        ------------------------------------------------------------
        GPU
        ------------------------------------------------------------
    */

    void Dispatch(Layer layer, float reset)
    {
        var terrainData = island.terrain.terrainData;
        int kernel = layer.kernel;

        compute.SetBuffer(kernel, "_VectorBuffer", layer.buffer);
        compute.SetInt("_VectorBuffer_COUNT", Count);
        compute.SetInt("_Count", Count);
        compute.SetInt("_Width", Width);

        compute.SetVector("_PaintPosition", paintPosition);
        compute.SetVector("_PaintDirection", paintDirection);
        compute.SetVector("_PaintScreenDirection", screenDirection);
        compute.SetFloat("_PaintSize", paintSize);
        compute.SetFloat("_PaintOpacity", paintOpacity);
        compute.SetFloat("_PaintStrength", paintStrength);
        compute.SetFloat("_PaintDensity", layer.def.islandDataField.StartsWith("plant") ? plantDensity : 1);
        compute.SetFloat("_Shift", 1);
        compute.SetFloat("_FN", 1);
        compute.SetInt("_WhichBrush", BrushChannel);
        compute.SetInt("_TotalBrushes", layer.def.brushes.Length);
        compute.SetFloat("_Reset", reset);

        compute.SetTexture(kernel, "_HeightMap", terrainData.heightmapTexture);
        compute.SetTexture(kernel, "_TextureReset", Texture2D.blackTexture);
        compute.SetTexture(kernel, "_UndoTexture", Texture2D.blackTexture);
        compute.SetVector("_MapSize", terrainData.size);
        compute.SetVector("_MapOffset", island.transform.position);

        compute.GetKernelThreadGroupSizes(kernel, out uint threads, out _, out _);
        compute.Dispatch(kernel, (Count + (int)threads - 1) / (int)threads, 1, 1);

        SceneView.RepaintAll();
    }

    void DrawPreview(Camera cam)
    {
        if (layers == null || !(layers[0].def == PlantMap1 ? showPlantValues : showPreview) || island == null || cam.cameraType != CameraType.SceneView)
        {
            return;
        }

        var terrainData = island.terrain.terrainData;

        // all of the painter's maps, so Biome shows all 8 biomes at once
        foreach (var l in layers)
        {
            if (l.preview == null)
            {
                continue;
            }

            var block = l.block ??= new MaterialPropertyBlock();

            block.SetBuffer("_VertBuffer", l.buffer);
            block.SetInt("_Dimensions", Width);
            block.SetInt("_Count", Count);
            block.SetInt("_WhichBrush", l == BrushLayer ? BrushChannel : 0); // the shader starts drawing from this channel
            block.SetInt("_TotalBrushes", l.def.brushes.Length);
            block.SetInt("_Width", Width);
            block.SetTexture("_HeightMap", terrainData.heightmapTexture);
            block.SetVector("_MapSize", terrainData.size);
            block.SetVector("_MapOffset", island.transform.position);
            block.SetInt("_ShownBrushes", l.def.shownBrushes);

            Graphics.DrawProcedural(l.preview, new Bounds(island.transform.position, Vector3.one * 100000), MeshTopology.Triangles,
                Count * l.def.shownBrushes * 3, 1, cam, block, ShadowCastingMode.Off, false, LayerMask.NameToLayer("Debug"));
        }
    }

    /*
        ------------------------------------------------------------
        Flowers and grass grow as you paint them , before anything is saved
        ------------------------------------------------------------
    */

    bool growing;      // a copy is on its way back from the graphics card
    int growStroke;    // so a copy from before an undo doesn't come in after it

    static Plants.PaintedPlants PlantsHere => Object.FindObjectOfType<Plants.PaintedPlants>();

    // which of the plants' four maps this is : 0 and 1 flowers and grass , 2 and 3 the biomes. -1 : nothing grows from it
    int GrowsFrom(int which)
    {
        string f = layers[which].def.islandDataField;
        return f.StartsWith("plant") ? which : f.StartsWith("biomeMap") ? which + 2 : -1;
    }

    void GrowWhilePainting(int which)
    {
        if (growing || GrowsFrom(which) < 0 || PlantsHere == null)
        {
            return;
        }

        growing = true;
        int stroke = growStroke;

        AsyncGPUReadback.Request(layers[which].buffer, r =>
        {
            growing = false;

            if (!r.hasError && stroke == growStroke && layers != null)
            {
                Grow(which, r.GetData<float>().ToArray());
            }
        });
    }

    void Grow(int which, float[] data)
    {
        if (GrowsFrom(which) >= 0 && PlantsHere is Plants.PaintedPlants p)
        {
            p.Painted(GrowsFrom(which), data);
            SceneView.RepaintAll();
        }
    }

    void Grow()
    {
        for (int i = 0; i < layers.Length; i++)
        {
            Grow(i, ReadBack(layers[i]));
        }
    }

    static float[] ReadBack(Layer layer)
    {
        var data = new float[Count * 4];
        layer.buffer.GetData(data);
        return data;
    }


    /*
        ------------------------------------------------------------
        Undo : one shared history, each entry a snapshot of the one layer a stroke touched.
        The start of the stack holds a base snapshot of every layer, so going back to any
        position can always find each layer's state at that point.
        ------------------------------------------------------------
    */

    void PushUndo(int layer)
    {
        if (undoPos < undoStack.Count - 1)
        {
            undoStack.RemoveRange(undoPos + 1, undoStack.Count - undoPos - 1);
        }

        undoStack.Add(new UndoEntry { layer = layer, data = ReadBack(layers[layer]) });
        layers[layer].dirty = true;
        growStroke++;
        Grow(layer, undoStack[undoStack.Count - 1].data);

        // drop the oldest snapshot that isn't the only one left for its layer
        while (undoStack.Count > UndoSize + layers.Length)
        {
            int drop = -1;

            for (int i = 0; i < undoStack.Count && drop < 0; i++)
            {
                for (int j = i + 1; j < undoStack.Count; j++)
                {
                    if (undoStack[j].layer == undoStack[i].layer)
                    {
                        drop = i;
                        break;
                    }
                }
            }

            if (drop < 0)
            {
                break;
            }

            undoStack.RemoveAt(drop);
        }

        undoPos = undoStack.Count - 1;

        Undo.RecordObject(tracker, "Paint Stroke");
        tracker.pos = undoPos;
    }

    // Ctrl+Z / Ctrl+Y put tracker.pos back : step our history to match
    void OnUndoRedo()
    {
        if (layers == null || tracker.pos == undoPos)
        {
            return;
        }

        int target = Mathf.Clamp(tracker.pos, OldestUndoPos(), undoStack.Count - 1);

        while (undoPos > target)
        {
            UndoStroke();
        }

        while (undoPos < target)
        {
            RedoStroke();
        }

        Repaint();
    }

    // can't undo past the point where every layer has a snapshot
    int OldestUndoPos()
    {
        int oldest = 0;

        if (layers == null)
        {
            return oldest;
        }

        for (int layer = 0; layer < layers.Length; layer++)
        {
            for (int i = 0; i < undoStack.Count; i++)
            {
                if (undoStack[i].layer == layer)
                {
                    oldest = Mathf.Max(oldest, i);
                    break;
                }
            }
        }

        return oldest;
    }

    void RestoreLayerAt(int layer, int pos)
    {
        for (int i = pos; i >= 0; i--)
        {
            if (undoStack[i].layer == layer)
            {
                layers[layer].buffer.SetData(undoStack[i].data);
                layers[layer].dirty = true;
                growStroke++;
                Grow(layer, undoStack[i].data);
                return;
            }
        }
    }

    void UndoStroke()
    {
        if (undoPos <= OldestUndoPos())
        {
            return;
        }

        int layer = undoStack[undoPos].layer;
        undoPos--;
        RestoreLayerAt(layer, undoPos);
        SceneView.RepaintAll();
    }

    void RedoStroke()
    {
        if (undoPos >= undoStack.Count - 1)
        {
            return;
        }

        undoPos++;
        RestoreLayerAt(undoStack[undoPos].layer, undoPos);
        SceneView.RepaintAll();
    }


    /*
        ------------------------------------------------------------
        Files
        ------------------------------------------------------------
    */

    string SafeName(MapDef def) => island.gameObject.name + "_" + def.fileName;
    string DnaPath(MapDef def) => Application.dataPath + "/StreamingAssets/Terrain/" + SafeName(def) + ".dna";
    string ExrAssetPath(MapDef def) => "Assets/Terrains/Data/" + SafeName(def) + ".exr";

    void Load(int which)
    {
        if (compute == null)
        {
            compute = AssetDatabase.LoadAssetAtPath<ComputeShader>(ComputePath);
        }

        var maps = Painters[which].maps;

        if (layers == null || layers.Length != maps.Length)
        {
            ReleaseBuffers();
            layers = new Layer[maps.Length];
        }

        undoStack.Clear();

        for (int i = 0; i < maps.Length; i++)
        {
            var def = maps[i];

            layers[i] ??= new Layer();
            layers[i].def = def;
            layers[i].kernel = compute.FindKernel(def.kernel);
            layers[i].preview = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(def.previewMaterialGUID));
            layers[i].buffer ??= new ComputeBuffer(Count, 4 * sizeof(float));

            float[] data = null;
            string path = DnaPath(def);

            if (File.Exists(path))
            {
                using var stream = File.OpenRead(path);
                data = new BinaryFormatter().Deserialize(stream) as float[];

                if (data != null && data.Length != Count * 4)
                {
                    Debug.LogError("[TerrainPainter] " + path + " is the wrong size ( " + data.Length + " ), starting flat.");
                    data = null;
                }
            }

            data ??= new float[Count * 4];
            layers[i].buffer.SetData(data);
            layers[i].dirty = false;

            undoStack.Add(new UndoEntry { layer = i, data = data });
            growStroke++;
            Grow(i, data);
        }

        undoPos = undoStack.Count - 1;
        loadedPainter = which;

        // fresh history : forget Unity undo steps from before the load
        Undo.ClearUndo(tracker);
        tracker.pos = undoPos;

        SceneView.RepaintAll();
    }

    // "Set To Current" : write the .dna ( editable data ) and the .exr ( what the game reads ) for every map
    void Save()
    {
        if (layers == null)
        {
            return;
        }

        foreach (var l in layers)
        {
            SaveLayer(l);
        }
    }

    void SaveLayer(Layer layer)
    {
        var def = layer.def;
        var data = ReadBack(layer);

        string dna = DnaPath(def);
        Directory.CreateDirectory(Path.GetDirectoryName(dna));

        using (var stream = new FileStream(dna, FileMode.Create))
        {
            new BinaryFormatter().Serialize(stream, data);
        }

        var colors = new Color[Count];

        for (int i = 0; i < Count; i++)
        {
            colors[i] = new Color(data[i * 4 + 0], data[i * 4 + 1], data[i * 4 + 2], data[i * 4 + 3]);
        }

        var tex = new Texture2D(Width, Width, TextureFormat.RGBAFloat, true);
        tex.SetPixels(colors);
        tex.Apply(true);

        string exr = ExrAssetPath(def);
        File.WriteAllBytes(exr, tex.EncodeToEXR(Texture2D.EXRFlags.OutputAsFloat));
        DestroyImmediate(tex);

        AssetDatabase.ImportAsset(exr);

        // the game reads the paint on the CPU , and a new map's import settings don't allow that yet
        bool plantMap = def.islandDataField.StartsWith("plant");

        if ((plantMap || def.islandDataField.StartsWith("bird")) && AssetImporter.GetAtPath(exr) is TextureImporter importer && !importer.isReadable)
        {
            importer.isReadable = true;
            importer.sRGBTexture = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            // 256 steps of paint are plenty for these , and it's a quarter of the memory
            if (plantMap || def == BirdFoodMap)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                var format = importer.GetDefaultPlatformTextureSettings();
                format.format = TextureImporterFormat.RGBA32;
                importer.SetPlatformTextureSettings(format);
            }

            importer.SaveAndReimport();
        }

        // brand new map : hook it up to the island
        var field = typeof(IslandData).GetField(def.islandDataField);
        var map = AssetDatabase.LoadAssetAtPath<Texture2D>(exr);

        if (field != null && field.GetValue(island) as Texture2D == null && map != null)
        {
            field.SetValue(island, map);
            EditorUtility.SetDirty(island);
            EditorSceneManager.MarkSceneDirty(island.gameObject.scene);
        }

        layer.dirty = false;
        Debug.Log("[TerrainPainter] Saved " + dna + " and " + exr);
    }

    void MaybeSave()
    {
        if (!Dirty || island == null)
        {
            return;
        }

        if (EditorUtility.DisplayDialog("Terrain Painter",
                "Save your " + Painters[loadedPainter].label + " painting on " + island.name + " ?", "Save", "Discard"))
        {
            Save();
        }
        else if (PlantsHere is Plants.PaintedPlants p && GrowsFrom(0) >= 0)
        {
            p.Begin(); // back to what was saved
        }

        foreach (var l in layers)
        {
            l.dirty = false;
        }
    }

    void ReleaseBuffers()
    {
        if (layers == null)
        {
            return;
        }

        foreach (var l in layers)
        {
            l?.buffer?.Release();
        }

        layers = null;
    }

    void Release()
    {
        ReleaseBuffers();
        loadedPainter = -1;
        undoStack.Clear();
        undoPos = 0;
        stroking = false;
    }
}

// what Unity's undo records for the Terrain Painter : just where we are in its own history
public class TerrainPaintUndoTracker : ScriptableObject
{
    public int pos;
}
