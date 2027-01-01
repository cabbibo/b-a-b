using System.Collections.Generic;
using UnityEngine;

using WrenUtils;

#if UNITY_EDITOR
using UnityEditor;
#endif

/*

    Race

    The lean version of a race : every child is a ring , in order ( but Extras ).
    Child 0 is the start ring , the last child is the finish.

    Only the start ring shows. Fly through it and it hides and the next one shows ,
    and so on until the last ring , which finishes the race and shows the start again.

    A ring is "flown through" when the bird crosses its plane going along its forward ,
    inside radius ( in the ring's own units , so scaling a ring scales its radius ).
    Crossing outside the radius is a miss : what happens depends on Kind .

        Relaxed : take as long as you want . Miss a ring ( crossing its plane outside it , but within Miss Range )
                  and you're put in its middle , flying through it at the speed you had , and go on from there .
                  Get farther than Leave Distance from the path , or fly against it , and you're leaving ( like
                  leaving an activity : the warning text + compass ring count down Leave Time ) , then it ends .
                  While leaving , misses don't put you back ( so turning to go doesn't yank you to a ring )

        Timed   : a meter ( the compass's ring 1 ) counts down , and each ring fills it back up with the time to the
                  next one . Any ring ahead counts , so you can skip one if you get to the next fast enough .
                  The time to each ring comes from Flight ( recorded in the Race Builder : how long you took
                  between where the rings are ) , else the path's length at Fallback Speed , times Time Slack .
                  Out of time ( or leaving for too long ) : the leaderboard with Did Not Complete on top

    The end board ( finished or not ) : X retries from Restart Point ( near the start but not in it ) , O flies on from
    where you are . An activity with retry slides ( its Restart Slides ) : X just continues , then its complete / failure
    slides , crystals , and the retry slides ( X on the last retries , O on a Can Cancel one flies on )

    Extras ( a child , not a ring ) holds what isn't a ring :

        Active Ring  : the old races' torus + particles , sat on the ring to fly through next
        Leaderboard  : a text with a PauseAndLookAt on it . At the finish the scores go in it ,
                       and the camera looks at it ( its target , distance , sway ) till X

        Time Pickups : RaceTimePickup's under Extras ( Race Builder > Add Time Pickup ) . Timed only , shown while
                       racing : flying by one adds its seconds to the meter , and what's left of them carries on
                       through the next ring's refill

    Activity ( optional ) : the race is that activity . Its area is the race's , the start ring starts it ( or its
    slides do , from a person by the start : Activity Started ) , and after the end board it's finished , its time
    tiers giving crystals ( into its Crystal Drop ) and its complete slides , if any . Did Not Complete fails it .
    Slides are all optional . Started from slides ( X on the last one ) it puts you at Restart Point , facing the
    start ring ; Triangle on a Can Reset slide goes to its Restart Slides ( retry ) first . Race Builder > Make Activity

    One at a time : racing , no other race or activity starts ( their areas aren't watched ) , and doing an
    activity , no race starts . Leaving the race , the compass points the way back onto the path .

    Particles ( RingSetParticles , on this ) : the old races' stream along the path , while racing.

    Scores : with Steam , your time goes on the race's Steam leaderboard ( race_ + Save ID , dev_ ones in the
    editor ) and the board shows its top . Without Steam , local ones only kept while playing , made up ones to start.

    Area : inside Area Radius of the start ring ( or racing ) the compass shows only the race ( its start ,
    or the ring to fly through next ) . Leaving it , the compass goes back to everything , pinged once for free.
    Every race's start ring is on the compass , like an activity's center.

    Path : between two rings it's a curve leaving each along its forward , so it's always smooth through a
    ring ( its handles either side of it in a line ) . Each side's handle can be its own length : Bends hold
    the ones that have been set ( dragged in the Race Builder , which turns the ring too ) , else a third of
    the way to the next ring.

    Build them with Bird Island > Race > Race Builder.

*/
public class Race : MonoBehaviour, IPersistentState
{
    [System.Serializable]
    public class Score
    {
        public string name;
        public float time;
        public bool you;
    }

    [Tooltip("Ring radius in the ring's local units. The Ring prefab is a quad , so 0.5 is its edge.")]
    public float radius = .5f;

    // what a miss does ( more kinds to come )
    public enum Kind { Relaxed, Timed }

    [Header("Kind")]
    public Kind kind = Kind.Relaxed;

    [Tooltip("Crossing a ring's plane outside it but within this far of its middle is a miss ( farther is just flying by )")]
    public float missRange = 150;
    [Tooltip("A miss : crashes , taken back ( over Miss Lerp Time ) to this far before the ring , then takes off at it")]
    public float missBackDistance = 40;
    public float missLerpTime = 1;
    bool recovering;

    [Tooltip("Farther than this from the path and you're leaving")]
    public float leaveDistance = 250;

    [Tooltip("Flying against the path faster than this and you're leaving")]
    public float leaveAgainstSpeed = 5;

    [Tooltip("Seconds of flying against the path before it counts as leaving ( turning about for a moment's fine )")]
    public float leaveAgainstTime = 2;

    [Tooltip("Seconds the end board shows before flying on by itself ( X / Circle choose sooner )")]
    public float boardTime = 8;

    [Tooltip("Seconds leaving before the race ends")]
    public float leaveTime = 10;

    [Header("Timed")]
    [Tooltip("Recorded in the Race Builder : how long it took between the rings . Empty = Fallback Speed")]
    public RaceFlight flight;

    [Tooltip("The time to each ring times this ( room to be slower than the recording )")]
    public float timeSlack = 1.25f;

    [Tooltip("Without a Flight : the time to a ring is the path there at this speed")]
    public float fallbackSpeed = 40;

    [Tooltip("Where Retry puts you . Empty = Restart Distance behind the start , facing it")]
    public Transform restartPoint;
    public float restartDistance = 150;

    [Tooltip("What the Race Builder places when you add a ring")]
    public GameObject ringPrefab;

    [Header("Extras")]
    [Tooltip("Not a ring : holds the Active Ring , the Leaderboard , ...")]
    public Transform extras;

    [Tooltip("Sits on the ring to fly through next ( the old races' torus )")]
    public GameObject activeRing;

