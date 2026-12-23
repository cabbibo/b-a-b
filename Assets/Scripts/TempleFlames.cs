using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class TempleFlames : MonoBehaviour, IPersistentState
{
    public Activity activity;

    [Header("Persistence")]
    [SerializeField]
    private string uniqueFlamesID;

    private string SaveKeyLit => $"temple_flames_lit_{uniqueFlamesID}";

    /*
        The torches ( each with a Torch : its fire , start lit , light radius , events )
            Mandatory : lighting all of them finishes it . Resets put them back out ( but the start lit ones )
            Extra     : can be lit , don't count , resets leave them as they are
    */
    [Header("Torches")]
    public List<Torch> mandatoryTorches = new();
    public List<Torch> extraTorches = new();

    [Tooltip("First Torches : out till Light First Torches is called ( an event , a cut scene ) , then lit for good , like the " +
             "start lit ones ( resets leave them lit , they don't count towards finishing ) . Any set : every other torch starts " +
             "out , whatever its Start Lit says . Empty : each Torch's Start Lit , like before")]
    public List<Torch> firstTorches = new();

    [Range(0, 1), Tooltip("Animate this ( a timeline , a cut scene ) to bring the First Torches in : above 0 they're on , their fire " +
                          "and light growing with it . At 1 ( playing ) they're lit for good , Light First Torches . Once lit : not used")]
    public float firstTorchesLight;

    [Tooltip("Populate Torches : every Torch under these goes into Mandatory / Extra")]
    public Transform mandatoryTorchesParent;
    public Transform extraTorchesParent;

    // every Torch under the two parents into the lists ( in hierarchy order , replaces what was there )
    [EasyButtons.Button("Populate Torches")]
    public void PopulateTorches()
    {
#if UNITY_EDITOR
        Undo.RecordObject( this , "Populate Torches" );
#endif
        if (mandatoryTorchesParent != null) mandatoryTorches = new(mandatoryTorchesParent.GetComponentsInChildren<Torch>(true));
        if (extraTorchesParent != null) extraTorches = new(extraTorchesParent.GetComponentsInChildren<Torch>(true));
        UseTorches();
#if UNITY_EDITOR
        EditorUtility.SetDirty( this );
#endif
        Debug.Log($"[TempleFlames] {name} : populated torches ( {mandatoryTorches.Count} mandatory , {extraTorches.Count} extra )", this);
    }

    // worked out from the two above ( mandatory then extra ) : what everything else here goes by .
    // ( set by hand before there were Torches , turned into them in the editor : UseTorches )
    [HideInInspector] public List<Transform> torches;
    [HideInInspector] public List<GameObject> flames;

    public List<bool> lit;

    // edit mode only , never saved : every torch's fire shows ( and FlameDarkness lights them ) without touching lit .
    // The green button up top ( TempleFlamesEditor ) . Off once the game starts , and left out while the scene saves
    [System.NonSerialized] public bool showAllLit;

    [Tooltip("Edit mode : the shown fires' particles play even when they're not selected")]
    public bool playParticlesInEditMode = true;

    public void SetShowAllLit(bool on)
    {
        showAllLit = on && !Application.isPlaying;
        ApplyFlames();
    }

    [Tooltip("Torches without a Torch only ( a Torch has its own Hit Radius )")]
    public float pickUpRadius;
    [Tooltip("Torches without a Torch only ( a Torch has its own Hit Radius )")]
    public float dropRadius;

    public bool wrenCarryingFlame;

    public GameObject flamePrefab;
    public GameObject wrenOnFire;
    public BirdOnFire birdOnFire; // feathers burn while carrying a flame ( optional )

    public float fireKillSpeed;
    public float fireValue;

    [Tooltip("On till the activity's been completed once , then off for good ( the wind zone keeping you out of the maze )")]
    public List<GameObject> onUntilCompleted = new();

    [Tooltip("Torches go back out as soon as it can be redone ( off : they stay lit till you say yes to redoing it , " +
             "\"think you can do it faster?\" , and it starts )")]
    public bool outWhenRedoable = false;


    // Start is called before the first frame update
    // the ones out there now ( so a crash can put out whatever flame the bird's carrying )
    static readonly List<TempleFlames> active = new();

    // the bird crashed ( Wren.Crash ) : the flame it's carrying goes out
    public static void WrenCrashed()
    {
        foreach (var flames in active)
        {
            if (flames != null && flames.wrenCarryingFlame)
            {
                flames.OnWrenDropFlame();
                if (flames.birdOnFire != null) flames.birdOnFire.PutOut(); // ( straight out, no dying off )
            }
        }
    }

    private void OnEnable()
    {
        active.Add(this);

        if (Application.isPlaying) showAllLit = false;
        editSaveLoaded = false;

#if UNITY_EDITOR
        MakeTorches();

        EditorApplication.update += PlayEditParticles;
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += OnSceneSaving;
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaved += OnSceneSaved;
#endif
        UseTorches();

        //        print("TEMPLE FLAMES ENABLED");

        if (activity == null)
        {
            Debug.LogWarning("[TempleFlames] " + name + " has no activity assigned.", this);
            return;
        }

        // one per flame you have to light ( the start lit ones don't count )
        activity.amountToComplete = FlamesToLight;

        // compass points at the torches while doing it ( mandatory ones , lit show as done ; extras till lit ) ( UpdatePointers )
        activity.activityPointers = mandatoryPointers;
        activity.activityPointersDone = mandatoryDone;
        activity.areaPointers = areaPointers;
        activity.areaPointersDone = areaDone;

        if (activity.completed == false)
        {
            for (int i = 0; i < torches.Count; i++)
            {
                if (IsExtra(i)) continue; // ( extras stay as they are )
                flames[i].SetActive(false);
                lit[i] = false;
            }

            SetStartLit();
        }


        // done, but can be done again : back to the starting state ( only the first flame )
        bool redoable = Application.isPlaying && activity.completed && activity.CanRecompleteNow && outWhenRedoable;

        if (Application.isPlaying && outWhenRedoable)
        {
            activity.onRedoEvent.AddListener(ResetSavedState);
        }

        wasRedoable = redoable;

        if (redoable)
        {
            LoadState(); // ( the extras lit before stay lit )
            ResetSavedState();
        }
        else if (activity.completed == true)
        {
            if (Application.isPlaying) LoadState(); // ( extras : however they were left )

            for (int i = 0; i < torches.Count; i++)
            {
                if (!IsExtra(i)) lit[i] = true;
            }
        }
        else if (Application.isPlaying)
        {
            // flames lit in an earlier play session ( edit mode keeps the scene as authored )
            LoadState();
        }

        // wren shouldn't be on fire to start!
        wrenOnFire.SetActive(false);

        ApplyFlames();
    }

    private void OnDisable()
    {
        active.Remove(this);

#if UNITY_EDITOR
        EditorApplication.update -= PlayEditParticles;
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaving -= OnSceneSaving;
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaved -= OnSceneSaved;
#endif

        if (activity != null)
        {
            activity.onRedoEvent.RemoveListener(ResetSavedState);
        }
    }

    private void ApplyFlames()
    {
        bool showAll = showAllLit && !Application.isPlaying && !savingScene;

        for (int i = 0; i < torches.Count; i++)
        {
            bool show = lit[i] || showAll;
            if (flames[i] != null && flames[i].activeSelf != show) flames[i].SetActive(show); // ( no Fire set : nothing to show )
            if (lit[i]) TorchAt(i)?.WasLit(); // ( lighting it after's a relight )
        }

        UpdatePointers();
    }

    bool savingScene;

#if UNITY_EDITOR
    // show all lit's just for looking : the fires go back to how they really are while the scene saves
    void OnSceneSaving( UnityEngine.SceneManagement.Scene scene , string path )
    {
        PutBackFireScales(); // ( First Torches Light part way : the fires saved at their own size , grown again next frame )
        if ( !showAllLit ) return;
        savingScene = true;
        ApplyFlames();
    }

    void OnSceneSaved( UnityEngine.SceneManagement.Scene scene )
    {
        if ( !savingScene ) return;
        savingScene = false;
        ApplyFlames();
    }

    // edit mode : Unity only plays the selected particle system , so play the shown fires ourselves ( ~30 fps )
    double particlesLastTime;
    readonly List<ParticleSystem> editParticles = new();

    void PlayEditParticles()
    {
        if ( Application.isPlaying || this == null || !isActiveAndEnabled || !playParticlesInEditMode || flames == null ) return;

        double now = EditorApplication.timeSinceStartup;
        if ( now - particlesLastTime < 1 / 30.0 ) return;

        float dt = Mathf.Min( (float)( now - particlesLastTime ) , .1f );
        particlesLastTime = now;

        bool any = false;

        foreach (var fire in flames) {
            if ( fire == null || !fire.activeInHierarchy || IsSelected( fire.transform ) ) continue; // ( selected : Unity plays it )

            fire.GetComponentsInChildren( editParticles );
            foreach (var ps in editParticles) ps.Simulate( dt , false , false , false );
            any |= editParticles.Count > 0;
        }

        if ( any ) UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    static bool IsSelected( Transform t )
    {
        foreach (var s in Selection.transforms) {
            if ( t.IsChildOf( s ) || s.IsChildOf( t ) ) return true;
        }

        return false;
    }
#endif

    // the Torch on torch i , if it has one
    public Torch TorchAt(int i) => torches[i] != null ? torches[i].GetComponent<Torch>() : null;

    // the Mandatory and Extra torches into the lists everything goes by ( torches , flames , extra , start lit , lit )
    void UseTorches()
    {
        if (mandatoryTorches.Count + extraTorches.Count == 0) return; // ( not turned into Torches yet : as set )

        torches.Clear();
        flames.Clear();
        extra.Clear();
        startLit.Clear();

        foreach (var t in mandatoryTorches) if (t != null) AddTorch(t, false); // ( empty slots left out )
        foreach (var t in extraTorches) if (t != null) AddTorch(t, true);

        while (lit.Count < torches.Count) lit.Add(false);
        if (lit.Count > torches.Count) lit.RemoveRange(torches.Count, lit.Count - torches.Count);
    }

    void AddTorch(Torch t, bool isExtra)
    {
        torches.Add(t != null ? t.transform : null);
        flames.Add(t != null ? t.fire : null);
        extra.Add(isExtra);
        startLit.Add(t != null && t.startLit);
    }

#if UNITY_EDITOR
    // set up before there were Torches ( torches + flames by hand ) : a Torch on each , into Mandatory / Extra . Once
    void MakeTorches()
    {
        if ( Application.isPlaying || mandatoryTorches.Count + extraTorches.Count > 0 || torches == null || torches.Count == 0 ) return;

        for ( int i = 0; i < torches.Count; i++ ) {
            if ( torches[i] == null ) continue;

            var torch = torches[i].GetComponent<Torch>();
            if ( torch == null ) torch = Undo.AddComponent<Torch>( torches[i].gameObject );

            if ( torch.fire == null && i < flames.Count ) torch.fire = flames[i];
            torch.startLit = StartsLit( i );
            EditorUtility.SetDirty( torch );

            ( IsExtra( i ) ? extraTorches : mandatoryTorches ).Add( torch );
        }

        EditorUtility.SetDirty( this );
        Debug.Log( $"[TempleFlames] {name} : put a Torch on each torch ( {mandatoryTorches.Count} mandatory , {extraTorches.Count} extra )" , this );
    }
#endif

    // worked out from Mandatory / Extra ( UseTorches ) : which are extras
    [HideInInspector] public List<bool> extra = new();

    bool IsExtra(int i) => extra != null && i < extra.Count && extra[i];

    // the compass's lists : the mandatory torches ( lit ones done ) , and the extras that aren't lit yet
    readonly List<Transform> mandatoryPointers = new();
    readonly List<bool> mandatoryDone = new();

    void UpdatePointers()
    {
        mandatoryPointers.Clear();
        mandatoryDone.Clear();

        for (int i = 0; i < torches.Count; i++)
        {
            if (IsExtra(i) && (lit[i] || !MandatoryAllLit)) continue; // ( extras only once the mandatory ones are lit , till they're lit )
            mandatoryPointers.Add(torches[i]);
            mandatoryDone.Add(lit[i]);
        }

        // in the area , not doing it : the mandatory ones till they're all lit , then the extras that can be lit
        // ( lit without starting it ) . The main point of interest gets its own restart pointer then ( Activity )
        areaPointers.Clear();
        areaDone.Clear();

        bool mandatoryDoneAll = MandatoryAllLit;

        for (int i = 0; i < torches.Count; i++)
        {
            bool show = IsExtra(i) ? mandatoryDoneAll && lightWithoutStarting && !lit[i] : !mandatoryDoneAll;
            if (!show) continue;

            areaPointers.Add(torches[i]);
            areaDone.Add(lit[i]);
        }
    }

    readonly List<Transform> areaPointers = new();
    readonly List<bool>      areaDone     = new();

    bool MandatoryAllLit
    {
        get
        {
            for (int i = 0; i < lit.Count; i++)
            {
                if (!IsExtra(i) && !lit[i]) return false;
            }

            return true;
        }
    }

    // the mandatory ones lit, that didn't start lit : how far through it is
    int LitToComplete
    {
        get
        {
            int n = 0;

            for (int i = 0; i < lit.Count; i++)
            {
                if (lit[i] && !IsExtra(i) && !StartsLit(i)) n++;
            }

            return n;
        }
    }

    public Transform debugWren;

    public Transform testTransform;

    public AnimationCurve fireScaleCurve;
    public float fireScaleMultiplier;

    bool wasDoingActivity;
    bool wasRedoable; // done and ready to do again ( last frame )

    // Update is called once per frame
    private static readonly PerfSampler s_perfUpdate = Perf.Sampler("TempleFlames.Update", "World");
    private void Update()
    {
        using var _perf = s_perfUpdate.Auto();

        // first frame in play ( the save's loaded , everything else is on ) : set for where it's at
        if (Application.isPlaying && !setOnStart)
        {
            setOnStart = true;
            SetForAllLit();
        }

        if (Application.isPlaying) AnimateFirstTorches();

        // edit mode : the start lit torches lit , the rest out ( so the scene , and FlameDarkness , show how it
        // starts ) . With a Debug Wren to test lighting with , the start lit ones stay lit and the rest are up to it
        if (!Application.isPlaying)
        {
            UseTorches();

            for (int i = 0; i < lit.Count; i++)
            {
                if (debugWren == null || StartsLit(i)) lit[i] = StartsLit(i);
            }

            // the save : every frame ( buttons , play leaving a new one ) . With a Debug Wren just once , then it's up to it
            if (editShowsSave && (debugWren == null || !editSaveLoaded))
            {
                LoadEditState();
                editSaveLoaded = true;
            }

            AnimateFirstTorches();
            ApplyFlames();
            editLitShown = lit.ToArray(); // ( what's showing : a change from this in the inspector gets saved , OnValidate )

            if (debugWren == null) return;
        }


        if (God.wren == null)
        {
            testTransform = debugWren;
        }
        else
        {
            testTransform = God.wren.transform;
        }

        // lit torches crackle whenever we're near, activity or not
        TorchCrackles();

        // the activity just started : it resets its own progress then ( ResetPercentages ), so the torches
        // go back to the start with it, only the first lit. Otherwise torches still lit from before ( a reset
        // while playing, the save loading after we did ) leave nothing to light
        // ( started by lighting a torch midway doesn't come through here : OnLightTorch sets wasDoingActivity )
        if (Application.isPlaying && activity != null)
        {
            if (activity.doingActivity && !wasDoingActivity)
            {
                ResetSavedState();
            }

            // stopped doing it ( quit, failed, done ) : the flame goes out
            if (!activity.doingActivity && wasDoingActivity && wrenCarryingFlame)
            {
                OnWrenDropFlame();
            }

            wasDoingActivity = activity.doingActivity;

            // just became doable again ( its cooldown's up ) : the torches go back out to how it starts, right away
            // ( not only once it's started again )
            bool redoable = activity.completed && activity.CanRecompleteNow && !activity.doingActivity && outWhenRedoable;
            if (redoable && !wasRedoable) ResetSavedState();
            wasRedoable = redoable;

            // done once ( stays done through redos ) : the wind zone blocking the maze goes away
            foreach (var go in onUntilCompleted)
            {
                if (go != null && go.activeSelf == activity.completed) go.SetActive(!activity.completed);
            }
        }

        // only while doing the activity, or ( lightWithoutStarting ) any time it could start ( edit mode still works for testing ).
        // Not through the complete slides : the fire goes out then ( it's still "doing" it ) . After them it can be
        // carried again , to light the extras ( the mandatory ones are all lit )
        if (Application.isPlaying && activity != null &&
             ((activity.currentlyComplete && activity.doingActivity) || (!activity.doingActivity && !CanStartByLighting)))
        {
            if (wrenCarryingFlame)
            {
                OnWrenDropFlame();
            }

            return;
        }


        for (int i = 0; i < torches.Count; i++)
        {
            if (!wrenCarryingFlame)
            {
                if (lit[i] == true)
                {
                    if (Vector3.Distance(TorchCenter(i), testTransform.position) < PickUpRadius(i))
                    {
                        OnWrenPickUpFlame(i);
                    }
                }
            }
            else
            {
                // Relight anyway!
                if (lit[i] == true)
                {
                    if (Vector3.Distance(TorchCenter(i), testTransform.position) < PickUpRadius(i))
                    {
                        OnWrenPickUpFlame(i);
                    }
                }

                if (lit[i] == false)
                {
                    if (Vector3.Distance(TorchCenter(i), testTransform.position) < DropRadius(i))
                    {
                        OnLightTorch(i);
                    }
                }


            }
        }


        if (wrenCarryingFlame)
        {
            wrenOnFire.transform.position = testTransform.position;

            wrenOnFire.transform.localScale = Vector3.one * fireScaleCurve.Evaluate(1 - fireValue) * fireScaleMultiplier;

            if (!PauseAndLookAt.anyLooking) fireValue -= fireKillSpeed; // ( not while we're paused looking at something )

            // feathers burn less as the flame runs out
            if (birdOnFire != null)
            {
                birdOnFire.fireAmount = Mathf.Clamp01(fireValue);
            }


            if (fireValue <= 0)
            {
                OnWrenDropFlame();
            }

        }

    }

    // how close to light it / take its flame : its Torch's Hit Radius , else Pick Up / Drop Radius times the torch's size
    float PickUpRadius(int i)
    {
        var torch = TorchAt(i);
        return torch != null ? torch.hitRadius : pickUpRadius * TorchScale(i);
    }

    float DropRadius(int i)
    {
        var torch = TorchAt(i);
        return torch != null ? torch.hitRadius : dropRadius * TorchScale(i);
    }

    // radii are centered on the torch's flame and scale with the torch
    public Vector3 TorchCenter(int i)
    {
        return i < flames.Count && flames[i] != null ? flames[i].transform.position : torches[i].position;
    }

    public float TorchScale(int i)
    {
        var s = torches[i].lossyScale;
        return Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
    }

    public int totalLitTorches = 0;

    // the start state : which torches are already lit when it starts ( same order as torches ) : each Torch's Start Lit
    // ( UseTorches ) . Empty = just the first one, like it always was
    [HideInInspector] public List<bool> startLit = new();

    bool StartsLit(int i)
    {
        if (UsesFirstTorches) return FirstTorchesLit && IsFirst(i);
        return startLit != null && startLit.Count > 0 ? i < startLit.Count && startLit[i] : i == 0;
    }

    // First Torches set : those ( lit or not yet ) are the ones you don't light yourself
    int StartLitTorches
    {
        get
        {
            int n = 0;

            for (int i = 0; i < lit.Count; i++)
            {
                if (IsExtra(i)) continue;
                if (UsesFirstTorches ? IsFirst(i) : StartsLit(i)) n++;
            }

            return n;
        }
    }

    bool UsesFirstTorches => firstTorches != null && firstTorches.Count > 0;

    bool IsFirst(int i) => UsesFirstTorches && i < torches.Count && torches[i] != null && firstTorches.Contains(TorchAt(i));

    // Light First Torches has been called ( saved : stays lit after , through resets )
    string SaveKeyFirstLit => $"temple_flames_first_lit_{uniqueFlamesID}";
    [System.NonSerialized] bool firstLitNoSave; // ( no ID to save under )

    public bool FirstTorchesLit => string.IsNullOrEmpty(uniqueFlamesID) ? firstLitNoSave : PlayerPrefs.GetInt(SaveKeyFirstLit, 0) == 1;

    // how lit torch i is ( 0 - 1 , FlameDarkness ) : the First Torches while First Torches Light brings them in , the rest 1
    public float TorchLight(int i) => IsFirst(i) && !FirstTorchesLit ? firstTorchesLight : 1;

    // First Torches Light : on above 0 , the fires grown with it , lit for good at 1 ( playing )
    readonly Dictionary<GameObject, Vector3> fireScales = new(); // ( the fires' own scales )

    void AnimateFirstTorches()
    {
        if (!UsesFirstTorches) return;

        if (FirstTorchesLit)
        {
            PutBackFireScales();
            return;
        }

        if (Application.isPlaying && firstTorchesLight >= 1)
        {
            PutBackFireScales();
            LightFirstTorches();
            return;
        }

        bool on = firstTorchesLight > 0;
        bool changed = false;

        for (int i = 0; i < lit.Count; i++)
        {
            if (!IsFirst(i)) continue;

            if (lit[i] != on)
            {
                lit[i] = on;
                changed = true;
            }

            var fire = flames[i];
            if (fire == null) continue;
            if (!fireScales.ContainsKey(fire)) fireScales[fire] = fire.transform.localScale;
            fire.transform.localScale = fireScales[fire] * Mathf.Max(firstTorchesLight, .001f);
        }

        if (changed && Application.isPlaying) ApplyFlames();
    }

    void PutBackFireScales()
    {
        foreach (var kv in fireScales)
        {
            if (kv.Key != null) kv.Key.transform.localScale = kv.Value;
        }

        fireScales.Clear();
    }

    // the First Torches on , for good ( call it from an event / a cut scene / the activity starting )
    [EasyButtons.Button("Light First Torches")]
    public void LightFirstTorches() => SetFirstTorchesLit(true);

    // ( testing : back out , like it's never been called )
    [EasyButtons.Button("Put Out First Torches")]
    public void PutOutFirstTorches() => SetFirstTorchesLit(false);

    void SetFirstTorchesLit(bool on)
    {
        UseTorches();

        if (string.IsNullOrEmpty(uniqueFlamesID)) firstLitNoSave = on;
        else
        {
            PlayerPrefs.SetInt(SaveKeyFirstLit, on ? 1 : 0);
            PlayerPrefs.Save();
        }

        for (int i = 0; i < lit.Count; i++)
        {
            if (IsFirst(i)) lit[i] = on;
        }

        SaveState();
        ApplyFlames();

#if UNITY_EDITOR
        EditorApplication.QueuePlayerLoopUpdate(); // ( FlameDarkness picks it up )
        SceneView.RepaintAll();
#endif
    }

    // the start lit ones on ( on top of whatever's lit already )
    void SetStartLit()
    {
        for (int i = 0; i < lit.Count; i++)
        {
            if (StartsLit(i)) lit[i] = true;
        }
    }

    // only the ones that didn't start lit count towards completing it
    private int FlamesToLight => Mathf.Max(1, lit.Count - StartLitTorches - ExtraTorches);

    int ExtraTorches
    {
        get
        {
            int n = 0;

            for (int i = 0; i < lit.Count; i++)
            {
                if (IsExtra(i)) n++;
            }

            return n;
        }
    }

    [Tooltip("Played at the torch's flame when you light it ( optional )")]
    public ParticleSystem successParticles;

    [Tooltip("Can pick up / light torches without having started the activity ( no slides ) : lighting one starts it, " +
              "partway through, showing how many are left")]
    public bool lightWithoutStarting = true;

    // not doing it, but could jump in by lighting one : not mid slides, not doing some other activity
    bool CanStartByLighting => lightWithoutStarting && !activity.inSlide &&
                               (God.state.currentlyActiveActivity == null || God.state.currentlyActiveActivity == activity);

    public void OnLightTorch(int i)
    {
        // lit one without starting it : start it now, from here ( not the start-of-activity reset ) . Extras don't start it
        if (Application.isPlaying && activity != null && !activity.doingActivity && !IsExtra(i))
        {
            activity.StartMidway();
            wasDoingActivity = activity.doingActivity;
        }

        PlayCrackleBurst();

        if (successParticles != null)
        {
            successParticles.transform.position = TorchCenter(i);
            successParticles.Play();
        }

        lit[i] = true;
        flames[i].SetActive(true);

        if (Application.isPlaying) TorchAt(i)?.OnLit(); // its On Light / On Relight

        totalLitTorches = 0;

        for (int j = 0; j < lit.Count; j++)
        {

            if (lit[j] == true)
            {
                totalLitTorches++;
            }

        }


        // the start lit torches ( and extras ) don't count towards completing the activity, only the mandatory ones you light
        if (activity != null && !IsExtra(i))
        {
            activity.amountToComplete = FlamesToLight;
            activity.SetCompleteAmount(LitToComplete);
        }

        UpdatePointers();
        SaveState();

        // that was the last extra : the end cut scene ( FlameDarkness clears by itself )
        if (Application.isPlaying && IsExtra(i) && AllExtrasLit)
        {
            onAllExtrasLit.Invoke();
        }
    }

    [Tooltip("Lit the last extra torch ( the bottom ones ) : hook up the end cut scene here ( a PauseAndLookAt's Begin ) . " +
             "FlameDarkness clears by itself")]
    public UnityEngine.Events.UnityEvent onAllExtrasLit;

    // how things are set for where it's at : on starting play ( once the save's loaded ) , and the buttons below .
    // e.g. the end cut scene's Set To Start State / Set To End State ( Editor And Runtime for the buttons in edit mode )
    [Tooltip("Not all the extras lit yet ( starting play , Clear All Extras ) : e.g. the end cut scene's Set To Start State")]
    public UnityEngine.Events.UnityEvent setWhenNotAllLit;
    [Tooltip("All the extras lit ( starting play with them done , Light All Extras in edit mode ) : e.g. the end cut scene's Set To End State")]
    public UnityEngine.Events.UnityEvent setWhenAllLit;

    bool setOnStart;

    public void SetForAllLit()
    {
        if (AllExtrasLit) setWhenAllLit.Invoke();
        else setWhenNotAllLit.Invoke();
    }

    // testing : light / put out a whole set , saved too ( edit mode shows the save , play loads it ) . The start lit
    // ones stay lit . Lighting the last extras in play plays the end cut scene ( On All Extras Lit )
    [EasyButtons.Button("Light All Extras")]
    public void LightAllExtras() => SetAll(true, true);

    [EasyButtons.Button("Clear All Extras")]
    public void ClearAllExtras() => SetAll(true, false);

    [EasyButtons.Button("Light All Mandatory")]
    public void LightAllMandatory() => SetAll(false, true);

    [EasyButtons.Button("Clear All Mandatory")]
    public void ClearAllMandatory() => SetAll(false, false);

    // one torch ( the state presets window ) : saved . The start lit ones stay lit
    public void SetLit(int i, bool on)
    {
        UseTorches();
        if (i < 0 || i >= lit.Count) return;

        bool extrasWereLit = AllExtrasLit;
        lit[i] = on || StartsLit(i);
        SaveState();
        ApplyFlames();

        if (AllExtrasLit != extrasWereLit) SetForAllLit();

#if UNITY_EDITOR
        EditorApplication.QueuePlayerLoopUpdate();
        SceneView.RepaintAll();
#endif
    }

    void SetAll(bool extras, bool on)
    {
        UseTorches();
        bool extrasWereLit = AllExtrasLit;

        for (int i = 0; i < lit.Count; i++)
        {
            if (IsExtra(i) == extras) lit[i] = on;
        }

        SetStartLit();

        if (!string.IsNullOrEmpty(uniqueFlamesID))
        {
            PlayerPrefsX.SetBoolArray(SaveKeyLit, lit.ToArray());
            PlayerPrefs.Save();
        }

        ApplyFlames();

        // lit the last ones in play : the cut scene ( it ends on its end values ) . Anything else that changed : set
        if (Application.isPlaying && extras && on && !extrasWereLit && AllExtrasLit) onAllExtrasLit.Invoke();
        else if (AllExtrasLit != extrasWereLit) SetForAllLit();

#if UNITY_EDITOR
        EditorApplication.QueuePlayerLoopUpdate(); // ( FlameDarkness picks it up )
        SceneView.RepaintAll();
#endif
    }

    // every extra torch lit ( and there are some )
    public bool AllExtrasLit
    {
        get
        {
            bool any = false;

            for (int i = 0; i < lit.Count; i++)
            {
                if (!IsExtra(i)) continue;
                if (!lit[i]) return false;
                any = true;
            }

            return any;
        }
    }

    /*
        Sound : crackle grains through the granular synth ( its AudioSource should be 2D, we pan ourselves )
    */

    [Header("Sound")]
    public GranularSynth crackleSynth;
    public int crackleClip = 0; // index of the torch crackle in the synth's clips

    public float pickUpGrainLength = .5f;
    public Vector2 pickUpPitchRange = new(.8f, 1.2f);
    public float pickUpGrainLoudness = 3;

    public float torchGrainLength = 2;
    public float torchGrainOverlap = .5f; // next grain starts this far through the last one, so they fade into each other
    public float torchHearRadius = 30;  // scales with the torch, like the pick up / drop radius
    public float torchGrainLoudness = 1.8f;

    public float onFireGrainLoudness = 2.4f; // crackle while carrying, fades with the flame

    // on fire : lots of little grains from all over the crackle ( not long ones that sound like a loop )
    public Vector2 onFireGrainLength = new(.08f, .3f);  // each grain somewhere between these ( seconds )
    public float onFireGrainsPerSecond = 14;                // more = denser crackle
    public Vector2 onFirePitchRange = new(.85f, 1.2f);
    [Range(0, 1)]
    public float onFirePanSpread = .3f;               // each grain a bit left or right of the middle

    [Tooltip("Everything above ( pick up, torches, on fire ) times this")]
    public float crackleLoudness = 8;

    float[] nextTorchGrainTime = new float[0];
    float nextOnFireGrainTime;

    // the very start of the crackle, short, random pitch ( picking up / lighting a torch )
    void PlayCrackleBurst()
    {
        if (Application.isPlaying && crackleSynth != null)
        {
            crackleSynth.NewGrain(pickUpGrainLength, Random.Range(pickUpPitchRange.x, pickUpPitchRange.y),
                pickUpGrainLoudness * crackleLoudness, 0, crackleClip, .5f);
        }
    }

    void TorchCrackles()
    {
        if (!Application.isPlaying || crackleSynth == null || testTransform == null)
        {
            return;
        }

        // we're on fire : little grains from random spots in the crackle, random length / pitch / side, at
        // uneven times ( so nothing repeats ), quieter as the flame runs out
        if (wrenCarryingFlame && Time.time >= nextOnFireGrainTime)
        {
            crackleSynth.NewGrain(Random.Range(onFireGrainLength.x, onFireGrainLength.y),
                Random.Range(onFirePitchRange.x, onFirePitchRange.y),
                onFireGrainLoudness * crackleLoudness * Mathf.Clamp01(fireValue),
                Random.value, crackleClip, .5f + Random.Range(-.5f, .5f) * onFirePanSpread);

            nextOnFireGrainTime = Time.time + Random.Range(.5f, 1.5f) / Mathf.Max(onFireGrainsPerSecond, .1f);
        }

        if (nextTorchGrainTime.Length != torches.Count)
        {
            nextTorchGrainTime = new float[torches.Count];
        }

        var cam = God.camera != null ? God.camera.transform : testTransform;

        for (int i = 0; i < torches.Count; i++)
        {
            if (!lit[i] || torches[i] == null || Time.time < nextTorchGrainTime[i])
            {
                continue;
            }

            Vector3 toTorch = TorchCenter(i) - testTransform.position;
            float closeness = 1 - toTorch.magnitude / (torchHearRadius * TorchScale(i));

            if (closeness <= 0)
            {
                continue;
            }

            // louder up close, panned to the side it's on
            float pan = .5f + .5f * Vector3.Dot(cam.right, toTorch.normalized);

            crackleSynth.NewGrain(torchGrainLength, 1, torchGrainLoudness * crackleLoudness * closeness * closeness,
                Random.value, crackleClip, pan);

            nextTorchGrainTime[i] = Time.time + torchGrainLength * torchGrainOverlap;
        }
    }

    public void OnWrenPickUpFlame(int i)
    {
        // first picked up ( not re-lighting while already carrying )
        if (!wrenCarryingFlame)
        {
            PlayCrackleBurst();
        }

        wrenCarryingFlame = true;
        wrenOnFire.SetActive(true);
        fireValue = 1;

        if (birdOnFire != null)
        {
            birdOnFire.fireAmount = 1;
        }
    }

    public void OnWrenDropFlame()
    {
        wrenCarryingFlame = false;
        wrenOnFire.SetActive(false);
        fireValue = 0;

        if (birdOnFire != null)
        {
            birdOnFire.fireAmount = 0;
        }
    }


    /*
        Persistence : which torches are lit, saved across play sessions ( same as shards )
    */

    // ( edit mode too : changed there , lit with the Debug Wren , the buttons )
    private void SaveState()
    {
        if (string.IsNullOrEmpty(uniqueFlamesID))
        {
            return;
        }

        PlayerPrefsX.SetBoolArray(SaveKeyLit, lit.ToArray());
        PlayerPrefs.Save();
    }

    [Tooltip("Edit mode : the torches lit like they'll be when you press play ( the save ) . Off : just the start lit ones")]
    public bool editShowsSave = true;

    [System.NonSerialized] bool editSaveLoaded; // ( with a Debug Wren : loaded once , each time it's enabled )
    [System.NonSerialized] bool[] editLitShown; // edit mode : lit as it was last shown

    // edit mode : what play will load ( the saved torches , all the mandatory ones once it's been done ) .
    // The activity hasn't loaded its save in edit mode , so its times completed is read straight from it
    void LoadEditState()
    {
        LoadState();

        if (activity == null || string.IsNullOrEmpty(activity.uniqueID)) return; // ( no ID : never saved , and GetFullName would make one )

        bool done = PlayerPrefs.GetInt("Activity_" + activity.GetFullName() + "_NumTimesCompleted", 0) > 0;
        if (!done) return;

        for (int i = 0; i < lit.Count; i++)
        {
            if (!IsExtra(i)) lit[i] = true;
        }
    }

    private void LoadState()
    {
        if (string.IsNullOrEmpty(uniqueFlamesID) || !PlayerPrefs.HasKey(SaveKeyLit))
        {
            return;
        }

        bool[] saved = PlayerPrefsX.GetBoolArray(SaveKeyLit);

        // torches added / removed since it was saved : start fresh
        if (saved.Length != lit.Count)
        {
            return;
        }

        for (int i = 0; i < lit.Count; i++)
        {
            lit[i] = saved[i];
        }

        SetStartLit();

        totalLitTorches = 0;

        foreach (bool l in lit)
        {
            if (l)
            {
                totalLitTorches++;
            }
        }
    }

    public void ResetSavedState()
    {
        for (int i = 0; i < lit.Count; i++)
        {
            if (!IsExtra(i)) lit[i] = false; // ( extras stay lit )
        }

        SetStartLit();

        totalLitTorches = 0;
        foreach (bool l in lit)
        {
            if (l) totalLitTorches++;
        }

        SaveState();
        ApplyFlames();
    }

    public void CompleteSavedState()
    {
        for (int i = 0; i < lit.Count; i++)
        {
            if (!IsExtra(i)) lit[i] = true; // ( extras : as they are )
        }

        totalLitTorches = 0;
        foreach (bool l in lit)
        {
            if (l) totalLitTorches++;
        }

        SaveState();
        ApplyFlames();
    }

    public void ClearSavedState()
    {
        if (string.IsNullOrEmpty(uniqueFlamesID))
        {
            return;
        }

        PlayerPrefs.DeleteKey(SaveKeyLit);
        PlayerPrefs.DeleteKey(SaveKeyFirstLit);
        PlayerPrefs.Save();
    }

#if UNITY_EDITOR
    // pick up ( orange ) and drop ( cyan ) radius around each torch
    private void OnDrawGizmos()
    {
        if ( torches == null ) {
            return;
        }

        for ( int i = 0; i < torches.Count; i++ ) {
            if ( torches[i] == null || TorchAt( i ) != null ) { // ( a Torch draws its own )
                continue;
            }

            Gizmos.color = new Color( 1 , .5f , 0 );
            Gizmos.DrawWireSphere( TorchCenter( i ) , PickUpRadius( i ) );

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere( TorchCenter( i ) , DropRadius( i ) );
        }
    }

    private void OnValidate()
    {
        // edit mode : lit changed in the inspector ( not loading , that's not what's showing yet ) : saved
        if (!Application.isPlaying && editLitShown != null && editLitShown.Length == lit.Count)
        {
            for (int i = 0; i < lit.Count; i++)
            {
                if (lit[i] == editLitShown[i]) continue;
                SaveState();
                editLitShown = lit.ToArray();
                break;
            }
        }

        EnsureUniqueID();
        UseTorches(); // ( changed in the inspector : the gizmos , FlameDarkness see it now )
    }

    private void EnsureUniqueID()
    {
        if ( Application.isPlaying ) {
            return;
        }

        bool needsNewId = string.IsNullOrEmpty( uniqueFlamesID ) || HasDuplicateID( uniqueFlamesID );

        if ( needsNewId ) {
            uniqueFlamesID = System.Guid.NewGuid().ToString();
            EditorUtility.SetDirty( this );
        }
    }

    private bool HasDuplicateID( string id )
    {
        int count = 0;

        foreach (var flames in Resources.FindObjectsOfTypeAll<TempleFlames>()) {
            if ( EditorUtility.IsPersistent( flames ) ) {
                continue;
            } // skip prefab assets

            if ( flames.uniqueFlamesID == id ) {
                count++;

                if ( count > 1 ) {
                    return true;
                }
            }
        }

        return false;
    }
#endif
}
