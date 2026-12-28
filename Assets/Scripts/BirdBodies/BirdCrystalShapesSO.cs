using UnityEngine;

// The crystals birds are made of. Swap in any other mesh that stands along Y , point down , broken end up.
[CreateAssetMenu( fileName = "BirdCrystalShapes" , menuName = "Prey/Bird Crystal Shapes" , order = 5 )]
public class BirdCrystalShapesSO : ScriptableObject
{
    public Mesh yours , needle , kite , blade , stub;
    [Tooltip( "Whose glitter every feather has. The colour is the feather's own." )] public Material feather;

    // the space your shard is in: broken end up here , point down there , about this far around the middle
    public const float TOP = .4999f , BOTTOM = .0979f , ROUND = .0815f;

    public Mesh Of( CrystalShape s )
    {
        switch ( s ) {
            case CrystalShape.Needle: return needle;
            case CrystalShape.Kite:   return kite;
            case CrystalShape.Stub:   return stub;
            case CrystalShape.Yours:  return yours;
            default:                  return blade;
        }
    }
}
