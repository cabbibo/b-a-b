using UnityEngine;
using WrenUtils;

// ------------------------------------------------------------------------------------------------
// GameAudio : the player's volume settings from the Options menu ( Master / Music / Effects ),
// 0..1 in steps of .1 , saved in PlayerPrefs.
//
// Most of our AudioSources don't go through a mixer , so the volumes are applied in code :
//   Master  -> AudioListener.volume ( everything ). Anything that wants to duck the whole game
//              ( cutscene fast forward ) calls SetListenerScale instead of AudioListener.volume
//   Music   -> IslandAudio , BiomeMusic multiply by GameAudio.Music
//   Effects -> every sound played through God.audio ( AudioPlayer ) multiplies by GameAudio.Effects
//
// Also : the bird call / chirp sounds are a bit quieter on the tutorial island ( TutorialChirp ).
// ------------------------------------------------------------------------------------------------

public static class GameAudio
{
    public enum Channel { Master, Music, Effects }

    public const float Step = .1f;

    // how loud the tui calls / success chirps / ring chirps are on the tutorial island
    public const float TutorialChirpVolume = .5f;
    const int TutorialIslandSceneID = 1; // same as EtherTutorialStateManager

    static readonly string[] keys = { "_Audio_Master" , "_Audio_Music" , "_Audio_Effects" };
    static float[] values;
    static float   listenerScale = 1;

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.BeforeSceneLoad )]
    static void Init()
    {
        values = null;
        listenerScale = 1;
        ApplyListener();
    }

    static void Load()
    {
        if ( values != null ) { return; }

        values = new float[keys.Length];
        for ( int i = 0; i < keys.Length; i++ ) { values[i] = Mathf.Clamp01( PlayerPrefs.GetFloat( keys[i] , 1 ) ); }
    }

    // the setting as shown in the menu , 0..1
    public static float Get( Channel c )
    {
        Load();
        return values[(int)c];
    }

    public static void Set( Channel c , float v )
    {
        Load();
        v = Mathf.Clamp01( Mathf.Round( v / Step ) * Step );
        values[(int)c] = v;
        PlayerPrefs.SetFloat( keys[(int)c] , v );
        PlayerPrefs.Save();

        if ( c == Channel.Master ) { ApplyListener(); }
    }

    // the multiplier to use : squared so half way on the slider sounds about half as loud
    public static float Gain( Channel c )
    {
        float v = Get( c );
        return v * v;
    }

    public static float Music   => Gain( Channel.Music );
    public static float Effects => Gain( Channel.Effects );

    // 1 normally , lower to duck the whole game ( on top of the Master setting )
    public static void SetListenerScale( float s )
    {
        listenerScale = s;
        ApplyListener();
    }

    static void ApplyListener()
    {
        AudioListener.volume = Gain( Channel.Master ) * listenerScale;
    }

    public static bool InTutorial => God.instance != null && God.state != null && God.state.currentSceneID == TutorialIslandSceneID;

    // multiply chirpy / bird call sounds by this
    public static float TutorialChirp => InTutorial ? TutorialChirpVolume : 1;
}
