using System.Collections.Generic;
using UnityEngine;

// Put this on anything you want to be able to target ( a tree , a dragon , the top of the temple ).
// Everything ping points at , and every other player , can be targeted without it.
public class Targetable : MonoBehaviour
{
    public static readonly List<Targetable> all = new();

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
