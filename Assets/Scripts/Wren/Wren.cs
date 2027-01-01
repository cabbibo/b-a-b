using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using UnityEngine;
using TMPro;
using Normal.Realtime;
using UnityEngine.UI;
using WrenUtils;

//using System.Numerics;

public class Wren : MonoBehaviour
{
    /*

        References

    */

    public bool inEther;

    public TextMesh       title;
    public FullBird       bird;
    public WrenInput      input;
    public WrenPhysics    physics;
    public WrenCameraWork cameraWork;

    public WrenSynths   sounds;
    public WrenCarrying carrying;

    public WrenCompass compass;


    public WrenParams parameters;

    public WrenState state;
    public WrenStats stats;

    //public WrenCanDo canDo;

    public WrenMaker maker;

    public WrenReverser revereser;


    public WrenBeacon beacon;
    public WrenColors colors;

    public WrenWaterController waterController;


    [Header( "input activities" )]
    public WrenInterfaceUtils interfaceUtils;

    public WrenDisintegrationManager disintegration;
    public WrenMagnetize             magnetize;

    // targeting , wake , flip , slow time ( WrenCanDo > Experimental ). Not every bird prefab has it
    [System.NonSerialized] public WrenExperiments experiments;

    // how fast it's really flying ( slow time only slows the rigidbody )
    public Vector3 FlightVelocity => experiments != null && experiments.slowTime != null && experiments.slowTime.Slowed
        ? experiments.slowTime.RealVelocity
        : physics.rb.velocity;


    public Caller     caller;
    public Reseter    reseter;
    public Collection collection;


    // TODO remove?
    public FullInterface fullInterface;
    public AirInterface  airInterface;


    public Transform startingPosition;

    public WrenDeathAnimation deathAnimation;

    public float _ScaleMultiplier = 1;

    public GameObject soul;

    public RealtimeTransform rt_Tranform;

    public bool canMove;

    // menu up : body parked in place ( canMove alone leaves the rigidbody drifting )
    [System.NonSerialized] public bool frozenForMenu;
    bool wasKinematicBeforeMenu;

    public void FreezeForMenu( bool on )
    {
        if ( on == frozenForMenu || physics == null || physics.rb == null ) {
            return;
        }

        frozenForMenu = on;

        if ( on ) {
            wasKinematicBeforeMenu = physics.rb.isKinematic;
            physics.rb.velocity = Vector3.zero;
            physics.rb.isKinematic = true;
        } else {
            physics.rb.isKinematic = wasKinematicBeforeMenu;
        }
    }

    // take offs the PLAYER pressed for (not cutscenes / portals / scripts calling state.TakeOff)
    [System.NonSerialized] public int playerTakeOffCount;

    // same, per ability : how many times the PLAYER used each one (tutorials count these)
    [System.NonSerialized] public int[] playerAbilityUses = new int[System.Enum.GetValues( typeof( WrenCanDo.Ability ) ).Length];

    public int UsesOf( WrenCanDo.Ability a ) => playerAbilityUses[(int)a];

    // ( targeting counts its own , each time you lock on )
    public void Used( WrenCanDo.Ability a ) => playerAbilityUses[(int)a]++;

    public WrenGrowthManager growth;

    public WrenShardManager shards;

    public bool autoTakeOff;

    public bool doInterface;


    public Vector3 lerpedForward;
    public Vector3 lerpedVelocity;


    private void OnEnable()
    {

        canMove = false;
        inEther = true;

        experiments = GetComponent<WrenExperiments>();

        // Makes our beacon ( aka nest ) link to us
        if ( beacon ) {
            beacon.Create();
        }

        parameters.Reset();

        FindInfo();


        startingPosition = GameObject.Find( "StartPosition" ).transform;

        maker.wrens.Add( this );

        if ( collection ) {
            collection.CreateHolders();
        }


    }


