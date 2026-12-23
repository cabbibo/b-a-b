using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using WrenUtils;
using UnityEngine.Splines;
using UnityEngineInternal;

#if UNITY_EDITOR
using UnityEditor;

[CustomEditor( typeof(EtherTutorialStateManager) )]
public class EtherTutorialStateManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var etherTutorialStateManager = (EtherTutorialStateManager)target;

        DrawDefaultInspector();

        if ( GUILayout.Button( "SetStartValues" ) ) {
            etherTutorialStateManager.postTutorialIslandCutScene.SetStartValues();
            etherTutorialStateManager.postWalkingCutScene.SetStartValues();
        }

        if ( GUILayout.Button( "SetFirstAnimationEnd" ) ) {
            etherTutorialStateManager.postTutorialIslandCutScene.SetEndValues();
        }

        if ( GUILayout.Button( "SetSecondAnimationEnd" ) ) {
            etherTutorialStateManager.postWalkingCutScene.SetEndValues(); //OnPostWalkingCutSceneComplete();
        }

        if ( GUILayout.Button( "Do Random New Crystals" ) ) {
            etherTutorialStateManager.DoRandomNewCrystals(); //OnPostWalkingCutSceneComplete();
        }


        /*  if ( GUILayout.Button( "OnPostCutSceneComplete" ) ) {
              etherTutorialStateManager.OnPostCutSceneComplete();
          }*/


    }
}

#endif

public class EtherTutorialStateManager : TutorialStateManager
{
    public WalkingTutorial walkingTutorial;


    public PlayCutScene postTutorialIslandCutScene;
    public PlayCutScene postWalkingCutScene;

    public PlayCutScene[] cutScenes;

    public PlayCutScene finishCutScene;

    public BindNewTruthData newTruth;

    public Transform cameraControllerForCrystalFilling;


    public float requestSpeed = 1;

    public Phrases phrases;
    public TMP_Text[] textAssets;


    public void FinishGame()
    {
        God.state.FinishGame();

        // every island done : the way back to the tutorial island opens
        LockTutorialIslandPortal(false);
    }

    public override void Initialize()
    {

        // No MATTER WHAT we can do these
        God.state.wrenCanDo.ping = true;
        God.state.wrenCanDo.takeOff = God.state.wrenCanDo.hasLearnedWalk; // ( no flying off in the walking tutorial )

        walkingTutorial.CheckState();

        // no going back to the tutorial island until the whole game is finished
        // (every island has enough crystals, unlocked in FinishGame)
        LockTutorialIslandPortal(God.state.gameFinished == false);

        // first cut scene -> walking -> second cut scene : picks up from whichever's next
        bool walked = God.state.wrenCanDo.hasLearnedWalk;

        if (!walked || !CutSceneDone(SecondCutSceneKey))
        {

            God.wren.shards.SetToBodyShards();

            // ( StateCheck doesn't run on the first visit : the islands' and finish cut scenes still need their start )
            for (int i = 0; i < cutScenes.Length; i++)
            {
                DoIslandNotComplete(i);
            }

            finishCutScene.SetStartValues();
            postWalkingCutScene.SetStartValues();

            if (!CutSceneDone(FirstCutSceneKey))
            {
                postTutorialIslandCutScene.SetStartValues();
                postTutorialIslandCutScene.Play();
            }
            else if (!walked)
            {
                postTutorialIslandCutScene.SetEndValues();
                walkingTutorial.JumpStartTutorial();
            }
            else
            {
                postTutorialIslandCutScene.SetEndValues();
                postWalkingCutScene.Play();
            }

        }
        else
        {

            // TODO check to see what other islands have been visited / completed


            postTutorialIslandCutScene.SetEndValues();
            postWalkingCutScene.SetEndValues();

            StateCheck();

        }

        //        print( "full after" );

    }

    public void OnPostTutorialCutSceneComplete()
    {
        SetCutSceneDone(FirstCutSceneKey);
        walkingTutorial.JumpStartTutorial();
    }

