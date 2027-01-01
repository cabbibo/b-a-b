using System.Collections.Generic;
using LivingBirds;
using UnityEngine;

namespace Biomes
{
// What a biome sounds like: its loops , as loud as there's paint round you , and now and then one of its single sounds from
// somewhere near. Two biomes that run into each other fade into each other.
public partial class PaintedBiomes
{
    class Loop { public AudioSource from; public float now; }
    readonly Dictionary<( int , int ) , Loop> loops = new Dictionary<( int , int ) , Loop>();
    readonly List<AudioSource> singles = new List<AudioSource>();
    readonly Dictionary<int , float> next = new Dictionary<int , float>();
    Transform speakers;

    void EndSounds()
    {
        if ( speakers != null ) { if ( Application.isPlaying ) Destroy( speakers.gameObject ); else DestroyImmediate( speakers.gameObject ); }
        speakers = null; loops.Clear(); singles.Clear(); next.Clear();
    }

    AudioSource Speaker( string name , bool round )
    {
        if ( speakers == null ) { speakers = new GameObject( "Sounds of the biomes" ).transform; speakers.SetParent( transform , false ); }
        var s = new GameObject( name ).AddComponent<AudioSource>();
        s.transform.SetParent( speakers , false );
        s.playOnAwake = false; s.spatialBlend = round ? 1f : 0f; s.minDistance = 8f; s.maxDistance = 120f; s.dopplerLevel = 0f;
        return s;
    }

    public static bool HeardNow( BiomeSO.Sound s , float alive ) => s.clip != null && s.volume > 0f && ( s.heard == BiomeSO.Heard.Always || s.heard == BiomeSO.Heard.OnceItsAlive == alive > .5f );

    void Sounds()
    {
        if ( !BirdManager.You( out Vector3 you ) ) return;
        for ( int i = 0; i < brushes.Count; i++ ) {
            BiomeSO b = brushes[i].biome;
            if ( b == null || brushes[i].what != What.Whole || b.loops.Count + b.singles.Count == 0 ) continue;
            float here = Mathf.Clamp01( At( i , you ) ) , alive = Alive( b );

            for ( int k = 0; k < b.loops.Count; k++ ) {
                BiomeSO.Sound s = b.loops[k];
                float to = HeardNow( s , alive ) ? here * s.volume : 0f;
                if ( !loops.TryGetValue( ( i , k ) , out Loop l ) ) { if ( to <= 0f ) continue; loops[( i , k )] = l = new Loop { from = Speaker( b.name + " , " + s.clip.name , false ) }; l.from.loop = true; }
                l.now = Mathf.MoveTowards( l.now , to , Time.unscaledDeltaTime * .35f );
                l.from.volume = l.now * GameAudio.Effects;
                if ( l.now > 0f && ( !l.from.isPlaying || l.from.clip != s.clip ) && s.clip != null ) { l.from.clip = s.clip; l.from.time = Random.value * s.clip.length * .95f; l.from.Play(); }
                else if ( l.now <= 0f && l.from.isPlaying ) l.from.Stop();
            }

            if ( b.singles.Count == 0 || here < .15f ) continue;
            if ( !next.TryGetValue( i , out float at ) ) next[i] = at = Time.time + Random.Range( 0f , b.singlesEvery.y );
            if ( Time.time < at ) continue;
            next[i] = Time.time + Mathf.Max( .3f , Random.Range( b.singlesEvery.x , b.singlesEvery.y ) );
            BiomeSO.Sound one = b.singles[Random.Range( 0 , b.singles.Count )];
            if ( !HeardNow( one , alive ) ) continue;
            AudioSource free = singles.Find( q => !q.isPlaying );
            if ( free == null ) { if ( singles.Count >= 8 ) continue; singles.Add( free = Speaker( "One now and then" , true ) ); }
            Vector2 r = Random.insideUnitCircle.normalized * Random.Range( 12f , 45f );
            free.transform.position = you + new Vector3( r.x , Random.Range( -2f , 8f ) , r.y );
            free.clip = one.clip; free.volume = one.volume * GameAudio.Effects; free.pitch = Random.Range( .94f , 1.06f );
            free.Play();
        }
    }
}
}