    public void LocalEnable()
    {


        state.CheckForOriginals();
        state.SetInRace( -1 );
        rt_Tranform.RequestOwnership();

        //  FullReset();


    }

    private void OnDisable()
    {
        maker.wrens.Remove( this );

        if ( beacon ) {
            beacon.Demolish();
        }
    }

    public void PhaseShift( Vector3 p )
    {

//        print("PHASE SHIFT CALLED");

        // teleport bird
        // teleport camera
        //gpu bird teleport

        cameraWork.Offset( p - transform.position );
        bird.PhaseShift( p - transform.position );
        if ( shards != null && shards.shardTrail != null ) shards.shardTrail.PhaseShift( p - transform.position ); // ( the trail too )

        physics.TransportToPosition( p , physics.rb.velocity );

        God.cameraManager.PhaseShift();


    }


    public void PhaseShift( Transform t )
    {


        // cameraWork.Offset(t.position - transform.position);

        cameraWork.Offset( transform , t );
        bird.PhaseShift( t.position - transform.position );
        if ( shards != null && shards.shardTrail != null ) shards.shardTrail.PhaseShift( t.position - transform.position ); // ( the trail too )


        physics.TransportToTransform( t , physics.rb.velocity );
        // physics.TransportToPosition(t.position, physics.rb.velocity);

        // cameraWork.SetDirection(t);
        // bird.SetDirection(t);

        God.cameraManager.PhaseShift();

    }

    public void FullReset()
    {

        //        print("FULL RESET CALLED");
        //        print(startingPosition.position);

        physics.Reset();

        var fPos = startingPosition.position + Vector3.up * physics.groundUpVal;
        Crash( fPos );
        state.LookAt( fPos + startingPosition.forward );

        //        print(fPos);
        bird.ResetAtLocation( fPos ); //Values();

        //print(startingPosition.position);
        cameraWork.Reset();

    }


    public void Crash( Vector3 p )
    {

        //        print("CRASH CALLED");

        var fPos = GroundIntersection( p ) + Vector3.up * physics.groundUpVal;
        //        print(fPos);

        physics.TransportToPosition( fPos , Vector3.zero );
        state.HitGround();

        if ( autoTakeOff ) {
            state.TakeOff();
        }
    }


    public Vector3 GroundIntersection( Vector3 p )
    {

        RaycastHit hit;

        var newPos = p;

        // Ignore ourselves for collision hit
        int layerMask = 1 << 10;
        layerMask = ~layerMask;

        if ( Physics.Raycast( p + Vector3.up * 3 , -Vector3.up , out hit , 100000 , layerMask ) ) {
            newPos = hit.point;
        } else {
            if ( Physics.Raycast( p - Vector3.up * 3 , Vector3.up , out hit , 100000 , layerMask ) ) {
                newPos = hit.point;
            } else {
                newPos = p - Vector3.up * physics.groundUpVal;
            }
        }


        if ( God.oceanInfo.hasOcean ) {


            if ( God.oceanInfo.groundPosition.y > newPos.y ) {


                newPos = God.oceanInfo.groundPosition;
            }

        }

        return newPos;

    }


    public Vector3 GroundNormal( Vector3 p )
    {

        RaycastHit hit;

        var newPos = p;

        // Ignore ourselves for collision hit
        int layerMask = 1 << 10;
        layerMask = ~layerMask;

        if ( Physics.Raycast( p + Vector3.up * 3 , -Vector3.up , out hit , 100000 , layerMask ) ) {
            newPos = hit.normal;
        } else {
            if ( Physics.Raycast( p - Vector3.up * 3 , Vector3.up , out hit , 100000 , layerMask ) ) {
                newPos = hit.normal;
            } else {
                newPos = Vector3.up; //p - Vector3.up * physics.groundUpVal;
            }
        }


        return newPos;

    }


    public float lastFlapTime;

