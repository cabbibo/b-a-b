using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WrenUtils;

public class InterfacePointer : MonoBehaviour
{
    //public float size;

    public bool     renderQuad = false;
    public bool     renderMesh = true;
    public Material pointerMaterial;
    public Material skyColumnMaterial;

    public MaterialPropertyBlock mpb;

    public bool fullOn;
    public bool doFade;


    public float fadeOutSpeed;
    public float fadeInSpeed;

    [Header( "Debug" )]
    public List<Transform> pointerList = new();

    public List<float> pointerTypes = new();

    public List<float> fades = new();

    public List<float>   targetFades = new();
    public List<Vector4> extraData   = new();

    // EXTRADATA

    // times complete
    // fully complete
    // ???
    // only show directional pointer


    public ComputeBuffer _buffer;
    public ComputeBuffer _typeBuffer;
    public ComputeBuffer _fadeBuffer;
    public ComputeBuffer _extraDataBuffer;

    public Vector3[] pointerPositions;
    public int       oPointerCount;


    public int updateRate;
    public int updateCounter;


    private uint[] args = new uint[5] { 0 , 0 , 0 , 0 , 0 };

    private int           instanceCount = 0;
    public  Mesh          instanceMesh;
    public  Material      instanceMaterial;
    public  int           subMeshIndex        = 0;
    private int           cachedInstanceCount = -1;
    private int           cachedSubMeshIndex  = -1;
    private ComputeBuffer argsBuffer;

    /*


    TYPES
    0 = Quest
    1 = Activity
    2 = Portal
    3 = other wren
    4 = birds
    4 = mana pools
    5 = windRings
    6 = windTunnels
    7 = updrafts
    9 = tunnels
    10 = object of interest ( render-buffer override )
    11 = custom POI ( color from CustomPOI, HSV in extraData )


    */


    public void RemakeBuffer()
    {

        ReleaseBuffers();

        //      print("RemakeBuffer");
        //        print(pointerList.Count);
        if ( pointerList.Count > 0 ) {
            _buffer = new ComputeBuffer( pointerList.Count , 3 * sizeof(float) );
            _typeBuffer = new ComputeBuffer( pointerList.Count , 1 * sizeof(float) );
            _fadeBuffer = new ComputeBuffer( pointerList.Count , 1 * sizeof(float) );
            _extraDataBuffer = new ComputeBuffer( pointerList.Count , 4 * sizeof(float) );
            argsBuffer = new ComputeBuffer( 1 , args.Length * sizeof(uint) , ComputeBufferType.IndirectArguments );

            pointerPositions = new Vector3[pointerList.Count];
            UpdateBuffers();


        } else {
            ReleaseBuffers();

        }

        oPointerCount = pointerList.Count;

    }


    public void OnEnable()
    {
        updateCounter = 0;

    }


    public void OnDisable()
    {
        ReleaseBuffers();
    }

    public void ReleaseBuffers()
    {
        if ( _buffer != null ) {
            _buffer.Dispose();
        }

        if ( _typeBuffer != null ) {
            _typeBuffer.Dispose();
        }

        if ( _fadeBuffer != null ) {
            _fadeBuffer.Dispose();
        }

        if ( _extraDataBuffer != null ) {
            _extraDataBuffer.Dispose();
        }

        if ( argsBuffer != null ) {
            argsBuffer.Dispose();
        }

        pointerPositions = new Vector3[0];
        oPointerCount = 0;


    }

    private void UpdateBuffers()
    {

        instanceCount = pointerList.Count;

        // Ensure submesh index is in range
        if ( instanceMesh != null ) {
            subMeshIndex = Mathf.Clamp( subMeshIndex , 0 , instanceMesh.subMeshCount - 1 );
        }


        // Indirect args
        if ( instanceMesh != null ) {
            args[0] = (uint)instanceMesh.GetIndexCount( subMeshIndex );
            args[1] = (uint)instanceCount;
            args[2] = (uint)instanceMesh.GetIndexStart( subMeshIndex );
            args[3] = (uint)instanceMesh.GetBaseVertex( subMeshIndex );
        } else {
            args[0] = args[1] = args[2] = args[3] = 0;
        }

        argsBuffer.SetData( args );

        cachedInstanceCount = instanceCount;
        cachedSubMeshIndex = subMeshIndex;
    }


