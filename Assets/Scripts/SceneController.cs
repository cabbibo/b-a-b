using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Events;
using Crest;
using WrenUtils;


/*

    Chooses start scene to load from state!

*/
public class SceneController : MonoBehaviour
{
    public string[] scenes;
    public Cubemap[] cubemaps;

    //public int God.state.currentSceneID = -1;
    public int oldScene = 0;
    public int newScene = 0;
    // int loadedScene = -1;

    public bool loadedFromPortal;
    public bool sceneLoaded = false;

    public bool autoLoad = true;

    public MenuController menuController;


    // STEP ONE UNLOAD EVERYTHING
    public void OnEnable()
    {
        // the Menu switched off in edit mode ( to see past it ) : always back on to play
        if (Application.isPlaying && menuController != null && !menuController.gameObject.activeSelf)
        {
            menuController.gameObject.SetActive(true);
        }


#if UNITY_EDITOR
        // the living birds' test scene ( GameStatePreset.GameScene.NewBirdsTest ) : here , so BaseScene doesn't have to change
        if (scenes.Length == 11)
        {
            System.Array.Resize(ref scenes, 12);
            scenes[11] = "new birds test";
        }
#endif

        // Unloading all the scenes!
        for (int i = 0; i < scenes.Length; i++)
        {
            var scene = SceneManager.GetSceneByName(scenes[i]);

            if (scene != null)
            {
                if (scene.name != "BaseScene" && scene.name != null)
                {
                    //                    print("unloading scene");
                    //                  print(scene.name);
                    SceneManager.UnloadScene(scene);
                }
            }
        }


        // Add our listeners
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;


    }


    public void OnDisable()
    {
        // Remove our listeners
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }


    public void OnRoomConnection()
    {

        loadedFromPortal = false;

#if UNITY_EDITOR
        // Toolbar scene dropdown (next to the play button)
        EditorStart.ApplyScene();
#endif

        // the Menu object switched on in the scene = start on the menu, and only load the island
        // once Continue / New Game is picked (switch the Menu object off to jump straight in)
        bool menuUp = menuController != null && menuController.gameObject.activeInHierarchy;

        if (autoLoad && !menuUp)
        {
            HardLoad(God.state.currentSceneID);
        }
        else
        {
            // start already at the loading area, the menu opens in front of it (no wormhole there)
            if (LoadingArea.instance != null && !menuAreaShown)
            {
                StartAtMenuArea(LoadingArea.instance);
            }

            menuController.gameObject.SetActive(true);
        }


    }


    public void NewGame()
    {
        God.state.ResetAll();
        HardStart();
    }

    public void ResetSave()
    {

        God.state.ResetAll();

    }


    public void HardStart()
    {

        God.state.OnGameStart();
        HardLoad(God.state.currentSceneID);

    }

    public IEnumerator portalAnimation;

    public void LoadSceneFromPortal(Portal portal)
    {
        // already going : the bird's colliders can each hit the portal in the same physics step, and
        // every one used to start the whole portal load again
        if (inLoadingTransition)
        {
            return;
        }


        //        print( "LOADING FROM PORTAL" );
        // make it so we dont hurt ourselves
        God.wren.inEther = true;
        God.wren.Crash(portal.collisionPoint.position);

        God.wren.canMove = false;
        God.cameraManager.lerpManager.enabled = false;


        loadedFromPortal = true;

        // Wormhole out to the loading area, load there, wormhole in to the new island
        if (LoadingArea.instance != null)
        {
            StartCoroutine(LoadThroughArea(portal.sceneID, portal, LoadingArea.instance));
            return;
        }

        // Old way : lerps out of scene via a portal
        print("Creating portal animation");
        portalAnimation = PortalAnimationOut(portal);
        StartCoroutine(portalAnimation);


    }


    /*

        PORTAL -> LOADING AREA -> ISLAND

        wormhole in (camera slides toward the portal)
        -> camera to the loading area, old island unloaded
        -> wormhole out, looking at the loading area
        -> next island loads in the background (bar fills), held back from switching on
        -> wormhole in
        -> island switched on (bird placed at the arrival portal, camera snapped behind it)
        -> wormhole out, bird can move

        Not stored in portalAnimation on purpose : EndPortalAnimation (cutscenes) must not be
        able to kill this halfway and leave the screen stuck in a wormhole.

    */

    [Tooltip("True from hitting a portal until the bird can move on the other side.")]
    public bool inLoadingTransition;

