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

// Food it has to go and get. Any bird can.
public enum Hunts { WhatIsThere , Fishes , HuntsBirds , HuntsButterflies }

[System.Serializable]
public class Hunting
{
    [Range( 5f , 120f )] [Tooltip( "How often it goes , in seconds , more or less" )] public float every = 24f;
    [Range( 3f , 25f )] [Tooltip( "Fishes: how high over the water it folds up and falls" )] public float from = 8f;
    [Tooltip( "Fishes: it hangs there on the spot first. Off: it comes past and goes straight in" )] public bool hangs = true;
}

// You fly right up behind it and the game is on.
[System.Serializable]
public class Chase
{
    [Tooltip( "It sprints and weaves ahead of you until it is out of breath. Then it gives in and flies home , and you can follow it" )] public bool runs = true;
    [Range( 4f , 50f )] [Tooltip( "How close you come before it runs , in meters. Slowly , and you get a lot closer" )] public float within = 11f;
    [Range( 2f , 30f )] [Tooltip( "How long it can keep that up , in seconds" )] public float breath = 8f;
    [Range( .5f , 1.5f )] [Tooltip( "How fast it is next to you. Over 1: you only get it when it is tired" )] public float pace = .95f;
    [Range( 0f , 1f )] [Tooltip( "How it slips away at the last moment" )] public float jinks = .45f;
    [Tooltip( "What you get for following it all the way home" )] public int crystalsAtHome = 150;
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
    [Tooltip( "Fishes: hangs over the water , falls in and comes up with one. Hunts birds: climbs over another flock and comes down through it. Hunts butterflies: goes after one , all twists and turns , and snaps at it. What is there: seeds and crumbs , where it lands" )] public Hunts hunts;
    public Hunting hunting = new Hunting();
    public Chase chase = new Chase();
    // the way they all are to begin with
    public void DoesNothingAboutYou() { wakes = Wakes.ByItself; waking = new Waking(); upWhen = UpWhen.ByDay; caught = new Caught(); hunts = Hunts.WhatIsThere; hunting = new Hunting(); chase = new Chase(); }
}
}
