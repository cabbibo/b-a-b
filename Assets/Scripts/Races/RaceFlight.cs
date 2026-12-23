using System.Collections.Generic;
using UnityEngine;

/*

    Race Flight

    A flight recorded in the Race Builder ( Record Flight , while playing ) : where the bird was , and when.
    A Race with one works out how long it took between its rings from it ( however the rings were placed after ) ,
    for a Timed race's countdown.

*/
public class RaceFlight : ScriptableObject
{
    public List<Vector3> points = new List<Vector3>();
    public List<float> times = new List<float>(); // seconds since recording started , one per point

    // when the flight came closest to p , looking from point 'from' on ( so rings go in order along it )
    public float TimeAt(Vector3 p, ref int from)
    {
        int best = from;
        float bestD = float.MaxValue;
        for (int i = from; i < points.Count; i++)
        {
            float d = (points[i] - p).sqrMagnitude;
            if (d < bestD)
            {
                bestD = d;
                best = i;
            }
        }
        from = best;
        return points.Count > 0 ? times[best] : 0;
    }
}