    public void LateUpdate()
    {

        updateCounter++;

        if ( updateCounter % updateRate == 0 ) {
            updateCounter = 0;
            UpdateAllPointers();
        }

        if ( pointerList.Count != oPointerCount || pointerList.Count != pointerTypes.Count ||
             pointerList.Count != fades.Count || pointerList.Count != targetFades.Count || pointerList.Count != extraData.Count ) {
            RemakeBuffer();
        }

        if ( pointerList.Count != pointerTypes.Count ) {
            ClearPointers();
            UpdateAllPointers();
            RemakeBuffer();
        }


        // bool noneOn = true;

        for ( int i = 0; i < fades.Count; i++ ) {
            if ( fades[i] > 0.01f ) {
                // noneOn = false;
            }

            fades[i] = Mathf.Lerp( fades[i] , targetFades[i] , fades[i] < targetFades[i] ? fadeInSpeed : fadeOutSpeed );
        }

        bool mustRemake = false;

        if ( pointerList.Count > 0 ) {

            /*

            Should we only update buffer when we remake it? can pointers change location?

            */

            for ( int i = 0; i < pointerList.Count; i++ ) {

                if ( pointerList[i] == null ) {
                    pointerList.RemoveAt( i );
                    pointerTypes.RemoveAt( i );
                    fades.RemoveAt( i );
                    targetFades.RemoveAt( i );
                    extraData.RemoveAt( i );
                    i--;
                    mustRemake = true;
                    continue;

                }

                pointerPositions[i] = pointerList[i].position;

            }

            if ( mustRemake ) {
                UpdateBuffers();
                RemakeBuffer();

                // every pointer's target was destroyed : nothing left to draw, and the
                // buffers were just released (writing to them is what threw)
                if ( pointerList.Count == 0 ) {
                    return;
                }
            }

            _buffer.SetData( pointerPositions );

            float[] pointerTypeArray = pointerTypes.ToArray();


            // Set object of interest just in the render buffer not anywhere else!
            if ( objectOfInterest != null ) {
                print( objectOfInterest );
                print( pointerList.IndexOf( objectOfInterest ) );
                // if we have an object of interest, set its type to 0.5f
                pointerTypeArray[pointerList.IndexOf( objectOfInterest )] = 10f;

            } else {
                //print( "noppe" );
            }

            _typeBuffer.SetData( pointerTypeArray );
            _fadeBuffer.SetData( fades.ToArray() );
            _extraDataBuffer.SetData( extraData.ToArray() );


            if ( mpb == null ) {
                mpb = new MaterialPropertyBlock();
            }

            //print( "hhh" );

            mpb.SetInt( "_Count" , pointerList.Count );
            //mpb.SetFloat("_Size", size);


            mpb.SetBuffer( "_PositionBuffer" , _buffer );
            mpb.SetBuffer( "_TypeBuffer" , _typeBuffer );
            mpb.SetBuffer( "_FadeBuffer" , _fadeBuffer );
            mpb.SetBuffer( "_ExtraDataBuffer" , _extraDataBuffer );


            mpb.SetVector( "_WrenPos" , God.wren.bird.head.position );


            if ( renderQuad ) {
                Graphics.DrawProcedural( pointerMaterial , new Bounds( transform.position , Vector3.one * 50000 ) ,
                    MeshTopology.Triangles , pointerList.Count * 3 * 2 , 1 , null , mpb , ShadowCastingMode.Off , true ,
                    LayerMask.NameToLayer( "Debug" ) );

            }

            Graphics.DrawProcedural( skyColumnMaterial , new Bounds( transform.position , Vector3.one * 50000 ) ,
                MeshTopology.Triangles , pointerList.Count * 3 * 2 , 1 , null , mpb , ShadowCastingMode.Off , true ,
                LayerMask.NameToLayer( "Debug" ) );


            instanceCount = pointerList.Count;

            if ( renderMesh ) {
                if ( cachedInstanceCount != instanceCount || cachedSubMeshIndex != subMeshIndex ) {
                    UpdateBuffers();
                }

                UpdateBuffers();

                instanceMaterial.SetInt( "_Count" , pointerList.Count );
                instanceMaterial.SetBuffer( "_PositionBuffer" , _buffer );
                instanceMaterial.SetBuffer( "_TypeBuffer" , _typeBuffer );
                instanceMaterial.SetBuffer( "_FadeBuffer" , _fadeBuffer );
                instanceMaterial.SetBuffer( "_ExtraDataBuffer" , _extraDataBuffer );

                Graphics.DrawMeshInstancedIndirect( instanceMesh , subMeshIndex , instanceMaterial ,
                    new Bounds( Vector3.zero , new Vector3( 10000.0f , 10000.0f , 10000.0f ) ) , argsBuffer );
            }

        }

    }

