using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using God = WrenUtils.God;

/*
 *
 * THE CAPTURE RIG. One per scene. Open Window > Capture to drive it.
 *
 * THE IDEA IN ONE SENTENCE : fly normally while it writes down where the bird is every
 * frame (cheap), then replay that flight with the clock locked and render it from every
 * angle, at every size, as slowly as it needs to (expensive, but nobody is waiting on it).
 *
 * D-UP starts and stops a take, but only while the Capture window is open (or with
 * listenWithoutWindow on). While it is listening, D-Up is taken away from the game, so it
 * will not also fly you back to your nest.
 *
 * D-RIGHT takes a still of every enabled shot, under the same rules (and stops it magnetizing).
 * D-DOWN renders the videos of the selected take (your latest), and stops a render in progress.
 *
 * DURING A REPLAY the bird's physics and colliders are switched off and it is moved from
 * the take instead : position, rotation, the whole wing and body pose, the feather lock,
 * and the trails. It cannot pick things up or fly through rings again. When the replay
 * ends it is put back exactly where it was, at the speed it was going.
 *
 * WHAT IS NOT REPLAYED : everything else. Other birds, prey, water, clouds and grass carry
 * on doing their own thing. And the GPU feathers and trails re-simulate from the replayed
 * bones, so they look right but are not identical to the live run.
 *
 */
[DefaultExecutionOrder( -1000 )]
public class CaptureRig : MonoBehaviour
{
    public static CaptureRig instance;

    // set by the Capture editor window while it is open
    public static bool windowOpen;

    // read by Wren so D-Up does not also send you to your nest while we are listening
    public static bool ClaimsDUp =>
            instance != null && instance.isActiveAndEnabled && ( windowOpen || instance.listenWithoutWindow );

    // read by Wren so D-Right takes a still instead of magnetizing while we are listening
    public static bool ClaimsDRight => ClaimsDUp;

    [Header("Listening")]
    [Tooltip("D-Up records even when the Capture window is closed.")]
    public bool listenWithoutWindow = false;

    [Header("Shots")]
    public List<CaptureShot> shots = new List<CaptureShot>();

    [Header("Replay")]
    [Tooltip("Frames per second of the files you get out.")]
    public int frameRate = 60;

    [Tooltip("1 is real speed. 0.25 is quarter speed slow motion: the WHOLE world slows, water and grass too, and the file plays back slow.")]
    [Range( .05f , 2f )] public float replaySpeed = 1f;

    [Tooltip("Frames to sit on the first frame before rolling, so the feathers and swinging cameras settle.")]
    public int settleFrames = 30;

    [Tooltip("Smooths out the little steps in the game camera's path, in seconds either side. Worth turning up for slow motion.")]
    [Range( 0f , .5f )] public float smoothGameCamera = .05f;

    [Tooltip("2 renders at twice the size and shrinks, for smoother edges and less feather shimmer. Costs 4x the memory and time.")]
    [Range( 1 , 2 )] public int superSample = 2;

    [Tooltip("MSAA samples for the capture renders (1, 2, 4 or 8). The game runs 2, captures can afford more.")]
    [Range( 1 , 8 )] public int msaa = 8;

    [Tooltip("MP4 bitrate in megabits per second. 0 = pick from the size (about 37 for 1080p60). Unity's own 'High' preset is far lower and smears the feathers.")]
    public float videoMbps = 0f;

    [Tooltip("How big the preview renders are compared to the real thing.")]
    [Range( .1f , 1f )] public float previewScale = .35f;

    [Tooltip("Render the shots live while you play so you can see the framing in the Capture window. This IS expensive, turn it off to fly at full speed.")]
    public bool livePreview = false;

    [Header("Files")]
    public bool   writeMp4       = true;
    public bool   writePngFrames = false;
    public string outputFolder   = "Captures";

    [Tooltip("Turn on if the videos come out upside down.")]
    public bool flipVideo = false;

    public bool  saveTakesToDisk = true;
    public float maxTakeSeconds  = 300f;

    public enum State
    {
        Idle,
        Recording,
        Previewing,
        Rendering
    }

    [NonSerialized] public State             state;
    [NonSerialized] public List<CaptureTake> takes = new List<CaptureTake>();
    [NonSerialized] public int               selectedTake = -1;
    [NonSerialized] public float             playhead;
    [NonSerialized] public float             progress;
    [NonSerialized] public bool              paused;
    [NonSerialized] public float             scrubTo = -1f;
    [NonSerialized] public string            status  = "";
    [NonSerialized] public string            lastOutputFolder = "";

    CaptureTake  recordingTake;
    float        recordStart;
    CaptureTake  replayTake;
    CaptureFrame sample = new CaptureFrame();
    bool         haveSample;

    bool snapCameras = true;
    bool renderThisFrame;
    bool stopRequested;
    bool stillRequested;

    int           momentsShot  = -1;
    int           momentsPanel = -1;
    RenderTexture momentsTexture;

