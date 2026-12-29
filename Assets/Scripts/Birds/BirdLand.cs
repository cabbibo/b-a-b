using System;
using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// What the land offers, and who is living in it. No scene objects in here: the Birdscape component
// fills this in from the Unity terrain, and the same file is what runs in the phone version.

public enum Offer { Flower , Branch , Ground , Shallows , RisingAir , Carrion , Insects , Cliff , Water , Trunk }

// One place that offers one thing.
public class BirdPlace
{
    public Offer   offer;
    public Vector3 pos;
    public Vector3 face;          // which way to sit, if it matters: a trunk does
    public float   radius = 0f;   // 0 = one exact spot, like a branch
    public int     room   = 1;    // how many birds fit
    public float   food   = 1f;   // drops as birds eat
    public float   refill = 14f;  // seconds to grow back
    public float   high   = 60f;  // rising air: how far up it carries
    public bool    eats   = true; // false = somewhere to stand , but the food has been painted elsewhere
    public bool    painted;       // food you painted: whoever gets hungry enough knows where it is , from a long way off
    public List<BirdMind> here = new List<BirdMind>();
    public int     id;

    // There's room, or whoever has it wants it less than you do. This is where squabbles come from.
    public bool CanTake( BirdMind who )
    {
        if ( here.Count < room || here.Contains( who ) ) return true;
        return room == 1 && here[0].kind.weight <= who.kind.weight + .2f && here[0].Need() < who.Need() - .35f;
    }

    public bool Take( BirdMind who )
    {
        if ( here.Contains( who ) ) return true;
        if ( !CanTake( who ) ) return false;
        if ( here.Count >= room ) here[0].Shoo();
        here.Add( who );
        return true;
    }
}

public class BirdLand
{
    // set these from outside, every frame
    public float   time;
    public float   dusk;                  // 0 = full day, 1 = night
    public float   water = -9999f;        // height of the sea or lake
    public bool    youAreHere;
    public Vector3 you;
    public bool    watched;               // no wren about , but somebody is looking: the phone version
    public Vector3 eye;
    public Vector3 yourVelocity;
    public Func<float , float , float> groundAt;

    public List<BirdMind>  birds  = new List<BirdMind>();
    public List<BirdFlock> flocks = new List<BirdFlock>();
    public List<BirdPlace> places = new List<BirdPlace>();
    public List<BirdMind>  passers = new List<BirdMind>();   // bats , cliff swallows: they live by their own rules , but a falcon doesn't mind

    // Birds that have done what they were here for , like a penguin that slid all the way to the sea.
    // Whoever is showing the birds takes them away ( in Unity that's BirdRespawn ) and empties this.
    public List<BirdMind> finished = new List<BirdMind>();
    public void Finish( BirdMind b ) { if ( !finished.Contains( b ) ) finished.Add( b ); }

    const float CELL = 40f;
    readonly Dictionary<int , List<BirdPlace>> cells = new Dictionary<int , List<BirdPlace>>();

    static int PlaceKey( Offer o , int x , int z ) => ( x + 512 ) * 1024 * 16 + ( z + 512 ) * 16 + (int)o;

    public void Add( BirdPlace p )
    {
        p.id = places.Count;
        places.Add( p );
        if ( p.painted ) paintedFood++;
        int k = PlaceKey( p.offer , Mathf.FloorToInt( p.pos.x / CELL ) , Mathf.FloorToInt( p.pos.z / CELL ) );
        if ( !cells.ContainsKey( k ) ) cells[k] = new List<BirdPlace>();
        cells[k].Add( p );
    }

    // Painted food comes and goes with you. Whoever was there , or on the way , thinks again.
    public void Remove( BirdPlace p )
    {
        if ( p.id >= places.Count || places[p.id] != p ) return;
        for ( int i = p.here.Count - 1; i >= 0; i-- ) p.here[i].Leave();
        foreach ( BirdFlock f in flocks ) if ( f.place == p ) f.place = null;
        BirdPlace last = places[places.Count - 1];
        places[p.id] = last;
        last.id      = p.id;
        if ( p.painted ) paintedFood--;
        places.RemoveAt( places.Count - 1 );
        cells[PlaceKey( p.offer , Mathf.FloorToInt( p.pos.x / CELL ) , Mathf.FloorToInt( p.pos.z / CELL ) )].Remove( p );
    }

    int paintedFood;