    public void SetFade( Transform pointer , float v )
    {

        if ( pointerList.Contains( pointer ) ) {
            // fading
            targetFades[pointerList.IndexOf( pointer )] = v;
        } else {
            Debug.LogError( "Pointer not found in list" );
        }

    }


    public void SetFullOn( Transform pointer , bool b )
    {
        if ( pointerList.Contains( pointer ) ) {
            // fading
            targetFades[pointerList.IndexOf( pointer )] = b ? 1 : 0;
        }

    }

    // immediately set to full brightness then fade out
    public void Ping( Transform pointer )
    {

        if ( pointerList.Contains( pointer ) ) {


            // print( "HAS POINTER" );

            if ( objectOfInterest != null ) {

                // Only ping object of interest if thats what weve got!
                if ( pointer == objectOfInterest ) {

                    //print("OBJECT OF INTEREST");

                    fades[pointerList.IndexOf( pointer )] = 1;
                    targetFades[pointerList.IndexOf( pointer )] = 0;
                } else {
                    fades[pointerList.IndexOf( pointer )] = 0;
                    targetFades[pointerList.IndexOf( pointer )] = 0;
                    // print("NOT OBJECT OF INTEREST");
                }
            } else {

                //                print("NO OBJECT OF INTEREST");
                fades[pointerList.IndexOf( pointer )] = 1;
                targetFades[pointerList.IndexOf( pointer )] = 0;
            }
        } else {
            print( "NO POINTER" );
        }

    }

    public void TurnOnPointer( Transform pointer )
    {
        if ( pointerList.Contains( pointer ) ) {
            targetFades[pointerList.IndexOf( pointer )] = 1;
        }
    }

    public void TurnOffPointer( Transform pointer )
    {
        if ( pointerList.Contains( pointer ) ) {
            targetFades[pointerList.IndexOf( pointer )] = 0;
        }
    }


    public void PingAll()
    {

        for ( int i = 0; i < pointerList.Count; i++ ) {
            Ping( pointerList[i] );
        }

    }

    public void AddPointer( Transform t )
    {
        AddPointer( t , 0 );
    }


    public void AddPointer( Transform t , int type )
    {

        if ( !pointerList.Contains( t ) ) {
            pointerList.Add( t );

            if ( type < 0 ) {
                type = 0;
            }

            pointerTypes.Add( (float)type );

            targetFades.Add( 0 );
            fades.Add( 0 );
            extraData.Add( new Vector4( 0 , 0 , 0 , 0 ) );
        } else {
            if ( type < 0 ) {
                print( "reassigningtype" );
                print( pointerList.IndexOf( t ) );
                pointerTypes[pointerList.IndexOf( t )] = (float)type;
            }
        }

    }

    public void AddPointer( Transform t , int type , float tc )
    {
        if ( !pointerList.Contains( t ) ) {
            pointerList.Add( t );

            if ( type < 0 ) {
                type = 0;
            }

            pointerTypes.Add( (float)type );


            targetFades.Add( 0 );
            fades.Add( 0 );
            extraData.Add( new Vector4( tc , 0 , 0 , 0 ) ); // adding to our extra data!
        } else {

            if ( type >= 0 ) {

                // print( "reassigningtype" );
                //print( pointerList.IndexOf( t ) );
                pointerTypes[pointerList.IndexOf( t )] = (float)type;
            }


            extraData[pointerList.IndexOf( t )] = new Vector4( tc , 0 , 0 , 0 );
        }
    }


    public void AddPointer( Transform t , int type , Vector4 tc )
    {
        if ( !pointerList.Contains( t ) ) {
            pointerList.Add( t );

            if ( type < 0 ) {
                type = 0;
            }

            pointerTypes.Add( (float)type );

            targetFades.Add( 0 );
            fades.Add( 0 );
            extraData.Add( tc ); // adding to our extra data!
        } else {
            if ( type >= 0 ) {
                pointerTypes[pointerList.IndexOf( t )] = (float)type;
            }

            extraData[pointerList.IndexOf( t )] = tc;
        }
    }


    public void ShowSinglePointer( Transform t , int type , Vector4 tc )
    {

        ClearPointers();
        AddPointer( t , type , tc );
        TurnOnPointer( t );

    }

    public void SetSinglePointer( Transform t , int type , Vector4 tc )
    {

        ClearPointers();
        AddPointer( t , type , tc );


    }


