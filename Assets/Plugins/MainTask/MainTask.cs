using System;
using UnityEngine;

// Is this level's main task done ? One value everything can listen to : shaders , the weather , sounds , anything .
//
//     MainTask.Amount       0 before , 1 after , and everything in between while it's changing
//     MainTask.At( pos )    the same , but here : the change spreads out from where the task was finished
//     MainTask.EdgeAt( pos) 1 right on the front of it as it goes past , 0 everywhere else
//     MainTask.Changed      ( level , done ) the moment it flips while you're playing ( never on arriving )
//
// In a shader : #include "Assets/Resources/Shaders/Chunks/MainTask.cginc" , then MainTaskAt( worldPos )
//
// So rain that goes away is just    rain = strength * ( 1 - MainTask.At( cameraPosition ) );
//
// Only MainTaskWatcher sets it ( it knows each level's task , the save , the loading ) . This lives in Plugins
// so the weather , which is in there too , can see it .
public static class MainTask
{
    // the levels , in the order FullState.islandsCompleted has them ( scene id - 2 )
    public const int None       = -1;
    public const int Heaven     = 0;
    public const int Temple     = 1;
    public const int Desert     = 2;
    public const int Tree       = 3;
    public const int Lighthouse = 4;
    public const int Cave       = 5;
    public const int City       = 6;
    public const int Count      = 7;

    public static int     Level     { get; private set; } = None; // None : the Ether , the tutorial , the loading area , the menu
    public static float   Amount    { get; private set; }
    public static bool    Done      { get; private set; }         // true from the moment it's finished ( Amount is still on its way )
    public static Vector3 Center    { get; private set; }
    public static float   Radius    { get; private set; }         // how far out the change has got , in meters
    public static float   EdgeWidth { get; private set; } = 300;

    public static bool OnALevel => Level != None;
    public static bool Changing => Amount > 0 && Amount < 1;

    public static event Action<int , bool> Changed;

    static readonly int DoneId = Shader.PropertyToID( "_MainTaskDone" );
    static readonly int WaveId = Shader.PropertyToID( "_MainTaskWave" );
    static readonly int EdgeId = Shader.PropertyToID( "_MainTaskEdgeWidth" );

    public static float At( Vector3 position )
    {
        if ( Amount <= 0 ) return 0;
        if ( Amount >= 1 ) return 1;
        float t = Mathf.Clamp01( ( Radius - Vector3.Distance( position , Center ) ) / Mathf.Max( EdgeWidth , 1 ) );
        return t * t * ( 3 - 2 * t );
    }

    public static float EdgeAt( Vector3 position )
    {
        float a = At( position );
        return 4 * a * ( 1 - a );
    }

    // reach : how far it is from the center to the furthest corner of the level
    public static void Set( int level , float amount , bool done , Vector3 center , float reach , float edgeWidth )
    {
        Level     = level;
        Amount    = level == None ? 0 : Mathf.Clamp01( amount );
        Done      = level != None && done;
        Center    = center;
        EdgeWidth = Mathf.Max( edgeWidth , 1 );

        // slow off the mark so you see it leave , then it runs away from you
        Radius = Amount * Amount * ( reach + EdgeWidth );

        // before and after are the same everywhere , whatever the distance
        float shaderRadius = Amount <= 0 ? -1e9f : Amount >= 1 ? 1e9f : Radius;

        Shader.SetGlobalFloat( DoneId , Amount );
        Shader.SetGlobalVector( WaveId , new Vector4( center.x , center.y , center.z , shaderRadius ) );
        Shader.SetGlobalFloat( EdgeId , EdgeWidth );
    }

    public static void TellChanged() => Changed?.Invoke( Level , Done );

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    static void Reset()
    {
        Changed = null;
        Set( None , 0 , false , Vector3.zero , 1 , 300 );
    }
}
