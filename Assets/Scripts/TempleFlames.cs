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

    [Header( "Persistence" )]
    [SerializeField]
    private string uniqueFlamesID;

    private string SaveKeyLit => $"temple_flames_lit_{uniqueFlamesID}";

    /*
        The torches ( each with a Torch : its fire , start lit , light radius , events )
            Mandatory : lighting all of them finishes it . Resets put them back out ( but the start lit ones )
            Extra     : can be lit , don't count , resets leave them as they are
    */
    [Header( "Torches" )]
    public List<Torch> mandatoryTorches = new();
    public List<Torch> extraTorches     = new();

    [Tooltip( "Populate Torches : every Torch under these goes into Mandatory / Extra" )]
    public Transform mandatoryTorchesParent;
    public Transform extraTorchesParent;

    // every Torch under the two parents into the lists ( in hierarchy order , replaces what was there )
    [EasyButtons.Button( "Populate Torches" )]
    public void PopulateTorches()
    {
#if UNITY_EDITOR
        Undo.RecordObject( this , "Populate Torches" );
#endif
        if ( mandatoryTorchesParent != null ) mandatoryTorches = new( mandatoryTorchesParent.GetComponentsInChildren<Torch>( true ) );
        if ( extraTorchesParent != null ) extraTorches = new( extraTorchesParent.GetComponentsInChildren<Torch>( true ) );
        UseTorches();
#if UNITY_EDITOR
        EditorUtility.SetDirty( this );
#endif
        Debug.Log( $"[TempleFlames] {name} : populated torches ( {mandatoryTorches.Count} mandatory , {extraTorches.Count} extra )" , this );
    }

    // worked out from the two above ( mandatory then extra ) : what everything else here goes by .
    // ( set by hand before there were Torches , turned into them in the editor : UseTorches )
    [HideInInspector] public List<Transform>  torches;
    [HideInInspector] public List<GameObject> flames;

    public List<bool> lit;

    // edit mode only , never saved : every torch's fire shows ( and FlameDarkness lights them ) without touching lit .
    // The green button up top ( TempleFlamesEditor ) . Off once the game starts , and left out while the scene saves
    [System.NonSerialized] public bool showAllLit;

    [Tooltip( "Edit mode : the shown fires' particles play even when they're not selected" )]
    public bool playParticlesInEditMode = true;

    public void SetShowAllLit( bool on )
    {
        showAllLit = on && !Application.isPlaying;
        ApplyFlames();
    }

    [Tooltip( "Torches without a Torch only ( a Torch has its own Hit Radius )" )]
    public float pickUpRadius;
    [Tooltip( "Torches without a Torch only ( a Torch has its own Hit Radius )" )]
    public float dropRadius;

    public bool wrenCarryingFlame;

    public GameObject flamePrefab;
    public GameObject wrenOnFire;
    public BirdOnFire birdOnFire; // feathers burn while carrying a flame ( optional )

    public float fireKillSpeed;
    public float fireValue;


    // Start is called before the first frame update
    // the ones out there now ( so a crash can put out whatever flame the bird's carrying )
    static readonly List<TempleFlames> active = new();

    // the bird crashed ( Wren.Crash ) : the flame it's carrying goes out
    public static void WrenCrashed()
    {
        foreach (var flames in active) {
            if ( flames != null && flames.wrenCarryingFlame ) {
                flames.OnWrenDropFlame();
                if ( flames.birdOnFire != null ) flames.birdOnFire.PutOut(); // ( straight out, no dying off )
            }
        }
    }

    private void OnEnable()
    {
        active.Add( this );

        if ( Application.isPlaying ) showAllLit = false;

#if UNITY_EDITOR
        MakeTorches();

        EditorApplication.update += PlayEditParticles;
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += OnSceneSaving;
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaved += OnSceneSaved;
#endif
        UseTorches();

        //        print("TEMPLE FLAMES ENABLED");

        if ( activity == null ) {
            Debug.LogWarning( "[TempleFlames] " + name + " has no activity assigned." , this );
            return;
        }

        // one per flame you have to light ( the start lit ones don't count )
        activity.amountToComplete = FlamesToLight;

        // compass points at the torches while doing it ( mandatory ones , lit show as done ; extras till lit ) ( UpdatePointers )
        activity.activityPointers = mandatoryPointers;
        activity.activityPointersDone = mandatoryDone;

        if ( activity.completed == false ) {
            for ( int i = 0; i < torches.Count; i++ ) {
                if ( IsExtra( i ) ) continue; // ( extras stay as they are )
                flames[i].SetActive( false );
                lit[i] = false;
            }

            SetStartLit();
        }


        // done, but can be done again : back to the starting state ( only the first flame )
        bool redoable = Application.isPlaying && activity.completed && activity.CanRecompleteNow;

        if ( Application.isPlaying ) {
            activity.onRedoEvent.AddListener( ResetSavedState );
        }

        wasRedoable = redoable;

        if ( redoable ) {
            LoadState(); // ( the extras lit before stay lit )
            ResetSavedState();
        } else if ( activity.completed == true ) {
            if ( Application.isPlaying ) LoadState(); // ( extras : however they were left )

            for ( int i = 0; i < torches.Count; i++ ) {
                if ( !IsExtra( i ) ) lit[i] = true;
            }
        } else if ( Application.isPlaying ) {
            // flames lit in an earlier play session ( edit mode keeps the scene as authored )
            LoadState();
        }

        // wren shouldn't be on fire to start!
        wrenOnFire.SetActive( false );

        ApplyFlames();
    }

    private void OnDisable()
    {
        active.Remove( this );

#if UNITY_EDITOR
        EditorApplication.update -= PlayEditParticles;
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaving -= OnSceneSaving;
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaved -= OnSceneSaved;
#endif

        if ( activity != null ) {
            activity.onRedoEvent.RemoveListener( ResetSavedState );
        }
    }

    private void ApplyFlames()
    {
        bool showAll = showAllLit && !Application.isPlaying && !savingScene;

        for ( int i = 0; i < torches.Count; i++ ) {
            bool show = lit[i] || showAll;
            if ( flames[i] != null && flames[i].activeSelf != show ) flames[i].SetActive( show ); // ( no Fire set : nothing to show )
            if ( lit[i] ) TorchAt( i )?.WasLit(); // ( lighting it after's a relight )
        }

        UpdatePointers();
    }

    bool savingScene;

