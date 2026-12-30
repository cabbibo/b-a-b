using UnityEngine;

namespace CrystalBirds
{
// What it does about you. A bird that wakes up sits where it is and minds its own business until you come close. Any bird can.
public enum Wakes { ByItself , FliesUp , BouncesDown , SlidesToTheSea }
public enum UpWhen { ByDay , ByNight , DayAndNight }

[System.Serializable]
public class Waking
{
    [Range( 3f , 120f )] [Tooltip( "How close you come before it goes , in meters. Come in fast and it hears you sooner" )] public float within = 30f;
    [Range( 0f , 1f )] [Tooltip( "One goes , and this many of the ones beside it can't help it" )] public float others = .5f;
    [Range( 3f , 18f )] [Tooltip( "How hard it pops up , in meters a second" )] public float pops = 10f;
    [Range( 0f , .9f )] [Tooltip( "How much of it is left after each bounce" )] public float bounce = .46f;
}

// You can catch it. It bursts , and later it is back where it lives.
[System.Serializable]
public class Caught
{
    public bool canBe = true;
    [Range( 0f , 6f )] [Tooltip( "How close counts , in meters from its middle. Big birds are a little easier by themselves" )] public float within = 1.6f;
    [Tooltip( "What you get" )] public int crystals = 50;
    [Range( 0f , 1f )] public float crystalType = .5f;
    [Tooltip( "How much it fills you up" )] public float fullness = 0f;
    [Tooltip( "It stays away this long , in seconds" )] public float backAfter = 20f;
    [Tooltip( "And comes back when you are this close to where it lives , in meters. Not while you look , if it can help it" )] public float backWithin = 120f;
}

public partial class CrystalBirdSO
{
    [Header( "What it does about you" )]
    [Tooltip( "By itself: it goes when it feels like it. The others sit tight until you are close. Flies up: all of them at once , and down again when you have gone. " +
              "Bounces down: pops up and bounces down the hill , and again as long as you are there. Slides to the sea: pops up , bounces , slides on its belly into the sea , and is back at the top when you are" )]
    public Wakes wakes;
    public Waking waking = new Waking();
    [Tooltip( "When it is awake" )] public UpWhen upWhen;
    public Caught caught = new Caught();
    // the way they all are to begin with
    public void DoesNothingAboutYou() { wakes = Wakes.ByItself; waking = new Waking(); upWhen = UpWhen.ByDay; caught = new Caught(); }
}
}
