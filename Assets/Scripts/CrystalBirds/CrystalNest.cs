using System.Collections.Generic;
using UnityEngine;

namespace CrystalBirds
{
// A nest somebody lives in. Put it on a wall , under an arch , on a branch: the swallows of the nearest CrystalNests move in , look out of its door , and come home to it.
// The blue arrow is the door , and points the way it looks. Turn the whole nest to turn it.
[ExecuteAlways]
public class CrystalNest : MonoBehaviour
{
    [Tooltip( "Where the door is , in the nest's own space." )] public Vector3 door = new Vector3( 0f , 0f , .4f );
    [Tooltip( "Which way it looks , in the nest's own space." )] public Vector3 looks = Vector3.forward;

    internal static readonly List<CrystalNest> All = new List<CrystalNest>();
    void OnEnable()  { All.Remove( this ); All.Add( this ); }
    void OnDisable() { All.Remove( this ); }

    public Vector3 Door { get { return transform.TransformPoint( door ); } }
    // they fall out of it and climb in from below , so the door never looks right up or down
    public Vector3 Looks { get { Vector3 f = transform.TransformDirection( looks ); f.y = Mathf.Clamp( f.y , -.5f , .5f ); return f.sqrMagnitude > .01f ? f.normalized : Vector3.forward; } }

    void OnDrawGizmos() { Gizmos.color = new Color( .3f , .7f , 1f ); Gizmos.DrawWireSphere( Door , .18f ); Gizmos.DrawLine( Door , Door + Looks * 1.2f ); }
}
}
