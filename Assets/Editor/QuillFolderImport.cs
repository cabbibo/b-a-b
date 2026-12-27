using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/*
 * Tools / Quill : whole Quill drawings as strokes for QuillGPURenderer , no Blender needed.
 *
 *   Import Quill Folder ..  : pick an export folder ( Quill.json + Quill.qbin , straight out of Wes's zip , anywhere on
 *                             the computer ). Every visible paint layer turns into Assets/Models/CityGPU/<folder>/<layer>.gpstrokes
 *                             with its line , width , color , brush and which way the brush faced. The big Quill files stay where they are.
 *                             Doing it again writes over the same pieces ( their .meta settings stay )
 *   Open Quill City         : isaac_city_12212025's pieces in a new empty scene ( nothing saved )
 *
 * Every piece keeps the drawing's own origin , so they all line up at 0,0,0. 1 Quill unit = 1 meter , y up.
 */
public static class QuillFolderImport
{
    const string Folder = "Assets/Models/CityGPU";
    const string City = "isaac_city_12212025";
    const string MaterialPath = "Assets/Resources/Materials/FinalMats/quillMainIslandShader.mat"; // what Valley's buildings use
    const string LastFolderKey = "QuillFolderImport.last";


    [MenuItem( "Tools/Quill/Import Quill Folder .." )]
    static void ImportMenu()
    {
        string start = EditorPrefs.GetString( LastFolderKey , Path.Combine( Environment.GetFolderPath( Environment.SpecialFolder.UserProfile ) , "Downloads" ) );
        string picked = EditorUtility.OpenFolderPanel( "Quill folder ( has Quill.json + Quill.qbin )" , start , "" );
        if ( string.IsNullOrEmpty( picked ) ) return;

        string from = FindExport( picked );
        if ( from == null ) {
            EditorUtility.DisplayDialog( "Quill" , "No Quill.json + Quill.qbin in\n" + picked , "OK" );
            return;
        }

        EditorPrefs.SetString( LastFolderKey , Path.GetDirectoryName( from ) );
        string to = Folder + "/" + Clean( Path.GetFileName( from ) );
        Import( from , to );
        OpenScene( to );
    }

    [MenuItem( "Tools/Quill/Open Quill City" )]
    static void OpenCity() => OpenScene( Folder + "/" + City );


    // the folder itself , or the one inside it ( zips often unpack to name/name )
    static string FindExport( string folder )
    {
        bool Has( string d ) => File.Exists( d + "/Quill.json" ) && File.Exists( d + "/Quill.qbin" );
        folder = folder.Replace( '\\' , '/' ).TrimEnd( '/' );
        if ( Has( folder ) ) return folder;
        return Directory.GetDirectories( folder ).Select( d => d.Replace( '\\' , '/' ) ).FirstOrDefault( Has );
    }

    static void Import( string from , string to )
    {
        var written = new List<string>();
        try {
            EditorUtility.DisplayProgressBar( "Quill" , "Reading " + from , .1f );
            var pieces = Convert( from , to );
            var isNew = pieces.Select( p => !File.Exists( p.path + ".meta" ) ).ToArray();
            AssetDatabase.Refresh(); // ( pieces that were here already bake again with their own settings )

            for ( int i = 0; i < pieces.Count; i++ ) {
                var p = pieces[i];
                EditorUtility.DisplayProgressBar( "Quill" , $"Baking {p.name} ( {p.strokes:N0} strokes )" , .1f + .9f * i / pieces.Count );
                written.Add( $"{p.name} : {p.strokes:N0} strokes , {p.points:N0} points" );

                if ( isNew[i] && AssetImporter.GetAtPath( p.path ) is GPStrokesImporter imp ) {
                    imp.gpuBake = true;
                    imp.bakeSettings.lod0Error = Lod0Error( p.size );
                    imp.collision = false; // slow on whole drawings : turn on per piece with the renderer's Bake Collision
                    imp.SaveAndReimport();
                }
            }
        }
        finally { EditorUtility.ClearProgressBar(); }

        Debug.Log( $"[QuillFolderImport] {from} -> {to}\n" + string.Join( "\n" , written ) );
    }

    // half a millimeter on something 25m big , 2cm on something 1km big
    public static float Lod0Error( float size ) => Mathf.Clamp( size * 2e-5f , .0005f , .02f );

