using UnityEditor;
using UnityEngine;
using WrenUtils;

/*

    Bird Island > Race > Race Builder

    Build a Race in edit mode.

        New Race          -> makes an empty Race where the Scene view is looking ( with its effects )
        Add Ring          -> drops a ring in front of the Scene view camera , facing where it looks
        the ring list     -> select / move up / move down / delete , in race order
        Add Race Effects  -> what the old races had , copied from Race 1 : the torus on the next ring ,
                             the particle stream along the path . And a Leaderboard text past the finish ,
                             looked at when you finish ( its PauseAndLookAt : distance , sway , ... )
        Fake Scores       -> some made up scores to fill the leaderboard
        Edit Path         -> drag a ring's handles in the Scene view to bend the path : the ring turns to face
                             along it ( so it's always smooth through it ) , and that side gets its length
        Reset Lengths     -> every handle back to a third of the way to the next ring
        Points            -> Make Points From Rings ( the path as it is , a point between each too ) or Points From Flight ( every Spacing
                             meters along it , the rings onto the nearest ) , then in the Scene view , like Magic Curve :
                                 click a point to make it active + drag it , Backspace deletes it ( and its ring ) ,
                                 the active one : discs turn it , handles in front / behind for its lengths ,
                                 the yellow one to the side for its scale ( its ring's size ) ,
                                 double click a tiny dot between points for a new point there
                             and here : Move Close Points ( drags the ones within Radius too ) , Smooth ,
                             Delete Point ( the curve kept as close as it can ) , Auto Handles , Place / Remove Ring
                             on the active point , Clear Points . Rings sit on their points , facing along the path
        While editing the path the Scene view's other gizmos are off , the race drawn here instead
        Record Flight     -> ( playing ) records where you fly and when , till Stop ( or leaving play mode ) . Saved
                             as "<race> Flight.asset" beside the scene , and set as the Race's Flight once you're
                             back in edit mode . A Timed race takes how long you took between its rings from it ,
                             whenever the rings are placed ( fly the whole thing first , put rings on it after )
        Make Activity     -> the race becomes an Activity ( under Extras ) : its area , crystals for finishing by time
                             tiers off the recorded flight ( any finish / 1.5x / 1.15x its time ) , no slides ( add any
                             you want on it , and a Crystal Drop for the crystals to go to )
        Add Time Pickup   -> ( Timed ) a RaceTimePickup under Extras in front of the Scene view camera , a sphere to
                             start ( put what it looks like under it ) : flying by it adds its seconds

    Select a Race ( or one of its rings ) and the window picks it up.
    The path is drawn by Race's gizmos.

*/
public class RaceBuilderWindow : EditorWindow
{
    const string RingPrefabPath = "Assets/Prefabs/Moments/Ring.prefab";
    const string OldRacePath = "Assets/Prefabs/Activities/Race 1.prefab";
    const string DistanceKey = "BeABird.RaceBuilder.Distance";
    const string EditPathKey = "BeABird.RaceBuilder.EditPath";

    Race race;
    float distance;
    bool editPath;
    Vector2 scroll;


    [MenuItem( "Bird Island/Race/Race Builder" )]
    public static void Open()
    {
        GetWindow<RaceBuilderWindow>( "Race Builder" ).Show();
    }


    void OnEnable()
    {
        distance = EditorPrefs.GetFloat( DistanceKey , 60 );
        editPath = EditorPrefs.GetBool( EditPathKey , true );
        moveClose = EditorPrefs.GetBool( MoveCloseKey , false );
        closeRadius = EditorPrefs.GetFloat( RadiusKey , 100 );
        smoothAmount = EditorPrefs.GetFloat( SmoothKey , .5f );
        flightSpacing = EditorPrefs.GetFloat( SpacingKey , 40 );
        SceneView.duringSceneGui += OnSceneGUI;
        OnSelectionChange();
    }


