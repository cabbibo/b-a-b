using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using IMMATERIA;
using God = WrenUtils.God;

public class BindCollectionDataAdd : Binder
{
    public IslandCrystalCollection crystalCollection;
    public Form                    form;

    public int maxRows;

    public DrawInstancedMesh instanceRenderer;

    public override void Create()
    {
        form.count = maxRows * crystalCollection.CrownCount;
        lerpedPercentage = 0; // ( starts empty , not whatever was left saved in the scene )
    }

    public override void Bind()
    {
        toBind.BindInt( "_MaxCrystals" , () => crystalCollection.CrownCount );

        toBind.BindVector3( "_WrenPos" , () => God.wren != null ? God.wren.transform.position : Vector3.zero );
        toBind.BindVector3( "_WrenVel" , () => God.wren != null ? God.wren.physics.rb.velocity : Vector3.one * .001f );

        // the island's crown is a full ring round its crystal instead of the arch round the portal
        toBind.BindInt( "_FullCircle" , () => crystalCollection.CrownIsCircle ? 1 : 0 );
        toBind.BindMatrix( "_CircleTransform" , () => crystalCollection.CrownCircleMatrix );

    }

    public float lerpedPercentage;

    public override void WhileLiving( float v )
    {

        lerpedPercentage = Mathf.Lerp( lerpedPercentage , crystalCollection.DisplayPercent , .03f );

        if ( instanceRenderer.runtimeMaterial != null ) {
            instanceRenderer.runtimeMaterial.SetFloat( "_CrystalPercentage" , lerpedPercentage );
            instanceRenderer.runtimeMaterial.SetInt( "_CrystalsForComplete" , crystalCollection.CrownCount );
            instanceRenderer.runtimeMaterial.SetInt( "_MaxRows" , maxRows );
            instanceRenderer.runtimeMaterial.SetInt( "_IslandID" , crystalCollection.islandID );
        }

    }
}