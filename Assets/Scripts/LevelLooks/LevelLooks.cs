using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

// How each level looks before and after its main task , and how the change between them goes .
// Bird Island > Level Looks opens it ( and makes the asset the first time ) : tune it while playing and it stays .
// Its preview slider shows any level at any point , in the Scene view or while playing , without doing the task .
public class LevelLooks : ScriptableObject
{
    [Header( "The change ( the Temple's is as long as its cut scene )" )]
    [Tooltip( "Seconds from finishing the main task to the whole level having changed" )]
    public float changeTime = 9;
    [Tooltip( "How wide the front of the change is as it spreads across the level , in meters" )]
    public float edgeWidth = 700;

    static LevelLooks instance;

    // the asset , or how it comes if there isn't one yet
    public static LevelLooks Instance
    {
        get
        {
            if ( instance == null ) instance = Resources.Load<LevelLooks>( "LevelLooks" );
            if ( instance == null ) {
                instance = CreateInstance<LevelLooks>();
                instance.hideFlags = HideFlags.HideAndDontSave;
            }

            return instance;
        }
    }


#if UNITY_EDITOR
    /*
        The preview : only in the editor , never saved , off again when Unity restarts
    */

    public static bool    Previewing    { get => SessionState.GetBool( "LevelLooks.Previewing" , false );  private set => SessionState.SetBool( "LevelLooks.Previewing" , value ); }
    public static float   PreviewAmount { get => SessionState.GetFloat( "LevelLooks.Amount" , 0 );         private set => SessionState.SetFloat( "LevelLooks.Amount" , value ); }
    public static Vector3 PreviewCenter { get => SessionState.GetVector3( "LevelLooks.Center" , default ); private set => SessionState.SetVector3( "LevelLooks.Center" , value ); }
    public static float   PreviewReach  { get => SessionState.GetFloat( "LevelLooks.Reach" , 4000 );       private set => SessionState.SetFloat( "LevelLooks.Reach" , value ); }
    static bool previewPlaying;

    // starts spreading from wherever you're looking from
    public static void Preview( float amount , bool play = false )
    {
        if ( !Previewing || play ) {
            var     view = SceneView.lastActiveSceneView;
            Vector3 from = Application.isPlaying && Camera.main != null ? Camera.main.transform.position : view != null ? view.camera.transform.position : Vector3.zero;
            PreviewCenter = from;
            PreviewReach  = MainTaskWatcher.Reach( from );
        }

        Previewing     = true;
        PreviewAmount  = Mathf.Clamp01( amount );
        previewPlaying = play;
    }

    public static void StopPreview()
    {
        Previewing     = false;
        previewPlaying = false;
    }

    public static bool TickPreview( float deltaTime )
    {
        if ( !previewPlaying ) return false;
        PreviewAmount = Mathf.MoveTowards( PreviewAmount , 1 , deltaTime / Mathf.Max( Instance.changeTime , .01f ) );
        if ( PreviewAmount >= 1 ) previewPlaying = false;
        return true;
    }
#endif
}