    private static readonly PerfSampler s_perfUpdate = Perf.Sampler( "Wren.Update" , "Wren" );
    private void Update()
    {
        using var _perf = s_perfUpdate.Auto();

        if ( state.isLocal ) {


            input.SetInput();

            if ( experiments != null ) {
                experiments.ReadButtons( canMove && !frozenForMenu && state.inInterface == false && !( doInterface && !inEther ) &&
                                         !God.instance.inCutScene );
            }

            // state.inInterface = God.menu.menuOn;

            // ALWAYS PING
            if ( input.o_triangle < .5 && input.triangle > .5 && God.wrenCanDo.ping ) {

                DoPing();
                Used( WrenCanDo.Ability.Ping );

            }

            // ALWAYS DISINTEGRATE
            if ( input.o_square < .5 && input.square > .5 && God.wrenCanDo.disintegrate ) {
                DoDisintegrate();
                Used( WrenCanDo.Ability.Disintegrate );
            }

            if ( input.left1 > .1f || input.right1 > .1f ) {
                carrying.CheckPickup( this );
            }


            if ( doInterface ) {

                if ( input.o_square < .5 && input.square > .5 ) {
                    caller.Call();
                }


                // Reset Position ( dont need any more because of rewind )
                /*  if (input.o_square < .5 && input.square > .5 && state.canTakeOff)
                  {
                      reseter.Reset();
                  }*/


                // Only drop items in air ( is that correct? )
                if ( input.o_triangle < .5 && input.triangle > .5 && state.canTakeOff ) {
                    if ( compass != null ) {
                        compass.Toggle();
                    }
                }

                if ( canMove ) {

                    if ( input.left1 > .1f && !physics.onGround ) {
                        // God.audio.FadeLoop(God.sounds.dropParticlesLoop , 1 , .01f);
                        bird.leftWingTrailFromFeathers_gpu.emitting = 1;
                    } else {
                        // God.audio.FadeLoop(God.sounds.dropParticlesLoop , 0, .01f);
                        bird.leftWingTrailFromFeathers_gpu.emitting = 0;
                    }


                    if ( input.right1 > .1f && !physics.onGround ) {
                        //God.audio.FadeLoop(God.sounds.dropParticlesLoop , 1 , .01f);
                        bird.rightWingTrailFromFeathers_gpu.emitting = 1;
                    } else {
                        //God.audio.FadeLoop(God.sounds.dropParticlesLoop , 0, .01f);
                        bird.rightWingTrailFromFeathers_gpu.emitting = 0;
                    }

                }


            }

            if ( canMove ) {


                // Only drop items in air ( is that correct? )
                /*   if (input.o_ex < .5 && input.ex > .5 && physics.onGround == false)
                   {
                       carrying.DropFirstCarriedItem();
                   }
                 */

                if ( input.left1 < .5 && input.o_left1 > .5 && state.inInterface == false ) {
                    carrying.DropLeftFootItems();
                }

                if ( input.right1 < .5 && input.o_right1 > .5 && state.inInterface == false ) {
                    carrying.DropRightFootItems();
                }


                if ( input.o_ex < .5 && input.ex > .5 && physics.onGround == false && God.wrenCanDo.hover && !InSlide ) {
                    DoHover();
                    Used( WrenCanDo.Ability.Hover );
                }


                if ( input.o_ex < .5 && input.ex > .5 && physics.onGround == true && state.inInterface == false &&
                     state.canTakeOff && God.wrenCanDo.takeOff ) {

                    God.audio.Play( God.sounds.takeoffClip );
                    state.TakeOff();
                    playerTakeOffCount++;
                    Used( WrenCanDo.Ability.TakeOff );

                }


                if ( input.o_circle < .5 && input.circle > .5 && physics.onGround == false &&
                     state.inInterface == false && shards.numShards > 0 && God.wrenCanDo.boost ) {
                    DoBoost();
                    Used( WrenCanDo.Ability.Boost );

                }

                // D-Right belongs to the CaptureRig (stills) while it is listening
                if ( DPad( WrenExperiments.Button.DRight , input.o_dRight < .5 && input.dRight > .5 ) && state.inInterface == false &&
                     God.wrenCanDo.magnetize && !CaptureRig.ClaimsDRight ) {
                    DoMagnetize();
                    Used( WrenCanDo.Ability.Magnetize );
                }


                // The rest of the D-pad : Place Beacon, Rewind ( and the old Call , see WrenCanDo >
                // Experimental ). D-Up is targeting's , WrenExperiments reads it. Not while the map
                // interface is up, it has its own D-pad uses
                bool dPadFree = state.inInterface == false && !( doInterface && !inEther );

                if ( dPadFree && DPad( WrenExperiments.Button.DUp , input.o_dUp < .5 && input.dUp > .5 ) && God.wrenCanDo.oldCall && !CaptureRig.ClaimsDUp ) {
                    caller.Call();
                }

                // drops the beacon (nest) right where the bird is
                if ( dPadFree && DPad( WrenExperiments.Button.DDown , input.o_dDown < .5 && input.dDown > .5 ) && God.wrenCanDo.placeBeacon ) {
                    beacon.PlaceBeacon( transform.position );
                    Used( WrenCanDo.Ability.PlaceBeacon );
                }

                // each tap jumps further back along the path you flew
                if ( dPadFree && DPad( WrenExperiments.Button.DLeft , input.o_dLeft < .5 && input.dLeft > .5 ) && God.wrenCanDo.rewind ) {
                    if ( experiments != null ) experiments.StopMoving();
                    revereser.Rewind();
                    Used( WrenCanDo.Ability.Rewind );
                }


                /*
                            if (input.o_dLeft < .5 && input.dLeft > .5 && state.inInterface == false && God.wrenCanDo.rewind)
                            {
                                // revereser.MoveToNext();
                            }
                            else
                            {

                                revereser.MoveToPrevious();
                            }
                            */


                // ONLY do interface stuff when we aren't 
                // in the ether!

                if ( !inEther && doInterface ) {


                    if ( input.o_circle < .5 && input.circle > .5 ) {
                        state.inInterface = !state.inInterface;
                        ToggleInterface( state.inInterface );
                    }


                    if ( input.dLeft > .5f && input.o_dLeft <= .5f ) {

                        var ray = new Ray();
                        ray.origin = Camera.main.transform.position;
                        ray.direction = Camera.main.transform.forward;
                        RaycastHit hit;

                        if ( Physics.Raycast( ray , out hit , 10000 ) ) {
                            beacon.PlaceBeacon( hit.point );
                        }

                    }

                    // D-Up belongs to the CaptureRig while the Capture window is open
                    if ( input.o_dUp < .5 && input.dUp > .5 && !CaptureRig.ClaimsDUp ) {

                        if ( state.beaconOn == true ) {


                            Crash( startingPosition.position );
                            ToggleInterface( false );
                            state.HitGround();
                            state.LookAt( transform.position + beacon.transform.forward );
                            physics.Reset();
                            bird.ResetAtLocation( beacon.nest.transform.position );

                            cameraWork.Reset();

                            //   God.AbortCurrentRace();

                            //   // If we are in a race, end it!
                            //   if( God.wren.state.inRace != -1 ){
                            //       God.races[God.wren.state.inRace].AbortRace();
                            //   }

                            //   God.localWrenState.inRace

                            //if( state.SetInRace )

                        }

                    }


                }

            }

            // it stays where you put it , until you're somewhere else ( that spot is nowhere on another island )
            if ( beacon && state.beaconOn && beacon.placedIn != God.state.currentSceneID ) {
                state.SetBeaconOn( false );
            }


            Shader.SetGlobalVector( "_WrenPos" , transform.position );
            Shader.SetGlobalVector( "_WrenForward" , transform.forward );
            Shader.SetGlobalVector( "_WrenUp" , transform.up );
            Shader.SetGlobalVector( "_WrenHeadForward" , cameraWork.wrenHead.forward );
            Shader.SetGlobalVector( "_WrenLerpedForward" , lerpedForward );

            Shader.SetGlobalVector( "_WrenVel" , physics.vel );
            Shader.SetGlobalVector( "_WrenLerpedVel" , lerpedVelocity );

            carrying.UpdateCarriedItems();
            sounds.UpdateSound();

        } else {

            input.GetInput();


            if ( input.left1 > .1f ) {
                bird.leftWingTrailFromFeathers_gpu.emitting = 1;
            } else {
                bird.leftWingTrailFromFeathers_gpu.emitting = 0;
            }


            if ( input.right1 > .1f ) {
                bird.rightWingTrailFromFeathers_gpu.emitting = 1;
            } else {
                bird.rightWingTrailFromFeathers_gpu.emitting = 0;
            }


        }

    }

