using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/*

    Hierarchy right click > Build Into Single Mesh With LODs

    For a bunch of things that each have their own LODGroup ( the rings round a torch, say ) :
    all their LOD0s combined into one mesh, all their LOD1s into another, and so on, as one new prefab
    with its own LODGroup.

        - one submesh per material, so it's still one renderer per LOD with their materials
        - a piece with fewer LODs uses its last one for the rest ( nothing drops out early )
        - meshes with no LODGroup go in every level
        - the new LOD switch points : each piece's ( it switches when it's this big on screen ) scaled up to
          the size of the whole thing, so it switches at about the same distance, averaged over the pieces

    Everything selected goes into the one mesh ( select several, right click once ). The meshes are saved in
    one .asset next to the prefab. The originals aren't touched : the prefab is built in the space of the
    parent the selection sits in, so dropped into that same parent it lines up exactly.

*/
public static class CombineLODMeshes
{
    // from the hierarchy's right click, Unity calls this once per selected object : only build once, for all of them
    static bool pending;

    [MenuItem( "GameObject/Build Into Single Mesh With LODs" , false , 21 )]
    static void Build( MenuCommand command )
    {
        if ( pending ) {
            return;
        }

        pending = true;

        EditorApplication.delayCall += () =>
        {
            pending = false;
            BuildSelection();
        };
    }

