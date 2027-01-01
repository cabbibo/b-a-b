using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/*

    Bakes simpler versions of a waterfall's mesh and puts them on a LODGroup.

    LOD0 is the waterfall's own renderer, not touched, so up close nothing changes. The others get made
    from that mesh ( not by tracing the terrain again, so they always match it ) :

        - points along a strand that are close to a straight line go, bounces stay
        - further away it keeps every nth strand, made that much wider

    What's left keeps its original uvs and vertex colors, so the water texture lines up between LODs.
    The meshes live in the scene, same as the waterfall's own one.

*/
public static class WaterfallLODBaker
{
    const string undoName = "Bake Waterfall LODs";

    public static bool IsBaked( Waterfall fall )
    {
        if ( fall.many ) {
            return WaterfallGroups.Parts( fall ).Any( IsBaked );
        }

        return fall.lodRenderers != null && fall.lodRenderers.Any( r => r != null );
    }

    public static string Describe( Waterfall fall )
    {
        if ( fall.many ) {
            var parts = WaterfallGroups.Parts( fall ).ToList();
            return $"{parts.Count( IsBaked )} of {parts.Count} waterfalls baked";
        }

        var filters = fall.lodRenderers.Where( r => r != null ).Select( r => r.GetComponent<MeshFilter>() );
        var tris = new[] { fall.GetComponent<MeshFilter>() }.Concat( filters )
            .Select( f => f.sharedMesh != null ? f.sharedMesh.GetIndexCount( 0 ) / 3 : 0 );
        return string.Join( " > " , tris ) + " triangles";
    }


    [MenuItem( "Bird Island/Perf/Bake Waterfall LODs In Open Scenes" )]
    static void BakeAll()
    {
        var falls = Object.FindObjectsOfType<Waterfall>().Where( f => !f.many ).ToArray();
        int baked = falls.Count( Bake );
        Debug.Log( $"[Waterfall LODs] Baked {baked} of {falls.Length} waterfalls" );
    }

    public static bool Bake( Waterfall fall )
    {
        if ( fall.many ) {
            return WaterfallGroups.Parts( fall ).ToList().Count( Bake ) > 0;
        }

        var mesh = fall.GetComponent<MeshFilter>().sharedMesh;
        var strands = mesh != null ? FindStrands( mesh ) : null;

        if ( strands == null ) {
            Debug.LogWarning( $"[Waterfall LODs] {fall.name} has no strands mesh to bake from, regenerate it first" , fall );
            return false;
        }

        Remove( fall );

        var main = fall.GetComponent<MeshRenderer>();
        var renderers = new MeshRenderer[fall.lods.Length];
        var levels = new LOD[fall.lods.Length + 1];
        levels[0] = new LOD( fall.fullMeshScreenHeight , new Renderer[] { main } );

        for ( int i = 0; i < fall.lods.Length; i++ ) {
            var lod = fall.lods[i];
            var lodMesh = Simplify( mesh , strands , fall , lod.maxError , Mathf.Max( 1 , lod.everyNthStrand ) );
            lodMesh.name = $"{fall.name} LOD{i + 1}";

            var go = new GameObject( "LOD" + ( i + 1 ) );
            go.transform.SetParent( fall.transform , false );
            go.layer = fall.gameObject.layer;
            go.AddComponent<MeshFilter>().sharedMesh = lodMesh;

            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = main.sharedMaterials;
            r.shadowCastingMode = main.shadowCastingMode;
            r.receiveShadows = main.receiveShadows;
            r.lightProbeUsage = main.lightProbeUsage;
            r.reflectionProbeUsage = main.reflectionProbeUsage;
            renderers[i] = r;

            // each one has to switch at a smaller size than the one before
            float height = Mathf.Min( lod.screenHeight , levels[i].screenRelativeTransitionHeight - .001f );
            levels[i + 1] = new LOD( Mathf.Max( 0 , height ) , new Renderer[] { r } );

            Undo.RegisterCreatedObjectUndo( go , undoName );
            Undo.RegisterCreatedObjectUndo( lodMesh , undoName );
        }

        var group = Undo.AddComponent<LODGroup>( fall.gameObject );
        group.SetLODs( levels );
        group.RecalculateBounds();

        Undo.RecordObject( fall , undoName );
        fall.lodRenderers = renderers;
        EditorUtility.SetDirty( fall );
        return true;
    }

    public static void Remove( Waterfall fall )
    {
        if ( fall.many ) {
            foreach (var part in WaterfallGroups.Parts( fall ).ToList()) Remove( part );
            return;
        }

        Undo.RecordObject( fall , undoName );

        if ( fall.lodRenderers != null ) {
            foreach (var r in fall.lodRenderers) {
                if ( r != null ) {
                    Undo.DestroyObjectImmediate( r.gameObject );
                }
            }
        }

        fall.lodRenderers = null;
        var group = fall.GetComponent<LODGroup>();

        if ( group != null ) {
            Undo.DestroyObjectImmediate( group );
        }

        EditorUtility.SetDirty( fall );
    }


