using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

namespace Plants
{
// Any model becomes something you can paint and put in a biome: Bird Island > Terrain > Flowers and grass > Make one from any model ,
// or "From any model" where you add a plant , or right click on models in the project.
//
// It ends up as:
//   near      the model as one mesh , its textures and material colors kept in its corners. ( Every plant is drawn with the same
//             material , that's what makes thousands of them cheap. )
//   middle    its own next LOD , or else the same with fewer triangles
//   far       an octahedral imposter ( OctaImposterBaker )
// and a normal prefab with those three , to place by hand. All of it in Prefabs/Plants/Made , and the plant itself with the others.
// Made again under the same name it's replaced , and how it grows stays as you had it.
public class PlantMaker : EditorWindow
{
    public enum Colors { WhateverItHas , OnlyItsVertexColors , OnlyItsMaterials }

    [Serializable] public class How
    {
        public string name = "";
        public float  tall = 4f;                // units , about
        public Colors colors = Colors.WhateverItHas;
        public float  bright = .7f;             // materials and textures only
        public int    near = 3000 , middle = 700;
        public bool   takesRoom , stiff , middleOfIt;
        public int    views = 16 , pixels = 96;
    }

    const string Field = "Assets/Prefabs/Models/Extra/Flowers/Imposters/flowerPink Field.mat";      // what all of them are drawn with
    const string Made  = "Assets/Prefabs/Plants/Made";

    GameObject model;
    How        how = new How();
    string     says = "";
    Action<PlantSO> then;
    Vector2    scroll;

    [MenuItem( "Bird Island/Terrain/Flowers and grass/Make one from any model" )]
    static void Open() => Open( null );
    public static void Open( Action<PlantSO> then )
    {
        var w = GetWindow<PlantMaker>( "Plant from a model" );
        w.then = then;
        if ( w.model == null && Selection.activeObject is GameObject g && EditorUtility.IsPersistent( g ) ) w.Pick( g );
    }

    [MenuItem( "Assets/Make a plant for biomes" , true )] static bool CanThese() => Selection.gameObjects.Any( EditorUtility.IsPersistent );
    [MenuItem( "Assets/Make a plant for biomes" )]
    static void These()
    {
        GameObject[] all = Selection.gameObjects.Where( EditorUtility.IsPersistent ).ToArray();
        if ( all.Length == 1 ) { Open( null ); GetWindow<PlantMaker>().Pick( all[0] ); return; }
        foreach ( GameObject g in all ) try { Make( g , Guess( g ) , out _ ); } catch ( Exception e ) { Debug.LogError( "[Plants] " + g.name + ": " + e.Message , g ); }
    }

    void Pick( GameObject g ) { model = g; says = ""; if ( g != null ) how = Guess( g ); Repaint(); }

