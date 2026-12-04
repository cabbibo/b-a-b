using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;

public class WrenReverser : MonoBehaviour
{

    public Wren wren;

    public List<Vector3> previousPositions;
    public int maxNumPositions = 100;

    public float spaceBetweenPositions = 3;

    public Vector3 lastPosition;


    [Tooltip("How many recorded positions one tap of rewind jumps back (each is Space Between Positions apart)")]
    public int positionsPerTap = 20;

    [Header("Rewind Path")]
    [Tooltip("After a rewind, the path you just undid is drawn ahead of you, then thins away")]
    public Material pathMaterial; // empty = plain Sprites/Default
    public float pathWidth = .5f;
    public float pathFadeTime = 3;
    public int pathSmoothing = 6; // spline points between each recorded position

    LineRenderer pathLine;
    float pathStartTime;


    // Todo:
    // Can move forward, but only until you overwrite the position with enough movement

    // one tap of rewind (Wren, D-Left) : jump back along the path you flew, tap again to go further
    public void Rewind()
    {
        // the path we're undoing : from here, back through each position, to where we land
        var path = new List<Vector3> { wren.transform.position };

        // skip the in-between positions, land on the last one
        for (int i = 1; i < positionsPerTap && previousPositions.Count > 1; i++)
        {
            path.Add(previousPositions[0]);
            previousPositions.RemoveAt(0);
        }

        if (previousPositions.Count > 0)
        {
            path.Add(previousPositions[0]);
        }

        MoveToPrevious();

        // drawn from where we landed, out ahead to where we were
        path.Reverse();
        ShowPath(path);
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
            Vector3 previousPosition = previousPositions[0];
            previousPositions.RemoveAt(0);
            //previousPositions.Clear();
            // previousPositions.Insert(0, previousPosition);

            wren.shards.DoReverse(wren.transform.position - previousPosition);
            wren.PhaseShift(previousPosition);
            wren.physics.vel = Vector3.zero;
            lastPosition = previousPosition;
        }

    }
    // Update is called once per frame
    void Update()
    {
        // the rewind path thins away
        if (pathLine != null && pathLine.enabled)
        {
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

        if (Vector3.Distance(lastPosition, wren.transform.position) > spaceBetweenPositions)
        {
            previousPositions.Insert(0, wren.transform.position);
            lastPosition = wren.transform.position;

            // full : forget the oldest, so it keeps recording where you've just been
            if (previousPositions.Count > maxNumPositions)
            {
                previousPositions.RemoveAt(previousPositions.Count - 1);
            }
        }

    }
}