    public void OnPostWalkingCutSceneComplete()
    {
        SetCutSceneDone(SecondCutSceneKey);
        ShowTakeOffPrompt();
    }


    // the Ether's two cut scenes ( before / after walking ) seen . Not saved yet ( a save from before these ) : seen
    // if it's walked , as it was
    public const string FirstCutSceneKey  = "_EtherFirstCutSceneDone";
    public const string SecondCutSceneKey = "_EtherSecondCutSceneDone";

    public static bool CutSceneDone(string key) =>
        PlayerPrefs.HasKey(key) ? PlayerPrefsX.GetBool(key) : God.state.wrenCanDo.hasLearnedWalk;

    static void SetCutSceneDone(string key)
    {
        PlayerPrefsX.SetBool(key, true);
        PlayerPrefs.Save();
    }


    // "TAKE OFF" : after the walking cut scene , and after a crash here up to Take Off Prompt Crashes times
    // ( crashes only : landing out of a portal / a cut scene doesn't count ) , till you take off
    [Header("Take Off Prompt")]
    public int takeOffPromptCrashes = 3;
    static int takeOffPromptCrashesShown; // ( kept between visits to the Ether )
    bool takeOffPromptShowing;
    static EtherTutorialStateManager active;

    void OnEnable()
    {
        active = this;
    }

    // from Wren.Crash ( a real crash into the ground )
    public static void WrenCrashed(Collision c)
    {
        if (active == null || !active.isActiveAndEnabled) return;

        // into a portal : that's going somewhere , not a crash
        if (c != null && c.collider != null && c.collider.GetComponentInParent<PortalCollision>() != null) return;
        if (God.sceneController != null && God.sceneController.inLoadingTransition) return;

        if (!God.state.wrenCanDo.takeOff) return; // ( still walking )
        if (takeOffPromptCrashesShown >= active.takeOffPromptCrashes) return;

        takeOffPromptCrashesShown++;
        active.ShowTakeOffPrompt();
    }

    void ShowTakeOffPrompt()
    {
        takeOffPromptShowing = true;

        // the big hint with the controller , like TURN / FORWARD ( TakeOffTutorial's )
        God.interfaceTutorial.FadeInIfOff();
        God.interfaceTutorial.SetControllerHint(InterfaceTutorial.ControllerHint.TakeOff, "TAKE OFF");
    }

    void Update()
    {
        if (takeOffPromptShowing && !God.wren.physics.onGround)
        {
            takeOffPromptShowing = false;
            God.interfaceTutorial.SetControllerHint(InterfaceTutorial.ControllerHint.None);
        }
    }


    const int TutorialIslandSceneID = 1;

    // every portal in the Ether that leads to the tutorial island (there's more than one)
    void LockTutorialIslandPortal(bool locked)
    {
        int found = 0;

        foreach (var root in gameObject.scene.GetRootGameObjects())
        {
            foreach (var p in root.GetComponentsInChildren<Portal>(true))
            {
                if (p.sceneID == TutorialIslandSceneID)
                {
                    p.SetLocked(locked);

                    // gate still shows, but the portal itself is off until the tutorial is done
                    if (locked)
                    {
                        p.SetPortalOff();
                    }
                    else
                    {
                        p.SetPortalFull();
                    }

                    found++;
                }
            }
        }

        if (found == 0)
        {
            Debug.LogWarning("[EtherTutorial] No portal to the tutorial island (sceneID 1) in this scene, nothing to lock.");
        }
    }

    public void OnPostCutSceneComplete()
    {

    }

