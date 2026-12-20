using UnityEditor;
using UnityEngine;

/*

    Bird Island > Race Builder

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


    [MenuItem( "Bird Island/Race Builder" )]
    public static void Open()
    {
        GetWindow<RaceBuilderWindow>( "Race Builder" ).Show();
    }


    void OnEnable()
    {
        distance = EditorPrefs.GetFloat( DistanceKey , 60 );
        editPath = EditorPrefs.GetBool( EditPathKey , true );
        SceneView.duringSceneGui += OnSceneGUI;
        OnSelectionChange();
    }


    void OnDisable()
    {
        SceneView.duringSceneGui -= OnSceneGUI;
    }


    // each ring's handles ( in behind it , out in front ) , in a line through it , dragged to bend the path
    void OnSceneGUI( SceneView view )
    {
        if ( race == null || !editPath || Application.isPlaying ) return;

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
            EditorGUI.BeginChangeCheck();
            editPath = GUILayout.Toggle( editPath , new GUIContent( "Edit Path" , "Drag the path's handles in the Scene view to bend it" ) , "Button" );
            if ( EditorGUI.EndChangeCheck() ) {
                EditorPrefs.SetBool( EditPathKey , editPath );
                SceneView.RepaintAll();
            }
            using ( new EditorGUI.DisabledScope( race.bends.Count == 0 ) ) {
                if ( GUILayout.Button( new GUIContent( "Reset Lengths" , "Every handle back to a third of the way to the next ring ( rings keep facing where they do )" ) ) ) {
                    Undo.RecordObject( race , "Reset Lengths" );
                    race.bends.Clear();
                    SceneView.RepaintAll();
                }
            }
        }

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

                using ( new EditorGUI.DisabledScope( i == 0 ) ) {
                    if ( GUILayout.Button( "▲" , GUILayout.Width( 24 ) ) ) Move( ring , rings[i - 1] );
                }
                using ( new EditorGUI.DisabledScope( i == rings.Count - 1 ) ) {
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
        Selection.activeGameObject = ring;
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
