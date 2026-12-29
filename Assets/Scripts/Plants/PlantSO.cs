using UnityEngine;

namespace Plants
{
public enum PlantFood { Nothing , Nectar , Seeds , Bugs }

// One kind of flower or grass that can be painted. Close it's its mesh , far away it's its octahedral imposter:
// the same shader and the same rules as the flower field ( Chunks/FlowerField.cginc ).
// A new one: bake its imposter ( Tools > Octahedral Imposter > Baker ) , make one of these , and fill in the top part.
[CreateAssetMenu( menuName = "Bird Island/Plant" , fileName = "New plant" )]
public class PlantSO : ScriptableObject
{
    [Header( "What it looks like" )]
    public Mesh     mesh;
    [Tooltip( "What the mesh is scaled by inside its prefab. Its zero has to be at its foot." )]
    public float    meshScale = 1f;
    public Mesh     imposterQuad;
    [Tooltip( "Both materials need \"Drawn by a FlowerField\" ticked and GPU instancing on." )]
    public Material meshMaterial;
    public Material imposterMaterial;

    [Header( "How it grows" )]
    [Tooltip( "How many on 100 x 100 units where the paint is full." )]
    public float   perHundred = 150f;
    public Vector2 size = new Vector2( 2f , 4f );
    [Range( 0f , 1f )]
    [Tooltip( "0 = evenly everywhere. 1 = only in drifts , with bare ground between. In a mix , different plants gather in different places." )]
    public float   drifts = .5f;
    [Tooltip( "How big a drift is." )]
    public float   driftSize = 45f;
    [Range( 0f , 1f )]
    [Tooltip( "0 = straight up whatever the ground does , 1 = square to the slope. Grass 1 , flowers a little." )]
    public float   lean = .3f;
    [Tooltip( "Doesn't grow on ground steeper than this many degrees." )]
    [Range( 5f , 90f )] public float steepest = 45f;
    [Tooltip( "Doesn't grow closer to the sea than this , in height." )]
    public float   aboveSea = .8f;

    [Header( "Far away" )]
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

    // the same sums as FieldSize in the shader
    public float SizeAt( float d ) => Mathf.Clamp( Mathf.Pow( Mathf.Max( d / growFrom , 1f ) , grow ) , 1f , biggest );
    public float KeepAt( float d ) => Mathf.Pow( SizeAt( d ) , -thinOut ) * 1.3f;
}
}
