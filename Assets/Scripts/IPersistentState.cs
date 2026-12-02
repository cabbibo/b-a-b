/*

    Anything that keeps a saved state across play sessions ( shards, crystal fillers, activities ).
    Each one keeps its own save format, this is only so the scene-wide tools
    ( Wren > Scene State > Reset / Complete ) can treat them all the same.

*/
public interface IPersistentState
{
    // back to fresh, as if never touched, and saved that way
    void ResetSavedState();

    // as if the player finished it, and saved that way
    void CompleteSavedState();
}