    readonly CaptureRecorderBridge recorder = new CaptureRecorderBridge();
    readonly HashSet<CaptureCamera> evaluated = new HashSet<CaptureCamera>();

    Transform      lensRoot;
    PlaceParticlesOnDepthMap splats;
    CaptureRigLate late;
    Saved          saved;

    class Saved
    {
        public CaptureFrame           frame = new CaptureFrame();
        public Vector3                velocity;
        public Vector3                angularVelocity;
        public bool                   kinematic;
        public RigidbodyInterpolation interpolation;
        public bool                   canMove;
        public float                  timeScale;
        public List<Collider>         colliders  = new List<Collider>();
        public List<Behaviour>        behaviours = new List<Behaviour>();
    }

    public CaptureTake SelectedTake =>
            selectedTake >= 0 && selectedTake < takes.Count ? takes[selectedTake] : null;

    public bool Busy => state != State.Idle;


    // ================================================================== lifetime

    void Awake()
    {
        instance = this;

        late = GetComponent<CaptureRigLate>();

        if ( late == null ) {
            late = gameObject.AddComponent<CaptureRigLate>();
        }

        late.rig       = this;
        late.hideFlags = HideFlags.HideInInspector;
    }


    void OnEnable()
    {
        instance = this;
    }


    void OnDisable()
    {
        // play mode ending mid render still has to close the mp4 and give the bird back
        if ( state == State.Recording ) {
            StopRecording();
        }

        if ( state == State.Previewing || state == State.Rendering ) {
            EndReplay();
        }

        if ( instance == this ) {
            instance = null;
        }
    }


    void OnDestroy()
    {
        foreach ( var s in shots ) {
            ReleaseShot( s );
        }

        if ( momentsTexture != null ) {
            momentsTexture.Release();
            Destroy( momentsTexture );
        }

        if ( lensRoot != null ) {
            Destroy( lensRoot.gameObject );
        }
    }


    // ================================================================== frame

    void Update()
    {
        if ( ClaimsDUp && DUpPressed() ) {
            if ( state == State.Idle ) {
                StartRecording();
            } else if ( state == State.Recording ) {
                StopRecording();
            } else if ( state == State.Previewing ) {
                StopReplay();
            }
        }

        // D-Right : a still of every enabled shot (works live, recording, or in a replay)
        if ( ClaimsDRight && DRightPressed() ) {
            TakeStill();
        }

        // D-Down : render the videos of the selected take (the one you just recorded), again to stop
        if ( ClaimsDUp && DDownPressed() ) {
            if ( state == State.Idle ) {
                if ( SelectedTake == null ) {
                    Say( "No take to render yet. D-Up to record one." );
                } else {
                    Say( "RENDERING " + SelectedTake.name + " (D-Down to stop)" );
                    StartRender();
                }
            } else if ( state == State.Rendering ) {
                StopReplay();
            }
        }

        if ( state == State.Recording && Time.time - recordStart > maxTakeSeconds ) {
            Say( "Take hit maxTakeSeconds, stopping." );
            StopRecording();
        }

        if ( state == State.Previewing ) {
            Time.timeScale = paused ? 0f : replaySpeed;
        }

        if ( state == State.Rendering ) {
            Time.timeScale        = replaySpeed;
            Time.captureFramerate = frameRate;
        }
    }


    // early LateUpdate : put the bird where the take says, BEFORE Wren.LateUpdate poses the
    // body and runs the feathers off it
    void LateUpdate()
    {
        if ( haveSample && ( state == State.Previewing || state == State.Rendering ) ) {
            Wren w = Bird();

            if ( w != null ) {
                ApplyFrame( w , sample );
            }
        }
    }


    // late LateUpdate (from CaptureRigLate) : everything has been posed, so write it down,
    // move the angles, and render
    public void LateTick()
    {
        if ( state == State.Recording ) {
            RecordFrame();
        }

        bool live      = state == State.Idle || state == State.Recording;
        bool listening = windowOpen || listenWithoutWindow || !live;

        if ( listening ) {
            EvaluateCameras();
        }

        bool fullSize = state == State.Rendering || stillRequested || momentsShot >= 0;

        if ( momentsShot >= 0 ) {
            RenderMomentPanel();
        } else if ( renderThisFrame || stillRequested || ( live && livePreview && windowOpen ) ) {
            float scale = fullSize ? 1f : previewScale;

            for ( int i = 0; i < shots.Count; i++ ) {
                CaptureShot s = shots[i];

                if ( s.enabled == false || s.camera == null ) continue;
                if ( state == State.Rendering && s.VideoAllowed == false ) continue;

                RenderShot( s , scale , -1 );
            }
        }

        if ( stillRequested ) {
            stillRequested = false;
            SaveStills();
        }

        renderThisFrame = false;
    }


    // ================================================================== recording

