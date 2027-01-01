using System;
using UnityEngine;

public enum WeatherKind { Clear , Cloudy , Rain , Snow , Sandstorm , Fog }

// How each kind of weather looks , and which each island has before and after its main task .
// Bird Island > Terrain > Weather opens it ( and makes the asset the first time ) : tune it while playing and it stays .
public class WeatherBook : ScriptableObject
{
    [Serializable]
    public class Look
    {
        [HideInInspector] public string name;

        [Tooltip( "How much is coming down ( or , for fog , 1 = on )" )]
        [Range( 0 , 1 )] public float amount;
        [Tooltip( "How much of the sky is cloud" )]
        [Range( 0 , 1 )] public float clouds;
        [Tooltip( "How much darker the land gets under them" )]
        [Range( 0 , 1 )] public float shade;
        [Tooltip( "About how far you can see , in meters . 0 = as far as ever" )]
        public float seeFor;
        [Tooltip( "How hard it blows , meters a second . Which way comes from the island" )]
        public float wind;

        public Color air   = Color.white;
        public Color cloud = Color.white;

        [Header( "What's falling" )]
        [Tooltip( "Meters a second , down" )]
        public float speed = 10;
        [Range( .3f , 3 )] public float size = 1;
        [Tooltip( "How much rainbow's in it" )]
        [Range( 0 , 1 )] public float prism = .5f;

        [Header( "Lightning" )]
        [Tooltip( "Strikes a minute . 0 = none . They're never closer than 4 seconds" )]
        [Range( 0 , 12 )] public float lightning;
    }

    [Serializable]
    public class Island
    {
        [HideInInspector] public string name;
        public WeatherKind before;
        public WeatherKind after;
    }

    [Tooltip( "Seconds from one weather to another , when a quest or a button changes it" )]
    public float changeTime = 5;
    [Tooltip( "How bright all of it is" )]
    [Range( 0 , 2 )] public float brightness = 1;
    [Tooltip( "Strokes , out of all there can be : turn down for slow machines" )]
    [Range( .1f , 1 )] public float howMany = 1;
    [Tooltip( "Fog : how wide it opens as it splits , in meters each way" )]
    public float fogOpens = 1500;

    [Header( "Lightning ( each weather below says how often )" )]
    [Tooltip( "How near and how far it hits , in meters . Never further than you could see it" )]
    public float lightningNear = 260;
    public float lightningFar = 2200;
    [Tooltip( "How much it lights everything up" )]
    [Range( 0 , 1.5f )] public float lightningBright = 1;
    [Tooltip( "How many stay up in the clouds and only light them" )]
    [Range( 0 , 1 )] public float lightningInClouds = .3f;
    [Range( 0 , 1 )] public float thunder = .8f;
    [Tooltip( "For anyone flashing is bad for : they come up slowly and dimly instead" )]
    public bool softFlashes;

    [Header( "The kinds" )]
    public Look clear , cloudy , rain , snow , sandstorm , fog;

    [Tooltip( "Before and after each island's main task" )]
    public Island[] islands;
    [Tooltip( "The Ether , the tutorial , everywhere that isn't an island" )]
    public WeatherKind elsewhere = WeatherKind.Clear;


    public const int Kinds = 6;

    public Look this[ int kind ] => kind switch {
        1 => cloudy , 2 => rain , 3 => snow , 4 => sandstorm , 5 => fog , _ => clear
    };

    // which it should be on this level ( MainTask's numbers )
    public WeatherKind For( int level , bool after )
    {
        if ( islands == null || level < 0 || level >= islands.Length || islands[level] == null ) return elsewhere;
        return after ? islands[level].after : islands[level].before;
    }


    // how it comes
    void Reset() => Defaults();

    public void Defaults()
    {
        clear     = new Look { air = C( 150 , 170 , 210 ) , cloud = C( 200 , 206 , 228 ) , wind = 4 };
        cloudy    = new Look { clouds = .8f , shade = .34f , seeFor = 45000 , wind = 7 , air = C( 150 , 163 , 205 ) , cloud = C( 196 , 202 , 232 ) };
        rain      = new Look { amount = 1 , clouds = .97f , shade = .42f , seeFor = 1500 , wind = 13 , air = C( 112 , 126 , 176 ) , cloud = C( 139 , 150 , 192 ) , speed = 19 , prism = .6f , lightning = 2.5f };
        snow      = new Look { amount = 1 , clouds = .86f , shade = .16f , seeFor = 620 , wind = 6 , air = C( 196 , 204 , 232 ) , cloud = C( 214 , 216 , 238 ) , speed = 2.3f , prism = .55f };
        sandstorm = new Look { amount = 1 , seeFor = 210 , wind = 14 , air = C( 240 , 184 , 96 ) , cloud = C( 240 , 200 , 130 ) , speed = -.6f , prism = .12f , lightning = 2 };
        fog       = new Look { amount = 1 , seeFor = 95 , wind = 5 , air = C( 255 , 178 , 176 ) , cloud = C( 255 , 214 , 206 ) };

        islands = new[] {
            I( "Heaven" , WeatherKind.Fog ) , I( "Temple" , WeatherKind.Clear ) , I( "Desert" , WeatherKind.Sandstorm ) , I( "Tree" , WeatherKind.Clear ) ,
            I( "Lighthouse" , WeatherKind.Rain ) , I( "Cave" , WeatherKind.Clear ) , I( "City" , WeatherKind.Clear )
        };
        Names();
    }

    static Color  C( byte r , byte g , byte b ) => new Color32( r , g , b , 255 );
    static Island I( string name , WeatherKind before ) => new Island { name = name , before = before , after = WeatherKind.Clear };

    void Names()
    {
        for ( int i = 0; i < Kinds; i++ ) if ( this[i] != null ) this[i].name = ( (WeatherKind)i ).ToString();
    }


    static WeatherBook instance;

    // the asset , or how it comes if there isn't one yet
    public static WeatherBook Instance
    {
        get
        {
            if ( instance == null ) instance = Resources.Load<WeatherBook>( "WeatherBook" );
            if ( instance == null ) {
                instance           = CreateInstance<WeatherBook>();
                instance.hideFlags = HideFlags.HideAndDontSave;
                instance.Defaults();
            }

            return instance;
        }
    }

#if UNITY_EDITOR
    // ( after the asset's made : stop using the one that isn't it )
    public static void Forget() => instance = null;
#endif
}
