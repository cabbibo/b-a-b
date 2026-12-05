using UnityEngine;

// A CrystalCutter that cuts the same crystal every time : its random numbers come from Seed. The cutter's mesh isn't
// saved ( it's rebuilt ), so this cuts it again whenever it's turned on ( loading the scene, the prefab ) and it comes
// out exactly the same. Change the seed ( or the cutter's sizes ) and press Cut for a new one
[ExecuteAlways]
[DefaultExecutionOrder( 100 )] // after the CrystalCutter's own OnEnable
[RequireComponent( typeof(CrystalCutter) )]
public class SeededCrystalCutter : MonoBehaviour
{
    public int seed = 1;

    void OnEnable() => Cut();

    void OnValidate()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.delayCall -= CutIfAlive;
        UnityEditor.EditorApplication.delayCall += CutIfAlive;
#endif
    }

    void CutIfAlive()
    {
        if ( this != null && isActiveAndEnabled ) Cut();
    }

    [EasyButtons.Button( "Cut" )]
    public void Cut()
    {
        var cutter = GetComponent<CrystalCutter>();
        if ( cutter == null ) return;

        // our own random numbers, without disturbing anyone else's
        var before = Random.state;
        Random.InitState( seed );
        cutter.Cut();
        Random.state = before;
    }
}