    void OnGUI()
    {
        scroll = EditorGUILayout.BeginScrollView( scroll );
        var g = (GameObject)EditorGUILayout.ObjectField( new GUIContent( "Model" , "Any prefab or model file: a tree , a rock , a mushroom , a lamp post" ) , model , typeof( GameObject ) , false );
        if ( g != model ) Pick( g );
        if ( model == null ) { EditorGUILayout.HelpBox( "Drag any prefab or model file in here." , MessageType.Info ); EditorGUILayout.EndScrollView(); return; }

        Texture seen = AssetPreview.GetAssetPreview( model );
        if ( seen != null ) GUI.DrawTexture( GUILayoutUtility.GetRect( 100 , 120 ) , seen , ScaleMode.ScaleToFit );

        how.name  = EditorGUILayout.TextField( "Name" , how.name );
        how.tall  = Mathf.Max( .05f , EditorGUILayout.FloatField( new GUIContent( "How tall" , "In units , about: they come a bit bigger and smaller" ) , how.tall ) );
        how.takesRoom  = EditorGUILayout.Toggle( new GUIContent( "Takes room" , "The others in a biome don't stand under it. For trees , shrubs , rocks" ) , how.takesRoom );
        how.stiff      = EditorGUILayout.Toggle( new GUIContent( "Stiff" , "It doesn't lean when a bird flies by. For rocks and things that aren't plants" ) , how.stiff );
        how.middleOfIt = EditorGUILayout.Toggle( new GUIContent( "Stands on its middle" , "Its foot is the middle of its underside. Off = where the model has its own zero" ) , how.middleOfIt );
        how.colors     = (Colors)EditorGUILayout.Popup( new GUIContent( "Colors from" , "They end up in the corners of its triangles , so small detail in a texture gets softer" ) , (int)how.colors , new[] { "Whatever it has" , "Its vertex colors" , "Its materials and textures" } );
        if ( how.colors != Colors.OnlyItsVertexColors ) how.bright = EditorGUILayout.Slider( new GUIContent( "Brightness" , "For colors out of materials and textures" ) , how.bright , .1f , 2f );
        GUILayout.Space( 4 );
        GUILayout.Label( "LODs" , EditorStyles.boldLabel );
        how.near   = Mathf.Max( 12 , EditorGUILayout.IntField( new GUIContent( "Triangles near" , "About this many at most" ) , how.near ) );
        how.middle = Mathf.Max( 12 , EditorGUILayout.IntField( new GUIContent( "Triangles in the middle" , "About this many at most. If the model has LODs of its own , the one that fits is used" ) , how.middle ) );
        how.views  = EditorGUILayout.IntSlider( new GUIContent( "Imposter views" , "A side. More is smoother when you fly round it" ) , how.views , 6 , 24 );
        how.pixels = EditorGUILayout.IntPopup( "Imposter pixels" , how.pixels , new[] { "48" , "64" , "96" , "128" , "192" } , new[] { 48 , 64 , 96 , 128 , 192 } );
        GUILayout.Space( 6 );
        bool there = File.Exists( PathOf( how.name ) );
        using ( new EditorGUI.DisabledScope( Clean( how.name ) == "" || Application.isPlaying ) )
            if ( GUILayout.Button( there ? "Make it again ( how it grows stays )" : "Make it" , GUILayout.Height( 30 ) ) ) EditorApplication.delayCall += Go;
        if ( says != "" ) EditorGUILayout.HelpBox( says , MessageType.None );
        EditorGUILayout.EndScrollView();
    }

    void Go()
    {
        string path = PathOf( how.name );
        // one that wasn't made in here has its own meshes: don't write over it without asking
        if ( AssetDatabase.LoadAssetAtPath<PlantSO>( path ) is PlantSO old && !AssetDatabase.GetAssetPath( old.mesh ).StartsWith( Made ) && !EditorUtility.DisplayDialog( "Plants" , "There's already a plant called " + old.name + " that wasn't made from a model here. Give it this model instead?" , "Yes" , "No" ) ) return;
        try {
            PlantSO p = Make( model , how , out says );
            Selection.activeObject = p; EditorGUIUtility.PingObject( p );
            then?.Invoke( p ); then = null;
        } catch ( Exception e ) { says = e.Message; Debug.LogException( e ); }
        Repaint();
    }

    static string Clean( string n ) { foreach ( char c in Path.GetInvalidFileNameChars() ) n = n.Replace( c , ' ' ); return n.Trim(); }
    static string PathOf( string n ) => "Assets/Prefabs/Plants/" + Clean( n ) + ".asset";

    static How Guess( GameObject g )
    {
        var h = new How { name = g.name };
        List<PlantMesh> l = Read( g , h );
        if ( l.Count == 0 ) return h;
        l[0].Box( out Vector3 lo , out Vector3 hi );
        Vector3 s = hi - lo;
        h.tall      = (float)Math.Round( Mathf.Max( .05f , s.y ) , 2 );
        h.takesRoom = Mathf.Max( s.x , s.z ) > 1.5f && s.y > 1f;
        // its own zero can be anywhere: only when that's under it , like the bottom of a trunk , it's its foot
        h.middleOfIt = lo.x > 0f || hi.x < 0f || lo.z > 0f || hi.z < 0f;
        return h;
    }

