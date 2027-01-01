using UnityEngine;
using UnityEngine.InputSystem;
using WrenUtils;

/*

    BEFORE / AFTER for the frame rate changes , flipped while you play : F2 , or Bird Island > Perf > Frame rate changes.

      After     the bird , its crystal trail and the camera move every frame , and the camera's smoothing , the wings , wind
                zones and the crystals you pick up near the ground go by time , so they're the same at any frame rate
      Before    how it all was : the bird , trail and camera 50 times a second , the rest as often as there are frames

    Always starts on After. Before says so in the corner the whole time , so it can't be left on by mistake.
    At about 80 frames a second the wings , wind and ground crystals are the same on both : the further from it , the more they differ.

    When you're happy with After : this file can go , along with the other side of each `if ( FrameRate.After )`.

*/
[DefaultExecutionOrder( -1000 )]
public class FrameRate : MonoBehaviour
{
    public static bool After = true;

    // What ran once a frame was tuned at about this many a second ( the captures from December run from 54 to 88 )
    public const float TunedAt = 80;


    // draw the bird between two physics steps , or where the last one left it
    public static void Interpolate( Rigidbody rb )
    {
        if ( rb == null ) return;

        if ( After ) {
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        } else if ( rb.interpolation != RigidbodyInterpolation.None ) {
            Vector3    position = rb.position;
            Quaternion rotation = rb.rotation;
            rb.interpolation = RigidbodyInterpolation.None;
            rb.transform.SetPositionAndRotation( position , rotation ); // ( not left where it was drawn , a little behind )
        }
    }

    // turn the bird in a physics step. MoveRotation stays smooth between steps , setting it outright doesn't
    public static void Turn( Rigidbody rb , Quaternion rotation )
    {
        if ( After ) {
            rb.MoveRotation( rotation );
        } else {
            rb.rotation = rotation;
            rb.transform.rotation = rotation;
        }
    }


    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    static void StartOver()
    {
        After = true;
    }

    public static void Flip()
    {
        After = !After;
        flippedAt = Time.unscaledTime;

        if ( God.instance != null && God.wren != null && God.wren.physics != null ) {
            Interpolate( God.wren.physics.rb );
        }
    }

    static float flippedAt = -1000;


#if UNITY_EDITOR || DEVELOPMENT_BUILD

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.AfterSceneLoad )]
    static void Create()
    {
        flippedAt = -1000;
        var go = new GameObject( "Frame Rate Before After" );
        DontDestroyOnLoad( go );
        go.AddComponent<FrameRate>();
    }

    void Update()
    {
        var kb = Keyboard.current;
        if ( kb != null && kb.f2Key.wasPressedThisFrame ) Flip();
    }

    void OnGUI()
    {
        if ( After && Time.unscaledTime - flippedAt > 2.5f ) return;

        float scale = Mathf.Max( 1f , Screen.height / 1080f );
        GUI.matrix = Matrix4x4.Scale( new Vector3( scale , scale , 1f ) );
        GUI.Box( new Rect( 20f , 20f , 250f , 26f ) , After ? "Frame rate changes : AFTER" : "Frame rate changes : BEFORE ( F2 )" );
        GUI.matrix = Matrix4x4.identity;
    }

#endif

#if UNITY_EDITOR

    const string Item = "Bird Island/Perf/Frame rate changes ( F2 while playing )";

    [UnityEditor.MenuItem( Item )]
    static void FromMenu()
    {
        Flip();
    }

    [UnityEditor.MenuItem( Item , true )]
    static bool CanFlip()
    {
        UnityEditor.Menu.SetChecked( Item , After );
        return Application.isPlaying;
    }

#endif
}