    public void StartRecording()
    {
        if ( Application.isPlaying == false ) {
            Say( "Recording only works in play mode." );
            return;
        }

        if ( state != State.Idle ) {
            return;
        }

        if ( Bird() == null ) {
            Say( "No bird to record (God.wren is empty)." );
            return;
        }

        recordingTake       = new CaptureTake();
        recordingTake.scene = SceneManager.GetActiveScene().name;
        recordingTake.name  = NextTakeName( recordingTake.scene );
        recordStart         = Time.time;
        state               = State.Recording;

        Say( "RECORDING " + recordingTake.name + " (D-Up to stop)" );
    }


    public void StopRecording()
    {
        if ( state != State.Recording ) {
            return;
        }

        state = State.Idle;

        if ( recordingTake == null || recordingTake.frames.Count < 2 ) {
            Say( "Take too short, thrown away." );
            recordingTake = null;
            return;
        }

        takes.Add( recordingTake );
        selectedTake = takes.Count - 1;

        string where = "";

        if ( saveTakesToDisk ) {
            try {
                string path = Path.Combine( TakesFolder() , recordingTake.name + ".babtake" );
                recordingTake.Save( path );
                where = ", saved to " + path;
            }
            catch ( Exception e ) {
                Debug.LogException( e );
            }
        }

        Say( "Got " + recordingTake.name + " (D-Down to render): " + recordingTake.Duration.ToString( "0.0" ) + "s, " +
             recordingTake.frames.Count + " frames" + where );

        recordingTake = null;
    }


    void RecordFrame()
    {
        Wren w = Bird();

        if ( w == null || recordingTake == null ) {
            return;
        }

        float t = Time.time - recordStart;

        // paused (menu open) : the clock is not moving, so nothing new to write
        if ( recordingTake.frames.Count > 0 && t <= recordingTake.frames[recordingTake.frames.Count - 1].time ) {
            return;
        }

        var f = new CaptureFrame();
        Fill( w , f );
        f.time = t;

        // the rigidbody state we just read is the result of the last physics step, so it
        // belongs at the END of that step
        f.physicsTime = Time.fixedTime + Time.fixedDeltaTime - recordStart;
        recordingTake.frames.Add( f );
    }


    // ================================================================== replay

    public void StartPreview()
    {
        StartRoutine( PlayRoutine( SelectedTake , false ) );
    }


    public void StartRender()
    {
        StartRoutine( PlayRoutine( SelectedTake , true ) );
    }


    public void StartMomentsStill( int shotIndex )
    {
        StartRoutine( MomentsRoutine( SelectedTake , shotIndex ) );
    }


    public void StopReplay()
    {
        stopRequested = true;
    }


    // a still of every enabled shot, right now, live or in a replay
    public void TakeStill()
    {
        if ( Application.isPlaying == false ) {
            Say( "Stills need play mode." );
            return;
        }

        stillRequested = true;
    }


    void StartRoutine( IEnumerator routine )
    {
        if ( Application.isPlaying == false ) {
            Say( "Replays need play mode." );
            return;
        }

        if ( state != State.Idle ) {
            Say( "Busy (" + state + ")." );
            return;
        }

        if ( SelectedTake == null ) {
            Say( "Record or load a take first." );
            return;
        }

        StartCoroutine( routine );
    }


    IEnumerator PlayRoutine( CaptureTake take , bool write )
    {
        stopRequested = false;
        paused        = false;
        scrubTo       = -1f;

        if ( BeginReplay( take , write ? State.Rendering : State.Previewing ) == false ) {
            yield break;
        }

        bool   finished = false;
        string folder   = "";

        try {
            float from = take.StartTime;
            float to   = take.EndTime;

            // sit on the first frame so the feathers catch up with the teleport and the
            // swinging cameras are on the bird before anything is written
            for ( int i = 0; i < settleFrames && stopRequested == false; i++ ) {
                SetSample( take , from );
                renderThisFrame = write == false;
                yield return null;
            }

            if ( stopRequested ) {
                yield break;
            }

            if ( write ) {
                var outputs = new List<CaptureRecorderBridge.Output>();
                string stamp = DateTime.Now.ToString( "HHmmss" );
                folder = Path.Combine( ProjectRoot() , outputFolder , take.scene );

                foreach ( var s in shots ) {
                    if ( s.enabled == false || s.camera == null ) continue;

                    if ( s.VideoAllowed == false ) {
                        Debug.Log( "[Capture] '" + s.name + "' is a moments triptych, stills only. Skipping it in the video render." );
                        continue;
                    }

                    EnsureShotTargets( s , s.Size() );

                    outputs.Add( new CaptureRecorderBridge.Output
                    {
                        texture = s.output,
                        path    = Path.Combine( folder , take.name + "_" + Clean( s.name ) + "_" + stamp ),
                        mp4     = writeMp4,
                        png     = writePngFrames,
                    } );
                }

                string problem;

                if ( recorder.Begin( outputs , frameRate , flipVideo , videoMbps , out problem ) == false ) {
                    Say( problem );
                    yield break;
                }

                Say( "RENDERING " + take.name + ": " + outputs.Count + " shot(s) at " + frameRate + " fps" +
                     ( replaySpeed < .999f ? ", " + replaySpeed.ToString( "0.##" ) + "x slow motion" : "" ) );
            }

            float t = from;

            while ( stopRequested == false ) {
                if ( write == false && scrubTo >= 0f ) {
                    t           = Mathf.Clamp( scrubTo , from , to );
                    scrubTo     = -1f;
                    snapCameras = true;
                }

                SetSample( take , Mathf.Min( t , to ) );
                playhead        = t;
                progress        = to > from ? Mathf.Clamp01( ( t - from ) / ( to - from ) ) : 1f;
                renderThisFrame = true;

                yield return null;

                if ( t >= to ) {
                    if ( write ) {
                        finished = true;
                        break;
                    }

                    // the preview loops
                    t           = from;
                    snapCameras = true;
                    continue;
                }

                t = Mathf.Min( t + Time.deltaTime , to );
            }
        }
        finally {
            EndReplay();

            if ( write ) {
                if ( finished ) {
                    lastOutputFolder = folder;
                    Say( "Done. Files are in " + folder );
                } else if ( string.IsNullOrEmpty( folder ) == false ) {
                    lastOutputFolder = folder;
                    Say( "Render stopped early. Partial files are in " + folder );
                }
            }
        }
    }