    // ── making it ────────────────────────────────────────────────────────────────────────────────
    public static PlantSO Make( GameObject model , How how , out string says )
    {
        var field = AssetDatabase.LoadAssetAtPath<Material>( Field );
        if ( field == null || field.parent == null ) throw new Exception( "The material all plants are drawn with isn't at " + Field );
        List<PlantMesh> lods = Read( model , how );
        if ( lods.Count == 0 ) throw new Exception( model.name + " has no meshes in it." );
        int had = Count( model );
        PlantMesh near = lods[0].Fewer( how.near );
        // its own next one , if that's really less and not too much
        PlantMesh middle = lods.Skip( 1 ).FirstOrDefault( l => l.Triangles <= how.middle * 1.3f && l.Triangles < near.Triangles * .75f && l.Triangles > how.middle * .2f );
        bool own = middle != null;
        middle ??= near.Fewer( how.middle );
        if ( middle.Triangles > near.Triangles * .8f ) middle = null;       // it's small enough as it is

        // one unit tall , standing on its foot
        near.Box( out Vector3 lo , out Vector3 hi );
        float   tall = Mathf.Max( hi.y - lo.y , 1e-5f );
        Vector3 foot = new Vector3( how.middleOfIt ? ( lo.x + hi.x ) * .5f : 0f , lo.y , how.middleOfIt ? ( lo.z + hi.z ) * .5f : 0f );
        near.Stand( foot , 1f / tall );
        if ( middle != null && middle != near ) middle.Stand( foot , 1f / tall );

        string name = Clean( how.name ) , folder = Made + "/" + name;
        Directory.CreateDirectory( folder + "/Imposters" ); AssetDatabase.Refresh();
        Mesh nearMesh = Save( near , folder + "/" + name + " near.asset" ) , middleMesh = middle != null ? Save( middle , folder + "/" + name + " middle.asset" ) : null;

        // a normal prefab with its LODs: the imposter is made from that , and you can place it by hand
        string prefab = folder + "/" + name + ".prefab";
        var go = new GameObject( name ) { hideFlags = HideFlags.HideAndDontSave };
        OctaImposterBaker.Baked baked;
        var set = new OctaImposterBaker.Settings { views = how.views , pixels = how.pixels };
        try {
            var levels = new List<LOD>();
            void Level( string n , Mesh m , float until ) {
                var o = new GameObject( n ); o.transform.SetParent( go.transform , false );
                o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = field.parent;
                levels.Add( new LOD( until , new Renderer[] { r } ) );
            }
            Level( "Near" , nearMesh , middleMesh != null ? .35f : .12f );
            if ( middleMesh != null ) Level( "Middle" , middleMesh , .12f );
            var group = go.AddComponent<LODGroup>(); group.SetLODs( levels.ToArray() ); group.RecalculateBounds();
            go.hideFlags = HideFlags.None;
            var saved = PrefabUtility.SaveAsPrefabAsset( go , prefab );
            baked = OctaImposterBaker.Bake( saved , set );
        } finally { DestroyImmediate( go ); }
        if ( baked == null || baked.material == null ) throw new Exception( "The imposter couldn't be made. The console says why." );
        OctaImposterBaker.PutInPrefab( prefab , baked , set );

        // the imposter's material again , for when it's drawn as one of thousands
        string far = folder + "/Imposters/" + name + " Field Imposter.mat";
        Material farMaterial = AssetDatabase.LoadAssetAtPath<Material>( far );
        if ( farMaterial == null ) { AssetDatabase.CopyAsset( AssetDatabase.GetAssetPath( baked.material ) , far ); farMaterial = AssetDatabase.LoadAssetAtPath<Material>( far ); }
        else { string n = farMaterial.name; EditorUtility.CopySerialized( baked.material , farMaterial ); farMaterial.name = n; }
        farMaterial.SetFloat( "_Field" , 1f ); farMaterial.EnableKeyword( "_FIELD" ); farMaterial.enableInstancing = true;
        EditorUtility.SetDirty( farMaterial );

        string path = PathOf( name );
        PlantSO p = AssetDatabase.LoadAssetAtPath<PlantSO>( path );
        bool isNew = p == null;
        if ( isNew ) { p = CreateInstance<PlantSO>(); }
        else Undo.RecordObject( p , "Make a plant" );
        p.mesh = nearMesh; p.meshScale = 1f; p.middleMesh = middleMesh; p.imposterQuad = baked.quad; p.meshMaterial = field; p.imposterMaterial = farMaterial;
        p.size = new Vector2( how.tall * .75f , how.tall * 1.25f );
        p.takesRoom = how.takesRoom;
        p.bends = how.stiff ? 0f : how.tall > 5f ? .3f : 1f;
        float around = ( nearMesh.bounds.extents.x + nearMesh.bounds.extents.z ) * .5f * how.tall;
        p.swapAt   = Mathf.Clamp( Mathf.Max( how.tall , around * 2f ) * 12f , 35f , 220f );
        p.middleAt = p.swapAt * .4f;
        if ( isNew ) {
            bool big = how.tall > 4f || how.takesRoom;
            p.perHundred   = Mathf.Clamp( Mathf.Round( 1500f / ( Mathf.PI * around * around + .01f ) ) , 4f , 900f );     // where it's full they cover a seventh of the ground
            p.noiseDensity = .4f;
            p.matchNormal  = how.stiff ? .8f : big ? .1f : .3f;
            p.endsAt       = big ? 2500f : 1200f;
            if ( big ) { p.growFrom = 400f; p.grow = .1f; p.biggest = 1.5f; p.thinOut = 1f; p.shadowsTo = 220f; }
            p.feedsAt = new Vector3( 0f , .8f , 0f );
            AssetDatabase.CreateAsset( p , path );
        }
        EditorUtility.SetDirty( p );
        AssetDatabase.SaveAssets();
        p.Remade();
        says = "Made " + name + ".\nNear: " + nearMesh.GetIndexCount( 0 ) / 3 + " triangles" + ( had > near.Triangles ? " ( the model has " + had.ToString( "N0" ) + " )" : "" )
             + "\nMiddle: " + ( middleMesh == null ? "none , it's small enough" : middleMesh.GetIndexCount( 0 ) / 3 + ( own ? " , its own LOD" : "" ) + " , from " + Mathf.RoundToInt( p.middleAt ) + " units" )
             + "\nFar: imposter , from " + Mathf.RoundToInt( p.swapAt ) + " units";
        return p;
    }

