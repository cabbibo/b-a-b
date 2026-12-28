using System.Collections.Generic;

namespace LivingBirds
{
// All the birds. "Bird Island > Birds > Make the starter birds" turns each one into an asset you can
// change; the phone version reads the same list.
public static class BirdKinds
{
    static BirdKind Kind( string name , FlightStyle flight , float wingspan , float speed , float weight )
    {
        BirdKind k = new BirdKind();
        k.name     = name;
        k.flight   = flight;
        k.wingspan = wingspan;
        k.speed    = speed;
        k.weight   = weight;
        return k;
    }

    static void Wants( BirdKind k , float hungry , float tired , float lonely , float bored )
    {
        k.hungryAfter = hungry;
        k.tiredAfter  = tired;
        k.lonelyAfter = lonely;
        k.boredAfter  = bored;
    }

    static void Ways( BirdKind k , Food eats , RestOn rests , Company company , Awake awake )
    {
        k.eats    = eats;
        k.restsOn = rests;
        k.company = company;
        k.awake   = awake;
    }

    static void You( BirdKind k , float nerve , float nosy , float breath , float pace , float dodge , float catchRadius )
    {
        k.nerve       = nerve;
        k.nosy        = nosy;
        k.breath      = breath;
        k.pace        = pace;
        k.dodge       = dodge;
        k.catchRadius = catchRadius;
    }