    /*
     * Three moments of one angle, in one image. There is only one bird, so each panel is
     * its own little replay : roll up to the moment from a second before it (so the
     * feathers and the camera swing are in the right state), grab that panel, move on.
     */
    IEnumerator MomentsRoutine( CaptureTake take , int shotIndex )
    {
        if ( shotIndex < 0 || shotIndex >= shots.Count || shots[shotIndex].camera == null ) {
            Say( "That shot has no angle set." );
            yield break;
        }

        stopRequested = false;

        CaptureShot shot = shots[shotIndex];

        if ( BeginReplay( take , State.Rendering ) == false ) {
            yield break;
        }

        try {
            Vector2Int size = shot.Size();
            momentsTexture = NewTexture( size.x , size.y , RenderTextureFormat.ARGB32 , 0 , "Capture Moments" );
            Clear( momentsTexture , shot.gapColor );

            float from = take.StartTime;
            float to   = take.EndTime;

            for ( int k = 0; k < 3 && stopRequested == false; k++ ) {
                float moment = Mathf.Lerp( from , to , Mathf.Clamp01( shot.momentTimes[k] ) );
                float t      = Mathf.Max( from , moment - 1f );

                snapCameras = true;

                for ( int i = 0; i < Mathf.Min( settleFrames , 15 ); i++ ) {
                    SetSample( take , t );
                    yield return null;
                }

                while ( t < moment && stopRequested == false ) {
                    SetSample( take , t );
                    progress = ( k + ( t - ( moment - 1f ) ) ) / 3f;
                    yield return null;
                    t += Time.deltaTime;
                }

                SetSample( take , moment );
                momentsShot  = shotIndex;
                momentsPanel = k;
                yield return null; // LateTick renders the panel into momentsTexture
            }

            if ( stopRequested == false ) {
                string path = Path.Combine( StillsFolder() , take.name + "_" + Clean( shot.name ) + "_moments_" +
                                                             DateTime.Now.ToString( "HHmmss" ) + ".png" );
                SavePng( momentsTexture , path );
                lastOutputFolder = Path.GetDirectoryName( path );
                Say( "Moments triptych saved: " + path );
            }
        }
        finally {
            momentsShot  = -1;
            momentsPanel = -1;

            if ( momentsTexture != null ) {
                momentsTexture.Release();
                Destroy( momentsTexture );
                momentsTexture = null;
            }

            EndReplay();
        }
    }


    void SetSample( CaptureTake take , float t )
    {
        take.Sample( t , sample , smoothGameCamera );
        haveSample = true;
    }


    bool BeginReplay( CaptureTake take , State as_ )
    {
        Wren w = Bird();

        if ( w == null || w.physics == null || w.physics.rb == null ) {
            Say( "No bird to replay onto (God.wren is empty)." );
            return false;
        }

        if ( take == null || take.frames.Count < 2 ) {
            Say( "That take is empty." );
            return false;
        }

        if ( take.scene != SceneManager.GetActiveScene().name ) {
            Debug.LogWarning( "[Capture] " + take.name + " was recorded in '" + take.scene + "', this is '" +
                              SceneManager.GetActiveScene().name + "'. Replaying anyway." );
        }

        Rigidbody rb = w.physics.rb;

        saved = new Saved();
        Fill( w , saved.frame );
        saved.velocity        = rb.velocity;
        saved.angularVelocity = rb.angularVelocity;
        saved.kinematic       = rb.isKinematic;
        saved.interpolation   = rb.interpolation;
        saved.canMove         = w.canMove;
        saved.timeScale       = Time.timeScale;

        // no colliders means no re-collecting shards or re-triggering rings on the replay
        foreach ( var c in w.GetComponentsInChildren<Collider>( true ) ) {
            if ( c.enabled ) {
                saved.colliders.Add( c );
                c.enabled = false;
            }
        }

        // anything else that writes Time.timeScale every frame would fight the replay clock
        foreach ( var ts in FindObjectsOfType<TimeScaler>() ) {
            if ( ts.enabled ) {
                saved.behaviours.Add( ts );
                ts.enabled = false;
            }
        }

        w.canMove          = false;
        rb.velocity        = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // moves the feathers and the game camera along with it, so nothing streaks
        w.PhaseShift( take.frames[0].position );

        rb.interpolation = RigidbodyInterpolation.None;
        rb.isKinematic   = true;

        replayTake = take;
        SetSample( take , take.StartTime );
        snapCameras = true;
        state       = as_;
        playhead    = take.StartTime;
        progress    = 0f;
        return true;
    }