    static void BuildSelection()
    {
        // everything selected ( not counting ones inside another selected one twice ), built around the active one
        var selected = Selection.gameObjects;
        var roots = selected.Where( s => !selected.Any( o => o != s && s.transform.IsChildOf( o.transform ) ) ).ToArray();
        var root = Selection.activeGameObject != null ? Selection.activeGameObject : roots.FirstOrDefault();

        if ( root == null || roots.Length == 0 ) {
            return;
        }

        var groups = roots.SelectMany( r => r.GetComponentsInChildren<LODGroup>( true ) ).Distinct().ToArray();
        int levels = groups.Length > 0 ? groups.Max( g => g.lodCount ) : 1;

        // renderers that are in some LODGroup's levels ( the rest go in every level )
        var inGroups = new HashSet<Renderer>( groups.SelectMany( g => g.GetLODs() ).SelectMany( l => l.renderers ).Where( r => r != null ) );
        var loose = roots.SelectMany( r => r.GetComponentsInChildren<MeshRenderer>( true ) ).Distinct()
            .Where( r => !inGroups.Contains( r ) ).Cast<Renderer>().ToList();

        // where to save
        string path = EditorUtility.SaveFilePanelInProject( "Save Combined LOD Prefab" , root.name + " Combined" , "prefab" ,
            "Where to save the combined prefab ( its meshes go in an .asset beside it )" );

        if ( string.IsNullOrEmpty( path ) ) {
            return;
        }

        // built in the space of the parent the selection sits in : drop the prefab into that same parent
        // ( at 0 / no rotation / scale 1, as it comes ) and it lines up exactly. Top level : world space
        Transform space = root.transform.parent;
        Matrix4x4 toRoot = space != null ? space.worldToLocalMatrix : Matrix4x4.identity;
        float spaceScale = space != null ? Mathf.Max( space.lossyScale.x , space.lossyScale.y , space.lossyScale.z ) : 1;

        // one combined mesh ( + its materials ) per LOD level
        var meshes = new List<Mesh>();
        var materials = new List<Material[]>();

        for ( int level = 0; level < levels; level++ ) {
            var renderers = new List<Renderer>( loose );

            foreach (var g in groups) {
                var lods = g.GetLODs();

                if ( lods.Length == 0 ) {
                    continue;
                }

                renderers.AddRange( lods[Mathf.Min( level , lods.Length - 1 )].renderers.Where( r => r != null ) );
            }

            var mesh = Combine( renderers , toRoot , out var mats );
            mesh.name = root.name + " LOD" + level;
            meshes.Add( mesh );
            materials.Add( mats );
        }

        // the prefab : a child per LOD, a LODGroup on the root
        var built = new GameObject( Path.GetFileNameWithoutExtension( path ) );
        var lodRenderers = new List<Renderer>();

        for ( int level = 0; level < levels; level++ ) {
            var child = new GameObject( "LOD" + level );
            child.transform.SetParent( built.transform , false );
            child.AddComponent<MeshFilter>().sharedMesh = meshes[level];
            var mr = child.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials[level];
            lodRenderers.Add( mr );
        }

        var lodGroup = built.AddComponent<LODGroup>();
        lodGroup.fadeMode = groups.Length > 0 ? groups[0].fadeMode : LODFadeMode.None;

        var newLods = new LOD[levels];

        for ( int level = 0; level < levels; level++ ) {
            newLods[level] = new LOD( 1 , new[] { lodRenderers[level] } );
        }

        lodGroup.SetLODs( newLods );
        lodGroup.RecalculateBounds();

        // switch points scaled from the pieces' to the size of the whole thing
        // ( its size in the world, once it's in that parent, against the pieces' sizes in the world )
        var transitions = Transitions( groups , levels , lodGroup.size * spaceScale );

        for ( int level = 0; level < levels; level++ ) {
            newLods[level].screenRelativeTransitionHeight = transitions[level];
        }

        lodGroup.SetLODs( newLods );

        // save : meshes into one .asset beside the prefab, then the prefab
        string meshPath = Path.ChangeExtension( path , null ) + " Meshes.asset";
        AssetDatabase.CreateAsset( meshes[0] , meshPath );

        for ( int i = 1; i < meshes.Count; i++ ) {
            AssetDatabase.AddObjectToAsset( meshes[i] , meshPath );
        }

        AssetDatabase.SaveAssets();

        var prefab = PrefabUtility.SaveAsPrefabAsset( built , path );
        Object.DestroyImmediate( built );

        int verts = meshes.Sum( m => m.vertexCount );
        Debug.Log( $"[Combine LODs] {roots.Length} selected ( built in {( space != null ? space.name : "world" )} space : drop it in there ) : " +
                   $"{groups.Length} LOD groups + {loose.Count} loose meshes -> {levels} LODs " +
                   $"( {string.Join( " , " , meshes.Select( m => m.vertexCount + " verts" ) )} ), " +
                   $"switching at {string.Join( " , " , transitions.Select( t => t.ToString( "0.###" ) ) )}. Saved {path}" , prefab );

        Selection.activeObject = prefab;
        EditorGUIUtility.PingObject( prefab );
    }

    [MenuItem( "GameObject/Build Into Single Mesh With LODs" , true )]
    static bool CanBuild()
    {
        return Selection.gameObjects.Any( g => g.GetComponentsInChildren<MeshRenderer>( true ).Length > 0 );
    }


    // everything into one mesh in root space, one submesh per material
    static Mesh Combine( List<Renderer> renderers , Matrix4x4 toRoot , out Material[] materials )
    {
        var byMaterial = new Dictionary<Material , List<CombineInstance>>();
        var order = new List<Material>();

        foreach (var r in renderers.Distinct()) {
            var mf = r.GetComponent<MeshFilter>();

            if ( mf == null || mf.sharedMesh == null ) {
                continue;
            }

            var mesh = mf.sharedMesh;
            var mats = r.sharedMaterials;

            for ( int sub = 0; sub < mesh.subMeshCount; sub++ ) {
                var mat = mats.Length > 0 ? mats[Mathf.Min( sub , mats.Length - 1 )] : null;

                if ( !byMaterial.TryGetValue( mat ?? NoMaterial , out var list ) ) {
                    list = new List<CombineInstance>();
                    byMaterial[mat ?? NoMaterial] = list;
                    order.Add( mat ?? NoMaterial );
                }

                list.Add( new CombineInstance { mesh = mesh , subMeshIndex = sub , transform = toRoot * r.transform.localToWorldMatrix } );
            }
        }

        // each material's pieces into one submesh, then those submeshes into the final mesh
        var perMaterial = new List<CombineInstance>();

        foreach (var mat in order) {
            var part = new Mesh { indexFormat = IndexFormat.UInt32 };
            part.CombineMeshes( byMaterial[mat].ToArray() , true , true );
            perMaterial.Add( new CombineInstance { mesh = part , transform = Matrix4x4.identity } );
        }

        var combined = new Mesh { indexFormat = IndexFormat.UInt32 };
        combined.CombineMeshes( perMaterial.ToArray() , false , false );
        combined.RecalculateBounds();

        foreach (var p in perMaterial) {
            Object.DestroyImmediate( p.mesh );
        }

        materials = order.Select( m => m == NoMaterial ? null : m ).ToArray();
        return combined;
    }

    // stands in for "no material" as a dictionary key
    static Material noMaterial;
    static Material NoMaterial => noMaterial != null ? noMaterial : noMaterial = new Material( Shader.Find( "Hidden/InternalErrorShader" ) ) { hideFlags = HideFlags.HideAndDontSave };


    // each piece switches LOD when it's a certain height on screen ( relative to itself ). Scaled to the
    // size of the whole thing, that's about the same distance. Averaged over the pieces, always going down
    static float[] Transitions( LODGroup[] groups , int levels , float combinedSize )
    {
        var result = new float[levels];

        for ( int level = 0; level < levels; level++ ) {
            float sum = 0;
            int n = 0;

            foreach (var g in groups) {
                var lods = g.GetLODs();

                if ( level >= lods.Length ) {
                    continue;
                }

                float groupSize = g.size * Mathf.Max( g.transform.lossyScale.x , g.transform.lossyScale.y , g.transform.lossyScale.z );
                sum += lods[level].screenRelativeTransitionHeight * combinedSize / Mathf.Max( groupSize , 1e-5f );
                n++;
            }

            // no piece had this level ( or no LODGroups at all ) : halve the one before
            result[level] = n > 0 ? sum / n : ( level == 0 ? .5f : result[level - 1] * .5f );
        }

        // each one below the last, all within 0 - 1
        for ( int level = 0; level < levels; level++ ) {
            float max = level == 0 ? 1 : result[level - 1] * .95f;
            result[level] = Mathf.Clamp( result[level] , .001f , Mathf.Min( max , .999f ) );
        }

        return result;
    }
}
