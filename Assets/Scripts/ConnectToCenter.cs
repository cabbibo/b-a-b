using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using MagicCurve;
using WrenUtils;


#if UNITY_EDITOR
using UnityEditor;

[CustomEditor( typeof(ConnectToCenter) )]
public class ConnectToCenterEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var connectToCenter = (ConnectToCenter)target;

        if ( GUILayout.Button( "Connect All" ) ) {
            connectToCenter.ConnectAll();
        }

        if ( GUILayout.Button( "Disconnect All" ) ) {
            connectToCenter.DisconnectAll();
        }

        if ( GUILayout.Button( new GUIContent( "Connect Random" , "One that isn't connected yet goes in ( all in : they all go back off first ) , " +
                                                "the camera cutting to it like in game . Play mode too" ) ) ) {
            connectToCenter.ConnectRandom();
        }

        using ( new EditorGUI.DisabledScope( connectToCenter.laserCurvePrefab == null ) ) {
            if ( GUILayout.Button( new GUIContent( "Make Laser Curves" , "A curve along each laser ( Laser Curve Prefab ) , made again from scratch" ) ) ) {
                connectToCenter.MakeLaserCurves();
            }
        }

        using ( new EditorGUILayout.HorizontalScope() ) {
            if ( GUILayout.Button( new GUIContent( "Add Camera Position" , "A new camera position where the Scene view is looking from , and it's the one used" ) ) ) {
                AddCameraPosition( connectToCenter );
            }

            var spot = connectToCenter.CameraSpot;
            using ( new EditorGUI.DisabledScope( spot == null || SceneView.lastActiveSceneView == null ) ) {
                if ( GUILayout.Button( new GUIContent( "Set To Scene View" , "The camera position used , moved to where the Scene view is looking from" ) ) ) {
                    Undo.RecordObject( spot , "Set Camera Position" );
                    spot.SetPositionAndRotation( SceneView.lastActiveSceneView.camera.transform.position , SceneView.lastActiveSceneView.camera.transform.rotation );
                }
            }
        }

        CameraPerObjectGUI( connectToCenter );

        DrawDefaultInspector();
    }

    // each object's camera position , by name ( "Default" = Camera Position ) , and a button to look through it
    static void CameraPerObjectGUI( ConnectToCenter c )
    {
        if ( c.objectsToConnect == null || c.objectsToConnect.Length == 0 || c.cameraPositions == null || c.cameraPositions.Length == 0 ) return;

        EditorGUILayout.Space();
        EditorGUILayout.LabelField( "Camera Per Object" , EditorStyles.boldLabel );

        var names = new string[c.cameraPositions.Length + 1];
        var values = new int[c.cameraPositions.Length + 1];
        names[0] = "Default ( " + ( c.CameraSpot != null ? c.CameraSpot.name : "none" ) + " )";
        values[0] = -1;
        for ( int k = 0; k < c.cameraPositions.Length; k++ ) {
            names[k + 1] = k + " : " + ( c.cameraPositions[k] != null ? c.cameraPositions[k].name : "( missing )" );
            values[k + 1] = k;
        }

        for ( int i = 0; i < c.objectsToConnect.Length; i++ ) {
            using ( new EditorGUILayout.HorizontalScope() ) {
                string label = c.objectsToConnect[i] != null ? c.objectsToConnect[i].name : "( empty )";
                int was = c.cameraPositionFor != null && i < c.cameraPositionFor.Length ? c.cameraPositionFor[i] : -1;
                int now = EditorGUILayout.IntPopup( label , was , names , values );

                if ( now != was ) {
                    Undo.RecordObject( c , "Camera Per Object" );
                    if ( c.cameraPositionFor == null || c.cameraPositionFor.Length != c.objectsToConnect.Length ) {
                        var resized = new int[c.objectsToConnect.Length];
                        for ( int k = 0; k < resized.Length; k++ ) resized[k] = c.cameraPositionFor != null && k < c.cameraPositionFor.Length ? c.cameraPositionFor[k] : -1;
                        c.cameraPositionFor = resized;
                    }
                    c.cameraPositionFor[i] = now;
                    EditorUtility.SetDirty( c );
                }

                var spot = c.CameraSpotFor( i );
                using ( new EditorGUI.DisabledScope( spot == null || SceneView.lastActiveSceneView == null ) ) {
                    if ( GUILayout.Button( new GUIContent( "View" , "The Scene view looks through it" ) , GUILayout.Width( 44 ) ) ) {
                        SceneView.lastActiveSceneView.AlignViewToObject( spot );
                    }
                }
            }
        }
    }

    static void AddCameraPosition( ConnectToCenter c )
    {
        var view = SceneView.lastActiveSceneView;
        var spot = new GameObject( "Camera Position " + c.cameraPositions.Length ).transform;
        Undo.RegisterCreatedObjectUndo( spot.gameObject , "Add Camera Position" );
        Undo.SetTransformParent( spot , c.transform , "Add Camera Position" );

        if ( view != null ) spot.SetPositionAndRotation( view.camera.transform.position , view.camera.transform.rotation );
        else spot.position = c.transform.position + Vector3.up * 50 + Vector3.back * 100;

        Undo.RecordObject( c , "Add Camera Position" );
        var list = new List<Transform>( c.cameraPositions ) { spot };
        c.cameraPositions = list.ToArray();
        c.cameraPosition = list.Count - 1;
        EditorUtility.SetDirty( c );
    }
}


#endif


[System.Serializable]
public class ConnectToCenterEvent : UnityEvent<GameObject , GameObject , bool>
{
}

[ExecuteAlways]
public class ConnectToCenter : MonoBehaviour
{
    public float connectionSpeed = 3f;

    [Tooltip("Lines stop on a ring this far from the center instead of going all the way in. 0 = the center.")]
    public float ringRadius = 0f;

