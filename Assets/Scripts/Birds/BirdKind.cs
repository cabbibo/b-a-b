using UnityEngine;

namespace LivingBirds
{
// What a kind of bird is: a body, what it wants, how it gets it, and how it answers you.
// These numbers are all there is. Nothing else in the code knows what a hummingbird is.

public enum FlightStyle { Flutter , Hover , FlapAndGlide , Row , Soar , Hop }

public enum Company { Alone , Loose , Murmuration , Line , Crowd }

public enum Awake { Always , Day , Dusk }

[System.Flags]
public enum Food
{
    SipFlowers      = 1 ,
    PeckGround      = 2 ,
    WadeShallows    = 4 ,
    CatchInsects    = 8 , // on the wing
    PounceOnMeadow  = 16 ,
    ScavengeCarrion = 32
}

[System.Flags]
public enum RestOn { Branch = 1 , Ground = 2 , Water = 4 , Cliff = 8 , Flower = 16 }

[System.Serializable]
public class BirdKind
{
    public string name = "Bird";

    [Header( "Body" )]
    [Tooltip( "Wing tip to wing tip, in units. Your wren flies at about 25 units a second." )]
    public float wingspan = 1.5f;
    [Tooltip( "Easy flying speed, units per second." )]
    public float speed = 11f;
    [Range( 0f , 1f )]
    [Tooltip( "0 = a butterfly: turns in a blink, thrown about by your wind. 1 = a vulture: wide slow turns, flies high." )]
    public float weight = .3f;
    public FlightStyle flight = FlightStyle.FlapAndGlide;

    [Header( "Wants ( seconds until it can't ignore it )" )]
    public float hungryAfter = 60f;
    public float tiredAfter  = 60f;
    public float lonelyAfter = 60f;
    public float boredAfter  = 60f;

    [Header( "Ways" )]
    public Food    eats    = Food.PeckGround;
    public RestOn  restsOn = RestOn.Branch;
    public Company company = Company.Loose;
    public Awake   awake   = Awake.Day;

    [Header( "You" )]
    [Tooltip( "How close you get before it goes, if you fly straight at it at cruising speed. Coming in slowly gets you closer." )]
    public float nerve = 12f;
    [Range( 0f , 1f )]
    [Tooltip( "When it's bored, how likely it is to come and play with you." )]
    public float nosy = 0f;
    [Tooltip( "Seconds it can keep ahead of you before it gives up and heads for home." )]
    public float breath = 8f;
    [Tooltip( "How fast it flees, as a share of YOUR speed, so a chase is fair at any speed." )]
    public float pace = 1f;
    [Range( 0f , 1f )]
    [Tooltip( "How well it jinks aside just as you're about to touch it." )]
    public float dodge = .3f;
    [Tooltip( "How close counts as catching it." )]
    public float catchRadius = 2f;
}
}