#if UNITY_EDITOR
    // show all lit's just for looking : the fires go back to how they really are while the scene saves
    void OnSceneSaving( UnityEngine.SceneManagement.Scene scene , string path )
    {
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
    public Torch TorchAt( int i ) => torches[i] != null ? torches[i].GetComponent<Torch>() : null;

    // the Mandatory and Extra torches into the lists everything goes by ( torches , flames , extra , start lit , lit )
    void UseTorches()
    {
        if ( mandatoryTorches.Count + extraTorches.Count == 0 ) return; // ( not turned into Torches yet : as set )

        torches.Clear();
        flames.Clear();
        extra.Clear();
        startLit.Clear();

        foreach (var t in mandatoryTorches) AddTorch( t , false );
        foreach (var t in extraTorches) AddTorch( t , true );

        while (lit.Count < torches.Count) lit.Add( false );
        if ( lit.Count > torches.Count ) lit.RemoveRange( torches.Count , lit.Count - torches.Count );
    }

    void AddTorch( Torch t , bool isExtra )
    {
        torches.Add( t != null ? t.transform : null );
        flames.Add( t != null ? t.fire : null );
        extra.Add( isExtra );
        startLit.Add( t != null && t.startLit );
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

    bool IsExtra( int i ) => extra != null && i < extra.Count && extra[i];

    // the compass's lists : the mandatory torches ( lit ones done ) , and the extras that aren't lit yet
    readonly List<Transform> mandatoryPointers = new();
    readonly List<bool>      mandatoryDone     = new();

    void UpdatePointers()
    {
        mandatoryPointers.Clear();
        mandatoryDone.Clear();

        for ( int i = 0; i < torches.Count; i++ ) {
            if ( IsExtra( i ) && lit[i] ) continue; // ( extras only till they're lit )
            mandatoryPointers.Add( torches[i] );
            mandatoryDone.Add( lit[i] );
        }
    }

    // the mandatory ones lit, that didn't start lit : how far through it is
    int LitToComplete
    {
        get
        {
            int n = 0;

            for ( int i = 0; i < lit.Count; i++ ) {
                if ( lit[i] && !IsExtra( i ) && !StartsLit( i ) ) n++;
            }

            return n;
        }
    }

    public Transform debugWren;

    public Transform testTransform;

    public AnimationCurve fireScaleCurve;
    public float          fireScaleMultiplier;

    bool wasDoingActivity;
    bool wasRedoable; // done and ready to do again ( last frame )

    // Update is called once per frame
    private static readonly PerfSampler s_perfUpdate = Perf.Sampler( "TempleFlames.Update" , "World" );
    private void Update()
    {
        using var _perf = s_perfUpdate.Auto();

        // edit mode : the start lit torches lit , the rest out ( so the scene , and FlameDarkness , show how it
        // starts ) . With a Debug Wren to test lighting with , the start lit ones stay lit and the rest are up to it
        if ( !Application.isPlaying ) {
            UseTorches();

            for ( int i = 0; i < lit.Count; i++ ) {
                if ( debugWren == null || StartsLit( i ) ) lit[i] = StartsLit( i );
            }

            ApplyFlames();

            if ( debugWren == null ) return;
        }


        if ( God.wren == null ) {
            testTransform = debugWren;
        } else {
            testTransform = God.wren.transform;
        }

        // lit torches crackle whenever we're near, activity or not
        TorchCrackles();

        // the activity just started : it resets its own progress then ( ResetPercentages ), so the torches
        // go back to the start with it, only the first lit. Otherwise torches still lit from before ( a reset
        // while playing, the save loading after we did ) leave nothing to light
        // ( started by lighting a torch midway doesn't come through here : OnLightTorch sets wasDoingActivity )
        if ( Application.isPlaying && activity != null ) {
            if ( activity.doingActivity && !wasDoingActivity ) {
                ResetSavedState();
            }

            // stopped doing it ( quit, failed, done ) : the flame goes out
            if ( !activity.doingActivity && wasDoingActivity && wrenCarryingFlame ) {
                OnWrenDropFlame();
            }

            wasDoingActivity = activity.doingActivity;

            // just became doable again ( its cooldown's up ) : the torches go back out to how it starts, right away
            // ( not only once it's started again )
            bool redoable = activity.completed && activity.CanRecompleteNow && !activity.doingActivity;
            if ( redoable && !wasRedoable ) ResetSavedState();
            wasRedoable = redoable;
        }

        // only while doing the activity, or ( lightWithoutStarting ) any time it could start ( edit mode still works for testing ).
        // Not once it's complete : the fire goes out then ( it's still "doing" it through the complete slides )
        if ( Application.isPlaying && activity != null &&
             ( activity.currentlyComplete || ( !activity.doingActivity && !CanStartByLighting ) ) ) {
            if ( wrenCarryingFlame ) {
                OnWrenDropFlame();
            }

            return;
        }


        for ( int i = 0; i < torches.Count; i++ ) {
            if ( !wrenCarryingFlame ) {
                if ( lit[i] == true ) {
                    if ( Vector3.Distance( TorchCenter( i ) , testTransform.position ) < PickUpRadius( i ) ) {
                        OnWrenPickUpFlame( i );
                    }
                }
            } else {
                // Relight anyway!
                if ( lit[i] == true ) {
                    if ( Vector3.Distance( TorchCenter( i ) , testTransform.position ) < PickUpRadius( i ) ) {
                        OnWrenPickUpFlame( i );
                    }
                }

                if ( lit[i] == false ) {
                    if ( Vector3.Distance( TorchCenter( i ) , testTransform.position ) < DropRadius( i ) ) {
                        OnLightTorch( i );
                    }
                }


            }
        }


        if ( wrenCarryingFlame ) {
            wrenOnFire.transform.position = testTransform.position;

            wrenOnFire.transform.localScale = Vector3.one * fireScaleCurve.Evaluate( 1 - fireValue ) * fireScaleMultiplier;

            if ( !PauseAndLookAt.anyLooking ) fireValue -= fireKillSpeed; // ( not while we're paused looking at something )

            // feathers burn less as the flame runs out
            if ( birdOnFire != null ) {
                birdOnFire.fireAmount = Mathf.Clamp01( fireValue );
            }


            if ( fireValue <= 0 ) {
                OnWrenDropFlame();
            }

        }

    }

    // how close to light it / take its flame : its Torch's Hit Radius , else Pick Up / Drop Radius times the torch's size
    float PickUpRadius( int i )
    {
        var torch = TorchAt( i );
        return torch != null ? torch.hitRadius : pickUpRadius * TorchScale( i );
    }

    float DropRadius( int i )
    {
        var torch = TorchAt( i );
        return torch != null ? torch.hitRadius : dropRadius * TorchScale( i );
    }

    // radii are centered on the torch's flame and scale with the torch
    public Vector3 TorchCenter( int i )
    {
        return i < flames.Count && flames[i] != null ? flames[i].transform.position : torches[i].position;
    }

    public float TorchScale( int i )
    {
        var s = torches[i].lossyScale;
        return Mathf.Max( Mathf.Abs( s.x ) , Mathf.Abs( s.y ) , Mathf.Abs( s.z ) );
    }

    public int totalLitTorches = 0;

    // the start state : which torches are already lit when it starts ( same order as torches ) : each Torch's Start Lit
    // ( UseTorches ) . Empty = just the first one, like it always was
    [HideInInspector] public List<bool> startLit = new();

    bool StartsLit( int i ) => startLit != null && startLit.Count > 0 ? i < startLit.Count && startLit[i] : i == 0;

    int StartLitTorches
    {
        get
        {
            int n = 0;

            for ( int i = 0; i < lit.Count; i++ ) {
                if ( StartsLit( i ) && !IsExtra( i ) ) n++;
            }

            return n;
        }
    }

    // the start lit ones on ( on top of whatever's lit already )
    void SetStartLit()
    {
        for ( int i = 0; i < lit.Count; i++ ) {
            if ( StartsLit( i ) ) lit[i] = true;
        }
    }

    // only the ones that didn't start lit count towards completing it
    private int FlamesToLight => Mathf.Max( 1 , lit.Count - StartLitTorches - ExtraTorches );

    int ExtraTorches
    {
        get
        {
            int n = 0;

            for ( int i = 0; i < lit.Count; i++ ) {
                if ( IsExtra( i ) ) n++;
            }

            return n;
        }
    }

    [Tooltip( "Played at the torch's flame when you light it ( optional )" )]
    public ParticleSystem successParticles;

    [Tooltip( "Can pick up / light torches without having started the activity ( no slides ) : lighting one starts it, " +
              "partway through, showing how many are left" )]
    public bool lightWithoutStarting = true;

    // not doing it, but could jump in by lighting one : not mid slides, not doing some other activity
    bool CanStartByLighting => lightWithoutStarting && !activity.inSlide &&
                               ( God.state.currentlyActiveActivity == null || God.state.currentlyActiveActivity == activity );

    public void OnLightTorch( int i )
    {
        // lit one without starting it : start it now, from here ( not the start-of-activity reset ) . Extras don't start it
        if ( Application.isPlaying && activity != null && !activity.doingActivity && !IsExtra( i ) ) {
            activity.StartMidway();
            wasDoingActivity = activity.doingActivity;
        }

        PlayCrackleBurst();

        if ( successParticles != null ) {
            successParticles.transform.position = TorchCenter( i );
            successParticles.Play();
        }

        lit[i] = true;
        flames[i].SetActive( true );

        if ( Application.isPlaying ) TorchAt( i )?.OnLit(); // its On Light / On Relight

        totalLitTorches = 0;

        for ( int j = 0; j < lit.Count; j++ ) {

            if ( lit[j] == true ) {
                totalLitTorches++;
            }

        }


        // the start lit torches ( and extras ) don't count towards completing the activity, only the mandatory ones you light
        if ( activity != null && !IsExtra( i ) ) {
            activity.amountToComplete = FlamesToLight;
            activity.SetCompleteAmount( LitToComplete );
        }

        UpdatePointers();
        SaveState();


    }

    /*
        Sound : crackle grains through the granular synth ( its AudioSource should be 2D, we pan ourselves )
    */

    [Header( "Sound" )]
    public GranularSynth crackleSynth;
    public int           crackleClip = 0; // index of the torch crackle in the synth's clips

    public float   pickUpGrainLength   = .5f;
    public Vector2 pickUpPitchRange    = new( .8f , 1.2f );
    public float   pickUpGrainLoudness = 3;

    public float torchGrainLength   = 2;
    public float torchGrainOverlap  = .5f; // next grain starts this far through the last one, so they fade into each other
    public float torchHearRadius    = 30;  // scales with the torch, like the pick up / drop radius
    public float torchGrainLoudness = 1.8f;

    public float onFireGrainLoudness = 2.4f; // crackle while carrying, fades with the flame

    // on fire : lots of little grains from all over the crackle ( not long ones that sound like a loop )
    public Vector2 onFireGrainLength    = new( .08f , .3f );  // each grain somewhere between these ( seconds )
    public float   onFireGrainsPerSecond = 14;                // more = denser crackle
    public Vector2 onFirePitchRange      = new( .85f , 1.2f );
    [Range( 0 , 1 )]
    public float   onFirePanSpread       = .3f;               // each grain a bit left or right of the middle

    [Tooltip( "Everything above ( pick up, torches, on fire ) times this" )]
    public float crackleLoudness = 8;

    float[] nextTorchGrainTime = new float[0];
    float   nextOnFireGrainTime;

    // the very start of the crackle, short, random pitch ( picking up / lighting a torch )
    void PlayCrackleBurst()
    {
        if ( Application.isPlaying && crackleSynth != null ) {
            crackleSynth.NewGrain( pickUpGrainLength , Random.Range( pickUpPitchRange.x , pickUpPitchRange.y ) ,
                pickUpGrainLoudness * crackleLoudness , 0 , crackleClip , .5f );
        }
    }

    void TorchCrackles()
    {
        if ( !Application.isPlaying || crackleSynth == null || testTransform == null ) {
            return;
        }

        // we're on fire : little grains from random spots in the crackle, random length / pitch / side, at
        // uneven times ( so nothing repeats ), quieter as the flame runs out
        if ( wrenCarryingFlame && Time.time >= nextOnFireGrainTime ) {
            crackleSynth.NewGrain( Random.Range( onFireGrainLength.x , onFireGrainLength.y ) ,
                Random.Range( onFirePitchRange.x , onFirePitchRange.y ) ,
                onFireGrainLoudness * crackleLoudness * Mathf.Clamp01( fireValue ) ,
                Random.value , crackleClip , .5f + Random.Range( -.5f , .5f ) * onFirePanSpread );

            nextOnFireGrainTime = Time.time + Random.Range( .5f , 1.5f ) / Mathf.Max( onFireGrainsPerSecond , .1f );
        }

        if ( nextTorchGrainTime.Length != torches.Count ) {
            nextTorchGrainTime = new float[torches.Count];
        }

        var cam = God.camera != null ? God.camera.transform : testTransform;

        for ( int i = 0; i < torches.Count; i++ ) {
            if ( !lit[i] || torches[i] == null || Time.time < nextTorchGrainTime[i] ) {
                continue;
            }

            Vector3 toTorch = TorchCenter( i ) - testTransform.position;
            float closeness = 1 - toTorch.magnitude / ( torchHearRadius * TorchScale( i ) );

            if ( closeness <= 0 ) {
                continue;
            }

            // louder up close, panned to the side it's on
            float pan = .5f + .5f * Vector3.Dot( cam.right , toTorch.normalized );

            crackleSynth.NewGrain( torchGrainLength , 1 , torchGrainLoudness * crackleLoudness * closeness * closeness ,
                Random.value , crackleClip , pan );

            nextTorchGrainTime[i] = Time.time + torchGrainLength * torchGrainOverlap;
        }
    }

    public void OnWrenPickUpFlame( int i )
    {
        // first picked up ( not re-lighting while already carrying )
        if ( !wrenCarryingFlame ) {
            PlayCrackleBurst();
        }

        wrenCarryingFlame = true;
        wrenOnFire.SetActive( true );
        fireValue = 1;

        if ( birdOnFire != null ) {
            birdOnFire.fireAmount = 1;
        }
    }

    public void OnWrenDropFlame()
    {
        wrenCarryingFlame = false;
        wrenOnFire.SetActive( false );
        fireValue = 0;

        if ( birdOnFire != null ) {
            birdOnFire.fireAmount = 0;
        }
    }


    /*
        Persistence : which torches are lit, saved across play sessions ( same as shards )
    */

    private void SaveState()
    {
        if ( !Application.isPlaying || string.IsNullOrEmpty( uniqueFlamesID ) ) {
            return;
        }

        PlayerPrefsX.SetBoolArray( SaveKeyLit , lit.ToArray() );
        PlayerPrefs.Save();
    }

    private void LoadState()
    {
        if ( string.IsNullOrEmpty( uniqueFlamesID ) || !PlayerPrefs.HasKey( SaveKeyLit ) ) {
            return;
        }

        bool[] saved = PlayerPrefsX.GetBoolArray( SaveKeyLit );

        // torches added / removed since it was saved : start fresh
        if ( saved.Length != lit.Count ) {
            return;
        }

        for ( int i = 0; i < lit.Count; i++ ) {
            lit[i] = saved[i];
        }

        SetStartLit();

        totalLitTorches = 0;

        foreach (bool l in lit) {
            if ( l ) {
                totalLitTorches++;
            }
        }
    }

    public void ResetSavedState()
    {
        for ( int i = 0; i < lit.Count; i++ ) {
            if ( !IsExtra( i ) ) lit[i] = false; // ( extras stay lit )
        }

        SetStartLit();

        totalLitTorches = 0;
        foreach (bool l in lit) {
            if ( l ) totalLitTorches++;
        }

        SaveState();
        ApplyFlames();
    }

    public void CompleteSavedState()
    {
        for ( int i = 0; i < lit.Count; i++ ) {
            if ( !IsExtra( i ) ) lit[i] = true; // ( extras : as they are )
        }

        totalLitTorches = 0;
        foreach (bool l in lit) {
            if ( l ) totalLitTorches++;
        }

        SaveState();
        ApplyFlames();
    }

    public void ClearSavedState()
    {
        if ( string.IsNullOrEmpty( uniqueFlamesID ) ) {
            return;
        }

        PlayerPrefs.DeleteKey( SaveKeyLit );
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