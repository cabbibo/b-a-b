using System;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;

/*

    Full Screen : pops a borderless Game view out over the whole monitor Unity is on ( taskbar too ).
    Toolbar button left of Perf , or F1 ( Bird Island / Full Screen Game View ). Again to close.

    Note : while it's open the docked Game view still renders too , so frame times read a bit worse
    than a build. Close / hide the docked Game view tab when you're measuring.

*/
public static class FullscreenGameView
{
    static readonly Type gameViewType = typeof( Editor ).Assembly.GetType( "UnityEditor.GameView" );
    static EditorWindow window;

    public static bool isOpen => Find() != null;

    // after a script reload our reference is gone , so find it again by where it sits
    static EditorWindow Find()
    {
        if ( window != null ) {
            return window;
        }

        Rect full = MonitorRect();
        foreach (EditorWindow w in Resources.FindObjectsOfTypeAll( gameViewType )) {
            if ( w.position == full ) {
                window = w;
            }
        }

        return window;
    }

    [MenuItem( "Bird Island/Perf/Full Screen Game View _F1" )]
    public static void Toggle()
    {
        if ( Find() != null ) {
            window.Close();
            window = null;
            return;
        }

        window = (EditorWindow)ScriptableObject.CreateInstance( gameViewType );

        // no toolbar strip , just the game
        gameViewType.GetProperty( "showToolbar" , BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic )?.SetValue( window , false );

        window.ShowPopup();
        window.position = MonitorRect();
        window.Focus();
    }


    // the monitor the main Unity window is on , in editor points
    static Rect MonitorRect()
    {
        Rect main = EditorGUIUtility.GetMainWindowPosition();
        float ppp = EditorGUIUtility.pixelsPerPoint;

#if UNITY_EDITOR_WIN
        var centre = new POINT { x = (int)( main.center.x * ppp ) , y = (int)( main.center.y * ppp ) };
        IntPtr monitor = MonitorFromPoint( centre , 2 ); // nearest
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if ( monitor != IntPtr.Zero && GetMonitorInfo( monitor , ref info ) ) {
            var r = info.rcMonitor;
            return new Rect( r.left / ppp , r.top / ppp , ( r.right - r.left ) / ppp , ( r.bottom - r.top ) / ppp );
        }
#endif

        var res = Screen.currentResolution;
        return new Rect( 0 , 0 , res.width / ppp , res.height / ppp );
    }


#if UNITY_EDITOR_WIN
    [StructLayout( LayoutKind.Sequential )]
    struct POINT
    {
        public int x , y;
    }

    [StructLayout( LayoutKind.Sequential )]
    struct RECT
    {
        public int left , top , right , bottom;
    }

    [StructLayout( LayoutKind.Sequential )]
    struct MONITORINFO
    {
        public int  cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport( "user32.dll" )]
    static extern IntPtr MonitorFromPoint( POINT pt , uint flags );

    [DllImport( "user32.dll" )]
    static extern bool GetMonitorInfo( IntPtr monitor , ref MONITORINFO info );
#endif
}
