using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEditor.AssetImporters;
using UnityEngine;

/*
 * Brings a Quill export into the project : copy the export folder ( Quill.qbin + Quill.json ) into
 * Assets and the .qbin turns into a QuillStrokes asset.
 *
 * Quill.json is the layer tree ( groups, paint layers, their transforms ), and each paint layer
 * says where its strokes start in Quill.qbin ( DataFileOffset, hex ). Layout of the qbin, all
 * little endian ( same as SharpQuill reads it ) :
 *
 *   drawing : int strokeCount, then strokes
 *   stroke  : uint id, int ?, 6 float bounds, short brush, bool disableRotationalOpacity, byte ?,
 *             int pointCount, then points
 *   point   : float3 position, float3 normal, float3 tangent, float3 color, float opacity, float width
 */
[ScriptedImporter( 1 , "qbin" )]
public class QuillImporter : ScriptedImporter
{
    [Tooltip( "Quill paints in centimeters : .01 = meters, same size as its FBX export comes in" )]
    public float scale = .01f;
    [Tooltip( "Quill is right handed, Unity left : mirror X, like Unity does to the FBX" )]
    public bool mirrorX = true;
    public bool includeHiddenLayers;
    [Tooltip( "Only paint layers whose path ( Root/Group/Layer ) has this in it. Empty = all" )]
    public string layerFilter = "";

    const int PointFloats = 14;

    readonly List<string> layerNames = new();
    readonly List<int> strokeStarts = new();
    readonly List<int> strokeCounts = new();
    readonly List<int> strokeBrushes = new();
    readonly List<int> strokeLayers = new();
    readonly List<Vector3> positions = new();
    readonly List<Vector3> normals = new();
    readonly List<Color> colors = new();
    readonly List<float> widths = new();

    AssetImportContext ctx;
    BinaryReader bin;


    public override void OnImportAsset( AssetImportContext ctx )
    {
        this.ctx = ctx;

        layerNames.Clear(); strokeStarts.Clear(); strokeCounts.Clear(); strokeBrushes.Clear(); strokeLayers.Clear();
        positions.Clear(); normals.Clear(); colors.Clear(); widths.Clear();

        var strokes = ScriptableObject.CreateInstance<QuillStrokes>();
        ctx.AddObjectToAsset( "strokes" , strokes );
        ctx.SetMainObject( strokes );

        // re-import when the layers change too
        string jsonPath = Path.GetDirectoryName( ctx.assetPath ).Replace( '\\' , '/' ) + "/Quill.json";
        ctx.DependsOnSourceAsset( jsonPath );

        if ( !File.Exists( jsonPath ) ) {
            ctx.LogImportError( "[QuillImporter] needs the Quill.json from the same export next to " + ctx.assetPath );
            return;
        }

        var root = JObject.Parse( File.ReadAllText( jsonPath ) )["Sequence"]?["RootLayer"];

        using ( bin = new BinaryReader( File.OpenRead( ctx.assetPath ) ) ) {
            if ( root != null ) ReadLayer( root , Matrix4x4.identity , 1 , "" );
        }

        strokes.layerNames = layerNames.ToArray();
        strokes.strokeStarts = strokeStarts.ToArray();
        strokes.strokeCounts = strokeCounts.ToArray();
        strokes.strokeBrushes = strokeBrushes.ToArray();
        strokes.strokeLayers = strokeLayers.ToArray();
        strokes.positions = positions.ToArray();
        strokes.normals = normals.ToArray();
        strokes.colors = colors.ToArray();
        strokes.widths = widths.ToArray();

        var b = new Bounds( positions.Count > 0 ? positions[0] : Vector3.zero , Vector3.zero );
        foreach (var p in positions) b.Encapsulate( p );
        strokes.bounds = b;

        Debug.Log( "[QuillImporter] " + ctx.assetPath + " : " + layerNames.Count + " layers, " + strokeStarts.Count + " strokes, " + positions.Count + " points" );
    }


