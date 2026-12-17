#if BUILD_CAPTURE || UNITY_EDITOR
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using WrenUtils;

/*

    POST EDIT MENU. F9 while playing : the post processing the game is showing right now ( the PostParameters
    PostController.currentPostParameterRef points at , usually the scene's ScenePostSettings ) , a section per effect
    like its inspector , changed live.

    It changes a copy , never the asset : leave the scene ( or Revert ) and it's gone. When it looks right :

      Save To Unity Post Processing
          editor : straight into the asset
          build  : if the game is inside the Unity project ( Builds/SteamRelease/... ) the settings go to
                   <project>/PostEdits/<asset name>.json , and the editor puts them into the asset with that name
                   the next time Unity gets focus ( PostEditsImporter , the old values backed up in PostEdits/Applied )

    Numbers , toggles , colours , vectors and dropdowns are here. Textures , gradients and layer masks only in Unity
    ( and a save from a build leaves them as they are ).

    Always there in the editor ( play mode ) and in builds with BUILD_CAPTURE , next to F11 ( GameStateMenu ) and
    F12 ( BirdCapture ).

*/
public class PostEditMenu : MonoBehaviour
{
    bool           open;
    Vector2        scroll;
    CursorLockMode savedLock;
    bool           savedVisible;

    PostParameters source; // the asset
    PostParameters edit;   // our copy , what the game shows while we've changed it

    readonly HashSet<string>             openSections = new HashSet<string>();
    readonly Dictionary<string , Vector2> ranges      = new Dictionary<string , Vector2>();
    readonly Dictionary<string , string>  texts       = new Dictionary<string , string>();

    string status;
    float  statusUntil;

