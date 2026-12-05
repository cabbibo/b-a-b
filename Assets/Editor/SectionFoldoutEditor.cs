using System.Reflection;
using EasyButtons.Editor;
using UnityEditor;
using UnityEngine;

/*
    Draws a component's fields in foldouts, one per [Section( "..." )] ( so you only see the parts you're working on ),
    each remembering if it's open. Fields before the first section are always shown. Its EasyButtons buttons underneath.
*/
public abstract class SectionFoldoutEditor : Editor
{
    ButtonsDrawer buttons;

    protected virtual void OnEnable()
    {
        buttons = new ButtonsDrawer( target );
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        var type = target.GetType();
        var it = serializedObject.GetIterator();
        it.NextVisible( true );

        // its script ( greyed out, like Unity's own )
        using ( new EditorGUI.DisabledScope( true ) ) EditorGUILayout.PropertyField( it );

        bool open = true;

        while ( it.NextVisible( false ) ) {
            var section = FieldOf( type , it.name )?.GetCustomAttribute<SectionAttribute>();

            if ( section != null ) {
                string key = "SectionFoldout." + type.Name + "." + section.name;
                bool was = EditorPrefs.GetBool( key , false );

                EditorGUILayout.Space( 2 );
                open = EditorGUILayout.Foldout( was , section.name , true , EditorStyles.foldoutHeader );
                if ( open != was ) EditorPrefs.SetBool( key , open );
            }

            if ( open ) EditorGUILayout.PropertyField( it , true );
        }

        serializedObject.ApplyModifiedProperties();

        buttons?.DrawButtons( targets );
    }

    // the field, wherever it's declared up the class tree
    static FieldInfo FieldOf( System.Type type , string name )
    {
        for ( var t = type; t != null; t = t.BaseType ) {
            var f = t.GetField( name , BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly );
            if ( f != null ) return f;
        }

        return null;
    }
}

[CustomEditor( typeof(CrystalDrop) ), CanEditMultipleObjects]
public class CrystalDropEditor : SectionFoldoutEditor { }

[CustomEditor( typeof(CrystalDropPreset) ), CanEditMultipleObjects]
public class CrystalDropPresetEditor : SectionFoldoutEditor { }

[CustomEditor( typeof(CrystalDropGeneratorPreset) ), CanEditMultipleObjects]
public class CrystalDropGeneratorPresetEditor : SectionFoldoutEditor { }

[CustomEditor( typeof(CrystalDropLook) ), CanEditMultipleObjects]
public class CrystalDropLookEditor : SectionFoldoutEditor { }
