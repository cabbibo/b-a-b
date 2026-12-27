using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/*

    Tools > Octahedral Imposter > Baker

    Takes pictures of a plant from every direction and makes the far LOD out of them : one quad, drawn by the plant's
    own shader. The pictures are what that shader reads ( colour , normal , depth ), so light, shadows, the brush
    texture and wind all still happen live.

        pick a prefab , Bake , then either
            - Make a copy that uses it   : "Oak_01 Imposter.prefab" next to its textures. The real one isn't touched
            - Put it in this prefab      : every one placed in every island gets it

    The shader has to know about imposters. quillMainIslandShader does. For another one, see the top of OctaImposter.cginc.
    If a shader makes its colour or shape in the shader ( leaves that face the camera, a life value ), see OctaImposterCapture.cginc.

    What's in here :
        Bake()       : prefab -> textures + material + quad
        MakeCopy()   , PutInPrefab()  : wires the quad into the LODGroup
        Try()        : the oak and the pink flower, and a scene to look at them in

*/
public class OctaImposterBaker : EditorWindow
{
    [System.Serializable]
    public class Settings
    {
        public int   views  = 16;      // pictures per side of the atlas. More views beats more pixels
        public int   pixels = 96;      // each picture's size
        public float lowest = -.3f;    // the lowest direction it's seen from, as a y : 0 the horizon, -1 all round
        public bool  extra  = false;   // also save the extra map, for shaders with their own ImposterCapture pass

        public float switchAt = .12f;  // how much of the screen's height it is when the imposter takes over
        public float vanishAt = .008f; // and when it stops drawing at all
    }

    public class Baked
    {
        public Material material;
        public Mesh     quad;
        public string   folder;
    }

    // the same as IMPOSTER_FILL and the rest in OctaImposter.cginc
    const int SuperSample = 4;

    GameObject prefab;
    Settings   settings = new Settings();
    Baked      baked;
    Vector2    scroll;

    static readonly int[] PixelSizes = { 32 , 48 , 64 , 96 , 128 , 192 , 256 };


    //------------------------------------------------------------------------------------------- the window

    [MenuItem( "Tools/Octahedral Imposter/Baker" )]
    static void Open()
    {
        GetWindow<OctaImposterBaker>( "Octahedral Imposter" );
    }

    void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView( scroll );

        EditorGUI.BeginChangeCheck();
        prefab = (GameObject)EditorGUILayout.ObjectField( "Prefab" , prefab , typeof( GameObject ) , false );
        if ( EditorGUI.EndChangeCheck() ) {
            baked = null;
        }

        settings.views  = EditorGUILayout.IntSlider( new GUIContent( "Views per side" , "More views beats more pixels" ) , settings.views , 6 , 24 );
        settings.pixels = EditorGUILayout.IntPopup( "Pixels per view" , settings.pixels , PixelSizes.Select( p => p.ToString() ).ToArray() , PixelSizes );
        settings.lowest = EditorGUILayout.Slider( new GUIContent( "Lowest view" , "0 : seen from the horizon up. -0.3 : and 17 degrees under it. -1 : all the way round. The higher, the sharper" ) , settings.lowest , -1 , 0 );
        settings.extra  = EditorGUILayout.Toggle( new GUIContent( "Save extra map" , "Whatever the shader's ImposterCapture pass puts in its third output" ) , settings.extra );

        int side = settings.views * settings.pixels;
        EditorGUILayout.HelpBox( $"{side} x {side} , {side * (long)side * ( settings.extra ? 3 : 2 ) * 4 / 3 / 1048576f:0.0} MB on the GPU ( BC7 )" , MessageType.None );

        GUI.enabled = prefab != null;
        if ( GUILayout.Button( "Bake" , GUILayout.Height( 30 ) ) ) {
            baked = Bake( prefab , settings );
        }

        EditorGUILayout.Space();
        settings.switchAt = EditorGUILayout.Slider( new GUIContent( "Switch at" , "Share of the screen's height" ) , settings.switchAt , .02f , .5f );
        settings.vanishAt = EditorGUILayout.Slider( new GUIContent( "Vanish at" , "Share of the screen's height" ) , settings.vanishAt , 0 , .05f );

        GUI.enabled = prefab != null && baked != null;
        if ( GUILayout.Button( "Make a copy that uses it" ) ) {
            EditorGUIUtility.PingObject( MakeCopy( prefab , baked , settings ) );
        }
        if ( GUILayout.Button( "Put it in this prefab ( every one placed gets it )" ) ) {
            PutInPrefab( AssetDatabase.GetAssetPath( prefab ) , baked , settings );
        }
        GUI.enabled = true;