    // Hungry , and nothing round here: the nearest of what you painted , up to this far away.
    public const float FAR = 420f;
    public BirdPlace FindFar( Offer offer , Vector3 from , BirdMind who )
    {
        if ( paintedFood == 0 ) return null;
        BirdPlace best = null;
        float     near = FAR * FAR;
        foreach ( BirdPlace p in places ) {
            if ( !p.painted || p.offer != offer || p.food < .5f || p.here.Count >= p.room ) continue;
            float dx = p.pos.x - from.x , dz = p.pos.z - from.z , d = ( dx * dx + dz * dz ) * ( .7f + .6f * who.dice.Next() );
            if ( d < near ) { near = d; best = p; }
        }
        return best;
    }

    // The way down to the sea , shared by everybody who lives round here
    public List<BirdSlope> slopes = new List<BirdSlope>();
    public BirdSlope Slope( Vector3 at )
    {
        foreach ( BirdSlope s in slopes ) if ( ( s.top - at ).magnitude < 60f ) return s;
        BirdSlope made = new BirdSlope( this , at , 160f , 4f , 80f );
        foreach ( BirdSlope s in slopes ) if ( ( s.top - made.top ).magnitude < 30f ) return s;
        slopes.Add( made );
        return made;
    }

    public float Ground( float x , float z ) => groundAt( x , z );

    // The sea with its waves , where it is right now. Nobody told it about waves: flat.
    public System.Func<float , float , float> seaAt;
    public float Sea( float x , float z ) => seaAt != null ? seaAt( x , z ) : water;
    public float Top( float x , float z ) => Mathf.Max( groundAt( x , z ) , Sea( x , z ) );

    // ground or water, whichever is on top. The water flat: this is for choosing places , not for touching them
    public float Surface( float x , float z ) => Mathf.Max( groundAt( x , z ) , water );

    // The best place that offers this: near, with food left and room to sit. Emptier and nearer wins,
    // with a little luck in it so the whole island doesn't pick the same flower.
    public BirdPlace Find( Offer offer , Vector3 from , float reach , BirdMind who , bool toEat = false )
    {
        int   r    = Mathf.CeilToInt( reach / CELL );
        int   cx   = Mathf.FloorToInt( from.x / CELL );
        int   cz   = Mathf.FloorToInt( from.z / CELL );
        BirdPlace best = null , again = null;
        float bestScore = 0f;

        for ( int x = cx - r; x <= cx + r; x++ ) {
            for ( int z = cz - r; z <= cz + r; z++ ) {
                int k = PlaceKey( offer , x , z );
                if ( !cells.ContainsKey( k ) ) continue;
                foreach ( BirdPlace p in cells[k] ) {
                    if ( toEat && !p.eats ) continue;
                    if ( p == who.lastPlace ) { again = p; continue; }
                    if ( p.food < .25f || !p.CanTake( who ) ) continue;
                    float dx = p.pos.x - from.x;
                    float dz = p.pos.z - from.z;
                    float d  = Mathf.Sqrt( dx * dx + dz * dz );
                    if ( d > reach ) continue;
                    float score = p.food * ( .55f + .45f * who.dice.Next() ) / ( 1f + d / ( reach * .3f ) );
                    // birds read each other: a vulture that's already circling has found something
                    if ( p.room > 1 && p.here.Count > 0 && who.kind.company != Company.Alone ) score *= 1.6f;
                    // and nobody picks the branch next to you
                    if ( youAreHere && who.kind.nosy < .3f ) {
                        float yx = p.pos.x - you.x;
                        float yz = p.pos.z - you.z;
                        if ( yx * yx + yz * yz < who.kind.nerve * who.kind.nerve ) score *= .15f;
                    }
                    if ( score > bestScore ) { bestScore = score; best = p; }
                }
            }
        }

        // the only food for miles: back to where it just ate , once some has grown back
        if ( best == null && toEat && again != null && again.food > .6f && again.CanTake( who ) && ( again.pos - from ).magnitude < reach ) return again;
        return best;
    }

    // ── Who is near whom ( rebuilt once a frame, no garbage ) ────────────────────────────────────
    const int   BINS = 1021;
    const float NEAR = 9f;
    readonly int[] head = new int[BINS];
    int[] next = new int[256];

    static int Bin( int x , int y , int z ) => ( ( x * 73 + y * 179 + z * 283 ) % BINS + BINS ) % BINS;

    void SortNeighbours()
    {
        if ( next.Length < birds.Count ) next = new int[birds.Count * 2];
        for ( int i = 0; i < BINS; i++ ) head[i] = -1;
        for ( int i = 0; i < birds.Count; i++ ) {
            Vector3 p = birds[i].pos;
            int b = Bin( Mathf.FloorToInt( p.x / NEAR ) , Mathf.FloorToInt( p.y / NEAR ) , Mathf.FloorToInt( p.z / NEAR ) );
            next[i] = head[b];
            head[b] = i;
        }
    }

