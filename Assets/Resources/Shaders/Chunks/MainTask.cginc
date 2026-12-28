// Is this level's main task done ? 0 before , 1 after ( MainTask.cs sets it ) .
// All zeros when nothing has set it , so a shader using this looks like it always has .
#ifndef MAIN_TASK_INCLUDED
#define MAIN_TASK_INCLUDED

float  _MainTaskDone;      // 0 before , 1 after , the same everywhere
float4 _MainTaskWave;      // where the change spreads from , and how far out it's got ( meters )
float  _MainTaskEdgeWidth; // how wide the front of it is ( meters )

// 0 before , 1 after , here
float MainTaskAt( float3 worldPos )
{
    float t = saturate( ( _MainTaskWave.w - distance( worldPos , _MainTaskWave.xyz ) ) / max( _MainTaskEdgeWidth , 1 ) );
    return t * t * ( 3 - 2 * t );
}

// 1 on the front as it goes past , 0 everywhere else
float MainTaskEdgeAt( float3 worldPos )
{
    float a = MainTaskAt( worldPos );
    return 4 * a * ( 1 - a );
}

#endif
