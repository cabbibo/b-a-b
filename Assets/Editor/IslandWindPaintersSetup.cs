using System.Collections.Generic;
using System.Linq;
using IMMATERIA;
using UnityEditor;
using UnityEngine;

/*

    Bird Island > Terrain > Workspace Wind + Pop-out Painters

    Sets the open island scene(s) up like USEFUL_SCENES/ActivityPrefabWorkspace :

    Painters : only painted from the pop out ( Bird Island > Terrain > Terrain Painter ). The in-scene Wind / Biome /
        Food painters get taken out of the island's cycle tree and tucked under their own ( switched off )
        SelfCycle, like the workspace : "WindPainterCycle", "Biome Painter Cycle", "Food Painter Cycle".
        Switch one of those on if you ever want the old in-scene painter back. The game keeps reading
        the painted .exr maps off IslandData, same as before.

    WindParticles : the workspace's wind : 10000 particles, the Flow2 kernel ( respawns around
        what the camera sees ), and a BindCameraData so Flow2 gets the camera.

    Undo-able, run it again and it skips what's already done. Save the scene afterwards.

*/
public static class IslandWindPaintersSetup
{
    // wrapper name -> the painters that go in it ( names as they are in the island scenes )
    static readonly (string wrapper, string[] painters)[] PainterGroups =
    {
        ( "WindPainterCycle" , new[] { "WindPainter" } ) ,
        ( "Biome Painter Cycle" , new[] { "BiomePainter1" , "BiomePainter2" } ) ,
        ( "Food Painter Cycle" , new[] { "FoodPainter" } ) ,
    };

    const int    WindParticleCount = 10000;
    const string WindKernel        = "Flow2";


    [MenuItem( "Bird Island/Terrain/Workspace Wind + Pop-out Painters" )]
    static void Run()
    {
        var log = new List<string>();

        for ( int s = 0; s < UnityEngine.SceneManagement.SceneManager.sceneCount; s++ ) {
            var scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt( s );

            if ( !scene.isLoaded ) {
                continue;
            }

            var roots = scene.GetRootGameObjects();
            var allCycles = roots.SelectMany( r => r.GetComponentsInChildren<Cycle>( true ) ).ToList();

            int painters = SetUpPainters( roots , allCycles );
            int wind = SetUpWind( roots );

            if ( painters > 0 || wind > 0 ) {
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty( scene );
                log.Add( scene.name + " : " + painters + " painter(s) moved to the pop out, " + wind + " wind particle setup(s) updated" );
            }
        }

        Debug.Log( log.Count > 0
            ? "[Island Setup] " + string.Join( "\n" , log ) + "\nSave the scene to keep it."
            : "[Island Setup] Nothing to change ( already set up, or no island scene open )." );
    }


    static int SetUpPainters( GameObject[] roots , List<Cycle> allCycles )
    {
        int moved = 0;

        foreach (var (wrapperName, painterNames) in PainterGroups) {
            // painters still out in the cycle tree ( already under a SelfCycle = done )
            var painters = roots
                .SelectMany( r => r.GetComponentsInChildren<TerrainPainter>( true ) )
                .Where( p => painterNames.Contains( p.gameObject.name ) )
                .Where( p => p.transform.parent == null || p.transform.parent.GetComponent<SelfCycle>() == null )
                .ToList();

            if ( painters.Count == 0 ) {
                continue;
            }

            // switched off wrapper, where the painters were
            Transform parent = painters[0].transform.parent;

            var wrapper = new GameObject( wrapperName );
            wrapper.SetActive( false ); // before the SelfCycle goes on, so it never starts up
            Undo.RegisterCreatedObjectUndo( wrapper , "Pop-out Painters" );

            if ( parent != null ) {
                Undo.SetTransformParent( wrapper.transform , parent , "Pop-out Painters" );
            } else {
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene( wrapper , painters[0].gameObject.scene );
            }

            wrapper.transform.localPosition = Vector3.zero;
            wrapper.transform.localRotation = Quaternion.identity;
            wrapper.transform.localScale = Vector3.one;

            var self = Undo.AddComponent<SelfCycle>( wrapper );
            self.Cycles = new List<Cycle>();

            foreach (var painter in painters) {
                // out of every cycle list that would still run it ( its own children aside )
                var own = new HashSet<Cycle>( painter.GetComponentsInChildren<Cycle>( true ) );

                foreach (var c in allCycles) {
                    if ( c == null || own.Contains( c ) || c.Cycles == null || !c.Cycles.Any( own.Contains ) ) {
                        continue;
                    }

                    Undo.RecordObject( c , "Pop-out Painters" );
                    c.Cycles.RemoveAll( own.Contains );
                    EditorUtility.SetDirty( c );
                }

                self.Cycles.Add( painter );
                Undo.SetTransformParent( painter.transform , wrapper.transform , "Pop-out Painters" );
                moved++;
            }

            EditorUtility.SetDirty( self );
        }

        return moved;
    }


    static int SetUpWind( GameObject[] roots )
    {
        int changed = 0;

        var winds = roots
            .SelectMany( r => r.GetComponentsInChildren<Simulation>( true ) )
            .Where( s => s.gameObject.name == "WindParticles" );

        foreach (var sim in winds) {
            bool did = false;

            if ( sim.form is Particles particles && particles.count != WindParticleCount ) {
                Undo.RecordObject( particles , "Workspace Wind" );
                particles.count = WindParticleCount;
                EditorUtility.SetDirty( particles );
                did = true;
            }

            if ( sim.life != null && sim.life.kernelName != WindKernel ) {
                Undo.RecordObject( sim.life , "Workspace Wind" );
                sim.life.kernelName = WindKernel;
                EditorUtility.SetDirty( sim.life );
                did = true;
            }

            // Flow2 needs the camera
            if ( sim.GetComponent<BindCameraData>() == null && sim.life != null ) {
                var bind = Undo.AddComponent<BindCameraData>( sim.gameObject );
                bind.toBind = sim.life;
                bind.data = sim.data;
                bind.Cycles = new List<Cycle>();

                Undo.RecordObject( sim , "Workspace Wind" );
                sim.Cycles ??= new List<Cycle>();
                sim.Cycles.Add( bind );
                sim.binders = ( sim.binders ?? new Binder[0] ).Append( bind ).ToArray();
                EditorUtility.SetDirty( sim );
                did = true;
            }

            if ( did ) {
                changed++;
            }
        }

        return changed;
    }
}
