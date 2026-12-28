using UnityEngine;
using WrenUtils;

// Changes the weather , from a quest , an event , or by flying into it ( give it a trigger ) .
// Go() , Back() and Strike() are for UnityEvents .
public class WeatherChange : MonoBehaviour
{
    public WeatherKind to = WeatherKind.Rain;
    [Tooltip( "Seconds it takes" )]
    public float seconds = 5;
    [Tooltip( "As soon as this turns on" )]
    public bool onEnable;
    [Tooltip( "Goes back to the island's own when you leave the trigger , or this turns off" )]
    public bool andBack = true;

    bool did;

    public void Go()
    {
        if ( God.instance == null || God.weatherManager == null ) return;
        God.weatherManager.Set( to , seconds );
        did = true;
    }

    public void Back()
    {
        if ( !did ) return;
        did = false;
        if ( God.instance != null && God.weatherManager != null ) God.weatherManager.BackToIsland( seconds );
    }

    // lightning , where this is
    public void Strike()
    {
        if ( God.instance != null && God.weatherManager != null ) God.weatherManager.Strike( transform.position );
    }

    void OnEnable()
    {
        if ( onEnable ) Go();
    }

    void OnDisable()
    {
        if ( andBack ) Back();
    }

    void OnTriggerEnter( Collider c )
    {
        if ( God.IsOurWren( c ) ) Go();
    }

    void OnTriggerExit( Collider c )
    {
        if ( andBack && God.IsOurWren( c ) ) Back();
    }
}
