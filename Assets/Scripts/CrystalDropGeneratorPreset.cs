using UnityEngine;

/*
    How a crystal drop builds itself, to share : goes in a CrystalDrop's Generator Preset slot ( its Generator settings
    become these then ; Save To Preset there puts them back here ). Edit it and every CrystalDrop using it takes it again.
    Each CrystalDrop keeps its own seed + central crystal override, and its materials + colours are its Look's
*/
[CreateAssetMenu( menuName = "Wren/Crystal Drop Generator Preset" , fileName = "New Crystal Drop Generator Preset" )]
public class CrystalDropGeneratorPreset : ScriptableObject
{
    public CrystalDropGeneratorSettings settings = new();

    // what it was when last seen : Unity calls OnValidate when it loads it too ( opening a scene / the project ), and that
    // mustn't push it over the changes made on the CrystalDrops using it - only a real edit to it does
    [System.NonSerialized] string lastSeen;

    // edited in the inspector : every CrystalDrop using it takes it again
    void OnValidate()
    {
#if UNITY_EDITOR
        string now = JsonUtility.ToJson( this );
        bool edited = lastSeen != null && now != lastSeen;
        lastSeen = now;
        if ( !edited ) return;

        UnityEditor.EditorApplication.delayCall -= ApplyToUsers;
        UnityEditor.EditorApplication.delayCall += ApplyToUsers;
#endif
    }

    void ApplyToUsers()
    {
        if ( this == null ) return;

        foreach (var d in FindObjectsOfType<CrystalDrop>( true )) {
            if ( d.generatorPreset == this ) d.ApplyPreset();
        }
    }
}
