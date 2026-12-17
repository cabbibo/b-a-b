using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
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

        DrawDefaultInspector();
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

    public AudioClip[] connectionClips;
    public AudioClip[] disconnectionClips;

    public AudioClip onAllConnectedClip;
    public float     onAllConnectedVolume = 1f;
    public float     onAllConnectedPitch  = .3f;

    // public LineRendererPrefab linePrefab;
    // Start is called before the first frame update
    private void Start()
    {

       // print( "hello i am starting" );

        EnsureArrays();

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
#endif
    }

    // Update is called once per frame
    private static readonly PerfSampler s_perfUpdate = Perf.Sampler( "ConnectToCenter.Update" , "Crystals" );
    private void Update()
    {
        using var _perf = s_perfUpdate.Auto();
        if ( !Application.isPlaying ) {
            // in edit mode the crysplosions follow the ring and the objects as you move things
            PlaceAllCrysplosions();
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
    }


    public void OnConnectEnd( int id )
    {

        // Do something when the connection ends
        Debug.Log( "Connection ended." );
        connected[id] = true;

        FireCrysplosion( id );

        for ( int i = 0; i < connected.Length; i++ ) {
            if ( !connected[i] ) {
                return;
            }
        }

        print( "Connnnex" );

        allConnected = true;

        if ( Application.isPlaying && God.instance != null && God.audio != null ) {
            God.audio.Play( onAllConnectedClip , onAllConnectedPitch , onAllConnectedVolume );
        }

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

        return false;
    }


    // God (and its audio) only exists in play mode
    void PlaySound( AudioClip[] clips )
    {
        if ( Application.isPlaying && clips != null && clips.Length > 0 && God.instance != null && God.audio != null ) {
            God.audio.Play( clips , Random.Range( .8f , 1.2f ) );
        }
    }


#if UNITY_EDITOR
    double lastEditorTime;

    void EditorTick()
    {
        if ( Application.isPlaying || this == null ) {
            return;
        }

        double now = UnityEditor.EditorApplication.timeSinceStartup;
        float dt = Mathf.Min( (float)( now - lastEditorTime ) , .1f );
        lastEditorTime = now;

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
