using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;

public class WrenReverser : MonoBehaviour
{

    public Wren wren;

    // newest first. Rotation + velocity recorded alongside each position ( same index ), so a rewind
    // puts you back facing + moving the way you were
    public List<Vector3> previousPositions;
    public List<Quaternion> previousRotations = new List<Quaternion>();
    public List<Vector3> previousVelocities = new List<Vector3>();
    public int maxNumPositions = 100;

    public float spaceBetweenPositions = 3;

    public Vector3 lastPosition;


    [Tooltip("How many recorded positions one tap of rewind jumps back (each is Space Between Positions apart)")]
    public int positionsPerTap = 20;

    [Header("Disintegrate On Rewind")]
    [Tooltip("Explode, fly back to the point, then pull back together and carry on. Tapping again before you're back keeps you in pieces and heads on to the next point")]
    public bool disintegrateOnRewind = true;
    public float rewindTravelTime = .5f; // seconds to get there

    [Header("Rewind Path")]
    [Tooltip("After a rewind, the path you just undid is drawn ahead of you, then thins away. Rewinding again while it's showing adds on to it")]
    public Material pathMaterial; // empty = plain Sprites/Default
    public float pathWidth = .5f;
    public float pathFadeTime = 3;
    public int pathSmoothing = 6; // spline points between each recorded position
    [Tooltip("Rewinding again within this many seconds of landing carries on the last path from where you landed, without drawing the little bit you flew since")]
    public float pathChainTime = 1;

    LineRenderer pathLine;
    float pathStartTime;
    List<Vector3> pathPoints = new List<Vector3>(); // the rough points, from where we land out to the first rewind
    float landTime;            // when we last landed from a rewind
    int   recordedSinceLanding; // positions recorded since then

    // disintegrated, on the way to the rewind point
    bool       traveling;
    float      travelStartTime;
    Vector3    travelFrom;
    Quaternion travelFromRotation;
    Vector3    travelTo;
    Quaternion travelToRotation;
    Vector3    travelToVelocity;

    Transform landTarget; // so PhaseShift can carry the camera round to the new direction too


    // Todo:
    // Can move forward, but only until you overwrite the position with enough movement

    // one tap of rewind (Wren, D-Left) : jump back along the path you flew, tap again to go further
    public void Rewind()
    {
        if (previousPositions.Count == 0)
        {
            return;
        }

        // only just landed from the last rewind : carry on its path from where we landed, leaving out the bit flown since
        bool chaining = !traveling && pathLine != null && pathLine.enabled && pathPoints.Count > 0 &&
                        Time.time - landTime < pathChainTime;
        int skip = chaining ? recordedSinceLanding : 0;

        // the path we're undoing : from here ( or where we were headed, mid travel ), back through each position, to where we land
        var path = new List<Vector3> { traveling ? travelTo : chaining ? pathPoints[0] : wren.transform.position };

        // skip the in-between positions, land on the last one
        for (int i = 1; i < positionsPerTap && previousPositions.Count > 1; i++)
        {
            if (skip > 0) skip--; else path.Add(previousPositions[0]);
            RemoveNewest();
        }

        path.Add(previousPositions[0]);

        Vector3 position = previousPositions[0];
        Quaternion rotation = previousRotations[0];
        Vector3 velocity = previousVelocities[0];
        RemoveNewest();

        // drawn from where we landed, out ahead to where we were
        path.Reverse();

        // rewound again straight after ( chaining, or mid travel ) while the last path is still up : keep it on the end, all
        // the way to the first rewind. Not after flying on : this path ends where we are, that one starts back where we
        // landed, and joining them would draw a line back we never flew
        if ((chaining || traveling) && pathLine != null && pathLine.enabled && pathPoints.Count > 0)
        {
            int start = path[path.Count - 1] == pathPoints[0] ? 1 : 0;
            path.AddRange(pathPoints.GetRange(start, pathPoints.Count - start));
        }

        ShowPath(path);

        if (disintegrateOnRewind)
        {
            TravelTo(position, rotation, velocity);
        }
        else
        {
            LandAt(position, rotation, velocity);
        }
    }


    void ShowPath(List<Vector3> points)
    {
        if (points.Count < 2)
        {
            return;
        }

        if (pathLine == null)
        {
            var go = new GameObject("RewindPath");
            go.transform.SetParent(transform, false);

            pathLine = go.AddComponent<LineRenderer>();
            pathLine.useWorldSpace = true;
            pathLine.material = pathMaterial != null ? pathMaterial : new Material(Shader.Find("Sprites/Default"));
            pathLine.numCapVertices = 4;
            pathLine.numCornerVertices = 4;
        }

        pathPoints = points;

        var smooth = CatmullRom(points, Mathf.Max(1, pathSmoothing));
        pathLine.positionCount = smooth.Count;
        pathLine.SetPositions(smooth.ToArray());
        pathLine.widthMultiplier = pathWidth;
        pathLine.enabled = true;

        pathStartTime = Time.time;
    }


