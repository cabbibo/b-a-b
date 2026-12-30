using System.Collections.Generic;
using LivingBirds;
using UnityEngine;

namespace CrystalBirds
{
// The crystal birds , living where the older living birds live: as many of them , in the same places , each one the crystal bird that behaves most like the old one.
// The Birdscape makes this when it starts , and takes it away again when you say "The Older Birds" on it. Nothing in the scene is changed.
//
// To choose another crystal bird for one of them: Crystal , on the older bird's own asset. Empty: the list down here.
public class CrystalBirdsInstead : MonoBehaviour
{
    static readonly Dictionary<string , string> NEW = new Dictionary<string , string> {
        // the ones that wait for you
        { "Penguin" , "Slides to the sea" } , { "Quail" , "Sits until you come" } , { "Nightjar" , "Up at night" } , { "Owl" , "Up at night" } ,
        // small and quick , at flowers and in the grass
        { "Butterfly" , "Fallen leaf" } , { "Skipper" , "Skitter" } , { "Morpho" , "Book" } , { "Glasswing" , "Little flicker" } , { "Luna moth" , "Night moth" } , { "Hummingbird" , "Needle and jewel" } , { "Bee-eater" , "Hard turn" } ,
        { "Finch" , "Shuttlecock" } , { "Long-tailed tit" , "Roll over" } , { "Barbet" , "Petals" } ,
        // on trunks and in trees
        { "Woodpecker" , "Hugs the trunk" } , { "Toucan" , "Pinecone" } , { "Hornbill" , "Lantern" } , { "Turaco" , "Shape 38" } , { "Macaw" , "Closes like a tulip" } , { "Cockatoo" , "Puts up its fan" } , { "Quetzal" , "Two long tails" } ,
        { "Hoopoe" , "The one you drew" } , { "Blue jay" , "Past your ear" } , { "Dove" , "Shape 17" } , { "Raven" , "Shape 102" } ,
        // tails worth showing
        { "Peacock" , "Eyes in its tail" } , { "Widowbird" , "Coils" } , { "Scissortail" , "Lyre" } , { "Sunbittern" , "Shape 16" } ,
        // in the water and beside it
        { "Heron" , "Shape 110" } , { "Crane" , "Shape 101" } , { "Flamingo" , "Uncurls" } , { "Duck" , "Settles on the water" } , { "Lapwing" , "Shape 20" } , { "Kingfisher" , "Needle and jewel" } ,
        // over the sea
        { "Tern" , "Low over the water" } , { "Pelican" , "Sail" } , { "Albatross" , "Wide and patient" } , { "Frigatebird" , "Hangs on the wind" } , { "Goose" , "Arrowheads" } ,
        // high up , and fast
        { "Starling" , "Chevrons" } , { "Swallow" , "Scissor swallow" } , { "Swift" , "Scissor swallow" } , { "Peregrine" , "Stoop" } , { "Kestrel" , "Hangs on the wind" } , { "Vulture" , "Shape 18" } , { "Bearded vulture" , "Reaching" } ,
    };
    static readonly Dictionary<string , CrystalBirdSO> found = new Dictionary<string , CrystalBirdSO>();

    static CrystalBirdSO Called( string name )
    {
        CrystalBirdSO q; if ( found.TryGetValue( name , out q ) && q != null ) return q;
        return found[name] = Resources.Load<CrystalBirdSO>( "DesignConfigs/GemBirds/" + name );
    }
    // which crystal bird takes its place
    public static CrystalBirdSO For( LivingBirdSO old )
    {
        if ( old == null ) return null; if ( old.crystal != null ) return old.crystal;
        string to; return Called( NEW.TryGetValue( old.name , out to ) || NEW.TryGetValue( old.kind.name , out to ) ? to : "The one you drew" );
    }

    public CrystalBirdGarden garden;
    readonly List<WingedHome> resting = new List<WingedHome>();         // the older fish and mantas , while the crystal ones are out
    Birdscape scape;