    // The painted trees were made out of the smallest LODs of their models. This gives them the best one up close and the next one
    // in the middle. They stay where they are , as big as they were , with the same imposters.
    [MenuItem( "Bird Island/Terrain/Flowers and grass/Give the trees all their detail" )]
    static void AllTheirDetail()
    {
        foreach ( string name in new[] { "Cypress" , "Birch" , "Oak" , "Shrub" } ) {
            var p = AssetDatabase.LoadAssetAtPath<PlantSO>( PathOf( name ) );
            var model = AssetDatabase.LoadAssetAtPath<GameObject>( "Assets/Prefabs/Models/Extra/Tree/" + ( name == "Cypress" ? "cypress" : name ) + "_01.prefab" );
            if ( p == null || p.mesh == null || model == null ) { Debug.LogWarning( "[Plants] " + name + ": the plant or its model isn't there." ); continue; }
            List<PlantMesh> lods = Read( model , new How { colors = Colors.OnlyItsVertexColors } ).OrderByDescending( l => l.Triangles ).ToList();
            if ( lods.Count == 0 ) { Debug.LogWarning( "[Plants] " + name + ": its model has no meshes." , model ); continue; }
            PlantMesh near = lods[0] , middle = lods.Skip( 1 ).FirstOrDefault( l => l.Triangles <= Mathf.Min( near.Triangles * .6f , 4500f ) );
            // the plants are in the prefab's own units , without the scale it's placed with
            float one = 1f / model.transform.localScale.y;
            near.Stand( Vector3.zero , one ); middle?.Stand( Vector3.zero , one );
            near.Box( out Vector3 lo , out Vector3 hi );
            float was = p.mesh.bounds.size.y , now = hi.y - lo.y;
            if ( now < was * .8f || now > was * 1.25f ) { Debug.LogWarning( "[Plants] " + name + " would be " + now + " tall instead of " + was + " , so it stays as it is." , p ); continue; }
            uint had = p.mesh.GetIndexCount( 0 ) / 3;
            string folder = Made + "/" + name;
            Directory.CreateDirectory( folder ); AssetDatabase.Refresh();
            Undo.RecordObject( p , "Detail of the trees" );
            p.mesh       = Save( near , folder + "/" + name + " near.asset" );
            p.middleMesh = middle != null ? Save( middle , folder + "/" + name + " middle.asset" ) : null;
            p.middleAt   = 25f;
            EditorUtility.SetDirty( p );
            p.Remade();
            Debug.Log( "[Plants] " + name + ": " + near.Triangles + " triangles up close" + ( middle != null ? " , " + middle.Triangles + " from " + p.middleAt + " units" : "" ) + " , imposter from " + p.swapAt + " ( it had " + had + " )" , p );
        }
        AssetDatabase.SaveAssets();
        SceneView.RepaintAll();
    }