    public LineRenderer[] lines;
    public GameObject[]   objectsToConnect;
    public GameObject[]   connectionPoints;

    [Tooltip("Same order as Objects To Connect. Each one stays blown apart until its line reaches the ring, then forms into a crystal. Disconnecting blows it apart again. Leave a slot empty for no crysplosion.")]
    public Crysplosion[] crysplosions = new Crysplosion[0];

    [Tooltip("How fast the crystals form when a line connects (per 60fps frame, like Crysplosion's speeds). 0 = use each crystal's own Reset Speed.")]
    public float crystalFormSpeed = .05f;

    [Tooltip("How fast the crystals blow apart when a line disconnects. 0 = use each crystal's own Explosion Speed.")]
    public float crystalExplodeSpeed = .05f;

    public bool[] connected = new bool[0];

    // public ConnectToCenterEvent OnConnectEvent = new();
    public ConnectToCenterEvent OnToggleEvent = new();

    public UnityEvent<ConnectToCenter> OnAllConnected = new();

    [Tooltip( "Fires once when we go from all connected to not all connected (the moment a line starts pulling away)" )]
    public UnityEvent<ConnectToCenter> OnAnyDisconnected = new();

    // true between OnAllConnected and the next disconnect, so OnAnyDisconnected only fires once
    bool allConnected;

    [Tooltip( "When a laser sets off" )]
    public AudioClip[] connectionClips;
    [Tooltip( "When a laser gets there ( hits the center ring , the crystal forming )" )]
    public AudioClip[] onConnectedClips;
    public AudioClip[] disconnectionClips;

    public AudioClip onAllConnectedClip;
    public float     onAllConnectedVolume = 1f;
    public float     onAllConnectedPitch  = .3f;

    [Header( "Camera" )]
    [Tooltip( "Spots the game camera cuts to while a line connects or disconnects ( looking at it going in / out ) , the bird paused till it's done , " +
              "then on from where it was . In edit mode Connect takes the Game view's camera too . Add Camera Position makes one" )]
    public Transform[] cameraPositions = new Transform[0];
    [Tooltip( "Which of them it cuts to , for any object with no camera position of its own ( below ) . -1 ( or none ) = no cut" )]
    public int   cameraPosition = 0;
    [Tooltip( "Each object's own camera position ( same order as Objects To Connect ) . -1 = the one above . Set in the " +
              "Camera Per Object list at the top" )]
    public int[] cameraPositionFor = new int[0];
    public float cameraFOV      = 60;
    [Tooltip( "Seconds after it's hit before the camera cuts" )]
    public float cameraDelay    = .25f;
    [Tooltip( "Seconds it stays after the line gets there ( the crystal forming )" )]
    public float cameraHoldTime = 1.5f;
    public enum CameraLook { ItsFacing , TheLine , TheCenter }
    [Tooltip( "Its Facing : the way the camera position faces ( how it was framed : Set To Scene View ) . The Line : turns to " +
              "follow the end of the line as it goes . The Center : at the center" )]
    public CameraLook cameraLook = CameraLook.ItsFacing;

    Transform cameraLookAt; // ( Its Facing : a point out in front of the camera position , what the camera's told to look at )

    [Header( "Particles" )]
    [Tooltip( "Played at the ring when its laser sets off , pointing ( its Z ) along the laser , toward the center . A copy for " +
              "each ring , coloured like the laser where it starts ( Particles/Laser takes it , or any shader's _Color / _TintColor ) . " +
              "Turn its own Play On Awake off" )]
    public ParticleSystem laserStartParticles;
    [Tooltip( "Played where the laser hits the center ring , pointing ( its Z ) back up the laser . Coloured like the laser's end" )]
    public ParticleSystem laserHitParticles;

    ParticleSystem[] startCopies , hitCopies;

    [Header( "Laser Curves" )]
    [Tooltip( "A curve along each laser , made once ( Make Laser Curves ) , straight from the ring to where the laser lands . " +
              "The laser going in / out fades it ( _Amount on its material , 0 - 1 ) . A prefab with a Curve ( and Curves On Curve " +
              "if you like ) , drawn by the optimized renderer" )]
    public GameObject laserCurvePrefab;
    [Tooltip( "Empty = the prefab's own" )]
    public Material laserCurveMaterial;
    public float    laserCurveRadius = 1;
    [Tooltip( "Its width at .2 and .8 along ( 0 at both ends )" )]
    public float    laserCurveWidth  = 1.6f;
    [Tooltip( "Coloured like its laser ( the middle of the line's colours ) , as _Color / _TintColor on the curve's renderer" )]
    public bool     laserCurveTakesColor = true;
    [Tooltip( "Don't draw the lasers' own lines ( the Lines ) : just the curves ( the lines still run , unseen )" )]
    public bool     hideLaserLines = false;
    public ConnectWithMagicCurves[] laserCurves = new ConnectWithMagicCurves[0];

    public Transform CameraSpot => Spot( cameraPosition );

    // object id's camera position : its own , else Camera Position
    public int CameraIndexFor( int id ) => cameraPositionFor != null && id >= 0 && id < cameraPositionFor.Length && cameraPositionFor[id] >= 0 ? cameraPositionFor[id] : cameraPosition;
    public Transform CameraSpotFor( int id ) => Spot( CameraIndexFor( id ) );
    Transform Spot( int i ) => cameraPositions != null && i >= 0 && i < cameraPositions.Length ? cameraPositions[i] : null;

    // public LineRendererPrefab linePrefab;
    // Start is called before the first frame update
    private void Start()
    {

       // print( "hello i am starting" );

        EnsureArrays();

        if ( Application.isPlaying ) {
            MakeParticleCopies( laserStartParticles , ref startCopies );
            MakeParticleCopies( laserHitParticles , ref hitCopies );
            UpdateLaserCurves(); // ( the curves on now , hidden : not when the first laser goes )
        }

    }

