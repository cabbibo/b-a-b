using System.Collections.Generic;
using LivingBirds;
using UnityEngine;

namespace CrystalBirds
{
// The crystal birds , for the bird manager. While you edit too: they fly in the Scene view then.
public class CrystalHost : IBirdHost
{
    static CrystalBirdGarden Keeper( CrystalBirdGarden.Home h ) { foreach ( CrystalBirdGarden g in CrystalBirdGarden.living ) if ( g != null && g.homes.Contains( h ) ) return g; return null; }

    static void Round( CrystalBirdGarden g , CrystalBirdGarden.Home h , out Vector3 middle , out float radius )
    {
        middle = Vector3.zero; radius = 0f; int n = h.flock.birds.Count;
        foreach ( CrystalBird b in h.flock.birds ) middle += g.Where( h , b ) / n;
        foreach ( CrystalBird b in h.flock.birds ) radius = Mathf.Max( radius , ( g.Where( h , b ) - middle ).magnitude + (float)b.q.halfWide * g.Size( h ) );
    }

    public void Groups( List<BirdGroup> into )
    {
        foreach ( CrystalBirdGarden g in CrystalBirdGarden.living ) {
            if ( g == null ) continue;
            foreach ( CrystalBirdGarden.Home h in g.homes ) {
                if ( h.kind == null || h.flock.birds.Count == 0 ) continue;
                Round( g , h , out Vector3 middle , out float radius );
                into.Add( new BirdGroup { host = this , what = h , kind = h.kind.name , count = h.flock.birds.Count , middle = middle , radius = radius ,
                    name  = h.paint != null ? "Crystal , painted , " + PaintedBirds.PaintName( h.paint.paintedOn ) : h.place != null ? "Crystal , " + h.place.name : "Crystal , lives round " + g.name ,
                    state = !h.awake ? "far" : h.close ? "living" : "near" , from = h.place != null ? h.place.gameObject : h.paint != null && PaintedBirds.It != null ? PaintedBirds.It.gameObject : g.gameObject } );
            }
        }
    }

    public void Birds( object group , List<BirdPick> into , int most )
    {
        if ( group is CrystalBirdGarden.Home h ) for ( int i = 0; i < h.flock.birds.Count && i < most; i++ ) into.Add( new BirdPick { host = this , group = h , bird = h.flock.birds[i] } );
    }

    public bool Where( BirdPick p , out BirdSpot s )
    {
        s = new BirdSpot();
        CrystalBirdGarden.Home h = p.group as CrystalBirdGarden.Home; CrystalBirdGarden g = h != null ? Keeper( h ) : null;
        if ( g == null || h.flock.birds.Count == 0 ) return false;
        if ( p.n < 0 ) { Round( g , h , out s.pos , out float r ); s.size = r * 2f; s.way = Vector3.forward; s.kind = h.kind.name; return true; }
        CrystalBird b = p.bird as CrystalBird;
        if ( b == null || !h.flock.birds.Contains( b ) ) return false;
        s = new BirdSpot { pos = g.Where( h , b ) , way = CM.Fwd( b.head ).ToUnity , size = (float)b.q.halfWide * 2f * g.Size( h ) , kind = h.kind.name , doing = b.Doing + ( h.roamer != null ? "\n" + h.roamer.Says() : "" ) };
        return true;
    }

    public static float Size( BirdPick p ) { CrystalBirdGarden.Home h = p.group as CrystalBirdGarden.Home; CrystalBirdGarden g = h != null ? Keeper( h ) : null; return g != null ? g.Size( h ) : 1f; }

    public void Filter() {}         // the garden asks as it draws
}

// And the ones that live up in the air ( CrystalSky ): geese , giants , soaring birds , swallows
public class CrystalSkyHost : IBirdHost
{
    public void Groups( List<BirdGroup> into ) { foreach ( CrystalSky s in CrystalSky.flying ) if ( s != null ) s.Groups( this , into ); }
    public void Birds( object group , List<BirdPick> into , int most ) { if ( group is CrystalSky.Kin k && k.sky != null ) k.sky.Birds( this , k , into , most ); }
    public bool Where( BirdPick p , out BirdSpot s ) { s = new BirdSpot(); return p.group is CrystalSky.Kin k && k.sky != null && k.sky.Where( k , p , out s ); }
    public void Filter() {}         // they ask as they draw
}
}
