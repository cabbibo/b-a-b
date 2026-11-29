using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;


[ExecuteAlways]
public class WrenShardManager : MonoBehaviour
{
    public int numShards = 0;
    public int maxShards = 100000;

    public int numExtraShards => Mathf.Max( 0 , numShards - numShardsInBody );

    public Wren wren;

    public FullBird fullBird;


    public int numShardsInBody = 0;


    public int oNumShards   = 0;
    public int tmpNumShards = 0;

    public Vector3 collectPosition;
    public float   collectType;


    public float lostPerCrash;
    public float gainedPerSkim;
    public float gainedWhileClose;


    public float boostNumLost;
    public float disintegrateNumLost;
    public float magnetizeBoostNumLost;
    public float reverseNumLost;
    public float callNumLost;


    public void DoBoost()
    {
        print( "SPEND" );
        SpendShards( (int)boostNumLost );
    }

    public void DoDisintegrate()
    {
        SpendShards( (int)disintegrateNumLost );
    }

    public void DoMagnetize()
    {
        SpendShards( (int)magnetizeBoostNumLost );
    }

    public void DoSkim( Vector3 location )
    {

        print( location );

        int id = Random.Range( -1 , 7 );

        if ( God.islandData != null ) {
            // print( "HERE" );
            id = God.biomeController.maxBiomeID;
        } else {
            // print( "here" );
            id = -1;
        }

        //print( "SKIMM" );
        //print( id );

        CollectShards( (int)gainedPerSkim , id , location );
    }


    public void DoCrash()
    {
        SpendExtraShards();
    }

    public void DoReverse( Vector3 delta )
    {

        SpendShards( (int)reverseNumLost );
        PhaseShift( delta );

    }

    public void DoCall()
    {

    }

    public void DoWater()
    {

    }

    public void DoDodgeRight()
    {

    }

    public void DoDodgeLeft()
    {

    }

    // Claw?
    // Charge?


    // Start is called before the first frame update
    private void OnEnable()
    {
        numShardsInBody = fullBird.totalShards;
        numShards = PlayerPrefs.GetInt( "Shards" , 0 );
    }

    public float GetBodyShardPercentage()
    {
        return (float)numShards / (float)numShardsInBody;
    }

    public float GetShardPercentage()
    {
        return (float)numShards / (float)maxShards;
    }


    public float GetShardTrailAmount()
    {
        return numShards - numShardsInBody;
    }

    public float GetMaxShardTrailAmount()
    {
        return maxShards - numShardsInBody;
    }

    public float GetShardTrailPercentage()
    {
        return (float)GetShardTrailAmount() / (float)GetMaxShardTrailAmount();
    }

    // Update is called once per frame
    private void Update()
    {

        if ( wren.physics.distToGround < 3 && wren.physics.onGround == false ) {

            int id = Random.Range( -1 , 7 );

            if ( God.islandData != null ) {
                // print( "HAS ISALAND" );
                //   print( God.biomeController.maxBiomeID );
                id = God.biomeController.maxBiomeID;
            } else {
                id = -1;
            }

            CollectShards( (int)gainedWhileClose , id , wren.transform.position );
        }

        if ( oNumShards == numShards ) {
            tmpNumShards = numShards;
        }

        if ( oNumShards != numShards ) {
            tmpNumShards = oNumShards;
            oNumShards = numShards;
            UpdateShards();
        }


        //        print(GetBodyShardPercentage());
        // fullBird.percentageRendered = GetBodyShardPercentage();

    }

    public void CollectShard()
    {
        print( "collected1" );

        AddCollected( 1 );
        collectType = -1;
        collectPosition = wren.transform.position;
        UpdateShards();
    }


    // In the Ether we only refill the body, never collect extras,
    // so there's nothing to accidentally drop at an island's portal there
    void AddCollected( int amount )
    {
        if ( wren != null && wren.inEther ) {
            numShards = Mathf.Max( numShards , Mathf.Min( numShards + amount , numShardsInBody ) );
            return;
        }

        numShards += amount;
    }

    public void CollectShard( float type )
    {
        print( "collected2" );
        AddCollected( 1 );
        collectType = type;
        collectPosition = wren.transform.position;
        UpdateShards();
    }

    public void CollectShards( int amount , float type )
    {

        print( "collected3" );
        AddCollected( amount );
        collectType = type;
        collectPosition = wren.transform.position;
        UpdateShards();
    }

    public void CollectShards( int amount , float type , Vector3 position )
    {
//        print( "collected custom" );

        AddCollected( amount );
        collectType = type;
        collectPosition = position;
        UpdateShards();
    }


    public void CollectShards( int amount , float type , Transform position )
    {
        print( "collected custom 1" );
        AddCollected( amount );
        collectType = type;
        collectPosition = transform.position;
        UpdateShards();
    }

    public void CollectBodyShards()
    {
        if ( numShards < numShardsInBody ) {
            numShards = numShardsInBody;
        }

        UpdateShards();
    }

    public void SetToBodyShards()
    {
        numShards = numShardsInBody;
        UpdateShards();
    }

    public void SpendShards( int amount )
    {
        numShards -= amount;
        UpdateShards();
    }


    public void SpendShard( int amount )
    {
        numShards--;
        UpdateShards();
    }

    public void SpendExtraShards()
    {
        if ( numShards > numShardsInBody ) {
            numShards = numShardsInBody;
        }

        UpdateShards();

    }


    public float bodyPercentage;
    public float shardPercentage;
    public float shardTrailPercentage;


    public ShardTrail trail;

    public void UpdateShards()
    {

        numShards = Mathf.Clamp( numShards , 0 , maxShards );
        PlayerPrefs.SetInt( "Shards" , numShards );


        bodyPercentage = GetBodyShardPercentage();
        shardPercentage = GetShardPercentage();
        shardTrailPercentage = GetShardTrailPercentage();

        //trail.UpdateShards();


    }

    public ShardTrail shardTrail;

    public void PhaseShift( Vector3 position )
    {
        shardTrail.PhaseShift( position );
    }


    public void SpendAllShards()
    {
        numShards = 0;
        UpdateShards();
    }
}