    void EndReplay()
    {
        if ( state != State.Previewing && state != State.Rendering ) {
            return;
        }

        if ( recorder.Running ) {
            recorder.End();
        }

        haveSample      = false;
        renderThisFrame = false;

        Wren w = Bird();

        if ( w != null && saved != null && w.physics != null && w.physics.rb != null ) {
            Rigidbody rb = w.physics.rb;

            ApplyFrame( w , saved.frame );

            rb.isKinematic   = saved.kinematic;
            rb.interpolation = saved.interpolation;

            foreach ( var c in saved.colliders ) {
                if ( c != null ) c.enabled = true;
            }

            rb.rotation = saved.frame.rotation;
            rb.velocity = saved.velocity;
            w.PhaseShift( saved.frame.position ); // keeps rb.velocity
            rb.angularVelocity = saved.angularVelocity;
            w.canMove          = saved.canMove;
        }

        if ( saved != null ) {
            foreach ( var b in saved.behaviours ) {
                if ( b != null ) b.enabled = true;
            }

            Time.timeScale = saved.timeScale;
        } else {
            Time.timeScale = 1f;
        }

        Time.captureFramerate = 0;

        saved       = null;
        replayTake  = null;
        paused      = false;
        snapCameras = true;
        state       = State.Idle;
    }


    // ================================================================== the bird

    public static Wren Bird()
    {
        try {
            return God.wren;
        }
        catch {
            return null;
        }
    }


    public static Camera GameCamera()
    {
        Camera c = null;

        try {
            c = God.camera;
        }
        catch { }

        return c != null ? c : Camera.main;
    }


    public static Transform BirdTransform( Wren w )
    {
        return w.physics != null && w.physics.rb != null ? w.physics.rb.transform : w.transform;
    }


    static bool DUpPressed()
    {
        try {
            var input = God.input;
            return input != null && input.dUpPressed;
        }
        catch {
            return false;
        }
    }


    static bool DDownPressed()
    {
        try {
            var input = God.input;
            return input != null && input.dDownPressed;
        }
        catch {
            return false;
        }
    }


    static bool DRightPressed()
    {
        try {
            var input = God.input;
            return input != null && input.dRightPressed;
        }
        catch {
            return false;
        }
    }


    public static void Fill( Wren w , CaptureFrame f ) // also used by BirdCapture
    {
        Transform t = BirdTransform( w );
        f.position = t.position;
        f.rotation = t.rotation;

        f.velocity       = w.physics != null ? w.physics.vel : Vector3.zero;
        f.lerpedVelocity = w.lerpedVelocity;
        f.lerpedForward  = w.lerpedForward;
        f.scale          = w._ScaleMultiplier;

        Camera cam = GameCamera();

        if ( cam != null ) {
            f.camPosition = cam.transform.position;
            f.camRotation = cam.transform.rotation;
            f.camFov      = cam.fieldOfView;
        }

        FullBird b = w.bird;

        if ( b != null ) {
            f.onGround        = b._OnGround;
            f.lockedValue     = b._LockedValue;
            f.lockAge         = Time.time - b._LockStartTime;
            f.explosionValue  = b._ExplosionValue;
            f.explosionVector = b._ExplosionVector;
            f.featherVelocity = b._Velocity;
            f.leftTrail       = b.leftWingTrailFromFeathers_gpu != null ? b.leftWingTrailFromFeathers_gpu.emitting : 0;
            f.rightTrail      = b.rightWingTrailFromFeathers_gpu != null ? b.rightWingTrailFromFeathers_gpu.emitting : 0;

            if ( b.pose != null ) {
                PoseUtil.Read( b.pose , f.pose );
            }
        }
    }