    public void StateCheck()
    {
        print("AFTER");
        // see if we've got new crystals
        int numWithMoreThanZero = 0;
        int whichIslandAdded = -1;

        int tmpNumAdded = 0;

        for (int i = 0; i < God.state.numIslands; i++)
        {

            if (God.state.tmpCrystalsCollectedPerIsland[i] > 0)
            {
                print("GOT ONE");
                numWithMoreThanZero++;

                // ( more than one island's waiting - jumped between islands without coming back here - : the most is the one shown )
                if (whichIslandAdded < 0 || God.state.tmpCrystalsCollectedPerIsland[i] > God.state.tmpCrystalsCollectedPerIsland[whichIslandAdded])
                {
                    whichIslandAdded = i;
                }
            }

        }

        if (numWithMoreThanZero > 1)
        {
            Debug.LogWarning("[EtherTutorial] New crystals from " + numWithMoreThanZero + " islands ( jumped between islands without " +
                              "coming back to the Ether ) : showing island " + whichIslandAdded + "'s, counting them all");
            numWithMoreThanZero = 1; // ( ConsumeCrystals below counts every island's )
        }

        if (numWithMoreThanZero == 1)
        {
            // DoLerpToCenterFromCorrectIsland
            //  God.cameraManager.pointOfInterestManager.SetPointOfInterestForTime( lerpTarget.transform , 2 , 20 , 80 , .03f );

            print("collecttting");
            print("Number addtin + " + God.state.tmpCrystalsCollectedPerIsland[whichIslandAdded]);
            print("Island Added to " + whichIslandAdded);
            tmpNumAdded = God.state.tmpCrystalsCollectedPerIsland[whichIslandAdded];
            newTruth.SetToAdd(whichIslandAdded, tmpNumAdded);
            God.state.ConsumeCrystals();
        }


        if (numWithMoreThanZero > 1)
        {
            Debug.LogError("NOOO MULTIPLE TMP CRYSTALS ADDED");
        }

        print("checking state");
        bool newIslandCompleted = false;

        for (int i = 0; i < God.state.numIslands; i++)
        {

            // ( one new island a visit : and the rest still get their state, not left how the scene was saved )
            if (!newIslandCompleted && God.state.islandsCompleted[i] == false &&
                 God.state.crystalsCollectedPerIsland[i] >= God.state.crystalsNeededForIslandCompletion[i])
            {

                DoNewIslandCompleted(i);
                newIslandCompleted = true;
                continue;
            }

            if (God.state.islandsCompleted[i] == true)
            {
                DoIslandAlreadyComplete(i);
            }
            else
            {
                DoIslandNotComplete(i);
            }


        }

        if (God.state.gameFinished == false)
        {
            finishCutScene.SetStartValues();
        }
        else
        {
            finishCutScene.SetEndValues();
        }

        if (!newIslandCompleted)
        {

            print("now new island");

            if (numWithMoreThanZero == 1)
            {
                CollectCrystalsFromIsland(whichIslandAdded, tmpNumAdded);
            }


            if (numWithMoreThanZero > 1)
            {
                Debug.LogError("NOOO MULTIPLE TMP CRYSTALS ADDED");
            }

        }


    }

    public Scene scene;


    public void CollectCrystalsFromIsland(int whichIslandAdded, int tmpNumAdded)
    {

        print("Collecting crystals From Island");

        God.sceneController.blockAnimation = true;
        //   God.cameraManager.pointOfInterestManager.SetPointOfInterestForTime( newTruth.truthAdder , 12 , 20 , 80 , .03f );
        StartCoroutine(MoveTruthToCenter(scene.portals[whichIslandAdded].startPoint.position, whichIslandAdded, tmpNumAdded));


    }


    public void DoRandomNewCrystals()
    {
        God.state.tmpCrystalsCollectedPerIsland[Random.Range(0, God.state.tmpCrystalsCollectedPerIsland.Length)] = Random.Range(0,
            100);

        StateCheck();
    }

