using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using IMMATERIA;

public class BindWindPaintInfo : Binder
{
    public IslandData islandData;

    public override void Bind()
    {
        
        print(WrenUtils.God.islandData.windMap  );
        toBind.BindTexture( "_WindMap" , () => WrenUtils.God.islandData.windMap );

        // the wind zones blow the particles too
        toBind.BindBuffer( "_WindZones" , WindZonesBuffer );
        toBind.BindInt( "_WindZoneCount" , () => WrenUtils.WindZone.all.Count );

        // and the layers of wind up in the air
        toBind.BindInt( "_WindLayerCount" , () => WindLayers.GPUCount( Layers ) );
        toBind.BindBuffer( "_WindLayers" , () => WindLayers.GPULayers( Layers ) );
        toBind.BindBuffer( "_WindLayerCells" , () => WindLayers.GPUCells( Layers ) );
        toBind.BindVector4( "_WindLayersMap" , () => WindLayers.GPUMap( Layers ) );
        toBind.BindVector4( "_WindLayersGround" , () => WindLayers.GPUGround( Layers ) );

        // emission : so they don't all spawn at once at the start ( Flow2 )
        toBind.BindInt( "_UseEmission" , () => useEmission ? 1 : 0 );
        toBind.BindInt( "_EmitStart" , () => emitStart );
        toBind.BindInt( "_EmitCount" , () => emitCount );

        toBind.BindFloat( "_WindGrip" , () => windGrip );
        toBind.BindFloat( "_OutOfWindLife" , () => outOfWindLife );
    }

    static WindLayers Layers => WrenUtils.God.islandData != null ? WrenUtils.God.islandData.windLayers : null;

    [Tooltip( "How fast they take on the wind , and lose it after ( 1 = instantly : they stop dead leaving it )" )]
    [Range( .001f , 1 )] public float windGrip = .05f;
    [Tooltip( "Leaving the wind they fade out with this much life left ( they lose ~.003 a frame : .1 ≈ half a second ) while they coast" )]
    public float outOfWindLife = .1f;

    [Tooltip( "Spawn them a few at a time ( Emit Per Second ) instead of all of them at once . The particle count is just the most there can be" )]
    public bool useEmission = true;
    [Tooltip( "How many are born each second . They live ~250 - 500 frames , so alive ≈ this x ~6 , up to the particle count ( past that the oldest get reused )" )]
    public float emitPerSecond = 1000;

    float emitAccumulator;
    int   emitStart , emitCount , emitCursor;

    // ring buffer emission ( like the snowboarding snow ) : a cursor walks round the pool , the slots it passes this frame are born
    public override void WhileLiving( float v )
    {
        int count = toBind.primaryForm.count;

        emitAccumulator += emitPerSecond * Mathf.Min( Time.deltaTime , .1f );
        emitCount = Mathf.Min( Mathf.FloorToInt( emitAccumulator ) , count );
        emitAccumulator -= emitCount;

        emitStart  = emitCursor;
        emitCursor = ( emitCursor + emitCount ) % count;
    }

    ComputeBuffer windZones;
    WrenUtils.WindZone.GPUData[] windZoneData = new WrenUtils.WindZone.GPUData[0];

    // filled fresh every time ( they can move , turn on and off )
    ComputeBuffer WindZonesBuffer()
    {
        var all = WrenUtils.WindZone.all;
        int n = Mathf.Max( all.Count , 1 );

        if ( windZones == null || windZones.count != n ) {
            windZones?.Release();
            windZones = new ComputeBuffer( n , sizeof( float ) * 20 );
            windZoneData = new WrenUtils.WindZone.GPUData[n];
        }

        for ( int i = 0; i < all.Count; i++ ) windZoneData[i] = all[i].GetGPUData();
        windZones.SetData( windZoneData );

        return windZones;
    }

    public override void Destroy()
    {
        windZones?.Release();
        windZones = null;
    }

    void OnDisable()
    {
        windZones?.Release();
        windZones = null;
    }
}