    static Mesh Save( PlantMesh m , string path )
    {
        Mesh to = AssetDatabase.LoadAssetAtPath<Mesh>( path ); bool isNew = to == null;
        if ( isNew ) to = new Mesh(); else to.Clear();
        if ( m.at.Count > 65535 ) to.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        to.SetVertices( m.at ); to.SetNormals( m.up ); to.SetUVs( 0 , m.uv ); to.SetColors( m.color ); to.SetTriangles( m.tris , 0 );
        to.RecalculateBounds(); to.RecalculateTangents(); to.Optimize();
        if ( isNew ) AssetDatabase.CreateAsset( to , path ); else EditorUtility.SetDirty( to );
        return to;
    }

    // ── reading any model ────────────────────────────────────────────────────────────────────────
    // Its LODs , best first , each as one mesh. A model without them has one.
    static List<PlantMesh> Read( GameObject model , How how )
    {
        // under something that's off , so none of its scripts wake up
        var off = new GameObject( "off" ) { hideFlags = HideFlags.HideAndDontSave }; off.SetActive( false );
        var pictures = new Dictionary<Texture , Color[]>();
        try {
            GameObject g = Instantiate( model , off.transform );
            g.transform.localPosition = Vector3.zero;
            var group = g.GetComponentInChildren<LODGroup>( true );
            var sets = new List<Renderer[]>();
            if ( group != null ) foreach ( LOD l in group.GetLODs() ) sets.Add( l.renderers );
            if ( sets.Count == 0 || !sets[0].Any( IsMesh ) ) { sets.Clear(); sets.Add( g.GetComponentsInChildren<Renderer>( true ).Where( r => r.enabled && On( r.transform , g.transform ) ).ToArray() ); }
            var to = new List<PlantMesh>();
            foreach ( Renderer[] s in sets ) {
                var all = new PlantMesh();
                foreach ( Renderer r in s ) if ( IsMesh( r ) ) Read( r , off.transform , how , pictures , all );
                if ( all.Triangles > 0 ) to.Add( all );
            }
            return to;
        } finally { DestroyImmediate( off ); }
    }