    // Helper to get the "weights" of which text section we are looking at
    private float GetWeight(float[] values, int i, float x)
    {
        float vi = values[i];

        float left;
        float right;

        if (i == 0)
        {
            left = vi - (values[i + 1] - vi) * 0.5f;
        }
        else
        {
            left = 0.5f * (values[i - 1] + vi);
        }

        if (i == values.Length - 1)
        {
            right = vi + (vi - values[i - 1]) * 0.5f;
        }
        else
        {
            right = 0.5f * (vi + values[i + 1]);
        }

        if (x <= left || x >= right)
        {
            return 0f;
        }

        if (x < vi)
        {
            return Mathf.InverseLerp(left, vi, x);
        }
        else
        {
            return Mathf.InverseLerp(right, vi, x);
        }
    }


    public static string ParseString(string input, int justGotten, int numCrystals, int crystalsLeft, string islandName)
    {
        if (string.IsNullOrEmpty(input))
        {
            return input;
        }

        var result = new System.Text.StringBuilder(input.Length);

        for (int i = 0; i < input.Length; i++)
        {
            if (input[i] == '{' && i + 2 < input.Length && input[i + 2] == '}')
            {
                char key = input[i + 1];

                switch (key)
                {

                    case 'J':
                        result.Append(justGotten);
                        break;
                    case 'N':
                        result.Append(numCrystals);
                        break;

                    case 'L':
                        result.Append(crystalsLeft);
                        break;

                    case 'I':
                        result.Append(islandName);
                        break;

                    default:
                        // unknown tag, keep original
                        result.Append('{').Append("ERROR").Append('}');
                        break;
                }

                i += 2; // skip {X}
            }
            else
            {
                result.Append(input[i]);
            }
        }

        return result.ToString();
    }

    public void PopulateTextFromPhrase(int whichIslandAdded, int numAdded)
    {

        print("Doing phrase work");
        print(whichIslandAdded);
        print(God.state.tmpCrystalsCollectedPerIsland[whichIslandAdded]);
        print(God.state.crystalsCollectedPerIsland[whichIslandAdded]);
        print(God.state.crystalsNeededForIslandCompletion[whichIslandAdded]);

        int crystalsNeeded = God.state.crystalsNeededForIslandCompletion[whichIslandAdded];
        int crystalsGotten = God.state.crystalsCollectedPerIsland[whichIslandAdded];
        int crystalsLeftToGo = crystalsNeeded - crystalsGotten;


        bool completed = God.state.islandsCompleted[whichIslandAdded];

        string islandName = God.state.islandNames[whichIslandAdded];
        int justGotten = numAdded;

        StringArrayWrapper phrase;

        if (completed)
        {
            phrase = phrases.alreadyCompletedPhrases[Random.Range(0, phrases.alreadyCompletedPhrases.Length)];
        }
        else
        {
            phrase = phrases.phrases[Random.Range(0, phrases.phrases.Length)];
        }

        for (int i = 0; i < textAssets.Length; i++)
        {
            textAssets[i].text = ParseString(phrase.data[i], justGotten, crystalsGotten, crystalsLeftToGo, islandName);
        }

    }