    public static void ApplyFrame( Wren w , CaptureFrame f ) // also used by BirdCapture
    {
        Transform t = BirdTransform( w );
        t.SetPositionAndRotation( f.position , f.rotation );

        if ( w.physics != null ) {
            if ( w.physics.rb != null ) {
                w.physics.rb.position = f.position;
                w.physics.rb.rotation = f.rotation;
            }

            w.physics.vel = f.velocity;
        }

        w.lerpedVelocity   = f.lerpedVelocity;
        w.lerpedForward    = f.lerpedForward;
        w._ScaleMultiplier = f.scale;

        FullBird b = w.bird;

        if ( b != null ) {
            b._OnGround        = f.onGround;
            b._LockedValue     = f.lockedValue;
            b._LockStartTime   = Time.time - f.lockAge;
            b._ExplosionValue  = f.explosionValue;
            b._ExplosionVector = f.explosionVector;
            b._Velocity        = f.featherVelocity;

            if ( b.leftWingTrailFromFeathers_gpu != null ) b.leftWingTrailFromFeathers_gpu.emitting = f.leftTrail;
            if ( b.rightWingTrailFromFeathers_gpu != null ) b.rightWingTrailFromFeathers_gpu.emitting = f.rightTrail;

            if ( b.pose != null && f.pose != null && f.pose.Length == PoseUtil.Count ) {
                PoseUtil.Write( b.pose , f.pose );
            }
        }

        // Wren.Update already set these this frame, but from where the bird WAS
        Shader.SetGlobalVector( "_WrenPos" , f.position );
        Shader.SetGlobalVector( "_WrenForward" , f.rotation * Vector3.forward );
        Shader.SetGlobalVector( "_WrenUp" , f.rotation * Vector3.up );
        Shader.SetGlobalVector( "_WrenLerpedForward" , f.lerpedForward );
        Shader.SetGlobalVector( "_WrenVel" , f.velocity );
        Shader.SetGlobalVector( "_WrenLerpedVel" , f.lerpedVelocity );
    }


    // ================================================================== angles

    void EvaluateCameras()
    {
        CaptureCamera.Context c;

        bool replaying = ( state == State.Previewing || state == State.Rendering ) && haveSample;

        if ( replaying ) {
            c.birdPosition    = sample.position;
            c.birdRotation    = sample.rotation;
            c.birdVelocity    = sample.velocity;
            c.gameCamPosition = sample.camPosition;
            c.gameCamRotation = sample.camRotation;
            c.gameCamFov      = sample.camFov;
            c.time            = sample.time;
            c.future          = replayTake;
        } else {
            Wren w = Bird();

            if ( w == null ) {
                return;
            }

            Transform t = BirdTransform( w );
            c.birdPosition = t.position;
            c.birdRotation = t.rotation;
            c.birdVelocity = w.physics != null ? w.physics.vel : Vector3.zero;

            Camera cam = GameCamera();
            c.gameCamPosition = cam != null ? cam.transform.position : Vector3.zero;
            c.gameCamRotation = cam != null ? cam.transform.rotation : Quaternion.identity;
            c.gameCamFov      = cam != null ? cam.fieldOfView : 60f;
            c.time            = Time.time;
            c.future          = null;
        }

        evaluated.Clear();

        foreach ( var s in shots ) {
            if ( s.enabled == false ) continue;

            for ( int i = 0; i < s.PanelCount; i++ ) {
                CaptureCamera cc = s.PanelCamera( i );

                if ( cc == null || evaluated.Add( cc ) == false ) continue;

                if ( snapCameras ) {
                    cc.Snap();
                }

                cc.Evaluate( c , Time.deltaTime );
            }
        }

        snapCameras = false;
    }


    // ================================================================== rendering

    /*
     * Each panel has its own lens (a stripped copy of the game camera, so it has the same
     * post processing and image effects) and renders into its own HDR target, which is
     * then squashed to 8 bit and copied into its slot in the shot's frame. HDR because
     * the bloom and other threshold effects need values over one to survive until the end.
     */
    public void RenderShot( CaptureShot s , float scale , int onlyPanel ) // also used by LiveCapture
    {
        Camera main = GameCamera();

        if ( main == null ) {
            return;
        }

        Vector2Int full = s.Size();
        Vector2Int size = scale >= .999f
                ? full
                : new Vector2Int( Mathf.Max( 16 , Mathf.RoundToInt( full.x * scale ) ) & ~1 ,
                                  Mathf.Max( 16 , Mathf.RoundToInt( full.y * scale ) ) & ~1 );

        // never resize under a running recorder, it is holding on to this exact texture
        if ( recorder.Running && s.output != null ) {
            size = new Vector2Int( s.output.width , s.output.height );
        }

        EnsureShotTargets( s , size );

        if ( onlyPanel < 0 ) {
            Clear( s.output , s.gapColor );
        }

        int ss = scale >= .999f ? Mathf.Clamp( superSample , 1 , 2 ) : 1;

        RenderTextureFormat hdr = main.allowHDR && SystemInfo.SupportsRenderTextureFormat( RenderTextureFormat.DefaultHDR )
                ? RenderTextureFormat.DefaultHDR
                : RenderTextureFormat.Default;

        for ( int i = 0; i < s.PanelCount; i++ ) {
            if ( onlyPanel >= 0 && i != onlyPanel ) continue;

            CaptureCamera cc = s.PanelCamera( i );

            if ( cc == null ) continue;

            RectInt r = s.PanelRect( i , size );

            int rw = Mathf.Min( r.width * ss , 8192 );
            int rh = Mathf.Min( r.height * ss , 8192 );

            int samples = main.allowMSAA ? Mathf.Clamp( Mathf.ClosestPowerOfTwo( Mathf.Max( 1 , msaa ) ) , 1 , 8 ) : 1;
            EnsureTexture( ref s.panelRender[i] , rw , rh , hdr , 24 , s.name + " panel " + i , samples );
            EnsureTexture( ref s.panelFinal[i] , r.width , r.height , RenderTextureFormat.ARGB32 , 0 , s.name + " final " + i );

            Camera lens = s.lenses[i];

            if ( lens == null ) {
                lens = s.lenses[i] = MakeLens( main , s.name + " " + i );
            }

            // the game camera's settings, every frame, in case the island changed them
            lens.CopyFrom( main );
            lens.enabled = false;
            lens.transform.SetPositionAndRotation( cc.lensPosition , cc.lensRotation );
            lens.fieldOfView   = cc.lensFov;
            lens.targetTexture = s.panelRender[i];
            lens.ResetAspect();

            // the splats' outline only background is command buffers on the game camera , that CopyFrom leaves behind
            if ( splats == null && Time.frameCount % 60 == 0 ) splats = FindObjectOfType<PlaceParticlesOnDepthMap>();
            if ( splats != null ) splats.Lend( lens , true );
            lens.Render();
            if ( splats != null ) splats.Lend( lens , false );

            Graphics.Blit( s.panelRender[i] , s.panelFinal[i] );

            // CopyTexture counts y up from the bottom, PanelRect counts down from the top
            Graphics.CopyTexture( s.panelFinal[i] , 0 , 0 , 0 , 0 , r.width , r.height ,
                                  s.output , 0 , 0 , r.x , size.y - r.y - r.height );
        }
    }