    // smooth curve through every point
    static List<Vector3> CatmullRom(List<Vector3> p, int steps)
    {
        var result = new List<Vector3>();
        int n = p.Count;

        for (int i = 0; i < n - 1; i++)
        {
            Vector3 p0 = p[Mathf.Max(i - 1, 0)];
            Vector3 p1 = p[i];
            Vector3 p2 = p[i + 1];
            Vector3 p3 = p[Mathf.Min(i + 2, n - 1)];

            for (int s = 0; s < steps; s++)
            {
                float t = (float)s / steps;
                float t2 = t * t;
                float t3 = t2 * t;

                result.Add(.5f * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (3 * p1 - p0 - 3 * p2 + p3) * t3));
            }
        }

        result.Add(p[n - 1]);
        return result;
    }

    public void MoveToPrevious()
    {
        if (previousPositions.Count > 0)
        {
            Vector3 position = previousPositions[0];
            Quaternion rotation = previousRotations[0];
            Vector3 velocity = previousVelocities[0];
            RemoveNewest();

            LandAt(position, rotation, velocity);
        }

    }

    // straight there : the shards + camera jump with us, facing + moving how we were then
    void LandAt(Vector3 position, Quaternion rotation, Vector3 velocity)
    {
        if (landTarget == null)
        {
            landTarget = new GameObject("RewindLandTarget").transform;
            landTarget.SetParent(transform, false);
        }

        landTarget.SetPositionAndRotation(position, rotation);

        wren.shards.DoReverse(wren.transform.position - position);
        wren.PhaseShift(landTarget);
        SetMotion(rotation, velocity);
        lastPosition = position;
        landTime = Time.time;
        recordedSinceLanding = 0;
    }

    // in pieces, fly there, pull back together when we arrive ( tapped again mid way : stay in pieces, head on from here )
    void TravelTo(Vector3 position, Quaternion rotation, Vector3 velocity)
    {
        if (!traveling)
        {
            God.audio.Play(God.sounds.disintegrateClip);
            wren.shards.DoDisintegrate();
            wren.disintegration.StopAllCoroutines(); // its own timed reintegrate would cut in
            wren.disintegration.isRunning = false;
            wren.disintegration.SetLayer(wren.disintegration.layerDisintegrated);
            wren.bird.Disintegrate();
        }

        traveling = true;
        travelStartTime = Time.time;
        travelFrom = wren.transform.position;
        travelFromRotation = wren.transform.rotation;
        travelTo = position;
        travelToRotation = rotation;
        travelToVelocity = velocity;
    }

    void UpdateTravel()
    {
        float t = Mathf.Clamp01((Time.time - travelStartTime) / Mathf.Max(.01f, rewindTravelTime));
        float s = Mathf.SmoothStep(0, 1, t);

        wren.physics.TransportToPosition(Vector3.Lerp(travelFrom, travelTo, s), Vector3.zero);
        SetMotion(Quaternion.Slerp(travelFromRotation, travelToRotation, s), Vector3.zero);

        if (t >= 1)
        {
            traveling = false;
            SetMotion(travelToRotation, travelToVelocity);
            lastPosition = travelTo;
            landTime = Time.time;
            recordedSinceLanding = 0;
            wren.disintegration.Reintegrate();
        }
    }

    void SetMotion(Quaternion rotation, Vector3 velocity)
    {
        wren.physics.rb.rotation = rotation;
        wren.physics.transform.rotation = rotation;
        wren.physics.rb.velocity = velocity;
        wren.physics.rb.angularVelocity = Vector3.zero;
        wren.physics.vel = velocity;
    }

    void RemoveNewest()
    {
        previousPositions.RemoveAt(0);
        previousRotations.RemoveAt(0);
        previousVelocities.RemoveAt(0);
    }

    // Update is called once per frame
    void Update()
    {
        // the rewind path thins away ( not while we're still on the way back )
        if (pathLine != null && pathLine.enabled)
        {
            if (traveling)
            {
                pathStartTime = Time.time;
            }

            float t = (Time.time - pathStartTime) / Mathf.Max(.01f, pathFadeTime);

            if (t >= 1)
            {
                pathLine.enabled = false;
            }
            else
            {
                pathLine.widthMultiplier = pathWidth * (1 - t);
            }
        }

        if (traveling)
        {
            UpdateTravel();
            return; // don't record the trip back
        }

        // lists out of step ( old save of the inspector values ) : start over
        if (previousRotations.Count != previousPositions.Count || previousVelocities.Count != previousPositions.Count)
        {
            previousPositions.Clear();
            previousRotations.Clear();
            previousVelocities.Clear();
        }

        if (Vector3.Distance(lastPosition, wren.transform.position) > spaceBetweenPositions)
        {
            previousPositions.Insert(0, wren.transform.position);
            previousRotations.Insert(0, wren.transform.rotation);
            previousVelocities.Insert(0, wren.physics.rb.velocity);
            lastPosition = wren.transform.position;
            recordedSinceLanding++;

            // full : forget the oldest, so it keeps recording where you've just been
            if (previousPositions.Count > maxNumPositions)
            {
                RemoveOldest();
            }
        }

    }

    void RemoveOldest()
    {
        previousPositions.RemoveAt(previousPositions.Count - 1);
        previousRotations.RemoveAt(previousRotations.Count - 1);
        previousVelocities.RemoveAt(previousVelocities.Count - 1);
    }
}
