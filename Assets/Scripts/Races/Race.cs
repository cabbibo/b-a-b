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
    Crossing outside the radius does nothing yet ( Races 3 will deal with misses ).

    Extras ( a child , not a ring ) holds what isn't a ring :

        Active Ring  : the old races' torus + particles , sat on the ring to fly through next
        Leaderboard  : a text with a PauseAndLookAt on it . At the finish the scores go in it ,
                       and the camera looks at it ( its target , distance , sway ) till X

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

    Build them with Bird Island > Race Builder.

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

    [Header("Area")]
    [Tooltip("Inside this far from the start ring ( or racing ) , the compass only shows the race")]
    public float areaRadius = 400;
    public bool inArea;

    // the race whose area we're in ( or racing ) , and all of them , for the compass
    public static Race current;
    public static readonly List<Race> all = new List<Race>();

    // what the compass points at in the area : the ring to fly through next
    public Transform FocusPoint => rings.Count > 0 ? rings[currentRing] : transform;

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
        Saved : found it ( been in its area ) , how many times finished , the best time . Under Save ID
        ( filled in for you , keep it unique ) . Window > Game State Presets shows + sets them
    */
    [Header("Saved")]
    [Tooltip("What it saves under. Filled in for you : keep it unique ( duplicating one gets a new one )")]
    public string saveID;

    [System.NonSerialized] public bool discovered;
    [System.NonSerialized] public int timesCompleted;
    [System.NonSerialized] public float bestTime; // 0 = never finished

    string Key(string what) => "Race_" + saveID + "_" + what;

    public void LoadState()
    {
        discovered = PlayerPrefs.GetInt(Key("Discovered"), 0) == 1;
        timesCompleted = PlayerPrefs.GetInt(Key("TimesCompleted"), 0);
        bestTime = PlayerPrefs.GetFloat(Key("BestTime"), 0);
    }

    public void SaveState()
    {
        if (string.IsNullOrEmpty(saveID)) return;
        PlayerPrefs.SetInt(Key("Discovered"), discovered ? 1 : 0);
        PlayerPrefs.SetInt(Key("TimesCompleted"), timesCompleted);
        PlayerPrefs.SetFloat(Key("BestTime"), bestTime);
    }

    public void ResetSavedState()
    {
        discovered = false;
        timesCompleted = 0;
        bestTime = 0;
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

    float lastSide;


    void OnEnable()
    {
        all.Add(this);
        inArea = false;
        LoadState();
        GatherRings();
        ResetRace();
    }


    void OnDisable()
    {
        all.Remove(this);
        if (current == this) current = null;
        inArea = false;
    }


    public void GatherRings()
    {
        rings.Clear();
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child != extras) rings.Add(child);
        }
        bends.RemoveAll(b => b.ring == null);
    }


    public void ResetRace()
    {
        inRace = false;
        inRaceVal = 0;
        if (particles != null) particles.End();
        ShowRing(0);
    }


    void ShowRing(int index)
    {
        currentRing = index;
        for (int i = 0; i < rings.Count; i++)
        {
            rings[i].gameObject.SetActive(i == index);
        }
        lastSide = SideOf(index);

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

        bool inside = inRace || (God.wren.transform.position - rings[0].position).magnitude < areaRadius;
        if (inside && !inArea) EnterArea();
        if (!inside && inArea) ExitArea();

        Transform ring = rings[currentRing];
        float side = SideOf(currentRing);

        if (lastSide < 0 && side >= 0)
        {
            Vector3 d = God.wren.transform.position - ring.position;
            Vector3 onPlane = d - ring.forward * Vector3.Dot(d, ring.forward);
            if (onPlane.magnitude <= radius * ring.lossyScale.x)
            {
                HitRing();
                return;
            }
        }

        lastSide = side;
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
        God.audio.Play(God.sounds.activityEnterClip, 1, 1);
        God.wren.interfaceUtils.UpdatePointerState();
        God.wren.interfaceUtils.PingPointer(FocusPoint);
    }


    // out : the compass back onto everything , and one ping of it all for free
    void ExitArea()
    {
        inArea = false;
        if (current == this) current = null;
        God.audio.Play(God.sounds.activityAreaExitedClip, 1, 1);
        God.wren.interfaceUtils.UpdatePointerState();
        God.wren.interfaceUtils.PingAll();
    }


    void HitRing()
    {
        if (currentRing == 0)
        {
            inRace = true;
            raceStartTime = Time.time;
            if (particles != null) particles.Begin();
        }

        if (currentRing == rings.Count - 1)
        {
            FinishRace();
            return;
        }

        God.audio.Play(God.sounds.ringHitSounds);
        ShowRing(currentRing + 1);
        inRaceVal = (float)currentRing / rings.Count;
    }


    void FinishRace()
    {
        float time = Time.time - raceStartTime;
        God.audio.Play(God.sounds.raceEndSound);
        Debug.Log($"[Race] {name} finished in {time:0.00}s");

        timesCompleted++;
        if (bestTime <= 0 || time < bestTime) bestTime = time;
        SaveState();

        // Steam : your time goes up , and the board fills from it when it's back
        bool steam = !string.IsNullOrEmpty(saveID) && SteamLeaderboards.Init();
        if (steam)
        {
            SteamLeaderboards.PostAndFetch("race_" + saveID, time, leaderboardLength, entries =>
            {
                if (leaderboard == null) return;
                string text = "";
                foreach (var e in entries) text += Line(e.rank, e.name, e.time, e.you) + "\n";
                leaderboard.text = text.TrimEnd('\n');
            });
        }
        else
        {
            if (scores.Count == 0) FakeScores();
            foreach (var s in scores) s.you = false;
            scores.Add(new Score { name = "YOU", time = time, you = true });
            scores.Sort((a, b) => a.time.CompareTo(b.time));
        }

        if (leaderboard != null)
        {
            leaderboard.text = steam ? Line(0, "YOU", time, true) + "\n\n..." : LeaderboardText();
            leaderboard.ResetDone();
            leaderboard.Begin();
        }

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


#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (!Application.isPlaying) GatherRings();

        for (int i = 0; i < rings.Count; i++)
        {
            Transform r = rings[i];
            if (r == null) continue;

            Handles.color = i == 0 ? Color.green : i == rings.Count - 1 ? Color.red : Color.yellow;
            Handles.DrawWireDisc(r.position, r.forward, radius * r.lossyScale.x);
            Handles.DrawLine(r.position, r.position + r.forward * radius * r.lossyScale.x);
            Handles.Label(r.position, i == 0 ? "Start" : i == rings.Count - 1 ? "Finish" : i.ToString());

            if (i == 0)
            {
                Handles.color = new Color(0, 1, 0, .3f);
                Handles.DrawWireDisc(r.position, Vector3.up, areaRadius);
            }

            if (i < rings.Count - 1 && rings[i + 1] != null)
            {
                Gizmos.color = Color.white;
                Vector3 last = r.position;
                for (int j = 1; j <= 20; j++)
                {
                    Vector3 p = PathPoint(i, j / 20f);
                    Gizmos.DrawLine(last, p);
                    last = p;
                }
            }
        }
    }
#endif
}
