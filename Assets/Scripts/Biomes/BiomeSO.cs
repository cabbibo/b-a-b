using System;
using System.Collections.Generic;
using CrystalBirds;
using Plants;
using UnityEngine;

namespace Biomes
{
// What it's like where something has to be done first , until it's done.
//   AsItIs   nothing is different
//   Grey     all of it is there , without its colors
//   Frozen   pale and blue , and nothing moves
//   Bare     nothing grows , and nobody lives there
public enum BeforeLook { AsItIs , Grey , Frozen , Bare }

// A kind of place , as a collection of things: what grows there , who lives there , what there is to do , which crystals lie about
// and what it sounds like. Put one together in Bird Island > Biomes > Biome creator , and paint it with the Terrain Painter's
// Biome tab: all of it at once , or more of just one thing in it.
//
// Shares: how much of the group each thing is. They don't have to add up to a hundred , the creator shows what they come to.
[CreateAssetMenu( menuName = "Bird Island/Biome" , fileName = "New biome" )]
public class BiomeSO : ScriptableObject
{
    [Serializable] public class Grows
    {
        public PlantSO plant;
        [Range( 0f , 100f )] public float share = 50f;
        [Range( .25f , 3f )] public float size = 1f;
        [Tooltip( "Birds find on it what it feeds them." )] public bool feeds = true;
        [Tooltip( "It grows its own way in this biome , not as the plant itself says." )] public bool own;
        public Growing growing;
        [Tooltip( "It doesn't mind the trees and shrubs: it grows under them too." )] public bool growsUnder;
        [Tooltip( "The others keep out from under it." )] public TakesSpace space;
        public bool TakesUpSpace => plant != null && plant.Takes( space );
        public Growing How => own ? growing : plant.Grows();
    }
    [Serializable] public class Lives
    {
        [Tooltip( "A crystal bird , or one of the living birds." )] public ScriptableObject bird;
        [Range( 0f , 100f )] public float share = 50f;
        [Range( .25f , 3f )] public float size = 1f;
        [Tooltip( "Each flock its own size. 0 = all alike. 1 = from half as big to twice , 2 = from a quarter to four times." )] [Min( 0f )] public float sizeNoise = 0f;
    }
    [Serializable] public class ToDo
    {
        [Tooltip( "An activity , a race , or any prefab. Nothing: a spot that wakes up when you fly to it." )] public GameObject prefab;
        [Range( 0f , 100f )] public float share = 50f;
        [Range( .25f , 3f )] public float size = 1f;
        [Tooltip( "0 = all alike. 1 = from half as big to twice , 2 = from a quarter to four times." )] [Min( 0f )] public float sizeNoise = 0f;
    }
    [Serializable] public class Gems
    {
        [Tooltip( "The number it counts as when you collect it." )] public float type;
        [Range( 0f , 100f )] public float share = 50f;
        [Range( .25f , 3f )] public float size = 1f;
        [Tooltip( "0 = all alike. 1 = from half as big to twice , 2 = from a quarter to four times." )] [Min( 0f )] public float sizeNoise = 0f;
    }
    // Its colors on the ground. Until you choose them they come from the biome's one color.
    [Serializable] public struct Scheme
    {
        public bool chosen;
        [Tooltip( "Where it's flat." )] public Color ground;
        [Tooltip( "On slopes and cliffs." )] public Color steep;
        [Tooltip( "Where no light comes." )] public Color shade;
        [Tooltip( "The lines over the ground." )] public Color lines;
        [Tooltip( "How much of the ground's own look they cover." )] [Range( 0f , 1f )] public float howMuch;

        public static Scheme From( Color c )
        {
            Color.RGBToHSV( c , out float h , out float s , out float v );
            return new Scheme {
                ground = c ,
                steep  = Color.HSVToRGB( Mathf.Repeat( h - .05f , 1f ) , s * .7f , v * .6f ) ,
                shade  = Color.Lerp( Color.HSVToRGB( h , s , v * .25f ) , new Color( .1f , .08f , .25f ) , .5f ) ,
                lines  = Color.Lerp( c , Color.white , .5f ) ,
                howMuch = 1f };
        }
    }
    public enum Heard { Always , OnceItsAlive , UntilItsAlive }
    [Serializable] public class Sound
    {
        public AudioClip clip;
        [Range( 0f , 1f )] public float volume = .5f;
        public Heard heard = Heard.Always;
    }

    [Tooltip( "What the painter shows it as." )] public Color color = new Color( .4f , .75f , .4f );
    public Scheme scheme;
    public Scheme Colors => scheme.chosen ? scheme : Scheme.From( color );

    [Header( "What grows" )]
    [Tooltip( "How thick , all together. 1 = the ground is as full as its plants like it. As high as you want , but every plant costs something." )] [Min( 0f )] public float plantDensity = 1.5f;
    [Tooltip( "Trees and shrubs take up room , in the order of the list: the next ones don't stand under the ones before , and flowers and grass under none of them. 0 = everything grows through each other , 1 = just outside their crowns , 2 = twice as far." )] [Range( 0f , 2f )] public float avoidLarger = 1f;
    public List<Grows> plants = new List<Grows>();

    [Header( "Who lives there" )]
    [Tooltip( "All together , on 1000 x 1000 units of full paint. ( The creator shows it for 100 x 100. )" )] public float birdsPer = 60f;
    public List<Lives> birds = new List<Lives>();

    [Header( "What there is to do" )]
    [Tooltip( "All together , on 1000 x 1000 units of full paint. At least one wherever it's painted." )] public float activitiesPer = 6f;
    public List<ToDo> activities = new List<ToDo>();
    [Tooltip( "What it's like until that has been done. It comes to life outward from each one." )] public BeforeLook before = BeforeLook.Grey;
    [Range( 0f , 1f )] public float howMuch = .9f;
    [Tooltip( "Its birds only come once more than half of it is alive." )] public bool birdsWait = true;

    [Header( "Which crystals lie about" )]
    [Tooltip( "All together , on 100 x 100 units of full paint." )] public float crystalsPer = 2f;
    public List<Gems> crystals = new List<Gems>();
    public int crystalGives = 3;
    public Vector2 crystalSize = new Vector2( .7f , 1.8f );

    [Header( "What it sounds like" )]
    [Tooltip( "Always there , louder the more of this biome is round you." )] public List<Sound> loops = new List<Sound>();
    [Tooltip( "One now and then , from somewhere near you." )] public List<Sound> singles = new List<Sound>();
    [Tooltip( "Seconds between two of those." )] public Vector2 singlesEvery = new Vector2( 4f , 14f );

    // Counts up when any of them is changed , so whoever uses one can tell.
    [NonSerialized] public int version;
    public static int Changes { get; private set; }
    public void Changed() { version++; Changes++; }
    private void OnValidate() { Changed(); }

    public static float All<T>( List<T> of , Func<T , float> share ) { float a = 0f; foreach ( T t in of ) a += Mathf.Max( 0f , share( t ) ); return a; }
    // 0 to 1 , of what's really in there
    public float Part( Grows g ) { float a = All( plants , q => q.plant != null ? q.share : 0f ); return a > 0f && g.plant != null ? g.share / a : 0f; }
    public float Part( Lives l ) { float a = All( birds , q => q.bird != null ? q.share : 0f ); return a > 0f && l.bird != null ? l.share / a : 0f; }
    public float Part( ToDo t )  { float a = All( activities , q => q.share ); return a > 0f ? t.share / a : 0f; }
    public float Part( Gems g )  { float a = All( crystals , q => q.share ); return a > 0f ? g.share / a : 0f; }
}
}