    private static readonly PerfSampler s_perfLateUpdate = Perf.Sampler( "Wren.LateUpdate" , "Wren" );
    private void LateUpdate()
    {
        using var _perf = s_perfLateUpdate.Auto();
        if ( state.isLocal ) {

            bird.UpdateBody();
            cameraWork.CameraWork();
        }
    }

    private static readonly PerfSampler s_perfFixedUpdate = Perf.Sampler( "Wren.FixedUpdate" , "Wren" );
    private void FixedUpdate()
    {
        using var _perf = s_perfFixedUpdate.Auto();

        if ( state.isLocal && canMove ) {
            if ( experiments == null ) {
                physics.UpdatePhysics();
            } else {
                if ( experiments.BeforePhysics() ) {
                    physics.UpdatePhysics();
                }

                experiments.AfterPhysics();
            }
        }

        if ( !inEther ) {
            growth.updateGrowth();
        }


        lerpedForward = Vector3.Lerp( lerpedForward , transform.forward , .1f ).normalized;
        lerpedVelocity = Vector3.Lerp( lerpedVelocity , physics.vel , .1f );

    }


    public virtual void LocalReset()
    {


        print( "LOCAL RESET CALLED" );
        bird.ResetFeatherValues();
        physics.LocalReset();
        cameraWork.Reset();

    }