    public Transform objectOfInterest;

    public void SetObjectOfInterest( Transform t )
    {
        objectOfInterest = t;
        AddPointer( t , -1 , new Vector4( 0 , 0 , 0 , 0 ) ); // add it to the list so we can ping it!


    }

    public void ReleaseObjectOfInterest()
    {
        if ( objectOfInterest != null ) {
            objectOfInterest = null;
        }

        RemovePointer( objectOfInterest ); // remove it from the list so we can ping it!
    }


    public void RemovePointer( Transform t )
    {
        if ( pointerList.Contains( t ) ) {
            pointerTypes.RemoveAt( pointerList.IndexOf( t ) );
            fades.RemoveAt( pointerList.IndexOf( t ) );
            targetFades.RemoveAt( pointerList.IndexOf( t ) );
            extraData.RemoveAt( pointerList.IndexOf( t ) );
            pointerList.Remove( t );
        } else {
            Debug.Log( "Pointer not found: " + t.gameObject.name );
        }
    }


    public void ClearPointers()
    {
        pointerList.Clear();
        pointerTypes.Clear();
        fades.Clear();
        targetFades.Clear();
        extraData.Clear();
        ReleaseBuffers();

    }


    public GameObject[] getAllOfTag( string tag )
    {
        return GameObject.FindGameObjectsWithTag( tag );
    }


    public void UpdateAllPointers()
    {
        // doing an activity : only its things. In an activity area : only its start
        var focus = FocusActivity( out bool doing );

        // a race's activity : the race's rings , not the activity's pointers
        var focusRace = focus != null ? Race.all.Find( r => r.activity == focus ) : null;
        if ( focusRace != null ) {
            AddRaceFocusPointers( focusRace );
            return;
        }

        if ( focus != null && ( doing || Race.current == null ) ) {
            AddActivityFocusPointers( focus , doing );
            return;
        }

        // in a race's area ( or racing ) : only the ring to fly through next
        if ( Race.current != null ) {
            AddRaceFocusPointers( Race.current );
            return;
        }

        AddAllQuests();
        AddAllActivities();
        AddAllRaces();
        AddAllPortals();
        AddAllBugs();
        AddAllCustomPointsOfInterest();

    }


    public void AddAllQuests()
    {
        var allQuests = getAllOfTag( "Quest" );
        foreach (var quest in allQuests)
            AddPointer( quest.GetComponent<Quest>().portal.transform , 0 ,
                quest.GetComponent<Quest>().activity.completed ? 1 : 0 );
    }


    public void AddAllPortals()
    {
        var gameObjects = getAllOfTag( "Portal" );
        foreach (var portal in gameObjects) {
            // the tag sits on the portal itself or on a child of it ( IslandCrystalCollection )
            var p = portal.GetComponentInParent<Portal>();

            // only point at open portals ( off or locked ones drop off the compass ). The Ether's island portals are
            // opened by its timelines ( portalShownAmount ) , not SetPortalFull , so they count too
            if ( p != null && ( !( p.isOn || p.portalShownAmount > .5f ) || p.locked ) ) {
                if ( pointerList.Contains( portal.transform ) ) {
                    RemovePointer( portal.transform );
                }

                continue;
            }

            var color = SceneIDToHSV( p != null ? p.sceneID : 0 );

            // an island's portal ( in the Ether : sceneID 2 = island 0 ) : grey till the island's complete, like the
            // Ether's own colours
            int island = p != null ? p.sceneID - 2 : -1;
            var completed = God.state != null ? God.state.islandsCompleted : null;
            if ( completed != null && island >= 0 && island < completed.Length && !completed[island] ) {
                color.y = .15f;
            }

            AddPointer( portal.transform , 2 , color );
        }
    }


    // Turn a scene ID into a distinct HSV color for the portal pointer, packed
    // as ( h, s, v, 0 ). Golden-ratio hue spacing keeps neighbouring scene IDs
    // well separated. Tweak the multiplier / s / v to taste.
    public Vector4 SceneIDToHSV( int sceneID )
    {
        float hue = ( sceneID * 0.61803398875f ) % 1f;
        if ( hue < 0 ) {
            hue += 1f;
        }

        return new Vector4( hue , 1f , 1f , 0 );
    }

    public void AddAllActivities()
    {
        var allActivities = getAllOfTag( "Activity" );

        foreach (var activity in allActivities) {
            var tc = new Vector4(
                activity.GetComponent<Activity>().numTimesCompleted ,
                activity.GetComponent<Activity>().fullCompleted ? 1 : 0 ,
                0 , 0 );
            AddPointer( activity.GetComponent<Activity>().mainPointOfInterest , 1 ,
                activity.GetComponent<Activity>().numTimesCompleted );
        }
    }


