using System.Collections.Generic;
using UnityEngine;

// The Lighthouse (IslandIsland) magnetize tutorial : an AbilityTutorial locked to Magnetize.
// (Kept as its own class so the scene that already uses it keeps working.)
public class MagnetizeTutorial : AbilityTutorial
{
    // unused now, kept so the scene's saved references aren't lost
    public List<GameObject>                tutorialTargets;
    public ColorManagerForCenterConnection connectToCenter;

    void Awake()
    {
        ability = WrenCanDo.Ability.Magnetize;
    }

    void Reset()
    {
        ability = WrenCanDo.Ability.Magnetize;
    }
}
