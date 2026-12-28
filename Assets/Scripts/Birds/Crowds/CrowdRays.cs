using System.Collections.Generic;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using WrenUtils;

namespace LivingBirds
{
// What's in front of the birds that are running from you. Your PreyRaycastBatcher's way: one job for all of them , off the
// main thread , answers a frame later. Birds sitting in their places don't ask , the curve or the land keeps them clear.
public class CrowdRays
{
    const int MOST = 256;
    NativeArray<RaycastCommand> ask;
    NativeArray<RaycastHit>     got;
    readonly CrowdNear[] who   = new CrowdNear[MOST];
    readonly int[]       which = new int[MOST];
    int       n , turn;
    JobHandle job;
    bool      waiting;

    public void Ask( List<CrowdFlock> flocks , CrowdYou you , int solid )
    {
        n = 0;
        turn++;
        foreach ( CrowdFlock f in flocks ) {
            if ( f.near == null || f.near.loose == 0 ) continue;
            for ( int i = 0; i < f.count && n < MOST; i++ ) {
                // more birds than rays: every other bird , every other frame
                if ( f.count > 64 && ( i + turn ) % ( f.count / 64 + 1 ) != 0 ) continue;
                CrowdNear.One b = f.near.birds[i];
                float s = b.vel.magnitude;
                if ( ( b.mode != 1 && b.mode != 2 ) || s < .5f ) continue;
                if ( !ask.IsCreated ) { ask = new NativeArray<RaycastCommand>( MOST , Allocator.Persistent ); got = new NativeArray<RaycastHit>( MOST , Allocator.Persistent ); }
                ask[n]   = new RaycastCommand( b.pos , b.vel / s , new QueryParameters( solid , false , QueryTriggerInteraction.Ignore , false ) , s * .9f + 2f );
                who[n]   = f.near;
                which[n] = i;
                n++;
            }
        }
        if ( n == 0 ) return;
        job     = RaycastCommand.ScheduleBatch( ask.GetSubArray( 0 , n ) , got.GetSubArray( 0 , n ) , 16 );
        waiting = true;
    }

    public void Finish()
    {
        if ( !waiting ) return;
        job.Complete();
        waiting = false;
        bool game = God.instance != null;
        for ( int i = 0; i < n; i++ ) {
            if ( which[i] >= who[i].birds.Length ) continue;
            ref CrowdNear.One b = ref who[i].birds[which[i]];
            RaycastHit h = got[i];
            bool any = h.collider != null;
            if ( any && game && God.IsOurWren( h.collider ) ) any = false;       // you're not a wall
            b.ahead = any ? h.distance : 999f;
            b.wall  = any ? h.normal   : Vector3.up;
        }
    }

    public void Done()
    {
        if ( waiting ) { job.Complete(); waiting = false; }
        if ( ask.IsCreated ) ask.Dispose();
        if ( got.IsCreated ) got.Dispose();
    }
}
}
