using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace LivingBirds
{
// The mind knows a place as a spot. The feet want to know more: which way the branch runs , how thick it is , where it
// bends , how the ground slopes. This keeps that beside the places , so nothing in the mind has to change.
//
//   whoever makes a tree:   BirdHolds.Branch( points from the trunk to the tip , how thick it is at each );
//   a bird about to land:   BirdHolds.At( place , spot , ground , land );
public static class BirdHolds
{
    public static Vector3 wind;                 // world units per second. Set it and they land into it
    public static float   gusts = .4f;

    static readonly List<BirdBranch> branches = new List<BirdBranch>();
    static ConditionalWeakTable<BirdPlace , BirdPerch> known = new ConditionalWeakTable<BirdPlace , BirdPerch>();

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    public static void Clear() { branches.Clear(); known = new ConditionalWeakTable<BirdPlace , BirdPerch>(); }

    // Leave "give" at 0 unless what you see bends too.
    public static BirdBranch Branch( Vector3[] points , float[] thickness )
    {
        BirdBranch b = new BirdBranch( points , thickness );
        branches.Add( b );
        return b;
    }

    public static BirdPerch At( BirdPlace place , Vector3 spot , bool ground , BirdLand land )
    {
        BirdPerch p;
        if ( !known.TryGetValue( place , out p ) ) {
            if      ( place.offer == Offer.Water ) p = new Water( spot , land );
            else if ( ground ) p = new Ground( spot , land );
            else {
                for ( int i = 0; i < branches.Count && p == null; i++ ) {
                    if ( ( branches[i].at - spot ).sqrMagnitude > branches[i].length * branches[i].length ) continue;
                    if ( ( branches[i].Hold( spot ) - spot ).sqrMagnitude < .04f ) p = branches[i];
                }
                // nobody said what it is: taken for a bit of branch , a little uneven
                if ( p == null ) p = new BirdPerch( spot ) { up = new Vector3( Random.Range( -.22f , .22f ) , 1f , Random.Range( -.22f , .22f ) ).normalized };
            }
            known.Add( place , p );
        }
        p.wind  = wind;
        p.gusts = gusts;
        return p;
    }

    // the sea , flat. They ski onto it , float on it , and run along it to get off
    class Water : BirdPerch
    {
        readonly BirdLand land;
        public Water( Vector3 spot , BirdLand on ) : base( spot ) { land = on; water = true; }
        public override Vector3 Hold( Vector3 near ) { near.y = land.water; return near; }
        public override Vector3 Moved( Vector3 rest ) { return Vector3.zero; }
    }

    // open ground , with all its bumps
    class Ground : BirdPerch
    {
        readonly BirdLand land;
        public Ground( Vector3 spot , BirdLand on ) : base( spot ) { land = on; }
        public override Vector3 Hold( Vector3 near ) { near.y = land.Ground( near.x , near.z ); return near; }
        public override Vector3 Moved( Vector3 rest ) { return Vector3.zero; }
    }
}
}
