using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine;
using BuildType = SteamDemoBuild.BuildType;

/*

    Bird Island > Build > Build Helper

    Pick Debug / Demo / Release, build it, upload it to Steam.

        Debug   -> Steam branch "debug"   (password "debug")
        Demo    -> Steam default branch   (what everyone gets)
        Release -> Steam branch "release" (password "release")
        Demo Development -> the demo as a development build , to look into problems. Not uploaded
        Release Development -> the release as a development build , the same. Not uploaded

    Building is SteamDemoBuild, uploading is Steam/upload.bat in its own window
    (steamcmd asks for your password / Steam Guard code there).

    Steam won't let an upload set the default branch live, so after a Demo upload
    go to Steamworks > SteamPipe > Builds and set it live there by hand.

*/
public class BuildHelperWindow : EditorWindow
{
    const string TypeKey = "BeABird.BuildHelper.Type";
    const string LoginKey = "BeABird.BuildHelper.SteamLogin";
    const string StripKey = "BeABird.BuildHelper.Strip";

    const string BuildsPage = "https://partner.steamgames.com/apps/builds/5768620";

    enum Target { Release, Demo, Debug }

    static Target TargetOf(BuildType t)
    {
        if (t == BuildType.Release || t == BuildType.ReleaseDevelopment) return Target.Release;
        if (t == BuildType.Demo || t == BuildType.DemoDevelopment) return Target.Demo;
        return Target.Debug;
    }

    static BuildType TypeOf(Target target, bool development)
    {
        if (target == Target.Release) return development ? BuildType.ReleaseDevelopment : BuildType.Release;
        if (target == Target.Demo) return development ? BuildType.DemoDevelopment : BuildType.Demo;
        return BuildType.Debug;
    }

    BuildType type;
    string steamLogin;
    bool strip;


    [MenuItem("Bird Island/Build/Build Helper")]
    public static void Open()
    {
        GetWindow<BuildHelperWindow>("Build Helper").Show();
    }


    void OnEnable()
    {
        type = (BuildType)EditorPrefs.GetInt(TypeKey, (int)BuildType.Demo);
        steamLogin = EditorPrefs.GetString(LoginKey, "");
        strip = EditorPrefs.GetBool(StripKey, true);
    }


    void OnGUI()
    {
        EditorGUILayout.Space();

        EditorGUI.BeginChangeCheck();
        // a dropdown for which build , and a toggle for development ( Debug is always one )
        Target target = TargetOf(type);
        target = (Target)EditorGUILayout.EnumPopup("Build", target);
        using (new EditorGUI.DisabledScope(target == Target.Debug))
        {
            bool development = target == Target.Debug || type == BuildType.DemoDevelopment || type == BuildType.ReleaseDevelopment;
            development = EditorGUILayout.Toggle(new GUIContent("Development", "A development build (profiler, logs on screen) of it. Local only, never uploaded. Debug always is one."), development);
            type = TypeOf(target, development);
        }
        steamLogin = EditorGUILayout.TextField(new GUIContent("Steamworks Login", "Leave empty to be asked every time"), steamLogin);
        strip = EditorGUILayout.Toggle(new GUIContent("Strip For Build", "Leave out Resources / StreamingAssets the build scenes don't use (BuildStrip). Try Bird Island > Build > Strip For Build (Dry Run) to see what goes."), strip);

        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetInt(TypeKey, (int)type);
            EditorPrefs.SetString(LoginKey, steamLogin);
            EditorPrefs.SetBool(StripKey, strip);
        }

        EditorGUILayout.HelpBox(Describe(type), MessageType.None);

        // What's sitting in the build folder right now
        string exe = SteamDemoBuild.ExePath(type);
        bool built = File.Exists(exe);
        EditorGUILayout.LabelField("Last build", built ? File.GetLastWriteTime(exe).ToString("ddd d MMM, HH:mm") : "none yet");

        EditorGUILayout.Space();

        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Build", GUILayout.Height(30)))
            {
                Build();
            }

            bool canUpload = SteamDemoBuild.CanUpload(type);

            using (new EditorGUI.DisabledScope(!built || !canUpload))
            {
                if (GUILayout.Button("Upload", GUILayout.Height(30)))
                {
                    Upload();
                }
            }

            using (new EditorGUI.DisabledScope(!canUpload))
            {
                if (GUILayout.Button("Build + Upload", GUILayout.Height(30)))
                {
                    if (Build())
                    {
                        Upload();
                    }
                }
            }
        }

        using (new EditorGUILayout.HorizontalScope())
        {
            using (new EditorGUI.DisabledScope(!built))
            {
                if (GUILayout.Button("Show Build Folder"))
                {
                    EditorUtility.RevealInFinder(exe);
                }
            }

            if (GUILayout.Button("Steamworks Builds Page"))
            {
                Application.OpenURL(BuildsPage);
            }
        }
    }


    static string Describe(BuildType t)
    {
        switch (t)
        {
            case BuildType.Debug:
                return "Development build (profiler, logs on screen).\n" +
                       "Goes live on the Steam branch \"debug\" (password: debug).";
            case BuildType.DemoDevelopment:
                return "The demo exactly (same BUILD_DEMO code), as a development build : errors and logs on screen, " +
                       "profiler + Frame Debugger can connect, script debugging.\n" +
                       "Local only, never uploaded. Builds to Builds/SteamDemoDevelopment.";
            case BuildType.ReleaseDevelopment:
                return "The release exactly (same BUILD_RELEASE code, F12 / F11 / F9 menus), as a development build : " +
                       "Unity's console on screen with errors and logs, profiler + Frame Debugger can connect, script debugging.\n" +
                       "Local only, never uploaded. Builds to Builds/SteamReleaseDevelopment.";
            case BuildType.Release:
                return "Full build, with F12 capture menu, F11 game state menu and F9 post menu.\n" +
                       "Goes live on the Steam branch \"release\" (password: release).";
            default:
                return "The demo everyone gets, Steam's default branch. Only BaseScene, TutorialIsland and TheEther go in.\n" +
                       "Steam won't let uploads set the default branch live : after uploading, set it live on the Steamworks builds page.";
        }
    }


    bool Build()
    {
        bool ok = SteamDemoBuild.Build(type, strip);

        if (!ok)
        {
            EditorUtility.DisplayDialog("Build Helper", type + " build failed, see the Console.", "OK");
        }

        return ok;
    }


    // upload.bat in its own console window, so steamcmd can ask for the password / Steam Guard code
    void Upload()
    {
        string bat = Path.GetFullPath("Steam/upload.bat");

        Process.Start(new ProcessStartInfo(bat, type.ToString().ToLower() + " " + steamLogin)
        {
            UseShellExecute = true,
            WorkingDirectory = Path.GetDirectoryName(bat)
        });
    }
}
