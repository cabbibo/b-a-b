using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Biomes
{
// What a biome sounds like , without playing the game: for the Biome creator. The same rules as PaintedBiomes.Sounds , as if you
// stood right in the middle of it.
public class BiomeHearing
{
    GameObject speakers;
    readonly List<AudioSource> loops = new List<AudioSource>() , singles = new List<AudioSource>();
    BiomeSO of; double next;

    AudioSource Speaker( List<AudioSource> into )
    {
        if ( speakers == null ) {
            speakers = EditorUtility.CreateGameObjectWithHideFlags( "Sounds of the Biome creator" , HideFlags.HideAndDontSave );
            if ( Object.FindObjectOfType<AudioListener>() == null ) speakers.AddComponent<AudioListener>();         // nobody here to hear it
        }
        AudioSource s = speakers.AddComponent<AudioSource>();
        s.playOnAwake = false; s.spatialBlend = 0f;
        into.Add( s );
        return s;
    }

    public void Hush()
    {
        if ( speakers != null ) Object.DestroyImmediate( speakers );
        speakers = null; of = null; loops.Clear(); singles.Clear();
    }

    // called all the time
    public void Hear( BiomeSO b , bool alive )
    {
        if ( of != b ) { Hush(); of = b; next = EditorApplication.timeSinceStartup + 1.0; }

        while ( loops.Count < b.loops.Count ) Speaker( loops );
        for ( int k = 0; k < loops.Count; k++ ) {
            AudioSource   l = loops[k];
            BiomeSO.Sound s = k < b.loops.Count ? b.loops[k] : null;
            if ( s == null || !PaintedBiomes.HeardNow( s , alive ? 1f : 0f ) ) { if ( l.isPlaying ) l.Stop(); continue; }
            l.volume = s.volume;
            if ( l.isPlaying && l.clip == s.clip ) continue;
            l.clip = s.clip; l.loop = true; l.time = Random.value * s.clip.length * .95f; l.Play();
        }

        double t = EditorApplication.timeSinceStartup;
        next = System.Math.Min( next , t + Mathf.Max( .3f , b.singlesEvery.y ) );       // you made it shorter
        if ( b.singles.Count == 0 || t < next ) return;
        next = t + Mathf.Max( .3f , Random.Range( b.singlesEvery.x , b.singlesEvery.y ) );
        BiomeSO.Sound one = b.singles[Random.Range( 0 , b.singles.Count )];
        if ( !PaintedBiomes.HeardNow( one , alive ? 1f : 0f ) ) return;
        AudioSource free = singles.Find( q => !q.isPlaying );
        if ( free == null ) { if ( singles.Count >= 8 ) return; free = Speaker( singles ); }
        free.clip = one.clip; free.volume = one.volume; free.pitch = Random.Range( .94f , 1.06f ); free.panStereo = Random.Range( -.7f , .7f );
        free.Play();
    }
}
}
