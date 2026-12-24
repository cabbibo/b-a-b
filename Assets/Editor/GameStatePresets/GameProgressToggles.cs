using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using WrenUtils;

/*

    The top of Window > Game State Presets : the save as toggles ( GameProgress has the rows and what each does ).

    Edit mode : click one to change the save. Playing : they show the game as it goes , and clicking one changes
    the save and the running game at once ( like F11's GameStateMenu ) . Reload Into + the window's Reload Game
    With New State button : that scene hard loaded in the running game with the save as it is now.

    Clear All = a brand new save. Fill All = everything done. Current Scene = the save's scene ( changing it changes
    the save ). Play = the game from there, as saved.

*/
public static class GameProgressToggles
{
    const string DetailsKey = "GameProgressToggles.Details."; // + island : its details open

    static double lastFlush;


    /*
        Drawing
    */

    public static void Draw()
    {
        bool playing = EditorApplication.isPlaying;

        // playing : the game's state into PlayerPrefs ( what it does when it stops ), now and then, so these follow it
        if (playing && God.instance != null && God.state != null && EditorApplication.timeSinceStartup - lastFlush > .5)
        {
            lastFlush = EditorApplication.timeSinceStartup;
            God.state.UpdateState();
        }

        EditorGUILayout.LabelField(playing ? "Progress ( playing : as the game goes , click to change it )" : "Progress ( click to change the save )", EditorStyles.boldLabel);

        var on = new Color(.55f, 1f, .6f);
        var oldBg = GUI.backgroundColor;

        {
            var all = GameProgress.Rows();

            for (int r = 0; r < all.Count; r++)
            {
                var row = all[r];
                EditorGUILayout.BeginHorizontal();

                // an island's name : click for its details ( underneath ) , playing too
                bool detailsOpen = row.island >= 0 && EditorPrefs.GetBool(DetailsKey + row.island, false);

                if (row.island >= 0)
                {
                    bool wasEnabled = GUI.enabled;
                    GUI.enabled = true;

                    if (GUILayout.Button((detailsOpen ? "▼ " : "▶ ") + row.label, EditorStyles.label, GUILayout.Width(100)))
                    {
                        detailsOpen = !detailsOpen;
                        EditorPrefs.SetBool(DetailsKey + row.island, detailsOpen);
                    }

                    GUI.enabled = wasEnabled;
                }
                else
                {
                    GUILayout.Label(row.label, GUILayout.Width(100));
                }

                for (int s = 0; s < row.steps.Count; s++)
                {
                    bool was = row.steps[s].get();
                    GUI.backgroundColor = was ? on : oldBg;
                    bool now = GUILayout.Toggle(was, row.steps[s].label, "Button", GUILayout.Height(20));
                    GUI.backgroundColor = oldBg;

                    if (now != was)
                    {
                        if (now) GameProgress.TurnOn(r, s);
                        else GameProgress.TurnOff(r, s);
                        PlayerPrefs.Save();
                        ToGame();
                    }
                }

                // an island's crystals : Crystals Filled once it's what it needs . Any at all = its tutorial's done
                // ( and what that needs ) , so turning that off takes them back to 0
                if (row.island >= 0)
                {
                    int had = GameProgress.IslandCrystals(row.island);
                    int count = Mathf.Max(0, EditorGUILayout.DelayedIntField(had, GUILayout.Width(50)));
                    GUILayout.Label("/ " + GameProgress.IslandNeeded(row.island), GUILayout.Width(45));

                    if (count != had)
                    {
                        if (count > 0) GameProgress.TurnOn(r, 0);
                        IslandStateDetails.SetCrystals(row.island, count);
                        ToGame();
                    }
                }

                EditorGUILayout.EndHorizontal();

                if (detailsOpen)
                {
                    bool wasEnabled = GUI.enabled;
                    GUI.enabled = true; // ( it disables itself while playing )
                    IslandStateDetails.Draw(row.island);
                    GUI.enabled = wasEnabled;
                }
            }

            GUILayout.Space(4);
            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button(new GUIContent("Clear All", "A brand new save ( the bird's colours kept )")) &&
                 EditorUtility.DisplayDialog("Clear All?", "Wipe the save back to a brand new game?", "Clear", "Cancel"))
            {
                GameProgress.ClearAll();
                GameStatePresetLoader.ClearLastLoaded();
                ToGame();
            }

            if (GUILayout.Button(new GUIContent("Fill All", "Everything done, every island complete, the game finished")))
            {
                GameProgress.FillAll();
                PlayerPrefs.Save();
                GameStatePresetLoader.ClearLastLoaded();
                ToGame();
            }

            EditorGUILayout.EndHorizontal();

            if (playing)
            {
                // playing : the game keeps writing its own scene + position , so these are for the reload
                var into = (GameStatePreset.GameScene)GameStatePresetLoader.ReloadScene;
                var pickedInto = (GameStatePreset.GameScene)EditorGUILayout.EnumPopup(new GUIContent("Reload Into",
                    "Where Reload Game With New State ( the bottom of the window ) starts : where the bird is now if it's this scene , " +
                    "else the scene's start ( an island through its portal )"), into);
                if (pickedInto != into) GameStatePresetLoader.ReloadScene = (int)pickedInto;
                return;
            }

            EditorGUILayout.BeginHorizontal();

            // the save's own scene ( FullState's currentSceneID ) : changing it changes the save
            var current = (GameStatePreset.GameScene)PlayerPrefs.GetInt("_CurrentScene", 1);
            var picked = (GameStatePreset.GameScene)EditorGUILayout.EnumPopup("Current Scene", current);

            if (picked != current)
            {
                GameProgress.SetStartScene(picked);
                PlayerPrefs.Save();
                GameStatePresetLoader.ClearLastLoaded();
            }

            if (GUILayout.Button(new GUIContent("Play", "Start the game in the current scene with the save as above"), GUILayout.Width(60)))
            {
                GameStatePresetLoader.PlaySave();
            }

            EditorGUILayout.EndHorizontal();

            DrawPosition(picked);
        }
    }


    // playing : what was just changed in the save , into the running game ( F11's GameStateMenu does the same )
    static void ToGame()
    {
        if (!EditorApplication.isPlaying || God.instance == null || God.state == null) return;

        God.state.LoadState();
        if (God.wren != null && God.wren.shards != null) God.wren.shards.LoadCount();
        PlayerPrefs.Save();
        GameStatePresetLoader.ClearLastLoaded();
    }


    /*
        Current Position : the save's ( FullState's lastPosition ) , where the bird starts when the game's started
        ( not through a portal ) . Type it , or Set : the scene's start / one of its portals ( it has to be open ) ,
        or where the Scene view camera is . Setting it drops any one-off arrival ( a preset's , or picking a scene )
    */

    const string PositionKey = "_LastPosition";

    static void DrawPosition(GameStatePreset.GameScene scene)
    {
        EditorGUILayout.BeginHorizontal();

        var position = PlayerPrefsX.GetVector3(PositionKey, Vector3.zero);
        var typed = EditorGUILayout.Vector3Field("Current Position", position);
        if (typed != position) SetPosition(typed);

        if (GUILayout.Button(new GUIContent("Set ▾", "The scene's start , one of its portals , or the Scene view camera"), GUILayout.Width(60)))
        {
            PositionMenu(scene).ShowAsContext();
        }

        EditorGUILayout.EndHorizontal();

        // a one-off arrival still waiting : that's where it'll start , not the position
        if (PlayerPrefs.HasKey(GameStatePreset.SpawnModeKey))
        {
            var mode = (GameStatePreset.SpawnMode)PlayerPrefs.GetInt(GameStatePreset.SpawnModeKey);
            string at = mode == GameStatePreset.SpawnMode.AtPortal ? "portal " + PlayerPrefs.GetInt(GameStatePreset.SpawnPortalKey, 0)
                      : mode == GameStatePreset.SpawnMode.AtObjectNamed ? "'" + PlayerPrefs.GetString(GameStatePreset.SpawnObjectKey, "") + "'"
                      : "the scene start";
            EditorGUILayout.LabelField("( starts at " + at + " the first time , not this : Set to keep the position )", EditorStyles.miniLabel);
        }
    }

    static GenericMenu PositionMenu(GameStatePreset.GameScene gameScene)
    {
        var menu = new GenericMenu();

        string full = gameScene.ToString();
        string sceneName = full.Substring(full.LastIndexOf('_') + 1); // Temple_CanyonIsland -> CanyonIsland
        var scene = SceneManager.GetSceneByName(sceneName);

        WrenUtils.Scene root = null;
        if (scene.IsValid() && scene.isLoaded)
        {
            foreach (var go in scene.GetRootGameObjects())
            {
                root = go.GetComponentInChildren<WrenUtils.Scene>(true);
                if (root != null) break;
            }
        }

        if (root != null)
        {
            if (root.baseStartPosition != null)
            {
                var p = root.baseStartPosition.position;
                menu.AddItem(new GUIContent("Scene Start"), false, () => SetPosition(p));
            }

            for (int i = 0; root.portals != null && i < root.portals.Length; i++)
            {
                var portal = root.portals[i];
                if (portal == null || portal.startPoint == null) continue;
                var p = portal.startPoint.position;
                menu.AddItem(new GUIContent("Portal " + i + " : " + portal.name), false, () => SetPosition(p));
            }
        }
        else
        {
            string path = AssetDatabase.FindAssets("t:Scene " + sceneName).Select(AssetDatabase.GUIDToAssetPath)
                                       .FirstOrDefault(s => System.IO.Path.GetFileNameWithoutExtension(s) == sceneName);
            if (path != null)
            {
                menu.AddItem(new GUIContent("Open " + sceneName + " ( for its start + portals )"), false,
                             () => EditorSceneManager.OpenScene(path, OpenSceneMode.Additive));
            }
            else
            {
                menu.AddDisabledItem(new GUIContent("No scene " + sceneName));
            }
        }

        menu.AddSeparator("");

        var view = SceneView.lastActiveSceneView;
        if (view != null && view.camera != null)
        {
            var p = view.camera.transform.position;
            menu.AddItem(new GUIContent("Scene Camera Position"), false, () => SetPosition(p));
        }
        else
        {
            menu.AddDisabledItem(new GUIContent("Scene Camera Position ( no Scene view open )"));
        }

        return menu;
    }

    static void SetPosition(Vector3 position)
    {
        PlayerPrefsX.SetVector3(PositionKey, position);

        // this position from now on , not a one-off arrival
        PlayerPrefs.DeleteKey(GameStatePreset.SpawnModeKey);
        PlayerPrefs.DeleteKey(GameStatePreset.SpawnObjectKey);
        PlayerPrefs.DeleteKey(GameStatePreset.SpawnPortalKey);

        PlayerPrefs.Save();
        GameStatePresetLoader.ClearLastLoaded();
    }
}
