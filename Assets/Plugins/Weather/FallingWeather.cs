using UnityEngine;
using UnityEngine.Rendering;

// Something falling : rain , snow and sand are each one of these .
//
// There's nothing to spawn . Every stroke works out where it is on the graphics card from its number and how far
// everything's fallen so far , in three boxes that go along with the camera and wrap round ( WeatherCore.cginc ) .
public abstract class FallingWeather : MonoBehaviour
{
    [Tooltip( "All the strokes there can be" )]
    public int strokes = 8000;
    [Tooltip( "The three boxes round the camera they're in , meters across" )]
    public Vector3 boxes = new Vector3( 18 , 52 , 150 );
    [Tooltip( "How long a stroke is : this many seconds of moving" )]
    public float smear = .05f;
    public Color pale = Color.white;
    public Color dark = Color.gray;

    protected abstract int     Kind { get; } // 0 rain , 1 snow , 2 sand
    protected abstract Vector3 Velocity( Vector3 wind , float speed );

    Vector3                 velocity = Vector3.down;
    readonly Vector4[]      drift    = new Vector4[3];
    readonly Vector4[]      wrap     = new Vector4[3];
    protected MaterialPropertyBlock block;
    protected static Material       material;

    // how far it goes sideways for every meter it falls
    public Vector3 Lean => velocity.y < -.01f ? new Vector3( velocity.x / -velocity.y , 0 , velocity.z / -velocity.y ) : Vector3.zero;

    public void Step( Vector3 wind , WeatherBook.Look look , float dt )
    {
        velocity = Velocity( wind , look.speed );

        for ( int i = 0; i < 3; i++ ) {
            float   box = Mathf.Max( boxes[i] , 1 );
            Vector4 d   = drift[i];
            for ( int k = 0; k < 3; k++ ) d[k] = Mathf.Repeat( d[k] + velocity[k] * dt / box , 16 );
            drift[i] = d;
        }
    }

    protected bool Ready()
    {
        if ( material == null ) {
            var shader = Shader.Find( "Hidden/WeatherFalling" );
            if ( shader == null || !shader.isSupported ) return false;
            material = new Material( shader ) { hideFlags = HideFlags.HideAndDontSave };
        }
        block ??= new MaterialPropertyBlock();
        return true;
    }

    public void Draw( CommandBuffer cmd , float much , float howMany , Vector3 cam , WeatherBook.Look look )
    {
        if ( much <= .001f || !isActiveAndEnabled || !Ready() ) return;

        for ( int i = 0; i < 3; i++ ) {
            float box = Mathf.Max( boxes[i] , 1 );
            wrap[i] = new Vector4( Mathf.Repeat( cam.x / box , 1 ) , Mathf.Repeat( cam.y / box , 1 ) , Mathf.Repeat( cam.z / box , 1 ) , box );
        }

        block.SetFloat( Ids.Kind , Kind );
        block.SetVector( Ids.FallVel , velocity );
        block.SetVectorArray( Ids.Drift , drift );
        block.SetVectorArray( Ids.Wrap , wrap );
        block.SetFloat( Ids.Size , look.size );
        block.SetFloat( Ids.Smear , smear );
        block.SetFloat( Ids.Prism , look.prism );
        block.SetVector( Ids.Light , pale.linear );
        block.SetVector( Ids.Dark , dark.linear );

        // less of it is fewer of them : the shader keeps the ones whose turn it is , evenly near and far
        cmd.DrawProcedural( Matrix4x4.identity , material , 0 , MeshTopology.Triangles , Mathf.Max( 1 , (int)( strokes * howMany ) ) * 6 , 1 , block );
    }

    static class Ids
    {
        static int Id( string name ) => Shader.PropertyToID( name );
        public static readonly int Kind = Id( "_WeatherKind" ) , FallVel = Id( "_WeatherFallVel" ) , Drift = Id( "_WeatherDrift" ) , Wrap = Id( "_WeatherWrap" ) ,
            Size = Id( "_WeatherSize" ) , Smear = Id( "_WeatherSmear" ) , Prism = Id( "_WeatherPrism" ) , Light = Id( "_WeatherPaintLight" ) , Dark = Id( "_WeatherPaintDark" );
    }
}