    public virtual void ResetToOtherPlayer( GameObject other )
    {
        bird.ResetFeatherValues();
        physics.ResetToOther( other );

    }


    public void ToggleInterface( bool onOff )
    {
        //  interface.gameObject.SetActive(onOff);

        //bird.Explode();
        //bird.HitGround();

        //physics.rb.isKinematic = onOff;

        state.inInterface = onOff; //true;

        if ( physics.onGround ) {
            if ( fullInterface ) {

                fullInterface.Toggle( onOff );
            }
        } else {
            if ( airInterface ) {
                airInterface.Toggle( onOff );
            }
            //compass.gameObject.SetActive(onOff);//.Toggle( onOff);
        }

    }


    public void FindInfo()
    {

        var terrain = GameObject.Find( "Terrain" );

        if ( terrain ) {
            physics.terrain = terrain.GetComponent<Terrain>();
            physics.terrainCollider = terrain.GetComponent<Collider>();
        }

        input.controller = GameObject.Find( "Rewired Input Manager" ).GetComponent<ControllerTest>();
        maker = GameObject.FindGameObjectWithTag( "Realtime" )?.GetComponent<WrenMaker>();
        fullInterface =
            God.groundInterface; //GameObject.FindGameObjectWithTag("Interface").GetComponent<FullInterface>();
        airInterface = God.airInterface; //GameObject.FindGameObjectWithTag("Interface").GetComponent<FullInterface>();

        God.groundInterface.wren = this;
        God.airInterface.wren = this;


    }