    static int Count( GameObject g ) { var l = g.GetComponentInChildren<LODGroup>( true ); int n = 0; foreach ( Renderer r in l != null && l.lodCount > 0 ? l.GetLODs()[0].renderers : g.GetComponentsInChildren<Renderer>( true ) ) if ( IsMesh( r ) ) for ( int s = 0; s < MeshOf( r ).subMeshCount; s++ ) n += (int)MeshOf( r ).GetIndexCount( s ) / 3; return n; }
    static bool On( Transform t , Transform top ) { for ( ; t != null && t != top; t = t.parent ) if ( !t.gameObject.activeSelf ) return false; return true; }
    static Mesh MeshOf( Renderer r ) => r is SkinnedMeshRenderer s ? s.sharedMesh : r is MeshRenderer && r.TryGetComponent( out MeshFilter f ) ? f.sharedMesh : null;
    static bool IsMesh( Renderer r ) => r != null && MeshOf( r ) != null && !r.sharedMaterials.Any( m => m != null && m.IsKeywordEnabled( "_IMPOSTER" ) );

    static void Read( Renderer r , Transform root , How how , Dictionary<Texture , Color[]> pictures , PlantMesh into )
    {
        Mesh mesh = MeshOf( r );
        Matrix4x4 m = root.worldToLocalMatrix * r.transform.localToWorldMatrix , turn = m.inverse.transpose;
        bool inside = m.determinant < 0f;
        using ( var read = MeshUtility.AcquireReadOnlyMeshData( mesh ) ) {
            Mesh.MeshData d = read[0]; int n = d.vertexCount;
            if ( n == 0 ) return;
            using var at = new NativeArray<Vector3>( n , Allocator.TempJob ); using var up = new NativeArray<Vector3>( n , Allocator.TempJob ); using var uv = new NativeArray<Vector2>( n , Allocator.TempJob ); using var color = new NativeArray<Color>( n , Allocator.TempJob );
            bool hasUp = d.HasVertexAttribute( UnityEngine.Rendering.VertexAttribute.Normal ) , hasUv = d.HasVertexAttribute( UnityEngine.Rendering.VertexAttribute.TexCoord0 ) , hasColor = d.HasVertexAttribute( UnityEngine.Rendering.VertexAttribute.Color );
            d.GetVertices( at ); if ( hasUp ) d.GetNormals( up ); if ( hasUv ) d.GetUVs( 0 , uv ); if ( hasColor ) d.GetColors( color );
            // colors that are all the same say nothing
            bool painted = false; for ( int i = 1; hasColor && !painted && i < n; i++ ) painted = Mathf.Abs( color[i].r - color[0].r ) + Mathf.Abs( color[i].g - color[0].g ) + Mathf.Abs( color[i].b - color[0].b ) > .02f;

            for ( int s = 0; s < d.subMeshCount; s++ ) {
                if ( d.GetSubMesh( s ).topology != MeshTopology.Triangles || d.GetSubMesh( s ).indexCount == 0 ) continue;
                Material mat = r.sharedMaterials.Length == 0 ? null : r.sharedMaterials[Mathf.Min( s , r.sharedMaterials.Length - 1 )];
                bool ours = mat != null && mat.HasProperty( "_ImposterColor" );       // the island's own shader only looks at vertex colors
                bool vertex = hasColor && how.colors != Colors.OnlyItsMaterials && ( painted || ours || how.colors == Colors.OnlyItsVertexColors );
                Texture2D tex = ours || how.colors == Colors.OnlyItsVertexColors || !hasUv ? null : Picture( mat , out _ );
                Color flat = vertex || mat == null ? Color.white : Tint( mat ) * how.bright;
                if ( vertex && tex != null ) flat = Color.white * how.bright;

                var part = new PlantMesh();
                using ( var t = new NativeArray<int>( d.GetSubMesh( s ).indexCount , Allocator.TempJob ) ) {
                    d.GetIndices( t , s );
                    for ( int i = 0; i + 2 < t.Length; i += 3 ) { part.tris.Add( t[i] ); part.tris.Add( t[inside ? i + 2 : i + 1] ); part.tris.Add( t[inside ? i + 1 : i + 2] ); }
                }
                for ( int i = 0; i < n; i++ ) {
                    part.at.Add( m.MultiplyPoint3x4( at[i] ) ); part.up.Add( hasUp ? turn.MultiplyVector( up[i] ).normalized : Vector3.zero );
                    part.uv.Add( hasUv ? uv[i] : new Vector2( at[i].x + at[i].z , at[i].y ) );
                    Color c = vertex ? color[i] : Color.white; part.color.Add( new Color( c.r * flat.r , c.g * flat.g , c.b * flat.b , 1f ) );
                }
                part.Tidy();
                if ( !hasUp ) Normals( part );
                if ( tex != null ) {
                    bool cut = mat.renderQueue >= 2450 || mat.IsKeywordEnabled( "_ALPHATEST_ON" ) || mat.shader.name.IndexOf( "cutout" , StringComparison.OrdinalIgnoreCase ) >= 0 || mat.shader.name.IndexOf( "leaf" , StringComparison.OrdinalIgnoreCase ) >= 0;
                    if ( !pictures.TryGetValue( tex , out Color[] px ) ) pictures[tex] = px = Pixels( tex );
                    Picture( mat , out string prop );
                    Vector2 tile = mat.GetTextureScale( prop ) , from = mat.GetTextureOffset( prop );
                    part.Finer( cut ? 40000 : 12000 );        // what's too much is taken out again later
                    part.Paint( u => Look( px , Vector2.Scale( u , tile ) + from ) , cut );
                }
                into.Add( part );
            }
        }
    }