    // a run of vertex pairs ( left and right edge ) going down the fall
    struct Strand
    {
        public int first;
        public int count;
    }

    // From Waterfall.GenerateIndividualStrandsMesh : 2 verts per point, uv.x 0 and 1, uv.y starting at 0 on each strand
    static List<Strand> FindStrands( Mesh mesh )
    {
        var uvs = mesh.uv;

        if ( uvs.Length < 4 || uvs.Length % 2 != 0 || uvs[0].y != 0 ) {
            return null;
        }

        var strands = new List<Strand>();
        int first = 0;

        for ( int i = 0; i < uvs.Length; i += 2 ) {
            if ( uvs[i].x != 0 || uvs[i + 1].x != 1 || uvs[i].y != uvs[i + 1].y ) {
                return null;
            }

            if ( i > 0 && uvs[i].y == 0 ) {
                strands.Add( new Strand { first = first , count = ( i - first ) / 2 } );
                first = i;
            }
        }

        strands.Add( new Strand { first = first , count = ( uvs.Length - first ) / 2 } );
        return strands;
    }

    static Mesh Simplify( Mesh mesh , List<Strand> strands , Waterfall fall , float maxError , int everyNth )
    {
        var toWorld = fall.transform.localToWorldMatrix;
        var vertices = mesh.vertices;
        var normals = mesh.normals;
        var tangents = mesh.tangents;
        var colors = mesh.colors;
        var uvs = mesh.uv;

        // the kept verts, by their index in the full mesh, and how wide each should be
        var kept = new List<int>();
        var newVertices = new List<Vector3>();
        var triangles = new List<int>();

        for ( int s = 0; s < strands.Count; s++ ) {
            // one that others flow into always stays , they'd end in mid air without it
            bool joined = fall.joins != null && fall.joins.Contains( s );

            if ( !joined && s % everyNth != 0 ) {
                continue;
            }

            int widen = joined ? 1 : everyNth;
            var strand = strands[s];
            var centers = new Vector3[strand.count];

            for ( int j = 0; j < strand.count; j++ ) {
                int v = strand.first + j * 2;
                centers[j] = toWorld.MultiplyPoint3x4( ( vertices[v] + vertices[v + 1] ) * .5f );
            }

            var keep = new bool[strand.count];
            keep[0] = keep[strand.count - 1] = true;
            KeepPoints( centers , 0 , strand.count - 1 , maxError , keep );

            bool isFirst = true;

            for ( int j = 0; j < strand.count; j++ ) {
                if ( !keep[j] ) {
                    continue;
                }

                int v = strand.first + j * 2;
                int n = newVertices.Count;
                var center = ( vertices[v] + vertices[v + 1] ) * .5f;

                kept.Add( v );
                kept.Add( v + 1 );
                newVertices.Add( center + ( vertices[v] - center ) * widen );
                newVertices.Add( center + ( vertices[v + 1] - center ) * widen );

                if ( !isFirst ) {
                    triangles.AddRange( new[] { n - 2 , n - 1 , n + 1 , n - 2 , n + 1 , n } );
                }

                isFirst = false;
            }
        }

        var result = new Mesh { indexFormat = mesh.indexFormat };
        result.SetVertices( newVertices );
        result.SetTriangles( triangles , 0 );
        result.SetNormals( kept.Select( v => normals[v] ).ToList() );
        result.SetTangents( kept.Select( v => tangents[v] ).ToList() );
        result.SetColors( kept.Select( v => colors[v] ).ToList() );
        result.SetUVs( 0 , kept.Select( v => uvs[v] ).ToList() );
        result.RecalculateBounds();
        return result;
    }

    // Splits wherever the strand is furthest from a straight line between the two ends, till it's all close enough.
    // Compared at the same uv ( not just the closest spot on the line ) so the texture doesn't slide either
    static void KeepPoints( Vector3[] points , int from , int to , float maxError , bool[] keep )
    {
        int furthest = -1;
        float worst = maxError;

        for ( int i = from + 1; i < to; i++ ) {
            float error = Vector3.Distance( points[i] , Vector3.Lerp( points[from] , points[to] , ( i - from ) / (float)( to - from ) ) );

            if ( error > worst ) {
                worst = error;
                furthest = i;
            }
        }

        if ( furthest < 0 ) {
            return;
        }

        keep[furthest] = true;
        KeepPoints( points , from , furthest , maxError , keep );
        KeepPoints( points , furthest , to , maxError , keep );
    }
}
