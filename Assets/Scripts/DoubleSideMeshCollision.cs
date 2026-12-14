using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;


[ExecuteAlways]
public class DoubleSideMeshCollision : MonoBehaviour
{
    public MeshCollider meshCollider;

    Mesh source;  // the collider's own mesh
    Mesh doubled; // our copy, its triangles both ways

    /*
        The collider hit from both sides : a copy of its mesh with every triangle added again the other way round.
        Play mode only ( collisions ), and on a copy : this used to add them to the collider's own mesh every time it
        switched on, edit mode too, so every script reload doubled the portals' meshes again till Unity ran out of memory
    */
    private void OnEnable()
    {
        if ( !Application.isPlaying || meshCollider == null || meshCollider.sharedMesh == null ) {
            return;
        }

        if ( meshCollider.sharedMesh == doubled ) {
            return;
        }

        source = meshCollider.sharedMesh;

        // ( one already doubled , maybe again and again , by the old way : back to how it was first )
        var indices = source.GetIndices( 0 );
        int n = indices.Length;
        while (n > 0 && n % 6 == 0 && IsMirrored( indices , n )) n /= 2;
        indices = indices.Take( n ).ToArray();

        doubled = Instantiate( source );
        doubled.name = source.name + " (both sides)";
        doubled.SetIndices( indices.Concat( indices.Reverse() ).ToArray() , MeshTopology.Triangles , 0 );

        meshCollider.sharedMesh = doubled;
    }

    private void OnDisable()
    {
        if ( doubled == null ) {
            return;
        }

        if ( meshCollider != null && meshCollider.sharedMesh == doubled ) {
            meshCollider.sharedMesh = source;
        }

        Destroy( doubled );
        doubled = null;
    }

    // the first n : a half , then that half backwards
    static bool IsMirrored( int[] indices , int n )
    {
        int h = n / 2;
        for ( int i = 0; i < h; i++ ) {
            if ( indices[h + i] != indices[h - 1 - i] ) return false;
        }

        return true;
    }

    // Update is called once per frame
    private void Update()
    {

    }
}
