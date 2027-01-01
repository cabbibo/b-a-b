using System.Collections.Generic;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// What is going on inside , for the bird manager. Nothing in the game asks.
public partial class CrystalBird
{
    // from , to: what 0 and full are when it's drawn as a bar
    public struct Reading { public string what , unit; public double is_ , from , to; }
    static Reading Say( string what , double is_ , double from , double to , string unit = "" ) { return new Reading { what = what , is_ = is_ , from = from , to = to , unit = unit }; }

    public void Tells( List<Reading> flying , List<Reading> feels )
    {
        flying.Clear(); feels.Clear();
        flying.Add( Say( "Speed" , down ? v.Flat : s0 , 0 , T.speed * 2 ) );
        flying.Add( Say( "Climbing" , vy , -Max( 1 , q.flight.fastestDown ) , Max( 1 , q.flight.fastestUp ) ) );
        flying.Add( Say( "Slipping aside" , sl , -5 , 5 ) );
        flying.Add( Say( "Bank" , phi , -90 , 90 , "°" ) );
        flying.Add( Say( "Nose" , th , -90 , 90 , "°" ) );
        flying.Add( Say( "Still to turn" , turnTo , -180 , 180 , "°" ) );
        flying.Add( Say( "Lift asked of the wings" , CL , 0 , 2 ) );
        flying.Add( Say( "Beating" , flap , 0 , 1 ) );
        flying.Add( Say( "Braking" , br , 0 , 1 ) );
        flying.Add( Say( "Stalled" , stall , 0 , 1 ) );
        flying.Add( Say( "Thrown about" , ac.Length , 0 , 45 ) );
        for ( int i = 0; i < 7; i++ ) feels.Add( Say( CrystalMind.names[i] , mind.x[i] , 0 , 1 ) );
        feels.Add( Say( "Needs food" , mind.food , 0 , 1 ) ); feels.Add( Say( "Needs rest" , mind.rest , 0 , 1 ) ); feels.Add( Say( "Alone" , mind.alone , 0 , 1 ) ); feels.Add( Say( "Fright" , mind.shock , 0 , 1.5 ) );
    }

    // as arrows , in its own meters: where it goes , what pushes it , and where it would like to go
    public V3 Going_ { get { return v; } }
    public V3 Pushed { get { return ac; } }
    public bool WantsTo( out V3 way ) { way = V3.zero; if ( down || want == null ) return false; way = Fwd( want.psi ) * Max( 1 , want.sp ); return true; }

    public string Doing
    {
        get {
            int most = 0; for ( int i = 1; i < 7; i++ ) if ( mind.x[i] > mind.x[most] ) most = i;
            return CrystalMind.names[most] + " , " + ( Busy ? "off after something" : sub ? "under the water" : OnItsWay ? "on its way down the hill" : down ? "sitting" : "flying" );
        }
    }
}
}
