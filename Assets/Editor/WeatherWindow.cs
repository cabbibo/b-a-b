using UnityEditor;
using UnityEngine;
using WrenUtils;

// Bird Island > Terrain > Weather : buttons to try each kind while you're playing , and the book under them ( what each one's like ,
// and which each island has ) . Changes to the book stay when you stop playing .
public class WeatherWindow : EditorWindow
{
    const string AssetPath = "Assets/Resources/WeatherBook.asset";

    Editor  book;
    Vector2 scroll;
    float   seconds = 3;

    [MenuItem( "Bird Island/Terrain/Weather" )]
    static void Open() => GetWindow<WeatherWindow>( "Weather" );

    static WeatherBook Asset()
    {
        var asset = AssetDatabase.LoadAssetAtPath<WeatherBook>( AssetPath );

        if ( asset == null ) {
            asset = CreateInstance<WeatherBook>();
            asset.Defaults();
            AssetDatabase.CreateAsset( asset , AssetPath );
            AssetDatabase.SaveAssets();
            WeatherBook.Forget();
        }

        return asset;
    }

    void OnEnable() => EditorApplication.update += Repaint;

    void OnDisable()
    {
        EditorApplication.update -= Repaint;
        if ( book != null ) DestroyImmediate( book );
    }

    void OnGUI()
    {
        Try();

        scroll = EditorGUILayout.BeginScrollView( scroll );
        Editor.CreateCachedEditor( Asset() , null , ref book );
        book.OnInspectorGUI();
        EditorGUILayout.EndScrollView();
    }

    void Try()
    {
        var  weather = Application.isPlaying && God.instance != null ? God.weatherManager : null;
        bool on      = weather != null;

        using ( new EditorGUILayout.VerticalScope( EditorStyles.helpBox ) )
        using ( new EditorGUI.DisabledScope( !on ) ) {
            EditorGUILayout.LabelField( "Try it" , !on ? "press play first" : weather.ByHand ? "set by hand" : "the island's own" , EditorStyles.boldLabel );
            seconds = EditorGUILayout.Slider( "Seconds" , seconds , 0 , 20 );

            for ( int row = 0; row < 2; row++ ) {
                using ( new EditorGUILayout.HorizontalScope() ) {
                    for ( int i = row * 3; i < row * 3 + 3; i++ ) {
                        var  kind = (WeatherKind)i;
                        bool is_  = on && weather.ByHand && weather.Hand == kind;
                        if ( GUILayout.Toggle( is_ , kind.ToString() , "Button" ) && !is_ ) weather.Set( kind , seconds );
                    }
                }
            }

            if ( GUILayout.Button( "Lightning , over there" ) ) weather.Strike();

            using ( new EditorGUI.DisabledScope( !on || !weather.ByHand ) ) {
                if ( GUILayout.Button( "Back to the island's own" ) ) weather.BackToIsland( seconds );
            }

            EditorGUILayout.HelpBox( "To see it change when the main task's done , without doing it : Bird Island > Terrain > Level Looks , Play the change ." , MessageType.None );
        }
    }
}
