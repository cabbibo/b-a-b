using System.Collections.Generic;
using LivingBirds;
using UnityEngine;

namespace Biomes
{
// Before and after. Every Activity , Race and BiomeTask that stands in a biome's paint belongs to it. Until it's done , the ground
// nearest to it is as the biome's "before" says. Then life runs outward from it , and once all of them are done the whole biome has it.
//
// It ends up as one small picture of the island ( BiomeLife.cginc ): the plants read it ( bare , frozen ) , and so does the
// picture on the screen ( BiomeBeforeEffect: colors ).
public partial class PaintedBiomes
{
    const int   M = 128;            // a side
    const float SPEED = 70f;        // units a second
    const float EDGE  = 25f;

    class Deed { public Component what; public Vector3 at; public BiomeSO biome; public bool done; public float reach; }     // reach: how far life has got
    readonly List<Deed> deeds = new List<Deed>();

    Texture2D life;
    Color32[] pixels;
    float     lookAgain , drawAgain;
    bool      stale;
    // everything as it is before , to look at while you edit
    static bool showBefore;
    public static bool ShowBefore { get => showBefore; set { if ( showBefore == value ) return; showBefore = value; foreach ( PaintedBiomes b in All ) b.stale = true; } }

    void BeginLife() { lookAgain = 0f; stale = true; }

    void EndLife()
    {
        if ( life != null ) { if ( Application.isPlaying ) Destroy( life ); else DestroyImmediate( life ); }
        life = null; deeds.Clear();
        Shader.SetGlobalVector( "_BiomeLifeAt" , Vector4.zero );
        BiomeBeforeEffect.Show( false );
    }

    static bool IsDone( Component c ) => c is Activity a ? a.completed || a.fullCompleted : c is Race r ? r.timesCompleted > 0 : c is BiomeTask t && t.Done;

    // The biome that has the most paint there , of those that wait for something
    BiomeSO WaitsAt( Vector3 p )
    {
        BiomeSO best = null; float most = .1f;
        for ( int i = 0; i < brushes.Count; i++ ) {
            Brush b = brushes[i];
            if ( b.biome == null || b.what != What.Whole ) continue;
            float v = At( i , p );
            if ( v > most ) { most = v; best = b.biome; }
        }
        return best != null && best.before != BeforeLook.AsItIs ? best : null;
    }

    void FindDeeds()
    {
        bool any = brushes.Exists( b => b.biome != null && b.what == What.Whole && b.biome.before != BeforeLook.AsItIs );
        var here = new List<Component>();
        if ( any ) { here.AddRange( FindObjectsOfType<Activity>() ); here.AddRange( FindObjectsOfType<Race>() ); here.AddRange( BiomeTask.All ); if ( !Application.isPlaying ) foreach ( BiomeTask t in FindObjectsOfType<BiomeTask>() ) if ( !here.Contains( t ) ) here.Add( t ); }
        for ( int i = deeds.Count - 1; i >= 0; i-- ) if ( deeds[i].what == null || !here.Contains( deeds[i].what ) ) { deeds.RemoveAt( i ); stale = true; }
        foreach ( Component c in here ) {
            if ( c == null || c.gameObject.scene != gameObject.scene ) continue;
            Vector3 at = c is Activity a && a.mainPointOfInterest != null ? a.mainPointOfInterest.position : c.transform.position;
            BiomeSO b  = WaitsAt( at );
            Deed    d  = deeds.Find( q => q.what == c );
            if ( b == null ) { if ( d != null ) { deeds.Remove( d ); stale = true; } continue; }
            if ( d == null ) {
                deeds.Add( d = new Deed { what = c , done = IsDone( c ) } );
                d.reach = d.done ? 1e6f : 0f;       // from another time: it's been like that all along
                stale = true;
            }
            if ( d.at != at || d.biome != b ) { d.at = at; d.biome = b; stale = true; }
        }
    }

    // 0 to 1. A biome without anything to do in it is alive.
    public float Alive( BiomeSO b )
    {
        int all = 0 , done = 0;
        foreach ( Deed d in deeds ) if ( d.biome == b ) { all++; if ( d.done ) done++; }
        return all == 0 ? 1f : done / (float)all;
    }

