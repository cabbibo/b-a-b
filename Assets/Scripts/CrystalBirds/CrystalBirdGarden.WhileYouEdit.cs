#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using LivingBirds;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CrystalBirds
{
// The birds while you edit: they fly in the Scene view without playing. Nothing of it is saved in the scene.
// Move a cage , a flock or a tree , or shape the land , and they settle again as soon as you let go. They stand still while Unity isn't the window you are in.
//
// Nobody is there for them to mind , so what they do about you ( leave , lead you home , get caught ) only happens in the game. So does its rain and its night.
//
// Off and on: Bird Island > Birds > Crystal birds fly while you edit
public partial class CrystalBirdGarden
{
    const string KEY = "CrystalBirds.FlyWhileYouEdit"; const double REST = .4;      // seconds nothing may change before they settle
    static readonly List<CrystalBirdGarden> edited = new List<CrystalBirdGarden>();
    internal static readonly List<CrystalSky> skies = new List<CrystalSky>();      // the ones that only have the sky
    static bool   on;
    static double before , lookedAt = -9 , lookAgain , nudge;
    int moved , heard; double quiet; bool failed;

    public static bool FlyWhileYouEdit
    {
        get { return on; }
        set { if ( on == value ) return; on = value; EditorPrefs.SetBool( KEY , on ); SceneView.RepaintAll(); }
    }

    [InitializeOnLoadMethod]
    static void WhileYouEdit()
    {
        on = EditorPrefs.GetBool( KEY , true );
        EditorApplication.update += Tick;
        Camera.onPreCull += Look;
        TerrainCallbacks.heightmapChanged += ( t , where , now ) => { if ( !Application.isPlaying ) foreach ( CrystalBirdGarden g in edited ) if ( g.landOn == t ) g.settled = -1; };
        // the ones that were only made to look at don't go along into the game , or into another scene
        EditorApplication.playModeStateChanged += s => { 
            if ( s == PlayModeStateChange.ExitingEditMode ) Forget( g => true );
            // the scene isn't loaded again for either of these , so nobody may have told them
            if ( s == PlayModeStateChange.EnteredPlayMode ) foreach ( CrystalBirdPlace p in new List<CrystalBirdPlace>( CrystalBirdPlace.All ) ) if ( p != null ) p.Begin();
            if ( s == PlayModeStateChange.EnteredEditMode ) foreach ( CrystalBirdGarden g in FindObjectsOfType<CrystalBirdGarden>() ) if ( g.live || !edited.Contains( g ) ) g.Begin();
        };
        EditorSceneManager.sceneClosing += ( scene , gone ) => Forget( g => g.gameObject.scene == scene );
    }

    bool MadeToLookAt { get { return ( gameObject.hideFlags & HideFlags.DontSaveInEditor ) != 0; } }
    static void Forget( Predicate<CrystalBirdGarden> which )
    {
        foreach ( CrystalBirdGarden g in edited.ToArray() ) if ( g != null && g.MadeToLookAt && which( g ) ) DestroyImmediate( g.gameObject );
    }

    static bool Off { get { return !on || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer || PrefabStageUtility.GetCurrentPrefabStage() != null; } }

    static void Tick()
    {
        double now = EditorApplication.timeSinceStartup , dt = now - before; if ( dt < .016 ) return;
        before = now;
        if ( Off || !UnityEditorInternal.InternalEditorUtility.isApplicationActive ) return;
        if ( now > lookAgain ) { lookAgain = now + 2; WhoIsHere(); }
        if ( edited.Count == 0 && skies.Count == 0 ) return;
        // no Scene view in sight: nobody moves. Ask now and then whether there is one again
        if ( now - lookedAt > .5 ) { if ( now > nudge ) { nudge = now + .5; SceneView.RepaintAll(); } return; }
        SceneView v = SceneView.lastActiveSceneView; if ( v == null || v.camera == null ) return;
        bool any = false;
        foreach ( CrystalBirdGarden g in edited.ToArray() ) if ( g != null ) { g.Edited( now , (float)Math.Min( dt , .1 ) , v.camera ); any |= g.homes.Count > 0 || g.stale; }
        for ( int i = skies.Count - 1; i >= 0; i-- ) if ( skies[i] != null && Real( skies[i] ) ) {
            try { any |= skies[i].Passes( (float)Math.Min( dt , .1 ) , v.camera ); }
            catch ( Exception e ) { Debug.LogException( e , skies[i] ); Debug.LogWarning( "[Crystal birds] these stopped flying while you edit. Switch the object off and on to start them again." , skies[i] ); skies.RemoveAt( i ); }
        }
        if ( any ) SceneView.RepaintAll();
    }

    // a scene with flocks in it , or painted ones , and nobody who looks after them: the game makes somebody when it starts , so do the same here
    static void WhoIsHere()
    {
        Forget( g => !Needed( g ) );
        foreach ( CrystalBirdPlace p in new List<CrystalBirdPlace>( CrystalBirdPlace.All ) ) if ( p != null && p.kind != null && Real( p ) && In( p ) == null ) For( p , null );
        foreach ( PaintedBirds p in FindObjectsOfType<PaintedBirds>() ) {
            if ( p.crystals.Count == 0 || !Real( p ) ) continue;
            CrystalBirdGarden g = In( p ); Terrain t;
            if ( g == null ) { if ( p.Where( out t , out _ ) ) For( p , t ); }
            else if ( g.painted == null && !g.stale ) g.settled = -1;
        }
    }
    static bool Real( Component c ) { return c.gameObject.scene.isLoaded && !EditorSceneManager.IsPreviewScene( c.gameObject.scene ); }
    static CrystalBirdGarden In( Component c ) { return edited.Find( g => g != null && g.gameObject.scene == c.gameObject.scene ); }
    static bool Needed( CrystalBirdGarden g )
    {
        if ( edited.Exists( o => o != null && o != g && !o.MadeToLookAt && o.gameObject.scene == g.gameObject.scene ) ) return false;         // you put one there yourself
        foreach ( CrystalBirdPlace p in CrystalBirdPlace.All ) if ( p != null && p.gameObject.scene == g.gameObject.scene ) return true;
        foreach ( PaintedBirds p in FindObjectsOfType<PaintedBirds>() ) if ( p.crystals.Count > 0 && p.gameObject.scene == g.gameObject.scene ) return true;
        return false;
    }

    // where everything stands that they live by
    int Stands()
    {
        unchecked {
            int h = transform.position.GetHashCode();
            foreach ( CrystalBirdPlace p in CrystalBirdPlace.All ) if ( p != null && p.gameObject.scene == gameObject.scene ) { h = h * 31 + p.transform.position.GetHashCode(); if ( p.box != null ) h = h * 31 + p.box.localToWorldMatrix.GetHashCode(); }
            foreach ( CrystalBirdTree t in CrystalBirdTree.All ) if ( t != null && t.gameObject.scene == gameObject.scene ) h = h * 31 + t.transform.localToWorldMatrix.GetHashCode();
            return h;
        }
    }

    void Edited( double now , float dt , Camera cam )
    {
        if ( !Real( this ) ) return;
        int at = Stands(); if ( at != moved ) { moved = at; settled = -1; }
        if ( stale ) {
            // not while you are still dragging: they wait until it has been quiet for a moment
            if ( heard != changes || settled != -2 ) { heard = changes; settled = -2; quiet = now + REST; failed = false; }
            if ( now < quiet ) return;
        }
        if ( failed ) return;
        passed = dt; clock += dt;
        try { Lives( cam ); }
        catch ( Exception e ) { failed = true; settled = changes; homes.Clear(); Debug.LogException( e , this ); Debug.LogWarning( "[Crystal birds] they stopped flying while you edit. \"Settle again\" on this object starts them again." , this ); }
    }

    static void Look( Camera cam )
    {
        if ( edited.Count == 0 && skies.Count == 0 || cam.cameraType != CameraType.SceneView && cam.cameraType != CameraType.Game || Off ) return;
        if ( cam.cameraType == CameraType.SceneView ) lookedAt = EditorApplication.timeSinceStartup;
        foreach ( CrystalBirdGarden g in edited ) if ( g != null && g.homes.Count > 0 ) { g.Shows( cam , cam ); g.passed = 0f; }        // two cameras: what falls doesn't fall twice as fast
        foreach ( CrystalSky s in skies ) if ( s != null && Real( s ) ) s.Shows( cam , cam , 0f );
    }
}
}
#endif