    [Tooltip("The stream along the path while racing")]
    public RingSetParticles particles;

    [Tooltip("At the finish : the scores go in its text , and it looks at it")]
    public PauseAndLookAt leaderboard;

    [Tooltip("How many scores the leaderboard shows")]
    public int leaderboardLength = 10;

    public List<Score> scores = new List<Score>();

    [Header("Activity")]
    [Tooltip("Optional : the race is this activity ( its area , slides if it has any , time tiers + crystals ) . Race Builder > Make Activity")]
    public Activity activity;

    [Header("Area")]
    [Tooltip("Inside this far from the start ring ( or racing ) , the compass only shows the race")]
    public float areaRadius = 400;
    public bool inArea;

    // the race whose area we're in ( or racing ) , and all of them , for the compass
    public static Race current;
    public static readonly List<Race> all = new List<Race>();
    public static bool AnyRacing => all.Exists(r => r.inRace);
    public static bool AnyRacingBesides(Activity a) => all.Exists(r => r.inRace && r.activity != a); // ( a race's own activity isn't kept out by it )

    // what the compass points at in the area : the ring to fly through next ( leaving : the way back onto the path )
    public Transform FocusPoint => leaving && wayBack != null ? wayBack : rings.Count > 0 ? rings[currentRing] : transform;
    Transform wayBack;

    [System.Serializable]
    public class Bend
    {
        public Transform ring;
        public float inLength;      // its handle coming in , behind it ( 0 = a third of the way )
        public float outLength;     // its handle going out , in front of it ( 0 = a third of the way )
    }

    [Header("Path")]
    public List<Bend> bends = new List<Bend>();

    /*
        Points : once a race has them ( Race Builder > Make Points ) the path goes through these instead , and
        the rings sit on them ( the rings are the points with one , in order , each facing along the path ) .
        A point's smooth through its neighbors by itself , unless it's been given a direction / lengths
    */
    [System.Serializable]
    public class Knot
    {
        public Vector3 position;    // ( local to the race )
        public Transform ring;      // sat on it , if any
        public Vector3 direction;   // ( local ) zero = smooth through its neighbors
        public Vector3 up;          // ( local ) its roll , zero = the world's up
        public float inLength;      // 0 = a third of the way to the point before
        public float outLength;     // 0 = a third of the way to the next
        public float scale = 1;     // its ring's size ( times the Ring prefab's )
    }
    public List<Knot> knots = new List<Knot>();
    public bool HasKnots => knots.Count > 1;

    /*
        Saved : found it ( been in its area ) , how many times finished , the best time . Under Save ID
        ( filled in for you , keep it unique ) . Window > Game State Presets shows + sets them
    */
    [Header("Saved")]
    [Tooltip("What it saves under. Filled in for you : keep it unique ( duplicating one gets a new one )")]
    public string saveID;

    [System.NonSerialized] public bool discovered;
    [System.NonSerialized] public int timesCompleted;
    [System.NonSerialized] public float bestTime; // 0 = never finished
    [System.NonSerialized] public List<float> myTimes = new List<float>(); // your fastest , under the board

    [Tooltip("How many of your own times it keeps + shows under the board")]
    public int myTimesLength = 5;

    string Key(string what) => "Race_" + saveID + "_" + what;

    public void LoadState()
    {
        discovered = PlayerPrefs.GetInt(Key("Discovered"), 0) == 1;
        timesCompleted = PlayerPrefs.GetInt(Key("TimesCompleted"), 0);
        bestTime = PlayerPrefs.GetFloat(Key("BestTime"), 0);

        myTimes.Clear();
        foreach (var t in PlayerPrefs.GetString(Key("MyTimes"), "").Split(','))
        {
            if (float.TryParse(t, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f)) myTimes.Add(f);
        }
    }

    public void SaveState()
    {
        if (string.IsNullOrEmpty(saveID)) return;
        PlayerPrefs.SetInt(Key("Discovered"), discovered ? 1 : 0);
        PlayerPrefs.SetInt(Key("TimesCompleted"), timesCompleted);
        PlayerPrefs.SetFloat(Key("BestTime"), bestTime);
        PlayerPrefs.SetString(Key("MyTimes"), string.Join(",", myTimes.ConvertAll(t => t.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture))));
    }

    public void ResetSavedState()
    {
        discovered = false;
        timesCompleted = 0;
        bestTime = 0;
        myTimes.Clear();
        SaveState();
    }

    // found and finished once ( the best time kept )
    public void CompleteSavedState()
    {
        LoadState();
        discovered = true;
        timesCompleted = Mathf.Max(1, timesCompleted);
        SaveState();
    }

#if UNITY_EDITOR
    void OnValidate()
    {
        if (Application.isPlaying || EditorUtility.IsPersistent(this)) return; // ( not prefab assets )

        bool taken = false;
        foreach (var r in Resources.FindObjectsOfTypeAll<Race>())
        {
            if (r != this && !EditorUtility.IsPersistent(r) && r.saveID == saveID) taken = true;
        }

        if (string.IsNullOrEmpty(saveID) || taken)
        {
            saveID = System.Guid.NewGuid().ToString("N").Substring(0, 10);
            EditorUtility.SetDirty(this);
        }
    }