    // portal = null : not through a portal (the first startup, death, continue)
    private IEnumerator LoadThroughArea(int targetScene, Portal portal, LoadingArea area)
    {
        inLoadingTransition = true;
        worstFrameMs.Clear();
        LoadStep("1 wormhole in");

        var post = God.postController;
        var cam = God.camera.transform;

        oldScene = God.state.currentSceneID;
        // every island that's loaded , not just the one currentSceneID says : if one ever got
        // loaded twice the second copy used to stay , running alongside ( two tutorials )
        var olds = LoadedIslands();
        bool haveOld = olds.Count > 0;

        // nothing on screen yet (first startup) : straight to the loading area, no wormhole
        bool wormholeOut = portal != null || haveOld;

        // ---- 1. wormhole in (sliding toward the portal when there is one)
        if (wormholeOut)
        {
            var startPos = cam.position;
            var startRot = cam.rotation;
            var portalPos = portal != null ? portal.collisionPoint.position : startPos;
            var portalRot = portal != null ? Quaternion.LookRotation(portal.collisionPoint.forward, Vector3.up) : startRot;

            bool wIn = false;
            post.StartCoroutine(Then(post.WormHoleIn(area.wormholeInSpeed), () => wIn = true));

            while (!wIn)
            {
                float k = post.wormholeAmount * post.wormholeAmount * area.slideIntoPortal;
                OverallCameraManager.LeaveCameraThisFrame();
                cam.position = Vector3.Lerp(startPos, portalPos, k);
                cam.rotation = Quaternion.Slerp(startRot, portalRot, k);
                yield return null;
            }
        }

        bool done = false;

        // ---- 2. at the peak : to the loading area, drop the old island
        LoadStep("2 unloading old island");
        if (portal != null)
        {
            God.state.SetCurrentBiome(portal.biome);
            God.state.SetCurrentQuest(portal.questID);
        }

        newScene = targetScene;

        post.SetFade(0);

        // park the bird where it is, it has no ground under it once the island is gone
        var rb = God.wren.physics.rb;
        bool wasKinematic = rb.isKinematic;
        rb.velocity = Vector3.zero;
        rb.isKinematic = true;

        // and untouchable : the next island switches on around wherever it is parked, and it
        // must not set off a portal or ring there before it has even arrived
        var birdColliders = new List<Collider>();

        foreach (var c in God.wren.GetComponentsInChildren<Collider>(true))
        {
            if (c.enabled)
            {
                birdColliders.Add(c);
                c.enabled = false;
            }
        }

        area.Show();
        area.ApplyLook();
        God.cameraManager.holdForTransition = true;
        HoldCamera(area);

        foreach (var old in olds)
        {
            var unload = SceneManager.UnloadSceneAsync(old);

            while (unload != null && !unload.isDone)
            {
                HoldCamera(area);
                yield return null;
            }
        }

        // free the old island's textures / meshes and clean up now, while nobody is playing,
        // instead of Unity doing it on its own later in the middle of the new island
        var freeing = Resources.UnloadUnusedAssets();

        while (!freeing.isDone)
        {
            HoldCamera(area);
            yield return null;
        }

        System.GC.Collect();
        HoldCamera(area);

        // ---- 3. wormhole out, looking at the loading area
        LoadStep("3 wormhole out to loading area");
        if (wormholeOut)
        {
            done = false;
            post.StartCoroutine(Then(post.WormHoleOut(area.wormholeOutSpeed), () => done = true));

            while (!done)
            {
                HoldCamera(area);
                yield return null;
            }
        }

        // ---- 4. load the next island in the background, a little each frame
        // lower priority = smaller slices per frame = slower but smoother
        LoadStep("4 loading files");
        var oldPriority = Application.backgroundLoadingPriority;
        Application.backgroundLoadingPriority = area.loadingPriority;

        // big enough that large textures upload a slice at a time too, instead of all in one frame
        int oldUploadBuffer = QualitySettings.asyncUploadBufferSize;
        int oldUploadSlice = QualitySettings.asyncUploadTimeSlice;
        QualitySettings.asyncUploadBufferSize = Mathf.Max(oldUploadBuffer, area.uploadBufferMB);
        QualitySettings.asyncUploadTimeSlice = area.uploadTimeSliceMs;

        var load = SceneManager.LoadSceneAsync(scenes[newScene], LoadSceneMode.Additive);
        load.allowSceneActivation = false;

        float loadStart = Time.unscaledTime;

        // the bar : loading the files is the first part, building the island the rest
        float loadShare = Mathf.Clamp01(area.loadingShareOfBar);

        while (load.progress < .9f)
        { // .9 = loaded, waiting to be switched on
            ShowProgress(area, loadStart, load.progress / .9f * loadShare);
            yield return null;
        }

        // ---- 5. switch the island on, still here at the cube. Its arrival (bird, look,
        // events) waits until we're in the wormhole, and its IMMATERIA simulations build a
        // few each frame instead of all in the frame it turns on
        deferArrival = true;
        haveDeferredScene = false;
        IMMATERIA.God.incrementalStartup = area.buildSimulationsGradually;
        IMMATERIA.God.frameBudgetMs = area.buildBudgetMs;

        LoadStep("5 switching island on");
        load.allowSceneActivation = true;

        while (!load.isDone)
        {
            ShowProgress(area, loadStart, loadShare);
            yield return null;
        }

        IMMATERIA.God.incrementalStartup = false;

        LoadStep("5b building simulations");
        while (IMMATERIA.God.startingUp > 0)
        {
            ShowProgress(area, loadStart, loadShare + (1 - loadShare) * IMMATERIA.God.StartupProgress);
            yield return null;
        }

        // finish the bar (and the minimum time)
        while (area.shownProgress < 1f)
        {
            ShowProgress(area, loadStart, 1f);
            yield return null;
        }

        Application.backgroundLoadingPriority = oldPriority;
        QualitySettings.asyncUploadBufferSize = oldUploadBuffer;
        QualitySettings.asyncUploadTimeSlice = oldUploadSlice;

        for (float t = 0; t < area.holdWhenDone; t += Time.unscaledDeltaTime)
        {
            HoldCamera(area);
            yield return null;
        }

        // ---- 6. wormhole in
        LoadStep("6 wormhole in");
        done = false;
        post.StartCoroutine(Then(post.WormHoleIn(area.wormholeInSpeed), () => done = true));

        while (!done)
        {
            HoldCamera(area);
            yield return null;
        }

        // ---- 7. arrive : the bird gets its body back, then the island does its usual
        // scene loaded work (bird to the arrival portal, island look, events)
        LoadStep("7 arriving + settling");
        rb.isKinematic = wasKinematic;

        foreach (var c in birdColliders)
        {
            if (c != null) c.enabled = true;
        }

        deferArrival = false;

        if (haveDeferredScene)
        {
            haveDeferredScene = false;
            HandleSceneLoaded(deferredScene);
        }

        area.Hide();
        God.cameraManager.holdForTransition = false;

        // a frame for the bird's camera work to settle behind it, still hidden by the wormhole
        yield return null;

        // a cutscene (blockAnimation) owns the camera, otherwise snap it behind the bird
        if (blockAnimation == false)
        {
            God.cameraManager.PhaseShift();
            cam.position = God.wren.cameraWork.camTarget.position;
            cam.rotation = God.wren.cameraWork.camTarget.rotation;
        }

        // the new island's first frames are the slow ones (everything starting up, shaders
        // compiling the first time they're seen, garbage from loading). Sit in the wormhole,
        // already rendering the new view, until the frame rate has calmed down
        System.GC.Collect();

        float settleStart = Time.unscaledTime;
        int quickFrames = 0;

        while (quickFrames < area.settleStableFrames && Time.unscaledTime - settleStart < area.settleMaxTime)
        {
            yield return null;
            quickFrames = Time.unscaledDeltaTime * 1000f < area.settleFrameMs ? quickFrames + 1 : 0;
        }

        // ---- 7. wormhole out, go
        // (when blocked, OnSceneLoaded already handed over like it always has, so a cutscene
        // that froze the bird is not unfrozen here)
        bool blocked = blockAnimation;
        inLoadingTransition = false;
        LogLoadReport();

        yield return post.StartCoroutine(post.WormHoleOut(area.wormholeOutSpeed));

        if (blocked == false)
        {
            OnFadedIn();
        }
    }


