using System.Collections.Generic;

namespace LivingBirds
{
// The starter birds. "Bird Island > Birds > Make the starter birds" turns each one into an asset you can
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

        return all;
    }
}
}
