using UnityEngine;
using UnityEngine.Rendering;

public class RainManager : FallingWeather
{
    [Header( "Where it lands" )]
    [Tooltip( "Rings on the sea and flicks off the land , round you" )]
    public int splashes = 1400;

    public RainManager() => Defaults();

    void Defaults()
    {
        strokes = 15000;
        boxes   = new Vector3( 18 , 52 , 150 );
        smear   = .05f;
        pale    = new Color( .839f , .894f , 1 );
        dark    = new Color( .149f , .204f , .439f );
    }

    protected override int     Kind => 0;
    protected override Vector3 Velocity( Vector3 wind , float speed ) => new Vector3( wind.x * .62f , -speed , wind.z * .62f );

    public void DrawSplashes( CommandBuffer cmd , float howMany , bool sea )
    {
        if ( splashes <= 0 || !isActiveAndEnabled || !Ready() ) return;
        cmd.DrawProcedural( Matrix4x4.identity , material , sea ? 2 : 1 , MeshTopology.Triangles , Mathf.Max( 1 , (int)( splashes * howMany ) ) * 6 , 1 , block );
    }
}
