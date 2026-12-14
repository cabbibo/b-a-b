using UnityEngine;
using UnityEngine.Events;

/*

    A torch in the flame carrying ( TempleFlames ) : put it on the torch ( the thing in TempleFlames' Torches )

        fire       : its flame ( TempleFlames turns it on / off . Fills in TempleFlames' Flames if that's empty )
        On Light   : the bird lights it , the first time
        On Relight : the bird lights it again , after it's gone out ( the activity reset , or redone )

    Already lit when the scene starts ( start lit , saved ) counts as lit before : lighting it after is a relight

*/
public class Torch : MonoBehaviour
{
    public GameObject fire;

    [Tooltip( "Lit when the activity starts ( and after resets ) : somewhere to first pick up the flame" )]
    public bool startLit;

    [Tooltip( "How close the bird gets ( to its fire ) to light it , or take its flame . World size" )]
    public float hitRadius = 8;

    public Vector3 Center => fire != null ? fire.transform.position : transform.position;

    [Tooltip( "A Pause And Look At that plays when the bird lights this ( optional ) . Turn its Start On Enter off" )]
    public PauseAndLookAt monument;

    public UnityEvent onLight;
    public UnityEvent onRelight;

    public bool hasBeenLit { get; private set; }

    // TempleFlames : it's lit , however ( start lit , loaded , done ) : the next time it's lit by the bird's a relight
    public void WasLit() => hasBeenLit = true;

    // TempleFlames : the bird just lit it
    public void OnLit()
    {
        if (hasBeenLit) onRelight.Invoke();
        else onLight.Invoke();

        hasBeenLit = true;

        if ( monument != null ) monument.Begin(); // ( its Only Once decides if it plays again on a relight )
    }

#if UNITY_EDITOR
    // how close the bird has to get
    void OnDrawGizmos()
    {
        Gizmos.color = new Color( 1 , .5f , 0 );
        Gizmos.DrawWireSphere( Center , hitRadius );
    }
#endif
}