    static void OpenScene( string folder )
    {
        var strokes = !AssetDatabase.IsValidFolder( folder ) ? new QuillStrokes[0] :
            AssetDatabase.FindAssets( "t:QuillStrokes" , new[] { folder } ).Select( g => AssetDatabase.GUIDToAssetPath( g ) ).Distinct()
                .Where( p => p.EndsWith( ".gpstrokes" ) ).Select( p => AssetDatabase.LoadAssetAtPath<QuillStrokes>( p ) ).Where( q => q != null ).ToArray();
        if ( strokes.Length == 0 ) { Debug.LogWarning( "[QuillFolderImport] no strokes in " + folder ); return; }
        if ( !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() ) return;

        EditorSceneManager.NewScene( NewSceneSetup.DefaultGameObjects , NewSceneMode.Single );
        var material = AssetDatabase.LoadAssetAtPath<Material>( MaterialPath );
        var root = new GameObject( Path.GetFileName( folder ) );
        var all = strokes[0].bounds;

        foreach (var q in strokes) {
            all.Encapsulate( q.bounds );
            var go = new GameObject( Path.GetFileNameWithoutExtension( AssetDatabase.GetAssetPath( q ) ) );
            go.transform.SetParent( root.transform , false );
            var r = go.AddComponent<QuillGPURenderer>();
            r.collision = false;
            r.fadeBand = r.lodFadeBand = 0; // this material can't dither ( no QuillGPUFade.cginc ) : pop instead of drawing two LODs
            r.material = material;
            r.quill = q;
            r.bake = GPStrokesImporter.BakeOf( q );
        }

        Selection.activeObject = root;
        if ( SceneView.lastActiveSceneView != null ) SceneView.lastActiveSceneView.Frame( all , false );
    }


    /*
        Quill.json + Quill.qbin -> .gpstrokes ( layouts : see QuillImporter + GPStrokesImporter ). No Unity assets in here
    */

    public struct Piece
    {
        public string name, path;
        public int strokes, points;
        public float size;
    }

    struct Frame { public Quaternion rotation; public Vector3 scale, move; }

    public static List<Piece> Convert( string from , string to )
    {
        var pieces = new List<Piece>();
        var used = new HashSet<string>( StringComparer.OrdinalIgnoreCase );
        var root = JObject.Parse( File.ReadAllText( from + "/Quill.json" ) )["Sequence"]?["RootLayer"];
        Directory.CreateDirectory( to );
        using var bin = new BinaryReader( new FileStream( from + "/Quill.qbin" , FileMode.Open , FileAccess.Read , FileShare.Read , 1 << 20 ) );
        if ( root != null ) Layer( root , new List<Frame>() , 1 );
        return pieces;

        void Layer( JToken layer , List<Frame> parents , float opacity )
        {
            if ( !( (bool?)layer["Visible"] ?? true ) ) return;
            var frames = new List<Frame>( parents ) { ReadFrame( layer["Transform"] ) };
            opacity *= (float?)layer["Opacity"] ?? 1;
            var impl = layer["Implementation"];

            if ( (string)layer["Type"] == "Group" ) {
                if ( impl?["Children"] is JArray children ) foreach (var c in children) Layer( c , frames , opacity );
                return;
            }
            if ( (string)layer["Type"] != "Paint" || impl == null ) return;

            string at = (string)impl["DataFileOffset"]; // Quill 1.3 : one drawing. After : a list , the first frame's is the one to take
            if ( impl["Drawings"] is JArray drawings && drawings.Count > 0 ) {
                int frame = 0;
                if ( impl["Frames"] is JArray f && f.Count > 0 ) int.TryParse( (string)f[0] , out frame );
                at = (string)drawings[Mathf.Clamp( frame , 0 , drawings.Count - 1 )]["DataFileOffset"];
            }
            if ( at == null || !long.TryParse( at , NumberStyles.HexNumber , CultureInfo.InvariantCulture , out long offset ) ) return;

            string clean = Clean( (string)layer["Name"] ) , name = clean;
            for ( int i = 2; used.Contains( name ); i++ ) name = clean + "_" + i; // same name in two groups
            var piece = Drawing( bin , offset , frames , opacity , name , to + "/" + name + ".gpstrokes" );
            if ( piece.strokes == 0 ) return;
            used.Add( name );
            pieces.Add( piece );
        }
    }

