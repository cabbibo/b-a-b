/*

    Anything that keeps a saved state across play sessions ( shards, crystal fillers, activities, crystal drops ).
    Each one keeps its own save format, this is only so the scene-wide tools
    ( Wren > Scene State > Reset / Complete, IslandStateController ) can treat them all the same.

*/
public interface IPersistentState
{
    // back to fresh, as if never touched, and saved that way
    void ResetSavedState();

    // as if the player finished it, and saved that way
    void CompleteSavedState();

    // somewhere in between, and saved that way ( IslandStateController's Random State ). Anything that doesn't know
    // a halfway of its own is either fresh or finished
    void RandomizeSavedState( System.Random random )
    {
        if ( random.NextDouble() < .5 ) ResetSavedState();
        else CompleteSavedState();
    }
}