    /*

        MENU -> LOADING AREA

        Opening the menu wormholes the camera over to the loading area (the island stays
        loaded, the bird stays frozen where it is), closing it wormholes back behind the bird.
        Open / close can be asked for at any time, even mid wormhole : one runner works
        through them in order so two wormholes never fight over the post processing.

    */

    public bool MenuUsesLoadingArea => LoadingArea.instance != null && !inLoadingTransition;

    bool menuAreaWanted;
    bool menuAreaShown;
    Coroutine menuAreaRunner;

    public void SetMenuArea(bool on)
    {
        // nothing loaded yet (first start) : no island to wormhole away from, just be there
        if (on && !sceneLoaded && menuAreaRunner == null && LoadingArea.instance != null)
        {
            if (!menuAreaShown)
            {
                StartAtMenuArea(LoadingArea.instance);
            }

            return;
        }

        menuAreaWanted = on;

        // closing, but there's no menu area to come back from ( started at it, and a new game / continue loaded from
        // right there ) : nothing will give the bird back after a wormhole, so do it now
        if (!on && !menuAreaShown && menuAreaRunner == null)
        {
            if (God.wren != null)
            {
                God.wren.FreezeForMenu(false);
                God.wren.canMove = true;
            }

            return;
        }

        if (menuAreaRunner == null)
        {
            menuAreaRunner = StartCoroutine(MenuAreaRunner());
        }
    }

