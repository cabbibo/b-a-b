using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

/*

    [Sound on Select] right of the play button ( green while on , kept between sessions ).

    On : in edit mode , selecting an audio clip plays it. Selecting another plays that one instead ,
    selecting anything else ( or nothing ) stops it.

    Plays through Unity's own clip preview ( UnityEditor.AudioUtil , what the inspector's play button uses ) ,
    and hooks into the toolbar by reflection like ScreenshotToolbar.

*/
[InitializeOnLoad]
public static class SoundOnSelectToolbar
{
    static readonly Type toolbarType = typeof( Editor ).Assembly.GetType( "UnityEditor.Toolbar" );
    static readonly Type audioUtil   = typeof( Editor ).Assembly.GetType( "UnityEditor.AudioUtil" );

    static VisualElement box;
    static ToolbarButton button;
    static AudioClip     playing;

    static bool on
    {
        get => EditorPrefs.GetBool( "SoundOnSelect.On" , false );
        set => EditorPrefs.SetBool( "SoundOnSelect.On" , value );
    }


    static SoundOnSelectToolbar()
    {
        EditorApplication.update += TryAttach;
        Selection.selectionChanged += OnSelection;
        EditorApplication.playModeStateChanged += _ => Stop();
    }


    // The toolbar isn't there straight away ( and gets rebuilt on layout changes ) , so keep checking
    static void TryAttach()
    {
        if ( box != null && box.panel != null ) return;

        var toolbars = Resources.FindObjectsOfTypeAll( toolbarType );
        if ( toolbars.Length == 0 ) return;

        var rootField = toolbarType.GetField( "m_Root" , BindingFlags.NonPublic | BindingFlags.Instance );
        var root      = rootField?.GetValue( toolbars[0] ) as VisualElement;
        var zone      = root?.Q( "ToolbarZoneRightAlign" );
        if ( zone == null ) return;

        box = new VisualElement();
        box.style.flexDirection = FlexDirection.Row;
        box.style.marginLeft    = 8;

        button = new ToolbarButton( Toggle ) {
            text    = "Sound on Select" ,
            tooltip = "Edit mode : selecting an audio clip plays it , selecting something else stops it"
        };
        box.Add( button );
        Refresh();

        zone.Insert( 0 , box );
    }


    static void Toggle()
    {
        on = !on;
        if ( on ) OnSelection(); else Stop();
        Refresh();
    }

    static void Refresh()
    {
        if ( button == null ) return;
        button.style.backgroundColor = on ? new Color( .2f , .55f , .25f ) : StyleKeyword.Null;
    }


    static void OnSelection()
    {
        if ( !on || EditorApplication.isPlayingOrWillChangePlaymode ) return;

        var clip = Selection.activeObject as AudioClip;
        if ( clip != null && clip == playing ) return;

        Stop();
        if ( clip == null ) return;

        audioUtil?.GetMethod( "PlayPreviewClip" , BindingFlags.Static | BindingFlags.Public , null ,
                              new[] { typeof( AudioClip ) , typeof( int ) , typeof( bool ) } , null )
                  ?.Invoke( null , new object[] { clip , 0 , false } );
        playing = clip;
    }

    static void Stop()
    {
        audioUtil?.GetMethod( "StopAllPreviewClips" , BindingFlags.Static | BindingFlags.Public )?.Invoke( null , null );
        playing = null;
    }
}
