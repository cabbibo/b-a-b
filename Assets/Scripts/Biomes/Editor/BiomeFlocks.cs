using System;
using System.Collections.Generic;
using CrystalBirds;
using LivingBirds;
using Plants;
using UnityEngine;
using static CrystalBirds.CM;

namespace Biomes
{
// The birds in the Biome creator's picture: the real ones , with their own minds ( CrystalFlock ) , so they fly , land , eat , sit in
// their trees and keep together the way they do on the island. What the garden does for them there is done here for this one piece
// of land: how the ground lies under them ( as in CrystalBirdGarden.Below and InATree ) , and somewhere new to go now and then.
// There's no water here , so the ones that swim only fly.
public class BiomeFlocks
{
    class Flock
    {
        public CrystalBirdSO kind; public CrystalFlock S;
        public Vector3 at; public float size; public V3 to; public double wait , since;
        public bool broken;
    }
    readonly List<Flock> flocks = new List<Flock>();
    Func<float , float , float> land; float across; string who = ""; double late;

    public int Drawn { get; private set; }  public float Left { get; private set; }      // and how many more there would be

    public void Clear() { flocks.Clear(); who = ""; }

    // The same ones stay when you change something that isn't about them
    public void Set( BiomeSO b , Func<float , float , float> land , Vector3 middle , float across )
    {
        this.land = land;
        var come = new List<( CrystalBirdSO kind , int n , float size , float noise )>(); string now = across + " ";
        Drawn = 0; Left = 0f;
        if ( b.birdsPer > 0f ) foreach ( BiomeSO.Lives l in b.birds ) {
            CrystalBirdSO c = l.bird is LivingBirdSO v ? CrystalBirdsInstead.For( v ) : l.bird as CrystalBirdSO;
            if ( c == null || b.Part( l ) <= 0f ) continue;
            // as many as there really are on a piece this big , and at least one to look at. All of these think , so not thousands
            float real = b.birdsPer * b.Part( l ) * across * across / 1e6f;
            int n = Mathf.RoundToInt( Mathf.Clamp( real , 1f , 40f ) );
            Drawn += n; Left += Mathf.Max( 0f , real - n );
            come.Add( ( c , n , l.size , l.sizeNoise ) ); now += c.GetInstanceID() + "x" + n + " " + l.size + " " + l.sizeNoise + " , ";
        }
        if ( now == who ) return;
        who = now; this.across = across; flocks.Clear(); late = 0;
        uint luck = 17u;
        foreach ( var ( kind , all , size , noise ) in come ) {
            int each = CrystalFlock.Shaped( kind.flocks ) ? 7 : 1 + kind.mind.together , many = ( all + each - 1 ) / each , left = all;
            for ( int i = 0; i < many; i++ ) {
                int   n = Mathf.Max( 1 , left / ( many - i ) ); left -= n;
                float a = CrowdMath.Luck( luck++ ) * 6.28f , r = across * .36f * Mathf.Sqrt( CrowdMath.Luck( luck++ ) );
                Vector3 at = middle + new Vector3( Mathf.Cos( a ) * r , 0f , Mathf.Sin( a ) * r ); at.y = land( at.x , at.z );
                flocks.Add( MoveIn( kind , at , n , .7f * size * PlantMath.Vary( noise , CrowdMath.Luck( luck ^ 0x5bd1e995u ) ) , (int)luck * 31 ) );
            }
        }
        this.middle = middle;
    }
    Vector3 middle;

    Flock MoveIn( CrystalBirdSO kind , Vector3 at , int n , float size , int luck )
    {
        var S = new CrystalFlock( luck ) { at = at , size = size , caged = true };         // caged: nobody goes off hunting out of the picture
        var f = new Flock { kind = kind , S = S , at = at , size = size , wait = 4 + 10 * S.chance.Next() };
        S.planted = t => t.floor = Ground( f , t.c ) + CrystalTree.AT[(int)t.k].low * size;
        S.digs    = c => .6;
        S.under   = b => Under( f , b );
        S.better  = p => Inside( f , p );
        Func<V3> any = S.somewhere; S.somewhere = () => Inside( f , any() );
        S.Furnish();
        for ( int i = 0; i < n; i++ ) {
            double a = ( i * 137 + 40 ) * RAD , r = i == 0 ? 0 : 3.4 + .9 * i; bool down = kind.wakes != Wakes.ByItself || i % 3 != 2 && !CrystalFlock.Shaped( kind.flocks );
            CrystalBird b = S.Add( kind , new V3( r * Cos( a ) , down ? 0 : 5 + .4 * i , r * Sin( a ) ) , S.chance.Next() * 360 , down , luck + 31 * i );
            b.level = 3; b.StartInATree();
        }
        return f;
    }

