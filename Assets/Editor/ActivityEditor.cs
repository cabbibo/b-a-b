using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;


[CustomEditor( typeof(Activity) )]
public class ActivityEditor : Editor
{
    public GameObject prefab;

    public override void OnInspectorGUI()
    {

        var activity = (Activity)target;


        if ( GUILayout.Button( " State Reset" ) ) {
            activity.ResetState();
        }

        if ( GUILayout.Button( "Full State Reset" ) ) {
            activity.FullStateReset();
        }

        if ( GUILayout.Button( "Save State" ) ) {
            activity.SaveState();
        }

        if ( GUILayout.Button( "Load State" ) ) {
            activity.LoadState();
        }

        if ( GUILayout.Button( new GUIContent( "Populate Slide Texts" , "Each of its slides its own text ( Prefabs/Slide Text ) , " +
                 "as its Text Target . Again : the ones made like this are made again , the current way" ) ) ) {
            int made = SlideTexts.Populate( activity );
            Debug.Log( "[Slide Texts] " + activity.name + " : " + made + " made" , activity );
        }

        // how long til it can be done again
        if ( Application.isPlaying && WrenUtils.God.state != null ) {
            string recomplete;

            if ( !activity.completed ) {
                recomplete = "Not completed yet";
            } else if ( !activity.canRecomplete ) {
                recomplete = "Done for good ( Can Recomplete is off )";
            } else if ( activity.CanRecompleteNow ) {
                recomplete = "Can recomplete now";
            } else {
                recomplete = "Can recomplete in " + Activity.FormatTime( activity.TimeTilRecomplete );
            }

            EditorGUILayout.HelpBox( recomplete , MessageType.Info );
        }


        DrawDefaultInspector();

    }

    // keep the recomplete countdown ticking
    public override bool RequiresConstantRepaint()
    {
        return Application.isPlaying;
    }
}