    static List<(SectionAttribute section , List<FieldInfo> fields)> layout;


    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.AfterSceneLoad )]
    static void Create()
    {
        var go = new GameObject( "Post Edit Menu" );
        DontDestroyOnLoad( go );
        go.AddComponent<PostEditMenu>();
    }


    void Update()
    {
        var kb = Keyboard.current;
        if ( kb != null && kb.f9Key.wasPressedThisFrame ) Toggle();
    }


    void Toggle()
    {
        open = !open;

        if ( open ) {
            savedLock        = Cursor.lockState;
            savedVisible     = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible   = true;
        } else {
            Cursor.lockState = savedLock;
            Cursor.visible   = savedVisible;
        }
    }


    void OnDestroy()
    {
        if ( edit != null ) Destroy( edit );
    }


    // ================================================================== the menu

    void OnGUI()
    {
        if ( !open ) return;

        float scale = Mathf.Max( 1f , Screen.height / 1080f );
        GUI.matrix = Matrix4x4.Scale( new Vector3( scale , scale , 1f ) );

        float sw = Screen.width / scale , sh = Screen.height / scale;
        float w  = 600f;

        GUILayout.BeginArea( new Rect( ( sw - w ) * .5f , 40f , w , Mathf.Min( 1000f , sh - 60f ) ) , "Post Processing  ( F9 closes )" , GUI.skin.window );

        var pc = God.instance != null ? God.postController : null;

        if ( pc == null || pc.currentPostParameterRef == null ) {
            GUILayout.Label( "No post processing yet" );
        } else {
            Follow( pc );
            DrawTop();
            scroll = GUILayout.BeginScrollView( scroll );
            DrawSections();
            GUILayout.EndScrollView();
        }

        GUILayout.EndArea();
        GUI.matrix = Matrix4x4.identity;
    }


    // the game switched post ( a new scene , a cut scene ... ) : edit that one now
    void Follow( PostController pc )
    {
        if ( pc.currentPostParameterRef == edit ) return;

        source = pc.currentPostParameterRef;
        if ( edit != null ) Destroy( edit );
        edit      = Instantiate( source );
        edit.name = source.name;
        ranges.Clear();
        texts.Clear();
    }


    void DrawTop()
    {
        GUILayout.Label( "Editing  " + source.name + ( ProjectRoot() == null ? "   ( no Unity project found , can't save )" : "" ) );

        GUILayout.BeginHorizontal();

        GUI.enabled = ProjectRoot() != null;
        if ( GUILayout.Button( "Save To Unity Post Processing" , GUILayout.Height( 30 ) ) ) Save();
        GUI.enabled = true;

        if ( GUILayout.Button( "Revert" , GUILayout.Height( 30 ) , GUILayout.Width( 90 ) ) ) {
            var pc = God.postController;
            Destroy( edit );
            edit = null;
            pc.SetPostParameters( source );
            Follow( pc );
        }

        GUILayout.EndHorizontal();

        if ( status != null && Time.unscaledTime < statusUntil ) GUILayout.Label( status );
    }


    void DrawSections()
    {
        bool   changed = false , sunChanged = false;
        string flip    = null; // a section opened / closed : after drawing , so this pass draws what it laid out

        foreach ( var (section , fields) in Layout() ) {
            GUILayout.BeginHorizontal();

            bool isOpen = openSections.Contains( section.name );
            if ( GUILayout.Button( ( isOpen ? "▼ " : "▶ " ) + section.name , GUI.skin.label ) ) flip = section.name;

            // the effect's on / off , on the header
            if ( section.toggle != null ) {
                var f  = typeof( PostParameters ).GetField( section.toggle );
                bool was = (bool)f.GetValue( edit );
                bool now = GUILayout.Toggle( was , "on" , GUILayout.Width( 50 ) );
                if ( now != was ) { f.SetValue( edit , now ); changed = true; }
            }

            GUILayout.EndHorizontal();

            if ( !isOpen ) continue;

            foreach ( var f in fields ) {
                if ( DrawField( f ) ) {
                    changed = true;
                    if ( section.toggle == null && section.name.StartsWith( "Sun" ) ) sunChanged = true;
                }
            }

            GUILayout.Space( 6 );
        }

        if ( flip != null && !openSections.Remove( flip ) ) openSections.Add( flip );

        // the game shows our copy ( the sun only when it's what changed : setting it puts the sun back to its start )
        if ( changed ) God.postController.SetPostParameters( edit , sunChanged );
    }


    // the fields , section by section , as declared ( the on / off bools at the top are the headers' )
    static List<(SectionAttribute , List<FieldInfo>)> Layout()
    {
        if ( layout != null ) return layout;

        layout = new List<(SectionAttribute , List<FieldInfo>)>();

        foreach ( var f in typeof( PostParameters ).GetFields( BindingFlags.Public | BindingFlags.Instance ) ) {
            var s = f.GetCustomAttribute<SectionAttribute>();
            if ( s != null ) layout.Add( (s , new List<FieldInfo>()) );
            if ( layout.Count == 0 || f.GetCustomAttribute<HideInInspector>() != null ) continue;
            layout[layout.Count - 1].Item2.Add( f );
        }

        return layout;
    }


    // ================================================================== a field

    bool DrawField( FieldInfo f )
    {
        object was   = f.GetValue( edit );
        object now   = was;
        string label = Nice( f.Name );
        var    range = f.GetCustomAttribute<RangeAttribute>();

        switch ( was ) {
            case float v:
                now = FloatRow( f.Name , label , v , range );
                break;

            case int v:
                now = Mathf.RoundToInt( FloatRow( f.Name , label , v , range ) );
                break;

            case bool v:
                now = GUILayout.Toggle( v , " " + label );
                break;

            case Color c:
                GUILayout.BeginHorizontal();
                GUILayout.Label( label , GUILayout.Width( 200 ) );
                var old = GUI.color;
                GUI.color = new Color( c.r , c.g , c.b , 1 );
                GUILayout.Box( Texture2D.whiteTexture , GUILayout.Width( 60 ) , GUILayout.Height( 16 ) );
                GUI.color = old;
                GUILayout.EndHorizontal();
                c.r = FloatRow( f.Name + ".r" , "     R" , c.r , null );
                c.g = FloatRow( f.Name + ".g" , "     G" , c.g , null );
                c.b = FloatRow( f.Name + ".b" , "     B" , c.b , null );
                c.a = FloatRow( f.Name + ".a" , "     A" , c.a , null );
                now = c;
                break;

            case Vector4 v:
                GUILayout.Label( label );
                for ( int i = 0; i < 4; i++ ) v[i] = FloatRow( f.Name + i , "     " + "XYZW"[i] , v[i] , null );
                now = v;
                break;

            case Vector3 v:
                GUILayout.Label( label );
                for ( int i = 0; i < 3; i++ ) v[i] = FloatRow( f.Name + i , "     " + "XYZ"[i] , v[i] , null );
                now = v;
                break;

            case System.Enum e:
                GUILayout.BeginHorizontal();
                GUILayout.Label( label , GUILayout.Width( 200 ) );
                var values = System.Enum.GetValues( e.GetType() );
                int at = System.Array.IndexOf( values , e );
                if ( GUILayout.Button( "<" , GUILayout.Width( 30 ) ) ) at = ( at - 1 + values.Length ) % values.Length;
                GUILayout.Label( e.ToString() , GUILayout.Width( 150 ) );
                if ( GUILayout.Button( ">" , GUILayout.Width( 30 ) ) ) at = ( at + 1 ) % values.Length;
                GUILayout.EndHorizontal();
                now = values.GetValue( at );
                break;

            default: // textures , gradients , layer masks
                GUI.enabled = false;
                GUILayout.Label( label + "   ( in Unity )" );
                GUI.enabled = true;
                break;
        }

        if ( Equals( now , was ) ) return false;
        f.SetValue( edit , now );
        return true;
    }


    // a slider and a box to type in. Without a [Range] the slider goes to 3x what it was when first shown
    // ( fixed after that , so it doesn't run away while dragging ) , and typing past it moves it out
    float FloatRow( string key , string label , float v , RangeAttribute range )
    {
        if ( !ranges.TryGetValue( key , out var r ) ) {
            r = range != null ? new Vector2( range.min , range.max )
                : v > 0      ? new Vector2( 0 , v * 3 )
                : v < 0      ? new Vector2( v * 3 , -v * 3 )
                               : new Vector2( 0 , 1 );
            ranges[key] = r;
        }

        GUILayout.BeginHorizontal();
        GUILayout.Label( label , GUILayout.Width( 200 ) );

        float s = GUILayout.HorizontalSlider( v , r.x , r.y , GUILayout.MinWidth( 150 ) );
        if ( s != v ) v = s;

        // typed : kept as typed while it's being typed in ( "0." isn't a number yet )
        GUI.SetNextControlName( key );
        bool focused = GUI.GetNameOfFocusedControl() == key;
        if ( !focused ) texts.Remove( key );

        string shown = focused && texts.TryGetValue( key , out var t ) ? t : v.ToString( "0.####" , CultureInfo.InvariantCulture );
        string typed = GUILayout.TextField( shown , GUILayout.Width( 80 ) );

        if ( typed != shown ) {
            texts[key] = typed;

            if ( float.TryParse( typed , NumberStyles.Float , CultureInfo.InvariantCulture , out float p ) ) {
                v = p;
                if ( v < r.x || v > r.y ) ranges[key] = new Vector2( Mathf.Min( r.x , v ) , Mathf.Max( r.y , v ) );
            }
        }

        GUILayout.EndHorizontal();
        return v;
    }


    static string Nice( string s ) => Regex.Replace( char.ToUpper( s[0] ) + s.Substring( 1 ) , "(\\B[A-Z])" , " $1" );


    // ================================================================== saving

    void Save()
    {
#if UNITY_EDITOR
        // the asset itself
        JsonUtility.FromJsonOverwrite( JsonUtility.ToJson( edit ) , source );
        UnityEditor.EditorUtility.SetDirty( source );
        UnityEditor.AssetDatabase.SaveAssetIfDirty( source );
        Say( "Saved into " + UnityEditor.AssetDatabase.GetAssetPath( source ) );
#else
        // for the editor to pick up ( PostEditsImporter )
        string folder = EditsFolder( ProjectRoot() );
        Directory.CreateDirectory( folder );
        string path = Path.Combine( folder , source.name + ".json" );
        File.WriteAllText( path , StripObjectRefs( JsonUtility.ToJson( edit , true ) ) );
        Say( "Saved for Unity : " + path + "  ( goes into the asset when Unity gets focus )" );
#endif
    }

    void Say( string s )
    {
        status      = s;
        statusUntil = Time.unscaledTime + 8f;
        Debug.Log( "[PostEditMenu] " + s );
    }


    // the Unity project this game was built in : the editor's , or a folder above the build with ProjectSettings in it
    static string root;
    static bool   rootLooked;

    public static string ProjectRoot()
    {
        if ( rootLooked ) return root;
        rootLooked = true;

        var dir = new DirectoryInfo( Application.dataPath ).Parent;

        for ( int i = 0; i < 5 && dir != null; i++ , dir = dir.Parent ) {
            if ( File.Exists( Path.Combine( dir.FullName , "ProjectSettings" , "ProjectVersion.txt" ) ) &&
                 Directory.Exists( Path.Combine( dir.FullName , "Assets" ) ) ) {
                return root = dir.FullName;
            }
        }

        return null;
    }

    public static string EditsFolder( string projectRoot ) => Path.Combine( projectRoot , "PostEdits" );

    // textures etc. are only numbers that mean something inside the game that wrote them : leave those out ,
    // the asset keeps its own
    public static string StripObjectRefs( string json )
    {
        json = Regex.Replace( json , "\"[^\"]+\"\\s*:\\s*\\{\\s*\"instanceID\"\\s*:\\s*-?\\d+\\s*\\}\\s*,?" , "" );
        return Regex.Replace( json , ",(\\s*)\\}" , "$1}" );
    }
}
#endif