        if ( baked != null && baked.material != null ) {
            float w = position.width - 24;
            foreach (var n in new[] { "_ImposterColor" , "_ImposterNormal" }) {
                GUI.DrawTexture( GUILayoutUtility.GetRect( w , w ) , baked.material.GetTexture( n ) , ScaleMode.ScaleToFit , false );
            }
        }

        EditorGUILayout.EndScrollView();
    }


    //------------------------------------------------------------------------------------------- the pictures

    class Piece
    {
        public Mesh      mesh;
        public int       sub;
        public Material  material;
        public Matrix4x4 toRoot;
    }

    public static Baked Bake( GameObject source , Settings s )
    {
        string path = AssetDatabase.GetAssetPath( source );
        if ( string.IsNullOrEmpty( path ) ) {
            Debug.LogError( "[Imposter] Pick a prefab from the project, not one in a scene" );
            return null;
        }

        var contents = PrefabUtility.LoadPrefabContents( path );
        try {
            var group = contents.GetComponentInChildren<LODGroup>( true );
            var root  = group != null ? group.transform : contents.transform;

            // its best LOD ( leaving out an imposter baked before )
            var renderers = group != null && group.lodCount > 0
                ? group.GetLODs()[0].renderers.OfType<MeshRenderer>().ToArray()
                : contents.GetComponentsInChildren<MeshRenderer>( true );

            var pieces = new List<Piece>();
            foreach (var r in renderers) {
                var mf = r != null ? r.GetComponent<MeshFilter>() : null;
                if ( mf == null || mf.sharedMesh == null || r.sharedMaterials.Length == 0 ) {
                    continue;
                }
                for ( int i = 0; i < mf.sharedMesh.subMeshCount; i++ ) {
                    pieces.Add( new Piece {
                        mesh     = mf.sharedMesh ,
                        sub      = i ,
                        material = r.sharedMaterials[Mathf.Min( i , r.sharedMaterials.Length - 1 )] ,
                        toRoot   = root.worldToLocalMatrix * r.transform.localToWorldMatrix ,
                    } );
                }
            }

            if ( pieces.Count == 0 ) {
                Debug.LogError( $"[Imposter] {source.name} has no meshes in its first LOD" );
                return null;
            }

            var main = pieces[0].material;
            if ( main == null || !main.HasProperty( "_ImposterColor" ) ) {
                Debug.LogError( $"[Imposter] {( main != null ? main.shader.name : "Its material" )} has no imposter version yet. The top of OctaImposter.cginc says what to add" , main );
                return null;
            }
            if ( pieces.Any( p => p.material != main ) ) {
                Debug.LogWarning( $"[Imposter] {source.name} has more than one material. The imposter draws all of it with {main.name}" );
            }

            Fit( pieces , out var bounds , out var axes );

            string folder = Path.GetDirectoryName( path ).Replace( '\\' , '/' ) + "/Imposters";
            if ( !AssetDatabase.IsValidFolder( folder ) ) {
                AssetDatabase.CreateFolder( Path.GetDirectoryName( folder ).Replace( '\\' , '/' ) , "Imposters" );
            }
            string name = $"{folder}/{source.name} Imposter";

            var maps = Shoot( pieces , bounds.center , axes , s );
            var color  = Save( maps[0] , name + " Color.png" , true , s );
            var normal = Save( maps[1] , name + " Normal.png" , false , s );
            var extra  = s.extra ? Save( maps[2] , name + " Extra.png" , false , s ) : null;
            foreach (var m in maps) {
                DestroyImmediate( m );
            }

            var b = new Baked { folder = folder };
            b.quad     = SaveQuad( name + " Quad.asset" , bounds );
            b.material = SaveMaterial( name + ".mat" , main , color , normal , extra , bounds.center , axes , s );
            AssetDatabase.SaveAssets();
            Debug.Log( $"[Imposter] {source.name} : {s.views} x {s.views} views of {s.pixels} pixels , in {folder}" , b.material );
            return b;
        }
        finally {
            PrefabUtility.UnloadPrefabContents( contents );
        }
    }

    // the smallest ellipsoid, shaped like its box, that holds every vertex
    static void Fit( List<Piece> pieces , out Bounds bounds , out Vector3 axes )
    {
        var points = new List<Vector3>();
        foreach (var p in pieces.GroupBy( p => ( p.mesh , p.toRoot ) ).Select( g => g.First() )) {
            using ( var data = MeshUtility.AcquireReadOnlyMeshData( p.mesh ) )
            using ( var v = new Unity.Collections.NativeArray<Vector3>( data[0].vertexCount , Unity.Collections.Allocator.TempJob ) ) {
                data[0].GetVertices( v );
                foreach (var x in v) {
                    points.Add( p.toRoot.MultiplyPoint3x4( x ) );
                }
            }
        }

        bounds = new Bounds( points[0] , Vector3.zero );
        foreach (var p in points) {
            bounds.Encapsulate( p );
        }

        var half = Vector3.Max( bounds.extents , Vector3.one * ( bounds.extents.magnitude * .001f ) );
        float most = 0;
        foreach (var p in points) {
            var q = p - bounds.center;
            most = Mathf.Max( most , new Vector3( q.x / half.x , q.y / half.y , q.z / half.z ).sqrMagnitude );
        }
        axes = half * Mathf.Sqrt( most );
    }

    // ImposterDecode, in C#
    static Vector3 Direction( float x , float y , float lowest )
    {
        if ( lowest > -.99f ) {
            var   q = new Vector2( x - y , x + y ) * .5f;
            var   h = new Vector3( q.x , 1 - Mathf.Abs( q.x ) - Mathf.Abs( q.y ) , q.y ).normalized;
            float up = h.y * ( 1 - lowest ) + lowest;
            var   flat = new Vector2( h.x + 1e-6f , h.z ).normalized * Mathf.Sqrt( Mathf.Clamp01( 1 - up * up ) );
            return new Vector3( flat.x , up , flat.y );
        }

        var d = new Vector3( x , 1 - Mathf.Abs( x ) - Mathf.Abs( y ) , y );
        if ( d.y < 0 ) {
            d = new Vector3( ( 1 - Mathf.Abs( y ) ) * ( x >= 0 ? 1 : -1 ) , d.y , ( 1 - Mathf.Abs( x ) ) * ( y >= 0 ? 1 : -1 ) );
        }
        return d.normalized;
    }

    static Texture2D[] Shoot( List<Piece> pieces , Vector3 center , Vector3 axes , Settings s )
    {
        var shader = Shader.Find( "Hidden/OctaImposterBake" );
        if ( shader == null || !shader.isSupported ) {
            throw new System.Exception( "[Imposter] Hidden/OctaImposterBake didn't compile, its errors are in the console" );
        }

        var mat  = new Material( shader );
        var full = new Mesh {
            vertices  = new[] { new Vector3( 0 , 0 ) , new Vector3( 1 , 0 ) , new Vector3( 0 , 1 ) , new Vector3( 1 , 1 ) } ,
            uv        = new[] { new Vector2( 0 , 0 ) , new Vector2( 1 , 0 ) , new Vector2( 0 , 1 ) , new Vector2( 1 , 1 ) } ,
            triangles = new[] { 0 , 2 , 1 , 1 , 2 , 3 } ,
        };

        try {
            return Pictures( pieces , center , axes , s , mat , full , WhichWayUp( mat , full ) );
        }
        finally {
            DestroyImmediate( mat );
            DestroyImmediate( full );
        }
    }

    // graphics APIs disagree on which way up a render texture is. Rather than guess : take a picture of a square that's in the
    // top half , with a blue one behind it , and look where it went
    static float WhichWayUp( Material mat , Mesh full )
    {
        var square = new Mesh {
            vertices  = new[] {
                new Vector3( -1 , .2f , .5f ) , new Vector3( 1 , .2f , .5f ) , new Vector3( -1 , 1 , .5f ) , new Vector3( 1 , 1 , .5f ) ,
                new Vector3( -1 , .2f , -.5f ) , new Vector3( 1 , .2f , -.5f ) , new Vector3( -1 , 1 , -.5f ) , new Vector3( 1 , 1 , -.5f ) } ,
            normals   = Enumerable.Repeat( Vector3.forward , 8 ).ToArray() ,
            colors    = Enumerable.Repeat( Color.red , 4 ).Concat( Enumerable.Repeat( Color.blue , 4 ) ).ToArray() ,
            triangles = new[] { 0 , 2 , 1 , 1 , 2 , 3 , 4 , 6 , 5 , 5 , 6 , 7 } ,
        };
        var piece = new List<Piece> { new Piece { mesh = square , toRoot = Matrix4x4.identity } };
        // all round , 3 x 3 : the middle one of the top row looks from +z
        var test  = new Settings { views = 3 , pixels = 32 , lowest = -1 };
        const int x = 32 + 16 , low = 64 + 8 , high = 64 + 24;

        try {
            foreach (float flip in new[] { SystemInfo.graphicsUVStartsAtTop ? -1f : 1f , SystemInfo.graphicsUVStartsAtTop ? 1f : -1f }) {
                var maps = Pictures( piece , Vector3.zero , Vector3.one * 1.5f , test , mat , full , flip );
                var up   = maps[0].GetPixel( x , high );
                var down = maps[0].GetPixel( x , low );
                foreach (var m in maps) {
                    DestroyImmediate( m );
                }
                if ( up.a > .5f && down.a < .5f ) {
                    if ( up.b > up.r ) {
                        throw new System.Exception( "[Imposter] The test picture came out back to front on this graphics API, so nothing was baked. Tell Claude" );
                    }
                    return flip;
                }
            }
            throw new System.Exception( "[Imposter] The test picture came out empty on this graphics API, so nothing was baked. Tell Claude" );
        }
        finally {
            DestroyImmediate( square );
        }
    }

    static RenderTexture Make( int w , RenderTextureFormat f , bool srgb , int depth , bool mip )
    {
        var rt = new RenderTexture( w , w , depth , f , srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear ) {
            useMipMap = mip , autoGenerateMips = false , wrapMode = TextureWrapMode.Clamp , filterMode = mip ? FilterMode.Bilinear : FilterMode.Point ,
        };
        rt.Create();
        return rt;
    }

    static Texture2D[] Pictures( List<Piece> pieces , Vector3 center , Vector3 axes , Settings s , Material mat , Mesh full , float flip )
    {
        int n = s.views , size = s.pixels , big = size * SuperSample , side = n * size;
        int mips = Mathf.FloorToInt( Mathf.Log( size , 2 ) );

        // big pictures -> averaged down to size -> gaps filled , then copied into their place in the atlas
        var bigs  = new[] { Make( big , RenderTextureFormat.ARGB32 , false , 24 , false ) , Make( big , RenderTextureFormat.ARGBHalf , false , 0 , false ) , Make( big , RenderTextureFormat.ARGB32 , false , 0 , false ) };
        var cells = Enumerable.Range( 0 , 4 ).Select( _ => Make( size , RenderTextureFormat.ARGBHalf , false , 0 , true ) ).ToArray();
        var done  = Enumerable.Range( 0 , 3 ).Select( i => Make( size , RenderTextureFormat.ARGB32 , i == 0 , 0 , false ) ).ToArray();
        var atlas = Enumerable.Range( 0 , 3 ).Select( i => Make( side , RenderTextureFormat.ARGB32 , i == 0 , 0 , false ) ).ToArray();
        var ids   = new System.Func<RenderTexture[] , RenderTargetIdentifier[]>( a => a.Select( t => new RenderTargetIdentifier( t ) ).ToArray() );

        var cmd   = new CommandBuffer { name = "Octahedral imposter" };
        var props = new MaterialPropertyBlock();
        props.SetVector( "_ImposterCenter" , new Vector4( center.x , center.y , center.z , n ) );
        props.SetVector( "_ImposterAxes" , new Vector4( axes.x , axes.y , axes.z , s.lowest ) );
        props.SetFloat( "_ImposterFlip" , flip );
        props.SetFloat( "_BigScale" , SuperSample );
        props.SetFloat( "_BigTexel" , 1f / big );
        props.SetFloat( "_CellMips" , mips );
        props.SetTexture( "_BigColor" , bigs[0] );
        props.SetTexture( "_BigNormal" , bigs[1] );
        props.SetTexture( "_BigExtra" , bigs[2] );
        props.SetTexture( "_CellColor" , cells[0] );
        props.SetTexture( "_CellNormal" , cells[1] );
        props.SetTexture( "_CellExtra" , cells[2] );
        props.SetTexture( "_CellDepth" , cells[3] );
        // ( the pass that draws into the big ones mustn't have them bound )
        var shot = new MaterialPropertyBlock();
        shot.SetVector( "_ImposterCenter" , new Vector4( center.x , center.y , center.z , n ) );
        shot.SetVector( "_ImposterAxes" , new Vector4( axes.x , axes.y , axes.z , s.lowest ) );
        shot.SetFloat( "_ImposterFlip" , flip );

        try {
            for ( int y = 0; y < n; y++ ) {
                for ( int x = 0; x < n; x++ ) {
                    cmd.Clear();
                    shot.SetVector( "_ImposterDir" , Direction( x / ( n - 1f ) * 2 - 1 , y / ( n - 1f ) * 2 - 1 , s.lowest ) );

                    cmd.SetRenderTarget( ids( bigs ) , bigs[0].depthBuffer );
                    cmd.ClearRenderTarget( true , true , Color.clear );
                    foreach (var p in pieces) {
                        int own = OwnPass( p.material );
                        shot.SetMatrix( "_ImposterToRoot" , p.toRoot );
                        cmd.DrawMesh( p.mesh , Matrix4x4.identity , own >= 0 ? p.material : mat , p.sub , own >= 0 ? own : 0 , shot );
                    }

                    cmd.SetRenderTarget( ids( cells ) , cells[0].depthBuffer );
                    cmd.DrawMesh( full , Matrix4x4.identity , mat , 0 , 1 , props );
                    foreach (var c in cells) {
                        cmd.GenerateMips( c );
                    }

                    cmd.SetRenderTarget( ids( done ) , done[0].depthBuffer );
                    cmd.DrawMesh( full , Matrix4x4.identity , mat , 0 , 2 , props );
                    for ( int i = 0; i < 3; i++ ) {
                        cmd.CopyTexture( done[i] , 0 , 0 , 0 , 0 , size , size , atlas[i] , 0 , 0 , x * size , y * size );
                    }

                    Graphics.ExecuteCommandBuffer( cmd );
                }
            }

            var was = RenderTexture.active;
            var maps = atlas.Select( ( rt , i ) =>
            {
                RenderTexture.active = rt;
                var t = new Texture2D( side , side , TextureFormat.RGBA32 , false , i != 0 );
                t.ReadPixels( new Rect( 0 , 0 , side , side ) , 0 , 0 );
                t.Apply();
                return t;
            } ).ToArray();
            RenderTexture.active = was;
            return maps;
        }
        finally {
            cmd.Release();
            foreach (var rt in bigs.Concat( cells ).Concat( done ).Concat( atlas )) {
                rt.Release();
                DestroyImmediate( rt );
            }
        }
    }

    // a shader's own way of having its picture taken ( LightMode = ImposterCapture ) , -1 if it has none
    static int OwnPass( Material m )
    {
        if ( m == null ) {
            return -1;
        }
        var tag = new ShaderTagId( "LightMode" );
        for ( int i = 0; i < m.passCount; i++ ) {
            if ( m.shader.FindPassTagValue( i , tag ).name == "ImposterCapture" ) {
                return i;
            }
        }
        return -1;
    }


    //------------------------------------------------------------------------------------------- the assets

    static Texture2D Save( Texture2D map , string path , bool color , Settings s )
    {
        File.WriteAllBytes( path , map.EncodeToPNG() );
        AssetDatabase.ImportAsset( path , ImportAssetOptions.ForceUpdate );

        var importer = (TextureImporter)AssetImporter.GetAtPath( path );
        importer.textureType             = TextureImporterType.Default;
        importer.sRGBTexture             = color;     // the vertex colours come back out exactly, with more steps in the darks
        importer.alphaSource             = TextureImporterAlphaSource.FromInput;
        importer.alphaIsTransparency     = false;     // ( the gaps are already filled )
        importer.mipmapEnabled           = true;
        importer.mipMapsPreserveCoverage = color;     // or thin branches fade away with distance
        importer.alphaTestReferenceValue = .5f;
        importer.wrapMode                = TextureWrapMode.Clamp;
        importer.filterMode              = FilterMode.Trilinear;
        importer.anisoLevel              = 1;
        importer.npotScale               = TextureImporterNPOTScale.None;
        importer.maxTextureSize          = 8192;
        importer.textureCompression      = TextureImporterCompression.CompressedHQ;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>( path );
    }

    // eight corners, not four : the pictures are round, so the corners of a square would only cost pixels
    static Mesh SaveQuad( string path , Bounds bounds )
    {
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>( path );
        bool isNew = mesh == null;
        if ( isNew ) {
            mesh = new Mesh();
        }

        float c = Mathf.Tan( Mathf.PI / 8 );
        mesh.Clear();
        mesh.vertices  = new[] { new Vector3( 1 , c ) , new Vector3( c , 1 ) , new Vector3( -c , 1 ) , new Vector3( -1 , c ) , new Vector3( -1 , -c ) , new Vector3( -c , -1 ) , new Vector3( c , -1 ) , new Vector3( 1 , -c ) };
        mesh.normals   = Enumerable.Repeat( Vector3.up , 8 ).ToArray();
        mesh.triangles = new[] { 0 , 1 , 2 , 0 , 2 , 3 , 0 , 3 , 4 , 0 , 4 , 5 , 0 , 5 , 6 , 0 , 6 , 7 };
        mesh.bounds    = bounds;     // the plant's, for culling. The vertices are only corners, the shader puts them in place

        if ( isNew ) {
            AssetDatabase.CreateAsset( mesh , path );
        } else {
            EditorUtility.SetDirty( mesh );
        }
        return mesh;
    }

    // a variant of the plant's own material : change anything on that one and the imposters change with it
    static Material SaveMaterial( string path , Material main , Texture2D color , Texture2D normal , Texture2D extra , Vector3 center , Vector3 axes , Settings s )
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>( path );
        bool isNew = m == null;
        if ( isNew ) {
            m = new Material( main );
        }

        m.parent = main;
        m.RevertAllPropertyOverrides();
        m.enableInstancing = true;
        m.SetFloat( "_Imposter" , 1 );
        m.SetFloat( "_ImposterDepth" , 1 );
        m.EnableKeyword( "_IMPOSTER" );
        m.EnableKeyword( "_IMPOSTER_DEPTH" );
        m.SetTexture( "_ImposterColor" , color );
        m.SetTexture( "_ImposterNormal" , normal );
        if ( extra != null ) {
            m.SetTexture( "_ImposterExtra" , extra );
            m.EnableKeyword( "_IMPOSTER_EXTRA" );
        }
        m.SetVector( "_ImposterCenter" , new Vector4( center.x , center.y , center.z , s.views ) );
        m.SetVector( "_ImposterAxes" , new Vector4( axes.x , axes.y , axes.z , s.lowest ) );

        if ( isNew ) {
            AssetDatabase.CreateAsset( m , path );
        } else {
            EditorUtility.SetDirty( m );
        }
        return m;
    }


    //------------------------------------------------------------------------------------------- into the LODGroup

    public static GameObject MakeCopy( GameObject source , Baked b , Settings s )
    {
        string path = $"{b.folder}/{source.name} Imposter.prefab";
        // ( written over, not deleted , so copies already in a scene stay linked )
        File.Copy( AssetDatabase.GetAssetPath( source ) , path , true );
        AssetDatabase.ImportAsset( path , ImportAssetOptions.ForceUpdate );
        PutInPrefab( path , b , s );
        return AssetDatabase.LoadAssetAtPath<GameObject>( path );
    }

    public static void PutInPrefab( string path , Baked b , Settings s )
    {
        var contents = PrefabUtility.LoadPrefabContents( path );
        try {
            var group = contents.GetComponentInChildren<LODGroup>( true );
            if ( group == null ) {
                group = contents.AddComponent<LODGroup>();
                group.SetLODs( new[] { new LOD( .02f , contents.GetComponentsInChildren<MeshRenderer>( true ) ) } );
                group.RecalculateBounds();
            }

            var old = group.transform.Find( "Imposter" );
            var gone = old != null ? old.GetComponent<Renderer>() : null;

            // keep the mesh LODs that are bigger on screen than the switch , the imposter stands in for the rest
            var keep = new List<LOD>();
            float from = 1;
            foreach (var lod in group.GetLODs()) {
                var mine = lod.renderers.Where( r => r != null && r != gone ).ToArray();
                if ( mine.Length == 0 ) {
                    continue;
                }
                if ( from > s.switchAt || keep.Count == 0 ) {
                    keep.Add( new LOD( Mathf.Max( lod.screenRelativeTransitionHeight , s.switchAt ) , mine ) );
                } else {
                    // ( only their renderers go off : some of these carry the collider )
                    foreach (var r in mine) {
                        r.enabled = false;
                    }
                }
                from = lod.screenRelativeTransitionHeight;
            }
            if ( old != null ) {
                DestroyImmediate( old.gameObject );
            }

            var last = keep[keep.Count - 1];
            last.screenRelativeTransitionHeight = s.switchAt;
            last.fadeTransitionWidth            = .25f;      // the last quarter of it dissolves into the imposter
            keep[keep.Count - 1]                = last;

            var go = new GameObject( "Imposter" ) { layer = group.gameObject.layer };
            go.transform.SetParent( group.transform , false );
            go.AddComponent<MeshFilter>().sharedMesh = b.quad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial       = b.material;
            mr.lightProbeUsage      = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            keep.Add( new LOD( Mathf.Min( s.vanishAt , s.switchAt * .9f ) , new Renderer[] { mr } ) { fadeTransitionWidth = .05f } );   // dissolves away at the end instead of popping

            group.fadeMode            = LODFadeMode.CrossFade;
            group.animateCrossFading  = false;
            group.SetLODs( keep.ToArray() );

            PrefabUtility.SaveAsPrefabAsset( contents , path );
            Debug.Log( $"[Imposter] {contents.name} : {keep.Count - 1} mesh LODs , then the imposter from {s.switchAt * 100:0.#}% of the screen down to {s.vanishAt * 100:0.#}%" );
        }
        finally {
            PrefabUtility.UnloadPrefabContents( contents );
        }
    }


    //------------------------------------------------------------------------------------------- have a look

    const string Oak    = "Assets/Prefabs/Models/Extra/Tree/Oak_01.prefab";
    const string Flower = "Assets/Prefabs/Models/Extra/Flowers/flowerPink_01.prefab";

    [MenuItem( "Tools/Octahedral Imposter/Try it ( oak + pink flower )" )]
    static void Try()
    {
        if ( !UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() ) {
            return;
        }

        var oak        = AssetDatabase.LoadAssetAtPath<GameObject>( Oak );
        var flower     = AssetDatabase.LoadAssetAtPath<GameObject>( Flower );
        var oakCopy    = CopyOf( oak , new Settings() );
        var flowerCopy = CopyOf( flower , new Settings { pixels = 64 , vanishAt = .01f } );
        if ( oakCopy == null || flowerCopy == null ) {
            return;
        }

        var cam = NewLook( new Vector3( 0 , 14 , -45 ) );

        // in pairs , going away : the real one ( always its best LOD ) on the left , the imposter ( always ) on the right
        var pairs = new GameObject( "Pairs : mesh left , imposter right" ).transform;
        foreach (float z in new[] { 0f , 60f , 160f , 320f , 640f }) {
            float x = 14 + z * .12f;
            Only( oak , new Vector3( -x , 0 , z ) , 0 , pairs );
            Only( oakCopy , new Vector3( x , 0 , z ) , -1 , pairs );
        }
        for ( int i = 0; i < 5; i++ ) {
            Only( flower , new Vector3( -2 , 0 , -36 + i * 8 ) , 0 , pairs );
            Only( flowerCopy , new Vector3( 2 , 0 , -36 + i * 8 ) , -1 , pairs );
        }

        // and a grove that switches by itself : fly through it
        var grove = new GameObject( "Grove : switches by itself" ).transform;
        var random = new System.Random( 4 );
        for ( int i = 0; i < 300; i++ ) {
            var t = ( (GameObject)PrefabUtility.InstantiatePrefab( oakCopy ) ).transform;
            t.SetParent( grove );
            t.position   = new Vector3( 300 + (float)random.NextDouble() * 1200 , 0 , (float)random.NextDouble() * 1500 );
            t.rotation   = Quaternion.Euler( 0 , (float)random.NextDouble() * 360 , 0 );
            t.localScale = oakCopy.transform.localScale * ( 1 + (float)random.NextDouble() );
        }

        Selection.activeTransform = pairs;
        if ( SceneView.lastActiveSceneView != null ) {
            SceneView.lastActiveSceneView.AlignViewToObject( cam.transform );
        }
    }

    static Camera NewLook( Vector3 from )
    {
        UnityEditor.SceneManagement.EditorSceneManager.NewScene( UnityEditor.SceneManagement.NewSceneSetup.EmptyScene , UnityEditor.SceneManagement.NewSceneMode.Single );
        RenderSettings.ambientMode = AmbientMode.Trilight;

        var sun = new GameObject( "Sun" ).AddComponent<Light>();
        sun.type    = LightType.Directional;
        sun.shadows = LightShadows.Soft;
        sun.color   = new Color( .998f , .84f , .84f );
        sun.transform.rotation = Quaternion.Euler( 42 , 35 , 0 );

        var cam = new GameObject( "Camera" ).AddComponent<Camera>();
        cam.tag           = "MainCamera";
        cam.farClipPlane  = 10000;
        cam.clearFlags    = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color( .55f , .68f , .75f );
        cam.transform.position = from;

        var ground = GameObject.CreatePrimitive( PrimitiveType.Plane );
        ground.transform.localScale = Vector3.one * 500;

        // the wren fades out what's between it and the camera , so keep it out of the way
        Shader.SetGlobalVector( "_WrenPos" , from + Vector3.back * 5 );
        return cam;
    }

    const string FieldPrefab = "Assets/Prefabs/Models/Extra/Flowers/Imposters/flowerPink Field.prefab";

    // 20,000 pink flowers on a hill to fly round. Tick Every Flower on the field to see it without the trick
    [MenuItem( "Tools/Octahedral Imposter/Try the flower field" )]
    static void TryField()
    {
        if ( !UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() ) {
            return;
        }

        var cam = NewLook( new Vector3( 0 , 40 , -560 ) );
        Physics.SyncTransforms();
        var field = (GameObject)PrefabUtility.InstantiatePrefab( AssetDatabase.LoadAssetAtPath<GameObject>( FieldPrefab ) );
        Selection.activeGameObject = field;
        if ( SceneView.lastActiveSceneView != null ) {
            SceneView.lastActiveSceneView.AlignViewToObject( cam.transform );
        }
    }

    // draws the pink flowers under what's selected as a field. Adds one object , changes nothing else : delete it and they're as they were
    [MenuItem( "Tools/Octahedral Imposter/Draw selected pink flowers as a field" )]
    static void FieldOver()
    {
        if ( Selection.activeTransform == null ) {
            Debug.LogWarning( "[Imposter] Select the parent of the flowers first" );
            return;
        }
        var from  = Selection.activeTransform;
        var go    = (GameObject)PrefabUtility.InstantiatePrefab( AssetDatabase.LoadAssetAtPath<GameObject>( FieldPrefab ) , from.gameObject.scene );
        var field = go.GetComponent<FlowerField>();
        Undo.RegisterCreatedObjectUndo( go , "Flower field" );
        field.enabled = false;
        field.from    = from;
        field.enabled = true;
        Selection.activeGameObject = go;
    }

    const string Building     = "Assets/Models/WesWrenAssets/City/building3.fbx";
    const string BuildingLODs = "Assets/Models/WesWrenAssets/City/LODs/building3 LODs.prefab";

    // today's building on the left, the one with LODs on the right, going away. The right ones switch by themselves
    [MenuItem( "Tools/Octahedral Imposter/Try the building" )]
    static void TryBuilding()
    {
        if ( !UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() ) {
            return;
        }

        var full = AssetDatabase.LoadAssetAtPath<GameObject>( Building );
        var lods = AssetDatabase.LoadAssetAtPath<GameObject>( BuildingLODs );
        var main = lods.transform.Find( "LOD0" ).GetComponent<MeshRenderer>().sharedMaterial;
        var cam  = NewLook( new Vector3( 0 , 90 , -160 ) );

        // about the middle one of Valley's eleven : same size, and standing up
        foreach (float z in new[] { 0f , 260f , 600f , 1200f , 2400f }) {
            float x = 90 + z * .16f;
            for ( int side = -1; side <= 1; side += 2 ) {
                var t = Instantiate( side < 0 ? full : lods ).transform;
                t.name       = side < 0 ? "today" : "with LODs";
                t.localScale = Vector3.one * 195.8f;
                t.rotation   = Quaternion.Euler( 90 , 0 , 0 );
                var r = t.GetComponentInChildren<MeshRenderer>();
                if ( side < 0 ) {
                    r.sharedMaterial = main;
                }
                t.position += new Vector3( x * side , 0 , z ) - new Vector3( r.bounds.center.x , r.bounds.min.y , r.bounds.center.z );
            }
        }

        if ( SceneView.lastActiveSceneView != null ) {
            SceneView.lastActiveSceneView.AlignViewToObject( cam.transform );
        }
    }

    // select building3s in a scene : each gets the LOD version in the same place , and is only switched off , not deleted. Undo brings it back
    [MenuItem( "Tools/Octahedral Imposter/Swap selected building3s for the LOD version" )]
    static void SwapBuildings()
    {
        var lods = AssetDatabase.LoadAssetAtPath<GameObject>( BuildingLODs );
        var mesh = lods.transform.Find( "LOD0" ).GetComponent<MeshFilter>().sharedMesh;
        int n = 0;
        foreach (var go in Selection.gameObjects) {
            var mf = go.GetComponent<MeshFilter>();
            if ( mf == null || mf.sharedMesh != mesh || go.GetComponentInParent<LODGroup>() != null ) {
                continue;
            }
            var t = ( (GameObject)PrefabUtility.InstantiatePrefab( lods , go.scene ) ).transform;
            Undo.RegisterCreatedObjectUndo( t.gameObject , "Swap buildings" );
            t.SetParent( go.transform.parent , false );
            t.localPosition = go.transform.localPosition;
            t.localRotation = go.transform.localRotation;
            t.localScale    = go.transform.localScale;
            t.name          = go.name + " LODs";
            Undo.RecordObject( go , "Swap buildings" );
            go.SetActive( false );
            n++;
        }
        Debug.Log( $"[Imposter] Swapped {n} building3s" );
    }

    // the copy that's already in the project ( the oak + pink flower came baked ) , or a new one
    static GameObject CopyOf( GameObject source , Settings s )
    {
        string path = AssetDatabase.GetAssetPath( source );
        var copy = AssetDatabase.LoadAssetAtPath<GameObject>( $"{Path.GetDirectoryName( path ).Replace( '\\' , '/' )}/Imposters/{source.name} Imposter.prefab" );
        if ( copy != null ) {
            return copy;
        }
        var b = Bake( source , s );
        return b != null ? MakeCopy( source , b , s ) : null;
    }

    // one LOD of a prefab and nothing else. lod -1 : the last
    static void Only( GameObject prefab , Vector3 at , int lod , Transform parent )
    {
        var go = Instantiate( prefab , at , Quaternion.identity , parent );
        go.name = prefab.name;
        var group = go.GetComponentInChildren<LODGroup>();
        var lods  = group.GetLODs();
        var show  = lods[lod < 0 ? lods.Length - 1 : lod].renderers;
        foreach (var r in go.GetComponentsInChildren<Renderer>( true )) {
            r.enabled = show.Contains( r );
        }
        DestroyImmediate( group );
    }
}
