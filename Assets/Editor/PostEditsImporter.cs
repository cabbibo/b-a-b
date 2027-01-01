using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/*

    Post processing saved from a build ( F9 , PostEditMenu , Save To Unity Post Processing ) lands in
    <project>/PostEdits/<asset name>.json. This puts each into the PostParameters asset with that name , when Unity
    starts and whenever it gets focus ( so : tune in the build , alt tab back , it's in ).

    Before it does , the asset's old values go to PostEdits/Applied/<name> <time> before.json , and the file itself
    moves there too. Textures , gradients ... ( anything that's an asset reference ) aren't in the file : the asset
    keeps its own. Bird Island / Apply Post Edits From Builds does it by hand.

*/
[InitializeOnLoad]
public static class PostEditsImporter
{
    static PostEditsImporter()
    {
        EditorApplication.delayCall += Apply;
        EditorApplication.focusChanged += focused => { if ( focused ) Apply(); };
    }


    [MenuItem( "Bird Island/Build/Apply Post Edits From Builds" )]
    public static void Apply()
    {
        string folder = PostEditMenu.EditsFolder( Path.GetDirectoryName( Application.dataPath ) );
        if ( !Directory.Exists( folder ) ) return;

        string[] files = Directory.GetFiles( folder , "*.json" );
        if ( files.Length == 0 ) return;

        string applied = Path.Combine( folder , "Applied" );
        Directory.CreateDirectory( applied );
        string stamp = System.DateTime.Now.ToString( "yyyy-MM-dd HH-mm-ss" );

        foreach ( string file in files ) {
            string name = Path.GetFileNameWithoutExtension( file );

            var found = AssetDatabase.FindAssets( "t:" + nameof( PostParameters ) + " " + name )
                                     .Select( AssetDatabase.GUIDToAssetPath )
                                     .Where( p => Path.GetFileNameWithoutExtension( p ) == name )
                                     .ToArray();

            if ( found.Length != 1 ) {
                Debug.LogWarning( "[PostEdits] " + ( found.Length == 0 ? "no" : found.Length + "" ) + " PostParameters named '" + name +
                                  "' , left " + file + " where it is" + ( found.Length > 1 ? " : " + string.Join( " , " , found ) : "" ) );
                continue;
            }

            var asset = AssetDatabase.LoadAssetAtPath<PostParameters>( found[0] );

            File.WriteAllText( Path.Combine( applied , name + " " + stamp + " before.json" ) , JsonUtility.ToJson( asset , true ) );

            Undo.RecordObject( asset , "Post Edit From Build" );
            JsonUtility.FromJsonOverwrite( PostEditMenu.StripObjectRefs( File.ReadAllText( file ) ) , asset );
            EditorUtility.SetDirty( asset );
            AssetDatabase.SaveAssetIfDirty( asset );

            File.Move( file , Path.Combine( applied , name + " " + stamp + ".json" ) );

            // playing and showing it : show the new values ( OnValidate tells the PostController )
            asset.OnValidate();

            Debug.Log( "[PostEdits] put the build's post edit into " + found[0] , asset );
        }
    }
}
