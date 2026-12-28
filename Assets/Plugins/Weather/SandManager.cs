using UnityEngine;

// A sandstorm's ribbons . The wall of it is the air ( WeatherAir.shader )
public class SandManager : FallingWeather
{
    public SandManager() => Defaults();

    void Defaults()
    {
        strokes = 6000;
        boxes   = new Vector3( 26 , 80 , 220 );
        smear   = .09f;
        pale    = new Color( 1 , .886f , .627f );
        dark    = new Color( .659f , .361f , .118f );
    }

    protected override int     Kind => 2;
    protected override Vector3 Velocity( Vector3 wind , float speed ) => new Vector3( wind.x * 2.3f , -speed , wind.z * 2.3f );
}