    void Life()
    {
        if ( Time.realtimeSinceStartup > lookAgain ) { lookAgain = Time.realtimeSinceStartup + ( Application.isPlaying && !started ? .5f : 5f ); started = true; FindDeeds(); }
        bool playing = Application.isPlaying;
        float far = playing && deeds.Count > 0 ? Size().magnitude + EDGE : 0f;      // then it's everywhere
        if ( playing ) foreach ( Deed d in deeds ) {
            bool done = IsDone( d.what );
            if ( done != d.done ) { d.done = done; d.reach = 0f; stale = true; }
            if ( d.done && d.reach < far ) { d.reach += SPEED * Time.deltaTime; stale = true; }
        }
        // ten times a second is plenty for something that spreads this slowly
        if ( !stale || playing && Time.unscaledTime < drawAgain ) return;
        stale = false;
        drawAgain = Time.unscaledTime + .1f;
        Picture( playing );
    }

    readonly List<Deed> of = new List<Deed>();

    void Picture( bool playing )
    {
        IslandData i = Island(); Vector3 size = Size();
        bool any = false;
        if ( i != null && size.x > 0f && ( playing ? deeds.Count > 0 : showBefore ) ) {
            pixels ??= new Color32[M * M];
            System.Array.Clear( pixels , 0 , pixels.Length );
            Vector3 from = i.transform.position;
            var seen = new HashSet<BiomeSO>();
            for ( int k = 0; k < brushes.Count; k++ ) {
                BiomeSO b = brushes[k].biome;
                if ( b == null || brushes[k].what != What.Whole || b.before == BeforeLook.AsItIs || b.howMuch <= 0f ) continue;
                of.Clear();
                bool all = true;
                foreach ( Deed d in deeds ) if ( d.biome == b ) { of.Add( d ); all &= d.done; }
                if ( playing && of.Count == 0 ) continue;
                float[] paint = PaintOf( k , out float full );
                if ( paint == null || full <= 0f ) continue;
                // all done: every one of them goes on to the end of the island. If not , only as far as the ones that aren't
                int step = CrowdPaint.N / M , on = (int)b.before - 1;
                for ( int z = 0; z < M; z++ ) for ( int x = 0; x < M; x++ ) {
                    float w = paint[( z * step + step / 2 ) * CrowdPaint.N + x * step + step / 2];
                    if ( w <= .01f ) continue;
                    float alive = 0f;
                    if ( playing ) {
                        Vector2 p = new Vector2( from.x + ( x + .5f ) / M * size.x , from.z + ( z + .5f ) / M * size.z );
                        float near = float.MaxValue; Deed first = null;
                        foreach ( Deed d in of ) {
                            float q = ( new Vector2( d.at.x , d.at.z ) - p ).sqrMagnitude;
                            if ( all && alive < 1f ) alive = Mathf.Max( alive , Mathf.Clamp01( ( d.reach - Mathf.Sqrt( q ) ) / EDGE ) );
                            if ( q < near ) { near = q; first = d; }
                        }
                        if ( first != null && first.done ) alive = Mathf.Max( alive , Mathf.Clamp01( ( first.reach - Mathf.Sqrt( near ) ) / EDGE ) );
                    }
                    int   n = z * M + x;
                    byte  v = (byte)( Mathf.Clamp01( Mathf.Clamp01( w * 1.5f ) * ( 1f - alive ) * b.howMuch ) * 255f );
                    Color32 c = pixels[n];
                    if ( on == 0 ) c.r = (byte)Mathf.Max( c.r , v ); else if ( on == 1 ) c.g = (byte)Mathf.Max( c.g , v ); else c.b = (byte)Mathf.Max( c.b , v );
                    pixels[n] = c;
                    any |= v > 0;
                }
            }
            if ( any ) {
                if ( life == null ) life = new Texture2D( M , M , TextureFormat.RGBA32 , false , true ) { name = "How alive the biomes are" , wrapMode = TextureWrapMode.Clamp , hideFlags = HideFlags.HideAndDontSave };
                life.SetPixels32( pixels );
                life.Apply( false );
                Shader.SetGlobalTexture( "_BiomeLife" , life );
                Shader.SetGlobalVector( "_BiomeLifeAt" , new Vector4( from.x , from.z , 1f / size.x , 1f / size.z ) );
            }
        }
        if ( !any ) Shader.SetGlobalVector( "_BiomeLifeAt" , Vector4.zero );
        BiomeBeforeEffect.Show( any );
    }
}
}
