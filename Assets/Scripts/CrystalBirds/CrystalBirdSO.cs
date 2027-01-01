using UnityEngine;

namespace CrystalBirds
{
// What a bird can do. Each of these came from one bird or another , and works on any of them.
public enum Fly
{
    Plainly , Soars , RowsDeep , Bounds , ClapsAndCoasts , Surges , BanksHard , Weaves , WindsLikeARibbon ,
    SwingsLikeAPendulum , Sways , Flits , SkimsLow , HangsOnTheWind , Pulses , HangsUpright , RearsUp ,
    ClimbsAndDives , RollsOver , Cartwheels , Tumbles , ShutsAndSpins , ComesApart , FluttersAllNerves ,
    HoversAndDarts , CirclesALight , JinksLikeABat , CutsLongCurves , LeapsAndGlides , RollsLikeAManta
}
public enum Landing
{
    Plainly , Struts , Hops , Bounces , Skids , Rolls , SkisOnWater , FloatsDown , SpinsLikeASeed ,
    HangsOnTheWind , DropsFolded , DivesAndBrakes , Tumbles , OnItsPoint , OpensLikeALily , LikeACrystal ,
    AsStandingStones
}
public enum Walk { Plainly , Struts , Waddles , Hops , Bounds , RunsInBursts , Shuffles , Skates , Twirls , RollsOver }
public enum TakeOff { Plainly , SpringsUp , TakesARun , RisesStraight , TwirlsUp , BurstsUp , LeapsLow , Somersaults }
public enum Eat { Pecks , Stabs , ProbesDeep , TipsUp , Sweeps , Stamps , Hammers , Rocks , ThrowsItsHeadBack , ShadesIt }
public enum Fright { Flees , Freezes , PuffsUp , BurstsAway , Runs , PlaysDead , DivesLow , RollsAway }
public enum Show { Plainly , OpensEverything , FansItsTail , Bows , Sways , Twirls , Ripples , Flutters , StretchesUp }
public enum Flock
{
    Loosely , InAV , InALine , SideBySide , StackedHigh , AsOneSheet , InPairs , WindingRound , InARing ,
    Swirling , InACloud , ScatteredWide
}
public enum Perch { OnTheGround , OnTheWater , OnABranch , UnderABranch , OnATrunk , UnderARoof }
public enum Swim { StaysOnTop , LikeAFish , LikeAManta }
public enum Hold { ByItsFeet , ByItsRoot , ByItsTop , FlatAgainstIt }
public enum Cutting { Blunt , Slim , Kite , Diamond , Long , Petal , Point , Triangle , Wedge , Drop , Bar , Gem , Head }
public enum When
{
    WingsUp , WingsDown , QuickInTheBeat , Braking , NotShutYet , RoundOnce , RoundOnceLater , RoundTwice ,
    RoundTwiceLater , Walking , Stepping , SteppingLater
}
public enum Gait { Walks , Hops }
public enum Drawn { Plain , LeadLines , PenLines , Hatched }
public enum Thing { Food , Water , APerch , ANest , Flowers , Company , Shelter , RisingAir , ShinyThings , You }
public enum WhenFound { EatsIt , SitsOnIt , CirclesIt , CollectsIt , HidesInIt , PlaysWithIt }
public enum Roams { StaysPut , Wanders , MakesRounds , Migrates , FollowsAPath , FollowsYou }
public enum LeavesWhen { TimeIsUp , FoodRunsOut , WeatherTurns , ItGetsScared , TaskIsDone }
public enum PathEnds { Loops , BackAndForth , Once }

// Where a feather goes when the wing is put away. Beside the upright bird , not flat over its back.
[System.Serializable]
public class Shut
{
    [Range( -90f , 95f )] [Tooltip( "Which way it points once it is put away. 90 is straight back , below 0 is forward" )] public float angle = 0f;
    [Range( -45f , 70f )] [Tooltip( "Tip up or down" )] public float slope = 0f;
    [Range( 0f , 90f )] [Tooltip( "0 lies flat , 90 stands on edge along the body" )] public float onEdge = 0f;
    [Range( 0f , 1f )] [Tooltip( "0 goes in first , 1 last" )] public float late = 0f;
    [Range( -10f , 10f )] [Tooltip( "How much it sinks and lifts as the bird breathes" )] public float give = 0f;
    [Range( -20f , 45f )] [Tooltip( "Up and over the others on its way in" )] public float over = 0f;
    [Tooltip( "So that the left wing is never quite the right one" )] public Vector2 otherSide;
    [Tooltip( "Goes round this way , not to pass through the body" )] public Vector3 aside;
    [Tooltip( "For one that hangs from an arm: where on it , once shut" )] public Vector3 at;
}

// One feather: one whole crystal. A few of them can be the arm that carries the others.
[System.Serializable]
public class Feather
{
    [Range( .1f , 4f )] public float length = 1f;
    [Range( -90f , 120f )] [Tooltip( "Where it points with the wing open. 0 is straight out , 90 straight back" )] public float angle = 0f;
    [Tooltip( "Its corner on the front edge. x: how far along , y: how far out , both as parts of its length" )] public Vector2 front;
    [Tooltip( "Its corner on the back edge" )] public Vector2 back;
    [Range( .01f , .4f )] public float thick = 0f;
    public Color color;
    [Tooltip( "On the left wing , if that is another color. Clear: the same" )] public Color colorLeft;
    [Tooltip( "Where it starts: out , up , forward" )] public Vector3 root;
    [Range( -60f , 60f )] [Tooltip( "Tips this whole feather up or down" )] public float turn = 0f;
    [Range( 0f , 1f )] [Tooltip( "0 is the front one of the wing , 1 the last" )] public float order = 0f;
    [Range( 0f , 1f )] [Tooltip( "When the beat gets to it. 0 is last , 1 first" )] public float ripple = 0f;
    [Range( 0f , 1f )] [Tooltip( "How much grows on it at the higher levels" )] public float ornate = .5f;
    [Tooltip( "So that the left wing is never quite the right one" )] public Vector2 otherSide;
    [Tooltip( "Which feather of this wing carries it. -1: the body does" )] public int hangsFrom = -1;
    [Tooltip( "Where on that one: aside , up , along" )] public Vector3 hangsAt;
    [Range( -180f , 180f )] [Tooltip( "Turned this much from the one that carries it" )] public float hangsAngle = 0f;
    [Range( 0f , 1f )] [Tooltip( "0 at its root , 1 at its tip" )] public float hangsAlong = 0f;
    [Range( 0f , 2f )] [Tooltip( "How much it fans open and shut on the way" )] public float hangsSpread = 1f;
    [Tooltip( "Where it starts once the wing is shut" )] public Vector3 sits;
    [Tooltip( "On: elbow back , wrist forward , on edge down the side. Off: laid back as in Old Fold" )] public bool foldsLikeAnArm = true;
    public Shut shut = new Shut();
    [Tooltip( "Angle , slope , roll , breath" )] public Vector4 oldFold;
}

// One wing and how it beats. The left one is its mirror , except where something says otherwise.
[System.Serializable]
public class Wing
{
    [Range( -90f , 120f )] [Tooltip( "Angle of the front feather , open" )] public float from = 0f;
    [Range( -90f , 120f )] [Tooltip( "Angle of the last one , open" )] public float to = 0f;
    [Range( -28f , 44f )] [Tooltip( "Holds its wings high or low" )] public float held = 9f;
    [Range( -16f , 34f )] [Tooltip( "Tips droop" )] public float droop = 5f;
    [Range( 0f , 82f )] [Tooltip( "How deep it beats , in degrees" )] public float deep = 40f;
    [Range( 0f , .6f )] [Tooltip( "How late the beat gets to the last feather" )] public float ripple = .12f;
    [Range( 0f , 1f )] [Tooltip( "For a second pair: how far behind the first it beats" )] public float behind = 0f;
    [Range( 0f , 58f )] [Tooltip( "Twists into the stroke" )] public float twist = 15f;
    [Range( 0f , 85f )] [Tooltip( "Turns its feathers to let the air through going up" )] public float opens = 26f;
    [Range( 0f , 62f )] [Tooltip( "Draws the wing in going up" )] public float drawsIn = 20f;
    [Range( 0f , 62f )] [Tooltip( "Bends at the wrist going up" )] public float wrist = 20f;
    [Range( 0f , 30f )] [Tooltip( "Gives under its own weight" )] public float bends = 7f;
    [Range( 8f , 50f )] [Tooltip( "How fast the front feather follows" )] public float stiffFront = 23f;
    [Range( 8f , 50f )] [Tooltip( "How fast the last one does" )] public float stiffBack = 28f;
    [Range( .12f , 1.2f )] [Tooltip( "How soon a feather is still. Low rings on" )] public float settles = .56f;
    [Range( 0f , .03f )] [Tooltip( "How much a turn pulls on them" )] public float sags = .005f;
    [Range( 0f , 60f )] [Tooltip( "Up and over the body on the way shut" )] public float over = 0f;
    [Tooltip( "The one that carries others first" )] public Feather[] feathers = new Feather[0];
}

[System.Serializable]
public class TailFeather
{
    [Range( .1f , 5f )] public float length = 1f;
    [Range( -60f , 60f )] [Tooltip( "0 is straight back" )] public float angle = 0f;
    [Tooltip( "Its corner on the right. x: how far along , y: how far out" )] public Vector2 front;
    [Tooltip( "And on the left" )] public Vector2 back;
    [Range( .01f , .4f )] public float thick = 0f;
    public Color color;
    [Tooltip( "From where the body ends" )] public Vector3 at;
    [Range( 0f , 1f )] [Tooltip( "How much grows on it at the higher levels" )] public float ornate = .5f;
}

[System.Serializable]
public class TrailStone
{
    [Tooltip( "How far behind the bird its middle is" )] public float along = 0f;
    public float length = 1f;
    [Range( .01f , .5f )] public float wide = .1f;
    [Range( .05f , .95f )] [Tooltip( "Where along it" )] public float widest = 0f;
    public float thick = 0f;
    public Color color;
    [Range( 0f , 1f )] public float ornate = .3f;
}

// A tail that goes where the bird has been , each crystal of it on its own.
[System.Serializable]
public class Trail
{
    [Range( 0f , 12f )] [Tooltip( "0: it has none" )] public float length = 0f;
    [Tooltip( "Where on the body it starts" )] public Vector3 from;
    [Range( 4 , 40 )] [Tooltip( "How many points the road it flew is kept in" )] public int points = 26;
    [Range( 0f , .5f )] public float stiff = .045f;
    [Range( 0f , 4f )] [Tooltip( "How much it sinks when it flies slowly" )] public float heavy = 1.7f;
    [Range( 0f , 2f )] public float sways = .5f;
    [Range( 0f , 1f )] [Tooltip( "How much of it lies out behind it" )] public float onTheGround = .72f;
    [Range( 0f , 2f )] [Tooltip( "How tight it curls up once it is down" )] public float curls = 1f;
    [Range( 0f , .5f )] [Tooltip( "Two of them , this far out from the middle. 0: one" )] public float two = 0f;
    [Range( 0f , .4f )] [Tooltip( "How far those two drift apart" )] public float apart = 0f;
    public TrailStone[] stones = new TrailStone[0];
}

// A piece of the neck. The last one is the head , and a bird without a neck has just that one.
[System.Serializable]
public class NeckStone
{
    public float length = .4f;
    [Tooltip( "Its corner on the right. x: how far along , y: how far out" )] public Vector2 front;
    [Tooltip( "And on the left" )] public Vector2 back;
    public float thick = .1f;
    [Tooltip( "Air before it" )] public float gap = .08f;
    public Color color;
    [Range( 0f , 1f )] public float ornate = .3f;
    [Range( -30f , 90f )] [Tooltip( "How steep it stands on the ground" )] public float standing = 20f;
    [Range( -90f , 30f )] [Tooltip( "And when the bird bows to eat" )] public float bowed = -50f;
    [Range( -40f , 40f )] [Tooltip( "And in the air" )] public float flying = 0f;
    [Range( 0f , 8f )] public float sways = 2.2f;
}

[System.Serializable]
public class Body
{
    [Range( .3f , 5f )] public float length = 1.4f;
    [Tooltip( "Its corner on the right. x: how far along , y: how far out" )] public Vector2 front;
    [Tooltip( "And on the left" )] public Vector2 back;
    public float thick = .3f;
    public Color color;
    public Vector3 at;
    [Range( 0f , 1f )] [Tooltip( "Where along it the bird is balanced" )] public float balance = .5f;
    [Range( 0f , 1f )] [Tooltip( "How much grows on it at the higher levels" )] public float ornate = .4f;
}

[System.Serializable]
public class Feet
{
    [Tooltip( "Off: it stands just the same , on feet nobody sees" )] public bool show = true;
    [Range( 0f , .6f )] [Tooltip( "Half of how far apart" )] public float apart = .15f;
    public float hipUp = -.12f;
    public float hipForward = -.24f;
    [Range( .1f , 3f )] public float length = .5f;
    [Range( .01f , .4f )] public float wide = .18f;
    [Tooltip( "Long legs , that trail behind in the air" )] public bool longLegs = false;
    [Range( 0f , 1f )] [Tooltip( "How low those trail. 0: straight back , in line with the body" )] public float trailLow = .06f;
    // these go straight out behind it in the air
    public bool Trail { get { return longLegs || length > .7f; } }
    [Range( 0f , .5f )] [Tooltip( "How deep it wades" )] public float dips = 0f;
    public Color color;
}

// How the wingbeat is danced.
[System.Serializable]
public class Beat
{
    [Range( .3f , 5f )] [Tooltip( "How fast it beats" )] public float perSecond = 1.35f;
    [Tooltip( "Beats come in phrases: how quick each one of a phrase is , 1 is even" )] public float[] phrase = new float[]{ 1f };
    [Tooltip( "How big each one is. Build to the last" )] public float[] strong = new float[]{ 1f };
    [Tooltip( "How long it hangs at the top of each" )] public float[] hangs = new float[]{ 1f };
    [Range( 0f , .3f )] [Tooltip( "The left wing this much after the right" )] public float otherWing = 0f;
    [Range( 0f , 1f )] [Tooltip( "0 glides whenever it can , 1 beats all the time" )] public float glides = .45f;
    [Range( 0f , 1.1f )] [Tooltip( "No two beats alike" )] public float uneven = .24f;
}

// Flight is worked out from forces , each wing by itself. These say how strong , and how the bird steers.
[System.Serializable]
public class Flight
{
    [Range( .2f , 1.8f )] [Tooltip( "How far it takes its way of flying" )] public float flyBig = 1f;
    [Range( .3f , 2.4f )] [Tooltip( "How soon it does it again" )] public float flyOften = 1f;
    [Range( 0f , 4f )] [Tooltip( "Seconds. 0: for as long as it needs" )] public float beatsFor = 0f;
    [Range( 0f , 4f )] [Tooltip( "Seconds , before it beats again" )] public float glidesFor = 0f;
    [Range( 0f , 1f )] [Tooltip( "How far its wings close while it glides" )] public float shutsBetween = 0f;
    [Range( 2.6f , 17f )] public float speed = 7.4f;
    [Range( .35f , 2f )] [Tooltip( "Low is heavy , high is light and quick" )] public float quick = 1f;
    [Range( .4f , 2.8f )] [Tooltip( "Push in each beat" )] public float push = 1.15f;
    [Range( 90f , 1300f )] [Tooltip( "How hard it can roll" )] public float rollPower = 470f;
    [Range( 1.6f , 13f )] [Tooltip( "How soon a roll stops" )] public float rollStops = 5.4f;
    [Range( .7f , 9f )] [Tooltip( "How soon the nose follows a turn" )] public float noseFollows = 3.2f;
    [Range( 0f , 3.6f )] [Tooltip( "How much the wind throws it" )] public float wind = 1.15f;
    [Range( .3f , 2.8f )] public float turnsTight = 1.1f;
    [Range( 0f , 1.4f )] public float rollsOutEarly = .4f;
    [Range( .35f , 2.6f )] [Tooltip( "How hard it corrects" )] public float corrects = 1.1f;
    [Range( .01f , .42f )] [Tooltip( "Seconds" )] public float noticesAfter = .13f;
    [Range( 0f , 15f )] [Tooltip( "Wobbles smaller than this don't bother it" )] public float letsGo = 2.6f;
    [Range( 0f , 14f )] public float wobbles = 2.8f;
    [Range( 0f , 2f )] [Tooltip( "Tucks the inner wing" )] public float tucksInTurns = .85f;
    [Range( 0f , 2.4f )] public float steersWithTail = .95f;
    [Range( 1.2f , 9f )] [Tooltip( "How high it likes to be" )] public float height = 3.6f;
    [Range( .1f , 2.2f )] [Tooltip( "How keen it is to climb" )] public float climbs = .8f;
    [Range( .6f , 6.5f )] public float fastestUp = 2.3f;
    [Range( .6f , 7f )] public float fastestDown = 2.2f;
    [Range( .7f , 6f )] public float holdsHeight = 2.6f;
    [Range( .15f , 1.2f )] [Tooltip( "How steeply it comes in to land" )] public float glideSlope = .4f;
    [Range( 0f , 4.5f )] [Tooltip( "Wanders off its line" )] public float drifts = .9f;
}

// Under the water , for those that go in. The top of it is at 0.
[System.Serializable]
public class InTheWater
{
    [Tooltip( "From how far under the top to how far , in the bird's own meters" )] public Vector2 deep = new Vector2( .9f , 4.4f );
    [Range( .1f , 1.2f )] [Tooltip( "As a part of how fast it flies" )] public float swimSpeed = .42f;
    [Range( .15f , 5f )] [Tooltip( "Of the tail or the wings , a second" )] public float strokes = 2.7f;
    [Range( 0f , 1f )] [Tooltip( "0: always at it. 1: a few strokes and then a long glide" )] public float glides = .7f;
    [Range( 0f , 1.6f )] [Tooltip( "How soon it wants out into the air again. 0: never" )] public float leaps = .6f;
    [Range( 0f , 1.5f )] [Tooltip( "How close it keeps to the others down there" )] public float shoals = .75f;
}

[System.Serializable]
public class Ground
{
    [Range( -14f , 64f )] [Tooltip( "0 lies low , 60 stands up" )] public float stands = 31f;
    [Range( .2f , 3f )] [Tooltip( "How high its middle is held" )] public float height = .74f;
    [Range( 4f , 26f )] [Tooltip( "Low is springy , high is firm" )] public float springy = 10.5f;
    [Range( 1.8f , 13f )] [Tooltip( "Low rocks from foot to foot" )] public float steady = 4.6f;
    [Range( 0f , 15f )] [Tooltip( "Shifts its weight" )] public float shifts = 3.4f;
    [Range( .2f , 2.8f )] public float walksFast = 1f;
    [Range( 1.2f , 8f )] [Tooltip( "How hard it pushes off" )] public float jumps = 3f;
    [Range( 0f , .42f )] [Tooltip( "Before it does" )] public float crouches = .2f;
    [Range( 0f , .1f )] [Tooltip( "How deep that has to be before it goes" )] public float ready = .03f;
    [Tooltip( "Needs a few steps before it lifts" )] public bool looksRun = false;
    [Range( 0f , 3.2f )] [Tooltip( "To eat" )] public float bows = 1.4f;
    [Range( .1f , 1.1f )] [Tooltip( "Seconds" )] public float peck = .32f;
    [Range( 0f , 3f )] [Tooltip( "When it looks" )] public float rearsUp = 1f;
    [Range( .2f , 6f )] [Tooltip( "How fast" )] public float breathes = 1.5f;
    [Range( -30f , 48f )] public float tailUp = 0f;
    [Range( 0f , 2.4f )] public float tailOpen = .7f;
    public bool walksIntoWater = false;
    [Tooltip( "May touch the ground with its wings" )] public bool wingsBrushIt = false;
}

// Seven drives , all of them on at once and always drifting. There is no state to be in.
[System.Serializable]
public class Mind
{
    [Range( 0f , 1f )] [Tooltip( "How strong each of these is by itself. All of them run at once , always" )] public float hungry = .2f;
    [Range( 0f , 1f )] public float scared = .2f;
    [Range( 0f , 1f )] public float curious = .2f;
    [Range( 0f , 1f )] public float tired = .2f;
    [Range( 0f , 1f )] public float lonely = .2f;
    [Range( 0f , 1f )] public float playful = .2f;
    [Range( 0f , 1f )] public float restless = .2f;
    [Range( 0f , 1.5f )] public float nerves = .9f;
    [Range( 0f , 2.8f )] [Tooltip( "How far they swing" )] public float moods = 1f;
    [Range( 0f , 3f )] public float jumpy = 1f;
    [Range( 0f , 3f )] [Tooltip( "Second thoughts" )] public float doubts = 1f;
    [Range( .2f , 4.5f )] public float takesItsTime = 1f;
    [Range( 0f , 3f )] [Tooltip( "Wants to see new things" )] public float nosy = 1f;
    [Range( 0f , 3f )] [Tooltip( "Wants company" )] public float sociable = 1f;
    [Range( 0f , 1.9f )] [Tooltip( "Catches moods from others" )] public float catches = .6f;
    [Range( 0f , 3f )] public float preens = 1f;
    [Range( 1.2f , 13f )] [Tooltip( "How near you can get" )] public float fleesWithin = 5f;
    [Range( 1.4f , 10f )] [Tooltip( "Space it keeps from others" )] public float keepsApart = 4f;
    [Range( 0 , 40 )] [Tooltip( "How many fly with it" )] public int together = 2;
    [Tooltip( "Seconds" )] public float hungryAfter = 150f;
    [Range( .03f , 1f )] [Tooltip( "How much one peck fills it" )] public float mealFills = .36f;
    [Tooltip( "Seconds" )] public float tiredAfter = 55f;
    [Tooltip( "Seconds" )] public float rests = 28f;
    [Tooltip( "Seconds" )] public float staysUp = 30f;
    [Tooltip( "Seconds" )] public float staysDown = 32f;
}

// Leans on whichever landing and walk it has.
[System.Serializable]
public class Touch
{
    [Range( .55f , 1.6f )] [Tooltip( "How fast it comes in" )] public float comesInFast = 1f;
    [Range( .45f , 2.2f )] [Tooltip( "How steeply it comes down" )] public float comesDownSteep = 1f;
    [Range( .45f , 2f )] [Tooltip( "How early it brakes" )] public float brakesEarly = 1f;
    [Range( .2f , 2.4f )] [Tooltip( "How heavily it lands" )] public float landsHeavy = 1f;
    [Range( .15f , 2.6f )] [Tooltip( "How long its wings stay open" )] public float wingsStayOpen = 1f;
    [Range( .5f , 1.8f )] [Tooltip( "How big its steps are" )] public float steps = 1f;
    [Range( .5f , 2f )] [Tooltip( "How quick its feet are" )] public float quickFeet = 1f;
    [Range( .34f , 3f )] [Tooltip( "How many steps before it stops" )] public float stepsInARow = 1f;
    [Range( 0f , 3f )] [Tooltip( "How long it stops" )] public float pauses = 1f;
}

// The third and fourth level. First the wing fills with feathers between the big ones , then rows of small ones lie over their roots , each row shorter than the one it lies on.
[System.Serializable]
public class MoreFeathers
{
    [Range( 0f , 2.2f )] [Tooltip( "How many feathers fill the wing between the big ones. 0: none" )] public float fills = 1f;
    [Range( .3f , 1.15f )] [Tooltip( "How long those are , as a part of the big ones beside them" )] public float fillsLong = .7f;
    [Range( .35f , 1.9f )] public float fillsWide = .92f;
    [Range( 1 , 6 )] [Tooltip( "How many lie side by side over the root of each big one" )] public int across = 3;
    [Range( 0 , 4 )] [Tooltip( "How many shorter rows lie on that one" )] public int rows = 2;
    [Range( .2f , .82f )] [Tooltip( "How far down the big one the first row comes" )] public float reach = .46f;
    [Range( .38f , .95f )] [Tooltip( "Each row is this much of the one it lies on" )] public float shorter = .66f;
    [Range( .08f , .34f )] [Tooltip( "Slim or broad , as a part of its length" )] public float wide = .17f;
    [Range( 0f , 46f )] [Tooltip( "In degrees" )] public float splay = 13f;
    [Range( 0f , 1f )] [Tooltip( "0 is the color of what it lies on" )] public float lighter = .5f;
    [Range( 0 , 6 )] [Tooltip( "Rows down the back" )] public int back = 4;
}

[System.Serializable]
public class Eye
{
    [Range( 0f , .6f )] [Tooltip( "0: it has none. As a part of the feather it is on" )] public float length = 0f;
    [Range( .2f , .9f )] [Tooltip( "How far along that feather" )] public float at = .6f;
    [Range( .08f , .5f )] public float wide = .2f;
    [Range( 0f , 1f )] [Tooltip( "Only on feathers whose size comes after this , from 0 , the smallest , to 1" )] public float onLongerThan = .3f;
    [Range( 0 , 9 )] public int lashes = 3;
    [Range( 0f , 120f )] public float lashesOpen = 36f;
    [Range( 0f , 1f )] public float lashesLong = .6f;
    [Tooltip( "Rim , ring , heart , glint" )] public Color[] colors = new Color[0];
}

[System.Serializable]
public class LastDrop
{
    [Range( 0f , .4f )] [Tooltip( "0: it has none" )] public float length = 0f;
    [Range( 1 , 5 )] public int links = 2;
    public Color color;
}

// Where a stone is and which way it lies , seen from the bird: x is out to the side , y up , z forward.
[System.Serializable]
public class FigurePlace
{
    [Tooltip( "Its root" )] public Vector3 at;
    [Tooltip( "Which way it points" )] public Vector3 points = new Vector3( 0f , 0f , 1f );
    [Tooltip( "Which way its top looks" )] public Vector3 top = new Vector3( 0f , 1f , 0f );
}

// One thing that moves a stone. Several can at once , each as much as it is going on.
[System.Serializable]
public class FigureMove
{
    public When when;
    [Tooltip( "Turns about this , by its length" )] public Vector3 turn;
    [Tooltip( "And its root goes this far" )] public Vector3 shift;
}

// One hard crystal of a figure.
[System.Serializable]
public class FigureStone
{
    public Cutting cut;
    public Color color;
    [Range( .02f , 6f )] public float length = 1f;
    [Range( .01f , 4f )] public float wide = .2f;
    [Range( .01f , 2f )] public float thick = .1f;
    [Range( 0f , 1f )] [Tooltip( "It does everything this many seconds after the body" )] public float late = 0f;
    [Range( -1 , 1 )] [Tooltip( "1 right , -1 left , 0 the middle" )] public int side = 0;
    [Tooltip( "It looks round" )] public bool head = false;
    [Range( 0f , .5f )] [Tooltip( "Comes and goes like a flame" )] public float glows = 0f;
    [Tooltip( "Where it is in the air , wings half way" )] public FigurePlace flying = new FigurePlace();
    [Tooltip( "And when the bird sits" )] public FigurePlace resting = new FigurePlace();
    [Tooltip( "Between those two it goes round by here" )] public Vector3 wayAt;
    public Vector3 wayPoints;
    public Vector3 wayTop;
    [Tooltip( "What else moves it , and how far" )] public FigureMove[] moves = new FigureMove[0];
    [Tooltip( "Which stone carries it. -1: the body does" )] public int hangsFrom = -1;
    [Tooltip( "Where on that one: aside , up , along" )] public Vector3 hangsAt;
    [Tooltip( "It hangs by its tip" )] public bool byItsTip = false;
}

// A bird made stone by stone: lantern , palm tree , pinecone , moth , manta. Every one of them flies with the same mind , weight and wind as the others.
// Only this list says what it looks like in the air , how it folds and what it sits like.
[System.Serializable]
public class Figure
{
    [Tooltip( "What it was made to sit on. Anywhere else it is turned to fit" )] public Perch restsLike;
    [Range( -180f , 180f )] [Tooltip( "How it leans when it sits: nose up" )] public float pitch = 0f;
    [Range( -180f , 180f )] public float roll = 0f;
    [Range( 0f , 3f )] [Tooltip( "How far from the middle of a trunk it holds on. 0: worked out" )] public float offTheTrunk = 0f;
    [Range( 0f , 3f )] [Tooltip( "How late the outer ones are. Low is stiff , high is soft" )] public float late = 1f;
    [Range( 0f , 9f )] [Tooltip( "Over 0: its stones follow the road the first one flew , this fast" )] public float follows = 0f;
    [Range( 2f , 20f )] public float shutsFast = 9f;
    [Range( .2f , 1.2f )] [Tooltip( "Low: past it and back" )] public float shutsSoftly = .5f;
    [Range( 0f , 1.2f )] [Tooltip( "How far it closes in the air when its wings do" )] public float closes = .55f;
    [Range( 0f , 2f )] [Tooltip( "How far a beat takes them" )] public float beats = .9f;
    [Range( 2f , 20f )] [Tooltip( "How fast it goes from the way it flies to the way it sits" )] public float turnsFast = 9f;
    [Range( .2f , 1.2f )] public float turnsSoftly = .55f;
    [Range( 0f , 1f )] [Tooltip( "How much of the way it sits it already has while it runs" )] public float walksShut = .12f;
    [Range( .3f , 3f )] [Tooltip( "How fast a stone follows" )] public float firm = 1f;
    [Range( .1f , 1.2f )] [Tooltip( "Low rings on" )] public float rings = .44f;
    [Range( 0f , 150f )] [Tooltip( "How far its head turns" )] public float looks = 78f;
    [Range( 0f , 1f )] [Tooltip( "Opens and shuts its wings when it sits , the way a butterfly does" )] public float opensAtRest = 0f;
    [Range( .05f , 3f )] [Tooltip( "Times a second" )] public float opensEvery = .4f;
    [Range( 0f , 3f )] public float flame = 1f;
    [Range( .4f , 2f )] public float longer = 1f;
    [Range( .4f , 2.5f )] public float wider = 1f;
    [Range( .4f , 2.5f )] public float thicker = 1f;
    [Range( .5f , 1.8f )] [Tooltip( "How far out they start" )] public float further = 1f;
    [Range( .4f , 2f )] public float headSize = 1f;
    public FigureStone[] stones = new FigureStone[0];
}

[System.Serializable]
public class Likes
{
    [Tooltip( "Lowest and highest over the ground , in meters" )] public Vector2 aboveGround = new Vector2( 4f , 20f );
    [Tooltip( "How far up the island: 0 is the shore , 1 the highest peak" )] public Vector2 islandHeight = new Vector2( 0f , 1f );
    [Range( -1f , 1f )] [Tooltip( "-1 valleys , 1 ridges" )] public float valleysToRidges = 0f;
    [Range( -1f , 1f )] public float forests = 0f;
    [Range( -1f , 1f )] [Tooltip( "Rivers and lakes" )] public float rivers = 0f;
    [Range( -1f , 1f )] public float openSea = 0f;
    [Range( -1f , 1f )] public float cliffs = 0f;
    [Range( -1f , 1f )] public float flowers = 0f;
    [Range( -1f , 1f )] public float openFields = 0f;
    [Range( -1f , 1f )] public float ruins = 0f;
    [Range( -1f , 1f )] [Tooltip( "-1 calm air , 1 strong wind" )] public float shelterToWind = 0f;
    [Range( -1f , 1f )] public float nearYou = 0f;
    [Range( -1f , 1f )] [Tooltip( "-1 hides from it , 1 comes out for it" )] public float rain = 0f;
    [Range( 0f , 1f )] [Tooltip( "0 settles anywhere , 1 only in the perfect spot" )] public float picky = .5f;
}

// One thing it looks for.
[System.Serializable]
public class Want
{
    public Thing what;
    [Range( 0f , 1f )] public float howMuch = .6f;
    [Tooltip( "From how far it knows about one , in meters" )] public float seesFrom = 60f;
    public WhenFound whenFound;
    [Tooltip( "Shortest and longest , in seconds" )] public Vector2 staysFor = new Vector2( 12f , 35f );
    [Tooltip( "How long it is content after that , in seconds" )] public float againAfter = 120f;
}

[System.Serializable]
public class Around
{
    public Roams roams;
    [Tooltip( "How wide its home is , in meters" )] public float homeSize = 40f;
    [Range( 0f , 1f )] [Tooltip( "0 never comes back , 1 always sleeps at home" )] public float faithful = .4f;
    [Range( 0f , 1f )] [Tooltip( "0 shares , 1 keeps the others off" )] public float territorial = .1f;
    [Range( 1 , 12 )] [Tooltip( "Between how many places it goes" )] public int placesItKnows = 4;
    [Tooltip( "Shortest and longest , in minutes" )] public Vector2 staysInAPlace = new Vector2( 2f , 6f );
    public LeavesWhen leavesWhen;
    [Range( 0f , 1f )] [Tooltip( "0 every one for itself , 1 the whole flock at once" )] public float travelsTogether = .8f;
    [Tooltip( "Lowest and highest on the way , in meters" )] public Vector2 travelHeight = new Vector2( 10f , 40f );
    [Range( .5f , 2f )] [Tooltip( "Times its own speed" )] public float travelSpeed = 1f;
    [Range( 0f , 1f )] public float stopsOnTheWay = .25f;
    [Range( 0f , 1f )] [Tooltip( "0 loosely , 1 exactly" )] public float holdsToPath = .7f;
    public PathEnds pathEnds;
}

// One crystal bird. Everything that makes one kind different from another is in here , and every kind is made of the same things ,
// so any two can be crossed: give the heron another one's landing , mind or wings.
// Angles in degrees , lengths in the same units as the Gemstone birds page ( a wing is about 2 long ). x is out to the side , y up , z forward.
// The 96 from that page are in Resources/DesignConfigs/GemBirds.
[CreateAssetMenu( menuName = "Bird Island/Crystal bird" , fileName = "New crystal bird" )]
public partial class CrystalBirdSO : ScriptableObject
{
    [Header( "What it does. Any of these works on any body" )]
    [Tooltip( "What it does on its way through the air" )] public Fly flies;
    public Landing landing;
    public Walk walk;
    public TakeOff takeOff;
    public Eat eats;
    public Fright fright;
    [Tooltip( "What it does to be looked at" )] public Show shows;
    [Tooltip( "The shape they keep when several fly together" )] public Flock flocks;
    [Range( .6f , 2.5f )] [Tooltip( "How much room they leave each other then" )] public float flockRoom = 1f;
    [Tooltip( "Where it comes down. Branches , trunks and roofs are crystal and grow when it needs one" )] public Perch sits;
    [Tooltip( "Hanging under a branch: a bird hangs by its feet , a palm tree grows down from its root , a lantern hangs by its top , a moth lies flat against it" )]
    public Hold holdsOn;
    [Tooltip( "What it does under the water. For one that sits on the water: it goes in , lives down there , and comes out again to fly" )]
    public Swim swims;
    [Tooltip( "When it walks plainly" )] public Gait gait;
    [Tooltip( "How it does those , 1 is as it was made" )] public Touch touch = new Touch();

