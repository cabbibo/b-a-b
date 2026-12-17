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