    static void Normals( PlantMesh p )
    {
        for ( int t = 0; t < p.tris.Count; t += 3 ) { Vector3 a = p.at[p.tris[t]] , c = Vector3.Cross( p.at[p.tris[t + 1]] - a , p.at[p.tris[t + 2]] - a ); for ( int k = 0; k < 3; k++ ) p.up[p.tris[t + k]] += c; }
        for ( int i = 0; i < p.up.Count; i++ ) p.up[i] = p.up[i].normalized;
    }

    static readonly string[] pictureNames = { "_MainTex" , "_BaseMap" , "_BaseColorMap" , "_Albedo" , "baseColorTexture" , "_BaseColorTexture" } , tintNames = { "_Color" , "_BaseColor" , "_TintColor" , "baseColorFactor" };
    static Texture2D Picture( Material m , out string prop )
    {
        prop = null;
        if ( m != null ) foreach ( string n in pictureNames ) if ( m.HasProperty( n ) && m.GetTexture( n ) is Texture2D t ) { prop = n; return t; }
        return null;
    }
    static Color Tint( Material m ) { foreach ( string n in tintNames ) if ( m.HasProperty( n ) ) return m.GetColor( n ).linear; return Color.white; }

    // ── a texture's colors , whether it can be read or not , as the shader sees them ( linear )
    const int PX = 256;
    static Color[] Pixels( Texture2D t )
    {
        RenderTexture to = RenderTexture.GetTemporary( PX , PX , 0 , RenderTextureFormat.ARGBFloat , RenderTextureReadWrite.Linear ) , on = RenderTexture.active;
        Graphics.Blit( t , to );
        RenderTexture.active = to;
        var r = new Texture2D( PX , PX , TextureFormat.RGBAFloat , false , true );
        r.ReadPixels( new Rect( 0 , 0 , PX , PX ) , 0 , 0 ); r.Apply();
        RenderTexture.active = on; RenderTexture.ReleaseTemporary( to );
        Color[] c = r.GetPixels(); DestroyImmediate( r );
        return c;
    }
    static Color Look( Color[] c , Vector2 u ) => c[Mathf.Clamp( (int)( Mathf.Repeat( u.y , 1f ) * PX ) , 0 , PX - 1 ) * PX + Mathf.Clamp( (int)( Mathf.Repeat( u.x , 1f ) * PX ) , 0 , PX - 1 )];
}
}
