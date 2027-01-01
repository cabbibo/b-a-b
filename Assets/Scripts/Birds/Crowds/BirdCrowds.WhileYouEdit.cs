#if UNITY_EDITOR
using System;
using System.Collections;
using CrystalBirds;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LivingBirds
{
// The painted living birds while you edit: the same flocks in the same places as in the game , in the Scene view without playing.
// Only as they are from afar: nobody is there for them to mind , so they don't scatter , land in trees or get eaten. Nothing of it is saved.
//
// Off and on with the crystal ones: Bird Island > Birds > Crystal birds fly while you edit
public partial class BirdCrowds
{
    const double REST = .4;         // seconds nothing may change before they're made again
    static BirdCrowds edited;
    static double before , lookedAt = -9 , lookAgain , nudge;
    PaintedBirds painted;
    double quiet;
    bool   failed;

    [InitializeOnLoadMethod]
    static void WhileYouEdit()
    {
        EditorApplication.update += Tick;
        Camera.onPreCull += Look;
        TerrainCallbacks.heightmapChanged += ( t , where , now ) => { if ( edited != null && edited.madeFor == t ) { edited.land = null; edited.quiet = EditorApplication.timeSinceStartup + REST; } };
        EditorApplication.playModeStateChanged += s => { if ( s == PlayModeStateChange.ExitingEditMode ) PutAway(); };
        EditorSceneManager.sceneClosing += ( scene , gone ) => PutAway();
        AssemblyReloadEvents.beforeAssemblyReload += PutAway;
    }

    static bool Off => !CrystalBirdGarden.FlyWhileYouEdit || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer || PrefabStageUtility.GetCurrentPrefabStage() != null;

    static void PutAway()
    {
        if ( edited == null ) return;
        edited.drawer?.Destroy(); edited.drawer = null;
        DestroyImmediate( edited.gameObject );
        edited = null;
    }

    static void Tick()
    {
        double now = EditorApplication.timeSinceStartup , dt = now - before; if ( dt < .016 ) return;
        before = now;
        if ( Off || !UnityEditorInternal.InternalEditorUtility.isApplicationActive ) return;
        if ( now > lookAgain ) { lookAgain = now + 2; WhoIsHere(); }
        if ( edited == null || edited.painted == null ) return;
        // no Scene view in sight: nobody moves
        if ( now - lookedAt > .5 ) { if ( now > nudge ) { nudge = now + .5; SceneView.RepaintAll(); } return; }
        try { edited.Edited( now , (float)Math.Min( dt , .1 ) ); }
        catch ( Exception e ) { edited.Fail( e ); }
        if ( edited.flocks.Count > 0 || !edited.failed && edited.Stale() ) SceneView.RepaintAll();
    }

    static void WhoIsHere()
    {
        PaintedBirds p = null;
        foreach ( PaintedBirds q in FindObjectsOfType<PaintedBirds>() ) if ( q.isActiveAndEnabled && q.birds.Count > 0 && q.gameObject.scene.isLoaded && !EditorSceneManager.IsPreviewScene( q.gameObject.scene ) ) { p = q; break; }
        if ( p == null ) { PutAway(); return; }
        if ( edited != null && edited.painted != p ) PutAway();
        if ( edited == null ) {
            edited = new GameObject( "Bird crowds ( while you edit )" ) { hideFlags = HideFlags.HideAndDontSave }.AddComponent<BirdCrowds>();
            edited.painted = p;
        }
        edited.scape = FindObjectOfType<Birdscape>();
        p.Where( out edited.ground , out _ );
    }

    void Fail( Exception e )
    {
        failed = true; flocks.Clear(); paintVersion = painted.version;
        Debug.LogException( e , painted );
        Debug.LogWarning( "[Birds] the painted ones stopped flying while you edit. Change something on this object to start them again." , painted );
    }

    bool Stale()
    {
        if ( land == null || ground != madeFor || painted.version != paintVersion ) return true;
        foreach ( PaintedBirds.Row r in painted.birds ) if ( Allowed( painted , r ) != here.Contains( r ) ) return true;
        return false;
    }

    void Edited( double now , float dt )
    {
        if ( ground == null || failed && painted.version == paintVersion ) return;
        if ( Stale() ) {
            // not while you're still dragging
            if ( quiet == 0 || painted.version != paintVersion ) { paintVersion = painted.version; quiet = now + REST; here.Clear(); failed = false; if ( flocks.Count == 0 ) quiet = now; }
            if ( now < quiet ) return;
            quiet = 0;
            AllOf( Make( true , painted ) );
        }
        tick++;
        foreach ( CrowdFlock f in flocks ) { f.clock += dt; f.Roughly(); }
    }

    static void AllOf( IEnumerator e ) { while ( e.MoveNext() ) if ( e.Current is IEnumerator more ) AllOf( more ); }

    static void Look( Camera cam )
    {
        if ( edited == null || cam.cameraType != CameraType.SceneView && cam.cameraType != CameraType.Game || Off ) return;
        if ( cam.cameraType == CameraType.SceneView ) lookedAt = EditorApplication.timeSinceStartup;
        if ( edited.painted == null || edited.failed || edited.land == null || edited.drawer == null || !edited.drawer.Works ) return;
        RenderTexture on = RenderTexture.active;
        try { edited.Shows( cam ); }
        catch ( Exception e ) { edited.Fail( e ); }
        finally { RenderTexture.active = on; }
    }

    void Shows( Camera cam )
    {
        int  left = painted.mostDrawn;
        bool gems = Crystal( painted );
        drawer.only = cam;
        drawer.Begin( cam );
        foreach ( CrowdFlock f in flocks ) {
            BirdSpeciesSO body = Body( f );
            if ( body == null || left <= 0 ) continue;
            if ( BirdManager.Filtering && !BirdManager.Shows( KindOf( f ) , null ) ) continue;
            if ( ( f.middle - cam.transform.position ).magnitude - f.radius > painted.farthest || !drawer.Sees( f.middle , f.radius ) ) continue;
            if ( f.worked != tick ) { f.Work( land , roof ); f.worked = tick; }
            int had = drawer.Drawn;
            drawer.Far( body , gems ? CrystalBirdsInstead.For( Bird( f ) ) : null , f , left );
            left -= drawer.Drawn - had;
        }
        drawer.End();
    }
}
}
#endif
