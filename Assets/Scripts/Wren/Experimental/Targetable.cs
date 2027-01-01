using System.Collections.Generic;
using UnityEngine;

// Put this on anything you want to be able to target. Out of the box only birds can be picked : the crystal birds do this by
// themselves ( CrystalTargets ) , and other players never need it. Anything else ( a tree , a dragon , the top of the temple ) :
// tick Is Bird on it , or turn Birds Only off on WrenTargetingSystem.
public class Targetable : MonoBehaviour
{
    public static readonly List<Targetable> all = new();

    [Tooltip( "Counts as a bird , so it can be picked while WrenTargetingSystem > Birds Only is on" )]
    public bool isBird;

    [Tooltip( "Where on it the mark goes , in its own space" )]
    public Vector3 offset;

    [Tooltip( "Can be picked from this close ( meters ). Below 0 : the same as everything else ( WrenTargetingSystem > Nearest )" )]
    public float nearest = -1;

    [ColorUsage( false , false )] public Color color = Color.white;

    void OnEnable()
    {
        all.Add( this );
    }

    void OnDisable()
    {
        all.Remove( this );
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = color;
        Gizmos.DrawWireSphere( transform.TransformPoint( offset ) , 2 );
    }
}
