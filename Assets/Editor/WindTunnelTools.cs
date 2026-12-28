using System.Collections.Generic;
using MagicCurve;
using UnityEditor;
using UnityEngine;
using WrenUtils;

/*

    Tools > Wind Tunnel , for trying them out while you play. Nothing here changes a scene : it's all gone when you stop.

        Put One In Front Of Me      a wavy tunnel ahead of the bird , wherever you are ( do it again to move it )
        Swap Old And New Feel       every tunnel in the scene , and the one above

*/
public static class WindTunnelTools
{
    const string prefabPath = "Assets/Prefabs/Activities/WindTunnel.prefab";

    const int   points     = 7;
    const float spacing    = 150;
    const float wide       = 18; // radius
    const float wobble     = 35;
    const float ahead      = 80;
    const float offGround  = 60;

    static GameObject trying;


    [MenuItem( "Tools/Wind Tunnel/Put One In Front Of Me" , true )]
    [MenuItem( "Tools/Wind Tunnel/Swap Old And New Feel" , true )]
    static bool Playing() => Application.isPlaying;


    [MenuItem( "Tools/Wind Tunnel/Put One In Front Of Me" )]
    static void PutOne()
    {
        if ( God.wren == null ) {
            Debug.LogWarning( "Wind Tunnel : no bird yet" );
            return;
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>( prefabPath );
        if ( prefab == null ) {
            Debug.LogWarning( "Wind Tunnel : can't find " + prefabPath );
            return;
        }

        var feel = WindTunnel.Feel.Surf;
        if ( trying != null ) {
            feel = trying.GetComponent<WindTunnel>().feel;
            Object.Destroy( trying );
        }

        Transform bird = God.wren.transform;
        Vector3 forward = bird.forward;
        forward.y = 0;
        forward = forward.sqrMagnitude > .001f ? forward.normalized : Vector3.forward;
        Vector3 right = Vector3.Cross( Vector3.up , forward );

        var positions = new List<Vector3>();
        for ( int i = 0; i < points; i++ ) {
            Vector3 p = bird.position + forward * ( ahead + i * spacing ) + right * ( Mathf.Sin( i * 1.3f ) * wobble ) +
                        Vector3.up * ( Mathf.Sin( i * .9f ) * wobble * .5f );

            // over the hills , not through them
            if ( Physics.Raycast( p + Vector3.up * 2000 , Vector3.down , out var hit , 4000 ) ) p.y = Mathf.Max( p.y , hit.point.y + offGround );
            positions.Add( p );
        }

        trying = Object.Instantiate( prefab );
        trying.name = "WindTunnel ( trying it out )";
        foreach ( Transform child in trying.transform ) child.gameObject.SetActive( false ); // its debug ball

        var tunnel = trying.GetComponent<WindTunnel>();
        tunnel.feel = feel;

        var curve = trying.GetComponent<Curve>();
        curve.positions = positions;
        curve.rotations = new List<Quaternion>();
        curve.powers = new List<Vector3>();

        for ( int i = 0; i < points; i++ ) {
            Vector3 along = positions[Mathf.Min( i + 1 , points - 1 )] - positions[Mathf.Max( i - 1 , 0 )];
            curve.rotations.Add( Quaternion.LookRotation( along , Vector3.up ) );
            curve.powers.Add( new Vector3( spacing * .33f , spacing * .33f , wide ) );
        }

        curve.FullBake();

        Selection.activeGameObject = trying;
        Debug.Log( "Wind Tunnel : one's " + ahead + " m ahead of you" );
    }


    [MenuItem( "Tools/Wind Tunnel/Swap Old And New Feel" )]
    static void Swap()
    {
        var all = Object.FindObjectsByType<WindTunnel>( FindObjectsInactive.Include , FindObjectsSortMode.None );
        if ( all.Length == 0 ) {
            Debug.LogWarning( "Wind Tunnel : none here. Tools > Wind Tunnel > Put One In Front Of Me" );
            return;
        }

        var feel = all[0].feel == WindTunnel.Feel.Surf ? WindTunnel.Feel.Old : WindTunnel.Feel.Surf;
        foreach ( var t in all ) t.feel = feel;
        Debug.Log( "Wind Tunnel : " + ( feel == WindTunnel.Feel.Surf ? "NEW feel" : "OLD feel" ) );
    }
}