    static Frame ReadFrame( JToken t )
    {
        var f = new Frame { rotation = Quaternion.identity , scale = Vector3.one };
        if ( t == null || t.Type != JTokenType.Object ) return f;

        if ( t["Rotation"] is JArray r && r.Count == 4 ) {
            var q = new Vector4( (float)r[0] , (float)r[1] , (float)r[2] , (float)r[3] );
            if ( q.sqrMagnitude > 0 ) { q /= q.magnitude; f.rotation = new Quaternion( q.x , q.y , q.z , q.w ); }
        }
        float s = (float?)t["Scale"] ?? 1;
        string flip = (string)t["Flip"] ?? "N";
        f.scale = new Vector3( flip == "X" ? -s : s , flip == "Y" ? -s : s , flip == "Z" ? -s : s );
        if ( t["Translation"] is JArray m && m.Count == 3 ) f.move = new Vector3( (float)m[0] , (float)m[1] , (float)m[2] );
        return f;
    }

    static Piece Drawing( BinaryReader bin , long offset , List<Frame> frames , float opacity , string name , string path )
    {
        const int Floats = 14; // position 3 , normal 3 , tangent 3 , color 3 , opacity , width
        long length = bin.BaseStream.Length;
        var piece = new Piece { name = name , path = path };
        if ( offset < 0 || offset + 4 > length ) return piece;

        float widthScale = 1;
        foreach (var f in frames) widthScale *= Mathf.Abs( f.scale.x );

        var heads = new MemoryStream(); var headOut = new BinaryWriter( heads );
        var body = new MemoryStream(); var bodyOut = new BinaryWriter( body );
        Vector3 min = Vector3.one * float.MaxValue , max = -min;

        bin.BaseStream.Position = offset;
        int count = bin.ReadInt32();
        for ( int s = 0; s < count; s++ ) {
            if ( bin.BaseStream.Position + 40 > length ) throw new IOException( name + " runs off the end of Quill.qbin : is the file whole ?" );
            bin.ReadBytes( 32 ); // id , ? , bounds
            int brush = bin.ReadInt16();
            bin.ReadBytes( 2 );
            int n = bin.ReadInt32();
            if ( n < 0 || bin.BaseStream.Position + (long)n * Floats * 4 > length ) throw new IOException( name + " runs off the end of Quill.qbin : is the file whole ?" );
            if ( brush < 1 || brush > 4 ) brush = (int)QuillStrokes.Brush.Cylinder; // ( same as QuillImporter )
            if ( n < 2 ) { bin.ReadBytes( n * Floats * 4 ); continue; }

            headOut.Write( n ); headOut.Write( brush );
            piece.strokes++;
            piece.points += n;

            for ( int i = 0; i < n; i++ ) {
                var p = Read3( bin );
                var nor = Read3( bin );
                bin.ReadBytes( 12 ); // tangent : worked out from the points
                for ( int f = frames.Count - 1; f >= 0; f-- ) {
                    p = frames[f].rotation * Vector3.Scale( p , frames[f].scale ) + frames[f].move;
                    nor = frames[f].rotation * Vector3.Scale( nor , frames[f].scale );
                }
                float m = nor.magnitude;
                if ( m > 1e-12f ) nor /= m;
                min = Vector3.Min( min , p ); max = Vector3.Max( max , p );

                // .gpstrokes are Blender's way up ( z ) : its importer turns them back
                Write3( bodyOut , p.x , -p.z , p.y );
                Write3( bodyOut , nor.x , -nor.z , nor.y );
                Write3( bodyOut , bin.ReadSingle() , bin.ReadSingle() , bin.ReadSingle() );
                bodyOut.Write( bin.ReadSingle() * opacity );
                bodyOut.Write( bin.ReadSingle() * widthScale );
            }
        }
        if ( piece.strokes == 0 ) return piece;

        piece.size = ( max - min ).magnitude;
        using var file = File.Create( path );
        using var w = new BinaryWriter( file );
        w.Write( new[] { (byte)'G' , (byte)'P' , (byte)'S' , (byte)'1' } );
        w.Write( piece.strokes ); w.Write( piece.points );
        w.Flush();
        heads.WriteTo( file ); body.WriteTo( file );
        w.Write( new byte[24] ); // ( LOD0 mesh bounds : there isn't one )
        return piece;
    }

    static Vector3 Read3( BinaryReader b ) => new Vector3( b.ReadSingle() , b.ReadSingle() , b.ReadSingle() );
    static void Write3( BinaryWriter w , float x , float y , float z ) { w.Write( x ); w.Write( y ); w.Write( z ); }

    static string Clean( string s )
    {
        s = string.IsNullOrWhiteSpace( s ) ? "layer" : s.Trim();
        foreach (char c in Path.GetInvalidFileNameChars().Concat( "<>:\"/\\|?*" )) s = s.Replace( c , '-' );
        return s;
    }
}
