using System.Collections.Generic;
using UnityEngine;

// Which crystal a piece is. Yours is the shard you collect; the others are cut like it with far fewer corners
// ( Assets/Models/LowCrystals ). Blunt is the blade the other way round: its point at the root , the break outside.
public enum CrystalShape { Yours , Needle , Kite , Blade , Stub , Blunt }

// Where a piece lives , so it bends with that part of the bird.
//   Feather  from: where along the arm ( 0 shoulder , 1 elbow , 2 wrist , 3 hand ) , angle open , angle shut , length.  to: bend , curl , height above the wing
//   Tail     from: where in the fan ( sideways ) , angle open , angle shut , length.                                     to: bend , curl , height
//   Wing     from: out , back , height , which pair is later in the beat.                                                to: out , back          ( butterflies )
//   Body , Leg , Gem   from: x , y , z , how much it turns with the head.                                                 to: x , y , z
// Feathers , wings and legs are made once and mirrored. Lengths are in half wingspans , angles in degrees.
public enum CrystalPart { Feather , Tail , Wing , Body , Gem , Leg }

[System.Serializable]
public struct CrystalPiece
{
    public CrystalShape shape;
    public CrystalPart  part;
    public Color   colour;
    public Vector4 from , to;
    [Tooltip( "Half of how wide , half of how thick." )] public float width , thick;
}

[System.Serializable]
public struct CrystalTrail
{
    [Tooltip( "Where it is tied on." )] public Vector3 at;
    public float length , width;
    public Color colour , end;
}

// One bird made only of whole crystals , each one stretched into place. A light version for crowds and a heavy one for close up.
// Same bones , same wingbeats , same landings as the species of the same name: only what is drawn changes.
// Change a number while the game runs and every bird of that kind changes.
[CreateAssetMenu( fileName = "BirdCrystals" , menuName = "Prey/Bird Crystals" , order = 4 )]
public class BirdCrystalsSO : ScriptableObject
{
    [Tooltip( "The material of the big crystal in its middle: any of your FantasyCrystals ones." )]
    public Material gem;
    [Tooltip( "A colour that shows where the light slides over it." )] public Color sheen = Color.black;
    [Range( 0 , 1 )] [Tooltip( "How hard the sun glints on it. Low for dark birds." )] public float glint = 1;
    [Range( 0 , 1 )] [Tooltip( "How far you see through the wings." )] public float glass = 0;
    [Tooltip( "The light version has no legs: how much lower it sits." )] public float sitLower = 0;

    [Header( "Wings somewhere else than on the ordinary body ( penguins )" )]
    public bool  ownShoulder = false;
    public float shoulderOut , shoulderUp , shutAngle , shutWrap , shutClose;

    public List<CrystalPiece> light  = new List<CrystalPiece>();
    public List<CrystalPiece> heavy  = new List<CrystalPiece>();
    public List<CrystalTrail> trails = new List<CrystalTrail>();

    [System.NonSerialized] public int version;
    private void OnValidate() { version++; }
}
