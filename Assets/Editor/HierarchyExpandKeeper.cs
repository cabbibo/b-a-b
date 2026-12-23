using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// SceneController unloads + reloads the island when play starts, which gives every object a new
// instance id, so the hierarchy forgets what was open. This remembers what was expanded in edit
// mode ( by scene name + object path ) and opens the same things again whenever a scene loads
// during play. Same trick for the selection when play stops, so whatever you clicked on while
// playing is selected again in edit mode.
[InitializeOnLoad]
public static class HierarchyExpandKeeper
{
    const string key = "HierarchyExpandKeeper.expanded";

    static System.Type windowType = typeof(Editor).Assembly.GetType("UnityEditor.SceneHierarchyWindow");
    static MethodInfo getExpanded = windowType.GetMethod("GetExpandedIDs", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    static MethodInfo setExpanded = windowType.GetMethod("SetExpanded", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

    static HierarchyExpandKeeper()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.ExitingEditMode) Save();
        if (change == PlayModeStateChange.EnteredPlayMode) Restore(null);

        // the selection too, the other way : what you clicked on while playing is still selected after
        if (change == PlayModeStateChange.ExitingPlayMode) SaveSelection();
        if (change == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += RestoreSelection;
    }

    const string selectionKey = "HierarchyExpandKeeper.selection";

    static void SaveSelection()
    {
        var lines = new List<string>();
        foreach (var go in Selection.gameObjects)
        {
            if (go.scene.IsValid()) lines.Add(go.scene.name + "|" + PathOf(go.transform));
        }

        SessionState.SetString(selectionKey, string.Join("\n", lines));
    }

    static void RestoreSelection()
    {
        var saved = SessionState.GetString(selectionKey, "");
        if (saved == "") return;

        var found = new List<Object>();
        foreach (var line in saved.Split('\n'))
        {
            int bar = line.IndexOf('|');
            if (bar < 0) continue;

            var scene = SceneManager.GetSceneByName(line.Substring(0, bar));
            if (!scene.IsValid() || !scene.isLoaded) continue;

            var t = Find(scene, line.Substring(bar + 1));
            if (t != null) found.Add(t.gameObject);
        }

        // ( nothing found, e.g. a DontDestroyOnLoad object : keep whatever Unity put back )
        if (found.Count > 0) Selection.objects = found.ToArray();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!Application.isPlaying) return;
        // wait a frame so the hierarchy has the new objects in it
        EditorApplication.delayCall += () => Restore(scene.name);
    }

    // each line is "sceneName|path/to/object" ( empty path = the scene header itself )
    static void Save()
    {
        var lines = new HashSet<string>();

        foreach (var window in Resources.FindObjectsOfTypeAll(windowType))
        {
            var ids = (int[])getExpanded.Invoke(window, null);

            foreach (var id in ids)
            {
                var go = EditorUtility.InstanceIDToObject(id) as GameObject;

                if (go != null)
                {
                    lines.Add(go.scene.name + "|" + PathOf(go.transform));
                    continue;
                }

                // scene headers use the scene handle as their id
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    var s = SceneManager.GetSceneAt(i);
                    if (s.handle == id) lines.Add(s.name + "|");
                }
            }
        }

        SessionState.SetString(key, string.Join("\n", lines));
    }

    // onlyScene = null means every loaded scene
    static void Restore(string onlyScene)
    {
        var saved = SessionState.GetString(key, "");
        if (saved == "") return;

        var windows = Resources.FindObjectsOfTypeAll(windowType);

        foreach (var line in saved.Split('\n'))
        {
            int bar = line.IndexOf('|');
            if (bar < 0) continue;

            string sceneName = line.Substring(0, bar);
            string path = line.Substring(bar + 1);

            if (onlyScene != null && sceneName != onlyScene) continue;

            var scene = SceneManager.GetSceneByName(sceneName);
            if (!scene.IsValid() || !scene.isLoaded) continue;

            int id;

            if (path == "")
            {
                id = scene.handle;
            }
            else
            {
                var t = Find(scene, path);
                if (t == null) continue;
                id = t.gameObject.GetInstanceID();
            }

            foreach (var window in windows) setExpanded.Invoke(window, new object[] { id, true });
        }
    }

    static string PathOf(Transform t)
    {
        string path = t.name;

        while (t.parent != null)
        {
            t = t.parent;
            path = t.name + "/" + path;
        }

        return path;
    }

    static Transform Find(Scene scene, string path)
    {
        var parts = path.Split('/');

        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name != parts[0]) continue;

            var t = root.transform;

            for (int i = 1; i < parts.Length && t != null; i++) t = t.Find(parts[i]);

            if (t != null) return t;
        }

        return null;
    }
}