    void RenderMomentPanel()
    {
        CaptureShot s = shots[momentsShot];
        RenderShot( s , 1f , momentsPanel );

        Vector2Int size = s.Size();
        RectInt    r    = s.PanelRect( momentsPanel , size );
        int        y    = size.y - r.y - r.height;

        Graphics.CopyTexture( s.output , 0 , 0 , r.x , y , r.width , r.height , momentsTexture , 0 , 0 , r.x , y );

        momentsShot  = -1;
        momentsPanel = -1;
    }


    void SaveStills()
    {
        string stamp = DateTime.Now.ToString( "yyyyMMdd_HHmmss" );
        string scene = SceneManager.GetActiveScene().name;
        int    count = 0;

        foreach ( var s in shots ) {
            if ( s.enabled == false || s.camera == null || s.output == null ) continue;
            if ( s.layout == CaptureShot.Layout.TriptychMoments ) continue;

            string path = Path.Combine( StillsFolder() , scene + "_" + stamp + "_" + Clean( s.name ) + ".png" );
            SavePng( s.output , path );
            lastOutputFolder = Path.GetDirectoryName( path );
            count++;
        }

        Say( count > 0 ? "Saved " + count + " still(s) to " + StillsFolder() : "No enabled shots with an angle to take a still of." );
    }


    /*
     * A copy of the game camera with everything but the looks stripped off : the Camera, the
     * post processing layer, flares, and any script that draws in OnRenderImage. Copied
     * under a switched off parent so none of the gameplay scripts on the camera ever wake
     * up on the copy.
     */
    public Camera MakeLens( Camera main , string label ) // also used by BirdCapture
    {
        if ( lensRoot == null ) {
            lensRoot = new GameObject( "Capture Lenses (runtime)" ).transform;
            lensRoot.SetParent( transform , false );
        }

        var holder = new GameObject( "lens holder" );
        holder.SetActive( false );

        GameObject go = Instantiate( main.gameObject , holder.transform );
        go.name = "Lens " + label;

        for ( int c = go.transform.childCount - 1; c >= 0; c-- ) {
            DestroyImmediate( go.transform.GetChild( c ).gameObject );
        }

        // backwards, so things that depend on something go before what they depend on
        for ( int pass = 0; pass < 2; pass++ ) {
            Component[] all = go.GetComponents<Component>();

            for ( int i = all.Length - 1; i >= 0; i-- ) {
                if ( all[i] != null && KeepOnLens( all[i] ) == false ) {
                    DestroyImmediate( all[i] );
                }
            }
        }

        go.tag = "Untagged";

        Camera lens = go.GetComponent<Camera>();
        lens.enabled = false;

        go.transform.SetParent( lensRoot , false );
        Destroy( holder );

        return lens;
    }


    static bool KeepOnLens( Component c )
    {
        if ( c is Transform || c is Camera ) {
            return true;
        }

        string n = c.GetType().Name;

        if ( n == "PostProcessLayer" || n == "FlareLayer" ) {
            return true;
        }

        if ( c is MonoBehaviour ) {
            return c.GetType().GetMethod( "OnRenderImage" , BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic ) != null;
        }

        return false;
    }


