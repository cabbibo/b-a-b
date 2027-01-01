using System;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

// How each level looks before and after its main task , and how the change between them goes .
// Bird Island > Terrain > Level Looks opens it ( and makes the asset the first time ) : tune it while playing and it stays .
// Its preview slider shows any level at any point , in the Scene view or while playing , without doing the task .
public class LevelLooks : ScriptableObject
{
    [Header( "The change ( the Temple's is as long as its cut scene )" )]
    [Tooltip( "Seconds from finishing the main task to the whole level having changed" )]
    public float changeTime = 9;
    [Tooltip( "How wide the front of the change is as it spreads across the level , in meters" )]
    public float edgeWidth = 700;

    [Header( "The levels . Before and After are how strong each side is : 0 = as the level is now" )]
    public HeavenLook     heaven     = new();
    public TempleLook     temple     = new();
    public DesertLook     desert     = new();
    public LighthouseLook lighthouse = new();
    public CaveLook       cave       = new();

    // Tree and City : nothing yet , on purpose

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

            // the cave's a lot smaller than the land it's under
            var cave = FindObjectOfType<ShardToggleGroup>();
            if ( cave != null ) PreviewReach = Mathf.Min( PreviewReach , cave.GetCombinedRendererBounds().size.magnitude );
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


/*
    Each level's own settings . Fill hands them to LevelLook.shader , in the order its #defines have them
*/

[Serializable]
public abstract class LevelLook
{
    [Range( 0 , 1 ) , Tooltip( "How different it is before the main task's done . 0 = as the level is now" )]
    public float before = 1;
    [Range( 0 , 1 ) , Tooltip( "How different it is after . 0 = as the level is now" )]
    public float after = .6f;
    [Range( 0 , 3 ) , Tooltip( "How bright the front of the change is as it goes past" )]
    public float edge = 1;
    [ColorUsage( false , true )] public Color edgeColor = Color.white;
    [Range( 0 , 1 ) , Tooltip( "How much of its own color the bird keeps" )]
    public float birdKeeps = .5f;

    public abstract void Fill( Vector4[] colors , Vector4[] numbers );

    protected static Vector4 C( Color c ) => c.linear;
}

[Serializable]
public class HeavenLook : LevelLook
{
    [Header( "Before : snow and sky , the same paper" )]
    public Color paper = new( .95f , .95f , .98f );
    public Color ink   = new( .79f , .80f , .88f );
    [Tooltip( "Meters until something's nothing but paper" )]
    public float vanishDistance = 900;

    [Header( "After : sun on the snow , rainbow in the shadows" )]
    [ColorUsage( false , true )] public Color lit   = new( 1.13f , 1.07f , .99f );
    [ColorUsage( false , true )] public Color shade = new( .81f , .85f , 1.02f );
    public Color sky = new( .15f , .25f , .48f );
    [ColorUsage( false , true )] public Color sun = new( 1 , .93f , .83f );
    [Range( 0 , 1 )] public float rainbow = .35f;
    [Range( 0 , 2 )] public float sunShafts = .45f;

    public override void Fill( Vector4[] c , Vector4[] n )
    {
        c[0] = C( paper ); c[1] = C( ink ); c[2] = C( lit ); c[3] = C( shade ); c[4] = C( sky ); c[5] = C( sun );
        n[0] = new Vector4( Mathf.Max( vanishDistance , 1 ) , rainbow , sunShafts , 0 );
    }
}

[Serializable]
public class TempleLook : LevelLook
{
    public TempleLook() { edgeColor = new Color( 3 , 1.6f , .5f ); birdKeeps = .8f; }

    [Header( "Before : night over the island ( the Temple itself has FlameDarkness )" )]
    [Tooltip( "What's left of the level's own light . Brighter = easier to fly in" )]
    public Color night = new( .31f , .33f , .49f );
    [Tooltip( "Moonlight on the brightest edges" )]
    public Color coldEdge = new( .24f , .32f , .48f );
    [ColorUsage( false , true ) , Tooltip( "The light around the bird" )]
    public Color birdLight = new( 1.2f , .88f , .58f );
    public float birdLightDistance = 90;