    void ReadLayer( JToken layer , Matrix4x4 parent , float parentOpacity , string parentPath )
    {
        bool visible = (bool?)layer["Visible"] ?? true;
        if ( !visible && !includeHiddenLayers ) return;

        string path = parentPath + "/" + (string)layer["Name"];
        Matrix4x4 m = parent * LayerMatrix( layer["Transform"] );
        float opacity = parentOpacity * ( (float?)layer["Opacity"] ?? 1 );
        var impl = layer["Implementation"];

        switch ( (string)layer["Type"] ) {
            case "Group":
                if ( impl?["Children"] is JArray children ) {
                    foreach (var child in children) ReadLayer( child , m , opacity , path );
                }
                break;

            case "Paint":
                if ( impl == null ) break;
                if ( !string.IsNullOrEmpty( layerFilter ) && path.IndexOf( layerFilter , System.StringComparison.OrdinalIgnoreCase ) < 0 ) break;

                // animated layers have a drawing per frame : take the first frame's
                string offset = (string)impl["DataFileOffset"]; // old ( Quill 1.3 ) : one drawing, right here
                if ( impl["Drawings"] is JArray drawings && drawings.Count > 0 ) {
                    int frame = 0;
                    if ( impl["Frames"] is JArray frames && frames.Count > 0 ) int.TryParse( (string)frames[0] , out frame );
                    offset = (string)drawings[Mathf.Clamp( frame , 0 , drawings.Count - 1 )]["DataFileOffset"];
                }

                if ( offset != null && long.TryParse( offset , NumberStyles.HexNumber , CultureInfo.InvariantCulture , out long o ) ) {
                    ReadDrawing( o , m , opacity , path );
                }
                break;

            // viewpoints, cameras, pictures, sounds, models : not strokes
        }
    }

    // Quill's transform : rotation ( x y z w ), one scale, a flip axis ( N = none ), translation
    static Matrix4x4 LayerMatrix( JToken t )
    {
        if ( t == null || t.Type != JTokenType.Object ) return Matrix4x4.identity;

        var r = t["Rotation"] as JArray;
        Quaternion q = r != null && r.Count == 4 ? new Quaternion( (float)r[0] , (float)r[1] , (float)r[2] , (float)r[3] ) : Quaternion.identity;
        if ( q.x == 0 && q.y == 0 && q.z == 0 && q.w == 0 ) q = Quaternion.identity;

        float s = (float?)t["Scale"] ?? 1;
        string flip = (string)t["Flip"] ?? "N";
        var sc = new Vector3( flip == "X" ? -s : s , flip == "Y" ? -s : s , flip == "Z" ? -s : s );

        var tr = t["Translation"] as JArray;
        Vector3 p = tr != null && tr.Count == 3 ? new Vector3( (float)tr[0] , (float)tr[1] , (float)tr[2] ) : Vector3.zero;

        return Matrix4x4.TRS( p , q.normalized , sc );
    }


    void ReadDrawing( long offset , Matrix4x4 m , float opacity , string path )
    {
        long length = bin.BaseStream.Length;

        if ( offset < 0 || offset + 4 > length ) {
            ctx.LogImportWarning( "[QuillImporter] " + path + " points outside the qbin, skipped" );
            return;
        }

        int layer = layerNames.Count;
        layerNames.Add( path );

        float widthScale = ( (Vector3)m.GetColumn( 0 ) ).magnitude * scale;

        bin.BaseStream.Position = offset;
        int strokeCount = bin.ReadInt32();

        for ( int s = 0; s < strokeCount; s++ ) {
            if ( bin.BaseStream.Position + 40 > length ) break;

            bin.ReadUInt32();                    // id
            bin.ReadInt32();                     // ?
            bin.BaseStream.Position += 6 * 4;    // bounds
            int brush = bin.ReadInt16();
            bin.ReadBoolean();                   // disable rotational opacity
            bin.ReadByte();                      // ?
            int count = bin.ReadInt32();

            if ( count < 0 || bin.BaseStream.Position + (long)count * PointFloats * 4 > length ) {
                ctx.LogImportWarning( "[QuillImporter] " + path + " stroke " + s + " runs off the end of the qbin, stopped there" );
                break;
            }

            // unknown brushes draw as cylinders ( same as SharpQuill )
            if ( brush < 1 || brush > 4 ) brush = (int)QuillStrokes.Brush.Cylinder;

            strokeStarts.Add( positions.Count );
            strokeCounts.Add( count );
            strokeBrushes.Add( brush );
            strokeLayers.Add( layer );

            for ( int i = 0; i < count; i++ ) {
                var p = new Vector3( bin.ReadSingle() , bin.ReadSingle() , bin.ReadSingle() );
                var n = new Vector3( bin.ReadSingle() , bin.ReadSingle() , bin.ReadSingle() );
                bin.BaseStream.Position += 3 * 4; // tangent ( we work it out from the points )
                var c = new Color( bin.ReadSingle() , bin.ReadSingle() , bin.ReadSingle() , bin.ReadSingle() * opacity );
                float w = bin.ReadSingle();

                p = m.MultiplyPoint3x4( p ) * scale;
                n = m.MultiplyVector( n ).normalized;

                if ( mirrorX ) {
                    p.x = -p.x;
                    n.x = -n.x;
                }

                positions.Add( p );
                normals.Add( n );
                colors.Add( c );
                widths.Add( w * widthScale );
            }
        }
    }
}
