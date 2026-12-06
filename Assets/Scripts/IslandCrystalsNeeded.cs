using UnityEngine;

/*
    How many crystals each island needs to be complete ( FullState.crystalsNeededForIslandCompletion ), as each island's
    portal Crystal Drop says ( its Island Crystals To Complete, written here whenever it's edited ). Read by FullState
    when it loads, so the Ether knows every island's, even ones not loaded yet. 0 = not set : God's own value stays.

    Resources/IslandCrystalsNeeded ( made by the first Crystal Drop that writes to it )
*/
public class IslandCrystalsNeeded : ScriptableObject
{
    public const string ResourcePath = "IslandCrystalsNeeded";

    public int[] needed = new int[0];

    public static IslandCrystalsNeeded Load() => Resources.Load<IslandCrystalsNeeded>( ResourcePath );

    // its value onto the game state's, where it's set
    public void ApplyTo( int[] target )
    {
        if ( target == null ) return;
        for ( int i = 0; i < needed.Length && i < target.Length; i++ ) {
            if ( needed[i] > 0 ) target[i] = needed[i];
        }
    }

#if UNITY_EDITOR
    // an island's count ( the asset made if there isn't one yet ). Edit mode
    public static void Write( int island , int count )
    {
        if ( island < 0 || count <= 0 ) return;

        var asset = Load();
        if ( asset == null ) {
            asset = CreateInstance<IslandCrystalsNeeded>();
            UnityEditor.AssetDatabase.CreateAsset( asset , "Assets/Resources/" + ResourcePath + ".asset" );
        }

        if ( asset.needed.Length <= island ) System.Array.Resize( ref asset.needed , island + 1 );
        if ( asset.needed[island] == count ) return;

        UnityEditor.Undo.RecordObject( asset , "Island Crystals To Complete" );
        asset.needed[island] = count;
        UnityEditor.EditorUtility.SetDirty( asset );
        UnityEditor.AssetDatabase.SaveAssetIfDirty( asset );
    }
#endif
}