#endif

    [Header("Now")]
    public List<Transform> rings = new List<Transform>();

    public int currentRing;
    public bool inRace;
    public float raceStartTime;
    public float inRaceVal; // ( how far along , 0 - 1 , for the particles )

    public bool leaving;
    float leaveStart;
    float againstSince; // ( when it last wasn't flying against the path )

    public float timeLeft, timeGiven; // ( Timed : the meter )
    List<float> ringTimes = new List<float>();
    List<RaceTimePickup> pickups = new List<RaceTimePickup>();
    float bonus; // ( Timed : pickup seconds , what's left of them carries through the next refill )
    bool boardOurs; // ( our board's up : Circle on it retries , from the restart point )
    // the end board : with retry slides it just continues ( to them ) , else X retries , O flies on from here
    bool RetrySlides => activity != null && activity.restartSlides != null && activity.restartSlides.Length > 0;

    float[] lastSides = new float[0];


    void OnEnable()
    {
        all.Add(this);
        inArea = false;
        LoadState();
        GatherRings();
        ResetRace();
        if (leaderboard != null) leaderboard.onEnd.AddListener(LeaderboardDone);
        if (activity != null) activity.onStartEvent.AddListener(ActivityStarted);
    }


    void OnDisable()
    {
        all.Remove(this);
        if (current == this) current = null;
        inArea = false;
        if (leaderboard != null) leaderboard.onEnd.RemoveListener(LeaderboardDone);
        if (activity != null) activity.onStartEvent.RemoveListener(ActivityStarted);
    }


    bool startingAtRing; // ( the start ring starting the activity : already here , no teleport )

    // the activity started from its slides ( X on the person's , or after its retry slides ) : to the race , once
    // the slides have let the bird go
    void ActivityStarted()
    {
        if (startingAtRing || inRace) return;
        StartCoroutine(ToRaceAfterSlides());
    }

    System.Collections.IEnumerator ToRaceAfterSlides()
    {
        while (activity.inSlide) yield return null;
        yield return null; // ( the slide's let go of the bird )
        SendBack();
    }


    public void GatherRings()
    {
        rings.Clear();
        bends.RemoveAll(b => b.ring == null);
        pickups = extras != null ? new List<RaceTimePickup>(extras.GetComponentsInChildren<RaceTimePickup>(true)) : new List<RaceTimePickup>();

        // the points' rings , in order along the path
        if (HasKnots)
        {
            foreach (var k in knots)
            {
                if (k.ring != null) rings.Add(k.ring);
            }
            return;
        }

        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child != extras) rings.Add(child);
        }
    }


    public void ResetRace()
    {
        inRace = false;
        inRaceVal = 0;
        if (leaving) StopLeaving(null);
        if (kind == Kind.Timed && God.wren != null) God.wren.interfaceUtils.SetRingValue(1, 0);
        if (particles != null) particles.End();
        ShowPickups(false);
        ShowRing(0);
    }


    void ShowPickups(bool on)
    {
        foreach (var p in pickups) if (p != null) p.gameObject.SetActive(on && kind == Kind.Timed);
    }


    // doing an activity ( or another race ) : this one's left alone till that's done
    bool Busy()
    {
        if (inRace) return false;
        var a = God.state != null ? God.state.currentlyActiveActivity : null;
        return AnyRacing || (a != null && a != activity && (a.doingActivity || a.inSlide));
    }


    void ShowRing(int index)
    {
        currentRing = index;
        for (int i = 0; i < rings.Count; i++)
        {
            rings[i].gameObject.SetActive(i == index);
        }
        if (lastSides.Length != rings.Count) lastSides = new float[rings.Count];
        for (int i = 0; i < rings.Count; i++) lastSides[i] = SideOf(i);

        // the torus sits on it , like the old races
        if (activeRing != null && index < rings.Count)
        {
            activeRing.transform.parent = rings[index];
            activeRing.transform.localPosition = Vector3.zero;
            activeRing.transform.localRotation = Quaternion.identity;
            activeRing.transform.localScale = Vector3.one * 50;
        }

        // the compass onto it
        if (inArea && God.wren != null)
        {
            God.wren.interfaceUtils.UpdatePointerState();
            God.wren.interfaceUtils.PingPointer(FocusPoint);
        }
    }


    // which side of the ring's plane the bird is on , negative is in front
    float SideOf(int index)
    {
        if (God.wren == null || index >= rings.Count) return 0;
        return Vector3.Dot(God.wren.transform.position - rings[index].position, rings[index].forward);
    }


    void Update()
    {
        if (God.wren == null || rings.Count == 0) return;

        // the board's up , or our activity's slides : the bird's not flying , nothing counts
        if (boardOurs || (activity != null && activity.inSlide)) return;

        bool busy = Busy();
        bool inside = inRace || (!busy && (God.wren.transform.position - rings[0].position).magnitude < areaRadius);
        if (inside && !inArea) EnterArea();
        if (!inside && inArea) ExitArea();
        if (busy) return;
        if (recovering) return; // ( being put back before a missed ring )

        if (inRace && UpdateLeaving()) return;

        // Timed : the meter running down
        if (inRace && kind == Kind.Timed)
        {
            timeLeft -= Time.deltaTime;
            God.wren.interfaceUtils.SetRingValue(1, Mathf.Clamp01(timeLeft / timeGiven));
            if (timeLeft <= 0)
            {
                DidNotComplete();
                return;
            }
            UpdatePickups();
        }

        // the ring to fly through next ( Timed : or any after it , skipping )
        int ahead = inRace && kind == Kind.Timed ? rings.Count - 1 : currentRing;
        for (int i = currentRing; i <= ahead; i++)
        {
            Transform ring = rings[i];
            float side = SideOf(i);
            bool crossed = lastSides[i] < 0 && side >= 0;
            lastSides[i] = side;
            if (!crossed) continue;

            Vector3 d = God.wren.transform.position - ring.position;
            Vector3 onPlane = d - ring.forward * Vector3.Dot(d, ring.forward);
            if (onPlane.magnitude <= radius * ring.lossyScale.x)
            {
                HitRing(i);
                return;
            }

            // missed it : crash , back to just before it , take off at it
            if (kind == Kind.Relaxed && inRace && !leaving && onPlane.magnitude <= missRange)
            {
                Debug.Log($"[Race] {name} missed ring {i} , back to it");
                StartCoroutine(MissedRing(i));
                return;
            }
        }
    }


    // too far from the path , or flying against it : counting down like leaving an activity . True if it ended the race
    bool UpdateLeaving()
    {
        Vector3 vel = God.wren.physics.rb.velocity;
        float away = PathDistance(God.wren.transform.position, out Vector3 along, out int piece, out Vector3 nearest);

        // with points , the particles stream round the piece of path we're by ( not the ring we're headed to )
        if (HasKnots) inRaceVal = (piece + .5f) / knots.Count;
        // ( against it : only once it's been a little while )
        if (Vector3.Dot(vel, along) >= -leaveAgainstSpeed) againstSince = Time.time;
        bool off = away > leaveDistance || Time.time - againstSince > leaveAgainstTime;

        if (off && !leaving)
        {
            leaving = true;
            leaveStart = Time.time;
            God.audio.Play(God.sounds.inActivityExitBeginClip, 1, 1);
            God.wren.interfaceUtils.warningText.text.text = "Leaving Race";
            God.wren.interfaceUtils.warningText.Ping();

            // the compass onto the way back
            if (wayBack == null)
            {
                wayBack = new GameObject("Way Back").transform;
                wayBack.parent = extras != null ? extras : transform.parent; // ( not us : it'd be a ring )
            }
            wayBack.position = nearest;
            God.wren.interfaceUtils.UpdatePointerState();
            God.wren.interfaceUtils.PingPointer(wayBack);
        }
        else if (!off && leaving)
        {
            StopLeaving("Returned");
        }

        if (!leaving) return false;

        wayBack.position = nearest;
        float v = (Time.time - leaveStart) / leaveTime;
        God.wren.interfaceUtils.warningText.text.text = " " + Mathf.Floor((1 - v) * leaveTime * 100) / 100;
        God.wren.interfaceUtils.warningText.SetFade(Mathf.Sin(v * 100) + 1);
        God.wren.interfaceUtils.SetRingValue(2, 1 - v);
        God.wren.interfaceUtils.SetRingFade(2, Mathf.Sin(v * 100) + 1);

        if (v < 1) return false;

        Debug.Log($"[Race] {name} left , race over");
        StopLeaving("Race Exited");
        if (kind == Kind.Timed)
        {
            DidNotComplete();
        }
        else
        {
            Sound(God.sounds.raceFailedClip, God.sounds.inActivityFullExitedClip);
            ResetRace();
            if (activity != null && activity.doingActivity) activity.QuitActivity();
        }
        return true;
    }


    void StopLeaving(string text)
    {
        leaving = false;
        God.wren.interfaceUtils.UpdatePointerState(); // ( the compass back onto the ring )
        God.wren.interfaceUtils.SetRingValue(2, 0);
        God.wren.interfaceUtils.SetRingFade(2, 0);
        if (text == null) return;
        God.wren.interfaceUtils.warningText.text.text = text;
        God.wren.interfaceUtils.warningText.Ping();
    }


    // how far p is from the nearest point on the path , which way the path goes there , which piece it's on , and where
    float PathDistance(Vector3 p, out Vector3 along, out int piece, out Vector3 nearest)
    {
        const int steps = 16;
        float best = float.MaxValue;
        along = rings[0].forward;
        piece = 0;
        nearest = rings[0].position;

        for (int i = 0; i < Segments; i++)
        {
            Vector3 last = SegmentPoint(i, 0);
            for (int s = 1; s <= steps; s++)
            {
                Vector3 point = SegmentPoint(i, (float)s / steps);
                float d = (point - p).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    along = (point - last).normalized;
                    piece = i;
                    nearest = point;
                }
                last = point;
            }
        }

        return Mathf.Sqrt(best);
    }


    // like an activity area : the compass onto just us , pinged
    void EnterArea()
    {
        inArea = true;
        current = this;

        if (!discovered)
        {
            discovered = true;
            SaveState();
        }

        // an activity : its area ( its sound , the compass , its in area objects )
        if (activity != null)
        {
            activity.OnActivityAreaEntered();
            return;
        }

        God.audio.Play(God.sounds.activityEnterClip, 1, 1);
        God.wren.interfaceUtils.UpdatePointerState();
        God.wren.interfaceUtils.PingPointer(FocusPoint);
    }


    // out : the compass back onto everything , and one ping of it all for free
    void ExitArea()
    {
        inArea = false;
        if (current == this) current = null;

        if (activity != null)
        {
            activity.OnActivityAreaExited();
            return;
        }

        God.audio.Play(God.sounds.activityAreaExitedClip, 1, 1);
        God.wren.interfaceUtils.UpdatePointerState();
        God.wren.interfaceUtils.PingAll();
    }


    // a miss : the bird crashes where it is , is carried back quick ( the clock still running ) to just before the ring ,
    // facing it , and takes off through it
    System.Collections.IEnumerator MissedRing(int i)
    {
        recovering = true;
        var w = God.wren;
        Sound(God.sounds.raceRingMissedClip, God.sounds.hitGroundClip);
        w.state.HitGround();
        w.physics.rb.isKinematic = true;

        Transform ring = rings[i];
        Vector3 from = w.transform.position, to = ring.position - ring.forward * missBackDistance;
        Quaternion fromRot = w.transform.rotation, toRot = Quaternion.LookRotation(ring.forward, Vector3.up);

        for (float t = 0; t < missLerpTime && inRace; t += Time.deltaTime)
        {
            float e = Mathf.SmoothStep(0, 1, t / missLerpTime);
            w.PhaseShift(Vector3.Lerp(from, to, e));
            w.transform.rotation = w.physics.rb.rotation = Quaternion.Slerp(fromRot, toRot, e);
            yield return null;
        }

        if (inRace)
        {
            w.PhaseShift(to);
            w.transform.rotation = w.physics.rb.rotation = toRot;
        }
        w.physics.rb.velocity = Vector3.zero;
        w.state.TakeOff(); // ( not kinematic again )
        if (inRace) ShowRing(i); // ( where it is now : behind it , so going through counts )
        recovering = false;
    }


    // the race's sound , else the older one ( if there is )
    void Sound(AudioClip clip, AudioClip orThat = null, AudioClip[] orThese = null)
    {
        if (clip == null) clip = orThat;
        if (clip != null) God.audio.Play(clip, 1, 1);
        else if (orThese != null && orThese.Length > 0) God.audio.Play(orThese);
    }


    void HitRing(int index, bool missed = false)
    {
        if (index == 0)
        {
            // an activity : started here ( no slides ) , unless its slides started it already . Can't : no race
            startingAtRing = true;
            bool cant = activity != null && !activity.doingActivity && !activity.StartMidway();
            startingAtRing = false;
            if (cant) return;

            inRace = true;
            raceStartTime = Time.time;
            if (!missed && God.sounds.raceStartedClip != null) { Sound(God.sounds.raceStartedClip); missed = true; } // ( instead of the ring hit )
            againstSince = Time.time;
            if (particles != null) particles.Begin();
            if (kind == Kind.Timed)
            {
                ringTimes = RingTimes();
                bonus = 0;
                ShowPickups(true);
            }
        }

        if (index == rings.Count - 1)
        {
            FinishRace();
            return;
        }

        if (!missed) Sound(God.sounds.raceRingHitClip, null, God.sounds.ringHitSounds);
        ShowRing(index + 1);
        if (!HasKnots) inRaceVal = (float)currentRing / rings.Count;

        // Timed : the meter full again , with the time to the next ring
        if (kind == Kind.Timed)
        {
            bonus = Mathf.Min(bonus, Mathf.Max(timeLeft, 0)); // ( what's left of the pickups' seconds )
            timeGiven = timeLeft = ringTimes[index + 1] * timeSlack + bonus;
            bonus = 0;
        }
    }


    // Timed : flying by a time pickup adds its seconds ( gone till the next race )
    void UpdatePickups()
    {
        Vector3 pos = God.wren.transform.position;
        foreach (var p in pickups)
        {
            if (p == null || !p.gameObject.activeSelf || (p.transform.position - pos).magnitude > p.radius) continue;

            p.gameObject.SetActive(false);
            timeLeft += p.seconds;
            bonus += p.seconds;
            timeGiven = Mathf.Max(timeGiven, timeLeft);
            Sound(God.sounds.raceCollectablePickedUpClip, null, God.sounds.pointCollectedSounds);
            God.wren.interfaceUtils.warningText.text.text = "+" + p.seconds + "s";
            God.wren.interfaceUtils.warningText.Ping();
        }
    }


    // seconds from the ring before to each ring ( [0] is 0 ) : from the recorded flight , else the path at fallback speed
    public List<float> RingTimes()
    {
        var times = new List<float> { 0 };
        int from = 0;
        float last = flight != null && flight.points.Count > 1 ? flight.TimeAt(rings[0].position, ref from) : 0;

        for (int i = 1; i < rings.Count; i++)
        {
            if (flight != null && flight.points.Count > 1)
            {
                float now = flight.TimeAt(rings[i].position, ref from);
                times.Add(Mathf.Max(now - last, 1));
                last = now;
            }
            else
            {
                float length = 0;
                for (int s = 1; s <= 16; s++) length += (PathPoint(i - 1, s / 16f) - PathPoint(i - 1, (s - 1) / 16f)).magnitude;
                times.Add(Mathf.Max(length / fallbackSpeed, 1));
            }
        }
        return times;
    }


    // Timed , out of time : the board with Did Not Complete on top ( nothing posted ) , on from there or retry
    void DidNotComplete()
    {
        Debug.Log($"[Race] {name} did not complete ( reached ring {currentRing} )");
        Sound(God.sounds.raceFailedClip, God.sounds.inActivityFullExitedClip);

        string top = "<color=#f64>DID NOT COMPLETE</color>\n\n";
        string mine = MyTimesText(-1, 0);
        bool steam = !string.IsNullOrEmpty(saveID) && SteamLeaderboards.Init();

        if (steam)
        {
            SteamLeaderboards.Fetch("race_" + saveID, leaderboardLength, entries =>
            {
                if (leaderboard == null) return;
                string text = "";
                foreach (var e in entries) text += Line(e.rank, e.name, e.time, e.you) + "\n";
                leaderboard.text = top + text + mine;
            });
        }
        else
        {
            if (scores.Count == 0) FakeScores();
            foreach (var s in scores) s.you = false;
        }

        ResetRace();
        finishedTime = -1;
        ShowBoard(top + (steam ? "...\n" : LeaderboardText() + "\n") + mine);
    }


    // the end board , Continue ( on from here ) or Retry ( back near the start )
    void ShowBoard(string text)
    {
        if (leaderboard == null)
        {
            BoardDone(false);
            return;
        }
        boardOurs = true;
        leaderboard.hold = false;
        leaderboard.xSkips = true;
        leaderboard.time = boardTime;
        leaderboard.circleEnds = !RetrySlides;
        leaderboard.continueText = RetrySlides ? "X : Continue" : "X : Retry";
        leaderboard.circleText = "O : Continue";
        leaderboard.text = text;
        leaderboard.ResetDone();
        leaderboard.Begin();
    }


    void LeaderboardDone()
    {
        if (!boardOurs) return;
        boardOurs = false;
        BoardDone(!RetrySlides && leaderboard.pressed); // ( X retries , Circle or the time running out flies on )
    }


    float finishedTime = -1; // ( the run the board's for : -1 = did not complete )

    // after the board ( or straight away , none ) : retry puts you back near the start , then the activity's
    // finished ( its time tier : crystals , complete slides ) or failed
    void BoardDone(bool retry)
    {
        if (retry) SendBack();
        if (activity == null) return;

        if (activity.doingActivity)
        {
            if (finishedTime < 0)
            {
                activity.StraightFail();
            }
            else
            {
                activity.activityStartTime = Time.time - finishedTime; // ( its tiers go by the race's time )
                activity.SetCompleteAmount(activity.amountToComplete);
            }
        }

        if (RetrySlides) StartCoroutine(RetrySlidesWhenFree());
    }


    // its retry slides ( Restart Slides ) once its complete / failure slides and the crystals going in are done :
    // X on the last retries ( started again : to the restart point ) , Circle ( Can Cancel ) flies on from here
    System.Collections.IEnumerator RetrySlidesWhenFree()
    {
        for (int i = 0; i < 2; i++)
        {
            yield return new WaitForSeconds(.5f); // ( a drop starting up after the slides )
            while (activity.inSlide || CrystalDrop.AnyDropping) yield return null;
        }
        activity.OnRestartBegin();
    }


    // near the start , not in it ( stopped , facing it ) : to go again or not
    void SendBack()
    {
        if (restartPoint == null)
        {
            restartPoint = new GameObject("Restart Point").transform;
            restartPoint.parent = extras != null ? extras : transform.parent; // ( not us : it'd be a ring )
            restartPoint.position = rings[0].position - rings[0].forward * restartDistance;
            restartPoint.rotation = Quaternion.LookRotation(rings[0].forward, Vector3.up);
        }

        God.wren.PhaseShift(restartPoint);
        God.wren.physics.rb.velocity = Vector3.zero;
        ShowRing(0); // ( where we are now , so arriving behind it doesn't count as crossing it )
    }


    void FinishRace()
    {
        float time = Time.time - raceStartTime;
        Debug.Log($"[Race] {name} finished in {time:0.00}s");

        float lastBest = bestTime;
        bool newBest = lastBest > 0 && time < lastBest && God.sounds.raceNewHighScoreClip != null;
        Sound(newBest ? God.sounds.raceNewHighScoreClip : God.sounds.raceFinishedClip, God.sounds.raceEndSound);
        timesCompleted++;
        if (bestTime <= 0 || time < bestTime) bestTime = time;
        myTimes.Add(time);
        myTimes.Sort();
        if (myTimes.Count > myTimesLength) myTimes.RemoveRange(myTimesLength, myTimes.Count - myTimesLength);
        SaveState();
        string mine = MyTimesText(time, lastBest);

        // Steam : your time goes up , and the board fills from it when it's back
        bool steam = !string.IsNullOrEmpty(saveID) && SteamLeaderboards.Init();
        if (steam)
        {
            SteamLeaderboards.PostAndFetch("race_" + saveID, time, leaderboardLength, entries =>
            {
                if (leaderboard == null) return;
                string text = "";
                foreach (var e in entries) text += Line(e.rank, e.name, e.time, e.you) + "\n";
                leaderboard.text = text + mine;
            });
        }
        else
        {
            if (scores.Count == 0) FakeScores();
            foreach (var s in scores) s.you = false;
            scores.Add(new Score { name = "YOU", time = time, you = true });
            scores.Sort((a, b) => a.time.CompareTo(b.time));
        }

        finishedTime = time;
        ShowBoard((steam ? "...\n" : LeaderboardText() + "\n") + mine);
        ResetRace();
    }


    public string LeaderboardText()
    {
        string text = "";
        for (int i = 0; i < scores.Count && i < leaderboardLength; i++)
        {
            Score s = scores[i];
            text += Line(i + 1, s.name, s.time, s.you) + "\n";
        }
        return text.TrimEnd('\n');
    }


    // your own fastest under the board , this run blue with how far off your best it was ( time < 0 : no run , just them )
    string MyTimesText(float time, float lastBest)
    {
        if (time < 0 && myTimes.Count == 0) return "";

        string text = "\nYOUR TIMES\n";
        bool shown = false;
        for (int i = 0; i < myTimes.Count; i++)
        {
            bool now = !shown && Mathf.Approximately(myTimes[i], time);
            shown |= now;
            text += Line(i + 1, "", myTimes[i], now) + "\n";
        }
        if (time < 0) return text;
        if (!shown) text += Line(0, "", time, true) + "\n";

        if (lastBest <= 0) return text + "FIRST FINISH";
        return text + (time < lastBest ? $"NEW BEST  -{lastBest - time:0.00}" : $"+{time - lastBest:0.00} off your best");
    }


    // "3.  ABC   1:02.50" , yours blue ( rank 0 : no rank )
    public static string Line(int rank, string who, float time, bool you)
    {
        string line = (rank > 0 ? rank + ".  " : "") + $"{who}   {Mathf.FloorToInt(time / 60)}:{time % 60:00.00}";
        return you ? "<color=#4af>" + line + "</color>" : line;
    }


    // some made up scores to start with : three letters , times round how long the path is
    public void FakeScores()
    {
        GatherRings();

        float length = 0;
        for (int i = 0; i < rings.Count - 1; i++)
        {
            Vector3 last = rings[i].position;
            for (int j = 1; j <= 20; j++)
            {
                Vector3 p = PathPoint(i, j / 20f);
                length += (p - last).magnitude;
                last = p;
            }
        }

        const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        scores.Clear();
        for (int i = 0; i < 8; i++)
        {
            string n = "";
            for (int j = 0; j < 3; j++) n += letters[Random.Range(0, letters.Length)];
            scores.Add(new Score { name = n, time = length / Random.Range(30f, 70f) });
        }
        scores.Sort((a, b) => a.time.CompareTo(b.time));

        if (leaderboard != null) leaderboard.text = LeaderboardText();
    }


    // the path from ring i to the next , t 0 - 1
    public Vector3 PathPoint(int i, float t)
    {
        if (HasKnots)
        {
            int a = KnotOf(rings[i]), b = KnotOf(rings[i + 1]);
            float f = Mathf.Lerp(a, b, t);
            int k = Mathf.Min(Mathf.FloorToInt(f), Mathf.Max(a, b - 1));
            return KnotPoint(k, f - k);
        }

        Controls(i, out Vector3 c1, out Vector3 c2);
        return Helpers.cubicCurve(t, rings[i].position, c1, c2, rings[i + 1].position);
    }


    // the two handles of the path from ring i to the next : along each ring's forward , their set lengths
    public void Controls(int i, out Vector3 c1, out Vector3 c2)
    {
        Transform a = rings[i];
        Transform b = rings[i + 1];
        DefaultControls(a, b, out c1, out c2);

        Bend bendA = BendOf(a);
        Bend bendB = BendOf(b);
        if (bendA != null && bendA.outLength > 0) c1 = a.position + a.forward * bendA.outLength;
        if (bendB != null && bendB.inLength > 0) c2 = b.position - b.forward * bendB.inLength;
    }


    public Bend BendOf(Transform ring)
    {
        return bends.Find(x => x.ring == ring);
    }


    public static void DefaultControls(Transform a, Transform b, out Vector3 c1, out Vector3 c2)
    {
        float d = (a.position - b.position).magnitude;
        c1 = a.position + a.forward * d / 3;
        c2 = b.position - b.forward * d / 3;
    }


    // a ring's handle dragged to here ( out = the one in front ) : the ring turns to face along it ,
    // and that side gets its length . The other side stays in a line , its own length
    public void SetHandle(Transform ring, Vector3 handle, bool isOut)
    {
        Vector3 dir = isOut ? handle - ring.position : ring.position - handle;
        if (dir.magnitude < .001f) return;

        Bend bend = BendOf(ring);
        if (bend == null)
        {
            bend = new Bend { ring = ring };
            bends.Add(bend);
        }

        ring.rotation = Quaternion.LookRotation(dir, Vector3.up);
        if (isOut) bend.outLength = dir.magnitude;
        else bend.inLength = dir.magnitude;
    }


    /*
        The points' path : between each point and the next a curve leaving each along its direction
    */

    // the whole path , in pieces : between points if it has them , else between rings
    public int Segments => HasKnots ? knots.Count - 1 : rings.Count - 1;
    public Vector3 SegmentPoint(int s, float t) => HasKnots ? KnotPoint(s, t) : PathPoint(s, t);

    public Vector3 KnotPosition(int k) => transform.TransformPoint(knots[k].position);

    public int KnotOf(Transform ring) => knots.FindIndex(k => k.ring == ring);

    // which way the path goes through point k ( its own direction , else smooth through its neighbors )
    public Vector3 KnotDirection(int k)
    {
        if (knots[k].direction != Vector3.zero) return transform.TransformDirection(knots[k].direction).normalized;
        Vector3 before = KnotPosition(Mathf.Max(k - 1, 0));
        Vector3 after = KnotPosition(Mathf.Min(k + 1, knots.Count - 1));
        Vector3 d = after - before;
        return d.sqrMagnitude > 0 ? d.normalized : transform.forward;
    }

    public void KnotControls(int k, out Vector3 c1, out Vector3 c2)
    {
        Vector3 a = KnotPosition(k), b = KnotPosition(k + 1);
        float d = (b - a).magnitude / 3;
        c1 = a + KnotDirection(k) * (knots[k].outLength > 0 ? knots[k].outLength : d);
        c2 = b - KnotDirection(k + 1) * (knots[k + 1].inLength > 0 ? knots[k + 1].inLength : d);
    }

    public Vector3 KnotPoint(int k, float t)
    {
        KnotControls(k, out Vector3 c1, out Vector3 c2);
        return Helpers.cubicCurve(t, KnotPosition(k), c1, c2, KnotPosition(k + 1));
    }

    // point k's turn : facing along the path , rolled by its up
    public Quaternion KnotRotation(int k)
    {
        Vector3 up = knots[k].up != Vector3.zero ? transform.TransformDirection(knots[k].up) : Vector3.up;
        return Quaternion.LookRotation(KnotDirection(k), up);
    }

    public float KnotScale(int k) => knots[k].scale > 0 ? knots[k].scale : 1;

    // a scale 1 ring's size ( the Ring prefab's )
    public Vector3 RingBaseScale => ringPrefab != null ? ringPrefab.transform.localScale : Vector3.one * 85;

    // the rings onto their points : facing along the path , their sizes
    public void PlaceRings()
    {
        for (int k = 0; k < knots.Count; k++)
        {
            if (knots[k].ring == null) continue;
            knots[k].ring.SetPositionAndRotation(KnotPosition(k), KnotRotation(k));
            knots[k].ring.localScale = RingBaseScale * KnotScale(k);
        }
    }

    // point k turned to this ( world ) : it faces its forward ( no longer smooth by itself ) , rolled by its up
    public void SetKnotRotation(int k, Quaternion rotation)
    {
        knots[k].direction = transform.InverseTransformDirection(rotation * Vector3.forward);
        knots[k].up = transform.InverseTransformDirection(rotation * Vector3.up);
    }

    // its handle's length , out ( in front ) or in ( behind ) , as it is now ( set or a third of the way )
    public float KnotLength(int k, bool isOut)
    {
        float set = isOut ? knots[k].outLength : knots[k].inLength;
        if (set > 0) return set;
        int other = isOut ? Mathf.Min(k + 1, knots.Count - 1) : Mathf.Max(k - 1, 0);
        return (KnotPosition(other) - KnotPosition(k)).magnitude / 3;
    }

    // for the particles : each piece's start , way , and the handles leaving it and coming into it
    public int PathCount => HasKnots ? knots.Count : rings.Count;

    public void PathEntry(int i, out Vector3 pos, out Vector3 fwd, out Vector3 outC, out Vector3 inC)
    {
        pos = HasKnots ? KnotPosition(i) : rings[i].position;
        fwd = HasKnots ? KnotDirection(i) : rings[i].forward;
        outC = inC = pos;
        Vector3 c1, c2;
        if (i < PathCount - 1)
        {
            if (HasKnots) KnotControls(i, out c1, out c2); else Controls(i, out c1, out c2);
            outC = c1;
        }
        if (i > 0)
        {
            if (HasKnots) KnotControls(i - 1, out c1, out c2); else Controls(i - 1, out c1, out c2);
            inC = c2;
        }
    }


    // point k's handle dragged to here ( world ) : the point faces along it , and that side gets its length
    public void SetKnotHandle(int k, Vector3 handle, bool isOut)
    {
        Vector3 p = KnotPosition(k);
        Vector3 dir = isOut ? handle - p : p - handle;
        if (dir.magnitude < .001f) return;
        knots[k].direction = transform.InverseTransformDirection(dir.normalized);
        if (isOut) knots[k].outLength = dir.magnitude;
        else knots[k].inLength = dir.magnitude;
    }

    public void AutoKnot(int k)
    {
        knots[k].direction = knots[k].up = Vector3.zero;
        knots[k].inLength = knots[k].outLength = 0;
    }

    // point k to here ( world ) , and the ones within radius of where it was with it , less the farther they are
    public void MoveKnot(int k, Vector3 to, float radius)
    {
        Vector3 from = KnotPosition(k);
        Vector3 delta = transform.InverseTransformVector(to - from);
        for (int j = 0; j < knots.Count; j++)
        {
            float w = j == k ? 1 : radius > 0 ? 1 - Mathf.Clamp01((KnotPosition(j) - from).magnitude / radius) : 0;
            knots[j].position += delta * w * w * (3 - 2 * w); // ( smoothstep )
        }
    }

    // each point toward between its neighbors ( within radius of point center , or all if center < 0 ) , not the ends
    public void SmoothKnots(int center, float radius, float amount)
    {
        var was = knots.ConvertAll(k => k.position);
        Vector3 c = center >= 0 ? KnotPosition(center) : Vector3.zero;
        for (int k = 1; k < knots.Count - 1; k++)
        {
            float w = center < 0 ? 1 : radius > 0 ? 1 - Mathf.Clamp01((KnotPosition(k) - c).magnitude / radius) : (k == center ? 1 : 0);
            knots[k].position = Vector3.Lerp(was[k], (was[k - 1] + was[k + 1]) / 2, amount * w);
        }
    }

    // a new point in the middle of the piece after point k ( it's on the curve , so the curve barely changes )
    public int InsertKnot(int k)
    {
        var knot = new Knot { position = transform.InverseTransformPoint(KnotPoint(k, .5f)) };
        if (knots[k].outLength > 0) knots[k].outLength /= 2;
        if (knots[k + 1].inLength > 0) knots[k + 1].inLength /= 2;
        knots.Insert(k + 1, knot);
        return k + 1;
    }

    // point k gone , and the points either side nudged so the curve stays as close as it can to what it was
    // ( take its ring off first )
    public void DeleteKnot(int k)
    {
        if (knots.Count <= 2 || knots[k].ring != null) return;

        int from = Mathf.Max(k - 2, 0), to = Mathf.Min(k + 2, knots.Count - 1);
        const int samples = 24;
        var before = new Vector3[samples + 1];
        for (int s = 0; s <= samples; s++) before[s] = Along(from, to, (float)s / samples);

        knots.RemoveAt(k);
        to--;

        // the neighbors ( not the ends ) moved downhill on how far the new curve is from the old
        var free = new List<int>();
        if (k - 1 > 0) free.Add(k - 1);
        if (k < knots.Count - 1) free.Add(k);

        float Error()
        {
            float e = 0;
            for (int s = 0; s <= samples; s++) e += (Along(from, to, (float)s / samples) - before[s]).sqrMagnitude;
            return e;
        }

        float step = (KnotPosition(from) - KnotPosition(to)).magnitude * .05f + .01f;
        for (int iter = 0; iter < 60; iter++)
        {
            foreach (int f in free)
            {
                for (int axis = 0; axis < 3; axis++)
                {
                    float e = Error();
                    Vector3 nudge = Vector3.zero;
                    nudge[axis] = step;
                    knots[f].position += nudge;
                    if (Error() < e) continue;
                    knots[f].position -= nudge * 2;
                    if (Error() < e) continue;
                    knots[f].position += nudge;
                }
            }
            step *= .93f;
        }
    }

    // points from the rings as they are : one on each , with its direction + lengths , so the path doesn't change
    public void MakeKnotsFromRings()
    {
        GatherRings();
        var made = new List<Knot>();
        for (int i = 0; i < rings.Count; i++)
        {
            Bend bend = BendOf(rings[i]);
            made.Add(new Knot
            {
                position = transform.InverseTransformPoint(rings[i].position),
                ring = rings[i],
                direction = transform.InverseTransformDirection(rings[i].forward),
                up = transform.InverseTransformDirection(rings[i].up),
                inLength = bend != null ? bend.inLength : 0,
                outLength = bend != null ? bend.outLength : 0,
                scale = rings[i].localScale.x / RingBaseScale.x,
            });
        }
        knots = made;
    }

    // points along the recorded flight , every spacing meters , and the rings onto the nearest ones ( in order )
    public void MakeKnotsFromFlight(float spacing)
    {
        if (flight == null || flight.points.Count < 2) return;
        GatherRings();
        var old = new List<Transform>(rings);

        var made = new List<Knot> { new Knot { position = transform.InverseTransformPoint(flight.points[0]) } };
        Vector3 last = flight.points[0];
        for (int i = 1; i < flight.points.Count; i++)
        {
            bool end = i == flight.points.Count - 1;
            if ((flight.points[i] - last).magnitude < spacing && !end) continue;
            last = flight.points[i];
            made.Add(new Knot { position = transform.InverseTransformPoint(last) });
        }
        knots = made;

        int from = 0;
        foreach (var ring in old)
        {
            int best = -1;
            float bestD = float.MaxValue;
            for (int k = from; k < knots.Count; k++)
            {
                float d = (KnotPosition(k) - ring.position).sqrMagnitude;
                if (knots[k].ring == null && d < bestD) { bestD = d; best = k; }
            }
            if (best < 0) break;
            knots[best].ring = ring;
            knots[best].scale = ring.localScale.x / RingBaseScale.x; // ( keeps its size )
            from = best + 1;
        }
        PlaceRings();
        GatherRings();
    }


    // along the points' path from point a to point b , u 0 - 1 ( even in points , not distance )
    Vector3 Along(int a, int b, float u)
    {
        float f = Mathf.Lerp(a, b, u);
        int k = Mathf.Min(Mathf.FloorToInt(f), b - 1);
        return KnotPoint(k, f - k);
    }