    public static List<BirdKind> Starters()
    {
        List<BirdKind> all = new List<BirdKind>();

        // Come in fast and your wind throws it out of reach. Drift.
        BirdKind k = Kind( "Butterfly" , FlightStyle.Flutter , .9f , 4f , 0f );
        Wants( k , 14f , 22f , 200f , 40f );
        Ways( k , Food.SipFlowers , RestOn.Flower , Company.Alone , Awake.Day );
        You( k , 3.5f , .1f , 30f , .3f , .2f , 1.8f );
        all.Add( k );

        // Far too quick to chase. But it has to drink every few seconds, so wait by its flower.
        k = Kind( "Hummingbird" , FlightStyle.Hover , .8f , 13f , .06f );
        Wants( k , 9f , 45f , 200f , 60f );
        Ways( k , Food.SipFlowers , RestOn.Branch , Company.Alone , Awake.Day );
        You( k , 7f , .35f , 4f , 1.2f , 1f , 1.6f );
        all.Add( k );

        // Comes to you to be chased, stays just ahead, and tires if you hold on.
        k = Kind( "Swallow" , FlightStyle.FlapAndGlide , 1.5f , 15f , .16f );
        Wants( k , 26f , 80f , 60f , 18f );
        Ways( k , Food.CatchInsects , RestOn.Branch , Company.Loose , Awake.Day );
        You( k , 8f , .85f , 9f , 1.05f , .6f , 2f );
        all.Add( k );

        // The flock opens round you and shuts behind. Go for the straggler.
        k = Kind( "Starling" , FlightStyle.FlapAndGlide , 1.3f , 13f , .2f );
        Wants( k , 55f , 70f , 14f , 90f );
        Ways( k , Food.PeckGround , RestOn.Branch , Company.Murmuration , Awake.Day );
        You( k , 11f , 0f , 7f , .92f , .25f , 2f );
        all.Add( k );

        // Hops the moment it lands for as long as you're there. Herd them downhill.
        k = Kind( "Penguin" , FlightStyle.Hop , 1.5f , 4f , .45f );
        Wants( k , 60f , 90f , 20f , 90f );
        Ways( k , Food.PeckGround , RestOn.Ground , Company.Crowd , Awake.Always );
        You( k , 26f , 0f , 20f , 1f , 0f , 2.4f );
        all.Add( k );

        // Can't be chased: it wants to be asked. Fly nicely and it comes, then you turn on it.
        k = Kind( "Raven" , FlightStyle.FlapAndGlide , 3f , 13f , .5f );
        Wants( k , 80f , 110f , 70f , 16f );
        Ways( k , Food.PeckGround | Food.ScavengeCarrion , RestOn.Branch | RestOn.Cliff , Company.Loose , Awake.Day );
        You( k , 19f , 1f , 11f , 1.02f , .85f , 2.4f );
        all.Add( k );

        // Sits tight until you're almost on it, then drops away without a sound. Wakes at dusk.
        k = Kind( "Owl" , FlightStyle.Row , 3.1f , 9f , .42f );
        Wants( k , 40f , 60f , 300f , 200f );
        Ways( k , Food.PounceOnMeadow , RestOn.Branch , Company.Alone , Awake.Dusk );
        You( k , 15f , .05f , 8f , .9f , .3f , 2.4f );
        all.Add( k );

        // Sees you from miles off and leaves early, but it's slow to get going. Come in low behind the hill.
        k = Kind( "Heron" , FlightStyle.Row , 4.4f , 9f , .8f );
        Wants( k , 60f , 90f , 400f , 400f );
        Ways( k , Food.WadeShallows , RestOn.Branch , Company.Alone , Awake.Day );
        k.still = .5f;
        You( k , 46f , 0f , 10f , .75f , 0f , 2.8f );
        all.Add( k );

        // Doesn't care about you at all. The only way up to it is its own warm air.
        k = Kind( "Vulture" , FlightStyle.Soar , 5.6f , 12f , 1f );
        Wants( k , 150f , 400f , 200f , 300f );
        Ways( k , Food.ScavengeCarrion , RestOn.Cliff | RestOn.Branch , Company.Loose , Awake.Day );
        You( k , 17f , 0f , 9f , .8f , .1f , 3f );
        all.Add( k );

        // Fly beside them and there's a gap in the V for you.
        k = Kind( "Goose" , FlightStyle.Row , 3.6f , 14f , .65f );
        Wants( k , 100f , 90f , 20f , 200f );
        Ways( k , Food.PeckGround | Food.WadeShallows , RestOn.Water , Company.Line , Awake.Day );
        You( k , 26f , 0f , 9f , .9f , 0f , 2.6f );
        all.Add( k );

        // ── Butterflies with less patience ───────────────────────────────────────────────────────

        // Never where you last saw it. It stops dead on a flower for a heartbeat: that's your moment.
        k = Kind( "Skipper" , FlightStyle.Flutter , .55f , 7f , .02f );
        Wants( k , 7f , 14f , 200f , 30f );
        Ways( k , Food.SipFlowers , RestOn.Flower , Company.Alone , Awake.Day );
        You( k , 5f , .2f , 12f , .55f , .9f , 1.6f );
        k.jerk = 1f;
        all.Add( k );

        // A flash of blue, gone, a flash of blue, further off. Big lurching zigzags along the trees.
        k = Kind( "Morpho" , FlightStyle.Flutter , 1.5f , 6.5f , .05f );
        Wants( k , 25f , 30f , 60f , 40f );
        Ways( k , Food.SipFlowers , RestOn.Branch | RestOn.Flower , Company.Loose , Awake.Day );
        You( k , 6f , .25f , 20f , .5f , .6f , 2f );
        k.jerk = .5f; k.bounce = .35f; k.cruise = 4.5f;
        all.Add( k );

        // Always spiralling up after one another.
        k = Kind( "Glasswing" , FlightStyle.Flutter , .7f , 6f , .02f );
        Wants( k , 18f , 26f , 14f , 7f );
        Ways( k , Food.SipFlowers , RestOn.Flower , Company.Loose , Awake.Day );
        You( k , 4f , .1f , 16f , .45f , .5f , 1.6f );
        k.jerk = .65f; k.cruise = 3f;
        all.Add( k );

        // Has no mouth and one week to live, so it isn't looking for food. Comes out at dusk, and comes to you.
        k = Kind( "Luna moth" , FlightStyle.Flutter , 1.4f , 5f , .02f );
        Wants( k , 99f , 40f , 12f , 10f );
        Ways( k , 0 , RestOn.Branch , Company.Loose , Awake.Dusk );
        You( k , 3f , .9f , 14f , .4f , .3f , 2f );
        k.jerk = .4f; k.cruise = 5f;
        all.Add( k );

        // ── Fishers ──────────────────────────────────────────────────────────────────────────────

        // Low and straight over the water like a thrown dart, hangs, drops, back to its branch.
        k = Kind( "Kingfisher" , FlightStyle.FlapAndGlide , .95f , 15f , .16f );
        Wants( k , 16f , 24f , 300f , 80f );
        Ways( k , Food.DiveForFish , RestOn.Branch , Company.Alone , Awake.Day );
        You( k , 15f , 0f , 6f , 1.15f , .4f , 1.8f );
        k.cruise = 3f; k.hovers = true;
        all.Add( k );

        // Hangs over the sea looking straight down. All of them fishing the same patch, shouting.
        k = Kind( "Tern" , FlightStyle.Row , 1.9f , 12f , .24f );
        Wants( k , 14f , 90f , 30f , 40f );
        Ways( k , Food.DiveForFish , RestOn.Ground | RestOn.Water , Company.Loose , Awake.Day );
        You( k , 12f , .5f , 9f , 1f , .5f , 2f );
        k.cruise = 8f; k.hovers = true; k.glide = .15f;
        all.Add( k );

        // A line of them, wingtips almost in the waves, everybody copying the one in front.
        k = Kind( "Pelican" , FlightStyle.Row , 5.6f , 12f , .85f );
        Wants( k , 50f , 90f , 20f , 300f );
        Ways( k , Food.DiveForFish , RestOn.Water , Company.Line , Awake.Day );
        You( k , 16f , .1f , 12f , .8f , 0f , 3f );
        k.cruise = 2.4f; k.glide = .5f;
        all.Add( k );

        // Swoops up off one wave and down along the next for minutes without a beat. Can't land without you laughing.
        k = Kind( "Albatross" , FlightStyle.Row , 6.4f , 17f , .92f );
        Wants( k , 120f , 300f , 400f , 300f );
        Ways( k , Food.DabbleWater , RestOn.Water , Company.Alone , Awake.Day );
        You( k , 9f , .5f , 16f , .95f , 0f , 3.2f );
        k.cruise = 7f; k.glide = 1f;
        all.Add( k );

        // ── Hunters ──────────────────────────────────────────────────────────────────────────────

        // Climbs over a flock, folds up and falls through it. Follow one and it shows you where the birds are.
        k = Kind( "Peregrine" , FlightStyle.FlapAndGlide , 2.5f , 19f , .45f );
        Wants( k , 22f , 120f , 400f , 90f );
        Ways( k , Food.HuntBirds , RestOn.Cliff | RestOn.Branch , Company.Alone , Awake.Day );
        You( k , 22f , .15f , 12f , 1.25f , .5f , 2.4f );
        k.cruise = 34f; k.glide = .4f;
        all.Add( k );

        // Pinned to one spot in the sky while the grass blows about under it.
        k = Kind( "Kestrel" , FlightStyle.FlapAndGlide , 1.9f , 11f , .28f );
        Wants( k , 18f , 70f , 400f , 100f );
        Ways( k , Food.PounceOnMeadow , RestOn.Branch | RestOn.Cliff , Company.Alone , Awake.Day );
        You( k , 18f , .05f , 8f , 1f , .4f , 2f );
        k.cruise = 11f; k.hovers = true; k.glide = .2f;
        all.Add( k );

        // The bearded one. Works the cliffs alone and only comes down for what the others leave.
        k = Kind( "Bearded vulture" , FlightStyle.Soar , 6f , 14f , 1f );
        Wants( k , 200f , 400f , 500f , 60f );
        Ways( k , Food.ScavengeCarrion , RestOn.Cliff , Company.Alone , Awake.Day );
        You( k , 12f , .7f , 12f , .85f , .1f , 3.2f );
        k.still = .4f;
        all.Add( k );

        // ── On foot ──────────────────────────────────────────────────────────────────────────────

        // Runs. Runs. Then you're too close and the whole covey goes off in your face.
        k = Kind( "Quail" , FlightStyle.FlapAndGlide , 1.1f , 13f , .3f );
        Wants( k , 30f , 24f , 14f , 200f );
        Ways( k , Food.PeckGround , RestOn.Ground , Company.Crowd , Awake.Day );
        You( k , 20f , 0f , 3.5f , 1f , .1f , 1.8f );
        k.cruise = 2.5f; k.walks = 1f; k.burst = 1f;
        all.Add( k );

        // Wants to be looked at. Up goes the fan; walk round it slowly and it turns to keep facing you.
        k = Kind( "Peacock" , FlightStyle.FlapAndGlide , 2.9f , 8f , .7f );
        Wants( k , 60f , 90f , 300f , 200f );
        Ways( k , Food.PeckGround , RestOn.Branch | RestOn.Ground , Company.Loose , Awake.Day );
        You( k , 15f , 0f , 5f , .7f , 0f , 2.6f );
        k.cruise = 5f; k.walks = .95f; k.fan = 1f; k.burst = .4f;
        all.Add( k );

        // They dance. One starts, and it goes round.
        k = Kind( "Crane" , FlightStyle.Row , 4.4f , 11f , .75f );
        Wants( k , 60f , 90f , 30f , 200f );
        Ways( k , Food.PeckGround | Food.WadeShallows , RestOn.Ground , Company.Line , Awake.Day );
        You( k , 32f , 0f , 11f , .85f , 0f , 2.8f );
        k.cruise = 30f; k.walks = .7f; k.dance = 1f;
        all.Add( k );

        // A pink reef with its heads upside down, all shuffling one way.
        k = Kind( "Flamingo" , FlightStyle.Row , 3.3f , 12f , .55f );
        Wants( k , 40f , 60f , 14f , 300f );
        Ways( k , Food.WadeShallows , RestOn.Shallows , Company.Line , Awake.Day );
        You( k , 24f , 0f , 9f , .85f , 0f , 2.6f );
        k.cruise = 12f; k.walks = .6f;
        all.Add( k );

        // ── In the trees ─────────────────────────────────────────────────────────────────────────

        // Always two, always touching wingtips. Catch one and the other comes looking.
        k = Kind( "Macaw" , FlightStyle.Row , 2.6f , 13f , .4f );
        Wants( k , 45f , 60f , 10f , 40f );
        Ways( k , Food.PickTrees , RestOn.Branch , Company.Pair , Awake.Day );
        You( k , 13f , .5f , 10f , 1f , .5f , 2.2f );
        k.cruise = 19f;
        all.Add( k );

        // Bored out of its mind and has noticed you.
        k = Kind( "Cockatoo" , FlightStyle.FlapAndGlide , 2f , 12f , .34f );
        Wants( k , 40f , 60f , 20f , 8f );
        Ways( k , Food.PeckGround | Food.PickTrees , RestOn.Branch , Company.Loose , Awake.Day );
        You( k , 7f , 1f , 10f , 1f , .7f , 2.1f );
        k.jerk = .22f; k.walks = .2f;
        all.Add( k );

        // Sits like a jewel for an age, then one looping swoop to the next tree, streamers last.
        k = Kind( "Quetzal" , FlightStyle.FlapAndGlide , 1.6f , 9f , .24f );
        Wants( k , 60f , 26f , 300f , 200f );
        Ways( k , Food.PickTrees , RestOn.Branch , Company.Alone , Awake.Day );
        You( k , 12f , 0f , 7f , .8f , .2f , 2f );
        k.cruise = 9f; k.still = 1f; k.bounce = .3f;
        all.Add( k );

        // Bounds through the wood, hits a trunk, hammers.
        k = Kind( "Woodpecker" , FlightStyle.FlapAndGlide , 1.25f , 11f , .24f );
        Wants( k , 13f , 60f , 300f , 200f );
        Ways( k , Food.ClimbTrunks , RestOn.Trunk , Company.Alone , Awake.Day );
        You( k , 11f , 0f , 7f , .95f , .3f , 1.9f );
        k.cruise = 5f; k.bounce = 1f;
        all.Add( k );

        // A handful of thrown confetti.
        k = Kind( "Finch" , FlightStyle.FlapAndGlide , .85f , 10f , .1f );
        Wants( k , 22f , 26f , 8f , 60f );
        Ways( k , Food.PeckGround | Food.PickTrees , RestOn.Branch , Company.Murmuration , Awake.Day );
        You( k , 9f , 0f , 6f , .9f , .5f , 1.7f );
        k.cruise = 7f; k.bounce = .9f; k.burst = .4f;
        all.Add( k );

        // ── In a hurry ───────────────────────────────────────────────────────────────────────────

        // Claps up all at once and takes the same corner together.
        k = Kind( "Dove" , FlightStyle.FlapAndGlide , 1.6f , 15f , .26f );
        Wants( k , 30f , 45f , 12f , 200f );
        Ways( k , Food.PeckGround , RestOn.Branch , Company.Murmuration , Awake.Day );
        You( k , 12f , 0f , 7f , 1f , .3f , 2f );
        k.cruise = 13f; k.walks = .35f; k.burst = .9f; k.glide = .15f;
        all.Add( k );

        // Never lands. Never. The screaming gang goes round the island at roof height until dark.
        k = Kind( "Swift" , FlightStyle.FlapAndGlide , 1.3f , 21f , .14f );
        Wants( k , 40f , 999f , 10f , 50f );
        Ways( k , Food.CatchInsects , 0 , Company.Murmuration , Awake.Day );
        You( k , 6f , .4f , 12f , 1.15f , .7f , 1.9f );
        k.cruise = 13f; k.glide = .3f;
        all.Add( k );

        // Bottoms up. Then straight up off the water, no run.
        k = Kind( "Duck" , FlightStyle.Row , 2.1f , 16f , .42f );
        Wants( k , 24f , 40f , 14f , 200f );
        Ways( k , Food.DabbleWater , RestOn.Water , Company.Line , Awake.Day );
        You( k , 19f , 0f , 8f , 1f , .1f , 2.2f );
        k.cruise = 14f; k.burst = .8f;
        all.Add( k );

        // Looks like a leaf until you step on it. At dusk it's a moth with streamers.
        k = Kind( "Nightjar" , FlightStyle.FlapAndGlide , 1.7f , 9f , .18f );
        Wants( k , 20f , 60f , 300f , 60f );
        Ways( k , Food.CatchInsects , RestOn.Ground , Company.Alone , Awake.Dusk );
        You( k , 3.5f , .4f , 7f , .8f , .6f , 2f );
        k.cruise = 5f; k.still = 1f; k.burst = .7f; k.jerk = .28f; k.glide = .2f;
        all.Add( k );

        return all;
    }
}
}
