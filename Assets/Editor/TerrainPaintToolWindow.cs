using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Formatters.Binary;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/*

    Bird Island > Terrain > Terrain Painter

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

    // biomes can go on after the first eight ( Biomes.PaintedBiomes ) , four in each map. Those maps are only an .exr , which is
    // painted on from as well : no .dna , and nothing on IslandData
    static readonly List<MapDef> moreBiomes = new();

    static Biomes.PaintedBiomes BiomesHere => Object.FindObjectOfType<Biomes.PaintedBiomes>();

    static MapDef[] MapsOf(int which)
    {
        var maps = Painters[which].maps;

        if (maps[0] != BiomeMap1 || BiomesHere is not Biomes.PaintedBiomes b)
        {
            return maps;
        }

        int more = Mathf.CeilToInt((b.brushes.Count - Biomes.PaintedBiomes.OLD) / 4f);

        while (moreBiomes.Count < more)
        {
            int n = moreBiomes.Count;
            moreBiomes.Add(new MapDef
            {
                fileName = "BiomePainter" + (n + 3), kernel = "PaintBiome",
                brushes = new[] { "Biome " + (n * 4 + 9), "Biome " + (n * 4 + 10), "Biome " + (n * 4 + 11), "Biome " + (n * 4 + 12) },
                previewMaterialGUID = (n % 2 == 0 ? BiomeMap1 : BiomeMap2).previewMaterialGUID, shownBrushes = 4, islandDataField = "biomes " + n,
            });
        }

        var all = new List<MapDef>(maps);
        all.AddRange(moreBiomes.GetRange(0, more));
        return all.ToArray();
    }

    const string ComputePath = "Assets/Resources/Shaders/Compute/PaintTerrainTool.compute";
    const int Width = 1024;
    const int Count = Width * Width;
    const int UndoSize = 10;


    // brush settings ( kept between uses )
    int painterIndex = -1;
    bool painting;
    public static bool Brushing => System.Array.Exists(Resources.FindObjectsOfTypeAll<TerrainPaintToolWindow>(), w => w.painting);
    bool showPreview = true;
    bool showPlantValues; // the plants themselves show where they are
    bool showAllValues;   // every brush of the painter , not just the one you're painting
    int brush;           // across all the painter's maps : map = brush / 4, channel = brush % 4
    float paintSize = 100;
    float paintOpacity = 1;
    float paintStrength = 1; // -1 while C is held
    float strength = 1;      // how hard each dab paints
    bool  replaces = true;   // a biome takes the place of the ones that were there
    float thingAmount = 2;   // one thing in a biome : how much of it a stroke leaves
    float plantDensity = 1;  // flowers and grass : how thick a stroke leaves them

    // wind : the ground and every wind layer up in the air are levels , and a stroke paints all the ticked ones
    bool windGround = true;
    readonly HashSet<WindLayer> windPicked = new();
    Material windArrows;
    readonly List<MaterialPropertyBlock> windBlocks = new();
    int strokeGroup;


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
    bool PaintsBiomes => layers != null && layers[0].def == BiomeMap1;

    // the biome tab only paints the biomes you've made : before you pick one there's nothing under the brush
    bool NothingPicked => PaintsBiomes && (brush / 4 >= layers.Length || BiomesHere is not Biomes.PaintedBiomes b || brush >= b.brushes.Count || b.brushes[brush].biome == null);


    [MenuItem("Bird Island/Terrain/Terrain Painter")]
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

    // a biome , or one thing out of it ( a brush of the island's PaintedBiomes )
    public static void OpenBiome(int brush) => OpenAt("Biome", brush);

    // the files were written by something else : save what's painted first , and read them again after
    public static void SaveFirst()
    {
        foreach (var w in Resources.FindObjectsOfTypeAll<TerrainPaintToolWindow>())
        {
            w.MaybeSave();
        }
    }

    public static void ReadAgain()
    {
        foreach (var w in Resources.FindObjectsOfTypeAll<TerrainPaintToolWindow>())
        {
            w.Release();
            w.Repaint();
        }
    }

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

        if (windArrows != null)
        {
            DestroyImmediate(windArrows);
        }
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
        else if (layers.Length != MapsOf(painterIndex).Length)
        {
            AddLayers();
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

        if (plants ? showPlantValues : showPreview)
        {
            showAllValues = EditorGUILayout.Toggle(PaintsBiomes
                ? new GUIContent("   Other Biomes Too", "A biome shows every thing in it , in the colors of the list. On = the other biomes as well , each in its own color.")
                : new GUIContent("   Every Brush", "Off = only the brush you're painting."), showAllValues);
        }

        if (layers[0].def == WindMap)
        {
            WindLevels();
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

        if (PaintsBiomes)
        {
            if (NothingPicked && BiomesHere is Biomes.PaintedBiomes here)
            {
                brush = Mathf.Max(0, here.brushes.FindIndex(b => b.biome != null && b.what == Biomes.PaintedBiomes.What.Whole));
            }

            int was = brush;
            brush = Mathf.Max(0, Biomes.BiomesGUI.Pick(BiomesHere, island, NothingPicked ? -1 : brush, out var cleared));

            foreach (int c in cleared)
            {
                Clear(c);
            }

            if (brush != was || cleared.Count > 0)
            {
                SceneView.RepaintAll();
                GUIUtility.ExitGUI(); // it can need a map we haven't got yet
            }
        }
        else
        {
            brush = EditorGUILayout.Popup("Brush", brush, brushNames.ToArray());
        }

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

        if (plants || PaintsBiomes)
        {
            PlantsAreOff();
        }

        if (NothingPicked)
        {
            EditorGUILayout.HelpBox("Click a biome to paint all of it , or open it and click one thing in it.", MessageType.Info);
        }

        paintSize = EditorGUILayout.Slider("Size", paintSize, 1, 1000);
        paintOpacity = EditorGUILayout.Slider(new GUIContent("Opacity", "How fast a stroke gets there."), paintOpacity, 0, 1);

        if (PaintsBiomes && !NothingPicked && !Whole(BiomesHere, brush))
        {
            thingAmount = EditorGUILayout.Slider(new GUIContent("How much of it", "What a stroke leaves there. 1 = as much as the biome has where it's full , 3 = three times as much , 0 = none. Hold C to take it away."), thingAmount, 0, 15);
        }
        else if (PaintsBiomes)
        {
            replaces = EditorGUILayout.Toggle(new GUIContent("Takes their place", "Painting a whole biome wears away the other ones there. Off = they mix."), replaces);
        }

        if (plants)
        {
            plantDensity = EditorGUILayout.Slider(new GUIContent("Density", "How thick they grow where you paint. 1 = all of the mix, .3 = about a third of it, 5 = five times as thick. Painting thinner over thick thins it out."), plantDensity, .05f, 15);
        }

        strength = EditorGUILayout.Slider(new GUIContent("Strength" + (paintStrength > 0 ? "" : "  ( C held : - )"), "How hard each dab paints. Wind : how strong the wind it paints is."), strength, .1f, 10);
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
                if (PaintsBiomes)
                {
                    FlattenBiome();
                }
                else if (PaintsGround)
                {
                    Dispatch(BrushLayer, 1);
                    PushUndo(brush / 4);
                }

                if (PaintingWind)
                {
                    foreach (var l in windPicked)
                    {
                        WindLayersWindow.OwnMap(l);
                        Undo.RegisterCompleteObjectUndo(l.map, "Flatten wind layer");
                        l.map.Clear();
                        WindLayersWindow.Save(l.map);
                    }

                    RefreshWindLayers();
                }
            }

            if (GUILayout.Button("Reset All To Flat"))
            {
                int was = brush;

                int first = 0;

                // the old eight biomes aren't in the list any more , but plants and birds can still live in them
                if (PaintsBiomes)
                {
                    bool old8 = System.Array.Exists(ReadBack(layers[0]), v => v > .01f) || System.Array.Exists(ReadBack(layers[1]), v => v > .01f);
                    int answer = !old8 ? 2 : EditorUtility.DisplayDialogComplex("Terrain Painter",
                        "There's also paint of the old eight biomes on " + island.name + ". Plants and birds can still live in it , and on some islands it colors the ground. Clear that too ?",
                        "Clear everything", "Cancel", "Only my new biomes");

                    if (answer == 1)
                    {
                        GUIUtility.ExitGUI();
                    }

                    first = answer == 0 ? 0 : 2;
                }

                for (brush = first * 4; brush < layers.Length * 4; brush++)
                {
                    Dispatch(BrushLayer, 1);
                }

                brush = was;

                for (int i = first; i < layers.Length; i++)
                {
                    PushUndo(i);
                }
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
        Wind levels : highest at the top , the ground at the bottom.
        Tick = paint it too , click the name = paint only that one
        ------------------------------------------------------------
    */

    void WindLevels()
    {
        EditorGUILayout.Space();
        GUILayout.Label("Levels  ( a stroke paints every ticked one )", EditorStyles.boldLabel);

        var all = WindLayersWindow.All(island);
        windPicked.RemoveWhere(l => l == null || !all.Contains(l));

        for (int i = all.Count - 1; i >= 0; i--)
        {
            WindLevel(all[i]);
        }

        WindLevel(null); // the ground

        using (new EditorGUI.DisabledScope(Application.isPlaying))
        {
            if (GUILayout.Button("Add Layer"))
            {
                var added = WindLayersWindow.Add(island);
                windPicked.Clear();
                windPicked.Add(added);
                windGround = false;
                SceneView.RepaintAll();
            }
        }

        // one picked : its own settings ( resolution , strength , name )
        if (windPicked.Count == 1 && !windGround)
        {
            foreach (var only in windPicked)
            {
                WindLayersWindow.Settings(only);
            }
        }

        if (GUILayout.Button("Mix settings ( Wind Layers window )"))
        {
            painting = false;
            WindLayersWindow.Open();
        }
    }

    // null = the ground
    void WindLevel(WindLayer layer)
    {
        bool picked = layer == null ? windGround : windPicked.Contains(layer);

        var old = GUI.backgroundColor;
        if (picked)
        {
            GUI.backgroundColor = new Color(.55f, .8f, 1f);
        }

        using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
        {
            GUI.backgroundColor = old;

            bool tick = EditorGUILayout.Toggle(picked, GUILayout.Width(18));

            if (tick != picked)
            {
                if (layer == null) windGround = tick;
                else if (tick) windPicked.Add(layer);
                else windPicked.Remove(layer);
                SceneView.RepaintAll();
            }

            if (GUILayout.Button(layer == null ? "Ground" : layer.name, EditorStyles.label))
            {
                windPicked.Clear();
                windGround = layer == null;
                if (layer != null) windPicked.Add(layer);
                SceneView.RepaintAll();
            }

            if (layer == null)
            {
                return;
            }

            bool on = EditorGUILayout.ToggleLeft("on", layer.gameObject.activeSelf, GUILayout.Width(36));
            if (on != layer.gameObject.activeSelf)
            {
                Undo.RecordObject(layer.gameObject, "Wind Layer on / off");
                layer.gameObject.SetActive(on);
                WindLayersWindow.Changed(layer.gameObject);
            }

            EditorGUI.BeginChangeCheck();
            float height = EditorGUILayout.DelayedFloatField(layer.Height, GUILayout.Width(60));
            if (EditorGUI.EndChangeCheck())
            {
                WindLayersWindow.MoveTo(layer, height);
            }

            GUILayout.Label("m", GUILayout.Width(16));

            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                if (GUILayout.Button("x", GUILayout.Width(20)))
                {
                    windPicked.Remove(layer);
                    Undo.DestroyObjectImmediate(layer.gameObject); // ( its paint file stays , so undo can bring it back )
                    RefreshWindLayers();
                    GUIUtility.ExitGUI();
                }
            }
        }
    }

    bool PaintingWind => layers != null && layers[0].def == WindMap;
    bool PaintsGround => !PaintingWind || windGround;

    void RefreshWindLayers()
    {
        var l = WindLayersWindow.LayersOf(island);
        if (l != null)
        {
            l.Refresh();
        }

        SceneView.RepaintAll();
    }

    // the brush on every ticked wind layer , at the same spot as on the ground
    void PaintWindLayers()
    {
        var size = island.terrain.terrainData.size;
        var at = island.transform.position;
        var drag = new Vector3(paintDirection.x, 0, paintDirection.z); // the layers are flat

        foreach (var l in windPicked)
        {
            if (l.map != null)
            {
                l.map.Paint(new Vector2(size.x, size.z), new Vector2(hitPoint.x - at.x, hitPoint.z - at.z), paintSize,
                    (WindLayerMap.Brush)BrushChannel, drag, screenDirection.y, paintOpacity * paintStrength * strength);
            }
        }

        RefreshWindLayers();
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
        // not painting : the wind layers' handles , to drag them up and down
        if (!painting && PaintingWind && showPreview && island != null && island.terrain != null)
        {
            foreach (var l in WindLayersWindow.All(island))
            {
                if (WindLayersWindow.Handle(island, l, windPicked.Contains(l)))
                {
                    windPicked.Clear();
                    windPicked.Add(l);
                    windGround = false;
                    Repaint();
                }
            }
        }

        if (!painting || !EnsureLoaded(out _) || NothingPicked)
        {
            return;
        }

        if (PaintingWind && showPreview)
        {
            foreach (var l in windPicked)
            {
                WindLayersWindow.Outline(island, l, .9f);
            }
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

            // the ground and the wind layers go back together with one Ctrl+Z
            Undo.IncrementCurrentGroup();
            strokeGroup = Undo.GetCurrentGroup();

            if (PaintingWind)
            {
                foreach (var l in windPicked)
                {
                    WindLayersWindow.OwnMap(l);
                    Undo.RegisterCompleteObjectUndo(l.map, "Paint wind layer");
                }
            }

            e.Use();
        }

        if (e.type == EventType.MouseDrag && e.button == 0 && stroking)
        {
            if (hasHit)
            {
                paintDirection = hitPoint - paintPosition;
                paintPosition = hitPoint;

                if (PaintsGround)
                {
                    if (PaintsBiomes)
                    {
                        PaintBiome();
                    }
                    else
                    {
                        Dispatch(BrushLayer, 0);
                    }

                    GrowWhilePainting(brush / 4);
                }

                if (PaintingWind && windPicked.Count > 0)
                {
                    PaintWindLayers();
                }
            }

            e.Use();
        }

        if (e.type == EventType.MouseUp && e.button == 0 && stroking)
        {
            stroking = false;
            GUIUtility.hotControl = 0;

            if (PaintsGround)
            {
                PushUndo(brush / 4);

                foreach (int l in worn)
                {
                    PushUndo(l, true);
                }

                worn.Clear();
            }

            if (PaintingWind)
            {
                foreach (var l in windPicked)
                {
                    WindLayersWindow.Save(l.map);
                }
            }

            Undo.CollapseUndoOperations(strokeGroup);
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

        // only wind layers ticked : on the lowest of them , from over it or under it
        if (!PaintsGround && windPicked.Count > 0)
        {
            float lowest = float.MaxValue;
            foreach (var l in windPicked)
            {
                lowest = Mathf.Min(lowest, l.Height);
            }

            var at = island.transform.position;
            var size = island.terrain.terrainData.size;
            hasHit = new Plane(Vector3.up, new Vector3(0, lowest, 0)).Raycast(ray, out float far);
            hitPoint = ray.GetPoint(far);
            hitNormal = Vector3.up;
            hasHit &= hitPoint.x >= at.x && hitPoint.z >= at.z && hitPoint.x <= at.x + size.x && hitPoint.z <= at.z + size.z;
            return;
        }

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

    void Dispatch(Layer layer, float reset, int thing = 0)
    {
        var terrainData = island.terrain.terrainData;
        int kernel = thing > 0 ? compute.FindKernel("PaintBiomeThing") : layer.kernel;

        if (thing > 0)
        {
            // one thing in a biome : it has to know how much the biome itself has there
            var b = BiomesHere;
            int whole = Mathf.Max(0, b.Find(b.brushes[brush].biome));
            var from = layers[Mathf.Min(whole / 4, layers.Length - 1)];
            compute.SetInt("_Mode", thing);
            compute.SetInt("_WholeBrush", whole % 4);
            compute.SetInt("_WholeHere", from == layer ? 1 : 0);
            compute.SetBuffer(kernel, "_WholeBuffer", (from == layer ? System.Array.Find(layers, l => l != layer) : from).buffer);
        }

        compute.SetBuffer(kernel, "_VectorBuffer", layer.buffer);
        compute.SetInt("_VectorBuffer_COUNT", Count);
        compute.SetInt("_Count", Count);
        compute.SetInt("_Width", Width);

        compute.SetVector("_PaintPosition", paintPosition);
        compute.SetVector("_PaintDirection", paintDirection);
        compute.SetVector("_PaintScreenDirection", screenDirection);
        compute.SetFloat("_PaintSize", paintSize);
        compute.SetFloat("_PaintOpacity", paintOpacity);
        compute.SetFloat("_PaintStrength", paintStrength * strength);
        compute.SetFloat("_PaintDensity", thing > 0 ? thingAmount : layer.def.islandDataField.StartsWith("plant") ? plantDensity : 1);
        compute.SetFloat("_Shift", 1);
        compute.SetFloat("_FN", 1);
        compute.SetInt("_WhichBrush", BrushChannel);
        compute.SetInt("_TotalBrushes", layer.def.brushes.Length);
        compute.SetFloat("_Reset", reset);

        compute.SetTexture(kernel, "_HeightMap", terrainData.heightmapTexture);
        compute.SetTexture(kernel, "_TextureReset", Texture2D.blackTexture);
        compute.SetTexture(kernel, "_UndoTexture", Texture2D.blackTexture);
        compute.SetVector("_MapSize", terrainData.size);
        // the brush is round in height too , so it has to know how high the terrain really is
        compute.SetVector("_MapOffset", new Vector3(island.transform.position.x, island.terrain.transform.position.y, island.transform.position.z));

        compute.GetKernelThreadGroupSizes(kernel, out uint threads, out _, out _);
        compute.Dispatch(kernel, (Count + (int)threads - 1) / (int)threads, 1, 1);

        SceneView.RepaintAll();
    }

    // maps besides the brush's own that this stroke has changed
    readonly HashSet<int> worn = new();

    // All of a biome : every thing in it comes along , and the other biomes make room. Or just one thing out of it , and then
    // nothing else changes. Every thing has one value , the biome's paint + its own ( see PaintedBiomes )
    void PaintBiome()
    {
        var b = BiomesHere;
        int was = brush;
        float how = paintStrength;

        void One(int which, float strong, int thing)
        {
            if (which / 4 >= layers.Length)
            {
                return;
            }

            brush = which;
            paintStrength = strong;
            Dispatch(BrushLayer, 0, thing);

            if (which / 4 != was / 4)
            {
                worn.Add(which / 4);
            }
        }

        if (!Whole(b, was))
        {
            One(was, how, 3);
        }
        else
        {
            for (int i = 0; i < b.brushes.Count; i++)
            {
                var q = b.brushes[i];

                if (q.biome == null)
                {
                    continue;
                }

                bool whole = q.what == Biomes.PaintedBiomes.What.Whole;

                if (q.biome == b.brushes[was].biome)
                {
                    One(i, how, whole ? 0 : how > 0 ? 2 : 1);
                }
                else if (replaces && how > 0)
                {
                    One(i, -1, whole ? 0 : 1);
                }
            }
        }

        brush = was;
        paintStrength = how;
    }

    // a biome : gone , with every thing in it. One thing : back to what the biome has
    void FlattenBiome()
    {
        if (NothingPicked)
        {
            return;
        }

        var b = BiomesHere;
        int was = brush;
        var changed = new HashSet<int>();

        for (int i = 0; i < b.brushes.Count; i++)
        {
            if (i / 4 < layers.Length && (i == was || Whole(b, was) && b.brushes[i].biome == b.brushes[was].biome))
            {
                brush = i;
                Dispatch(BrushLayer, 1);
                changed.Add(i / 4);
            }
        }

        brush = was;

        foreach (int l in changed)
        {
            PushUndo(l);
        }
    }

    Material biomeValues;
    readonly List<MaterialPropertyBlock> biomeBlocks = new();

    // how much there is of every thing in the biome you're painting , next to each other. With one thing picked : only that one
    void BiomeValues(Camera cam)
    {
        if (NothingPicked)
        {
            return;
        }

        if (biomeValues == null)
        {
            var shader = Shader.Find("Debug/BiomeValues");

            if (shader == null)
            {
                return;
            }

            biomeValues = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }

        var b = BiomesHere;
        var now = b.brushes[brush];
        var data = island.terrain.terrainData;
        var p = island.transform.position;
        int drawn = 0;

        void Draw(int whole, int own, Color color, int nth, int many)
        {
            if (whole < 0 || whole / 4 >= layers.Length)
            {
                return;
            }

            if (own / 4 >= layers.Length)
            {
                own = -1;
            }

            const int step = 2;

            if (drawn == biomeBlocks.Count)
            {
                biomeBlocks.Add(new MaterialPropertyBlock());
            }

            var block = biomeBlocks[drawn++];
            block.SetBuffer("_Whole", layers[whole / 4].buffer);
            block.SetBuffer("_Own", layers[own < 0 ? whole / 4 : own / 4].buffer);
            block.SetInt("_WholeChannel", whole % 4);
            block.SetInt("_OwnChannel", own < 0 ? -1 : own % 4);
            block.SetInt("_Width", Width);
            block.SetInt("_Step", step);
            block.SetInt("_Nth", nth);
            block.SetInt("_Many", many);
            block.SetColor("_Color", color);
            block.SetFloat("_High", 11);
            block.SetTexture("_HeightMap", data.heightmapTexture);
            block.SetVector("_MapSize", data.size);
            block.SetVector("_MapOffset", new Vector3(p.x, island.terrain.transform.position.y, p.z));
            Graphics.DrawProcedural(biomeValues, new Bounds(p, Vector3.one * 100000), MeshTopology.Triangles, Count / (step * step) * 3, 1, cam, block, ShadowCastingMode.Off, false, LayerMask.NameToLayer("Debug"));
        }

        var things = Biomes.BiomesGUI.Things(now.biome);

        if (now.what != Biomes.PaintedBiomes.What.Whole)
        {
            things.RemoveAll(t => !now.Is(now.biome, t.what, t.thing, t.type));
        }

        for (int i = 0; i < things.Count; i++)
        {
            Draw(b.Find(now.biome), b.Find(now.biome, things[i].what, things[i].thing, things[i].type), things[i].color, i, things.Count);
        }

        if (things.Count == 0)
        {
            Draw(b.Find(now.biome), -1, now.biome.color, 0, 1);
        }

        for (int i = 0; showAllValues && i < b.brushes.Count; i++)
        {
            if (Whole(b, i) && b.brushes[i].biome != now.biome)
            {
                Draw(i, -1, b.brushes[i].biome.color, 0, 1);
            }
        }
    }

    // ( one of the old eight without a preset is left alone : the ground's colors come from those )
    static bool Whole(Biomes.PaintedBiomes b, int i) => i < b.brushes.Count && b.brushes[i].biome != null && b.brushes[i].what == Biomes.PaintedBiomes.What.Whole;

    // all of one brush's paint gone
    void Clear(int which)
    {
        if (which / 4 >= layers.Length)
        {
            return;
        }

        int was = brush;
        brush = which;
        Dispatch(BrushLayer, 1);
        PushUndo(which / 4);
        brush = was;
    }

    // there's a biome more than there were maps for : the ones that are open stay as they are , painted or not
    void AddLayers()
    {
        var maps = MapsOf(painterIndex);

        if (maps.Length < layers.Length)
        {
            return; // one was taken back : what's painted stays , it's just not used
        }

        int had = layers.Length;
        System.Array.Resize(ref layers, maps.Length);

        for (int i = had; i < maps.Length; i++)
        {
            layers[i] = NewLayer(maps[i]);
            layers[i].buffer.SetData(Saved(maps[i]));
        }

        // the history begins again from here , now with these in it
        undoStack.Clear();

        for (int i = 0; i < layers.Length; i++)
        {
            undoStack.Add(new UndoEntry { layer = i, data = ReadBack(layers[i]) });
        }

        undoPos = undoStack.Count - 1;
        Undo.ClearUndo(tracker);
        tracker.pos = undoPos;
    }

    void DrawPreview(Camera cam)
    {
        if (layers == null || !(layers[0].def == PlantMap1 ? showPlantValues : showPreview) || island == null || cam.cameraType != CameraType.SceneView)
        {
            return;
        }

        var terrainData = island.terrain.terrainData;

        // wind layers : the ticked ones , the rest faint with Every Brush
        var windLayers = PaintingWind ? WindLayersWindow.LayersOf(island) : null;

        if (windLayers != null && windLayers.isActiveAndEnabled)
        {
            windLayers.Refresh();

            if (windLayers.Count > 0)
            {
                if (windArrows == null)
                {
                    windArrows = WindLayersWindow.ArrowMaterial();
                }
                WindLayersWindow.DrawLayers(cam, island, l => windPicked.Contains(l) ? 1 : showAllValues ? .3f : 0, windArrows, windBlocks);
            }
        }

        if (PaintsBiomes)
        {
            BiomeValues(cam);
            return;
        }

        if (!PaintsGround && !showAllValues)
        {
            return; // the ground isn't ticked
        }

        // just the brush you're painting , or all of the painter's maps ( Every Brush ) so Biome shows all 8 biomes at once
        foreach (var l in layers)
        {
            if (l.preview == null || (!showAllValues && l != BrushLayer))
            {
                continue;
            }

            int shown = showAllValues ? l.def.shownBrushes : 1;

            var block = l.block ??= new MaterialPropertyBlock();

            block.SetBuffer("_VertBuffer", l.buffer);
            block.SetInt("_Dimensions", Width);
            block.SetInt("_Count", Count);
            block.SetInt("_WhichBrush", l == BrushLayer ? BrushChannel : 0); // the shader starts drawing from this channel
            block.SetInt("_TotalBrushes", l.def.brushes.Length);
            block.SetInt("_Width", Width);
            block.SetTexture("_HeightMap", terrainData.heightmapTexture);
            block.SetVector("_MapSize", terrainData.size);
            // the height comes from the terrain , so it sits on the terrain wherever that is
            var p = island.transform.position;
            block.SetVector("_MapOffset", new Vector3(p.x, island.terrain.transform.position.y, p.z));
            block.SetInt("_ShownBrushes", shown);

            Graphics.DrawProcedural(l.preview, new Bounds(island.transform.position, Vector3.one * 100000), MeshTopology.Triangles,
                Count * shown * 3,1, cam, block, ShadowCastingMode.Off, false, LayerMask.NameToLayer("Debug"));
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
        return f.StartsWith("plant") ? which : f.StartsWith("biome") ? which + 2 : -1;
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

    // somebody switched the plants off in this scene : then you can paint all day and see nothing grow
    void PlantsAreOff()
    {
        var p = System.Array.Find(Object.FindObjectsOfType<Plants.PaintedPlants>(true), q => q.gameObject.scene == island.gameObject.scene);

        if (p == null || p.isActiveAndEnabled)
        {
            return;
        }

        EditorGUILayout.HelpBox("The plants are switched off in this scene ( " + p.name + " ) , so nothing you paint grows.", MessageType.Warning);

        if (GUILayout.Button("Switch them on"))
        {
            Undo.RecordObjects(new Object[] { p, p.gameObject }, "Plants on");
            p.gameObject.SetActive(true);
            p.enabled = true;
            EditorSceneManager.MarkSceneDirty(p.gameObject.scene);
            Grow(); // with what you've painted and not saved yet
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

    void PushUndo(int layer, bool onlyIfChanged = false)
    {
        if (onlyIfChanged)
        {
            int last = undoStack.FindLastIndex(undoPos, u => u.layer == layer);

            if (last >= 0 && System.MemoryExtensions.SequenceEqual(new System.ReadOnlySpan<float>(undoStack[last].data), new System.ReadOnlySpan<float>(ReadBack(layers[layer]))))
            {
                return;
            }
        }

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
        if (PaintingWind && island != null)
        {
            RefreshWindLayers();
        }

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

        var maps = MapsOf(which);

        if (layers == null || layers.Length != maps.Length)
        {
            ReleaseBuffers();
            layers = new Layer[maps.Length];
        }

        undoStack.Clear();
        loadedPainter = -1; // until all of it is there , so if something goes wrong it's tried again

        for (int i = 0; i < maps.Length; i++)
        {
            layers[i] ??= NewLayer(maps[i]);
            layers[i].def = maps[i];
        }

        for (int i = 0; i < maps.Length; i++)
        {
            var def = maps[i];

            float[] data = Saved(def);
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

    Layer NewLayer(MapDef def) => new()
    {
        def = def,
        kernel = compute.FindKernel(def.kernel),
        preview = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(def.previewMaterialGUID)),
        buffer = new ComputeBuffer(Count, 4 * sizeof(float)),
    };

    // what's in its file , or flat
    float[] Saved(MapDef def)
    {
            float[] data = null;
            string path = DnaPath(def);

            if (OnlyMap(def, out int nth))
            {
                var map = nth < BiomesHere.maps.Count ? BiomesHere.maps[nth] : null;

                if (map != null && map.isReadable && map.width == Width && map.height == Width)
                {
                    var c = map.GetPixels();
                    data = new float[Count * 4];

                    for (int k = 0; k < Count; k++)
                    {
                        data[k * 4] = c[k].r;
                        data[k * 4 + 1] = c[k].g;
                        data[k * 4 + 2] = c[k].b;
                        data[k * 4 + 3] = c[k].a;
                    }
                }
            }
            else if (File.Exists(path))
            {
                using var stream = File.OpenRead(path);
                data = new BinaryFormatter().Deserialize(stream) as float[];

                if (data != null && data.Length != Count * 4)
                {
                    Debug.LogError("[TerrainPainter] " + path + " is the wrong size ( " + data.Length + " ), starting flat.");
                    data = null;
                }
            }

            return data ?? new float[Count * 4];
    }

    // one of the biome maps after the first two
    static bool OnlyMap(MapDef def, out int nth)
    {
        nth = moreBiomes.IndexOf(def);
        return nth >= 0;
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
            if (l.dirty || !PaintsBiomes)
            {
                SaveLayer(l);
            }
        }

        if (layers[0].def == BiomeMap1 && BiomesHere is Biomes.PaintedBiomes b)
        {
            Biomes.BiomesGUI.Saved(b);
        }

        // whoever lives in the paint looks at it again
        if (layers[0].def != WindMap)
        {
            if (Object.FindObjectOfType<LivingBirds.PaintedBirds>() is LivingBirds.PaintedBirds p)
            {
                p.Changed();
            }

            CrystalBirds.CrystalBirdGarden.Again();
        }
    }

    void SaveLayer(Layer layer)
    {
        var def = layer.def;
        var data = ReadBack(layer);

        string dna = DnaPath(def);
        Directory.CreateDirectory(Path.GetDirectoryName(dna));

        if (OnlyMap(def, out int nth))
        {
            Biomes.BiomesGUI.Write(BiomesHere, nth, ExrAssetPath(def), data);
            layer.dirty = false;
            return;
        }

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

        // plant paint can go over 1 ( thicker ) , so those keep half floats
        if ((plantMap || def.islandDataField.StartsWith("bird") || def.islandDataField.StartsWith("biome")) && AssetImporter.GetAtPath(exr) is TextureImporter importer &&
            (!importer.isReadable || plantMap && importer.GetDefaultPlatformTextureSettings().format != TextureImporterFormat.RGBAHalf))
        {
            importer.isReadable = true;
            importer.sRGBTexture = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            // 256 steps of paint are plenty for bird food , and it's a quarter of the memory
            if (plantMap || def == BirdFoodMap)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                var format = importer.GetDefaultPlatformTextureSettings();
                format.format = plantMap ? TextureImporterFormat.RGBAHalf : TextureImporterFormat.RGBA32;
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
