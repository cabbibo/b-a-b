using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// ------------------------------------------------------------------------------------------------
// Bird Island / Heavy Meshes
//
// What the game camera can see right now , heaviest first : which meshes are the nightmares.
//
//   - each mesh ( or each object , ungrouped ) : triangles , how many copies , casts shadows , has LODs
//   - "drawn" = triangles x passes : the main pass + one per shadow cascade when it casts and is
//     inside the shadow distance ( that's what Unity's Triangles stat counts too )
//   - Terrains on their own : they aren't meshes , their cost is their settings ( pixel error ,
//     grass / detail distance , trees , shadows ) , so those are listed with the worrying ones flagged
//
// Click a row to select it ( grouped : the nearest copy ). Works in edit mode too , from the Game
// view's camera. Not seen : things drawn straight from code ( Graphics.DrawMesh* , compute particles ).
// ------------------------------------------------------------------------------------------------

public class PerfMeshWindow : EditorWindow
{
    [MenuItem( "Bird Island/Perf/Heavy Meshes" )]
    public static void Open()
    {
        GetWindow<PerfMeshWindow>( "Heavy Meshes" ).Show();
    }

    class Row
    {
        public string    name;
        public Renderer  nearest;
        public float     nearestDist = float.MaxValue;
        public int       copies;
        public long      tris;       // all copies , one pass
        public long      drawn;      // all copies , every pass
        public int       shadowCopies;
        public int       lodCopies;
        public bool      skinned;
    }

    readonly List<Row> rows = new List<Row>();
    readonly List<Terrain> terrains = new List<Terrain>();
    long   totalTris , totalDrawn;
    int    totalRenderers;

    bool   groupByMesh = true;
    bool   onlyVisible = true;
    bool   autoRefresh;
    double nextRefresh;
    Vector2 scroll;

    void OnEnable()  => EditorApplication.update += Tick;
    void OnDisable() => EditorApplication.update -= Tick;

    void Tick()
    {
        if ( !autoRefresh || EditorApplication.timeSinceStartup < nextRefresh ) return;
        nextRefresh = EditorApplication.timeSinceStartup + 1;
        Scan();
        Repaint();
    }


    // ---------------------------------------------------------------- scan

    static Camera GameCamera()
    {
        return Camera.main != null ? Camera.main : Object.FindObjectOfType<Camera>();
    }

    static int Triangles( Mesh m )
    {
        if ( m == null ) return 0;
        long n = 0;
        for ( int s = 0; s < m.subMeshCount; s++ ) n += m.GetIndexCount( s );
        return (int)( n / 3 );
    }

    void Scan()
    {
        rows.Clear();
        terrains.Clear();
        totalTris = totalDrawn = 0;
        totalRenderers = 0;

        var cam = GameCamera();
        if ( cam == null ) return;

        var planes   = GeometryUtility.CalculateFrustumPlanes( cam );
        var camPos   = cam.transform.position;
        float shadowDist = QualitySettings.shadowDistance;
        int cascades = QualitySettings.shadows == ShadowQuality.Disable ? 0 : Mathf.Max( 1 , QualitySettings.shadowCascades );

        // the renderers some LODGroup owns ( only the LOD showing gets drawn , but we can't ask which : count them all , flag it )
        var inLod = new HashSet<Renderer>();
        foreach ( var g in FindObjectsOfType<LODGroup>() ) {
            foreach ( var l in g.GetLODs() ) {
                foreach ( var r in l.renderers ) if ( r != null ) inLod.Add( r );
            }
        }

        var byKey = new Dictionary<string , Row>();

        foreach ( var r in FindObjectsOfType<Renderer>() ) {
            if ( !r.enabled || !r.gameObject.activeInHierarchy ) continue;
            if ( ( cam.cullingMask & ( 1 << r.gameObject.layer ) ) == 0 ) continue;

            Mesh mesh = null;
            bool skinned = false;
            if ( r is MeshRenderer ) {
                var f = r.GetComponent<MeshFilter>();
                mesh = f != null ? f.sharedMesh : null;
            } else if ( r is SkinnedMeshRenderer smr ) {
                mesh = smr.sharedMesh;
                skinned = true;
            }

            if ( mesh == null ) continue;

            var b = r.bounds;
            float dist = Mathf.Sqrt( b.SqrDistance( camPos ) );
            bool inView = GeometryUtility.TestPlanesAABB( planes , b ) && dist < cam.farClipPlane;

            bool casts = r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off && dist < shadowDist && cascades > 0;
            bool shadowOnly = r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;

            // off screen it can still throw a shadow into view : count only its shadow passes then
            if ( onlyVisible && !inView && !casts ) continue;

            int t = Triangles( mesh );
            long passes = ( inView && !shadowOnly ? 1 : 0 ) + ( casts ? cascades : 0 );
            if ( passes == 0 ) continue;

            string key = groupByMesh ? mesh.name + "#" + mesh.GetInstanceID() : r.GetInstanceID().ToString();
            if ( !byKey.TryGetValue( key , out var row ) ) {
                row = new Row { name = groupByMesh ? mesh.name : r.name + "  ( " + mesh.name + " )" , skinned = skinned };
                byKey[key] = row;
                rows.Add( row );
            }

            row.copies++;
            row.tris  += t;
            row.drawn += t * passes;
            if ( casts ) row.shadowCopies++;
            if ( inLod.Contains( r ) ) row.lodCopies++;
            if ( dist < row.nearestDist ) { row.nearestDist = dist; row.nearest = r; }

            totalRenderers++;
            totalTris  += t;
            totalDrawn += t * passes;
        }

        rows.Sort( ( a , c ) => c.drawn.CompareTo( a.drawn ) );

        foreach ( var t in Terrain.activeTerrains ) if ( t != null ) terrains.Add( t );
    }


