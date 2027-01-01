using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Biomes
{
// Something to do in a biome that isn't an Activity or a Race ( those are found by themselves ). When it's done , the biome comes
// to life round it. Done by flying close , or by whatever calls Finish(): hang that on any UnityEvent. It's remembered.
public class BiomeTask : MonoBehaviour , IPersistentState
{
    [Tooltip( "Done when you come this close. 0 = only when something calls Finish." )]
    public float wakesWithin = 9f;
    [Tooltip( "What it's saved under. Two with the same are one." )]
    public string saveID = "";
    public UnityEvent onFinish = new UnityEvent();

    public static readonly List<BiomeTask> All = new List<BiomeTask>();
    public bool Done { get; private set; }

    string Key => "BiomeTask_" + gameObject.scene.name + "_" + ( saveID != "" ? saveID : name + transform.position.ToString( "0" ) );

    private void OnEnable()  { All.Add( this ); Done = PlayerPrefs.GetInt( Key , 0 ) == 1; }
    private void OnDisable() { All.Remove( this ); }

    private void Update()
    {
        if ( Done || wakesWithin <= 0f || !LivingBirds.BirdManager.You( out Vector3 you ) ) return;
        if ( ( you - transform.position ).sqrMagnitude < wakesWithin * wakesWithin ) Finish();
    }

    public void Finish()
    {
        if ( Done ) return;
        Set( true );
        onFinish.Invoke();
    }

    void Set( bool on )
    {
        Done = on;
        if ( on ) PlayerPrefs.SetInt( Key , 1 ); else PlayerPrefs.DeleteKey( Key );
        PlayerPrefs.Save();
    }

    public void ResetSavedState()    { Set( false ); }
    public void CompleteSavedState() { Set( true ); }
    public void RandomizeSavedState( System.Random random ) { Set( random.NextDouble() < .5 ); }

    private void OnDrawGizmos()
    {
        Gizmos.color = Done ? new Color( .5f , 1f , .5f ) : new Color( 1f , .85f , .3f );
        Gizmos.DrawWireSphere( transform.position , Mathf.Max( 1f , wakesWithin ) );
    }
}
}
