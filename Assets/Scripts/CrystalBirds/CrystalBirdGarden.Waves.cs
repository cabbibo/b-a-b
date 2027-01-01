using System.Collections.Generic;
using UnityEngine;

namespace CrystalBirds
{
// The birds on the water , just under it and just over it go up and down with the waves ( Crest's ). They still live as if the sea was flat:
// this only lifts them , everywhere a bird is looked for or drawn ( CrystalBird.swell ).
public partial class CrystalBirdGarden
{
    [Tooltip( "How far away they still ride the waves , in meters." )]
    public float ridesWavesTo = 300f;

    const int FLOATS = 160;                 // birds at once
    readonly CrystalBird[] afloat = new CrystalBird[FLOATS]; readonly Home[] afloatOf = new Home[FLOATS];
    Vector3[] waveAt; float[] waveIs; int freeFrom;

    // how much of the wave you get this far over the sea , or under it
    static float Rides( float over ) { return over > 0f ? 1f - Mathf.SmoothStep( 0f , 1f , ( over - 1f ) / 7f ) : Mathf.Exp( over / 9f ); }
    float Over( Home h , CrystalBird b ) { return Where( h , b ).y - b.swell - seaAt; }

    void Waves( Vector3 eye , float dt )
    {
        Crest.OceanRenderer sea = Crest.OceanRenderer.Instance; Crest.ICollProvider c = sea != null ? sea.CollisionProvider : null;
        if ( waveAt == null ) { waveAt = new Vector3[FLOATS]; waveIs = new float[FLOATS]; }

        // who is on the water. Each keeps its place in the list: what comes back from the graphics card is a few frames old
        for ( int i = 0; i < FLOATS; i++ ) { CrystalBird b = afloat[i]; if ( b == null ) continue; Home h = afloatOf[i]; if ( c == null || !h.awake || b.gone || !homes.Contains( h ) || Over( h , b ) > 9f ) { b.floats = -1; afloat[i] = null; } }
        freeFrom = 0; float ease = 1f - Mathf.Exp( -9f * dt );
        foreach ( Home h in homes ) {
            if ( !h.awake ) continue; bool near = c != null && ( h.Now( size ) - eye ).sqrMagnitude < ridesWavesTo * ridesWavesTo;
            foreach ( CrystalBird b in h.flock.birds ) {
                if ( b.paused ) continue;
                float to = 0f;
                if ( near && b.floats < 0 && Over( h , b ) < 8f ) { Vector3 p = Where( h , b ); if ( Land( p.x , p.z ) < seaAt - .2 ) { while ( freeFrom < FLOATS && afloat[freeFrom] != null ) freeFrom++; if ( freeFrom < FLOATS ) { afloat[freeFrom] = b; afloatOf[freeFrom] = h; b.floats = freeFrom; waveIs[freeFrom] = seaAt; b.waveIs = 0f; } } }
                if ( b.floats >= 0 ) {
                    // never through the bottom
                    Vector3 p = Where( h , b ); float deep = Mathf.Max( 0f , seaAt - (float)Land( p.x , p.z ) ); b.waveIs = Mathf.Clamp( waveIs[b.floats] - seaAt , -deep , 30f );
                    to = Mathf.Max( b.waveIs * Rides( Over( h , b ) ) * Mathf.Clamp01( deep ) , -Mathf.Max( 0f , p.y - b.swell - ( seaAt - deep ) ) );
                }
                b.swell += ( to - b.swell ) * ease;
            }
        }
        if ( c == null ) return;
        for ( int i = 0; i < FLOATS; i++ ) waveAt[i] = afloat[i] != null ? Where( afloatOf[i] , afloat[i] ) : eye;
        c.Query( GetHashCode() , 0f , waveAt , waveIs , null , null );
    }

    // the splashes and rings of a flock are on the same wave as the bird closest to them
    float Swell( Home h , V3 p , double floor )
    {
        if ( floor > seaAt + .05 ) return 0f; float w = 0f; double best = 1e9;
        foreach ( CrystalBird b in h.flock.birds ) { if ( b.floats < 0 ) continue; double x = b.p.x - p.x , z = b.p.z - p.z , d = x * x + z * z; if ( d < best ) { best = d; w = b.waveIs; } }
        return w;
    }
}
}
