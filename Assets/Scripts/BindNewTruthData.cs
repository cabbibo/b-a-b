using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using IMMATERIA;
using EasyButtons;


public class BindNewTruthData : Binder
{
    public Form form;

    public int toAdd;
    public int toAddID = -1;
    public int total;

    public Transform truthAdder;

    [Tooltip( "0 -> 1 : the ones being added leave Truth Adder and join the truth, one by one. OnAdded takes the rest " +
              "( a cut scene's CutScenePathFollow drives this )" )]
    [Range( 0 , 1 )] public float addBlend;

    public ComputeBuffer numCrystalsBuffer;

    public override void Create()
    {
        GetTotal();
        form.count = Mathf.Max( 1 , total );

        // the form needs at least 1 particle, but with no crystals that 1 shouldn't be drawn
        foreach (var drawer in FindObjectsOfType<DrawInstancedMesh>( true )) {
            if ( drawer.form == form ) {
                drawer.enabled = total > 0;
            }
        }
    }

    public void GetTotal()
    {

        total = WrenUtils.God.state.TotalCrystals;

        numCrystalsBuffer = new ComputeBuffer( 7 , sizeof(int) );
        numCrystalsBuffer.SetData( WrenUtils.God.state.crystalsCollectedPerIsland );


    }

    public override void Bind()
    {

        toBind.BindInt( "_ToAdd" , () => toAdd );
        toBind.BindInt( "_Total" , () => total );
        toBind.BindBuffer( "_NumCrystalsBuffer" , () => numCrystalsBuffer );
        toBind.BindInt( "_ToAddID" , () => toAddID );
        toBind.BindFloat( "_AddBlend" , () => addBlend );

        toBind.BindMatrix( "_TruthAdder" , () => truthAdder.localToWorldMatrix );

    }


    public override void OnBirthed()
    {

    }

    public void SetToAdd( int id , int number )
    {
        toAdd = number;
        toAddID = id;
        addBlend = 0;
    }

    [Button( "OnAdded" )]
    public void OnAdded()
    {
        toAdd = 0;
        toAddID = -1;
        addBlend = 0;
    }

    [Button( "RandomToAdd" )]
    public void RandomToAdd()
    {
        // randomID
        int id = Random.Range( 0 , 7 );

        int count = WrenUtils.God.state.crystalsCollectedPerIsland[id];

        int randCount = Random.Range( 0 , count );
        SetToAdd( id , randCount );


    }
}