    private void OnEnable()
    {
        EnsureArrays();
        PlaceAllCrysplosions();
        MatchCrysplosionsToConnections();
        allConnected = AreAllConnected();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.update -= EditorTick;
        UnityEditor.EditorApplication.update += EditorTick;
#endif
    }

    private void OnDisable()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.update -= EditorTick;
        PutBackEditCamera();
#endif
        DestroyCopies( ref startCopies );
        DestroyCopies( ref hitCopies );
    }

    // Update is called once per frame
    private static readonly PerfSampler s_perfUpdate = Perf.Sampler( "ConnectToCenter.Update" , "Crystals" );
    private void Update()
    {
        using var _perf = s_perfUpdate.Auto();
        if ( !Application.isPlaying ) {
            // in edit mode the crysplosions follow the ring and the objects as you move things
            PlaceAllCrysplosions();
            UpdateLaserCurves();
        }
    }

    // in play the lines move in the same steps as the camera ( OverallCameraManager is FixedUpdate ) : the camera
    // looks at the connection point as it goes in , and moving it in Update made the camera shake
    private void FixedUpdate()
    {
        using var _perf = s_perfUpdate.Auto();
        Tick( Time.fixedDeltaTime );
    }


    // ------------------------------------------------------------------ ring

    /*
     * The ring is a flat circle on this transform's zero plane (its local XZ, normal = its up),
     * so every end point lands on one perfect circle. Each object's point is on the side of
     * the circle it's on : its position flattened onto the plane, pushed out to the radius.
     */
    Vector3 RingPoint( int id )
    {
        Vector3 center = transform.position;
        Vector3 d = Vector3.ProjectOnPlane( objectsToConnect[id].transform.position - center , transform.up );

        // straight above / below the center : no side to pick, use this transform's forward
        if ( d.sqrMagnitude < 1e-8f ) {
            d = transform.forward;
        }

        return center + d.normalized * Mathf.Max( ringRadius , 0 );
    }

    // from the ring point back toward the object, i.e. where the line comes from
    Vector3 LineDirection( int id )
    {
        Vector3 d = objectsToConnect[id].transform.position - RingPoint( id );
        return d.sqrMagnitude > 1e-8f ? d.normalized : transform.up;
    }

    // sits the crysplosion where the line hits the ring, its Y pointing back up the line
    void PlaceCrysplosion( int id )
    {
        Crysplosion c = CrysplosionFor( id );

        if ( c == null || objectsToConnect == null || id >= objectsToConnect.Length || objectsToConnect[id] == null ) {
            return;
        }

        c.transform.SetPositionAndRotation( RingPoint( id ) , Quaternion.FromToRotation( Vector3.up , LineDirection( id ) ) );
    }

    void PlaceAllCrysplosions()
    {
        if ( crysplosions == null ) {
            return;
        }

        for ( int i = 0; i < crysplosions.Length; i++ ) {
            PlaceCrysplosion( i );
        }
    }

    void OnDrawGizmosSelected()
    {
        // the camera positions : a line to what they look at ( the used one brighter )
        if ( cameraPositions != null ) {
            for ( int i = 0; i < cameraPositions.Length; i++ ) {
                if ( cameraPositions[i] == null ) continue;
                Gizmos.color = i == cameraPosition ? new Color( .3f , 1 , 1 , 1 ) : new Color( .3f , 1 , 1 , .3f );
                Gizmos.DrawWireSphere( cameraPositions[i].position , HandleSize( cameraPositions[i].position ) );
                Gizmos.DrawRay( cameraPositions[i].position , cameraPositions[i].forward * HandleSize( cameraPositions[i].position ) * 3 ); // ( which way it faces )
            }
        }

        if ( ringRadius > 0 ) {
            Gizmos.color = new Color( 1 , .8f , .3f , .8f );

            Vector3 prev = transform.position + transform.forward * ringRadius;

            for ( int i = 1; i <= 64; i++ ) {
                float a = i / 64f * Mathf.PI * 2;
                Vector3 p = transform.position + ( transform.forward * Mathf.Cos( a ) + transform.right * Mathf.Sin( a ) ) * ringRadius;
                Gizmos.DrawLine( prev , p );
                prev = p;
            }
        }
    }

    static float HandleSize( Vector3 p )
    {
#if UNITY_EDITOR
        return UnityEditor.HandleUtility.GetHandleSize( p ) * .3f;
#else
        return 1;
#endif
    }

    public void SetOn()
    {

        print( "hello i am setting on" );

        for ( int i = 0; i < objectsToConnect.Length; i++ ) {
            lines[i].enabled = true;
            connectionPoints[i].SetActive( true );
            lines[i].SetPosition( 0 , objectsToConnect[i].transform.position );
            lines[i].SetPosition( 1 , RingPoint( i ) );
            connectionPoints[i].transform.position = RingPoint( i );
            connected[i] = true;
            EnsureArrays();
            progress[i] = 1;
            moving[i] = 0;
            SetCrysplosionInstant( i , 0 );
        }

        allConnected = AreAllConnected();
        UpdateLaserCurves();
    }

    public void SetOff()
    {
        for ( int i = 0; i < objectsToConnect.Length; i++ ) {
            lines[i].enabled = false;
            lines[i].SetPosition( 0 , objectsToConnect[i].transform.position );
            lines[i].SetPosition( 1 , objectsToConnect[i].transform.position );
            connectionPoints[i].transform.position = objectsToConnect[i].transform.position;
            connected[i] = false;
            EnsureArrays();
            progress[i] = 0;
            moving[i] = 0;
            SetCrysplosionInstant( i , 1 );
        }

        allConnected = false;
        UpdateLaserCurves();
    }

    bool AreAllConnected()
    {
        if ( connected == null || connected.Length == 0 ) {
            return false;
        }

        for ( int i = 0; i < connected.Length; i++ ) {
            if ( !connected[i] ) {
                return false;
            }
        }

        return true;
    }


    // ------------------------------------------------------------------ crysplosions

    Crysplosion CrysplosionFor( int id )
    {
        if ( crysplosions == null || id < 0 || id >= crysplosions.Length ) {
            return null;
        }

        return crysplosions[id];
    }

    /*
     * Crystals are blown apart (explosionValue 1) while their line is disconnected, and come
     * together into a whole crystal (0) once the line reaches the ring. Disconnecting blows
     * them apart again.
     */

    // line reached the ring : the crystal forms, from wherever it got to
    void FireCrysplosion( int id )
    {
        Crysplosion c = CrysplosionFor( id );

        if ( c != null ) {
            PlaceCrysplosion( id );
            if ( crystalFormSpeed > 0 ) c.resetSpeed = crystalFormSpeed;
            c.Reset( c.explosionValue );
        }
    }

    // disconnected : the crystal blows apart again
    void UndoCrysplosion( int id )
    {
        Crysplosion c = CrysplosionFor( id );

        if ( c != null ) {
            if ( crystalExplodeSpeed > 0 ) c.explosionSpeed = crystalExplodeSpeed;
            c.Explode( 1 );
        }
    }

    // on enable : whole if connected, blown apart if not
    void MatchCrysplosionsToConnections()
    {
        if ( crysplosions == null ) {
            return;
        }

        for ( int i = 0; i < crysplosions.Length; i++ ) {
            if ( i < moving.Length && moving[i] == 0 ) {
                SetCrysplosionInstant( i , i < connected.Length && connected[i] ? 0 : 1 );
            }
        }
    }

    // SetOn / SetOff are instant, so the crysplosions jump too
    void SetCrysplosionInstant( int id , float value )
    {
        Crysplosion c = CrysplosionFor( id );

        if ( c != null ) {
            PlaceCrysplosion( id );
            c.exploding = false;
            c.reseting = false;
            c.explosionValue = value;
        }
    }

    public void ConnectAll()
    {
        for ( int i = 0; i < objectsToConnect.Length; i++ ) {
            Connect( objectsToConnect[i] );
        }

    }

    public void DisconnectAll()
    {
        for ( int i = 0; i < objectsToConnect.Length; i++ ) {
            UndoConnect( objectsToConnect[i] );
        }

    }


    public void ToggleConnect( GameObject obj )
    {
        int id = -1;

        for ( int i = 0; i < objectsToConnect.Length; i++ ) {
            if ( objectsToConnect[i] == obj ) {
                id = i;
            }
        }

        if ( id == -1 ) {
            Debug.LogError( "Object not found in objectsToConnect array." );
            return;
        }

        if ( connected[id] == true ) {
            UndoConnect( obj );
        } else {
            Connect( obj );
        }

    }

    public void Connect( GameObject obj )
    {
        int id = -1;

        for ( int i = 0; i < objectsToConnect.Length; i++ ) {
            if ( objectsToConnect[i] == obj ) {
                id = i;
            }
        }

        if ( id == -1 ) {
            Debug.LogError( "Object not found in objectsToConnect array." );
            return;
        }


        EnsureArrays();

        // already connected, or already on its way
        if ( connected[id] == true || moving[id] != 0 ) {
            return;
        }


        PlaySound( connectionClips );


        OnToggleEvent.Invoke( objectsToConnect[id] , connectionPoints[id] , true );
        StartMove( id , +1 );
        CutToCamera( id );
        PlayParticles( laserStartParticles , ref startCopies , id , objectsToConnect[id].transform.position , -LineDirection( id ) , lines[id].startColor );

    }

    Coroutine cutLater;

    IEnumerator CutAfterDelay( Transform look , Transform spot , float time )
    {
        if ( cameraDelay > 0 ) yield return new WaitForSeconds( cameraDelay );
        cutLater = null;

        if ( God.instance == null || God.cameraManager == null || God.cameraManager.pointOfInterestManager == null ) yield break;
        God.cameraManager.pointOfInterestManager.SetPointOfInterestForTime( look , spot , Mathf.Max( time - cameraDelay , .1f ) , 100 , cameraFOV , 1f , false , 1f , true );
    }

    // our shot let go now ( all connected : whatever that sets off , a cut scene , gets the camera and the bird )
    void EndCameraShot()
    {
        if ( cutLater != null ) {
            StopCoroutine( cutLater );
            cutLater = null;
        }

        if ( Application.isPlaying ) {
            var poi = God.instance != null && God.cameraManager != null ? God.cameraManager.pointOfInterestManager : null;
            if ( poi != null && poi.cameraController != null && System.Array.IndexOf( cameraPositions , poi.cameraController ) >= 0 ) poi.ClearPointOfInterest();
        }
#if UNITY_EDITOR
        else PutBackEditCamera();
#endif
    }

    // one not connected yet goes in ( all in : all off first ) , to see how it looks
    public void ConnectRandom()
    {
        EnsureArrays();

        var free = new List<int>();
        for ( int i = 0; i < objectsToConnect.Length; i++ ) {
            if ( !connected[i] && moving[i] == 0 ) free.Add( i );
        }

        if ( free.Count == 0 ) {
            if ( AnythingAnimating() ) return; // ( one's still going : wait for it )
            SetOff();
            for ( int i = 0; i < objectsToConnect.Length; i++ ) free.Add( i );
        }

        if ( free.Count > 0 ) Connect( objectsToConnect[free[Random.Range( 0 , free.Count )]] );
    }


    // the camera to the camera position , looking at the line going in ( or pulling back out ) , or the center , till
    // it's there and the crystal's formed ( or blown apart ) . Play : the point of interest camera , the bird paused and given its speed back after .
    // Edit : the Game view's camera , put back after
    void CutToCamera( int id )
    {
        Transform spot = CameraSpotFor( id );
        if ( spot == null ) return;

        Transform look = cameraLook == CameraLook.TheLine && connectionPoints[id] != null ? connectionPoints[id].transform : transform;

        if ( cameraLook == CameraLook.ItsFacing ) {
            if ( cameraLookAt == null ) cameraLookAt = new GameObject( "( Connect To Center look )" ) { hideFlags = HideFlags.HideAndDontSave }.transform;
            cameraLookAt.position = spot.position + spot.forward * 100;
            look = cameraLookAt;
        }
        float time = Mathf.Max( connectionSpeed , 0 ) + cameraHoldTime;

        if ( Application.isPlaying ) {
            if ( cutLater != null ) StopCoroutine( cutLater );
            cutLater = StartCoroutine( CutAfterDelay( look , spot , time ) );
            return;
        }

#if UNITY_EDITOR
        editLook = look;
        editSpot = spot;
        editCamStart = UnityEditor.EditorApplication.timeSinceStartup + Mathf.Max( cameraDelay , 0 );
        editCamUntil = UnityEditor.EditorApplication.timeSinceStartup + time;
        UnityEditor.EditorApplication.update -= EditorTick;
        UnityEditor.EditorApplication.update += EditorTick;
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaving -= PutBackForSave;
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += PutBackForSave;
#endif
    }

    public void UndoConnect( GameObject obj )
    {
        int id = -1;

        for ( int i = 0; i < objectsToConnect.Length; i++ ) {
            if ( objectsToConnect[i] == obj ) {
                id = i;
            }
        }

        if ( id == -1 ) {
            Debug.LogError( "Object not found in objectsToConnect array." );
            return;
        }


        EnsureArrays();

        if ( connected[id] == false || moving[id] != 0 ) {
            return;
        }

        PlaySound( disconnectionClips );
        OnToggleEvent.Invoke( objectsToConnect[id] , connectionPoints[id] , false );

        if ( allConnected ) {
            allConnected = false;
            OnAnyDisconnected.Invoke( this );
        }

        // comes back together as the line pulls away from the center
        UndoCrysplosion( id );

        StartMove( id , -1 );
        CutToCamera( id );
    }


    public void OnConnectEnd( int id )
    {

        // Do something when the connection ends
        Debug.Log( "Connection ended." );
        connected[id] = true;

        FireCrysplosion( id );
        PlaySound( onConnectedClips , .9f , 1.1f );
        PlayParticles( laserHitParticles , ref hitCopies , id , RingPoint( id ) , LineDirection( id ) , lines[id].endColor );

        for ( int i = 0; i < connected.Length; i++ ) {
            if ( !connected[i] ) {
                return;
            }
        }

        print( "Connnnex" );

        allConnected = true;
        EndCameraShot(); // ( before OnAllConnected : a cut scene it starts takes the camera , ours would hold on to it )

        if ( Application.isPlaying && God.instance != null && God.audio != null ) {
            God.audio.Play( onAllConnectedClip , onAllConnectedPitch , onAllConnectedVolume );
        }
#if UNITY_EDITOR
        else if ( !Application.isPlaying ) PreviewClip( onAllConnectedClip );
#endif

        OnAllConnected.Invoke( this );


    }

    public void OnDisconnectEnd( int id )
    {
        // Do something when the connection ends
        Debug.Log( "Disconnection ended." );
        connected[id] = false;

        /*for (int i = 0; i < connected.Length; i++)
        {
            if (connected[i])
            {
                return;
            }
        }

        OnAllConnected.Invoke();*/


    }


    /*
     * The line animations used to be coroutines, which don't run in edit mode. Now each line
     * has a progress (0 = at its object, 1 = on the ring) and a direction (+1 connecting,
     * -1 disconnecting, 0 still), ticked from Update in play mode and from the editor's own
     * update in edit mode. So Connect All / Disconnect All animate, and fire / undo the
     * crysplosions, without pressing play.
     */
    float[] progress = new float[0];
    int[]   moving   = new int[0];

    void EnsureArrays()
    {
        int n = objectsToConnect != null ? objectsToConnect.Length : 0;

        if ( connected == null || connected.Length != n ) {
            System.Array.Resize( ref connected , n );
        }

        if ( progress.Length != n ) {
            progress = new float[n];
            for ( int i = 0; i < n; i++ ) progress[i] = connected[i] ? 1 : 0;
        }

        if ( moving.Length != n ) {
            moving = new int[n];
        }
    }

    void StartMove( int id , int direction )
    {
        EnsureArrays();
        moving[id] = direction;
        lines[id].enabled = true;
        WakeEditor();
    }

    void Tick( float dt )
    {
        if ( objectsToConnect == null || moving.Length != objectsToConnect.Length ) {
            return;
        }

        for ( int id = 0; id < moving.Length; id++ ) {

            if ( moving[id] == 0 ) {
                continue;
            }

            progress[id] = Mathf.Clamp01( progress[id] + moving[id] * dt / Mathf.Max( connectionSpeed , .0001f ) );

            var start = objectsToConnect[id].transform.position;
            var end = RingPoint( id );

            // same ease as before : the line accelerates in, and pulls back out fast then slows
            var currentPosition = Vector3.Lerp( start , end , progress[id] * progress[id] );

            connectionPoints[id].transform.position = currentPosition;
            lines[id].SetPosition( 0 , start );
            lines[id].SetPosition( 1 , currentPosition );

            if ( moving[id] > 0 && progress[id] >= 1 ) {
                moving[id] = 0;
                lines[id].SetPosition( 1 , end );
                OnConnectEnd( id );
            } else if ( moving[id] < 0 && progress[id] <= 0 ) {
                moving[id] = 0;
                lines[id].SetPosition( 1 , start );
                lines[id].enabled = false;
                OnDisconnectEnd( id );
            }
        }

        UpdateLaserCurves();
    }

    bool AnythingAnimating()
    {
        for ( int i = 0; i < moving.Length; i++ ) {
            if ( moving[i] != 0 ) return true;
        }

        if ( crysplosions != null ) {
            foreach ( var c in crysplosions ) {
                if ( c != null && ( c.exploding || c.reseting ) ) return true;
            }
        }

#if UNITY_EDITOR
        if ( editParticles.Count > 0 ) return true;
#endif

        return false;
    }


    // ------------------------------------------------------------------ particles

    /*
     * A copy of the particle system for each ring ( so one going off doesn't cut off another's ) , made the first time ,
     * not saved . Put at the spot pointing ( Z ) the way given , coloured with the laser's colour each time it plays ( so
     * it follows when the lasers are recoloured ) . Edit mode : simulated from the editor tick , so it plays there too
     */
    static MaterialPropertyBlock particleBlock;

    void PlayParticles( ParticleSystem template , ref ParticleSystem[] copies , int id , Vector3 position , Vector3 forward , Color color )
    {
        if ( template == null ) return;

        if ( copies == null || copies.Length != objectsToConnect.Length ) {
            DestroyCopies( ref copies );
            copies = new ParticleSystem[objectsToConnect.Length];
        }

        var ps = CopyFor( template , copies , id );

        Vector3 up = Mathf.Abs( Vector3.Dot( forward , transform.up ) ) > .99f ? transform.forward : transform.up;
        ps.transform.SetPositionAndRotation( position , Quaternion.LookRotation( forward , up ) );

        if ( particleBlock == null ) particleBlock = new MaterialPropertyBlock();
        foreach ( var r in ps.GetComponentsInChildren<ParticleSystemRenderer>( true ) ) {
            r.GetPropertyBlock( particleBlock );
            particleBlock.SetColor( "_Color" , color );
            particleBlock.SetColor( "_TintColor" , color );
            r.SetPropertyBlock( particleBlock );
        }

        ps.Clear( true );
        ps.Play( true );

#if UNITY_EDITOR
        if ( !Application.isPlaying ) {
            if ( !editParticles.Contains( ps ) ) editParticles.Add( ps );
            ps.Simulate( 0 , true , true , false );
            WakeEditor();
        }
#endif
    }

    ParticleSystem CopyFor( ParticleSystem template , ParticleSystem[] copies , int id )
    {
        if ( copies[id] == null ) {
            var ps = Instantiate( template , transform );
            ps.name = template.name + " ( " + id + " )";
            ps.gameObject.hideFlags = HideFlags.HideAndDontSave;
            ps.gameObject.SetActive( true );
            copies[id] = ps;
        }
        return copies[id];
    }

    // all the copies now ( play starting ) , not the first time each goes off : making one then was a hitch
    void MakeParticleCopies( ParticleSystem template , ref ParticleSystem[] copies )
    {
        if ( template == null || objectsToConnect == null ) return;
        if ( copies == null || copies.Length != objectsToConnect.Length ) {
            DestroyCopies( ref copies );
            copies = new ParticleSystem[objectsToConnect.Length];
        }
        for ( int i = 0; i < copies.Length; i++ ) CopyFor( template , copies , i );
    }

    void DestroyCopies( ref ParticleSystem[] copies )
    {
        if ( copies == null ) return;

        foreach ( var ps in copies ) {
            if ( ps == null ) continue;
            if ( Application.isPlaying ) Destroy( ps.gameObject );
            else DestroyImmediate( ps.gameObject );
        }

        copies = null;
    }


    // God ( and its audio ) only exists in play mode : edit mode plays it as a preview , so testing there has sound too
    void PlaySound( AudioClip[] clips , float minPitch = .8f , float maxPitch = 1.2f )
    {
        if ( clips == null || clips.Length == 0 ) return;

        if ( Application.isPlaying ) {
            if ( God.instance != null && God.audio != null ) God.audio.Play( clips , 1 , Random.Range( minPitch , maxPitch ) );
            return;
        }

#if UNITY_EDITOR
        PreviewClip( clips[Random.Range( 0 , clips.Length )] );
#endif
    }

