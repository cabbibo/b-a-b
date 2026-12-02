using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using WrenUtils;

public class ShardGroup : MonoBehaviour, IPersistentState
{
    public List<Shard> shards = new();

    public float distanceToCare;

    public UnityEvent OnAllShardsCollected;
    public UnityEvent OnNewCollected;  // a shard got collected
    public UnityEvent OnNewTurnedOff;  // a shard got uncollected / respawned
    public UnityEvent OnUnfilled;      // was all collected, now isn't

    public bool allCollected;
    public bool allCollectedOnce;

    public int collectedCount;

    // Start is called before the first frame update
    private void Start()
    {
        foreach (var shard in shards) shard.enabled = false;

        // saved shards load in Awake, so they don't count as new
        collectedCount = CountCollected();
    }

    private int CountCollected()
    {
        int count = 0;

        foreach (var shard in shards)
            if ( shard.collected ) {
                count++;
            }

        return count;
    }

    // Update is called once per frame
    private void Update()
    {
        if ( (God.wren.transform.position - transform.position).magnitude < distanceToCare ) {
            foreach (var shard in shards) shard.enabled = true;
        } else {
            foreach (var shard in shards) shard.enabled = false;
        }

        int count = CountCollected();

        if ( count > collectedCount ) {
            OnNewCollected.Invoke();
        }

        if ( count < collectedCount ) {
            OnNewTurnedOff.Invoke();

            if ( allCollected ) {
                OnUnfilled.Invoke();
            }
        }

        collectedCount = count;
        allCollected = count == shards.Count;

        if ( allCollected && allCollectedOnce == false ) {
            allCollectedOnce = true;
            OnAllShardsCollected.Invoke();
            print( "hiii" );
        }

    }

    // the shards hold the saved state, the group just notices in Update
    // ( so collecting them all again fires OnAllShardsCollected again )
    public void ResetSavedState()
    {
        allCollectedOnce = false;
    }

    public void CompleteSavedState()
    {
    }
}