    IEnumerator MenuAreaRunner()
    {
        while (menuAreaShown != menuAreaWanted)
        {
            var area = LoadingArea.instance;

            if (area == null)
            {
                break;
            }

            if (menuAreaWanted)
            {
                yield return EnterMenuArea(area);
            }
            else
            {
                yield return ExitMenuArea(area);
            }
        }

        menuAreaRunner = null;
    }

    // first start with the menu : straight to the loading area, no wormhole (nothing to leave yet)
    bool startedAtMenuArea;

    void StartAtMenuArea(LoadingArea area)
    {
        God.cameraManager.lerpManager.enabled = false;
        God.postController.SetFade(0);

        area.Show(false);
        area.ApplyLook(false);
        God.cameraManager.holdForTransition = true;
        HoldCamera(area);

        menuAreaShown = true;
        menuAreaWanted = true;
        startedAtMenuArea = true;
    }

    IEnumerator EnterMenuArea(LoadingArea area)
    {
        var post = God.postController;

        God.cameraManager.lerpManager.enabled = false;

        yield return post.StartCoroutine(post.WormHoleIn(area.wormholeInSpeed));

        post.SetFade(0);
        area.Show(false);
        area.ApplyLook(false);
        God.cameraManager.holdForTransition = true;
        HoldCamera(area);
        menuAreaShown = true;

        yield return post.StartCoroutine(post.WormHoleOut(area.wormholeOutSpeed));
    }

    IEnumerator ExitMenuArea(LoadingArea area)
    {
        var post = God.postController;

        // 1. wormhole in, still looking at the cube (Update keeps holding it there)
        yield return post.StartCoroutine(post.WormHoleIn(area.wormholeInSpeed));

        // 2. at the peak : back to the bird
        area.Hide();
        area.RestoreLook();
        menuAreaShown = false;

        God.cameraManager.holdForTransition = false;
        God.cameraManager.lerpManager.enabled = true;

        // a cutscene owns the camera, otherwise straight back behind the bird
        if (blockAnimation == false && God.wren != null)
        {
            God.cameraManager.PhaseShift();
            God.camera.transform.SetPositionAndRotation(God.wren.cameraWork.camTarget.position,
                                                         God.wren.cameraWork.camTarget.rotation);
        }

        // 3. wormhole out
        yield return post.StartCoroutine(post.WormHoleOut(area.wormholeOutSpeed));

        // menu got opened again while we were coming back : stay frozen
        if (menuAreaWanted == false && God.wren != null)
        {
            God.wren.FreezeForMenu(false);
            God.wren.canMove = true;
        }
    }

    /*
        Load report : the slowest frame of each loading step, logged when the load is done,
        so we know which step drops the frames. (A frame's time is read the frame after, so
        a spike right at the start of a step can show up under the step before.)
    */
    [Tooltip("Log the slowest frame of each loading step after every load.")]
    public bool logLoadReport = true;

    string loadStep = "";
    readonly Dictionary<string, float> worstFrameMs = new Dictionary<string, float>();

    void LoadStep(string step)
    {
        loadStep = step;
        worstFrameMs.TryAdd(step, 0);
    }

    void LogLoadReport()
    {
        if (!logLoadReport)
        {
            return;
        }

        var report = "[Loading] slowest frame per step (ms) :";

        foreach (var step in worstFrameMs)
        {
            report += $"\n   {step.Key,-32} {step.Value,6:0}" + (step.Value > 100 ? "   <-- hitch" : "");
        }

        Debug.Log(report);
    }

    void Update()
    {
        if (inLoadingTransition && worstFrameMs.TryGetValue(loadStep, out float worst))
        {
            worstFrameMs[loadStep] = Mathf.Max(worst, Time.unscaledDeltaTime * 1000f);
        }

        // keep the camera on the cube while the menu is up, and through the wormhole in when leaving
        if (menuAreaShown && LoadingArea.instance != null)
        {
            HoldCamera(LoadingArea.instance);
        }
    }


