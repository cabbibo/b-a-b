using UnityEngine;
using WrenUtils;

/*

    One island's ability tutorial. Hook Initialize up to the island Scene's OnLoadEvent (the
    "Bird Island > State > Add Ability Tutorial To Open Island" menu does all of this for you).

    On load : the island gives you its ability, then if you haven't learned it yet the
    AbilityTutorial starts. When it finishes, the ability is saved as learned.

*/
public class IslandTutorialStateManager : TutorialStateManager
{
    public AbilityTutorial tutorial;

    [Tooltip( "Teleport the bird to the tutorial's Start Position when it begins (off : it starts wherever you are)" )]
    public bool jumpToStartPosition;


    public override void Initialize()
    {
        if ( tutorial == null ) {
            Debug.LogWarning( $"[IslandTutorialStateManager] '{name}' has no tutorial set" , this );
            return;
        }

        var canDo = God.state.wrenCanDo;

        // being on the island is what gives you its ability
        canDo.SetCan( tutorial.ability , true );

        tutorial.stateManager = this;
        tutorial.CheckState();

        if ( canDo.HasLearned( tutorial.ability ) == false ) {
            if ( jumpToStartPosition && tutorial.startPosition != null ) {
                tutorial.JumpStartTutorial();
            } else {
                tutorial.StartTutorial();
            }
        }

        God.state.UpdateState();
    }


    public override void OnTutorialEnd( TutorialCoroutine t )
    {
        God.state.wrenCanDo.SetLearned( tutorial.ability , true );
        God.state.UpdateState();
    }
}