    // each race's start ring , like an activity's center
    public void AddAllRaces()
    {
        foreach (var race in Race.all) {
            if ( race.rings.Count > 0 && race.activity == null ) AddPointer( race.rings[0] , 1 , 0 ); // ( an activity's is its own )
        }
    }


    public void AddRaceFocusPointers( Race race )
    {
        focusPointers.Clear();
        AddPointer( race.FocusPoint , 1 , 0 );
        focusPointers.Add( race.FocusPoint );
        DropUnfocused();
    }


    // This one will update Dynamically?

    public void AddAllBugs()
    {
        var allBugs = getAllOfTag( "Bug" );
        foreach (var bug in allBugs)
            AddPointer( bug.transform , 4 );


    }


    // Custom points of interest: any object tagged "CustomPOI" with a CustomPOI
    // component. Its color rides through as HSV in the extraData channel.
    public void AddAllCustomPointsOfInterest()
    {
        GameObject[] allCustom;

        // Guard against the "CustomPOI" tag not existing yet, so a missing tag
        // can't take down the rest of the pointer updates.
        try {
            allCustom = getAllOfTag( "CustomPOI" );
        } catch {
            return;
        }

        foreach (var obj in allCustom) {
            var poi = obj.GetComponent<CustomPOI>();
            if ( poi == null ) {
                continue;
            }

            AddPointer( poi.transform , CustomPOI.PointerType , poi.GetPointerData() );
        }
    }


    // the activity we're doing, otherwise the one whose area we're in
    public Activity FocusActivity( out bool doing )
    {
        var active = God.state.currentlyActiveActivity;
        doing = active != null && active.doingActivity;

        if ( doing ) {
            return active;
        }

        foreach (var go in getAllOfTag( "Activity" )) {
            var activity = go.GetComponent<Activity>();

            if ( activity != null && activity.inActivityArea ) {
                return activity;
            }
        }

        return null;
    }

    List<Transform> focusPointers = new();

    public void AddActivityFocusPointers( Activity activity , bool doing )
    {
        focusPointers.Clear();

        if ( doing && activity.activityPointers.Count > 0 ) {
            for ( int i = 0; i < activity.activityPointers.Count; i++ ) {
                var t = activity.activityPointers[i];

                if ( t != null ) {
                    // done looks like a completed activity, not done like a fresh one
                    bool done = i < activity.activityPointersDone.Count && activity.activityPointersDone[i];
                    AddPointer( t , 1 , done ? new Vector4( 1 , 1 , 0 , 0 ) : Vector4.zero );
                    focusPointers.Add( t );
                }
            }
        } else if ( !doing && activity.areaPointers.Count > 0 ) {
            // in its area : its own pointers , and the main point of interest ( to start it again ) its own colour
            for ( int i = 0; i < activity.areaPointers.Count; i++ ) {
                var t = activity.areaPointers[i];

                if ( t != null ) {
                    bool done = i < activity.areaPointersDone.Count && activity.areaPointersDone[i];
                    AddPointer( t , 1 , done ? new Vector4( 1 , 1 , 0 , 0 ) : Vector4.zero );
                    focusPointers.Add( t );
                }
            }

            if ( activity.mainPointOfInterest != null ) {
                Color.RGBToHSV( activity.restartPointerColor , out float h , out float s , out float v );
                AddPointer( activity.mainPointOfInterest , CustomPOI.PointerType , new Vector4( h , s , v , 0 ) );
                focusPointers.Add( activity.mainPointOfInterest );
            }
        } else if ( activity.mainPointOfInterest != null ) {
            AddPointer( activity.mainPointOfInterest , 1 , activity.numTimesCompleted );
            focusPointers.Add( activity.mainPointOfInterest );
        }

        DropUnfocused();
    }


    // drop everything but focusPointers ( keeping the fades of the ones we kept, so a ping isn't cut off )
    void DropUnfocused()
    {
        for ( int i = pointerList.Count - 1; i >= 0; i-- ) {
            var t = pointerList[i];

            if ( t != null && t != objectOfInterest && !focusPointers.Contains( t ) ) {
                RemovePointer( t );
            }
        }
    }


    public void UpdateState()
    {
        UpdateAllPointers();
    }


    // Addd all pointers to all of them?
}