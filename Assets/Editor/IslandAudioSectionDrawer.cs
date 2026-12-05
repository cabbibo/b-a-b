using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// dropdown of the section names on the IslandAudio in the same scene, first choice = empty ( default )
[CustomPropertyDrawer( typeof(IslandAudioSectionAttribute) )]
public class IslandAudioSectionDrawer : PropertyDrawer
{
    public override void OnGUI( Rect position , SerializedProperty property , GUIContent label )
    {
        if ( property.propertyType != SerializedPropertyType.String ) {
            EditorGUI.PropertyField( position , property , label );
            return;
        }

        var attr  = (IslandAudioSectionAttribute)attribute;
        var audio = FindIslandAudio( property.serializedObject.targetObject as Component );

        // no IslandAudio to read names from : just type it
        if ( audio == null || audio.sections == null ) {
            EditorGUI.PropertyField( position , property , label );
            return;
        }

        var names = new List<string> { attr.defaultLabel };
        foreach (var s in audio.sections) names.Add( s.name );

        int index = string.IsNullOrEmpty( property.stringValue ) ? 0 : names.IndexOf( property.stringValue , 1 );

        // picked a name that isn't there anymore : keep it, but show it as missing
        if ( index < 0 ) {
            names.Add( property.stringValue + " ( missing )" );
            index = names.Count - 1;
        }

        EditorGUI.BeginProperty( position , label , property );
        int picked = EditorGUI.Popup( position , label.text , index , names.ToArray() );
        if ( picked != index ) {
            property.stringValue = picked == 0 ? "" : names[picked];
        }
        EditorGUI.EndProperty();
    }

    static IslandAudio FindIslandAudio( Component c )
    {
        if ( c == null ) return null;

        foreach (var root in c.gameObject.scene.GetRootGameObjects()) {
            var audio = root.GetComponentInChildren<IslandAudio>( true );
            if ( audio != null ) return audio;
        }

        return null;
    }
}
