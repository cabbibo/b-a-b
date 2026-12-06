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

    public List<Transform>  torches;
    public List<GameObject> flames;

    public List<bool> lit;

    public float pickUpRadius;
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

        //        print("TEMPLE FLAMES ENABLED");

        if ( activity == null ) {
            Debug.LogWarning( "[TempleFlames] " + name + " has no activity assigned." , this );
            return;
        }

        // one per flame you have to light ( the start lit ones don't count )
        activity.amountToComplete = FlamesToLight;

        // compass points at the torches while doing it, lit ones show as done
        // ( same lists, so they stay in sync )
        activity.activityPointers = torches;
        activity.activityPointersDone = lit;

        if ( activity.completed == false ) {
            for ( int i = 0; i < torches.Count; i++ ) {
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
            ResetSavedState();
        } else if ( activity.completed == true ) {
            for ( int i = 0; i < torches.Count; i++ ) {
                lit[i] = true;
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

        if ( activity != null ) {
            activity.onRedoEvent.RemoveListener( ResetSavedState );
        }
    }

    private void ApplyFlames()
    {
        for ( int i = 0; i < torches.Count; i++ ) {
            flames[i].SetActive( lit[i] );
        }
    }

    public Transform debugWren;

    public Transform testTransform;

    public AnimationCurve fireScaleCurve;
    public float          fireScaleMultiplier;

    bool wasDoingActivity;
    bool wasRedoable; // done and ready to do again ( last frame )

    // Update is called once per frame
    private void Update()
    {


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
                    if ( Vector3.Distance( TorchCenter( i ) , testTransform.position ) < pickUpRadius * TorchScale( i ) ) {
                        OnWrenPickUpFlame( i );
                    }
                }
            } else {
                // Relight anyway!
                if ( lit[i] == true ) {
                    if ( Vector3.Distance( TorchCenter( i ) , testTransform.position ) < pickUpRadius * TorchScale( i ) ) {
                        OnWrenPickUpFlame( i );
                    }
                }

                if ( lit[i] == false ) {
                    if ( Vector3.Distance( TorchCenter( i ) , testTransform.position ) < dropRadius * TorchScale( i ) ) {
                        OnLightTorch( i );
                    }
                }


            }
        }


        if ( wrenCarryingFlame ) {
            wrenOnFire.transform.position = testTransform.position;

            wrenOnFire.transform.localScale = Vector3.one * fireScaleCurve.Evaluate( 1 - fireValue ) * fireScaleMultiplier;

            fireValue -= fireKillSpeed;

            // feathers burn less as the flame runs out
            if ( birdOnFire != null ) {
                birdOnFire.fireAmount = Mathf.Clamp01( fireValue );
            }


            if ( fireValue <= 0 ) {
                OnWrenDropFlame();
            }

        }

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

    // the start state : which torches are already lit when it starts ( same order as torches ).
    // Empty = just the first one, like it always was
    [Tooltip( "Which torches start lit ( same order as Torches ). Empty = just the first" )]
    public List<bool> startLit = new();

    bool StartsLit( int i ) => startLit != null && startLit.Count > 0 ? i < startLit.Count && startLit[i] : i == 0;

    int StartLitTorches
    {
        get
        {
            int n = 0;

            for ( int i = 0; i < lit.Count; i++ ) {
                if ( StartsLit( i ) ) n++;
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
    private int FlamesToLight => Mathf.Max( 1 , lit.Count - StartLitTorches );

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
        // lit one without starting it : start it now, from here ( not the start-of-activity reset )
        if ( Application.isPlaying && activity != null && !activity.doingActivity ) {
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

        totalLitTorches = 0;

        for ( int j = 0; j < lit.Count; j++ ) {

            if ( lit[j] == true ) {
                totalLitTorches++;
            }

        }


        // the start lit torches don't count towards completing the activity, only the ones you light
        if ( activity != null ) {
            activity.amountToComplete = FlamesToLight;
            activity.SetCompleteAmount( totalLitTorches - StartLitTorches );
        }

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
            lit[i] = false;
        }

        SetStartLit();
        totalLitTorches = StartLitTorches;

        SaveState();
        ApplyFlames();
    }

    public void CompleteSavedState()
    {
        for ( int i = 0; i < lit.Count; i++ ) {
            lit[i] = true;
        }

        totalLitTorches = lit.Count;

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
            if ( torches[i] == null ) {
                continue;
            }

            Gizmos.color = new Color( 1 , .5f , 0 );
            Gizmos.DrawWireSphere( TorchCenter( i ) , pickUpRadius * TorchScale( i ) );

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere( TorchCenter( i ) , dropRadius * TorchScale( i ) );
        }
    }

    private void OnValidate()
    {
        EnsureUniqueID();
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