    double Ground( Flock f , V3 p ) => land( f.at.x + (float)p.x * f.size , f.at.z + (float)p.z * f.size );
    V3 Inside( Flock f , V3 p )
    {
        double r = across * .46 , x = f.at.x - middle.x , z = f.at.z - middle.z;
        return new V3( ( Cl( x + p.x * f.size , -r , r ) - x ) / f.size , p.y , ( Cl( z + p.z * f.size , -r , r ) - z ) / f.size );
    }

    // how the ground lies under one of them
    void Under( Flock f , CrystalBird b )
    {
        if ( b.OnItsWay || b.Busy ) return;
        double s = f.size , is_ = Ground( f , b.p ) , to = is_ , up = b.p.y - b.lift;
        if ( !b.down ) for ( int i = 1; i < 4; i++ ) to = Max( to , Ground( f , Add( b.p , b.v , .3 * i ) ) );        // it sees what is coming up
        if ( b.Perched ) {
            double low = CrystalTree.AT[(int)b.q.sits].low * s;
            if ( b.floor == 0 && b.air == 0 ) { b.air = to; b.floor = to + low; }
            b.air += ( to - b.air ) * Ease( to > b.air ? 3.4 : 1.3 );
            double far = b.tree == null ? 0 : ( b.tree.c - b.p ).Flat , near = b.tree == null ? 0 : b.down && far < 3.2 ? 1 : Sm( 11 , 3 , far );
            b.floor += ( Mix( b.air + low , b.tree != null ? b.tree.floor : 0 , near ) - b.floor ) * Ease( b.down ? 12 : 7 );
            b.slopeX = b.slopeZ = 0; return;
        }
        if ( b.floor == 0 && b.air == 0 ) b.floor = b.air = is_;
        if ( b.down ) b.floor = b.air = is_;
        else {
            b.air  += ( to - b.air ) * Ease( to > b.air ? 3.4 : 1.3 );
            b.floor = Max( Mix( is_ , b.air , Sm( .3 , 3 , up ) ) , is_ - .4 * Max( 0 , up ) * s );
        }
        double k = Sm( 4 , 1.4 , up ) , e = 1.3;
        b.slopeX = k > 0 ? Cl( ( Ground( f , b.p + new V3( e , 0 , 0 ) ) - Ground( f , b.p - new V3( e , 0 , 0 ) ) ) / ( 2 * e * s ) , -1.2 , 1.2 ) * k : 0;
        b.slopeZ = k > 0 ? Cl( ( Ground( f , b.p + new V3( 0 , 0 , e ) ) - Ground( f , b.p - new V3( 0 , 0 , e ) ) ) / ( 2 * e * s ) , -1.2 , 1.2 ) * k : 0;
    }

    // now and then somewhere else on this piece of land , unless it's one that stays put. They go there together
    void Wander( Flock f , double dt )
    {
        CrystalFlock S = f.S;
        if ( f.kind.around.roams != Roams.StaysPut && ( f.wait -= dt ) < 0 ) {
            f.wait = 12 + 16 * S.chance.Next();
            double a = S.chance.Next() * TAU , r = across * .4 * Sqrt( S.chance.Next() );
            f.to = new V3( ( middle.x + r * Cos( a ) - f.at.x ) / f.size , 0 , ( middle.z + r * Sin( a ) - f.at.z ) / f.size );
        }
        V3 now = V3.zero; foreach ( CrystalBird b in S.birds ) now = Add( now , b.p.OnGround , 1.0 / S.birds.Count );
        V3 go = f.to - now; double far = go.Flat;
        S.home  = far > 26 ? Add( now , go , 26 / far ) : f.to;
        S.going = Sm( 14 , 34 , far ); S.fast = f.kind.around.travelSpeed;
        S.lean[CrystalMind.RESTLESS] = .45 * S.going;
        if ( ( f.since += dt ) > 1 ) { f.since = 0; if ( S.going < .6 ) S.Leave( 36 ); }
    }

    public void Live( double dt )
    {
        late += Min( dt , .1 );
        int n = Math.Min( 4 , (int)( late / H ) );
        late = n == 4 ? 0 : late - n * H;
        foreach ( Flock f in flocks ) {
            if ( f.broken || f.kind == null ) continue;
            CrystalKind.Of( f.kind );           // made again when you changed it
            try { Wander( f , n * H ); for ( int i = 0; i < n; i++ ) f.S.Step(); }
            catch ( Exception e ) { f.broken = true; Debug.LogError( "[Biomes] " + f.kind.name + " stopped in the picture: " + e , f.kind ); }
        }
    }

    public void Draw( CrystalBirdDraw into )
    {
        foreach ( Flock f in flocks ) {
            if ( f.broken || f.kind == null ) continue;
            foreach ( CrystalBird b in f.S.birds ) into.Bird( b , f.at , f.size , 1 - late / H , 3f , true );
            foreach ( CrystalTree t in f.S.trees ) into.Tree( t , f.at , f.size , f.kind.lines , (int)f.kind.drawn , true );
        }
    }
}
}
