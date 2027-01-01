using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CrystalBirds
{
// Bird Island > Birds > Swallows' nests without sticks: every nest swallows live in ( CrystalNest ) in the open scenes
// draws the tree island's nest as Quill strokes , without the long sticks that held it up ( NestHome_0N_NoSticks.gpstrokes ).
// A nest that's still the FBX gets the strokes laid exactly over its mesh , and the mesh is hidden ( not deleted ). Ctrl+Z undoes it all.
public static class NestsWithoutSticks
{
    const string STROKES = "Assets/Models/ForestGPU/Strokes/";

    [MenuItem( "Bird Island/Birds/Swallows' nests without sticks" , false , 47 )]
    static void Swap()
    {
        int done = 0 , missed = 0;
        Undo.IncrementCurrentGroup();

        foreach ( CrystalNest nest in Object.FindObjectsByType<CrystalNest>( FindObjectsInactive.Include , FindObjectsSortMode.None ) ) {
            bool any = false;

            // already Quill strokes : just the ones without sticks
            foreach ( QuillGPURenderer r in nest.GetComponentsInChildren<QuillGPURenderer>( true ) ) {
                QuillStrokes bare = Bare( AssetDatabase.GetAssetPath( r.quill ) );
                if ( bare == null ) continue;
                if ( r.quill != bare ) { Undo.RecordObject( r , "Nests without sticks" ); r.quill = bare; r.bake = GPStrokesImporter.BakeOf( bare ); Changed( r ); }
                any = true;
            }

            // the FBX : strokes over its biggest mesh , the meshes hidden
            if ( !any ) {
                MeshFilter lod0 = null;
                foreach ( MeshFilter f in nest.GetComponentsInChildren<MeshFilter>( true ) )
                    if ( f.sharedMesh != null && ( lod0 == null || f.sharedMesh.vertexCount > lod0.sharedMesh.vertexCount ) ) lod0 = f;

                string fbx = lod0 != null ? AssetDatabase.GetAssetPath( lod0.sharedMesh ) : null;
                QuillStrokes bare = Bare( fbx ) , whole = Whole( fbx );
                if ( bare != null && whole != null ) { Lay( lod0 , whole , bare ); any = true; }
            }

            if ( any ) done++; else { missed++; Debug.LogWarning( "[Nests] couldn't tell which tree island nest " + nest.name + " is." , nest ); }
        }

        Undo.SetCurrentGroupName( "Nests without sticks" );
        Debug.Log( "[Nests] " + done + " swallows' nests without sticks" + ( missed > 0 ? " , " + missed + " left as they were ( see the warnings )" : "" ) + "." );
    }

    [MenuItem( "Bird Island/Birds/Swallows' nests without sticks" , true )]
    static bool CanSwap() => !Application.isPlaying;

    // NestHome_03 ( .fbx or .gpstrokes ) -> its strokes without sticks / with them
    static QuillStrokes Bare( string path ) => Load( path , "_NoSticks" );
    static QuillStrokes Whole( string path ) => Load( path , "" );

    static QuillStrokes Load( string path , string end )
    {
        if ( string.IsNullOrEmpty( path ) ) return null;
        string name = Path.GetFileNameWithoutExtension( path ).Replace( "_NoSticks" , "" );
        if ( !name.StartsWith( "NestHome_" ) ) return null;
        return AssetDatabase.LoadAssetAtPath<QuillStrokes>( STROKES + name + end + ".gpstrokes" );
    }

    // the strokes are in the FBX's space turned some way and scaled : find which , by laying the whole nest ( sticks and all ) over the mesh
    static void Lay( MeshFilter lod0 , QuillStrokes whole , QuillStrokes bare )
    {
        Mesh       mesh  = lod0.sharedMesh;
        Vector3[]  verts = mesh.vertices;
        Bounds     mb    = mesh.bounds , qb = whole.bounds;
        Quaternion best  = Quaternion.identity;
        float      bestScale = 1 , bestMiss = float.MaxValue;
        Vector3    bestAt = Vector3.zero;

        var tried = new HashSet<Quaternion>();
        for ( int x = 0; x < 4; x++ ) for ( int y = 0; y < 4; y++ ) for ( int z = 0; z < 4; z++ ) {
            Quaternion q = Quaternion.Euler( x * 90 , y * 90 , z * 90 );
            Vector3 size = Abs( q * qb.size );
            float scale = ( mb.size.x / size.x + mb.size.y / size.y + mb.size.z / size.z ) / 3;
            if ( !tried.Add( Round( q ) ) || ( mb.size - size * scale ).magnitude > mb.size.magnitude * .05f ) continue; // the wrong shape

            Vector3 at   = mb.center - q * qb.center * scale;
            float   miss = Miss( whole.positions , verts , q , scale , at );
            if ( miss < bestMiss ) { bestMiss = miss; best = q; bestScale = scale; bestAt = at; }
        }

        Material look = lod0.GetComponent<MeshRenderer>() is MeshRenderer m ? m.sharedMaterial : null;

        // the old meshes stay , hidden
        Transform fbx = lod0.transform.parent != null && lod0.transform.parent.GetComponent<CrystalNest>() == null ? lod0.transform.parent : lod0.transform;
        foreach ( MeshRenderer old in fbx.GetComponentsInChildren<MeshRenderer>( true ) ) {
            Undo.RecordObject( old , "Nests without sticks" );
            old.enabled = false;
            Changed( old );
        }

        var go = new GameObject( Path.GetFileNameWithoutExtension( AssetDatabase.GetAssetPath( bare ) ) );
        Undo.RegisterCreatedObjectUndo( go , "Nests without sticks" );
        go.transform.SetParent( lod0.transform , false );
        go.transform.localPosition = bestAt;
        go.transform.localRotation = best;
        go.transform.localScale    = Vector3.one * bestScale;

        // like the tree island's nests
        var r = go.AddComponent<QuillGPURenderer>();
        r.quill           = bare;
        r.bake            = GPStrokesImporter.BakeOf( bare );
        r.material        = look;
        r.shadows         = ShadowCastingMode.On;
        r.shadowReach     = 300;
        r.maxErrorPercent = .4f;
        r.cullPercent     = .7f;
        r.fadeBand        = 0;
        r.lodFadeBand     = 0;
        r.collision       = false;

        Changed( go );
    }

    // how far the strokes land from the mesh , on average , for a few hundred of them
    static float Miss( Vector3[] points , Vector3[] verts , Quaternion q , float scale , Vector3 at )
    {
        if ( verts == null || verts.Length == 0 ) return 0;
        int pStep = Mathf.Max( 1 , points.Length / 200 ) , vStep = Mathf.Max( 1 , verts.Length / 3000 );
        float sum = 0; int n = 0;
        for ( int i = 0; i < points.Length; i += pStep ) {
            Vector3 p = at + q * points[i] * scale;
            float near = float.MaxValue;
            for ( int j = 0; j < verts.Length; j += vStep ) near = Mathf.Min( near , ( verts[j] - p ).sqrMagnitude );
            sum += Mathf.Sqrt( near ); n++;
        }
        return sum / n;
    }

    static Vector3 Abs( Vector3 v ) => new Vector3( Mathf.Abs( v.x ) , Mathf.Abs( v.y ) , Mathf.Abs( v.z ) );
    static Quaternion Round( Quaternion q ) => new Quaternion( Mathf.Round( q.x * 100 ) / 100 , Mathf.Round( q.y * 100 ) / 100 , Mathf.Round( q.z * 100 ) / 100 , Mathf.Round( q.w * 100 ) / 100 );

    static void Changed( Object o )
    {
        EditorUtility.SetDirty( o );
        var go = o as GameObject ?? ( o as Component )?.gameObject;
        if ( go != null && go.scene.IsValid() ) EditorSceneManager.MarkSceneDirty( go.scene );
    }
}
}
