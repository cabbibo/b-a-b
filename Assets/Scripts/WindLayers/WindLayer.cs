using UnityEngine;

/*

    One flat sheet of wind over the whole island , at whatever height you put it. Lives under a WindLayers .
    Bird Island > Terrain > Wind Layers adds them and paints on them. Turn the object off to take it out of the mix.

*/
[ExecuteAlways]
public class WindLayer : MonoBehaviour
{
    public WindLayerMap map;

    [Tooltip( "x what's painted" )]
    [Range( 0 , 5 )] public float strength = 1;

    // only the height counts , it always covers the whole island
    public float Height => transform.position.y;

    WindLayers layers;

    void OnEnable() => Join();
    void OnDisable() => Leave();

    void OnTransformParentChanged()
    {
        Leave();
        if ( isActiveAndEnabled ) Join();
    }

    void Join()
    {
        layers = GetComponentInParent<WindLayers>( true );
        if ( layers != null ) layers.Add( this );
    }

    void Leave()
    {
        if ( layers != null ) layers.Remove( this );
        layers = null;
    }
}
