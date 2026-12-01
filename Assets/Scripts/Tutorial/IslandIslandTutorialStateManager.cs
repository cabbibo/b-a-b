using UnityEngine;

// The Lighthouse (IslandIsland) tutorial manager : an IslandTutorialStateManager whose tutorial
// is the scene's existing magnetizeTutorial reference.
public class IslandIslandTutorialStateManager : IslandTutorialStateManager
{
    public MagnetizeTutorial magnetizeTutorial;

    public override void Initialize()
    {
        if ( tutorial == null ) {
            tutorial = magnetizeTutorial;
        }

        // the scene saved this as Take Off (MagnetizeTutorial only fixes it in Awake, which
        // hasn't run if its object starts off)
        if ( tutorial != null ) {
            tutorial.ability = WrenCanDo.Ability.Magnetize;
        }

        base.Initialize();
    }
}
