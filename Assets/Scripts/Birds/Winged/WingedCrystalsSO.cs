using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// A place on one of the five. Wings , fins and limbs are places along and across a part , and the bones decide where that
// is right now ( WingedCore.cginc ). Bodies are plain x , y , z. One unit is wing tip to wing tip.
[System.Serializable]
public struct WingedSpot
{
    [Tooltip( "Along the part , across it." )] public Vector2 on;
    public Vector3 at;
    [Tooltip( "Length and angle , for fins and tails that are fans." )] public Vector2 fan;
}

[System.Serializable]
public struct WingedCrystalPiece
{
    public CrystalShape shape;
    [Tooltip( "0 body. The others are the parts in WingedShapes.cs: 1 wing , 2 skin between the legs , back fins or a manta's belly , 3 limbs or tail , 4 toes or horns." )] public int part;
    [Tooltip( "Right 1 , left -1 , middle 0." )] public int side;
    [Tooltip( "Bats: 3 arm , 4 leg , 5 toe." )] public int bit;
    public Color colour;
    public WingedSpot from , to;
    [Tooltip( "On: as wide as the skin from its far end to here , times width. So a wing that shuts gets narrow crystals." )] public bool fills;
    public WingedSpot edge;
    public float width , thick;
    [Tooltip( "This is the big one , made of the gem material." )] public bool gem;
}

// A bat , cliff swallow , flying fish , manta or bee made only of whole crystals. BirdCrystals.look switches it on , with the birds.
[CreateAssetMenu( fileName = "WingedCrystals" , menuName = "Prey/Winged Crystals" , order = 6 )]
public class WingedCrystalsSO : ScriptableObject
{
    public Material gem;
    [Range( 0 , 1 )] [Tooltip( "How solid the wings are. Fins and bee wings are glass." )] public float solid = 1;
    public List<WingedCrystalPiece> light = new List<WingedCrystalPiece>() , heavy = new List<WingedCrystalPiece>();

    [System.NonSerialized] public int version;
    private void OnValidate() { version++; }

    // Every corner of a crystal knows both its ends , so the picture can bend the ends and stretch the crystal between them.
    public Mesh Make( bool all , BirdCrystalShapesSO shapes )
    {
        var v  = new List<Vector3>(); var tint = new List<Color>(); var tris = new List<int>();
        var uv = new List<Vector4>[7];
        for ( int i = 0; i < 7; i++ ) uv[i] = new List<Vector4>();
        List<WingedCrystalPiece> pieces = all ? heavy : light;
        for ( int n = 0; n < pieces.Count; n++ ) {
            WingedCrystalPiece p = pieces[n];
            Mesh m = shapes.Of( p.shape );
            if ( m == null ) continue;
            BirdCrystalMesh.Cut cut = BirdCrystalMesh.Read( m );
            int   first = v.Count;
            float luck  = .17f + .61f * Mathf.Repeat( n * .3717f , 1f );
            foreach ( Vector3 q in cut.at ) {
                v.Add( new Vector3( p.shape == CrystalShape.Blunt ? 1f - q.x : q.x , q.y , q.z ) );
                tint.Add( p.colour );
                uv[0].Add( new Vector4( p.part , p.side , p.bit , ( p.gem ? 1f : 0f ) + ( p.fills ? 2f : 0f ) ) );
                uv[1].Add( new Vector4( p.from.on.x , p.from.on.y , p.from.at.x , p.from.at.y ) ); uv[2].Add( new Vector4( p.from.at.z , p.from.fan.x , p.from.fan.y , p.width ) );
                uv[3].Add( new Vector4( p.to.on.x   , p.to.on.y   , p.to.at.x   , p.to.at.y ) );   uv[4].Add( new Vector4( p.to.at.z   , p.to.fan.x   , p.to.fan.y   , p.thick ) );
                uv[5].Add( new Vector4( p.edge.on.x , p.edge.on.y , p.edge.at.x , p.edge.at.y ) ); uv[6].Add( new Vector4( p.edge.at.z , p.edge.fan.x , p.edge.fan.y , luck ) );
            }
            foreach ( int t in cut.tris ) tris.Add( first + t );
        }
        if ( v.Count == 0 ) return null;
        Mesh o = new Mesh { name = name + ( all ? " heavy crystals" : " light crystals" ) , hideFlags = HideFlags.DontSave };
        o.SetVertices( v );
        for ( int i = 0; i < 7; i++ ) o.SetUVs( i , uv[i] );
        o.SetColors( tint );
        o.SetTriangles( tris , 0 , false );
        o.bounds = new Bounds( Vector3.zero , Vector3.one * 2f );
        o.UploadMeshData( true );
        return o;
    }
}
}
