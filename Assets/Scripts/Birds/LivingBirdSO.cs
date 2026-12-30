using UnityEngine;

namespace LivingBirds
{
// One kind of living bird: a body to wear , and the numbers that say what it wants and how it plays with you.
//
// To make a new one: click a bird that's close , press "Make another like this" , change a few numbers.
// They can all be changed while the game runs.
[CreateAssetMenu( fileName = "LivingBird" , menuName = "Prey/Living Bird" , order = 4 )]
public class LivingBirdSO : ScriptableObject
{
    [Tooltip( "What it looks like and how it flaps." )]
    public BirdSpeciesSO body;

    public BirdKind kind = new BirdKind();

    [Tooltip( "The crystal bird that lives in its place. Empty = the one that behaves most like it." )]
    public CrystalBirds.CrystalBirdSO crystal;

    [Header( "What you get" )]
    [Tooltip( "Crystals for catching it." )]
    public int crystals = 50;
    [Tooltip( "... and for letting it lead you home instead: tire it out, then stay with it until it lands." )]
    public int crystalsForFollowingHome = 150;
    [Range( 0f , 1f )] public float crystalType = .5f;
    [Tooltip( "How much it fills you up." )]
    public float fullness = 0f;
}
}
