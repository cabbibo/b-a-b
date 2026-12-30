using System.Collections.Generic;
using LivingBirds;
using MagicCurve;
using UnityEngine;

namespace CrystalBirds
{
// One flock of crystal birds that lives in this scene , and the things only a scene can say: where its home is painted , where it never goes ,
// the places it goes round , the path it follows , the branches it likes. Everything you leave empty it finds for itself ,
// by what it likes ( Likes , Looking For and Around on its asset ).
//
// Menu: Bird Island > Birds > Put a flock of crystal birds here
public class CrystalBirdPlace : MonoBehaviour
{
    [Tooltip( "Which bird." )]
    public CrystalBirdSO kind;
    [Range( 0 , 40 )]
    [Tooltip( "How many live here. 0: as many as it likes to be." )]
    public int howMany = 0;

    [Header( "Where" )]
    [Tooltip( "Where home is: one of the brushes of the Terrain Painter. Everywhere: wherever it likes it best." )]
    public PaintedOn homeArea = PaintedOn.Everywhere;
    [Tooltip( "Home is right here , where this object is. Then what is painted only says how far it goes." )]
    public bool homeIsHere = false;
    [Tooltip( "Where they never go." )]
    public PaintedOn[] avoids = new PaintedOn[0];

    [Header( "The way they go" )]
    [Tooltip( "The stops on a round or a migration , in this order. The first one is home. Empty: it chooses them." )]
    public Transform[] places = new Transform[0];
    [Tooltip( "The path to follow. How high the curve is over the ground is how high they fly , from 1 up. Empty: it makes one , through places it likes." )]
    public Curve path;
    [Tooltip( "Favorite places to sit , like a branch or a roof. As high as they are." )]
    public Transform[] perches = new Transform[0];

    [Tooltip( "On: it gets around the way it says below here , and not the way its asset says." )]
    public bool  overrideRoams = false;
    public Roams roamsHere = Roams.StaysPut;

    [System.NonSerialized] public CrystalBirdGarden.Home home;         // while it runs

    // how it gets around here
    public Roams Way { get { 
        if ( overrideRoams ) return roamsHere;
        if ( path != null ) return Roams.FollowsAPath;
        Roams own = kind != null ? kind.around.roams : roamsHere;
        return places.Length > 1 && own != Roams.Migrates ? Roams.MakesRounds : own;         // stops to go round are no use to one that stays put
    } }

    // For birds that leave when their task is done
    public void TaskIsDone() { if ( home != null && home.roamer != null ) home.roamer.task = true; }
    // Off to there , whatever they were doing
    public void Go( Transform to ) { if ( home != null && home.roamer != null && to != null ) home.garden.Send( home , to.position ); }

    static readonly List<CrystalBirdPlace> all = new List<CrystalBirdPlace>();
    public static IReadOnlyList<CrystalBirdPlace> All { get { return all; } }
    void OnEnable()  { all.Add( this ); CrystalBirdGarden.Again(); }
    void OnDisable() { all.Remove( this ); CrystalBirdGarden.Again(); }
    void Start()
    {
        if ( FindObjectOfType<CrystalBirdGarden>() != null ) return;
        // nobody to look after them yet
        var go = new GameObject( "Crystal birds ( made by itself )" ); go.SetActive( false );
        go.transform.position = transform.position;
        go.AddComponent<CrystalBirdGarden>().onlyPlaces = true;
        go.SetActive( true );
    }

    void OnDrawGizmos()
    {
        Gizmos.color = kind != null && kind.body.color.a > 0f ? kind.body.color : new Color( 1f , .8f , .4f );
        Gizmos.DrawSphere( transform.position + Vector3.up * 1.5f , .5f );
        Gizmos.DrawLine( transform.position , transform.position + Vector3.up * 1.5f );
    }
    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color( 1f , .8f , .4f );
        for ( int i = 0; i < places.Length; i++ ) {
            if ( places[i] == null ) continue;
            Gizmos.DrawWireSphere( places[i].position , kind != null ? kind.around.homeSize * .5f : 8f );
            Transform b = places[( i + 1 ) % places.Length];
            if ( b != null && places.Length > 1 ) Gizmos.DrawLine( places[i].position , b.position );
        }
        Gizmos.color = new Color( .8f , .6f , .4f );
        foreach ( Transform p in perches ) if ( p != null ) Gizmos.DrawWireCube( p.position , Vector3.one * .4f );
        if ( home == null || home.roamer == null ) return;
        // while it runs: the places it knows , its path , and where it wants to be now
        CrystalBirdGarden g = home.garden;
        Gizmos.color = new Color( .95f , .3f , .45f ); Gizmos.DrawWireSphere( g.World( home.roamer.home ) , 5f );
        Gizmos.color = Color.white; foreach ( CrystalRoamer.Point p in home.roamer.known ) Gizmos.DrawWireSphere( g.World( p ) , 3f );
        if ( home.roamer.road != null ) for ( int i = 5; i < home.roamer.road.Count; i += 5 ) Gizmos.DrawLine( g.World( home.roamer.road[i - 5] ) + Vector3.up * 3f , g.World( home.roamer.road[i] ) + Vector3.up * 3f );
        Gizmos.color = Color.yellow; Gizmos.DrawLine( home.Now( g.size ) , g.World( home.roamer.spot ) + Vector3.up * (float)home.roamer.high );
    }
}
}