    // TODO : Check if we've already brought crystals from here or not
    // if so, then this part becomes quick ( and less words )
    public IEnumerator MoveTruthToCenter(Vector3 point, int whichIslandAdded, int numAdded)
    {
        God.cameraManager.pointOfInterestManager.SetPointOfInterest(newTruth.truthAdder, cameraControllerForCrystalFilling, 1f);


        float archHeight = 30f;
        var p0 = point;
        var p3 = newTruth.transform.position;
        var mid = (p0 + p3) * 0.5f;

        // Control points raised upward for smooth ascent/descent
        var p1 = Vector3.Lerp(p0, mid, 0.33f) + Vector3.up * archHeight;
        var p2 = Vector3.Lerp(mid, p3, 0.33f) + Vector3.up * archHeight;


        // the portal's path back in if it has one ( whichever end's nearer the truth is where we finish ),
        // otherwise the arch
        var returnPath = scene.portals[whichIslandAdded].returnPath;

        // island already done : its cut scene set its path to the gate, so along that
        if (returnPath == null && God.state.islandsCompleted[whichIslandAdded])
        {
            var pathFollow = scene.portals[whichIslandAdded].GetComponentInParent<CutScenePathFollow>(true);
            if (pathFollow != null) returnPath = pathFollow.path;
        }

        System.Func<float, Vector3> along;

        if (returnPath != null)
        {
            bool backwards = (returnPath.GetPositionFromValueAlongCurve(0) - p3).sqrMagnitude <
                             (returnPath.GetPositionFromValueAlongCurve(1) - p3).sqrMagnitude;
            along = v => returnPath.GetPositionFromValueAlongCurve(backwards ? 1 - v : v);
            p0 = along(0);
        }
        else
        {
            var curve = new BezierCurve(p0, p1, p2, p3);
            along = v => CurveUtility.EvaluatePosition(curve, v);
        }

        PopulateTextFromPhrase(whichIslandAdded, numAdded);

        float[] textAssetPoints = new float[textAssets.Length];

        for (int i = 0; i < textAssets.Length; i++)
        {

            float value = (float)i / textAssets.Length * .65f + .3f;
            textAssetPoints[i] = value;

            Vector3 position = along(value);
            var startPos = p0;

            var offset = position + Random.onUnitSphere * 3;

            textAssets[i].transform.position = offset;
            textAssets[i].transform.LookAt(Vector3.Lerp(startPos, position, value * .5f), Vector3.up); // look slightly inwards
            textAssets[i].transform.Rotate(Vector3.up, 180f);

            textAssets[i].gameObject.SetActive(true);


        }

        float duration = 8f;
        float elapsed = 0f;
        float t = 0f;
        float tOld = 0f;

        var noiseOffsetA = new Vector3(Random.value - .5f, Random.value - .5f, Random.value - .5f);
        var noiseOffsetB = new Vector3(Random.value - .5f, Random.value - .5f, Random.value - .5f);
        var noiseOffsetC = new Vector3(Random.value - .5f, Random.value - .5f, Random.value - .5f);

        noiseOffsetA *= 10;
        noiseOffsetB *= 10;
        noiseOffsetC *= 10;

        if (God.text != null) God.text.ShowPrompt("X : Fast Forward");

        while (elapsed < duration)
        {
            FastForwardWhileHeld();

            t = Mathf.Clamp01(elapsed / duration);
            tOld = Mathf.Clamp01(t - .05f);

            Vector3 curvePoint = along(t);
            Vector3 curvePointOld = along(tOld);

            var blendedTextPoint = Vector3.zero;
            float totalWeight = 0f;
            float strongestWeight = 0f;

            for (int i = 0; i < textAssetPoints.Length; i++)
            {
                float w = GetWeight(textAssetPoints, i, t);

                // soften the triangular weight into something smoother / more derivable
                w = Mathf.SmoothStep(0f, 1f, w);

                blendedTextPoint += textAssets[i].transform.position * w;
                totalWeight += w;
                strongestWeight = Mathf.Max(strongestWeight, w);
            }

            if (totalWeight > 0.0001f)
            {
                blendedTextPoint /= totalWeight;
            }
            else
            {
                blendedTextPoint = curvePoint;
            }

            // smooth the overall pull toward the text
            float blendWeight = Mathf.SmoothStep(0f, 1f, strongestWeight);

            // smooth continuous noise
            float noiseTime = elapsed * 0.35f;

            var noise =
                new Vector3(
                    Mathf.PerlinNoise(noiseTime + noiseOffsetA.x, noiseOffsetA.y) - 0.5f,
                    Mathf.PerlinNoise(noiseTime + noiseOffsetB.x, noiseOffsetB.y) - 0.5f,
                    Mathf.PerlinNoise(noiseTime + noiseOffsetC.x, noiseOffsetC.y) - 0.5f
                ) * 2f;

            // stronger near text, weaker away from it
            float noiseAmount = Mathf.Lerp(0.05f, 0.75f, blendWeight);

            var targetPos = Vector3.Lerp(curvePoint, blendedTextPoint, blendWeight);
            targetPos += noise; // * noiseAmount;

            newTruth.truthAdder.position = targetPos;

            // keep your lagging camera behavior
            cameraControllerForCrystalFilling.transform.position = curvePointOld;

            // much stronger slowdown near text
            float slowWeight = Mathf.SmoothStep(0f, 1f, strongestWeight);
            float slowMultiplier = Mathf.Lerp(1.2f, 0.3f, slowWeight * slowWeight * slowWeight);

            elapsed += Time.deltaTime * slowMultiplier;

            yield return null;
        }

        elapsed = 0;
        duration = 3;
        newTruth.OnAdded();

        while (elapsed < duration)
        {
            FastForwardWhileHeld();
            elapsed += Time.deltaTime;
            yield return null;
        }

        StopFastForward();

        for (int i = 0; i < textAssets.Length; i++)
        {

            textAssets[i].gameObject.SetActive(false);
        }

        God.cameraManager.pointOfInterestManager.ClearPointOfInterest();


    }