    [Header( "After : gold" )]
    [ColorUsage( false , true )] public Color lit   = new( 1.5f , 1.2f , .88f );
    [ColorUsage( false , true )] public Color shade = new( 1.16f , 1.0f , .86f );
    public Color gold    = new( .7f , .47f , .17f );
    public Color horizon = new( .95f , .62f , .33f );

    [NonSerialized] public float inside; // how far into the Temple's own darkness you are

    public override void Fill( Vector4[] c , Vector4[] n )
    {
        c[0] = C( night ); c[1] = C( coldEdge ); c[2] = C( birdLight ); c[3] = C( lit ); c[4] = C( shade ); c[5] = C( gold ); c[6] = C( horizon );
        n[0] = new Vector4( birdLightDistance , inside , 0 , 0 );
    }
}

[Serializable]
public class DesertLook : LevelLook
{
    public DesertLook() { edgeColor = new Color( 1.6f , 1.1f , .6f ); }

    [Header( "Before : two bruised colors under a copper lid" )]
    public Color dark   = new( .35f , .24f , .27f );
    public Color light  = new( .61f , .43f , .31f );
    public Color copper = new( .70f , .48f , .30f );
    public Color lid    = new( .45f , .28f , .25f );
    [Range( .02f , 1 ) , Tooltip( "How bright something has to be to be the light one" )]
    public float split = .2f;

    [Header( "After : clean light , gems in the sand" )]
    [ColorUsage( false , true )] public Color warm = new( 1.18f , 1.08f , .92f );
    public Color skyLow  = new( .98f , .87f , .68f );
    public Color skyHigh = new( .30f , .64f , .68f );
    [Range( 0 , 5 )] public float gems = 2.5f;
    [Tooltip( "Meters between places a gem could be , up close" )]
    public float gemSize = .6f;

    public override void Fill( Vector4[] c , Vector4[] n )
    {
        c[0] = C( dark ); c[1] = C( light ); c[2] = C( copper ); c[3] = C( lid ); c[4] = C( warm ); c[5] = C( skyLow ); c[6] = C( skyHigh );
        n[0] = new Vector4( split , gems , gemSize , 0 );
    }
}

[Serializable]
public class LighthouseLook : LevelLook
{
    public LighthouseLook() { edgeColor = new Color( 3 , 2.3f , .9f ); }

    [Header( "Before : wet slate , the lamp out" )]
    public Color slate     = new( .62f , .70f , .70f );
    public Color cloudDark = new( .21f , .25f , .27f );
    public Color cloudPale = new( .50f , .55f , .56f );
    [Range( 0 , 4 )] public float wetShine = 1.5f;
    [Range( 0 , 1 )] public float lightning = .5f;
    [Range( 0 , 1 ) , Tooltip( "How far the lamp's gold beam goes out" )]
    public float lampOut = 1;

    [Header( "After : no clouds , gold on the water" )]
    [ColorUsage( false , true )] public Color clear = new( 1.12f , 1.1f , 1.06f );
    public Color skyLow  = new( .52f , .70f , .92f );
    public Color skyHigh = new( .12f , .26f , .62f );
    [ColorUsage( false , true )] public Color gold = new( 1.8f , 1.35f , .6f );

    public override void Fill( Vector4[] c , Vector4[] n )
    {
        c[0] = C( slate ); c[1] = C( cloudDark ); c[2] = C( cloudPale ); c[3] = C( clear ); c[4] = C( skyLow ); c[5] = C( skyHigh ); c[6] = C( gold );
        n[0] = new Vector4( wetShine , lightning , lampOut , 0 );
    }
}

// the Cave's rainbow is already its own shader's ( Cave_Inside_v2 , lit up by the crystals ) : this only says how much of it when
[Serializable]
public class CaveLook
{
    [Range( 0 , 1 ) , Tooltip( "Before : how much of the rainbow that shows when you fly fast is held back . 0 = as it is now" )]
    public float plainBefore = 1;
    [Range( 0 , 1 ) , Tooltip( "After : how lit the whole cave is . 1 = as if there's a crystal everywhere" )]
    public float rainbowAfter = 1;
    [Range( 0 , 5 ) , Tooltip( "How bright the front of the change is as it goes past" )]
    public float edge = 2;
}