#if UNITY_EDITOR
    static void PreviewClip( AudioClip clip )
    {
        if ( clip == null ) return;
        var util = typeof( UnityEditor.AudioImporter ).Assembly.GetType( "UnityEditor.AudioUtil" );
        var play = util?.GetMethod( "PlayPreviewClip" , System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public ,
                                    null , new[] { typeof( AudioClip ) , typeof( int ) , typeof( bool ) } , null );
        play?.Invoke( null , new object[] { clip , 0 , false } );
    }
#endif


    // ------------------------------------------------------------------ laser curves

    /*
     * One straight 2 point curve along each laser , built by a ConnectWithMagicCurves ( its prefab copied in , drawn
     * by the optimized renderer , Keep Shape so it never re-shapes itself ) . From here its two points are put on the
     * ring and the end of the laser as it goes , and it's only on while the laser is
     */
    public void MakeLaserCurves()
    {
        if ( laserCurvePrefab == null ) return;

        if ( laserCurves != null ) {
            foreach ( var old in laserCurves ) {
                if ( old == null ) continue;
#if UNITY_EDITOR
                if ( !Application.isPlaying ) { UnityEditor.Undo.DestroyObjectImmediate( old.gameObject ); continue; }
#endif
                Destroy( old.gameObject );
            }
        }

#if UNITY_EDITOR
        if ( !Application.isPlaying ) UnityEditor.Undo.RecordObject( this , "Make Laser Curves" );
#endif
        laserCurves = new ConnectWithMagicCurves[objectsToConnect.Length];
        laserCurveColors = null;
        laserCurveAmounts = null;

        for ( int i = 0; i < objectsToConnect.Length; i++ ) {
            if ( objectsToConnect[i] == null || connectionPoints[i] == null ) continue;

            var go = new GameObject( "Laser Curve " + i );
            go.transform.SetParent( transform , false );
#if UNITY_EDITOR
            if ( !Application.isPlaying ) UnityEditor.Undo.RegisterCreatedObjectUndo( go , "Make Laser Curves" );
#endif
            var c = go.AddComponent<ConnectWithMagicCurves>();
            c.pointA = objectsToConnect[i].transform;
            c.pointB = connectionPoints[i].transform;
            c.curvePrefab = laserCurvePrefab;
            c.count = 1;
            c.pointsPerCurve = LaserCurveT.Length;
            c.spread = 0;
            c.spreadRandomness = 0;
            c.twist = 0;
            c.forwardOffsetMultiplier = 0;
            c.noiseAmount = 0;
            c.noiseSpeed = 0;
            c.width = laserCurveWidth;
            c.optimizedRenderer = true;
            c.optimizedMaterial = laserCurveMaterial;
            c.optimizedRadius = laserCurveRadius;
            c.GenerateNow();
            c.keepShape = true; // ( never re-shapes itself )
            laserCurves[i] = c;

            // shaped once , here : the whole way from the ring to where the laser lands ( the laser going in only fades it )
            if ( c.curves.Count > 0 && c.curves[0] != null ) ShapeLaserCurve( c.curves[0] , objectsToConnect[i].transform.position , RingPoint( i ) );
        }

        UpdateLaserCurves();
#if UNITY_EDITOR
        if ( !Application.isPlaying ) UnityEditor.EditorUtility.SetDirty( this );
#endif
    }

    // the laser curves' points : along the laser , width 0 at the ends , Laser Curve Width between
    static readonly float[] LaserCurveT = { 0 , .15f , .85f , 1 };
    Color[] laserCurveColors; // ( what each was last coloured : again only when its laser's colour changes )
    float[] laserCurveAmounts;

    // straight from a to b , every point facing along it ( the same up for all , so it's shaded evenly the whole way )
    void ShapeLaserCurve( Curve curve , Vector3 a , Vector3 b )
    {
        Vector3 d = b - a;
        Vector3 f = d.normalized;
        Vector3 up = Mathf.Abs( Vector3.Dot( f , transform.up ) ) > .99f ? transform.forward : transform.up;
        Quaternion rot = Quaternion.LookRotation( f , up );
        int n = LaserCurveT.Length;

        curve.positions ??= new List<Vector3>();
        curve.rotations ??= new List<Quaternion>();
        curve.powers ??= new List<Vector3>();
        curve.positions.Clear();
        curve.rotations.Clear();
        curve.powers.Clear();

        for ( int k = 0; k < n; k++ ) {
            float t = LaserCurveT[k];
            float toNext = ( LaserCurveT[Mathf.Min( k + 1 , n - 1 )] - t ) * d.magnitude / 3;
            float toPrev = ( t - LaserCurveT[Mathf.Max( k - 1 , 0 )] ) * d.magnitude / 3;
            curve.positions.Add( a + d * t );
            curve.rotations.Add( rot );
            curve.powers.Add( new Vector3( toNext , toPrev , k == 0 || k == n - 1 ? 0 : laserCurveWidth ) );
        }

        curve.closed = false;
        curve.FullBake();
    }

    // the laser's colour on the curve's renderer ( the optimized renderer draws with its property block )
    // its colour ( Takes Color ) on its renderer , and how far it's drawn in ( the laser's progress ) through its
    // CurveMaterialController's Amount ( one added , started from the material's own look , if it hasn't one )
    void SetLaserCurveBlock( Curve curve , Color color , float amount )
    {
        var r = curve.GetComponent<MeshRenderer>();
        if ( r == null ) {
            // ( none : one switched off just to hold the look , the optimized renderer reads its block )
            r = curve.gameObject.AddComponent<MeshRenderer>();
            r.enabled = false;
        }

        if ( laserCurveTakesColor ) {
            if ( particleBlock == null ) particleBlock = new MaterialPropertyBlock();
            r.GetPropertyBlock( particleBlock );
            particleBlock.SetColor( "_Color" , color );
            particleBlock.SetColor( "_TintColor" , color );
            r.SetPropertyBlock( particleBlock );
        }

        var controller = curve.GetComponent<CurveMaterialController>();
        if ( controller == null ) {
            controller = curve.gameObject.AddComponent<CurveMaterialController>();
            var mat = laserCurveMaterial != null ? laserCurveMaterial : r.sharedMaterial;
            if ( mat != null ) {
                if ( mat.HasProperty( "_Saturation" ) ) controller.saturation = mat.GetFloat( "_Saturation" );
                if ( mat.HasProperty( "_Lightness" ) ) controller.lightness = mat.GetFloat( "_Lightness" );
                if ( mat.HasProperty( "_Hue" ) ) controller.hue = mat.GetFloat( "_Hue" );
            }
        }

        controller.StopAllCoroutines(); // ( its own Lerp On / Off would fight the laser )
        controller.fadeFromOtherEnd = false;
        controller.amount = amount;
    }

    // made once ( Make Laser Curves ) : here only faded in / out with its laser ( Amount = how far the laser's got ) ,
    // and coloured like it
    void UpdateLaserCurves()
    {
        if ( laserCurves == null || objectsToConnect == null ) return;
        EnsureArrays();

        if ( laserCurveColors == null || laserCurveColors.Length != laserCurves.Length ) {
            laserCurveColors = new Color[laserCurves.Length];
            laserCurveAmounts = new float[laserCurves.Length];
            for ( int i = 0; i < laserCurveAmounts.Length; i++ ) laserCurveAmounts[i] = -1;
        }

        for ( int i = 0; i < laserCurves.Length && i < objectsToConnect.Length; i++ ) {
            var c = laserCurves[i];
            if ( lines[i] != null && lines[i].forceRenderingOff != hideLaserLines ) lines[i].forceRenderingOff = hideLaserLines;
            if ( c == null || lines[i] == null ) continue;

            // always on , hidden at 0 : switching it off and on rebuilt it all ( its renderer , curves on curve ) , a hitch
            float amount = lines[i].enabled ? progress[i] * progress[i] : 0; // ( the laser's ease )
            if ( !c.gameObject.activeSelf ) c.gameObject.SetActive( true );
            if ( c.curves.Count == 0 || c.curves[0] == null ) continue;

            Color color = Color.Lerp( lines[i].startColor , lines[i].endColor , .5f );
            if ( laserCurveColors[i] == color && laserCurveAmounts[i] == amount ) continue;

            laserCurveColors[i] = color;
            laserCurveAmounts[i] = amount;
            SetLaserCurveBlock( c.curves[0] , color , amount );
        }
    }


