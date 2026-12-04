using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;


[ExecuteAlways]
public class IslandCrystalCollection : MonoBehaviour
{
    public Portal       portal;
    public LineRenderer lineRenderer;

    public bool isEther = false;

    public float     radiusForLineRenderer = 1.0f;
    public float     lineWidth             = 0.1f;
    public int       segmentCount          = 50;
    public Transform lookAtPoint;
    public Transform cameraLookFromPoint;

    public int islandID => isEther ? portal.sceneID - 2 : portal.biome;

    public int crystalCount =>
        God.state.crystalsCollectedPerIsland[islandID] + God.state.tmpCrystalsCollectedPerIsland[islandID];


    public int crystalsNeededForCompletion => God.state.crystalsNeededForIslandCompletion[islandID];
    public float crystalPercent => (float)crystalCount / (float)God.state.crystalsNeededForIslandCompletion[islandID];

    public void OnEnable()
    {
        armed = false; // arriving : not until the bird's been outside


        lineRenderer.positionCount = segmentCount + 1;

        for ( int i = 0; i <= segmentCount; i++ ) {
            float angle = (float)i / (float)segmentCount * Mathf.PI;
            var pos = new Vector3( 0.0f , Mathf.Sin( angle ) , Mathf.Cos( angle ) ) * radiusForLineRenderer;
            lineRenderer.SetPosition( i , pos );
        }

        lineRenderer.SetWidth( lineWidth , lineWidth );

//        print( islandID );
        //      print( God.state.crystalsCollectedPerIsland.Length );
        UpdateRepresentation();
    }

    [Tooltip( "Hold the bird completely still for the look at the portal, then give it back its speed + direction" )]
    public bool freezeBirdWhileLooking = true;

    // only drops once the bird has been outside the zone : arriving on the island already inside it
    // ( the trigger fires straight away ) does nothing, it has to leave and come back
    bool armed;

    public void OnTriggerEnter( Collider other )
    {
        if ( God.IsOurWren( other ) && armed ) {
            DropCrystals();
        }
    }

    public void OnTriggerExit( Collider other )
    {
        // only if it's really out : freezing the bird ( kinematic on / off ) fakes an exit + enter
        if ( God.IsOurWren( other ) && BirdOutside() ) {
            armed = true;
        }
    }

    [Tooltip( "How far clear of the zone the bird has to get before it can drop again. The bird's position is its middle, " +
              "so sitting on the portal it can be just outside while its body still touches the zone : taking off then " +
              "re-touched it and dropped" )]
    public float armDistance = 3;

    // properly away from the zone ( not just its middle a hair outside ) : ready for the next time it flies in
    bool BirdOutside()
    {
        if ( God.wren == null ) {
            return false;
        }

        Vector3 p = God.wren.transform.position;

        foreach (var c in GetComponentsInChildren<Collider>()) {
            if ( c.enabled && c.isTrigger && ( c.ClosestPoint( p ) - p ).sqrMagnitude < armDistance * armDistance ) {
                return false;
            }
        }

        return true;
    }

    public void DropCrystals()
    {

        int currentExtraShards = God.wren.shards.numExtraShards;

        if ( currentExtraShards > 0 ) {

            // once per visit : it has to leave the zone before it drops again ( the freeze below fakes
            // a re-enter, and the shards picked up flying low near it meant it dropped over and over )
            armed = false;

            God.state.AddToTMPCrystalCount( islandID , currentExtraShards );


            God.wren.shards.SpendExtraShards();
            God.cameraManager.pointOfInterestManager.SetPointOfInterestForTime( lookAtPoint , cameraLookFromPoint , 3f , 100 , 60 , 1f ,
                false , .1f , freezeBirdWhileLooking );


            UpdateRepresentation();

        }


    }

    private MaterialPropertyBlock mpb;

    public void UpdateRepresentation()
    {

//        print( crystalPercent );


        if ( mpb == null ) {
            mpb = new MaterialPropertyBlock();
        }

        mpb.SetFloat( "_FillAmount" , crystalPercent );


        lineRenderer.SetPropertyBlock( mpb );
    }

    public void Update()
    {
        UpdateRepresentation();

        // not while arriving : the bird's still wherever it was before until it's put at the portal ( far away =
        // "outside", then put down in the zone = dropped ). Once it's flying and clear of the zone
        if ( Application.isPlaying && !armed && God.wren != null && God.wren.canMove &&
             ( God.sceneController == null || !God.sceneController.inLoadingTransition ) && BirdOutside() ) {
            armed = true;
        }
    }
}