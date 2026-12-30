using UnityEngine;

namespace CrystalBirds
{
// Tells the crystal birds what is here: a river , a forest , ruins , a nest , something shiny. Put one wherever the land can't say it itself.
// Hills , cliffs , wind , lakes and the sea they see by themselves , and so are the terrain's own trees , painted flowers and painted bird food.
//
// Menu: Bird Island > Birds > Tell crystal birds what is here
public class CrystalBirdMark : MonoBehaviour
{
    public MarkOf what = MarkOf.Flowers;
    [Tooltip( "In meters. For a river , put a row of them along it." )]
    public float  radius = 20f;

    static readonly Color[] COLORS = { new Color( .3f , .8f , .85f ) , new Color( .2f , .6f , .4f ) , new Color( 1f , .5f , .65f ) , new Color( .95f , .9f , .8f ) , new Color( .6f , .55f , .8f ) , new Color( .95f , .85f , .7f ) , Color.white , new Color( .8f , .6f , .4f ) , new Color( 1f , .8f , .3f ) , new Color( .8f , .95f , 1f ) };

    void OnDrawGizmos()
    {
        Gizmos.color = COLORS[(int)what];
        Vector3 p = transform.position , u = Vector3.up * 3f , x = Vector3.right * .9f , z = Vector3.forward * .9f;
        // a small crystal , standing on its point
        Vector3 m = p + u * .62f;
        foreach ( Vector3 s in new[] { x , z , -x , -z } ) { Gizmos.DrawLine( p , m + s ); Gizmos.DrawLine( m + s , p + u ); }
        Gizmos.DrawLine( m + x , m + z ); Gizmos.DrawLine( m + z , m - x ); Gizmos.DrawLine( m - x , m - z ); Gizmos.DrawLine( m - z , m + x );
    }
    void OnDrawGizmosSelected()
    {
        Gizmos.color = COLORS[(int)what];
        Vector3 was = transform.position + Vector3.right * radius;
        for ( int i = 1; i <= 40; i++ ) { float a = i / 40f * Mathf.PI * 2f; Vector3 p = transform.position + new Vector3( Mathf.Cos( a ) , 0f , Mathf.Sin( a ) ) * radius; Gizmos.DrawLine( was , p ); was = p; }
    }
}
}
