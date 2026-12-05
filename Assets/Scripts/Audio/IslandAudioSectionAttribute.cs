using UnityEngine;

// put on a string to pick one of the island's IslandAudio sections from a dropdown
// ( the drawer is in Assets/Editor/IslandAudioSectionDrawer.cs )
public class IslandAudioSectionAttribute : PropertyAttribute
{
    public string defaultLabel; // what the empty choice is called

    public IslandAudioSectionAttribute( string defaultLabel = "Default" )
    {
        this.defaultLabel = defaultLabel;
    }
}
