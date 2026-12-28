using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

/*

    Little dropdowns right of the play button :

        [colours Canyon Island] [Start: Portal v] [Reset] [Scene: Use Game State v] [Tutorial: Use Game State v] [Audio: All Audio v]

    Start  - where the bird starts on play (Default / Portal / Scene Camera)
    Reset  - while playing, put the bird back at that start
    Scene  - Use Game State, or pick a scene : on play we start there, while playing we go there now
    Tutorial - the loaded island's ability tutorial : as saved, Learned (skip it, ability on)
               or Not Learned (play it again). Applied whenever an island hard loads.
    Audio    - All Audio / Effects Only (music muted) / No Audio, in play mode, switches straight away
    Colours  - the colour map the shaders are using right now ( SampleColorMap : the scene's row of GlobalColorMap,
               or a SceneColorMap's own ), and whose it is. Click : select the texture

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
    static ToolbarMenu   audioMenu;
    static ToolbarButton resetButton;

    static VisualElement colorMapBox;
    static VisualElement colorMapSwatch;
    static Label         colorMapLabel;
    static RenderTexture colorMapStrip;
    static Texture       shownMap;
    static float         shownRow = -1;
    static double        nextColorMapCheck;

    static readonly string[] spawnNames = { "Default" , "Portal" , "Scene Camera" };
    static readonly string[] tutorialNames = { "Use Game State" , "Learned" , "Not Learned" };

    // in EditorStart.AudioMode order ( All , EffectsOnly , None ), menu shows them the other way round
    static readonly string[] audioNames = { "All Audio" , "Effects Only" , "No Audio" };

    // a clip in one of these counts as music ( Effects Only mutes it )
    static readonly string[] musicFolders =
    {
        "Assets/Audio/FullTracks/" , "Assets/Audio/full songs/" , "Assets/Audio/sections/" ,
        "Assets/Audio/TutorialLevelStems_wip1/" , "Assets/Audio/Tutorial_Stems_Seperated_By_Loop_WIP1/" ,
        "Assets/Audio/baseAmbientTutorialBackground" ,
    };


    static StartToolbar()
    {
        EditorApplication.update += TryAttach;
        EditorApplication.update += ApplyAudio;
        EditorApplication.update += UpdateColorMap;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        UnityEditor.SceneManagement.EditorSceneManager.sceneOpened += ( _ , _ ) => Refresh();
        SceneView.duringSceneGui += RememberSceneCamera;
    }

    // Start at Scene Camera : where the Scene view camera is, kept for when the Scene view's closed ( edit mode, as it moves )
    static Vector3 rememberedCamera = new( float.NaN , 0 , 0 );

    static void RememberSceneCamera( SceneView view )
    {
        if ( Application.isPlaying || view == null || view.camera == null ) return;

        Vector3 p = view.camera.transform.position;
        if ( p == rememberedCamera ) return;

        rememberedCamera = p;
        EditorStart.RememberSceneCamera( p );
    }


    static void OnPlayModeChanged( PlayModeStateChange state )
    {
        // back to normal once play stops
        if ( state == PlayModeStateChange.ExitingPlayMode ) {
            if ( listenerSilenced ) {
                AudioListener.volume = 1;
                listenerSilenced = false;
            }

            mutedMusic.Clear();
        }

        // Start at Scene Camera : where it is right as play starts
        if ( state == PlayModeStateChange.ExitingEditMode ) {
            var view = EditorStart.OpenSceneView();
            if ( view != null ) EditorStart.RememberSceneCamera( view.camera.transform.position );
        }

        // "Open Scene" : remember which island is open now, before play unloads it
        if ( state == PlayModeStateChange.ExitingEditMode && EditorStart.scene == EditorStart.OpenScene ) {
            EditorStart.openSceneID = FindOpenSceneID();

            if ( EditorStart.openSceneID < 0 ) {
                Debug.Log( "[StartToolbar] Scene: Open Scene, but no island scene is open : using the game state" );
            }
        }

        Refresh();
    }


    // the open scene that's one of the game's scenes ( enum names are the scene name, or Label_SceneName )
    static int FindOpenSceneID()
    {
        for ( int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++ ) {
            var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt( i );

            if ( !s.isLoaded ) {
                continue;
            }

            foreach (GameStatePreset.GameScene gs in Enum.GetValues( typeof( GameStatePreset.GameScene ) )) {
                string n = gs.ToString();

                if ( n == s.name || n.EndsWith( "_" + s.name ) || string.Equals( n , s.name.Replace( " " , "" ) , StringComparison.OrdinalIgnoreCase ) ) {
                    return (int)gs;
                }
            }
        }

        return -1;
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
                                     _ => EditorStart.scene == -1 ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal );
        sceneMenu.menu.AppendAction( "Open Scene" , _ => PickScene( EditorStart.OpenScene ) ,
                                     _ => EditorStart.scene == EditorStart.OpenScene ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal );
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

        audioMenu = new ToolbarMenu { tooltip = "What you hear in play mode. Changes straight away while playing" };

        for ( int i = audioNames.Length - 1; i >= 0; i-- ) {
            var a = (EditorStart.AudioMode)i;
            audioMenu.menu.AppendAction( audioNames[i] , _ => PickAudio( a ) ,
                                         _ => EditorStart.audioMode == a ? DropdownMenuAction.Status.Checked : DropdownMenuAction.Status.Normal );
        }

        // the colour map in use : its colours + whose
        colorMapBox = new VisualElement { tooltip = "The colour map the shaders are using now. Click : pick whose colours to look at" };
        colorMapBox.style.flexDirection = FlexDirection.Row;
        colorMapBox.style.alignItems = Align.Center;
        colorMapBox.style.marginRight = 6;

        colorMapSwatch = new VisualElement();
        colorMapSwatch.style.width = 64;
        colorMapSwatch.style.height = 12;
        colorMapSwatch.style.borderTopWidth = colorMapSwatch.style.borderBottomWidth = 1;
        colorMapSwatch.style.borderLeftWidth = colorMapSwatch.style.borderRightWidth = 1;
        colorMapSwatch.style.borderTopColor = colorMapSwatch.style.borderBottomColor = new Color( 0 , 0 , 0 , .6f );
        colorMapSwatch.style.borderLeftColor = colorMapSwatch.style.borderRightColor = new Color( 0 , 0 , 0 , .6f );

        colorMapLabel = new Label();
        colorMapLabel.style.marginLeft = 4;
        colorMapLabel.style.unityTextAlign = TextAnchor.MiddleLeft;

        colorMapBox.Add( colorMapSwatch );
        colorMapBox.Add( colorMapLabel );
        colorMapBox.RegisterCallback<MouseDownEvent>( _ => ColorMapMenu() );

        shownMap = null;
        shownRow = -1;

        box.Add( colorMapBox );
        box.Add( spawnMenu );
        box.Add( resetButton );
        box.Add( sceneMenu );
        box.Add( tutorialMenu );
        box.Add( audioMenu );
    }


    /*
        Colours : the shaders' global colour map + row ( God sets them playing, ColorMapTools in edit mode ), drawn into a
        little strip ( the map isn't readable, so a blit of the row the shaders sample )
    */

    static void UpdateColorMap()
    {
        if ( colorMapSwatch == null || EditorApplication.timeSinceStartup < nextColorMapCheck ) {
            return;
        }

        nextColorMapCheck = EditorApplication.timeSinceStartup + .25;

        var map = Shader.GetGlobalTexture( "_GlobalColorMap" );
        float row = Shader.GetGlobalFloat( "_ColorMapRow" );

        if ( map == shownMap && row == shownRow ) {
            return;
        }

        shownMap = map;
        shownRow = row;

        if ( map == null ) {
            colorMapSwatch.style.backgroundImage = StyleKeyword.None;
            colorMapLabel.text = "No colour map";
            return;
        }

        if ( colorMapStrip == null ) {
            colorMapStrip = new RenderTexture( 128 , 1 , 0 ) { hideFlags = HideFlags.HideAndDontSave };
        }

        // ( just the row : every line of the strip from v = ( row + .5 ) / 16, as SampleColorMap reads it )
        Graphics.Blit( map , colorMapStrip , new Vector2( 1 , 0 ) , new Vector2( 0 , ( row + .5f ) / 16 ) );
        colorMapSwatch.style.backgroundImage = Background.FromRenderTexture( colorMapStrip );
        colorMapSwatch.MarkDirtyRepaint();

        bool global = map.name == "GlobalColorMap";
        var scenes = ColorMapTools.Scenes();
        int r = Mathf.RoundToInt( row );

        colorMapLabel.text = !global ? map.name
                           : r >= 0 && r < scenes.Length ? ObjectNames.NicifyVariableName( scenes[r] )
                           : "Row " + r;
        if ( ColorMapTools.Override >= 0 ) colorMapLabel.text += " ( picked )";
    }


    // Auto ( the open scene's, playing the scene you're in ), or any scene's colours, held till you pick Auto again
    static void ColorMapMenu()
    {
        var menu = new GenericMenu();
        int picked = ColorMapTools.Override;

        menu.AddItem( new GUIContent( "Auto ( the scene's own )" ) , picked < 0 , () => PickColorMap( -1 ) );
        menu.AddSeparator( "" );

        var scenes = ColorMapTools.Scenes();
        for ( int i = 0; i < scenes.Length && i < 16; i++ ) {
            int row = i;
            menu.AddItem( new GUIContent( ObjectNames.NicifyVariableName( scenes[i] ) ) , picked == row , () => PickColorMap( row ) );
        }

        menu.AddSeparator( "" );
        menu.AddItem( new GUIContent( "Select Texture" ) , false , () => {
            if ( shownMap == null ) return;
            Selection.activeObject = shownMap;
            EditorGUIUtility.PingObject( shownMap );
        } );

        menu.DropDown( colorMapBox.worldBound );
    }

    static void PickColorMap( int row )
    {
        ColorMapTools.Override = row;
        nextColorMapCheck = 0; // ( show it now, label too )
        shownRow = -2;
    }


    static void PickAudio( EditorStart.AudioMode a )
    {
        EditorStart.audioMode = a;
        ApplyAudio();
        Refresh();
    }


    /*
        Audio : No Audio holds the listener at 0 ( cutscenes set it too, so it's re-applied ),
        Effects Only mutes every source playing a music clip. Only undoes what it did itself.
    */

    static bool                    listenerSilenced;
    static readonly HashSet<AudioSource> mutedMusic = new();
    static readonly Dictionary<AudioClip , bool> isMusicCache = new();

    static void ApplyAudio()
    {
        if ( !EditorApplication.isPlaying ) {
            return;
        }

        var mode = EditorStart.audioMode;

        if ( mode == EditorStart.AudioMode.None ) {
            AudioListener.volume = 0;
            listenerSilenced = true;
        } else if ( listenerSilenced ) {
            AudioListener.volume = 1;
            listenerSilenced = false;
        }

        bool muteMusic = mode == EditorStart.AudioMode.EffectsOnly;

        foreach (var src in UnityEngine.Object.FindObjectsByType<AudioSource>( FindObjectsSortMode.None )) {
            bool want = muteMusic && IsMusic( src.clip );

            if ( want && !src.mute ) {
                src.mute = true;
                mutedMusic.Add( src );
            } else if ( !want && mutedMusic.Remove( src ) ) {
                src.mute = false;
            }
        }

        mutedMusic.RemoveWhere( s => s == null );
    }

    static bool IsMusic( AudioClip clip )
    {
        if ( clip == null ) {
            return false;
        }

        if ( !isMusicCache.TryGetValue( clip , out bool music ) ) {
            string path = AssetDatabase.GetAssetPath( clip );
            music = musicFolders.Any( f => path.StartsWith( f ) );
            isMusicCache[clip] = music;
        }

        return music;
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
        sceneMenu.text = "Scene: " + SceneLabel();
        tutorialMenu.text = "Tutorial: " + tutorialNames[(int)EditorStart.tutorial];
        audioMenu.text = "Audio: " + audioNames[(int)EditorStart.audioMode];
        resetButton.SetEnabled( EditorApplication.isPlaying );
    }


    static string SceneLabel()
    {
        if ( EditorStart.scene == EditorStart.OpenScene ) {
            // while playing the open islands are gone, so show the one remembered at play
            int id = Application.isPlaying ? EditorStart.openSceneID : FindOpenSceneID();
            return "Open Scene" + ( id >= 0 ? " (" + SceneName( id ) + ")" : "" );
        }

        return EditorStart.scene < 0 ? "Use Game State" : SceneName( EditorStart.scene );
    }


    static string SceneName( int id ) => ObjectNames.NicifyVariableName( ( (GameStatePreset.GameScene)id ).ToString() );
}