#if UNITY_EDITOR
    double lastEditorTime;

    // edit mode : the Game view's camera taken while a line connects , put back after ( and for a save )
    Camera     editCam;
    Vector3    editCamFromPosition;
    Quaternion editCamFromRotation;
    float      editCamFromFOV;
    Transform  editLook;
    Transform  editSpot;
    UnityEditor.SceneView editView;            // the Scene view taken too ( put back after )
    Vector3    editViewPivot;
    Quaternion editViewRotation;
    float      editViewSize;
    Transform  editViewAlign;                   // ( a hidden stand in it lines up with )
    double     editCamUntil;
    double     editCamStart; // ( Camera Delay after it was hit )

    void EditCameraTick( double now )
    {
        Transform spot = editSpot;
        if ( editLook == null || spot == null || now > editCamUntil ) {
            PutBackEditCamera();
            return;
        }

        if ( now < editCamStart ) return;

        if ( editCam == null ) {
            editCam = Camera.main != null ? Camera.main : FindObjectOfType<Camera>();
            if ( editCam == null ) return;
            editCamFromPosition = editCam.transform.position;
            editCamFromRotation = editCam.transform.rotation;
            editCamFromFOV = editCam.fieldOfView;
        }

        editCam.transform.position = spot.position;
        if ( cameraLook == CameraLook.ItsFacing ) editCam.transform.rotation = spot.rotation;
        else editCam.transform.LookAt( editLook.position );
        editCam.fieldOfView = cameraFOV;

        // the Scene view looks through it too
        if ( editView == null ) {
            editView = UnityEditor.SceneView.lastActiveSceneView;
            if ( editView != null ) {
                editViewPivot = editView.pivot;
                editViewRotation = editView.rotation;
                editViewSize = editView.size;
            }
        }
        if ( editView != null ) {
            if ( editViewAlign == null ) {
                editViewAlign = new GameObject( "( Connect To Center view )" ) { hideFlags = HideFlags.HideAndDontSave }.transform;
            }
            editViewAlign.SetPositionAndRotation( editCam.transform.position , editCam.transform.rotation );
            editView.AlignViewToObject( editViewAlign );
        }

        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    void PutBackEditCamera()
    {
        editLook = null;

        if ( editView != null ) {
            editView.LookAtDirect( editViewPivot , editViewRotation , editViewSize );
            editView = null;
        }
        if ( editViewAlign != null ) {
            DestroyImmediate( editViewAlign.gameObject );
            editViewAlign = null;
        }

        if ( editCam == null ) return;

        editCam.transform.SetPositionAndRotation( editCamFromPosition , editCamFromRotation );
        editCam.fieldOfView = editCamFromFOV;
        editCam = null;
        UnityEditor.SceneManagement.EditorSceneManager.sceneSaving -= PutBackForSave;
        UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
    }

    void PutBackForSave( UnityEngine.SceneManagement.Scene scene , string path ) => PutBackEditCamera();

    // edit mode particles only move when simulated : on , a tick at a time , till they've all gone
    readonly List<ParticleSystem> editParticles = new();

    void TickEditParticles( float dt )
    {
        for ( int i = editParticles.Count - 1; i >= 0; i-- ) {
            var ps = editParticles[i];
            if ( ps == null || !ps.IsAlive( true ) ) {
                editParticles.RemoveAt( i );
                continue;
            }
            ps.Simulate( dt , true , false , false );
        }

        if ( editParticles.Count > 0 ) UnityEditorInternal.InternalEditorUtility.RepaintAllViews(); // ( the Game view too )
    }

    void EditorTick()
    {
        if ( Application.isPlaying || this == null ) {
            return;
        }

        double now = UnityEditor.EditorApplication.timeSinceStartup;
        float dt = Mathf.Min( (float)( now - lastEditorTime ) , .1f );
        lastEditorTime = now;

        EditCameraTick( now );
        TickEditParticles( dt );

        if ( !AnythingAnimating() ) {
            return;
        }

        Tick( dt );

        // the crysplosions animate in their own Update, which edit mode only runs when asked
        UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
        UnityEditor.SceneView.RepaintAll();
    }
#endif

    void WakeEditor()
    {
#if UNITY_EDITOR
        if ( !Application.isPlaying ) {
            lastEditorTime = UnityEditor.EditorApplication.timeSinceStartup;
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
        }
#endif
    }
}