    void EnsureShotTargets( CaptureShot s , Vector2Int size )
    {
        if ( s.lenses == null || s.lenses.Length != 3 ) s.lenses = new Camera[3];
        if ( s.panelRender == null || s.panelRender.Length != 3 ) s.panelRender = new RenderTexture[3];
        if ( s.panelFinal == null || s.panelFinal.Length != 3 ) s.panelFinal = new RenderTexture[3];

        EnsureTexture( ref s.output , size.x , size.y , RenderTextureFormat.ARGB32 , 0 , s.name + " output" );
    }


    static void EnsureTexture( ref RenderTexture rt , int w , int h , RenderTextureFormat format , int depth , string label , int samples = 1 )
    {
        if ( rt != null && rt.width == w && rt.height == h && rt.format == format && rt.antiAliasing == samples ) {
            return;
        }

        if ( rt != null ) {
            rt.Release();
            Destroy( rt );
        }

        rt = NewTexture( w , h , format , depth , label , samples );
    }


    static RenderTexture NewTexture( int w , int h , RenderTextureFormat format , int depth , string label , int samples = 1 )
    {
        var rt = new RenderTexture( w , h , depth , format );
        rt.antiAliasing = samples;
        rt.name      = label;
        rt.hideFlags = HideFlags.DontSave;
        rt.Create();
        return rt;
    }


    void ReleaseShot( CaptureShot s )
    {
        if ( s.output != null ) {
            s.output.Release();
            Destroy( s.output );
            s.output = null;
        }

        for ( int i = 0; i < 3; i++ ) {
            if ( s.panelRender != null && s.panelRender[i] != null ) {
                s.panelRender[i].Release();
                Destroy( s.panelRender[i] );
            }

            if ( s.panelFinal != null && s.panelFinal[i] != null ) {
                s.panelFinal[i].Release();
                Destroy( s.panelFinal[i] );
            }
        }
    }


    static void Clear( RenderTexture rt , Color c )
    {
        RenderTexture was = RenderTexture.active;
        RenderTexture.active = rt;
        GL.Clear( true , true , c );
        RenderTexture.active = was;
    }


    static void SavePng( RenderTexture rt , string path )
    {
        RenderTexture was = RenderTexture.active;
        var           tex = new Texture2D( rt.width , rt.height , TextureFormat.RGB24 , false );

        try {
            RenderTexture.active = rt;
            tex.ReadPixels( new Rect( 0 , 0 , rt.width , rt.height ) , 0 , 0 );
            tex.Apply();
        }
        finally {
            RenderTexture.active = was;
        }

        Directory.CreateDirectory( Path.GetDirectoryName( path ) );
        File.WriteAllBytes( path , tex.EncodeToPNG() );
        Destroy( tex );
    }


    // ================================================================== takes on disk

    public void LoadTake( string path )
    {
        try {
            CaptureTake take = CaptureTake.Load( path );
            takes.Add( take );
            selectedTake = takes.Count - 1;
            Say( "Loaded " + take.name + " (" + take.Duration.ToString( "0.0" ) + "s, recorded in " + take.scene + ")" );
        }
        catch ( Exception e ) {
            Say( "Could not load " + path + ": " + e.Message );
        }
    }


    public void RemoveTake( int index )
    {
        if ( Busy || index < 0 || index >= takes.Count ) {
            return;
        }

        takes.RemoveAt( index );
        selectedTake = Mathf.Clamp( selectedTake , -1 , takes.Count - 1 );
    }


    string NextTakeName( string scene )
    {
        int highest = 0;

        try {
            if ( Directory.Exists( TakesFolder() ) ) {
                foreach ( var f in Directory.GetFiles( TakesFolder() , scene + "_take_*.babtake" ) ) {
                    string n = Path.GetFileNameWithoutExtension( f ).Substring( ( scene + "_take_" ).Length );
                    int    v;

                    if ( int.TryParse( n , out v ) ) highest = Mathf.Max( highest , v );
                }
            }
        }
        catch { }

        foreach ( var t in takes ) {
            if ( t.name.StartsWith( scene + "_take_" ) ) {
                int v;

                if ( int.TryParse( t.name.Substring( ( scene + "_take_" ).Length ) , out v ) ) highest = Mathf.Max( highest , v );
            }
        }

        return scene + "_take_" + ( highest + 1 ).ToString( "000" );
    }


    public static string ProjectRoot()
    {
        return Directory.GetParent( Application.dataPath ).FullName;
    }

    public string TakesFolder()  => Path.Combine( ProjectRoot() , outputFolder , "Takes" );
    public string StillsFolder() => Path.Combine( ProjectRoot() , outputFolder , "Stills" );


    static string Clean( string s )
    {
        if ( string.IsNullOrEmpty( s ) ) return "shot";

        foreach ( char c in Path.GetInvalidFileNameChars() ) {
            s = s.Replace( c , '_' );
        }

        return s.Replace( ' ' , '_' );
    }


    public void Say( string message )
    {
        status = message;
        Debug.Log( "[Capture] " + message );
    }
}
