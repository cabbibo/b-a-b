using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

/*

    Bird Island > Terrain > Wind Layers

    Flat sheets of wind up in the air , painted like the ground wind.

        Add Layer , drag its handle up and down in the Scene view , pick how many arrows it has , turn on Paint.

    Not painting : every layer has a handle to drag. Painting : the brush is on the picked layer.
    The brushes and keys are the Terrain Painter's : hold C = reverse , Alt + drag = orbit , Ctrl+Z = undo.
    The paint saves itself after every stroke. The layers themselves are in the scene , so save that too.

*/
public class WindLayersWindow : EditorWindow
{
    static readonly int[]    Sizes     = { 16 , 32 , 64 , 128 , 256 , 512 };
    static readonly string[] SizeNames = { "16" , "32" , "64" , "128" , "256" , "512" };
    static readonly string[] Brushes   =
    {
        "Direction (drag the way the wind goes)" , "Up / Down (drag up or down on screen)" , "Calm (towards no wind)" , "Strengthen"
    };

    const string Folder = "Assets/Terrains/Data";


    IslandData island;
    WindLayer  picked;

    bool  painting;
    public static bool Brushing => System.Array.Exists( Resources.FindObjectsOfTypeAll<WindLayersWindow>() , w => w.painting );
    int   brush;
    float size    = 400;
    float opacity = 1;
    bool  reverse;

    bool  showLayers = true;
    bool  showMix;
    float mixSpacing = 80;

    // the stroke
    bool    hasHit;
    bool    stroking;
    Vector3 hit;
    Vector3 last;
    Vector2 screen;

    Material                    arrows;
    readonly List<MaterialPropertyBlock> blocks = new List<MaterialPropertyBlock>();
    Vector2                     scroll;


    [MenuItem( "Bird Island/Terrain/Wind Layers" )]
    public static void Open() => GetWindow<WindLayersWindow>( "Wind Layers" ).Show();

    public static void Open( WindLayer layer )
    {
        var w = GetWindow<WindLayersWindow>( "Wind Layers" );
        w.picked = layer;
        w.Show();
    }


    void OnEnable()
    {
        SceneView.duringSceneGui += OnSceneGUI;
        Camera.onPreCull += Draw;
        Undo.undoRedoPerformed += OnUndo;
    }