#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (!Application.isPlaying) GatherRings();

        // Timed : how long each ring gives you , on its label
        var times = kind == Kind.Timed && rings.Count > 1 && !rings.Contains(null) ? RingTimes() : null;

        for (int i = 0; i < rings.Count; i++)
        {
            Transform r = rings[i];
            if (r == null) continue;

            Handles.color = i == 0 ? Color.green : i == rings.Count - 1 ? Color.red : Color.yellow;
            Handles.DrawWireDisc(r.position, r.forward, radius * r.lossyScale.x);
            Handles.DrawLine(r.position, r.position + r.forward * radius * r.lossyScale.x);
            Handles.Label(r.position, (i == 0 ? "Start" : i == rings.Count - 1 ? "Finish" : i.ToString())
                                      + (times != null && i > 0 ? $"  {times[i] * timeSlack:0.0}s" : ""));

            if (i == 0)
            {
                Handles.color = new Color(0, 1, 0, .3f);
                Handles.DrawWireDisc(r.position, Vector3.up, areaRadius);
            }

        }

        // the path , white ( through the points if it has them , else ring to ring )
        if (!rings.Contains(null) && (HasKnots || rings.Count > 1))
        {
            Gizmos.color = Color.white;
            for (int s = 0; s < Segments; s++)
            {
                Vector3 last = SegmentPoint(s, 0);
                for (int j = 1; j <= 20; j++)
                {
                    Vector3 p = SegmentPoint(s, j / 20f);
                    Gizmos.DrawLine(last, p);
                    last = p;
                }
            }
        }

        // the recorded flight , orange
        if (flight != null)
        {
            Gizmos.color = new Color(1, .5f, 0, .6f);
            for (int i = 1; i < flight.points.Count; i++) Gizmos.DrawLine(flight.points[i - 1], flight.points[i]);
        }
    }
#endif
}
