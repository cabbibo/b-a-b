using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using Crest;
using UnityEngine.Playables;


namespace WrenUtils
{
    public class Scene : MonoBehaviour
    {
        public UnityEvent OnLoadEvent;

        public new string        name;
        public PhysicsParams physicsParams;

        public Portal[] portals;

        public Transform baseStartPosition;

        public bool isDemo;
        public bool startInFlight;

        public ScenePostSettings postSettings;
        public PlayableDirector  playableDirector;
        public ActivityManager   activityManager;


        public void SceneLoaded( int newScene , bool loadedFromPortal )
        {

//            print( "======= SCENE LOADED =======" );

            // Set WrenState
            God.wren.state.inInterface = false;
            God.wren.airInterface.Toggle( false );
            God.wren.fullInterface.Toggle( false );
            God.interfaceTutorial.SetOff();
            God.cameraManager.lerpManager.enabled = true;
            God.cameraManager.SetBaseState();

            God.playableDirector = playableDirector;


            if ( newScene == 0 ) {
                God.wren.inEther = true;
                Camera.main.GetComponent<UnderwaterRenderer>().enabled = false;
            } else {
                God.wren.inEther = false;
                Camera.main.GetComponent<UnderwaterRenderer>().enabled = true;
            }


            // Sets up our demo info
            for ( int i = 0; i < portals.Length; i++ ) {
                portals[i].demo = isDemo;
            }


            var startPos = baseStartPosition.position;

            if ( God.wren != null ) {

                God.wren.parameters.LoadPhysics( physicsParams );

                SetWrenStartPosition( loadedFromPortal );

                if ( startInFlight ) {
                    God.wren.state.TakeOff();
                }

            }


            // the State Presets window's toggles : this scene's saved things finished / cleared ( once )
            GameStatePreset.ConsumeSceneStateOverride( this , newScene );

            postSettings.Set();
            activityManager.Initialize();


            OnLoadEvent.Invoke();


        }


        public void SetWrenStartPosition( bool loadedFromPortal )
        {
//            print( "======= SETTING POSITION  =======" );

            var startPos = new Vector3( 1000 , 0 , 0 );


            // If we dont load from the portal, we grab the last saved position!
            // Otherwise we use the portal!
            if ( loadedFromPortal == false ) {
//                print( "======= NOT LOADED FROM PORTAL =======" );
                //                print("loaded from portal false");
                // loading from last position
                startPos = God.state.lastPosition;

                // A just-applied GameStatePreset can ask for a specific spawn (once)
                if ( GameStatePreset.TryConsumeSpawnOverride( this , out var presetPos ) ) {
                    startPos = presetPos;
                    God.state.SetLastPosition( presetPos );
                }

#if UNITY_EDITOR
                // FullState toggle: drop in wherever the Scene view camera is looking from
                if ( God.state.spawnAtSceneCamera ) {
                    var sceneView = UnityEditor.SceneView.lastActiveSceneView;

                    if ( sceneView != null && sceneView.camera != null ) {
                        startPos = sceneView.camera.transform.position;
                        God.state.SetLastPosition( startPos );
                    } else {
                        Debug.LogWarning( "Spawn At Scene Camera is on but there's no Scene view open" );
                    }
                }

                // Toolbar start dropdown (next to the play button)
                EditorStart.Apply( this , ref startPos );
#endif
            } else {
                if ( God.state.currentQuestID >= 0 ) {

                    //                  print( "======= HAVE A QUEST ID  =======" );
//                    print( "qid " + God.state.currentQuestID );

                    if ( God.state.currentQuestID >= portals.Length ) {
                        print( "TOO HIGH" );
                        startPos = baseStartPosition.position;
                        God.state.SetCurrentBiome( -1 );
                    } else {

//                        print( "LOADING FROM PORTAL" );
                        God.state.SetLastPosition( portals[God.state.currentQuestID].startPoint.position );
                        // return / spawn at gate that is our current biome!
                        // when bird dies, we respawn at our first starting position
                        startPos = portals[God.state.currentQuestID].startPoint.position;

                    }

                } else {

                    print( "======= NEGATIVE QUEST ID =======" );
                    startPos = God.state.lastPosition;

                }

            }

            // print(startPos);

            God.wren.SetFullPosition( startPos );


        }
    }
}