    void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        Camera.onPreCull -= Draw;
        Undo.undoRedoPerformed -= OnUndo;
        if ( arrows != null ) DestroyImmediate( arrows );
    }

    void OnUndo()
    {
        Refresh();
        Repaint();
    }

    void OnHierarchyChange() => Repaint();

    void Refresh()
    {
        if ( Layers != null ) Layers.Refresh();
        SceneView.RepaintAll();
    }


    WindLayers Layers => LayersOf( island );
    public static WindLayers LayersOf( IslandData island ) => island != null ? island.GetComponentInChildren<WindLayers>( true ) : null;

    Vector3 MapAt   => island.transform.position;
    Vector3 MapSize => island.terrain.terrainData.size;

    List<WindLayer> All() => All( island );

    // lowest first , the ones that are off too
    public static List<WindLayer> All( IslandData island )
    {
        var all    = new List<WindLayer>();
        var layers = LayersOf( island );
        if ( layers != null ) all.AddRange( layers.GetComponentsInChildren<WindLayer>( true ) );
        all.Sort( ( a , b ) => a.Height.CompareTo( b.Height ) );
        return all;
    }

    bool FindIsland()
    {
        if ( picked != null && picked.GetComponentInParent<IslandData>( true ) is IslandData own ) island = own;
        if ( island != null && island.terrain != null ) return true;

        island = null;
        foreach ( var i in FindObjectsOfType<IslandData>() ) {
            if ( i.terrain != null ) { island = i; break; }
        }

        return island != null;
    }


    /*
        ------------------------------------------------------------
        Window
        ------------------------------------------------------------
    */

    void OnGUI()
    {
        if ( !FindIsland() ) {
            EditorGUILayout.HelpBox( "Open an island scene first ( it needs an IslandData with a terrain )." , MessageType.Info );
            return;
        }

        scroll = EditorGUILayout.BeginScrollView( scroll );
        GUILayout.Label( island.name , EditorStyles.boldLabel );

        var all = All();
        if ( picked == null && all.Count > 0 ) picked = all[0];

        // highest at the top , like in the scene
        for ( int i = all.Count - 1; i >= 0; i-- ) Row( all[i] );

        using ( new EditorGUI.DisabledScope( Application.isPlaying ) ) {
            if ( GUILayout.Button( "Add Layer" , GUILayout.Height( 26 ) ) ) Add();
        }

        if ( picked != null ) {
            EditorGUILayout.Space();
            Picked();
        }

        if ( Layers != null ) {
            EditorGUILayout.Space();
            Mixing();
        }

        EditorGUILayout.EndScrollView();
    }

    void Row( WindLayer layer )
    {
        var old = GUI.backgroundColor;
        if ( layer == picked ) GUI.backgroundColor = new Color( .55f , .8f , 1f );

        using ( new EditorGUILayout.HorizontalScope( EditorStyles.helpBox ) ) {
            GUI.backgroundColor = old;

            bool on = EditorGUILayout.Toggle( layer.gameObject.activeSelf , GUILayout.Width( 18 ) );
            if ( on != layer.gameObject.activeSelf ) {
                Undo.RecordObject( layer.gameObject , "Wind Layer on / off" );
                layer.gameObject.SetActive( on );
                Changed( layer.gameObject );
            }

            if ( GUILayout.Button( layer.name , EditorStyles.label ) ) {
                picked = layer;
                SceneView.RepaintAll();
            }

            EditorGUI.BeginChangeCheck();
            float height = EditorGUILayout.DelayedFloatField( layer.Height , GUILayout.Width( 60 ) );
            if ( EditorGUI.EndChangeCheck() ) { MoveTo( layer , height ); Repaint(); }
            GUILayout.Label( "m" , GUILayout.Width( 16 ) );

            using ( new EditorGUI.DisabledScope( Application.isPlaying ) ) {
                if ( GUILayout.Button( "x" , GUILayout.Width( 20 ) ) ) {
                    var go = layer.gameObject;
                    if ( layer == picked ) { picked = null; painting = false; }
                    Undo.DestroyObjectImmediate( go ); // ( its paint file stays , so undo can bring it back )
                    Refresh();
                    GUIUtility.ExitGUI();
                }
            }
        }
    }

    void Picked()
    {
        Settings( picked );

        EditorGUILayout.Space();

        var old = GUI.backgroundColor;
        GUI.backgroundColor = painting ? new Color( .4f , 1f , .5f ) : old;
        if ( GUILayout.Button( painting ? "PAINTING " + picked.name + " ( click to stop )" : "Paint " + picked.name , GUILayout.Height( 32 ) ) ) {
            painting = !painting;
            SceneView.RepaintAll();
        }
        GUI.backgroundColor = old;

        if ( painting && !picked.isActiveAndEnabled ) EditorGUILayout.HelpBox( "This layer's off , so you won't see it." , MessageType.Warning );

        brush   = EditorGUILayout.Popup( "Brush" , brush , Brushes );
        size    = EditorGUILayout.Slider( "Size" , size , 1 , 2000 );
        opacity = EditorGUILayout.Slider( "Opacity" , opacity , 0 , 1 );
        EditorGUILayout.HelpBox( "Hold C to paint the opposite way. Alt + drag still orbits." , MessageType.None );

        using ( new EditorGUI.DisabledScope( picked.map == null ) ) {
            if ( GUILayout.Button( "Reset To Flat" ) ) {
                OwnMap( picked );
                Undo.RegisterCompleteObjectUndo( picked.map , "Flatten wind layer" );
                picked.map.Clear();
                Save( picked.map );
                Refresh();
            }
        }
    }

    // also what its inspector shows
    public static void Settings( WindLayer layer )
    {
        EditorGUI.BeginChangeCheck();
        string name = EditorGUILayout.DelayedTextField( "Name" , layer.name );
        if ( EditorGUI.EndChangeCheck() && name != "" ) {
            Undo.RecordObject( layer.gameObject , "Rename wind layer" );
            layer.name = name;
            Changed( layer.gameObject );
        }

        if ( layer.map != null ) {
            int now  = System.Array.IndexOf( Sizes , layer.map.Width );
            int next = EditorGUILayout.Popup( "Resolution" , now , SizeNames );
            if ( next != now ) {
                OwnMap( layer );
                Undo.RegisterCompleteObjectUndo( layer.map , "Wind layer resolution" );
                layer.map.Resize( Sizes[next] );
                Save( layer.map );
                Changed( layer.gameObject );
            }

            var data = layer.GetComponentInParent<IslandData>( true );
            if ( data != null && data.terrain != null ) {
                int kb = layer.map.Width * layer.map.Width * 12 / 1024;
                EditorGUILayout.LabelField( " " , "an arrow every " + Mathf.RoundToInt( data.terrain.terrainData.size.x / layer.map.Width ) + " m , " + kb + " KB" , EditorStyles.miniLabel );
            }
        }

        EditorGUI.BeginChangeCheck();
        float strength = EditorGUILayout.Slider( "Strength" , layer.strength , 0 , 5 );
        if ( EditorGUI.EndChangeCheck() ) {
            Undo.RecordObject( layer , "Wind layer strength" );
            layer.strength = strength;
            Changed( layer );
        }
    }

    void Mixing()
    {
        var l = Layers;

        GUILayout.Label( "The mix" , EditorStyles.boldLabel );
        EditorGUI.BeginChangeCheck();
        float reach = EditorGUILayout.FloatField( new GUIContent( "Ground Reach" , "How high the ground wind goes , if there isn't a layer closer than that" ) , l.groundReach );
        float fade  = EditorGUILayout.FloatField( new GUIContent( "Fade Above" , "How far over the highest layer its wind goes" ) , l.fadeAbove );
        var   blend = (WindLayers.Blend)EditorGUILayout.EnumPopup( new GUIContent( "Blend" , "Slerp : turns from one layer's direction to the next and stays strong. Lerp : opposite winds cancel out half way" ) , l.blend );
        float push  = EditorGUILayout.FloatField( new GUIContent( "Push" , "How hard the layers push the bird" ) , l.push );
        if ( EditorGUI.EndChangeCheck() ) {
            Undo.RecordObject( l , "Wind layers mix" );
            l.groundReach = Mathf.Max( reach , 0 );
            l.fadeAbove   = Mathf.Max( fade , 0 );
            l.push        = push;
            l.blend       = blend;
            Changed( l );
        }

        EditorGUILayout.Space();
        GUILayout.Label( "Show" , EditorStyles.boldLabel );
        EditorGUI.BeginChangeCheck();
        showLayers = EditorGUILayout.Toggle( new GUIContent( "What I Painted" , "Every layer that's on. The picked one's brightest" ) , showLayers );
        showMix    = EditorGUILayout.Toggle( new GUIContent( "What You'd Feel" , "The ground and the layers mixed , in a box round where you're looking" ) , showMix );
        if ( showMix ) mixSpacing = EditorGUILayout.Slider( "Space Between" , mixSpacing , 10 , 300 );
        if ( EditorGUI.EndChangeCheck() ) SceneView.RepaintAll();
    }

    public static void Changed( Object o )
    {
        EditorUtility.SetDirty( o );
        var go = o as GameObject ?? ( o as Component )?.gameObject;
        if ( go != null ) {
            if ( !Application.isPlaying ) EditorSceneManager.MarkSceneDirty( go.scene );
            var layers = go.GetComponentInParent<WindLayers>( true );
            if ( layers != null && layers.isActiveAndEnabled ) layers.Refresh();
        }

        SceneView.RepaintAll();
    }


    /*
        ------------------------------------------------------------
        Layers and their files
        ------------------------------------------------------------
    */

    void Add()
    {
        picked = Add( island );
        Refresh();
    }

    // over the last one , or a bit over the ground in the middle of what you're looking at
    public static WindLayer Add( IslandData island )
    {
        var   all    = All( island );
        float height = all.Count > 0 ? all[all.Count - 1].Height + 200 : GroundAt( island , LookingAt( island ) ) + 150;

        var layer = AddLayer( island , "Wind Layer " + ( all.Count + 1 ) , height , 64 );
        Undo.RegisterCreatedObjectUndo( layer.gameObject , "Add wind layer" );
        return layer;
    }

    public static WindLayer AddLayer( IslandData island , string name , float height , int resolution )
    {
        var layers = island.GetComponentInChildren<WindLayers>( true );
        if ( layers == null ) {
            var go = new GameObject( "Wind Layers" );
            go.transform.SetParent( island.transform , false );
            layers = go.AddComponent<WindLayers>();
            Undo.RegisterCreatedObjectUndo( go , "Add wind layer" );
        }

        var child = new GameObject( name );
        child.transform.SetParent( layers.transform , false );
        child.transform.position = new Vector3( layers.transform.position.x , height , layers.transform.position.z );

        var layer = child.AddComponent<WindLayer>();
        layer.map = CreateInstance<WindLayerMap>();
        layer.map.Resize( resolution );
        NewFile( layer.map , island.name );

        Changed( child );
        return layer;
    }

    static void NewFile( WindLayerMap map , string islandName )
    {
        Directory.CreateDirectory( Folder );
        map.Changed();
        AssetDatabase.CreateAsset( map , AssetDatabase.GenerateUniqueAssetPath( Folder + "/" + islandName + "_WindLayer.asset" ) );
        Save( map );
    }

    public static void Save( WindLayerMap map )
    {
        EditorUtility.SetDirty( map );
        AssetDatabase.SaveAssetIfDirty( map );
    }

    // a copy of a layer ( Ctrl+D ) , or of a whole island , starts out sharing its paint : gives it its own before it changes
    public static void OwnMap( WindLayer layer )
    {
        var  data   = layer.GetComponentInParent<IslandData>( true );
        bool shared = layer.map == null;
        foreach ( var other in Resources.FindObjectsOfTypeAll<WindLayer>() ) {
            if ( other != layer && other.map == layer.map && other.gameObject.scene.IsValid() ) shared = true;
        }

        if ( !shared ) return;

        var map = CreateInstance<WindLayerMap>();
        if ( layer.map != null ) map.CopyFrom( layer.map );
        NewFile( map , data != null ? data.name : "Island" );

        Undo.RecordObject( layer , "Wind layer's own paint" );
        layer.map = map;
        Changed( layer );
    }

    public static void MoveTo( WindLayer layer , float height )
    {
        Undo.RecordObject( layer.transform , "Move wind layer" );
        var p = layer.transform.position;
        p.y = height;
        layer.transform.position = p;
        Changed( layer );
    }

    float GroundAt( Vector3 p ) => GroundAt( island , p );
    public static float GroundAt( IslandData island , Vector3 p ) => Mathf.Max( island.terrain.SampleHeight( p ) + island.terrain.transform.position.y , WindLayers.Sea );

    // what the Scene view's looking at , kept on the island
    Vector3 LookingAt() => LookingAt( island );
    static Vector3 LookingAt( IslandData island )
    {
        Vector3 at   = island.transform.position , size = island.terrain.terrainData.size;
        var     view = SceneView.lastActiveSceneView;
        Vector3 p    = view != null ? view.pivot : at + size / 2;
        p.x = Mathf.Clamp( p.x , at.x , at.x + size.x );
        p.z = Mathf.Clamp( p.z , at.z , at.z + size.z );
        return p;
    }


    /*
        ------------------------------------------------------------
        Scene view
        ------------------------------------------------------------
    */

    void OnSceneGUI( SceneView view )
    {
        if ( !FindIsland() || Layers == null ) return;

        if ( painting && picked != null ) {
            Outline( island , picked , .9f );
            Paint( view );
        } else {
            stroking = false;
            hasHit   = false;
            if ( HasOpenInstances<TerrainPaintToolWindow>() ) return; // the Terrain Painter's Wind tab shows them , with its Show Values
            foreach ( var layer in All() ) {
                if ( Handle( island , layer , layer == picked ) ) { picked = layer; Repaint(); }
            }
        }
    }

    public static void Outline( IslandData island , WindLayer layer , float alpha )
    {
        Vector3 at   = island.transform.position , size = island.terrain.terrainData.size;
        float   y    = layer.Height;
        Vector3 a    = new Vector3( at.x , y , at.z );
        Vector3 x    = Vector3.right * size.x;
        Vector3 z    = Vector3.forward * size.z;

        Handles.zTest = CompareFunction.LessEqual;
        Handles.DrawSolidRectangleWithOutline( new[] { a , a + x , a + x + z , a + z } ,
            new Color( .55f , .8f , 1f , .05f * alpha ) , new Color( .55f , .8f , 1f , alpha ) );
        Handles.zTest = CompareFunction.Always;
    }

    // an arrow to drag it up and down with , wherever you're looking. true = it was moved or clicked
    public static bool Handle( IslandData island , WindLayer layer , bool bright )
    {
        bool on = layer.isActiveAndEnabled;
        bool used = false;
        Outline( island , layer , bright ? .9f : on ? .4f : .15f );

        Vector3 p = LookingAt( island );
        p.y = layer.Height;

        float big = HandleUtility.GetHandleSize( p );
        Handles.color = bright ? new Color( .55f , .8f , 1f ) : new Color( 1 , 1 , 1 , on ? .8f : .3f );

        EditorGUI.BeginChangeCheck();
        Vector3 to = Handles.Slider( p , Vector3.up , big , Handles.ArrowHandleCap , 0 );
        if ( EditorGUI.EndChangeCheck() ) {
            used = true;
            MoveTo( layer , to.y );
        }

        if ( Handles.Button( p , Quaternion.identity , big * .08f , big * .12f , Handles.DotHandleCap ) ) used = true;

        Handles.Label( p + Vector3.up * big * .1f , "      " + layer.name + "  " + Mathf.RoundToInt( layer.Height ) + " m ( " +
            Mathf.RoundToInt( layer.Height - GroundAt( island , p ) ) + " over the ground here )" );
        return used;
    }

    void Paint( SceneView view )
    {
        var e  = Event.current;
        int id = GUIUtility.GetControlID( FocusType.Passive );
        if ( e.type == EventType.Layout ) HandleUtility.AddDefaultControl( id );

        // hold C to reverse
        if ( e.keyCode == KeyCode.C && ( e.type == EventType.KeyDown || e.type == EventType.KeyUp ) ) {
            reverse = e.type == EventType.KeyDown;
            e.Use();
        }

        if ( e.alt && !stroking ) return; // leave navigation alone

        Vector2 mapSize = new Vector2( MapSize.x , MapSize.z );

        if ( e.type == EventType.MouseMove || e.type == EventType.MouseDown || e.type == EventType.MouseDrag ) {
            Trace( e );
            view.Repaint();
        }

        if ( e.type == EventType.MouseDown && e.button == 0 && hasHit ) {
            OwnMap( picked );
            Undo.RegisterCompleteObjectUndo( picked.map , "Paint wind layer" );
            stroking = true;
            GUIUtility.hotControl = id;
            last   = hit;
            screen = e.mousePosition;
            e.Use();
        }

        if ( e.type == EventType.MouseDrag && e.button == 0 && stroking ) {
            if ( hasHit ) {
                float up = ( screen.y - e.mousePosition.y ) * EditorGUIUtility.pixelsPerPoint;
                picked.map.Paint( mapSize , new Vector2( hit.x - MapAt.x , hit.z - MapAt.z ) , size , (WindLayerMap.Brush)brush ,
                    hit - last , up , reverse ? -opacity : opacity );
                last = hit;
                Layers.Refresh();
            }

            screen = e.mousePosition;
            e.Use();
        }

        if ( stroking && ( e.rawType == EventType.MouseUp || e.type == EventType.MouseLeaveWindow ) ) {
            stroking = false;
            if ( GUIUtility.hotControl == id ) GUIUtility.hotControl = 0;
            Save( picked.map );
            Repaint();
            e.Use();
        }

        if ( e.type == EventType.Repaint && hasHit && picked.map != null ) {
            float round = picked.map.BrushSize( mapSize , size );
            Handles.zTest = CompareFunction.Always;
            Handles.color = reverse ? new Color( 1 , .3f , .3f , .9f ) : new Color( 1 , 1 , 1 , .9f );
            Handles.DrawWireDisc( hit , Vector3.up , round , 2 );
            Handles.color = new Color( Handles.color.r , Handles.color.g , Handles.color.b , .1f * opacity );
            Handles.DrawSolidDisc( hit , Vector3.up , round );

            // and a line down to the ground , so you can tell where it is
            Handles.color = new Color( 1 , 1 , 1 , .5f );
            Handles.DrawDottedLine( hit , new Vector3( hit.x , GroundAt( hit ) , hit.z ) , 4 );
        }
    }

    // where the mouse is on the picked layer ( from over it or under it )
    void Trace( Event e )
    {
        Ray ray = HandleUtility.GUIPointToWorldRay( e.mousePosition );
        hasHit = false;

        if ( !new Plane( Vector3.up , new Vector3( 0 , picked.Height , 0 ) ).Raycast( ray , out float far ) ) return;

        Vector3 p = ray.GetPoint( far );
        if ( p.x < MapAt.x || p.z < MapAt.z || p.x > MapAt.x + MapSize.x || p.z > MapAt.z + MapSize.z ) return;

        hit    = p;
        hasHit = true;
    }


    void Draw( Camera cam )
    {
        if ( cam.cameraType != CameraType.SceneView || island == null || island.terrain == null ) return;

        var l = Layers;
        if ( l == null || !l.isActiveAndEnabled || ( !showLayers && !showMix ) ) return;

        l.Refresh();
        if ( l.Count == 0 ) return;

        if ( arrows == null ) arrows = ArrowMaterial();

        int   used   = 0;
        int   on     = LayerMask.NameToLayer( "Debug" );
        var   bounds = new Bounds( island.transform.position , Vector3.one * 100000 );

        if ( showLayers && !HasOpenInstances<TerrainPaintToolWindow>() ) used = DrawLayers( cam , island , layer => layer == picked ? 1 : .3f , arrows , blocks );

        if ( showMix ) {
            const int wide = 25 , tall = 13;
            Vector3   at   = hasHit ? hit : LookingAt();
            float     low  = Mathf.Floor( GroundAt( at ) / mixSpacing ) * mixSpacing;
            var       box  = new Vector3( ( Mathf.Round( at.x / mixSpacing ) - wide / 2 ) * mixSpacing , low , ( Mathf.Round( at.z / mixSpacing ) - wide / 2 ) * mixSpacing );

            var block = Block( blocks , used++ , island , l );
            block.SetInt( "_Mode" , 1 );
            block.SetFloat( "_Fade" , 1 );
            block.SetVector( "_BoxCorner" , box );
            block.SetVector( "_BoxCells" , new Vector4( wide , tall , wide , 0 ) );
            block.SetFloat( "_BoxSpacing" , mixSpacing );
            Graphics.DrawProcedural( arrows , bounds , MeshTopology.Triangles , wide * tall * wide * 3 , 1 , cam , block , ShadowCastingMode.Off , false , on );
        }
    }

    // every layer that's on , as arrows. fade : how bright each one is , 0 = not drawn. Gives back how many blocks it used
    public static int DrawLayers( Camera cam , IslandData island , System.Func<WindLayer , float> fade , Material arrows , List<MaterialPropertyBlock> blocks )
    {
        var l    = LayersOf( island );
        int used = 0;
        for ( int i = 0; i < l.Count; i++ ) {
            var   layer  = l.InMix( i );
            float bright = fade( layer );
            if ( bright <= 0 ) continue;
            var block = Block( blocks , used++ , island , l );
            block.SetInt( "_Mode" , 0 );
            block.SetInt( "_Layer" , i );
            block.SetFloat( "_Fade" , bright );
            Graphics.DrawProcedural( arrows , new Bounds( island.transform.position , Vector3.one * 100000 ) , MeshTopology.Triangles , layer.map.Width * layer.map.Width * 3 , 1 , cam , block ,
                ShadowCastingMode.Off , false , LayerMask.NameToLayer( "Debug" ) );
        }

        return used;
    }

    public static Material ArrowMaterial() => new Material( Shader.Find( "Hidden/WindLayerArrows" ) ) { hideFlags = HideFlags.HideAndDontSave };

    static MaterialPropertyBlock Block( List<MaterialPropertyBlock> blocks , int i , IslandData island , WindLayers l )
    {
        while ( blocks.Count <= i ) blocks.Add( new MaterialPropertyBlock() );
        var block = blocks[i];

        WindLayers.Bind( block , l );
        block.SetTexture( "_HeightMap" , island.terrain.terrainData.heightmapTexture );
        block.SetTexture( "_WindMap" , island.windMap != null ? island.windMap : Texture2D.blackTexture );
        block.SetVector( "_MapSize" , island.terrain.terrainData.size );
        block.SetVector( "_MapOffset" , island.transform.position );
        return block;
    }
}


[CustomEditor( typeof( WindLayer ) )]
public class WindLayerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var layer = (WindLayer)target;
        WindLayersWindow.Settings( layer );
        EditorGUILayout.Space();
        if ( GUILayout.Button( "Open Wind Layers ( to paint it )" , GUILayout.Height( 26 ) ) ) WindLayersWindow.Open( layer );
    }
}
