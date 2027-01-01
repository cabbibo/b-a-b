using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;


[ExecuteAlways]
public class WrenShardManager : MonoBehaviour
{
    public int numShards = 0;

    // set by a game state preset : a full body + this many extra, next time the bird loads
    public const string FullBodyPlusKey = "ShardsFullBodyPlus";
    public int maxShards = 100000;

    public int numExtraShards => Mathf.Max( 0 , numShards - numShardsInBody );

    public Wren wren;

    public FullBird fullBird;


    public int numShardsInBody = 0;


    public int oNumShards   = 0;
    public int tmpNumShards = 0;

    public Vector3 collectPosition;
    public float   collectType;
    public float   collectSpread = 1;    // how far round there they appear : 1 = as always, less = out of the wren's own crystal


    /*
        How many crystals of each type you've collected, saved. The type is the crystalType
        float passed to CollectShards (rounded to 2 decimals, -1 = untyped). Losing shards
        doesn't say which type it loses, so these only ever go up : "collected", not "held".
    */
    public readonly SortedDictionary<float , int> collectedByType = new SortedDictionary<float , int>();

    const string CollectedByTypeKey = "ShardsCollectedByType";

    void CountType( int amount , float type )
    {
        float key = type < 0 ? -1 : Mathf.Round( type * 100 ) / 100;
        collectedByType.TryGetValue( key , out int n );
        collectedByType[key] = n + amount;

        var save = new System.Text.StringBuilder();

        foreach (var t in collectedByType) {
            save.Append( t.Key.ToString( System.Globalization.CultureInfo.InvariantCulture ) ).Append( ':' ).Append( t.Value ).Append( ';' );
        }

        PlayerPrefs.SetString( CollectedByTypeKey , save.ToString() );
    }

    void LoadCollectedByType()
    {
        collectedByType.Clear();

        foreach (var entry in PlayerPrefs.GetString( CollectedByTypeKey , "" ).Split( ';' )) {
            var parts = entry.Split( ':' );

            if ( parts.Length == 2 &&
                 float.TryParse( parts[0] , System.Globalization.NumberStyles.Float , System.Globalization.CultureInfo.InvariantCulture , out float type ) &&
                 int.TryParse( parts[1] , out int n ) ) {
                collectedByType[type] = n;
            }
        }
    }

    // New Game (FullState.ResetAll)
    public void ClearCollectedByType()
    {
        collectedByType.Clear();
        PlayerPrefs.DeleteKey( CollectedByTypeKey );
    }


    public float lostPerCrash;
    public float gainedPerSkim;
    public float gainedWhileClose;
    float        gainedOwed;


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
        LoadCount();
        LoadCollectedByType();
    }

    // how many we have , from the save ( also after F11's GameStateMenu changes it )
    public void LoadCount()
    {
        numShardsInBody = fullBird.totalShards;
        numShards = PlayerPrefs.GetInt( "Shards" , 0 );

        // a game state preset asked for a full body of feathers ( + this many extra ) : it didn't know how many that is
        if ( PlayerPrefs.HasKey( FullBodyPlusKey ) ) {
            numShards = numShardsInBody + Mathf.Max( 0 , PlayerPrefs.GetInt( FullBodyPlusKey ) );
            PlayerPrefs.DeleteKey( FullBodyPlusKey );
            PlayerPrefs.SetInt( "Shards" , numShards );
        }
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
    private static readonly PerfSampler s_perfUpdate = Perf.Sampler( "WrenShardManager.Update" , "Wren" );
    private void Update()
    {
        using var _perf = s_perfUpdate.Auto();

        if ( wren.physics.distToGround < 3 && wren.physics.onGround == false ) {

            int id = Random.Range( -1 , 7 );

            if ( God.islandData != null ) {
                // print( "HAS ISALAND" );
                //   print( God.biomeController.maxBiomeID );
                id = God.biomeController.maxBiomeID;
            } else {
                id = -1;
            }

            int gained = (int)gainedWhileClose;

            // it's that many a frame , at the frame rate it was tuned at. What's not a whole one yet waits for the next frame
            if ( FrameRate.After ) {
                gainedOwed += gained * FrameRate.TunedAt * Time.deltaTime;
                gained = (int)gainedOwed;
                gainedOwed -= gained;
            }

            if ( gained != 0 ) CollectShards( gained , id , wren.transform.position );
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
        CountType( 1 , -1 );
        collectType = -1;
        collectPosition = wren.transform.position;
        UpdateShards();
    }


    int nextInPlace;      // which one in a full trail gets a new look next

    // In the Ether we only refill the body, never collect extras,
    // so there's nothing to accidentally drop at an island's portal there
    // looks : what they looked like in the bird they come from ( CrystalBurst ), null = they go by their type
    void AddCollected( int amount , List<CrystalBirds.ShardLook> looks = null )
    {
        collectSpread = looks != null ? .06f : 1;
        int had = numShards;

        if ( wren != null && wren.inEther ) {
            numShards = Mathf.Max( numShards , Mathf.Min( numShards + amount , numShardsInBody ) );
            return;
        }

        numShards += amount;

        if ( shardTrail != null ) {
            shardTrail.Dress( had - numShardsInBody , numShards - numShardsInBody , looks );

            // the trail's full : there won't be more of them, so the new ones take the place of ones that are there
            int room = maxShards - numShardsInBody;
            int over = Mathf.Min( numShards - Mathf.Max( had , maxShards ) , room );

            if ( looks != null && over > 0 ) {
                for ( int i = 0; i < over; ) {
                    int at = nextInPlace % room;
                    int n  = Mathf.Min( Mathf.Min( looks.Count , over - i ) , room - at );
                    shardTrail.Dress( at , at + n , looks );
                    nextInPlace = at + n;
                    i += n;
                }
            }
        }
    }

    public void CollectShard( float type )
    {
        print( "collected2" );
        AddCollected( 1 );
        CountType( 1 , type );
        collectType = type;
        collectPosition = wren.transform.position;
        UpdateShards();
    }

    public void CollectShards( int amount , float type )
    {

        print( "collected3" );
        AddCollected( amount );
        CountType( amount , type );
        collectType = type;
        collectPosition = wren.transform.position;
        UpdateShards();
    }

    public void CollectShards( int amount , float type , Vector3 position )
    {
//        print( "collected custom" );

        AddCollected( amount );
        CountType( amount , type );
        collectType = type;
        collectPosition = position;
        UpdateShards();
    }


    // the crystals of a bird that have got to the middle of the wren : one shard for each, in its own color and cut
    public void CollectShards( List<CrystalBirds.ShardLook> looks , float type , Vector3 position )
    {
        AddCollected( looks.Count , looks );
        CountType( looks.Count , type );
        collectType = type;
        collectPosition = position;
        UpdateShards();
    }


    public void CollectShards( int amount , float type , Transform position )
    {
        print( "collected custom 1" );
        AddCollected( amount );
        CountType( amount , type );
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