    // Fills who.friends with up to seven of its own kind, nearest first. Starlings mind about seven.
    public void FindFriends( BirdMind who )
    {
        who.friends.Clear();
        int cx = Mathf.FloorToInt( who.pos.x / NEAR );
        int cy = Mathf.FloorToInt( who.pos.y / NEAR );
        int cz = Mathf.FloorToInt( who.pos.z / NEAR );
        for ( int x = cx - 1; x <= cx + 1; x++ ) {
            for ( int y = cy - 1; y <= cy + 1; y++ ) {
                for ( int z = cz - 1; z <= cz + 1; z++ ) {
                    for ( int i = head[Bin( x , y , z )]; i >= 0; i = next[i] ) {
                        if ( i >= birds.Count ) break;
                        BirdMind b = birds[i];
                        if ( b == who || b.kind != who.kind ) continue;
                        float d = ( b.pos - who.pos ).sqrMagnitude;
                        if ( d > NEAR * NEAR * 2f || who.friends.Contains( b ) ) continue;
                        int at = who.friends.Count;
                        while ( at > 0 && ( who.friends[at - 1].pos - who.pos ).sqrMagnitude > d ) at--;
                        if ( at >= 7 ) continue;
                        who.friends.Insert( at , b );
                        if ( who.friends.Count > 7 ) who.friends.RemoveAt( 7 );
                    }
                }
            }
        }
    }

    public BirdMind Nearest( BirdMind who , float reach )
    {
        BirdMind best = null;
        float    bestD = reach * reach;
        foreach ( BirdMind b in birds ) {
            if ( b == who || b.kind != who.kind ) continue;
            float d = ( b.pos - who.pos ).sqrMagnitude;
            if ( d < bestD ) { bestD = d; best = b; }
        }
        return best;
    }

    // One bird's fright travels outward through the birds near it, not all at once.
    public void Alarm( BirdMind from )
    {
        foreach ( BirdMind b in birds ) {
            if ( b == from || b.fear > .4f ) continue;
            float d     = ( b.pos - from.pos ).magnitude;
            bool  same  = b.kind == from.kind;
            float hears = same ? 16f : 9f;
            if ( d > hears || ( !same && b.kind.nerve < 6f ) ) continue;
            b.Hear( d / 30f , same ? .8f : .35f );
        }
    }

    // Something to chase: in the air, lighter than the hunter, and the more company it has the better.
    public BirdMind Prey( BirdMind who , float reach )
    {
        BirdMind best = null;
        float    top  = 0f;
        for ( int i = 0; i < birds.Count + passers.Count; i++ ) {
            BirdMind b = i < birds.Count ? birds[i] : passers[i - birds.Count];
            if ( b.kind == who.kind || b.kind.weight >= who.kind.weight || b.kind.flight == FlightStyle.Flutter || b.act != Act.Fly ) continue;
            float d = ( b.pos - who.pos ).magnitude;
            if ( d > reach ) continue;
            float score = ( 1f + ( b.flock != null ? b.flock.birds.Count * .2f : 0f ) ) * ( .5f + who.dice.Next() ) / ( 1f + d / reach );
            if ( score > top ) { top = score; best = b; }
        }
        return best;
    }

    // A falcon comes through. Everything light nearby gets out of its way.
    public void Scatter( BirdMind from , float r )
    {
        foreach ( BirdMind b in birds ) {
            if ( b.kind == from.kind || b.kind.weight >= from.kind.weight ) continue;
            float d = ( b.pos - from.pos ).magnitude;
            if ( d < r ) b.Hunted( from , d / 60f );
        }
    }

    // Call once a frame, before stepping the birds.
    public void Begin( float dt )
    {
        time += dt;
        SortNeighbours();
        foreach ( BirdPlace p in places ) if ( p.food < 1f ) p.food = Mathf.Min( 1f , p.food + dt / p.refill );
        foreach ( BirdFlock f in flocks ) f.Step( this , dt );
    }

    public void Remove( BirdMind b )
    {
        b.Leave();
        birds.Remove( b );
        if ( b.flock != null ) b.flock.birds.Remove( b );
    }
}

// Every bird carries its own dice, so the same bird always has the same luck.
public class Dice
{
    uint s;
    public Dice( uint seed ) { s = seed * 747796405u + 2891336453u; }
    public float Next()
    {
        s ^= s << 13; s ^= s >> 17; s ^= s << 5;
        return ( s & 0xFFFFFF ) / 16777216f;
    }
    public float Range( float a , float b ) => a + ( b - a ) * Next();
}
}