    void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
        HideGizmos( false );
    }


    // each ring's handles ( in behind it , out in front ) , in a line through it , dragged to bend the path
    void OnSceneGUI( SceneView view )
    {
        bool editing = race != null && editPath && !Application.isPlaying;
        HideGizmos( editing );
        if ( !editing ) return;

        if ( Event.current.type == EventType.Repaint ) DrawRace();

        if ( race.HasKnots ) {
            KnotsSceneGUI();
            return;
        }

        race.GatherRings();
        var rings = race.rings;
        for ( int i = 0; i < rings.Count; i++ ) {
            Transform ring = rings[i];
            Vector3 handleIn = ring.position;
            Vector3 handleOut = ring.position;
            if ( i > 0 ) race.Controls( i - 1 , out _ , out handleIn );
            if ( i < rings.Count - 1 ) race.Controls( i , out handleOut , out _ );

            Handles.color = Color.cyan;
            Handles.DrawDottedLine( handleIn , handleOut , 4 );

            if ( i > 0 ) Handle( ring , handleIn , false );
            if ( i < rings.Count - 1 ) Handle( ring , handleOut , true );
        }
    }


    /*
        Recording a flight : sampled every Sample Time of game time ( so slow motion records slow ) while playing .
        Play mode changes are thrown away , so the asset's made then , and given to the Race after
    */
    const float SampleTime = .1f;
    const string PendingRaceKey = "BeABird.RaceBuilder.PendingRace";
    const string PendingFlightKey = "BeABird.RaceBuilder.PendingFlight";

    static RaceFlight recording;
    static string recordingFor; // ( the race's save ID )
    static string recordingName;
    static float recordStart, lastSample;


    static void StartRecording( Race r )
    {
        recording = CreateInstance<RaceFlight>();
        recordingFor = r.saveID;
        recordingName = r.name;
        recordStart = Time.time;
        lastSample = -1;
        EditorApplication.update += Sample;
        Debug.Log( "[Race Builder] recording a flight for " + r.name );
    }


    static void Sample()
    {
        if ( recording == null || !Application.isPlaying || God.wren == null ) return;
        if ( lastSample >= 0 && Time.time - lastSample < SampleTime ) return;

        lastSample = Time.time;
        recording.points.Add( God.wren.transform.position );
        recording.times.Add( Time.time - recordStart );
    }


    static void StopRecording()
    {
        EditorApplication.update -= Sample;
        if ( recording == null ) return;

        if ( recording.points.Count < 2 ) {
            Debug.LogWarning( "[Race Builder] flight too short , not saved" );
            recording = null;
            return;
        }

        string scenePath = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        string folder = string.IsNullOrEmpty( scenePath ) ? "Assets" : System.IO.Path.GetDirectoryName( scenePath ).Replace( '\\' , '/' );
        string path = AssetDatabase.GenerateUniqueAssetPath( folder + "/" + recordingName + " Flight.asset" );
        AssetDatabase.CreateAsset( recording , path );
        AssetDatabase.SaveAssets();

        SessionState.SetString( PendingRaceKey , recordingFor );
        SessionState.SetString( PendingFlightKey , path );
        Debug.Log( $"[Race Builder] flight saved , {recording.times[recording.times.Count - 1]:0.0}s : {path} ( set on the race back in edit mode )" , recording );
        recording = null;
    }


    [InitializeOnLoadMethod]
    static void WatchPlayMode()
    {
        EditorApplication.playModeStateChanged += state => {
            if ( state == PlayModeStateChange.ExitingPlayMode ) StopRecording();
            if ( state == PlayModeStateChange.EnteredEditMode ) GivePendingFlight();
        };
    }


    static void GivePendingFlight()
    {
        string id = SessionState.GetString( PendingRaceKey , "" );
        string path = SessionState.GetString( PendingFlightKey , "" );
        SessionState.EraseString( PendingRaceKey );
        SessionState.EraseString( PendingFlightKey );
        if ( id == "" || path == "" ) return;

        var flight = AssetDatabase.LoadAssetAtPath<RaceFlight>( path );
        foreach ( var r in Object.FindObjectsOfType<Race>( true ) ) {
            if ( r.saveID != id || flight == null ) continue;
            Undo.RecordObject( r , "Record Flight" );
            r.flight = flight;
            EditorUtility.SetDirty( r );
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty( r.gameObject.scene );
            Debug.Log( "[Race Builder] " + r.name + "'s Flight set : " + path , r );
        }
    }


    /*
        Points , like Magic Curve's : click one to make it the active one ( and drag it ) , Backspace deletes it .
        The active one has discs to turn it ( it then faces where it's turned , not smooth by itself , Auto
        Handles puts it back ) , handles in front / behind for how far the curve keeps going its way , and one to
        the side for its scale ( its ring's size ) . The tiny dots between points : double click for a new point
    */
    const string MoveCloseKey = "BeABird.RaceBuilder.MoveClose";
    const string RadiusKey = "BeABird.RaceBuilder.Radius";
    const string SmoothKey = "BeABird.RaceBuilder.Smooth";
    const string SpacingKey = "BeABird.RaceBuilder.Spacing";

    int active = -1;
    bool moveClose;
    float closeRadius, smoothAmount, flightSpacing;


    void KnotsSceneGUI()
    {
        var knots = race.knots;
        if ( active >= knots.Count ) active = -1;
        Event e = Event.current;

        // a click on a point : it's the active one ( the event's left for its handle , so the same click drags it )
        if ( e.type == EventType.MouseDown && e.button == 0 && !e.alt ) {
            int hit = NearestOnScreen( knots.Count , k => race.KnotPosition( k ) , e.mousePosition );
            if ( hit >= 0 && hit != active ) {
                active = hit;
                Repaint();
            }

            // a double click on a tiny dot between points : a new point there
            int mid = hit < 0 && e.clickCount == 2 ? NearestOnScreen( knots.Count - 1 , s => race.KnotPoint( s , .5f ) , e.mousePosition ) : -1;
            if ( mid >= 0 ) {
                Record( "Add Point" );
                active = race.InsertKnot( mid );
                Changed();
                e.Use();
            }
        }

        // Backspace / Delete : the active point gone ( its ring too )
        if ( e.type == EventType.KeyDown && e.keyCode == KeyCode.Backspace && active >= 0 ) {
            DeletePoint( active );
            e.Use();
        }

        // ( Delete is Unity's delete command : taken here , so it doesn't delete the selected object too )
        bool deleteCommand = ( e.type == EventType.ValidateCommand || e.type == EventType.ExecuteCommand ) &&
                             ( e.commandName == "SoftDelete" || e.commandName == "Delete" );
        if ( deleteCommand && active >= 0 ) {
            if ( e.type == EventType.ExecuteCommand ) DeletePoint( active );
            e.Use();
        }

        for ( int k = 0; k < knots.Count; k++ ) {
            Vector3 p = race.KnotPosition( k );
            float size = HandleUtility.GetHandleSize( p );
            int ring = knots[k].ring != null ? race.rings.IndexOf( knots[k].ring ) : -1;

            // colored by how far along , like the arrows ( the rings' own colors are on their circles )
            Handles.color = k == active ? Color.cyan : Color.HSVToRGB( (float)k / ( knots.Count - 1 ) , .7f , 1 );

            EditorGUI.BeginChangeCheck();
            Vector3 moved = Handles.FreeMoveHandle( p , size * ( k == active ? .14f : ring >= 0 ? .1f : .07f ) , Vector3.zero ,
                                                    k == active ? Handles.CircleHandleCap : Handles.SphereHandleCap );
            if ( EditorGUI.EndChangeCheck() ) {
                Record( "Move Point" );
                race.MoveKnot( k , moved , moveClose ? closeRadius : 0 );
                Changed();
            }

            if ( k == active ) KnotHandles( k , p );
        }

        // the midpoints , double click for a new point
        if ( e.type == EventType.Repaint ) {
            Handles.color = new Color( 1 , 1 , 1 , .5f );
            for ( int s = 0; s < knots.Count - 1; s++ ) {
                Vector3 m = race.KnotPoint( s , .5f );
                Handles.DotHandleCap( 0 , m , Quaternion.identity , HandleUtility.GetHandleSize( m ) * .025f , EventType.Repaint );
            }
        }

        // how far Move Close Points reaches
        if ( moveClose && active >= 0 ) {
            Handles.color = new Color( 0 , 1 , 1 , .25f );
            Vector3 p = race.KnotPosition( active );
            Handles.DrawWireDisc( p , SceneView.currentDrawingSceneView.camera.transform.forward , closeRadius );
        }
    }


    // the active point's handles , like Magic Curve's : discs to turn it , lengths in front / behind , scale to the side
    void KnotHandles( int k , Vector3 p )
    {
        Quaternion rot = race.KnotRotation( k );
        Vector3 forward = rot * Vector3.forward, right = rot * Vector3.right, up = rot * Vector3.up;
        float size = HandleUtility.GetHandleSize( p );

        // turning : a disc round each of its axes
        Vector3[] axes = { up , right , forward };
        Color[] colors = { Color.green , Color.red , Color.blue };
        for ( int a = 0; a < 3; a++ ) {
            Handles.color = colors[a];
            EditorGUI.BeginChangeCheck();
            Quaternion turned = Handles.Disc( rot , p , axes[a] , size * .6f , false , 0 );
            if ( EditorGUI.EndChangeCheck() ) {
                Record( "Turn Point" );
                race.SetKnotRotation( k , turned );
                Changed();
                return;
            }
        }

        // lengths : how far the curve keeps going its way , in front ( out ) and behind ( in ) , dragged along it
        Handles.color = Color.cyan;
        for ( int side = 0; side < 2; side++ ) {
            bool isOut = side == 1;
            if ( isOut ? k == race.knots.Count - 1 : k == 0 ) continue;
            Vector3 way = isOut ? forward : -forward;
            Vector3 h = p + way * race.KnotLength( k , isOut );
            Handles.DrawDottedLine( p , h , 4 );
            EditorGUI.BeginChangeCheck();
            Vector3 moved = Handles.FreeMoveHandle( h , HandleUtility.GetHandleSize( h ) * .08f , Vector3.zero , Handles.SphereHandleCap );
            if ( EditorGUI.EndChangeCheck() ) {
                Record( "Point Length" );
                float length = Mathf.Max( Vector3.Dot( moved - p , way ) , .1f );
                if ( isOut ) race.knots[k].outLength = length;
                else race.knots[k].inLength = length;
                Changed();
            }
        }

        // scale : out to the side , as far as its ring's edge
        Handles.color = Color.yellow;
        float edge = race.radius * race.RingBaseScale.x;
        Vector3 s = p + right * edge * race.KnotScale( k );
        Handles.DrawLine( p , s );
        EditorGUI.BeginChangeCheck();
        Vector3 scaled = Handles.FreeMoveHandle( s , HandleUtility.GetHandleSize( s ) * .08f , Vector3.zero , Handles.CubeHandleCap );
        if ( EditorGUI.EndChangeCheck() ) {
            Record( "Scale Point" );
            race.knots[k].scale = Mathf.Max( Vector3.Dot( scaled - p , right ) / edge , .05f );
            Changed();
        }
        if ( race.knots[k].ring == null ) Handles.DrawWireDisc( p , forward , edge * race.KnotScale( k ) );
    }


    // a point gone , its ring too , the curve kept as close as it can
    void DeletePoint( int k )
    {
        if ( race.knots.Count <= 2 ) return;
        Record( "Delete Point" );
        Transform ring = race.knots[k].ring;
        race.knots[k].ring = null;
        race.DeleteKnot( k );
        if ( ring != null ) Undo.DestroyObjectImmediate( ring.gameObject );
        active = -1;
        Changed();
    }


    // while editing the path the Scene view's gizmos are off ( just the race , drawn here ) , back on after
    static bool gizmosWere;
    static SceneView gizmosOff;

    void HideGizmos( bool hide )
    {
        var view = SceneView.lastActiveSceneView;
        if ( hide && gizmosOff == null && view != null ) {
            gizmosOff = view;
            gizmosWere = view.drawGizmos;
            view.drawGizmos = false;
        } else if ( !hide && gizmosOff != null ) {
            gizmosOff.drawGizmos = gizmosWere;
            gizmosOff = null;
        }
    }


    // the race , as its gizmos would : the path white , the rings by role , the area round the start
    void DrawRace()
    {
        race.GatherRings();
        var rings = race.rings;
        if ( rings.Contains( null ) ) return;

        for ( int s = 0; s < race.Segments; s++ ) {
            Handles.color = Color.white;
            var line = new Vector3[21];
            for ( int j = 0; j <= 20; j++ ) line[j] = race.SegmentPoint( s , j / 20f );
            Handles.DrawPolyLine( line );

            // which way it goes : an arrow in the middle of each piece
            Vector3 m = race.SegmentPoint( s , .5f ), ahead = race.SegmentPoint( s , .55f ) - m;
            if ( ahead.sqrMagnitude > 0 ) {
                Handles.color = Color.HSVToRGB( ( s + .5f ) / race.Segments , .7f , 1 ); // ( colored by how far along )
                Handles.ConeHandleCap( 0 , m , Quaternion.LookRotation( ahead ) , HandleUtility.GetHandleSize( m ) * .12f , EventType.Repaint );
            }
        }

        // the path's ends ( with points )
        if ( race.HasKnots ) {
            Handles.Label( race.KnotPosition( 0 ) , "  path start" );
            Handles.Label( race.KnotPosition( race.knots.Count - 1 ) , "  path end" );
        }

        for ( int i = 0; i < rings.Count; i++ ) {
            Transform r = rings[i];
            Handles.color = i == 0 ? Color.green : i == rings.Count - 1 ? Color.red : Color.yellow;
            Handles.DrawWireDisc( r.position , r.forward , race.radius * r.lossyScale.x );
            Handles.Label( r.position , i == 0 ? "Start" : i == rings.Count - 1 ? "Finish" : i.ToString() );
        }

        if ( race.flight != null && race.flight.points.Count > 1 ) {
            Handles.color = new Color( 1 , .5f , 0 , .6f );
            Handles.DrawPolyLine( race.flight.points.ToArray() );
            Handles.Label( race.flight.points[0] , "  flight start" );
            Handles.Label( race.flight.points[race.flight.points.Count - 1] , "  flight end" );
        }
    }


    // which of count things ( at where(i) ) is under the mouse , -1 none
    static int NearestOnScreen( int count , System.Func<int , Vector3> where , Vector2 mouse )
    {
        int best = -1;
        float bestD = 12; // pixels
        for ( int i = 0; i < count; i++ ) {
            float d = ( HandleUtility.WorldToGUIPoint( where( i ) ) - mouse ).magnitude;
            if ( d < bestD ) {
                bestD = d;
                best = i;
            }
        }
        return best;
    }


    // the race and its rings , for undo ( the rings move with the points )
    void Record( string what )
    {
        var objects = new System.Collections.Generic.List<Object> { race };
        foreach ( var k in race.knots ) {
            if ( k.ring != null ) objects.Add( k.ring );
        }
        Undo.RecordObjects( objects.ToArray() , what );
    }


    void Changed()
    {
        race.PlaceRings();
        race.GatherRings();
        EditorUtility.SetDirty( race );
        SceneView.RepaintAll();
        Repaint();
    }


    // the window's points section
    void KnotsGUI()
    {
        if ( !race.HasKnots ) {
            using ( new EditorGUILayout.HorizontalScope() ) {
                if ( GUILayout.Button( new GUIContent( "Make Points From Rings" , "A point on each ring , keeping the path as it is , and one between each ( to put rings on )" ) ) ) {
                    Record( "Make Points" );
                    race.MakeKnotsFromRings();
                    for ( int s = race.knots.Count - 2; s >= 0; s-- ) race.InsertKnot( s ); // ( from the end : the indices ahead don't move )
                    Changed();
                }
                using ( new EditorGUI.DisabledScope( race.flight == null ) ) {
                    if ( GUILayout.Button( new GUIContent( "Points From Flight" , "Points along the recorded flight every Spacing meters , the rings onto the nearest" ) ) ) {
                        Record( "Points From Flight" );
                        race.MakeKnotsFromFlight( flightSpacing );
                        Changed();
                    }
                }
            }
            EditorGUI.BeginChangeCheck();
            flightSpacing = EditorGUILayout.FloatField( new GUIContent( "Spacing" , "Meters between points made from the flight" ) , flightSpacing );
            if ( EditorGUI.EndChangeCheck() ) EditorPrefs.SetFloat( SpacingKey , flightSpacing );
            return;
        }

        var knots = race.knots;
        if ( active >= knots.Count ) active = -1;
        EditorGUILayout.LabelField( "Points" , knots.Count + ( active >= 0 ? $"   ( active : {active}{( knots[active].ring != null ? " , has a ring" : "" )} )" : "   ( double click one )" ) );

        EditorGUI.BeginChangeCheck();
        using ( new EditorGUILayout.HorizontalScope() ) {
            moveClose = GUILayout.Toggle( moveClose , new GUIContent( "Move Close Points" , "Dragging a point drags the ones within Radius too , less the farther they are" ) , "Button" );
            closeRadius = EditorGUILayout.FloatField( "Radius" , closeRadius );
        }
        using ( new EditorGUILayout.HorizontalScope() ) {
            if ( GUILayout.Button( new GUIContent( "Smooth" , "Each point toward between its neighbors : round the active point ( within Radius ) , or all of them with none active" ) , GUILayout.Width( 80 ) ) ) {
                Record( "Smooth Points" );
                race.SmoothKnots( active , closeRadius , smoothAmount );
                Changed();
            }
            smoothAmount = EditorGUILayout.Slider( smoothAmount , 0 , 1 );
        }
        if ( EditorGUI.EndChangeCheck() ) {
            EditorPrefs.SetBool( MoveCloseKey , moveClose );
            EditorPrefs.SetFloat( RadiusKey , closeRadius );
            EditorPrefs.SetFloat( SmoothKey , smoothAmount );
            SceneView.RepaintAll();
        }

        using ( new EditorGUI.DisabledScope( active < 0 ) )
        using ( new EditorGUILayout.HorizontalScope() ) {
            bool hasRing = active >= 0 && knots[active].ring != null;
            using ( new EditorGUI.DisabledScope( knots.Count <= 2 ) ) {
                if ( GUILayout.Button( new GUIContent( "Delete Point" , "( Backspace ) Gone , its ring too , and the points either side nudged to keep the curve as it was" ) ) ) {
                    DeletePoint( active );
                    GUIUtility.ExitGUI();
                }
            }
            if ( GUILayout.Button( new GUIContent( "Auto Handles" , "Smooth through its neighbors again" ) ) ) {
                Record( "Auto Handles" );
                race.AutoKnot( active );
                Changed();
            }
            if ( !hasRing ) {
                using ( new EditorGUI.DisabledScope( race.ringPrefab == null ) ) {
                    if ( GUILayout.Button( "Place Ring" ) ) PlaceRing( active );
                }
            } else if ( GUILayout.Button( "Remove Ring" ) ) {
                Record( "Remove Ring" );
                Transform ring = knots[active].ring;
                knots[active].ring = null;
                Undo.DestroyObjectImmediate( ring.gameObject );
                Changed();
                GUIUtility.ExitGUI();
            }
        }

        if ( GUILayout.Button( new GUIContent( "Clear Points" , "Back to ring to ring ( the rings stay where they are )" ) ) ) {
            Record( "Clear Points" );
            knots.Clear();
            active = -1;
            Changed();
        }
    }


    void PlaceRing( int k )
    {
        GameObject ring = (GameObject)PrefabUtility.InstantiatePrefab( race.ringPrefab , race.gameObject.scene );
        Undo.RegisterCreatedObjectUndo( ring , "Place Ring" );
        Undo.SetTransformParent( ring.transform , race.transform , "Place Ring" );
        ring.name = "Ring " + race.rings.Count;
        Record( "Place Ring" );
        race.knots[k].ring = ring.transform;
        Changed();
    }


    void Handle( Transform ring , Vector3 position , bool isOut )
    {
        EditorGUI.BeginChangeCheck();
        Vector3 moved = Handles.FreeMoveHandle( position , HandleUtility.GetHandleSize( position ) * .12f , Vector3.zero , Handles.SphereHandleCap );
        if ( EditorGUI.EndChangeCheck() ) {
            Undo.RecordObjects( new Object[] { race , ring } , "Bend Path" );
            race.SetHandle( ring , moved , isOut );
            EditorUtility.SetDirty( race );
        }
    }


    void OnSelectionChange()
    {
        if ( Selection.activeTransform != null ) {
            Race r = Selection.activeTransform.GetComponentInParent<Race>();
            if ( r != null ) race = r;
        }
        Repaint();
    }


    void OnHierarchyChange()
    {
        Repaint();
    }


    void OnGUI()
    {
        EditorGUILayout.Space();

        using ( new EditorGUILayout.HorizontalScope() ) {
            race = (Race)EditorGUILayout.ObjectField( "Race" , race , typeof( Race ) , true );
            if ( GUILayout.Button( "New Race" , GUILayout.Width( 80 ) ) ) NewRace();
        }

        if ( race == null ) {
            EditorGUILayout.HelpBox( "Pick a Race , select one in the scene , or make a new one." , MessageType.None );
            return;
        }

        EditorGUI.BeginChangeCheck();
        distance = EditorGUILayout.FloatField( new GUIContent( "Ring Distance" , "How far in front of the Scene view camera a new ring goes" ) , distance );
        if ( EditorGUI.EndChangeCheck() ) EditorPrefs.SetFloat( DistanceKey , distance );

        EditorGUILayout.Space();

        using ( new EditorGUI.DisabledScope( race.ringPrefab == null || SceneView.lastActiveSceneView == null ) ) {
            if ( GUILayout.Button( "Add Ring" , GUILayout.Height( 30 ) ) ) AddRing();
        }
        if ( race.ringPrefab == null ) {
            EditorGUILayout.HelpBox( "This Race has no Ring Prefab set." , MessageType.Warning );
        }

        // the flight : recorded while playing , for a Timed race's times
        using ( new EditorGUILayout.HorizontalScope() ) {
            using ( new EditorGUI.DisabledScope( !Application.isPlaying ) ) {
                var was = GUI.backgroundColor;
                if ( recording != null ) GUI.backgroundColor = new Color( 1 , .4f , .4f );
                if ( GUILayout.Button( recording != null ? $"Stop Recording ( {recording.points.Count} points )" : "Record Flight" ) ) {
                    if ( recording != null ) StopRecording();
                    else StartRecording( race );
                }
                GUI.backgroundColor = was;
            }
            using ( new EditorGUI.DisabledScope( race.flight == null || Application.isPlaying ) ) {
                if ( GUILayout.Button( "Clear Flight" , GUILayout.Width( 90 ) ) ) {
                    Undo.RecordObject( race , "Clear Flight" );
                    race.flight = null;
                }
            }
        }
        if ( race.flight != null && race.flight.times.Count > 0 ) {
            EditorGUILayout.LabelField( "Flight" , $"{race.flight.times[race.flight.times.Count - 1]:0.0}s , {race.flight.points.Count} points" );
        }
        if ( recording != null ) Repaint();

        using ( new EditorGUI.DisabledScope( race.kind != Race.Kind.Timed || race.extras == null || SceneView.lastActiveSceneView == null ) ) {
            if ( GUILayout.Button( new GUIContent( "Add Time Pickup" , "Timed : flying by it adds its seconds to the meter" ) ) ) AddTimePickup();
        }

        using ( new EditorGUILayout.HorizontalScope() ) {
            bool hasEffects = race.extras != null && race.activeRing != null && race.particles != null && race.leaderboard != null;
            using ( new EditorGUI.DisabledScope( hasEffects ) ) {
                if ( GUILayout.Button( "Add Race Effects" ) ) AddEffects( race );
            }
            using ( new EditorGUI.DisabledScope( race.leaderboard == null ) ) {
                if ( GUILayout.Button( "Fake Scores" ) ) {
                    Undo.RecordObjects( new Object[] { race , race.leaderboard } , "Fake Scores" );
                    race.FakeScores();
                }
                if ( GUILayout.Button( "Leaderboard" ) ) Selection.activeTransform = race.leaderboard.transform;
            }
        }

        using ( new EditorGUILayout.HorizontalScope() ) {
            using ( new EditorGUI.DisabledScope( race.activity != null || race.extras == null ) ) {
                if ( GUILayout.Button( new GUIContent( "Make Activity" , "The race as an Activity : its area , crystals for finishing by time tiers , optional slides" ) ) ) MakeActivity( race );
            }
            using ( new EditorGUI.DisabledScope( race.activity == null ) ) {
                if ( GUILayout.Button( "Activity" ) ) Selection.activeTransform = race.activity.transform;
            }
        }

        using ( new EditorGUILayout.HorizontalScope() ) {
            EditorGUI.BeginChangeCheck();
            editPath = GUILayout.Toggle( editPath , new GUIContent( "Edit Path" , "Drag the path's handles in the Scene view to bend it" ) , "Button" );
            if ( EditorGUI.EndChangeCheck() ) {
                EditorPrefs.SetBool( EditPathKey , editPath );
                SceneView.RepaintAll();
            }
            using ( new EditorGUI.DisabledScope( race.bends.Count == 0 || race.HasKnots ) ) {
                if ( GUILayout.Button( new GUIContent( "Reset Lengths" , "Every handle back to a third of the way to the next ring ( rings keep facing where they do )" ) ) ) {
                    Undo.RecordObject( race , "Reset Lengths" );
                    race.bends.Clear();
                    SceneView.RepaintAll();
                }
            }
        }

        KnotsGUI();

        EditorGUILayout.Space();

        race.GatherRings();
        var rings = race.rings;
        EditorGUILayout.LabelField( "Rings" , rings.Count.ToString() );

        scroll = EditorGUILayout.BeginScrollView( scroll );
        for ( int i = 0; i < rings.Count; i++ ) {
            Transform ring = rings[i];
            string label = i == 0 ? "Start" : i == rings.Count - 1 ? "Finish" : i.ToString();

            using ( new EditorGUILayout.HorizontalScope() ) {
                bool selected = Selection.activeTransform == ring;
                if ( GUILayout.Toggle( selected , label + "   " + ring.name , "Button" ) && !selected ) {
                    Selection.activeTransform = ring;
                    SceneView.lastActiveSceneView?.FrameSelected();
                }

                // ( with points , the order's along the path )
                using ( new EditorGUI.DisabledScope( i == 0 || race.HasKnots ) ) {
                    if ( GUILayout.Button( "▲" , GUILayout.Width( 24 ) ) ) Move( ring , rings[i - 1] );
                }
                using ( new EditorGUI.DisabledScope( i == rings.Count - 1 || race.HasKnots ) ) {
                    if ( GUILayout.Button( "▼" , GUILayout.Width( 24 ) ) ) Move( ring , rings[i + 1] );
                }
                if ( GUILayout.Button( "X" , GUILayout.Width( 24 ) ) ) {
                    Undo.DestroyObjectImmediate( ring.gameObject );
                    GUIUtility.ExitGUI();
                }
            }
        }
        EditorGUILayout.EndScrollView();
    }


    void NewRace()
    {
        GameObject go = new GameObject( "Race" );
        SceneView view = SceneView.lastActiveSceneView;
        if ( view != null ) go.transform.position = view.pivot;

        Race r = go.AddComponent<Race>();
        r.ringPrefab = AssetDatabase.LoadAssetAtPath<GameObject>( RingPrefabPath );

        Undo.RegisterCreatedObjectUndo( go , "New Race" );
        AddEffects( r );
        Selection.activeGameObject = go;
        race = r;
    }


    void AddRing()
    {
        Transform cam = SceneView.lastActiveSceneView.camera.transform;

        GameObject ring = (GameObject)PrefabUtility.InstantiatePrefab( race.ringPrefab , race.gameObject.scene );
        ring.transform.SetPositionAndRotation( cam.position + cam.forward * distance , Quaternion.LookRotation( cam.forward , Vector3.up ) );
        ring.name = "Ring " + race.rings.Count;

        Undo.RegisterCreatedObjectUndo( ring , "Add Ring" );
        Undo.SetTransformParent( ring.transform , race.transform , "Add Ring" );

        // with points : a new point on the end , with it on
        if ( race.HasKnots ) {
            Record( "Add Ring" );
            race.knots.Add( new Race.Knot { position = race.transform.InverseTransformPoint( ring.transform.position ) , ring = ring.transform } );
            Changed();
            return;
        }
        Selection.activeGameObject = ring;
    }


    // an Activity under Extras that the race drives : tiers from how long the recorded flight took start to finish
    public static Activity MakeActivity( Race r )
    {
        r.GatherRings();

        var go = new GameObject( "Activity" );
        go.transform.SetParent( r.extras , false );
        go.tag = "Activity";

        var a = go.AddComponent<Activity>();
        a.leavingAudioSource = go.AddComponent<AudioSource>();
        a.whileInLoopAudioSource = go.AddComponent<AudioSource>();
        foreach (var s in go.GetComponents<AudioSource>()) {
            s.playOnAwake = false;
            s.loop = true;
        }

        a.activityName = r.name;
        a.uniqueID = System.Guid.NewGuid().ToString(); // ( kept : its save goes under it )
        a.mainPointOfInterest = r.rings.Count > 0 ? r.rings[0] : r.transform;
        a.amountToComplete = 1;
        a.timeAllowedWhileExitedActivityArea = r.leaveTime;

        a.discoverSlides = new Slide[0];
        a.firstStartSlides = new Slide[0];
        a.reenterInfoAreaSlides = new Slide[0];
        a.completeSlides = new Slide[0];
        a.failureSlides = new Slide[0];
        a.restartSlides = new Slide[0];
        a.completedCantRedoSlides = new Slide[0];
        a.completedCanRedoSlides = new Slide[0];
        a.inActivityAreaObjects = new GameObject[0];
        a.doingActivityObjects = new GameObject[0];
        a.amountToCompleteTimesVisited = new float[0];

        // tiers by time : any finish , then faster than the recorded flight's time ( times 1.5 , 1.15 )
        float flown = 0;
        if ( r.rings.Count > 1 ) foreach (var t in r.RingTimes()) flown += t;
        a.tieredActivity = true;
        a.tierValues = new float[] { 100000 , flown * 1.5f , flown * 1.15f };
        a.crystalRewards = new int[] { 2 , 4 , 8 };
        a.tierCompleteText = new string[] { "Finished : {TTF}s" , "Fast : {TTF}s" , "Super Fast : {TTF}s" };

        Undo.RegisterCreatedObjectUndo( go , "Make Activity" );
        Undo.RecordObject( r , "Make Activity" );
        r.activity = a;
        EditorUtility.SetDirty( r );
        return a;
    }


    // in front of the Scene view camera , under Extras ( not a ring ) , a sphere to see it by
    void AddTimePickup()
    {
        Transform cam = SceneView.lastActiveSceneView.camera.transform;

        GameObject go = new GameObject( "Time Pickup" );
        go.transform.position = cam.position + cam.forward * distance;
        go.AddComponent<RaceTimePickup>();

        GameObject look = GameObject.CreatePrimitive( PrimitiveType.Sphere );
        DestroyImmediate( look.GetComponent<Collider>() );
        look.transform.SetParent( go.transform , false );
        look.transform.localScale = Vector3.one * 6;

        Undo.RegisterCreatedObjectUndo( go , "Add Time Pickup" );
        Undo.SetTransformParent( go.transform , race.extras , "Add Time Pickup" );
        Selection.activeGameObject = go;
    }


    // to where the other ring is ( Extras can sit between rings , so not just +-1 )
    void Move( Transform ring , Transform other )
    {
        Undo.SetSiblingIndex( ring , other.GetSiblingIndex() , "Move Ring" );
    }


    // what's missing of : Extras , the torus , the particles ( both from Race 1 ) , the leaderboard
    static void AddEffects( Race r )
    {
        Undo.RecordObject( r , "Add Race Effects" );

        GameObject oldRace = AssetDatabase.LoadAssetAtPath<GameObject>( OldRacePath );
        RingSet old = oldRace != null ? oldRace.GetComponentInChildren<RingSet>( true ) : null;
        if ( old == null ) Debug.LogWarning( "[Race Builder] No RingSet in " + OldRacePath + " : no torus or particles to copy" );

        if ( r.extras == null ) {
            r.extras = new GameObject( "Extras" ).transform;
            r.extras.SetParent( r.transform , false );
            Undo.RegisterCreatedObjectUndo( r.extras.gameObject , "Add Race Effects" );
        }

        if ( r.activeRing == null && old != null && old.ActiveRing != null ) {
            r.activeRing = Object.Instantiate( old.ActiveRing , r.extras );
            r.activeRing.name = "Active Ring";
            Undo.RegisterCreatedObjectUndo( r.activeRing , "Add Race Effects" );
        }

        if ( r.particles == null && old != null && old.particles != null ) {
            RingSetParticles from = old.particles;
            RingSetParticles p = Undo.AddComponent<RingSetParticles>( r.gameObject );
            p.count = from.count;
            p.setFromRace = from.setFromRace;
            p._ParticleSize = from._ParticleSize;
            p._StreamWidth = from._StreamWidth;
            p._StreamHeight = from._StreamHeight;
            p.shader = from.shader;
            p.particleMaterial = from.particleMaterial;
            p.leanRace = r;
            r.GatherRings();
            p.enabled = false; // ( again , now it has a race : its buffers get made )
            p.enabled = true;
            r.particles = p;
        }

        if ( r.leaderboard == null ) r.leaderboard = MakeLeaderboard( r );

        if ( r.scores.Count == 0 ) r.FakeScores();
    }


    // a text past the finish ring , facing back at you , and a PauseAndLookAt on it for the end
    static PauseAndLookAt MakeLeaderboard( Race r )
    {
        GameObject go = new GameObject( "Leaderboard" );
        go.transform.SetParent( r.extras , false );

        r.GatherRings();
        if ( r.rings.Count > 0 ) {
            Transform finish = r.rings[r.rings.Count - 1];
            go.transform.position = finish.position + finish.forward * 150;
            go.transform.rotation = Quaternion.LookRotation( finish.forward , Vector3.up );
        }

        var text = go.AddComponent<TMPro.TextMeshPro>();
        text.fontSize = 36;
        text.enableWordWrapping = false;
        text.alignment = TMPro.TextAlignmentOptions.Center;
        text.rectTransform.sizeDelta = new Vector2( 40 , 40 );

        var look = go.AddComponent<PauseAndLookAt>();
        look.target = go.transform;
        look.fromFront = true;
        look.distance = 60;
        look.motion = PauseAndLookAt.Motion.GentleOscillate;
        look.amount = 3;
        look.speed = .1f;
        look.startOnEnter = false;
        look.onlyOnce = false;
        look.hold = true;
        look.showText = true;
        look.textDisplay = text;

        Undo.RegisterCreatedObjectUndo( go , "Add Race Effects" );
        return look;
    }
}
