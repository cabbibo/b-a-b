using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

/*

    Little dropdowns right of the play button :

        [Start: Portal v] [Reset] [Scene: Use Game State v] [Tutorial: Use Game State v]

    Start  - where the bird starts on play (Default / Portal / Scene Camera)
    Reset  - while playing, put the bird back at that start
    Scene  - Use Game State, or pick a scene : on play we start there, while playing we go there now
    Tutorial - the loaded island's ability tutorial : as saved, Learned (skip it, ability on)
               or Not Learned (play it again). Applied whenever an island hard loads.

    The choices live in EditorStart (Assets/Scripts/EditorStart.cs), which the game reads.

    Unity 2022 has no toolbar API, so this hooks into the toolbar's UI by reflection.

*/
[InitializeOnLoad]
public static class StartToolbar
{
    static readonly Type toolbarType = typeof( Editor ).Assembly.GetType( "UnityEditor.Toolbar" );

    static VisualElement box;
    static ToolbarMenu   spawnMenu;
    static ToolbarMenu   sceneMenu;
    static ToolbarMenu   tutorialMenu;
    static ToolbarButton resetButton;

    static readonly string[] spawnNames = { "Default" , "Portal" , "Scene Camera" };
    static readonly string[] tutorialNames = { "Use Game State" , "Learned" , "Not Learned" };


    static StartToolbar()
    {
        EditorApplication.update += TryAttach;
        EditorApplication.playModeStateChanged += _ => Refresh();
    }


    // The toolbar isn't there straight away (and gets rebuilt on layout changes), so keep checking
    static void TryAttach()
    {
        if ( box != null && box.panel != null ) {
            return;
        }

        var toolbars = Resources.FindObjectsOfTypeAll( toolbarType );

        if ( toolbars.Length == 0 ) {
            return;
        }

        var rootField = toolbarType.GetField( "m_Root" , BindingFlags.NonPublic | BindingFlags.Instance );
        var root = rootField?.GetValue( toolbars[0] ) as VisualElement;
        var zone = root?.Q( "ToolbarZoneRightAlign" );

        if ( zone == null ) {
            return;
        }

        Build();
        zone.Insert( 0 , box );
        Refresh();
    }


    static void Build()
    {
        box = new VisualElement();
        box.style.flexDirection = FlexDirection.Row;
        box.style.marginLeft = 8;

        spawnMenu = new ToolbarMenu();

        for ( int i = 0; i < spawnNames.Length; i++ ) {
            var s = (EditorStart.Spawn)i;
            spawnMenu.menu.AppendAction( "Start at " + spawnNames[i] , _ => PickSpawn( s ) ,
                                         _ => EditorStart.spawn == s ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal );
        }

        resetButton = new ToolbarButton( EditorStart.ResetBird ) { text = "Reset" , tooltip = "Put the bird back at the start (play mode)" };

        sceneMenu = new ToolbarMenu();
        sceneMenu.menu.AppendAction( "Use Game State" , _ => PickScene( -1 ) ,
                                     _ => EditorStart.scene < 0 ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal );
        sceneMenu.menu.AppendSeparator();

        // GameStatePreset.GameScene matches SceneController.scenes on the God prefab
        foreach (GameStatePreset.GameScene gs in Enum.GetValues( typeof( GameStatePreset.GameScene ) )) {
            int id = (int)gs;
            sceneMenu.menu.AppendAction( SceneName( id ) , _ => PickScene( id ) ,
                                         _ => EditorStart.scene == id ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal );
        }

        tutorialMenu = new ToolbarMenu { tooltip = "The loaded island's ability tutorial. Applied when an island loads (press play, or pick a scene)" };

        for ( int i = 0; i < tutorialNames.Length; i++ ) {
            var t = (EditorStart.Tutorial)i;
            tutorialMenu.menu.AppendAction( tutorialNames[i] , _ => PickTutorial( t ) ,
                                            _ => EditorStart.tutorial == t ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal );
        }

        box.Add( spawnMenu );
        box.Add( resetButton );
        box.Add( sceneMenu );
        box.Add( tutorialMenu );
    }


    static void PickSpawn( EditorStart.Spawn s )
    {
        EditorStart.spawn = s;
        Refresh();
    }


    static void PickTutorial( EditorStart.Tutorial t )
    {
        EditorStart.tutorial = t;
        Refresh();
    }


    static void PickScene( int id )
    {
        EditorStart.scene = id;

        if ( Application.isPlaying ) {
            EditorStart.GoToScene( id );
        }

        Refresh();
    }


    static void Refresh()
    {
        if ( box == null ) {
            return;
        }

        spawnMenu.text = "Start: " + spawnNames[(int)EditorStart.spawn];
        sceneMenu.text = "Scene: " + ( EditorStart.scene < 0 ? "Use Game State" : SceneName( EditorStart.scene ) );
        tutorialMenu.text = "Tutorial: " + tutorialNames[(int)EditorStart.tutorial];
        resetButton.SetEnabled( EditorApplication.isPlaying );
    }


    static string SceneName( int id ) => ObjectNames.NicifyVariableName( ( (GameStatePreset.GameScene)id ).ToString() );
}
