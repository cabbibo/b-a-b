using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// GameObject / Quill GPU / Make GPU Copy : for mesh art that came out of the Blender GP -> LOD pipeline ( a LODGroup per
// GP object , like WholeIslandScene/Temple ) , build a "<name> (GPU)" copy next to it : same hierarchy + transforms ,
// a QuillGPURenderer per LODGroup drawing that GP object's strokes ( <strokes folder>/<name>.gpstrokes , exported with
// Assets/.BlenderFiles/gp_export_strokes.py ). Copies like "temple__Rubble (3)" share temple__Rubble's bake.
// Running it again replaces the old copy ; bakes already made are kept ( the renderer's Bake button bakes again ).
// Bakes live inside each .gpstrokes import ( GPStrokesImporter ) , so they're never in git.
public static class QuillGPUCopyBuilder
{
    const string StrokesFolder = "Assets/Models/TempleGPU/Strokes";

    [MenuItem( "GameObject/Quill GPU/Make GPU Copy" , false , 20 )]
    static void MakeCopy()
    {
        var src = Selection.activeTransform;
        if ( src == null ) { Debug.LogWarning( "[QuillGPUCopyBuilder] select the mesh art's root first" ); return; }
        Build( src );
    }

    public static GameObject Build( Transform src )
    {
        var old = src.parent != null ? src.parent.Find( src.name + " (GPU)" ) : null;
        var oldSwap = old != null ? old.GetComponent<QuillGPUSwap>() : null;
        string oldSettings = oldSwap != null ? JsonUtility.ToJson( oldSwap ) : null; // keep the sliders
        if ( old != null ) Undo.DestroyObjectImmediate( old.gameObject );

        var root = new GameObject( src.name + " (GPU)" );
        Undo.RegisterCreatedObjectUndo( root , "Make GPU Copy" );
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene( root , src.gameObject.scene );
        root.transform.SetParent( src.parent , false );
        root.transform.localPosition = src.localPosition;
        root.transform.localRotation = src.localRotation;
        root.transform.localScale = src.localScale;
        Copy( src , root.transform );

        var bakes = new Dictionary<string , QuillGPUBake>();
        int made = 0, missing = 0;
        var missingNames = new List<string>();

        foreach (var lg in src.GetComponentsInChildren<LODGroup>( true )) {
            string baseName = Regex.Replace( lg.name , @" \(\d+\)$" , "" );
            var quill = AssetDatabase.LoadAssetAtPath<QuillStrokes>( StrokesFolder + "/" + baseName + ".gpstrokes" );
            if ( quill == null ) { missing++; missingNames.Add( lg.name ); continue; }

            var lods = lg.GetLODs();
            var lod0 = lods.Length > 0 && lods[0].renderers.Length > 0 ? lods[0].renderers[0] : null;
            if ( lod0 == null ) continue;

            // the same place in the copy as the LOD0 mesh ( the strokes are in its space ) : the LODGroup's transform ,
            // plus the LOD0's own if it isn't sitting right on it
            var go = new GameObject( lg.name );
            go.transform.SetParent( Mirror( src , root.transform , lg.transform.parent ) , false );
            go.transform.localPosition = lg.transform.localPosition;
            go.transform.localRotation = lg.transform.localRotation;
            go.transform.localScale = lg.transform.localScale;
            go.SetActive( lg.gameObject.activeSelf );

            var l0 = lod0.transform;
            if ( l0 != lg.transform && ( l0.localPosition != Vector3.zero || l0.localRotation != Quaternion.identity || l0.localScale != Vector3.one || l0.parent != lg.transform ) ) {
                var leaf = new GameObject( lod0.name );
                leaf.transform.SetParent( go.transform , false );
                var m = lg.transform.worldToLocalMatrix * l0.localToWorldMatrix;
                leaf.transform.localPosition = m.GetColumn( 3 );
                leaf.transform.localRotation = m.rotation;
                leaf.transform.localScale = m.lossyScale;
                go = leaf;
            }
            go.layer = lod0.gameObject.layer;

            var r = go.AddComponent<QuillGPURenderer>();
            r.quill = quill;
            r.material = lod0.sharedMaterial;
            r.shadows = lod0.shadowCastingMode;
            r.receiveShadows = lod0.receiveShadows;
            var col = lg.GetComponentInChildren<Collider>( true );
            if ( col != null ) r.collisionMaterial = col.sharedMaterial;

            if ( !bakes.TryGetValue( baseName , out var bake ) ) bakes[baseName] = bake = GetBake( baseName , r );
            r.bake = bake;
            r.SyncCollider();
            made++;
        }

        var swap = root.AddComponent<QuillGPUSwap>();
        if ( oldSettings != null ) JsonUtility.FromJsonOverwrite( oldSettings , swap );
        swap.original = src;

        Debug.Log( $"[QuillGPUCopyBuilder] {root.name} : {made} renderers , {bakes.Count} bakes" +
                   ( missing > 0 ? $" , {missing} pieces have no strokes in {StrokesFolder} : " + string.Join( ", " , missingNames ) : "" ) , root );
        Selection.activeObject = root;
        return root;
    }

    // the empties : same names + local transforms , no components
    static void Copy( Transform from , Transform to )
    {
        foreach (Transform c in from) {
            if ( c.GetComponent<LODGroup>() != null || c.GetComponent<Renderer>() != null ) continue;
            var go = new GameObject( c.name );
            go.transform.SetParent( to , false );
            go.transform.localPosition = c.localPosition;
            go.transform.localRotation = c.localRotation;
            go.transform.localScale = c.localScale;
            go.SetActive( c.gameObject.activeSelf );
            Copy( c , go.transform );
        }
    }

    // the copy's transform matching t ( the LODGroup itself gets one too , if the LOD0 sits under it )
    static Transform Mirror( Transform srcRoot , Transform copyRoot , Transform t )
    {
        if ( t == srcRoot ) return copyRoot;
        var parent = Mirror( srcRoot , copyRoot , t.parent );
        var found = parent.Find( t.name );
        if ( found != null && found.GetComponent<QuillGPURenderer>() == null ) return found;

        var go = new GameObject( t.name );
        go.transform.SetParent( parent , false );
        go.transform.localPosition = t.localPosition;
        go.transform.localRotation = t.localRotation;
        go.transform.localScale = t.localScale;
        return go.transform;
    }

    // baked inside the .gpstrokes import ( Library , not git ) : the one already there , or baked now with r's settings
    static QuillGPUBake GetBake( string baseName , QuillGPURenderer r )
    {
        var bake = GPStrokesImporter.BakeOf( r.quill );
        if ( bake != null ) return bake;

        return GPStrokesImporter.Bake( r.quill , new QuillGPUBake.Settings {
            maxSegmentPoints = r.maxSegmentPoints , lodCount = r.lodCount , lod0Error = r.lod0Error ,
            nearRadial = r.nearRadialSegments , farRadial = r.farRadialSegments , radius = r.radius , ellipseFlatten = r.ellipseFlatten ,
        } , r.collision , r.CollisionSettings() );
    }
}