    public static CrystalBirdsInstead In( Birdscape b )
    {
        var go = new GameObject( "The crystal birds that live here" ); go.SetActive( false ); go.transform.SetParent( b.transform , false );
        CrystalBirdsInstead me = go.AddComponent<CrystalBirdsInstead>(); me.scape = b;
        // the older ones that swim make room. Bats , swallows and bees stay: they have a cave , nests and a hive to look after , and get crystal bodies there ( CrystalBodies )
        foreach ( WingedHome w in FindObjectsOfType<WingedHome>() ) {
            if ( w.gameObject.scene != b.gameObject.scene || w.Kind != WingedKind.Fish && w.Kind != WingedKind.Manta ) continue;
            CrystalBirdSO kind = Called( w.Kind == WingedKind.Fish ? "Flying fish" : "Manta" ); if ( kind == null ) continue;
            me.Put( w.name , kind , w.howMany , w.transform.position ); me.resting.Add( w );
        }
        return me;
    }

    // so many of them , living there
    public void Add( LivingBirdSO old , int howMany , Vector3 at )
    {
        CrystalBirdSO kind = For( old );
        if ( kind == null ) { Debug.LogWarning( "[Crystal birds] no crystal bird for " + old.name + ". Choose one on its asset." , old ); return; }
        Put( old.name , AsTheyEat( old , kind ) , howMany , at );
    }
    // If the older one falls on fish , or on other birds , so does whoever takes its place. The asset itself stays as you made it
    static readonly Dictionary<string , CrystalBirdSO> hungry = new Dictionary<string , CrystalBirdSO>();
    static CrystalBirdSO AsTheyEat( LivingBirdSO old , CrystalBirdSO kind )
    {
        Hunts how = ( old.kind.eats & LivingBirds.Food.DiveForFish ) != 0 ? Hunts.Fishes : ( old.kind.eats & LivingBirds.Food.HuntBirds ) != 0 ? Hunts.HuntsBirds : kind.hunts;
        if ( kind.hunts == how ) return kind;
        CrystalBirdSO copy; string key = kind.name + how;
        if ( !hungry.TryGetValue( key , out copy ) || copy == null ) { hungry[key] = copy = Instantiate( kind ); copy.name = kind.name; copy.hideFlags = HideFlags.DontSave; copy.hunts = how; }
        return copy;
    }
    void Put( string name , CrystalBirdSO kind , int howMany , Vector3 at )
    {
        var go = new GameObject( name + ": " + kind.name ); go.SetActive( false ); go.transform.SetParent( transform , false ); go.transform.position = at;
        CrystalBirdPlace p = go.AddComponent<CrystalBirdPlace>();
        p.kind = kind; p.howMany = Mathf.Min( howMany , 60 ); p.inAFlock = howMany > 16 ? 13 : 0;
        // right there , if it can live there. Or else on the nearest shore
        p.homeIsHere = true; bool wet = CrystalBird.Wet( kind );
        if ( !Fits( wet , at ) ) {
            p.homeIsHere = false;
            for ( int i = 1; i < 900; i++ ) {
                float a = i * 2.4f , r = 9f * Mathf.Sqrt( i ); Vector3 q = at + new Vector3( Mathf.Sin( a ) * r , 0f , Mathf.Cos( a ) * r );
                if ( Fits( wet , q ) ) { go.transform.position = q; p.homeIsHere = true; break; }
            }
        }
        go.SetActive( true );
    }
    bool Fits( bool wet , Vector3 at ) { float deep = scape.water - scape.Land.Ground( at.x , at.z ); return wet ? deep > .5f : deep < -.6f; }

    void OnEnable()
    {
        if ( scape == null ) return;
        foreach ( WingedHome w in resting ) if ( w != null ) w.enabled = false;
        garden = CrystalBirdGarden.For( this , scape.terrain ); garden.water = scape.water; garden.standIn = scape.standIn;
        CrystalBirdGarden.Again();
    }
    void OnDisable() { foreach ( WingedHome w in resting ) if ( w != null ) w.enabled = true; }

    // every frame , from the Birdscape
    public void Step()
    {
        if ( garden == null ) return;
        garden.standIn = scape.standIn; garden.night = scape.dusk; garden.showNames = scape.showWants;
    }
}
}
