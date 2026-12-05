using UnityEngine;

/*
    A crystal drop's look, to share : its colours, shader settings and every material it uses ( the ring's crystals, the
    completed rings, the cut crystals - central arms, cover, point crystals - the point spheres, the arm lines, the
    curves and the logo ). Goes in a CrystalDrop's Look slot ( its Look section becomes these then ; Save To Preset there
    puts them back here ). Edit it and every CrystalDrop using it takes it again. Empty material = leave that one as it is
*/
[CreateAssetMenu( menuName = "Wren/Crystal Drop Look" , fileName = "New Crystal Drop Look" )]
public class CrystalDropLook : ScriptableObject
{
    public CrystalDropLookSettings settings = new();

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
            if ( d.EffectiveLook == this ) d.TakeLook();
        }
    }
}