    // bar toward `target`, never faster than minimumTime allows, camera kept on the cube
    void ShowProgress(LoadingArea area, float loadStart, float target)
    {
        float time = area.minimumTime > 0 ? (Time.unscaledTime - loadStart) / area.minimumTime : 1f;
        area.UpdateBar(Mathf.Min(target, time));
        HoldCamera(area);
    }


    void HoldCamera(LoadingArea area)
    {
        area.GetCameraPose(out var p, out var r);
        God.camera.transform.SetPositionAndRotation(p, r);
    }


    static IEnumerator Then(IEnumerator routine, System.Action after)
    {
        yield return routine;
        after();
    }


    public void EndPortalAnimation()
    {

        print("ending portal animation");

        if (portalAnimation != null)
        {
            StopCoroutine(portalAnimation);
        }
    }


    public void HardLoad(int id)
    {
        // a load is already going : starting another one here loaded a second copy of the island
        // on top ( the old SceneSwitch way below doesn't wait for it )
        if (inLoadingTransition)
        {
            Debug.LogWarning("[SceneController] HardLoad(" + id + ") ignored , already loading");
            return;
        }

        sceneLoaded = true;

        // started at the loading area with the menu up : we're already here, load from right here
        // (and the menu closing afterwards has nothing to wormhole back from)
        if (startedAtMenuArea)
        {
            startedAtMenuArea = false;
            menuAreaShown = false;
            menuAreaWanted = false;
        }

        // through the loading area too (gradual, with the bar), unless the menu is using it
        // right now or a load is already going
        if (Application.isPlaying && LoadingArea.instance != null && God.wren != null &&
             !inLoadingTransition && !menuAreaShown && !menuAreaWanted)
        {
            God.wren.canMove = false;
            God.cameraManager.lerpManager.enabled = false;
            StartCoroutine(LoadThroughArea(id, null, LoadingArea.instance));
            return;
        }

        StartCoroutine(SceneSwitch(id, God.state.currentSceneID));

    }

    public void Death()
    {
        God.state.SetCurrentBiome(-1);
        HardLoad(God.state.currentSceneID);
    }


    //TODO: HACKY AF
    private IEnumerator SceneSwitch(int NS, int OS)
    {

        newScene = NS;
        oldScene = OS;

        if (newScene == oldScene)
        {
            // yield break;
        }

        // every island that's loaded ( see LoadThroughArea )
        foreach (var scene in LoadedIslands())
        {
            var progress2 = SceneManager.UnloadSceneAsync(scene);

            if (progress2 != null)
            {
                while (!progress2.isDone)
                {
                    yield return null;
                }
            }
        }


        SceneManager.LoadScene(scenes[newScene], LoadSceneMode.Additive);

        // Set the animation stuff when new scene is loaded


    }


    // every loaded scene that's one of ours , but not BaseScene ( which holds everything else )
    List<UnityEngine.SceneManagement.Scene> LoadedIslands()
    {
        var list = new List<UnityEngine.SceneManagement.Scene>();

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var s = SceneManager.GetSceneAt(i);

            if (!s.isLoaded || s.name == "BaseScene") continue;
            if (System.Array.IndexOf(scenes, s.name) < 0) continue;

            list.Add(s);
        }

