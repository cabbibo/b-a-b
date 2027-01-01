using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

// Switches every TMP SDF material in the project ( including the ones inside font assets ) to TextMeshPro/Bird Text
// Materials on 'Distance Field On Top' keep drawing on top
public static class BirdTextShaderSwap
{
    const string BirdShader  = "TextMeshPro/Bird Text";
    const string OnTopShader = "TextMeshPro/Distance Field On Top";

    static readonly string[] FromShaders = {
        "TextMeshPro/Distance Field" ,
        "TextMeshPro/Mobile/Distance Field" ,
        OnTopShader
    };

    [MenuItem( "Bird Island/Misc/Text/Switch All TMP Materials To Bird Text" )]
    static void SwitchAll()
    {
        Shader bird = Shader.Find( BirdShader );
        if( bird == null ){ Debug.LogError( "Couldn't find shader " + BirdShader ); return; }

        List<Material> mats = FindMaterials();
        if( mats.Count == 0 ){ EditorUtility.DisplayDialog( "Bird Text" , "No TMP materials left to switch." , "OK" ); return; }

        string list = "";
        foreach( Material m in mats ){ list += "\n" + AssetDatabase.GetAssetPath( m ) + "  ( " + m.name + " , " + m.shader.name + " )"; }
        Debug.Log( "[BirdText] Materials to switch:" + list );

        if( !EditorUtility.DisplayDialog( "Bird Text" ,
            "Switch " + mats.Count + " TMP materials to " + BirdShader + "?\n\nThe full list is in the Console." ,
            "Switch" , "Cancel" ) ){ return; }

        Undo.RecordObjects( mats.ToArray() , "Switch To Bird Text" );

        foreach( Material m in mats )
        {
            bool wasOnTop = m.shader.name == OnTopShader;
            int queue = m.renderQueue;
            bool customQueue = queue != m.shader.renderQueue;

            m.shader = bird;

            BirdTextShaderGUI.SetOnTop( m , wasOnTop );
            if( !wasOnTop && customQueue ){ m.renderQueue = queue; }

            EditorUtility.SetDirty( m );
        }

        AssetDatabase.SaveAssets();
        Debug.Log( "[BirdText] Switched " + mats.Count + " materials to " + BirdShader );
    }

    static List<Material> FindMaterials()
    {
        List<Material> mats = new List<Material>();
        HashSet<string> paths = new HashSet<string>();

        // font assets hold their material as a sub asset, so look in those too
        foreach( string guid in AssetDatabase.FindAssets( "t:Material t:TMP_FontAsset" , new[]{ "Assets" } ) )
        {
            paths.Add( AssetDatabase.GUIDToAssetPath( guid ) );
        }

        foreach( string path in paths )
        {
            foreach( Object o in AssetDatabase.LoadAllAssetsAtPath( path ) )
            {
                Material m = o as Material;
                if( m != null && m.shader != null && System.Array.IndexOf( FromShaders , m.shader.name ) >= 0 && !mats.Contains( m ) )
                {
                    mats.Add( m );
                }
            }
        }

        return mats;
    }
}
