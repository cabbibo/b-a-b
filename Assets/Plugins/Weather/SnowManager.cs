using UnityEngine;

public class SnowManager : FallingWeather
{
    public SnowManager() => Defaults();

    void Defaults()
    {
        strokes = 8000;
        boxes   = new Vector3( 15 , 44 , 120 );
        smear   = .03f;
        pale    = new Color( .98f , .98f , 1 );
        dark    = new Color( .494f , .557f , .784f );
    }

    protected override int     Kind => 1;
    protected override Vector3 Velocity( Vector3 wind , float speed ) => new Vector3( wind.x * .5f , -speed , wind.z * .5f );
}