        return list;
    }


    public void SetNewScene(int newSceneID, int oldSceneID)
    {


    }


    public UnityEvent OnSceneLoadEvent;

    private void OnSceneUnloaded(UnityEngine.SceneManagement.Scene s)
    {

    }

    public bool blockAnimation = false;

    // set while an island is switched on behind the loading area : Unity says it's loaded
    // then, but the game's arrival waits for the wormhole (LoadThroughArea step 7)
    bool deferArrival;
    bool haveDeferredScene;
    UnityEngine.SceneManagement.Scene deferredScene;

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, LoadSceneMode mode)
    {
        // two copies of an island at once ( the doubled tutorial in the Steam build ) : say so , loudly
        int copies = 0;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            if (SceneManager.GetSceneAt(i).name == scene.name) copies++;
        }

        string msg = "[SceneController] loaded " + scene.name + " ( current scene id " + God.state.currentSceneID +
                     " , in loading transition " + inLoadingTransition + " , copies loaded " + copies + " )";

        if (copies > 1)
        {
            Debug.LogError(msg + " : LOADED TWICE");
        }
        else
        {
            Debug.Log(msg);
        }

        if (deferArrival && scene.name != "BaseScene")
        {
            deferredScene = scene;
            haveDeferredScene = true;

            // just this much now, so the island's own scripts find their scene while they wait
            var waiting = FindWrenScene(scene);

            if (waiting != null)
            {
                God.currentScene = waiting;
            }

            return;
        }

        HandleSceneLoaded(scene);
    }

    // the island's Scene : meant to be the top object , but a build can put something above it ( the release build did ,
    // and the island never arrived : no post , the loading area's dither left on ) , so look through them all
    WrenUtils.Scene FindWrenScene(UnityEngine.SceneManagement.Scene scene)
    {
        var roots = scene.GetRootGameObjects();

        for (int i = 0; i < roots.Length; i++)
        {
            var found = roots[i].GetComponent<WrenUtils.Scene>();
            if (found == null) continue;

            if (i > 0)
            {
                Debug.LogWarning("[SceneController] " + scene.name + " : its Scene is root " + i + " , under " + roots[0].name);
            }

            return found;
        }

        return null;
    }

    private void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene)
    {

        blockAnimation = false;
        //        print( "============= SCENE LOADED ==============" );

        // dont do anything if we are in the base scene
        if (scene.name == "BaseScene")
        {
            return;
        }

        // print( "Scene Loaded" );
        // print( scene );
        // print( scene.name );

        var rootObjects = scene.GetRootGameObjects();
        //        print(rootObjects[0]);

        var wrenScene = FindWrenScene(scene);

        God.state.SetCurrentScene(newScene);


        var lt = God.cameraManager.lerpManager;
        lt.enabled = true;


        if (wrenScene != null)
        {
            God.currentScene = wrenScene;
            wrenScene.SceneLoaded(newScene, loadedFromPortal);
        }

        //        print( God.state );
        //       print( wrenScene.portals );
        //       print( God.state );
        //      print( wrenScene );

        if (wrenScene == null)
        {
            Debug.LogError("Scene not found : Make sure scene is top object in hierarchy!");
        }

        // Came through the loading area : LoadThroughArea does the arrival (wormhole, camera)
        if (inLoadingTransition)
        {
            if (blockAnimation)
            {
                print("animation creation blocked");
                OnFadedIn();
            }

            OnSceneLoadEvent.Invoke();
            return;
        }

        // Only animate in if we have animation!
        if (God.state.currentBiomeID >= 0 && God.state.currentBiomeID < wrenScene.portals.Length && God.wren != null)
        {
            //            print( "============= STARTING PORTAL ANIMATION IN ==============" );
            //   print("starting portal animation in");

            if (blockAnimation == false)
            {
                print("Creating portal animation 2");
                portalAnimation = PortalAnimationIn(wrenScene.portals[God.state.currentBiomeID]);
                StartCoroutine(portalAnimation);
            }
            else
            {
                print("animation creation blocked");
                OnFadedIn();

            }
        }
        else
        {
            print("============= BASE ANIMATION IN ==============");
            //            print("starting base animation in");
            StartCoroutine(BaseAnimationIn());
        }

        OnSceneLoadEvent.Invoke();

    }

    private void OnSceneLoaded()
    {
        OnSceneLoadEvent.Invoke();
    }

    private bool isScene_CurrentlyLoaded(string sceneName_no_extention, out UnityEngine.SceneManagement.Scene sceneFound)
    {

        sceneFound = SceneManager.GetSceneAt(0);

        for (int i = 0; i < SceneManager.sceneCount; ++i)
        {
            var scene = SceneManager.GetSceneAt(i);

            if (scene.name == sceneName_no_extention)
            {
                //the scene is already loaded
                sceneFound = scene;
                return true;
            }
        }

        return false; //scene not currently loaded in the hierarchy
    }


    /*



        ANIMATIONS IN AND OUT


    */


    /*

    Animating out of the portal

    */

    public float portalAnimationOutLength = 3;

    private IEnumerator PortalAnimationOut(Portal portal)
    {

        //        print( "=============== PORTAL ANIMATION OUT ================" );

        float StartTime = Time.time;

        var startPoint = God.camera.transform.position;
        var endPoint = portal.collisionPoint.position;


        var startRot = God.camera.transform.rotation;
        var endRot = Quaternion.LookRotation(portal.collisionPoint.forward, Vector3.up);

        while (Time.time - StartTime < portalAnimationOutLength)
        {

            float val = (Time.time - StartTime) / portalAnimationOutLength;
            //God.fade
            God.postController.SetFade(val * val);
            OverallCameraManager.LeaveCameraThisFrame();
            God.camera.transform.position = Vector3.Lerp(startPoint, endPoint, val); ///.Lerp()
            God.camera.transform.rotation = Quaternion.Slerp(startRot, endRot, val); ///.Lerp()

            yield return null;
        }


        //        print( "============= SET BIOME INFO ==============" );
        //      print( " pb " + portal.biome );
        //    print( " ps " + portal.sceneID );
        //  print( " pq " + portal.questID );

        God.state.SetCurrentBiome(portal.biome);
        God.state.SetCurrentQuest(portal.questID);
        HardLoad(portal.sceneID);

    }

    private IEnumerator PortalAnimationIn(Portal portal)
    {

        float StartTime = Time.time;

        float v1 = Vector3.Distance(portal.collisionPointFront.position, portal.startPoint.position);
        float v2 = Vector3.Distance(portal.collisionPointBack.position, portal.startPoint.position);

        portal.collisionPoint = portal.collisionPointFront;

        if (v2 < v1)
        {
            portal.collisionPoint = portal.collisionPointBack;
        }


        var endPoint = portal.collisionPoint.position;
        var endRot = Quaternion.LookRotation(portal.collisionPoint.forward, Vector3.up);


        var startPoint =
            God.wren.cameraWork.camTarget
                .position; //portal.startPoint.position + portal.startPoint.forward * -God.wren.cameraWork.groundBackAmount + portal.startPoint.up * -God.wren.cameraWork.groundUpAmount;
        var startRot = God.wren.cameraWork.camTarget.rotation; //portal.startPoint.rotation;

        while (Time.time - StartTime < fadeInLength)
        {


            float val = (Time.time - StartTime) / fadeInLength;
            //God.fade
            God.postController.SetFade(1 - val);
            OverallCameraManager.LeaveCameraThisFrame();
            God.camera.transform.position = Vector3.Lerp(endPoint, startPoint, val); ///.Lerp()
            God.camera.transform.rotation = Quaternion.Slerp(endRot, startRot, val); ///.Lerp()


            yield return null;
        }

        OnFadedIn();


    }


    public float fadeInLength = 3;

    private IEnumerator BaseAnimationIn()
    {

        float StartTime = Time.time;


        var endPoint = God.wren.cameraWork.camTarget.position;
        var endRot = God.wren.cameraWork.camTarget.rotation;


        var startPoint =
            God.wren.cameraWork.camTarget
                .position; //portal.startPoint.position + portal.startPoint.forward * -God.wren.cameraWork.groundBackAmount + portal.startPoint.up * -God.wren.cameraWork.groundUpAmount;
        var startRot = God.wren.cameraWork.camTarget.rotation; //portal.startPoint.rotation;


        /*

        TODO what do do about this actually!

        while (Time.time - StartTime < fadeInLength)
        {

            print("fading");

            float val = (Time.time - StartTime) / fadeInLength;
            //God.fade
            God.postController._Fade = (1 - val);
            God.camera.transform.position = Vector3.Lerp(endPoint, startPoint, val);///.Lerp()
            God.camera.transform.rotation = Quaternion.Slerp(endRot, startRot, val);///.Lerp()

            yield return null;

        }*/


        God.camera.transform.position = endPoint;
        God.camera.transform.rotation = endRot;


        OnFadedIn();


        yield return null;


    }

    public void OnFadedIn()
    {

        God.wren.canMove = true;

        // Call the stuff we want to call after fading in


    }


    /*

    DEMO ENDER STUFF

*/

    /*

        Ending the animation for the demo!

    */

    private IEnumerator DemoAnimationOut(Portal portal)
    {


        float StartTime = Time.time;


        var startPoint = God.camera.transform.position;
        var endPoint = portal.collisionPoint.position;


        var startRot = God.camera.transform.rotation;
        var endRot = Quaternion.LookRotation(portal.collisionPoint.forward, Vector3.up);

        while (Time.time - StartTime < portalAnimationOutLength)
        {

            float val = (Time.time - StartTime) / portalAnimationOutLength;
            //God.fade
            //  God.postController._Fade = val * val;
            OverallCameraManager.LeaveCameraThisFrame();
            God.camera.transform.position = Vector3.Lerp(startPoint, endPoint, val); ///.Lerp()
            God.camera.transform.rotation = Quaternion.Slerp(startRot, endRot, val); ///.Lerp()

            yield return null;
        }

        God.state.SetCurrentBiome(portal.biome);
        OnDemoEnd();

    }


    public void EndDemo(Portal portal)
    {
        // make it so we dont hurt ourselves
        God.wren.inEther = true;
        God.wren.Crash(portal.collisionPoint.position);

        God.wren.canMove = false;
        //   Camera.main.gameObject.GetComponent<LerpTo>().enabled = false;

        God.cameraManager.lerpManager.enabled = false;
        StartCoroutine(DemoAnimationOut(portal));

    }


    public GameObject demoEnder;


    /*

        STEAM DEMO : flying into a portal from the Ether to one of the islands fades to black
        ( and the sound out ) instead of going there. The menu still works on top of the black.

    */

    [Header("Steam Demo")]
    [Tooltip("Portals from the Ether to the islands end the demo : fade to black instead of loading the island")]
    public bool steamDemo = true;
    public float demoFadeTime = 2.5f;
    public bool demoFadeOutSound = true;
    [TextArea] public string demoEndText = "Thanks for playing our demo!\n<size=60%>We can't wait to show you more!</size>\n\n<size=50%>hello@be-a-bird.com</size>";
    [Tooltip("Seconds on the end text before the game quits")]
    public float demoQuitTime = 10;
    public bool demoAutoQuit = true;

    [Tooltip("True once a portal has ended the demo")]
    public bool demoEnded;

    public bool IsDemoEndPortal(Portal portal)
    {
        // 0 = the Ether , 1 = the tutorial island , the rest the islands
        return steamDemo && God.state.currentSceneID == 0 && portal.sceneID > 1;
    }

    public void FadeToBlackDemoEnd(Portal portal)
    {
        if (demoEnded || inLoadingTransition)
        {
            return;
        }

        demoEnded = true;

        // make it so we dont hurt ourselves , and stop where we are
        God.wren.inEther = true;
        God.wren.Crash(portal.collisionPoint.position);
        God.wren.canMove = false;
        God.cameraManager.lerpManager.enabled = false;

        StartCoroutine(DemoFadeToBlack(portal));
    }

    private IEnumerator DemoFadeToBlack(Portal portal)
    {
        // a black screen over all the GUI , but under the menu so you can still quit
        var go = new GameObject("Demo Fade To Black");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        var black = new GameObject("Black").AddComponent<UnityEngine.UI.Image>();
        black.transform.SetParent(go.transform, false);
        black.raycastTarget = false;
        black.color = new Color(0, 0, 0, 0);

        var rt = black.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        if (menuController != null && menuController.canvas != null)
        {
            menuController.canvas.overrideSorting = true;
            menuController.canvas.sortingOrder = canvas.sortingOrder + 1;
        }

        // slide the camera into the portal as it goes dark
        var cam = God.camera.transform;
        var startPos = cam.position;
        var startRot = cam.rotation;
        var endPos = portal.collisionPoint.position;
        var endRot = Quaternion.LookRotation(portal.collisionPoint.forward, Vector3.up);

        for (float t = 0; t < demoFadeTime; t += Time.unscaledDeltaTime)
        {
            float v = t / demoFadeTime;
            float k = v * (2 - v); // eases out

            OverallCameraManager.LeaveCameraThisFrame();
            cam.position = Vector3.Lerp(startPos, endPos, k);
            cam.rotation = Quaternion.Slerp(startRot, endRot, k);
            black.color = new Color(0, 0, 0, Mathf.SmoothStep(0, 1, v));

            if (demoFadeOutSound)
            {
                GameAudio.SetListenerScale(1 - v);
            }

            yield return null;
        }

        black.color = Color.black;

        if (demoFadeOutSound)
        {
            GameAudio.SetListenerScale(0);
        }

        // final text on the black , then quit
        var text = new GameObject("Text").AddComponent<TMPro.TextMeshProUGUI>();
        text.transform.SetParent(go.transform, false);
        var font = Resources.Load<TMPro.TMP_FontAsset>("XTRAS/GUI TEXT"); // ( every canvas text uses GUI TEXT )
        if (font != null) text.font = font;
        text.text = demoEndText;
        text.fontSize = 64;
        text.alignment = TMPro.TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = Vector2.zero;
        text.rectTransform.offsetMax = Vector2.zero;

        for (float t = 0; t < 1; t += Time.unscaledDeltaTime)
        {
            text.alpha = t;
            yield return null;
        }

        text.alpha = 1;

        yield return new WaitForSecondsRealtime(demoQuitTime);

        if (demoAutoQuit)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    public void OnDemoEnd()
    {
        demoEnder.SetActive(true);
    }
}