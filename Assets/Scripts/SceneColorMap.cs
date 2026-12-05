using UnityEngine;

/*
    Which colour map this scene uses while you're editing it ( SampleColorMap, ColorMap.cginc ) : drop one in a scene
    and pick a scene's colours, or give it a colour map of your own. Without one, the open scene's colours come from its
    name ( God's scene list ), so a scene that isn't in that list ( a workspace ) wants one of these.
    Edit mode only : playing, God sets the colours of whichever scene you're in.
*/
public class SceneColorMap : MonoBehaviour
{
    // God's SceneController order ( the rows of GlobalColorMap )
    public enum Colors
    {
        TheEther , TutorialIsland , MountainIsland , CanyonIsland , DesertIsland , TreeIsland , IslandIsland ,
        CaveIsland , ValleyIsland , ValhallaIsland , WholeIsland , Activities , EmptyScene
    }

    [Tooltip( "Whose colours ( a row of the global colour map )" )]
    public Colors colors = Colors.TheEther;

    [Tooltip( "Or a colour map of your own ( bright on the left, dark on the right ) : used instead of the row" )]
    public Texture customColorMap;

    // just added : the colours of the scene it's in, if it's one of the game's ( not the Ether's by default )
    void Reset()
    {
        if ( System.Enum.TryParse( gameObject.scene.name , true , out Colors c ) ) colors = c;
    }
}