    public void SetLocal( bool connected )
    {

        state.isLocal = true;

        // the physics goes 50 times a second and the screen more , so draw our bird between two steps , not jumping from one to the
        // next. Goes together with the camera being in LateUpdate ( OverallCameraManager ) and the trail doing the same ( ShardTrail )
        var body = physics.rb != null ? physics.rb : GetComponent<Rigidbody>();
        if ( body != null ) {
            body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        if ( connected ) {
            input.leftStickNetworkData.GetComponent<RealtimeTransform>().RequestOwnership();
            input.rightStickNetworkData.GetComponent<RealtimeTransform>().RequestOwnership();
            input.leftExtraNetworkData.GetComponent<RealtimeTransform>().RequestOwnership();
            input.rightExtraNetworkData.GetComponent<RealtimeTransform>().RequestOwnership();
            input.finalExtraNetworkData.GetComponent<RealtimeTransform>().RequestOwnership();
        }

    }


    public float grazeAngleMax;
    public float grazeForceMax;
    public float autoTakeoffVelocityReducer;


    public void CheckPickUp( GameObject g )
    {
        if ( !state.onGround ) {

            if ( input.left1 > input.right1 ) {
                carrying.PickUpItem( g , 0 );
            } else if ( input.right1 > input.left1 ) {
                carrying.PickUpItem( g , 1 );
            }

            if ( input.left1 > .4f && input.right1 > .4f ) {

                // check which its closer to!
                float leftDist = Vector3.Distance( g.transform.position , bird.leftFoot.position );
                float rightDist = Vector3.Distance( g.transform.position , bird.rightFoot.position );

                if ( leftDist < rightDist ) {
                    carrying.PickUpItem( g , 0 );
                } else {
                    carrying.PickUpItem( g , 1 );
                }
            }

        }
    }

    private void OnCollisionEnter( Collision c )
    {
        if ( state.isLocal ) {

            if ( c.collider.tag == "Food" ) {
                // CheckPickUp( c.collider.gameObject );
            } else if ( c.collider.tag == "Ball" ) {
                //CheckPickUp( c.collider.gameObject );
            } else if ( c.collider.tag == "Fire" ) {
                //CheckPickUp( c.collider.gameObject );


            } else if ( c.collider.tag == "Resetable" ) {

            } else if ( c.collider.tag == "Prey" ) {

            } else if ( c.collider.tag == "Death" ) {
                state.OnDie();

            } else if ( c.collider.tag == "Bug" ) {

            } else {


                float dot = Vector3.Dot( c.impulse.normalized , physics.oVel.normalized );

                if ( dot < 0 ) {
                    dot = -dot;
                }

                if ( dot < grazeAngleMax && c.impulse.magnitude < grazeForceMax ) {
                    Skim( c );
                } else {
                    Crash( c );
                }

            }
        }
    }


    public void Skim( Collision c )
    {

        print( "doSkiming" );

        if ( !state.onGround ) {
            God.audio.Play( God.sounds.skimGroundClip , c.impulse.magnitude / 10f );
            God.feedbackSystems.skimParticles.transform.position = c.contacts[0].point;
            God.feedbackSystems.skimParticles.Emit( 100 );
            // Get biome ID

            print( "doskim2" );

            shards.DoSkim( c.contacts[0].point );
            physics.Skim( c );
        }

    }

    public void Crash( Collision c )
    {

//        print( "COLLISION CRASH CALLED" );

        if ( !state.onGround ) {
            //if( c.impulse.magnitude != 0 ){
            //ToggleInterface(false);
            God.audio.Play( God.sounds.hitGroundClip );
            state.HitGround( c );

            if ( state.isLocal ) {
                carrying.GroundHit( Carryable.DropSettings.FromCrash( c ) );
                TempleFlames.WrenCrashed(); // ( a flame it's carrying goes out too )
                SnowCarve.Crashed( c.contacts.Length > 0 ? c.contacts[0].point : transform.position ); // ( a crater in the snow , on the mountain )
                EtherTutorialStateManager.WrenCrashed( c ); // ( "TAKE OFF" , the first few crashes in the Ether )
            }

            if ( !inEther ) {

                growth.HurtCollision( c );
            }

            //}

            if ( autoTakeOff ) {
                //                state.

                var tmpVel = physics.rb.velocity;
                state.TransportToPosition( c.contacts[0].point + c.contacts[0].normal * 1 , c.contacts[0].normal );
                physics.rb.velocity = tmpVel * autoTakeoffVelocityReducer;
                state.TakeOff();
            }
        }
    }

    private void OnTriggerEnter( Collider c )
    {
        if ( state.isLocal ) {

            if ( c.tag == "Food" ) {

                carrying.OnEnter( c.gameObject );
                ///  CheckPickUp( c.gameObject );
            } else if ( c.tag == "Ball" ) {
                carrying.OnEnter( c.gameObject );
                //   CheckPickUp( c.gameObject );
            } else if ( c.tag == "Fire" ) {
                carrying.OnEnter( c.gameObject );
                //  CheckPickUp( c.gameObject );
            } else if ( c.tag == "Resetable" ) {

            } else if ( c.tag == "Prey" ) {

            } else if ( c.tag == "WaterDrop" ) {
                carrying.OnEnter( c.gameObject );
                // CheckPickUp( c.gameObject );
            } else if ( c.tag == "Boost" ) {
                // Booster b = c.gameObject.GetComponent<Booster>();
                // b.OnBoost(this);


            } else {

                if ( waterController ) {
                    waterController.TriggerEnter( c );
                }

            }
        }
    }


    private void OnTriggerExit( Collider c )
    {

        if ( c.tag == "Food" ) {

            carrying.OnExit( c.gameObject );
            // CheckPickUp( c.gameObject );
        } else if ( c.tag == "Ball" ) {
            carrying.OnExit( c.gameObject );
            //  CheckPickUp( c.gameObject );
        } else if ( c.tag == "Fire" ) {
            carrying.OnExit( c.gameObject );
            //CheckPickUp( c.gameObject );
        } else if ( c.tag == "Resetable" ) {

        } else if ( c.tag == "Prey" ) {

        } else if ( c.tag == "WaterDrop" ) {
            carrying.OnExit( c.gameObject );
            //   CheckPickUp( c.gameObject );
        } else if ( c.tag == "Boost" ) {
            // Booster b = c.gameObject.GetComponent<Booster>();
            // b.OnBoost(this);


        } else {

            if ( waterController ) {
                waterController.TriggerExit( c );
            }

        }


    }


    public void SetFullPosition( Vector3 position )
    {
        //print("SET FULL POSITION  CALLED");

        //        print(position);

        God.state.SetLastPosition( position );
        startingPosition.position = position;
        FullReset();

    }


    /*
     *
     *
     * DOers
     *
     *
     *
     */

    public void DoBoost()
    {
        God.audio.Play( God.sounds.boostClip );
        shards.DoBoost();
        physics.Boost();
    }


    public void DoMagnetize()
    {

        magnetize.DoMagnetize();
        // physics.Magnetize();
    }

    public void DoDisintegrate()
    {

        disintegration.Disintegrate();


    }

    public void DoPing()
    {

        if ( interfaceUtils != null ) {
            interfaceUtils.OnPing();
        }

    }

    // is this D-pad direction's ability being used ( an experiment on the same one can have it wait , or take it )
    bool DPad( WrenExperiments.Button b , bool pressed ) => experiments != null ? experiments.AbilityPressed( b , pressed ) : pressed;

    // a slide's up ( no hovering in or out of it )
    bool InSlide => God.cameraManager != null && God.cameraManager.slideManager != null && God.cameraManager.slideManager.inSlide;

    public void DoHover()
    {
        if ( InSlide ) {
            return;
        }

        if ( experiments != null ) {
            experiments.StopMoving(); // ( hover remembers your speed , give it the real one )
        }

        God.audio.Play( God.sounds.takeoffClip );
        physics.ToggleHoverState();
    }
}