    // X held : the game sped up ( everything here runs on its clock ), like CrystalDrop's
    public float fastForward = 4;
    bool fastForwarding;

    void FastForwardWhileHeld()
    {
        fastForwarding = true;
        bool paused = God.menu != null && God.menu.menuOn;
        if (!paused) Time.timeScale = God.input.x ? fastForward : 1;
    }

    void StopFastForward()
    {
        if (!fastForwarding) return;
        fastForwarding = false;
        if (!(God.menu != null && God.menu.menuOn)) Time.timeScale = 1;
        if (God.text != null) God.text.HidePrompt();
    }

    // ( unloaded mid way : don't leave the game sped up )
    void OnDisable()
    {
        StopFastForward();

        if (takeOffPromptShowing && God.interfaceTutorial != null) God.interfaceTutorial.SetControllerHint(InterfaceTutorial.ControllerHint.None); // ( left before taking off )
        takeOffPromptShowing = false;
    }


    public void OnColorIslandComplete()
    {

        print("OnColorIslandComplete");

        // Add to the newTruth;

        // Consume the crystals into the main simulation
        newTruth.OnAdded();


        bool allFinished = true;

        for (int i = 0; i < God.state.numIslands; i++)
        {
            if (God.state.islandsCompleted[i] == false)
            {
                print("not finished: " + i);
                allFinished = false;
            }
        }


        print("ALL FINISHED: " + allFinished);

        if (allFinished && God.state.gameFinished == false)
        {
            DoGameFinish();
        }

    }

    public void DoGameFinish()
    {
        finishCutScene.Play();
    }

    public void DoNewIslandCompleted(int islandID)
    {

        print(" NEW ISLAND COMPLETED");
        print(islandID);
        print("cutScenePlaying");
        God.sceneController.blockAnimation = true;
        // do it
        // Check which 
        God.sceneController.EndPortalAnimation();
        cutScenes[islandID].Play();
        God.state.CompleteIsland(islandID);
        God.state.ResetIslandCompleted();
    }


    public void DoIslandAlreadyComplete(int islandID)
    {
        cutScenes[islandID].SetEndValues();
    }

    public void DoIslandNotComplete(int islandID)
    {
        cutScenes[islandID].SetStartValues();
    }

    public void DoWalkingTutorialFinish()
    {

        God.state.wrenCanDo.hasLearnedWalk = true;
        God.state.UpdateState();

        postWalkingCutScene.Play();

    }


    public override void OnTutorialEnd(TutorialCoroutine tutorial)
    {

        print("OnTutorialEnd");

        if (tutorial is WalkingTutorial)
        {
            print("WALKING TUTORIAL END");
            DoWalkingTutorialFinish();
        }


    }


    public override void OnProgress(TutorialCoroutine tutorial, float progress)
    {

    }
}