    // ---------------------------------------------------------------- gui

    static string M( long n ) => n >= 1000000 ? ( n / 1e6 ).ToString( "0.00" ) + "M" : n >= 1000 ? ( n / 1e3 ).ToString( "0.0" ) + "k" : n.ToString();

    void OnGUI()
    {
        using ( new EditorGUILayout.HorizontalScope( EditorStyles.toolbar ) ) {
            if ( GUILayout.Button( "Scan" , EditorStyles.toolbarButton , GUILayout.Width( 50 ) ) ) Scan();
            autoRefresh = GUILayout.Toggle( autoRefresh , "Every second" , EditorStyles.toolbarButton , GUILayout.Width( 90 ) );
            bool g = GUILayout.Toggle( groupByMesh , "Group by mesh" , EditorStyles.toolbarButton , GUILayout.Width( 100 ) );
            bool v = GUILayout.Toggle( onlyVisible , "Only what the camera sees" , EditorStyles.toolbarButton , GUILayout.Width( 170 ) );
            if ( g != groupByMesh || v != onlyVisible ) { groupByMesh = g; onlyVisible = v; Scan(); }
            GUILayout.FlexibleSpace();
        }

        var cam = GameCamera();
        EditorGUILayout.LabelField( cam == null ? "No camera" :
            "Camera: " + cam.name + "   renderers: " + totalRenderers + "   triangles: " + M( totalTris ) + "   drawn ( with shadow passes ): " + M( totalDrawn ) +
            "   shadows: " + QualitySettings.shadows + " , " + QualitySettings.shadowCascades + " cascades , " + QualitySettings.shadowDistance.ToString( "0" ) + "m" ,
            EditorStyles.miniLabel );

        scroll = EditorGUILayout.BeginScrollView( scroll );

        if ( terrains.Count > 0 ) {
            EditorGUILayout.LabelField( "Terrains" , EditorStyles.boldLabel );
            foreach ( var t in terrains ) TerrainRow( t );
            EditorGUILayout.Space();
        }

        EditorGUILayout.LabelField( groupByMesh ? "Meshes ( by drawn triangles )" : "Objects ( by drawn triangles )" , EditorStyles.boldLabel );

        using ( new EditorGUILayout.HorizontalScope() ) {
            GUILayout.Label( "name" , EditorStyles.miniBoldLabel , GUILayout.Width( 300 ) );
            GUILayout.Label( "drawn" , EditorStyles.miniBoldLabel , GUILayout.Width( 60 ) );
            GUILayout.Label( "% all" , EditorStyles.miniBoldLabel , GUILayout.Width( 45 ) );
            GUILayout.Label( "tris each" , EditorStyles.miniBoldLabel , GUILayout.Width( 65 ) );
            GUILayout.Label( "copies" , EditorStyles.miniBoldLabel , GUILayout.Width( 50 ) );
            GUILayout.Label( "shadows" , EditorStyles.miniBoldLabel , GUILayout.Width( 60 ) );
            GUILayout.Label( "LODs" , EditorStyles.miniBoldLabel , GUILayout.Width( 45 ) );
            GUILayout.Label( "nearest" , EditorStyles.miniBoldLabel , GUILayout.Width( 55 ) );
        }

        int shown = 0;
        foreach ( var r in rows ) {
            if ( shown++ >= 200 ) break;

            using ( new EditorGUILayout.HorizontalScope() ) {
                string label = ( r.skinned ? "[skinned] " : "" ) + r.name;
                if ( GUILayout.Button( label , EditorStyles.label , GUILayout.Width( 300 ) ) && r.nearest != null ) {
                    Selection.activeObject = r.nearest.gameObject;
                    EditorGUIUtility.PingObject( r.nearest.gameObject );
                }

                GUILayout.Label( M( r.drawn ) , GUILayout.Width( 60 ) );
                GUILayout.Label( ( 100.0 * r.drawn / Mathf.Max( 1 , totalDrawn ) ).ToString( "0.0" ) , GUILayout.Width( 45 ) );
                GUILayout.Label( M( r.tris / Mathf.Max( 1 , r.copies ) ) , GUILayout.Width( 65 ) );
                GUILayout.Label( r.copies.ToString() , GUILayout.Width( 50 ) );
                GUILayout.Label( r.shadowCopies == 0 ? "-" : r.shadowCopies == r.copies ? "yes" : r.shadowCopies + "" , GUILayout.Width( 60 ) );
                GUILayout.Label( r.lodCopies == 0 ? "none" : r.lodCopies == r.copies ? "yes" : r.lodCopies + "" , GUILayout.Width( 45 ) );
                GUILayout.Label( r.nearestDist.ToString( "0" ) + "m" , GUILayout.Width( 55 ) );
            }
        }

        if ( rows.Count == 0 ) EditorGUILayout.HelpBox( "Press Scan ( in play mode , standing where it's slow )" , MessageType.Info );

        EditorGUILayout.EndScrollView();
    }

