using System;
using UnityEngine;
using UnityEngine.Serialization;

namespace Plants
{
public enum PlantFood { Nothing , Nectar , Seeds , Bugs }
public enum TakesSpace { AsThePlantSays , Yes , No }

// Where a plant likes to stand , and how. Every plant has its own , and a biome or a mix can have different ones for it.
[Serializable]
public struct Growing
{
    public float selfClumpiness , clumpSize , noiseDensity , noiseSize , steepest , wantsFlat , matchNormal , upNoise , verticalOffset , sizeNoise;
}

// One kind of flower or grass that can be painted. Close it's its mesh , far away it's its octahedral imposter:
// the same shader and the same rules as the flower field ( Chunks/FlowerField.cginc ).
// A new one: Bird Island > Terrain > Flowers and grass > Make one from any model ( PlantMaker ) fills in the top part.
[CreateAssetMenu( menuName = "Bird Island/Plant" , fileName = "New plant" )]
public class PlantSO : ScriptableObject
{
    [Header( "What it looks like" )]
    public Mesh     mesh;
    [Tooltip( "What the mesh is scaled by inside its prefab. Its zero has to be at its foot." )]
    public float    meshScale = 1f;
    [Tooltip( "The same with fewer triangles , between the mesh and the imposter. Empty = straight from one to the other." )]
    public Mesh     middleMesh;
    public Mesh     imposterQuad;
    [Tooltip( "Both materials need \"Drawn by a FlowerField\" ticked and GPU instancing on." )]
    public Material meshMaterial;
    public Material imposterMaterial;

    [Header( "How it grows , unless a biome says otherwise" )]
    [Tooltip( "How many on 100 x 100 units where the paint is full." )]
    public float   perHundred = 150f;
    public Vector2 size = new Vector2( 2f , 4f );
    [Tooltip( "0 = they don't care about each other. 1 = tight clumps of this one kind , with room between. As many of them either way." )]
    [Range( 0f , 1f )] public float selfClumpiness = 0f;
    [Tooltip( "How much ground one clump gathers from , in units: about as far as it is from one clump to the next." )]
    [Range( 1f , 25f )] public float clumpSize = 6f;
    [FormerlySerializedAs( "drifts" )]
    [Tooltip( "0 = the same everywhere. 1 = only in drifts , with bare ground between. In a mix , different plants gather in different places." )]
    [Range( 0f , 1f )] public float noiseDensity = .5f;
    [FormerlySerializedAs( "driftSize" )]
    [Tooltip( "How big a drift is , in units." )]
    [Range( 4f , 200f )] public float noiseSize = 45f;
    [Tooltip( "Doesn't grow on ground steeper than this many degrees." )]
    [Range( 0f , 90f )] public float steepest = 45f;
    [Tooltip( "0 = any slope up to the steepest is as good. 1 = nearly all of them on flat ground." )]
    [Range( 0f , 1f )] public float wantsFlat = 0f;
    [FormerlySerializedAs( "lean" )]
    [Tooltip( "0 = straight up whatever the ground does , 1 = square to the slope. Grass 1 , flowers a little." )]
    [Range( 0f , 1f )] public float matchNormal = .3f;
    [Tooltip( "Each one tips over a bit its own way. 1 = up to 45 degrees." )]
    [Range( 0f , 1f )] public float upNoise = 0f;
    [Tooltip( "Up out of the ground , or down into it , in units , for a middle sized one. Bigger ones more , smaller ones less." )]
    [Range( -5f , 5f )] public float verticalOffset = 0f;
    [Tooltip( "On top of Size. 0 = nothing more. 1 = from half as big to twice , 2 = from a quarter to four times." )]
    [Min( 0f )] public float sizeNoise = 0f;
    [Tooltip( "Doesn't grow closer to the sea than this , in height." )]
    public float   aboveSea = .8f;
    [Tooltip( "For trees and shrubs: the others in a biome don't stand under it ( the biome's \"Avoid larger things\" )." )]
    public bool    takesRoom = false;
    [Tooltip( "How far it leans when a bird flies by. 0 = it doesn't." )]
    [Range( 0f , 2f )] public float bends = 1f;
    [Tooltip( "You can fly into it and land on it , and then it doesn't lean when you come close. For trees and rocks , not for grass." )]
    public bool    canBeCollidedWith = false;

    [Header( "Far away" )]
    [Tooltip( "Mesh to middle mesh , if it has one." )]
    public float middleAt = 18f;
    [Tooltip( "Mesh to imposter." )]
    public float swapAt = 45f;
    [Tooltip( "Nothing further out than this. Flowers can go on for miles , grass turns into the color of the ground." )]
    public float endsAt = 1500f;
    [Tooltip( "From here on each one gets a bit bigger with distance , and fewer are drawn to pay for it." )]
    public float growFrom = 60f;
    [Range( 0f , 1f )]     public float grow      = .25f;
    [Range( 1f , 8f )]     public float biggest   = 4f;
    [Range( 0f , 3f )]     public float thinOut   = 2f;
    [Range( .1f , .5f )]   public float farCutoff = .25f;
    public float shadowsTo = 120f;

    [Header( "Birds" )]
    [Tooltip( "What birds find on it. Hungry ones that eat this come to it , eat it out , and it grows back." )]
    public PlantFood feeds = PlantFood.Nothing;
    [Tooltip( "Where on the plant , before it's scaled: the middle of the blossom." )]
    public Vector3   feedsAt = new Vector3( 0f , 1f , 0f );
    [Tooltip( "Birds sit on top of it. For rocks and shrubs." )]
    public bool canBeLandedOn = false;
    [Tooltip( "Birds sit all over its crown." )]
    public bool canLandOnBranches = false;
    [Tooltip( "The ones that hang , like the pinecone and the bat , hang under it. Where they find one of these they don't grow a tree of their own." )]
    public bool canHangFromBranches = false;
    [Tooltip( "Woodpeckers , and the crystal birds that sit on trunks , hold on to it." )]
    public bool hasTrunk = false;
    public bool Offers( HoldKind what ) => what == HoldKind.Sit ? canBeLandedOn || canLandOnBranches : what == HoldKind.Hang ? canHangFromBranches : hasTrunk;

    public bool Takes( TakesSpace here ) => here == TakesSpace.AsThePlantSays ? takesRoom : here == TakesSpace.Yes;
    public Growing Grows() => new Growing { selfClumpiness = selfClumpiness , clumpSize = clumpSize , noiseDensity = noiseDensity , noiseSize = noiseSize , steepest = steepest , wantsFlat = wantsFlat , matchNormal = matchNormal , upNoise = upNoise , verticalOffset = verticalOffset , sizeNoise = sizeNoise };

    // Counts up when any plant is changed , so whoever shows them can tell.
    public static int Changes { get; private set; }
    void OnValidate() { Changes++; }
    public void Remade() { Changes++; }

    // the same sums as FieldSize in the shader
    public float SizeAt( float d ) => Mathf.Clamp( Mathf.Pow( Mathf.Max( d / growFrom , 1f ) , grow ) , 1f , biggest );
    public float KeepAt( float d ) => Mathf.Pow( SizeAt( d ) , -thinOut ) * 1.3f;
}
}
