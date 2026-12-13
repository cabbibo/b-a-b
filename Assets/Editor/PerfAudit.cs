// Static (edit-mode) performance audit of scenes: meshes, materials, shaders, textures,
// lights, particles, terrains, cameras, script counts. No play mode needed.
//
// In editor:  Tools/Wren/Perf Audit/...
// Headless:   Unity.exe -batchmode -projectPath <proj> -executeMethod PerfAudit.RunBatch -quit
//             [-auditScenes "a.unity;b.unity"] [-auditOut <dir>]
// Output: <project>/PerfAudit/*.md + *.csv
//
// Limits: only sees what is saved in the scene (inactive objects included, flagged).
// Anything spawned at runtime, MaterialPropertyBlocks and procedural draws are not counted.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class PerfAudit {

    const string FinalDir = "Assets/Scenes/FINAL_SCENES";
    static readonly string[] KeyScenes = {
        FinalDir + "/BaseScene.unity",
        FinalDir + "/Islands/TutorialIsland.unity",
        FinalDir + "/TheEther.unity",
    };

    [MenuItem( "Tools/Wren/Perf Audit/Base + Tutorial + Ether" )]
    static void MenuKey() { RunInteractive( KeyScenes ); }

    [MenuItem( "Tools/Wren/Perf Audit/All FINAL_SCENES" )]
    static void MenuAll() { RunInteractive( AllFinalScenes() ); }

    [MenuItem( "Tools/Wren/Perf Audit/Open Scenes Only" )]
    static void MenuOpen() {
        var outDir = DefaultOut();
        var g = new Global();
        for ( int i = 0; i < SceneManager.sceneCount; i++ ) AuditScene( SceneManager.GetSceneAt( i ), outDir, g );
        WriteGlobal( g, outDir );
        EditorUtility.RevealInFinder( outDir );
    }

    static string[] AllFinalScenes() {
        return AssetDatabase.FindAssets( "t:Scene", new[] { FinalDir } )
            .Select( AssetDatabase.GUIDToAssetPath ).OrderBy( p => p ).ToArray();
    }

    static string DefaultOut() { return Path.GetFullPath( Path.Combine( Application.dataPath, "../PerfAudit" ) ); }

    static void RunInteractive( string[] scenes ) {
        if ( !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() ) return;
        var setup = EditorSceneManager.GetSceneManagerSetup();
        try { Run( scenes, DefaultOut() ); }
        finally {
            EditorUtility.ClearProgressBar();
            if ( setup != null && setup.Length > 0 ) EditorSceneManager.RestoreSceneManagerSetup( setup );
        }
        EditorUtility.RevealInFinder( DefaultOut() );
    }

    public static void RunBatch() {
        var args = Environment.GetCommandLineArgs();
        string scenesArg = ArgVal( args, "-auditScenes" );
        string outDir = ArgVal( args, "-auditOut" ) ?? DefaultOut();
        string[] scenes = scenesArg != null ? scenesArg.Split( ';' ) : AllFinalScenes();
        Run( scenes, outDir );
    }

    static string ArgVal( string[] a, string k ) {
        int i = Array.IndexOf( a, k );
        return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
    }

    // ------------------------------------------------------------------ data

    class Global {
        public Dictionary<Shader, ShaderInfo> shaders = new Dictionary<Shader, ShaderInfo>();
        public Dictionary<Texture, TexInfo> textures = new Dictionary<Texture, TexInfo>();
        public Dictionary<Mesh, MeshInfo> meshes = new Dictionary<Mesh, MeshInfo>();
        public List<string> sceneSummaries = new List<string>();
    }
    class ShaderInfo {
        public Shader s; public HashSet<string> scenes = new HashSet<string>(); public HashSet<Material> mats = new HashSet<Material>();
        public int renderers; public long tris;
    }
    class TexInfo { public Texture t; public HashSet<string> scenes = new HashSet<string>(); public HashSet<string> usedBy = new HashSet<string>(); }
    class MeshInfo { public Mesh m; public HashSet<string> scenes = new HashSet<string>(); public int instances; }

    class RendRow {
        public string path, type; public bool active; public int lod = -1; public long tris; public int verts;
        public int matSlots, subMeshes; public ShadowCastingMode shadows; public bool batchStatic;
        public string mesh, shaders;
    }

    // ------------------------------------------------------------------ run

    static void Run( string[] scenes, string outDir ) {
        Directory.CreateDirectory( outDir );
        var g = new Global();
        for ( int i = 0; i < scenes.Length; i++ ) {
            string path = scenes[i].Trim();
            if ( path.Length == 0 ) continue;
            if ( !Application.isBatchMode )
                EditorUtility.DisplayProgressBar( "Perf Audit", path, (float)i / scenes.Length );
            Debug.Log( "[PerfAudit] opening " + path );
            Scene sc;
            try { sc = EditorSceneManager.OpenScene( path, OpenSceneMode.Single ); }
            catch ( Exception e ) { Debug.LogError( "[PerfAudit] failed to open " + path + ": " + e.Message ); continue; }
            try { AuditScene( sc, outDir, g ); }
            catch ( Exception e ) { Debug.LogError( "[PerfAudit] audit failed " + path + ": " + e ); }
            EditorUtility.UnloadUnusedAssetsImmediate();
        }
        WriteGlobal( g, outDir );
        Debug.Log( "[PerfAudit] done -> " + outDir );
    }

    static bool IsEditorOnly( GameObject go ) {
        for ( var t = go.transform; t != null; t = t.parent ) if ( t.CompareTag( "EditorOnly" ) ) return true;
        return false;
    }

    static string PathOf( Transform t ) {
        var sb = new StringBuilder( t.name );
        for ( t = t.parent; t != null; t = t.parent ) sb.Insert( 0, t.name + "/" );
        return sb.ToString();
    }

    static long Tris( Mesh m, out int verts ) {
        verts = 0; if ( m == null ) return 0;
        verts = m.vertexCount; long tris = 0;
        for ( int s = 0; s < m.subMeshCount; s++ ) {
            var top = m.GetTopology( s ); long ic = (long)m.GetIndexCount( s );
            if ( top == MeshTopology.Triangles ) tris += ic / 3;
            else if ( top == MeshTopology.Quads ) tris += ic / 2;
        }
        return tris;
    }

    // ------------------------------------------------------------------ per scene

    static void AuditScene( Scene sc, string outDir, Global g ) {
        string sn = sc.name;
        var roots = sc.GetRootGameObjects();
        var all = roots.SelectMany( r => r.GetComponentsInChildren<Transform>( true ) )
                       .Select( t => t.gameObject ).Where( go => !IsEditorOnly( go ) ).ToList();

        // LOD membership
        var lodOf = new Dictionary<Renderer, int>();
        var lodGroups = all.SelectMany( go => go.GetComponents<LODGroup>() ).ToList();
        foreach ( var lg in lodGroups ) {
            var lods = lg.GetLODs();
            for ( int i = 0; i < lods.Length; i++ )
                foreach ( var r in lods[i].renderers ) if ( r != null && !lodOf.ContainsKey( r ) ) lodOf[r] = i;
        }

        var rows = new List<RendRow>();
        var sceneMats = new Dictionary<Material, int>();
        var rendTypeCount = new Dictionary<string, int>();
        foreach ( var go in all ) {
            foreach ( var r in go.GetComponents<Renderer>() ) {
                string rt = r.GetType().Name;
                rendTypeCount[rt] = rendTypeCount.TryGetValue( rt, out var c ) ? c + 1 : 1;
                Mesh mesh = null;
                if ( r is SkinnedMeshRenderer smr ) mesh = smr.sharedMesh;
                else if ( r is MeshRenderer ) { var mf = r.GetComponent<MeshFilter>(); mesh = mf ? mf.sharedMesh : null; }
                var row = new RendRow {
                    path = PathOf( r.transform ), type = rt,
                    active = r.enabled && go.activeInHierarchy,
                    lod = lodOf.TryGetValue( r, out var li ) ? li : -1,
                    shadows = r.shadowCastingMode,
                    batchStatic = ( GameObjectUtility.GetStaticEditorFlags( go ) & StaticEditorFlags.BatchingStatic ) != 0,
                    mesh = mesh ? mesh.name : "",
                };
                row.tris = Tris( mesh, out row.verts );
                row.subMeshes = mesh ? mesh.subMeshCount : 0;
                var mats = r.sharedMaterials;
                row.matSlots = mats.Length;
                row.shaders = string.Join( "|", mats.Select( m => m && m.shader ? m.shader.name : "NULL" ).Distinct() );
                rows.Add( row );

                if ( mesh ) {
                    if ( !g.meshes.TryGetValue( mesh, out var mi ) ) g.meshes[mesh] = mi = new MeshInfo { m = mesh };
                    mi.scenes.Add( sn ); mi.instances++;
                }
                foreach ( var m in mats ) {
                    if ( !m ) continue;
                    sceneMats[m] = sceneMats.TryGetValue( m, out var n ) ? n + 1 : 1;
                    if ( m.shader ) {
                        if ( !g.shaders.TryGetValue( m.shader, out var si ) ) g.shaders[m.shader] = si = new ShaderInfo { s = m.shader };
                        si.scenes.Add( sn ); si.mats.Add( m ); si.renderers++; si.tris += row.tris;
                    }
                    CollectTextures( m, sn, "mat:" + m.name, g );
                }
            }
        }

        // terrains
        var terrains = all.SelectMany( go => go.GetComponents<Terrain>() ).ToList();
        foreach ( var t in terrains ) {
            if ( t.materialTemplate ) {
                var m = t.materialTemplate;
                if ( !g.shaders.TryGetValue( m.shader, out var si ) ) g.shaders[m.shader] = si = new ShaderInfo { s = m.shader };
                si.scenes.Add( sn ); si.mats.Add( m ); si.renderers++;
                CollectTextures( m, sn, "terrainMat:" + m.name, g );
            }
            var td = t.terrainData; if ( !td ) continue;
            foreach ( var l in td.terrainLayers ) if ( l ) {
                AddTex( l.diffuseTexture, sn, "terrainLayer:" + l.name, g );
                AddTex( l.normalMapTexture, sn, "terrainLayer:" + l.name, g );
                AddTex( l.maskMapTexture, sn, "terrainLayer:" + l.name, g );
            }
            foreach ( var dp in td.detailPrototypes ) if ( dp.prototypeTexture ) AddTex( dp.prototypeTexture, sn, "terrainDetail", g );
        }

        var active = rows.Where( r => r.active ).ToList();
        // "visible worst case": active, and LOD0 or no LOD
        var worst = active.Where( r => r.lod <= 0 ).ToList();

        var sb = new StringBuilder();
        sb.AppendLine( "# Perf audit: " + sn ).AppendLine();
        sb.AppendLine( "Path: `" + sc.path + "`  " ).AppendLine();
        sb.AppendLine( "## Summary" );
        sb.AppendLine( "| metric | value |" ).AppendLine( "|---|---|" );
        void Kv( string k, object v ) { sb.AppendLine( "| " + k + " | " + v + " |" ); }
        Kv( "GameObjects (excl. EditorOnly)", all.Count );
        Kv( "GameObjects inactive", all.Count( go => !go.activeInHierarchy ) );
        Kv( "Renderers total / active", rows.Count + " / " + active.Count );
        Kv( "Renderer types", string.Join( ", ", rendTypeCount.OrderByDescending( k => k.Value ).Select( k => k.Key + " " + k.Value ) ) );
        Kv( "Tris: active, LOD0/no-LOD (worst case if all on screen)", worst.Sum( r => r.tris ).ToString( "N0" ) );
        Kv( "Tris: active, all LOD levels summed", active.Sum( r => r.tris ).ToString( "N0" ) );
        Kv( "Tris: inactive renderers (may turn on at runtime)", rows.Where( r => !r.active ).Sum( r => r.tris ).ToString( "N0" ) );
        Kv( "Material slots on active worst-case renderers (draw-call proxy)", worst.Sum( r => r.matSlots ) );
        Kv( "...of which shadow casting", worst.Where( r => r.shadows != ShadowCastingMode.Off ).Sum( r => r.matSlots ) );
        Kv( "...of which NOT batching-static", worst.Where( r => !r.batchStatic ).Sum( r => r.matSlots ) );
        Kv( "Unique materials", sceneMats.Count );
        Kv( "Materials with GPU instancing on", sceneMats.Keys.Count( m => m.enableInstancing ) );
        Kv( "Transparent material slots (queue>=2500)", worst.Sum( r => 0 ) + sceneMats.Where( k => k.Key.renderQueue >= 2500 ).Sum( k => k.Value ) );
        Kv( "Unique shaders", sceneMats.Keys.Where( m => m.shader ).Select( m => m.shader ).Distinct().Count() );
        Kv( "LODGroups", lodGroups.Count );
        Kv( "Renderers with more materials than submeshes (extra full passes)", rows.Count( r => r.subMeshes > 0 && r.matSlots > r.subMeshes ) );
        Kv( "Missing/NULL materials or error shader", rows.Count( r => r.shaders.Contains( "NULL" ) || r.shaders.Contains( "InternalErrorShader" ) ) );
        sb.AppendLine();

        // Top renderers
        sb.AppendLine( "## Top 40 active renderers by tris (LOD0/no-LOD)" );
        sb.AppendLine( "| tris | verts | type | LOD | mats | shadows | static | mesh | shaders | path |" );
        sb.AppendLine( "|---:|---:|---|---|---:|---|---|---|---|---|" );
        foreach ( var r in worst.OrderByDescending( r => r.tris ).Take( 40 ) )
            sb.AppendLine( $"| {r.tris:N0} | {r.verts:N0} | {r.type} | {r.lod} | {r.matSlots} | {r.shadows} | {( r.batchStatic ? "y" : "" )} | {Esc( r.mesh )} | {Esc( r.shaders )} | {Esc( r.path )} |" );
        sb.AppendLine();

        // Mesh instance hotspots: same mesh many times, not static, no instancing
        sb.AppendLine( "## Meshes repeated in this scene (instancing / static batching candidates)" );
        sb.AppendLine( "| mesh | count | tris each | total tris | non-static | any mat instancing |" );
        sb.AppendLine( "|---|---:|---:|---:|---:|---|" );
        var byMesh = worst.Where( r => r.mesh != "" ).GroupBy( r => r.mesh ).Where( gp => gp.Count() >= 8 )
            .OrderByDescending( gp => gp.Sum( r => r.tris ) ).Take( 25 );
        foreach ( var gp in byMesh ) {
            var f = gp.First();
            sb.AppendLine( $"| {Esc( gp.Key )} | {gp.Count()} | {f.tris:N0} | {gp.Sum( r => r.tris ):N0} | {gp.Count( r => !r.batchStatic )} | {Esc( f.shaders )} |" );
        }
        sb.AppendLine();

        // Shader usage in scene
        sb.AppendLine( "## Shaders used in this scene" );
        sb.AppendLine( "| shader | renderer slots | tris drawn with it | materials |" );
        sb.AppendLine( "|---|---:|---:|---:|" );
        var shUse = new Dictionary<string, (int slots, long tris, HashSet<Material> mats)>();
        foreach ( var r in worst ) foreach ( var s in r.shaders.Split( '|' ) ) {
            if ( !shUse.TryGetValue( s, out var v ) ) v = ( 0, 0, new HashSet<Material>() );
            v.slots += r.matSlots; v.tris += r.tris; shUse[s] = v;
        }
        foreach ( var kv in sceneMats ) if ( kv.Key.shader && shUse.TryGetValue( kv.Key.shader.name, out var v2 ) ) v2.mats.Add( kv.Key );
        foreach ( var kv in shUse.OrderByDescending( k => k.Value.tris ) )
            sb.AppendLine( $"| {Esc( kv.Key )} | {kv.Value.slots} | {kv.Value.tris:N0} | {kv.Value.mats.Count} |" );
        sb.AppendLine();

        // Lights
        var lights = all.SelectMany( go => go.GetComponents<Light>() ).ToList();
        sb.AppendLine( "## Lights" );
        sb.AppendLine( "| name | type | mode | shadows | range | intensity | active | path |" );
        sb.AppendLine( "|---|---|---|---|---:|---:|---|---|" );
        foreach ( var l in lights.OrderBy( l => l.lightmapBakeType ).ThenBy( l => l.type ) )
            sb.AppendLine( $"| {Esc( l.name )} | {l.type} | {l.lightmapBakeType} | {l.shadows} | {l.range:0.#} | {l.intensity:0.##} | {( l.enabled && l.gameObject.activeInHierarchy ? "y" : "" )} | {Esc( PathOf( l.transform ) )} |" );
        sb.AppendLine();

        // Cameras
        var cams = all.SelectMany( go => go.GetComponents<Camera>() ).ToList();
        sb.AppendLine( "## Cameras (each enabled camera = a full scene render)" );
        sb.AppendLine( "| name | active | path | HDR | MSAA | depthTex | targetTexture | far | cullingMask | path |" );
        sb.AppendLine( "|---|---|---|---|---|---|---|---:|---|---|" );
        foreach ( var c in cams )
            sb.AppendLine( $"| {Esc( c.name )} | {( c.enabled && c.gameObject.activeInHierarchy ? "y" : "" )} | {c.renderingPath} | {c.allowHDR} | {c.allowMSAA} | {c.depthTextureMode} | {( c.targetTexture ? c.targetTexture.name + " " + c.targetTexture.width + "x" + c.targetTexture.height : "" )} | {c.farClipPlane:0} | {c.cullingMask} | {Esc( PathOf( c.transform ) )} |" );
        sb.AppendLine();

        // Reflection probes
        var probes = all.SelectMany( go => go.GetComponents<ReflectionProbe>() ).ToList();
        if ( probes.Count > 0 ) {
            sb.AppendLine( "## Reflection probes" );
            sb.AppendLine( "| name | mode | refresh | timeSlicing | resolution | active |" ).AppendLine( "|---|---|---|---|---:|---|" );
            foreach ( var p in probes )
                sb.AppendLine( $"| {Esc( PathOf( p.transform ) )} | {p.mode} | {p.refreshMode} | {p.timeSlicingMode} | {p.resolution} | {( p.enabled && p.gameObject.activeInHierarchy ? "y" : "" )} |" );
            sb.AppendLine();
        }

        // Particles
        var ps = all.SelectMany( go => go.GetComponents<ParticleSystem>() ).ToList();
        if ( ps.Count > 0 ) {
            sb.AppendLine( "## Particle systems (top 30 by maxParticles)" );
            sb.AppendLine( "| path | maxParticles | rate/time | renderMode | mesh tris | collision | lights | trails | shadows | active |" );
            sb.AppendLine( "|---|---:|---:|---|---:|---|---|---|---|---|" );
            foreach ( var p in ps.OrderByDescending( p => p.main.maxParticles ).Take( 30 ) ) {
                var pr = p.GetComponent<ParticleSystemRenderer>();
                int mt = 0; if ( pr && pr.renderMode == ParticleSystemRenderMode.Mesh && pr.mesh ) mt = (int)Tris( pr.mesh, out _ );
                sb.AppendLine( $"| {Esc( PathOf( p.transform ) )} | {p.main.maxParticles} | {p.emission.rateOverTimeMultiplier:0.#} | {( pr ? pr.renderMode.ToString() : "" )} | {mt} | {( p.collision.enabled ? p.collision.type.ToString() : "" )} | {( p.lights.enabled ? "y" : "" )} | {( p.trails.enabled ? "y" : "" )} | {( pr ? pr.shadowCastingMode.ToString() : "" )} | {( p.gameObject.activeInHierarchy ? "y" : "" )} |" );
            }
            sb.AppendLine( $"\nTotal particle systems: {ps.Count}, sum maxParticles (active): {ps.Where( p => p.gameObject.activeInHierarchy ).Sum( p => (long)p.main.maxParticles ):N0}\n" );
        }

        // Terrains
        if ( terrains.Count > 0 ) {
            sb.AppendLine( "## Terrains" );
            sb.AppendLine( "| path | heightmap | pixelError | basemapDist | drawInstanced | layers | alphamapRes | detailRes | detailProtos | detailDist | detailDensity | trees | treeDist | billboardStart | shadows | active |" );
            sb.AppendLine( "|---|---:|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---|---|" );
            foreach ( var t in terrains ) {
                var td = t.terrainData;
                sb.AppendLine( $"| {Esc( PathOf( t.transform ) )} | {td?.heightmapResolution} | {t.heightmapPixelError} | {t.basemapDistance} | {t.drawInstanced} | {td?.terrainLayers.Length} | {td?.alphamapResolution} | {td?.detailResolution} | {td?.detailPrototypes.Length} | {t.detailObjectDistance} | {t.detailObjectDensity} | {td?.treeInstanceCount} | {t.treeDistance} | {t.treeBillboardDistance} | {t.shadowCastingMode} | {( t.enabled && t.gameObject.activeInHierarchy ? "y" : "" )} |" );
            }
            sb.AppendLine();
        }

        // Scripts
        var scriptCounts = all.SelectMany( go => go.GetComponents<MonoBehaviour>() )
            .Where( m => m != null ).GroupBy( m => m.GetType().FullName )
            .Select( gp => (name: gp.Key, total: gp.Count(), active: gp.Count( m => m.isActiveAndEnabled ),
                            update: HasMsg( gp.First().GetType() )) )
            .OrderByDescending( x => x.active ).ToList();
        int missing = all.Sum( go => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount( go ) );
        sb.AppendLine( "## MonoBehaviours (top 50 by active count)" );
        sb.AppendLine( $"Missing scripts: {missing}\n" );
        sb.AppendLine( "| type | active | total | per-frame messages |" ).AppendLine( "|---|---:|---:|---|" );
        foreach ( var s in scriptCounts.Take( 50 ) ) sb.AppendLine( $"| {s.name} | {s.active} | {s.total} | {s.update} |" );
        sb.AppendLine();

        // Audio / misc
        sb.AppendLine( "## Misc" );
        var srcs = all.SelectMany( go => go.GetComponents<AudioSource>() ).ToList();
        sb.AppendLine( $"- AudioSources: {srcs.Count} ({srcs.Count( a => a.isActiveAndEnabled )} active, {srcs.Count( a => a.isActiveAndEnabled && a.playOnAwake )} playOnAwake)" );
        sb.AppendLine( $"- Canvases: {all.Sum( go => go.GetComponents<Canvas>().Length )}" );
        sb.AppendLine( $"- Rigidbodies: {all.Sum( go => go.GetComponents<Rigidbody>().Length )}, MeshColliders: {all.Sum( go => go.GetComponents<MeshCollider>().Length )} (non-convex: {all.SelectMany( go => go.GetComponents<MeshCollider>() ).Count( m => !m.convex )})" );
        sb.AppendLine( $"- Animators: {all.Sum( go => go.GetComponents<Animator>().Length )} (cullingMode AlwaysAnimate: {all.SelectMany( go => go.GetComponents<Animator>() ).Count( a => a.cullingMode == AnimatorCullingMode.AlwaysAnimate )})" );
        sb.AppendLine( $"- PlayableDirectors: {all.Sum( go => go.GetComponents<UnityEngine.Playables.PlayableDirector>().Length )}" );
        sb.AppendLine( $"- Ambient: {RenderSettings.ambientMode}, fog: {RenderSettings.fog} {RenderSettings.fogMode}, skybox: {( RenderSettings.skybox ? RenderSettings.skybox.shader.name : "none" )}" );
        var lmCount = LightmapSettings.lightmaps?.Length ?? 0;
        sb.AppendLine( $"- Lightmaps: {lmCount}" );
        if ( RenderSettings.skybox ) CollectTextures( RenderSettings.skybox, sn, "skybox", g );
        if ( RenderSettings.skybox && RenderSettings.skybox.shader ) {
            var s = RenderSettings.skybox.shader;
            if ( !g.shaders.TryGetValue( s, out var si ) ) g.shaders[s] = si = new ShaderInfo { s = s };
            si.scenes.Add( sn ); si.mats.Add( RenderSettings.skybox );
        }
        foreach ( var ld in LightmapSettings.lightmaps ?? new LightmapData[0] ) {
            AddTex( ld.lightmapColor, sn, "lightmap", g ); AddTex( ld.lightmapDir, sn, "lightmap", g ); AddTex( ld.shadowMask, sn, "lightmap", g );
        }

        File.WriteAllText( Path.Combine( outDir, sn + ".md" ), sb.ToString() );

        // full renderer CSV
        var csv = new StringBuilder( "path,type,active,lod,tris,verts,matSlots,subMeshes,shadows,batchStatic,mesh,shaders\n" );
        foreach ( var r in rows.OrderByDescending( r => r.tris ) )
            csv.AppendLine( string.Join( ",", Csv( r.path ), r.type, r.active, r.lod, r.tris, r.verts, r.matSlots, r.subMeshes, r.shadows, r.batchStatic, Csv( r.mesh ), Csv( r.shaders ) ) );
        File.WriteAllText( Path.Combine( outDir, sn + "_renderers.csv" ), csv.ToString() );

        g.sceneSummaries.Add( $"| {sn} | {all.Count} | {active.Count} | {worst.Sum( r => r.tris ):N0} | {active.Sum( r => r.tris ):N0} | {worst.Sum( r => r.matSlots )} | {sceneMats.Count} | {lights.Count( l => l.lightmapBakeType != LightmapBakeType.Baked && l.isActiveAndEnabled )} | {lights.Count( l => l.lightmapBakeType != LightmapBakeType.Baked && l.isActiveAndEnabled && l.shadows != LightShadows.None )} | {cams.Count( c => c.isActiveAndEnabled )} | {ps.Count} | {terrains.Count} |" );
    }

    static readonly string[] PerFrame = { "Update", "LateUpdate", "FixedUpdate", "OnGUI", "OnRenderImage", "OnWillRenderObject", "OnPreRender", "OnPostRender" };
    static string HasMsg( Type t ) {
        var found = new List<string>();
        foreach ( var n in PerFrame ) {
            for ( var tt = t; tt != null && tt != typeof( MonoBehaviour ); tt = tt.BaseType ) {
                if ( tt.GetMethod( n, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly ) != null ) { found.Add( n ); break; }
            }
        }
        return string.Join( " ", found );
    }

    static void CollectTextures( Material m, string sn, string by, Global g ) {
        if ( !m ) return;
        foreach ( var p in m.GetTexturePropertyNames() ) {
            Texture t = null; try { t = m.GetTexture( p ); } catch { }
            AddTex( t, sn, by, g );
        }
    }
    static void AddTex( Texture t, string sn, string by, Global g ) {
        if ( !t ) return;
        if ( !g.textures.TryGetValue( t, out var ti ) ) g.textures[t] = ti = new TexInfo { t = t };
        ti.scenes.Add( sn ); if ( ti.usedBy.Count < 4 ) ti.usedBy.Add( by );
    }

    // ------------------------------------------------------------------ global

    static MethodInfo s_variantCount, s_storageSize;
    static ulong VariantCount( Shader s, bool sceneOnly ) {
        try {
            if ( s_variantCount == null )
                s_variantCount = typeof( ShaderUtil ).GetMethod( "GetVariantCount", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public );
            if ( s_variantCount == null ) return 0;
            return Convert.ToUInt64( s_variantCount.Invoke( null, new object[] { s, sceneOnly } ) );
        } catch { return 0; }
    }
    static long TexBytes( Texture t ) {
        try {
            if ( s_storageSize == null ) {
                var tu = typeof( Editor ).Assembly.GetType( "UnityEditor.TextureUtil" );
                s_storageSize = tu?.GetMethod( "GetStorageMemorySizeLong", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic );
            }
            if ( s_storageSize != null ) return Convert.ToInt64( s_storageSize.Invoke( null, new object[] { t } ) );
        } catch { }
        return Profiler.GetRuntimeMemorySizeLong( t );
    }

    static void WriteGlobal( Global g, string outDir ) {
        var sb = new StringBuilder();
        sb.AppendLine( "# Perf audit: overview" ).AppendLine();
        sb.AppendLine( "Generated " + DateTime.Now.ToString( "yyyy-MM-dd HH:mm" ) + " (edit-mode, static). Runtime-spawned content not included.\n" );
        sb.AppendLine( "## Scenes" );
        sb.AppendLine( "| scene | GOs | active renderers | tris worst (LOD0) | tris all LODs | mat slots | materials | rt lights | rt shadow lights | cameras | particle sys | terrains |" );
        sb.AppendLine( "|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|" );
        foreach ( var s in g.sceneSummaries ) sb.AppendLine( s );
        sb.AppendLine();

        // Shaders
        sb.AppendLine( "## Shaders (sorted by tris drawn)" );
        sb.AppendLine( "| shader | scenes | mats | renderer slots | tris | passes | keywords | variants (total) | tess/geom | grabpass | multi_compile lines | errors | asset |" );
        sb.AppendLine( "|---|---|---:|---:|---:|---:|---:|---:|---|---|---:|---:|---|" );
        var shCsv = new StringBuilder( "shader,scenes,mats,rendererSlots,tris,passes,keywords,variants,tessGeom,grabpass,multiCompile,errors,asset\n" );
        foreach ( var si in g.shaders.Values.Where( x => x.s ).OrderByDescending( x => x.tris ) ) {
            var s = si.s;
            string ap = AssetDatabase.GetAssetPath( s );
            int passes = 0;
            try { var sd = ShaderUtil.GetShaderData( s ); if ( sd != null && sd.ActiveSubshader != null ) passes = sd.ActiveSubshader.PassCount; } catch { }
            int kw = 0; try { kw = (int)s.keywordSpace.keywordCount; } catch { }
            ulong vars = VariantCount( s, false );
            int errs = 0; try { errs = ShaderUtil.GetShaderMessages( s ).Count( m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error ); } catch { }
            string tess = "", grab = ""; int mc = 0;
            if ( ap.EndsWith( ".shader" ) && File.Exists( ap ) ) {
                var src = File.ReadAllText( ap );
                if ( src.Contains( "#pragma hull" ) || src.Contains( "tessellate:" ) ) tess += "tess ";
                if ( src.Contains( "#pragma geometry" ) ) tess += "geom";
                if ( src.Contains( "GrabPass" ) ) grab = "y";
                mc = src.Split( '\n' ).Count( l => l.Contains( "multi_compile" ) || l.Contains( "shader_feature" ) );
            }
            string scenes = string.Join( " ", si.scenes.OrderBy( x => x ) );
            sb.AppendLine( $"| {Esc( s.name )} | {scenes} | {si.mats.Count} | {si.renderers} | {si.tris:N0} | {passes} | {kw} | {vars:N0} | {tess} | {grab} | {mc} | {errs} | {Esc( ap )} |" );
            shCsv.AppendLine( string.Join( ",", Csv( s.name ), Csv( scenes ), si.mats.Count, si.renderers, si.tris, passes, kw, vars, tess.Trim(), grab, mc, errs, Csv( ap ) ) );
        }
        sb.AppendLine();
        File.WriteAllText( Path.Combine( outDir, "shaders.csv" ), shCsv.ToString() );

        // Textures
        var texRows = g.textures.Values.Where( x => x.t ).Select( ti => {
            var t = ti.t; string ap = AssetDatabase.GetAssetPath( t );
            var imp = AssetImporter.GetAtPath( ap ) as TextureImporter;
            string fmt = t is Texture2D t2 ? t2.format.ToString() : t is Cubemap cm ? cm.format.ToString() : t.GetType().Name;
            return (ti, t, ap, imp, fmt, bytes: TexBytes( t ));
        } ).OrderByDescending( x => x.bytes ).ToList();
        long total = texRows.Sum( x => x.bytes );
        sb.AppendLine( $"## Textures referenced by scene materials: {texRows.Count}, {total / 1048576.0:N1} MB (GPU, editor-platform estimate)\n" );
        sb.AppendLine( "| MB | size | format | mips | readable | maxSize | compression | crunch | scenes | used by | asset |" );
        sb.AppendLine( "|---:|---|---|---|---|---:|---|---|---|---|---|" );
        var txCsv = new StringBuilder( "bytes,width,height,format,mips,readable,maxSize,compression,crunch,npot,scenes,usedBy,asset\n" );
        foreach ( var x in texRows ) {
            var t = x.t;
            string mips = t.mipmapCount.ToString();
            string rd = x.imp != null && x.imp.isReadable ? "y" : "";
            string line = $"| {x.bytes / 1048576.0:N2} | {t.width}x{t.height} | {x.fmt} | {mips} | {rd} | {x.imp?.maxTextureSize} | {x.imp?.textureCompression} | {( x.imp != null && x.imp.crunchedCompression ? "y" : "" )} | {string.Join( " ", x.ti.scenes )} | {Esc( string.Join( " ", x.ti.usedBy ) )} | {Esc( x.ap )} |";
            if ( texRows.IndexOf( x ) < 80 ) sb.AppendLine( line );
            bool npot = ( t.width & ( t.width - 1 ) ) != 0 || ( t.height & ( t.height - 1 ) ) != 0;
            txCsv.AppendLine( string.Join( ",", x.bytes, t.width, t.height, x.fmt, mips, rd, x.imp?.maxTextureSize, x.imp?.textureCompression, x.imp?.crunchedCompression, npot, Csv( string.Join( " ", x.ti.scenes ) ), Csv( string.Join( " ", x.ti.usedBy ) ), Csv( x.ap ) ) );
        }
        sb.AppendLine( "\n(top 80 shown, full list in textures.csv)\n" );
        sb.AppendLine( $"- Uncompressed (RGBA32/RGB24/ARGB32/RGBAFloat/RGBAHalf): {texRows.Count( x => x.fmt.Contains( "RGBA32" ) || x.fmt.Contains( "RGB24" ) || x.fmt.Contains( "ARGB32" ) || x.fmt.Contains( "Float" ) || x.fmt.Contains( "Half" ) )}" );
        sb.AppendLine( $"- Read/Write enabled: {texRows.Count( x => x.imp != null && x.imp.isReadable )} ({texRows.Where( x => x.imp != null && x.imp.isReadable ).Sum( x => x.bytes ) / 1048576.0:N1} MB, doubled in RAM)" );
        sb.AppendLine( $"- No mipmaps (on 3D materials causes shimmer + cache misses): {texRows.Count( x => x.t.mipmapCount <= 1 )}" );
        sb.AppendLine( $"- 4K or larger: {texRows.Count( x => Mathf.Max( x.t.width, x.t.height ) >= 4096 )}\n" );
        File.WriteAllText( Path.Combine( outDir, "textures.csv" ), txCsv.ToString() );

        // Meshes
        var meshRows = g.meshes.Values.Where( x => x.m ).Select( mi => {
            var m = mi.m; string ap = AssetDatabase.GetAssetPath( m );
            var imp = AssetImporter.GetAtPath( ap ) as ModelImporter;
            long tris = Tris( m, out int verts );
            return (mi, m, ap, imp, tris, verts, bytes: Profiler.GetRuntimeMemorySizeLong( m ));
        } ).OrderByDescending( x => x.tris * Math.Max( 1, x.mi.instances ) ).ToList();
        sb.AppendLine( $"## Meshes: {meshRows.Count} unique, {meshRows.Sum( x => x.bytes ) / 1048576.0:N1} MB\n" );
        sb.AppendLine( "| tris | verts | instances | tris x inst | MB | readable | 32-bit idx | compression | scenes | asset |" );
        sb.AppendLine( "|---:|---:|---:|---:|---:|---|---|---|---|---|" );
        var meCsv = new StringBuilder( "tris,verts,instances,bytes,readable,idx32,compression,scenes,name,asset\n" );
        foreach ( var x in meshRows ) {
            string rd = x.m.isReadable ? "y" : "";
            string i32 = x.m.indexFormat == IndexFormat.UInt32 ? "y" : "";
            if ( meshRows.IndexOf( x ) < 60 )
                sb.AppendLine( $"| {x.tris:N0} | {x.verts:N0} | {x.mi.instances} | {x.tris * x.mi.instances:N0} | {x.bytes / 1048576.0:N2} | {rd} | {i32} | {x.imp?.meshCompression} | {string.Join( " ", x.mi.scenes )} | {Esc( string.IsNullOrEmpty( x.ap ) ? "(scene/procedural) " + x.m.name : x.ap + " :: " + x.m.name )} |" );
            meCsv.AppendLine( string.Join( ",", x.tris, x.verts, x.mi.instances, x.bytes, rd, i32, x.imp?.meshCompression, Csv( string.Join( " ", x.mi.scenes ) ), Csv( x.m.name ), Csv( x.ap ) ) );
        }
        sb.AppendLine( "\n(top 60 shown, full list in meshes.csv)\n" );
        sb.AppendLine( $"- Read/Write enabled meshes: {meshRows.Count( x => x.m.isReadable )} ({meshRows.Where( x => x.m.isReadable ).Sum( x => x.bytes ) / 1048576.0:N1} MB, kept in CPU RAM too)" );
        sb.AppendLine( $"- Meshes saved inside scenes (no asset path): {meshRows.Count( x => string.IsNullOrEmpty( x.ap ) )}" );
        File.WriteAllText( Path.Combine( outDir, "meshes.csv" ), meCsv.ToString() );

        // Quality settings snapshot
        sb.AppendLine( "\n## Quality settings (current level: " + QualitySettings.names[QualitySettings.GetQualityLevel()] + ")\n" );
        sb.AppendLine( $"- pixelLightCount {QualitySettings.pixelLightCount}, shadows {QualitySettings.shadows}, shadowResolution {QualitySettings.shadowResolution}, shadowDistance {QualitySettings.shadowDistance}, cascades {QualitySettings.shadowCascades}" );
        sb.AppendLine( $"- antiAliasing {QualitySettings.antiAliasing}, anisotropic {QualitySettings.anisotropicFiltering}, lodBias {QualitySettings.lodBias}, maxLOD {QualitySettings.maximumLODLevel}, globalTextureMipmapLimit {QualitySettings.globalTextureMipmapLimit}, softParticles {QualitySettings.softParticles}, realtimeReflectionProbes {QualitySettings.realtimeReflectionProbes}, vSync {QualitySettings.vSyncCount}" );

        File.WriteAllText( Path.Combine( outDir, "_Overview.md" ), sb.ToString() );
    }

    static string Esc( string s ) { return ( s ?? "" ).Replace( "|", "\\|" ).Replace( "\n", " " ); }
    static string Csv( string s ) { s = s ?? ""; return "\"" + s.Replace( "\"", "\"\"" ) + "\""; }
}