    void TerrainRow( Terrain t )
    {
        var d = t.terrainData;
        if ( d == null ) return;

        int trees = d.treeInstanceCount;
        int detailLayers = d.detailPrototypes.Length;

        var flags = new List<string>();
        if ( t.heightmapPixelError < 5 ) flags.Add( "low pixel error ( more triangles )" );
        if ( t.drawHeightmap && t.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off ) flags.Add( "casts shadows ( terrain again per cascade )" );
        if ( t.drawTreesAndFoliage && detailLayers > 0 && t.detailObjectDistance > 100 ) flags.Add( "grass / details drawn far" );
        if ( t.drawTreesAndFoliage && trees > 0 && t.treeDistance > 1000 ) flags.Add( "trees drawn far" );
        if ( !t.drawInstanced ) flags.Add( "not instanced" );

        using ( new EditorGUILayout.HorizontalScope() ) {
            if ( GUILayout.Button( t.name , EditorStyles.label , GUILayout.Width( 300 ) ) ) {
                Selection.activeObject = t.gameObject;
                EditorGUIUtility.PingObject( t.gameObject );
            }

            GUILayout.Label(
                "heightmap " + d.heightmapResolution + "  pixel error " + t.heightmapPixelError.ToString( "0.#" ) +
                "  base map " + t.basemapDistance.ToString( "0" ) + "m" +
                "  details " + detailLayers + " layers , " + t.detailObjectDistance.ToString( "0" ) + "m , density " + t.detailObjectDensity.ToString( "0.##" ) +
                "  trees " + trees + " , " + t.treeDistance.ToString( "0" ) + "m" +
                "  shadows " + t.shadowCastingMode ,
                EditorStyles.miniLabel );
        }

        if ( flags.Count > 0 ) EditorGUILayout.LabelField( "      ⚠ " + string.Join( " ,  " , flags ) , EditorStyles.miniLabel );
    }
}