    [Header( "What it is made of. One crystal each , never bending" )]
    [Tooltip( "Made stone by stone: each one has a place in the air and one at rest. When there are stones in here , the neck , wings , tail and trail below are left out" )]
    public Figure figure = new Figure();
    public Body body = new Body();
    [Tooltip( "The last one is its head" )] public NeckStone[] neck = new NeckStone[0];
    [Tooltip( "The right one: the left is its mirror" )] public Wing[] wings = new Wing[0];
    public TailFeather[] tail = new TailFeather[0];
    [Tooltip( "A tail that follows the road it flew" )] public Trail trail = new Trail();
    public Feet feet = new Feet();
    [Tooltip( "What grows on it at the higher levels: second , third , fourth" )] public Color[] ornaments = new Color[0];
    [Tooltip( "Which way those grow" )] public int seed = 1;
    [Tooltip( "The third and fourth level: more feathers between the big ones , and rows of small ones over where those start" )]
    public MoreFeathers feathers = new MoreFeathers();
    [Tooltip( "One like a peacock's , on the biggest feathers , from the third level on" )] public Eye eye = new Eye();
    [Tooltip( "What hangs from the tips at the fourth level" )] public LastDrop lastDrop = new LastDrop();
    [Tooltip( "What its crystals are cut like. Low poly: the plain ones. Natural crystal: shards like the crystal cutter's , long uneven sides and steep points , some wide , some short , some pointed at both ends. Gemstone: cut the same all round , with a table. Far away they are all low poly" )]
    public CrystalShape shape;
    public Drawn drawn;
    public Color lines;
    [Tooltip( "Half of how wide it is , wings open" )] public float halfWide = 2f;
    [Tooltip( "Half of how long" )] public float halfLong = 2f;

    [Header( "How it moves" )]
    public Beat beat = new Beat();
    public Flight flight = new Flight();
    [Tooltip( "How it swims , when it does" )] public InTheWater water = new InTheWater();
    public Ground ground = new Ground();
    public Mind mind = new Mind();

    [Header( "How it lives. One of the scene's own things can say otherwise: Crystal Bird Place" )]
    [Tooltip( "Where it likes to be. From -1 to 1: -1 avoids it , 0 doesn't care , 1 loves it" )] public Likes likes = new Likes();
    [Tooltip( "What it is looking for" )] public Want[] lookingFor = new Want[0];
    [Tooltip( "How it gets around" )] public Around around = new Around();

    // every bird of this kind looks at this , and makes itself again when you change something , also while the game runs
    [System.NonSerialized] public int changed;
    void OnValidate() { changed++; }
}
}
