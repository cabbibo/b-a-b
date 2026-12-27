using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/*

    Waterfall tools

    GameObject > Waterfall makes a new one, with its mist. Put it at the water level the fall lands in.

    Edit Top Points, then in the scene view :
        - click          add a strand ( the line shows where the water will go before you click )
        - drag a point   move it
        - ctrl click     remove it
        - alt            still orbits like normal
    The fall regenerates when you let go. All of it can be undone.

    Add / Refill Mist gives it any mist emitters it's missing and puts its saved points back on them,
    without touching the mesh.

    Bake LODs is in WaterfallLODBaker. Once baked they get rebaked whenever the fall regenerates.

*/
[CustomEditor( typeof(Waterfall) )]
public class WaterfallEditor : Editor
{
    const string folder = "Assets/Waterfall/";
    const float grabPixels = 12;

    int dragging = -1;
    int dragUndoGroup;

    Waterfall fall => (Waterfall)target;


    void OnEnable()
    {
        Undo.undoRedoPerformed += OnUndo;
    }

    void OnDisable()
    {
        Undo.undoRedoPerformed -= OnUndo;
    }

    // undo puts the points back, but the emitters draw from buffers made out of them
    void OnUndo()
    {
        if ( target == null ) {
            return;
        }

        foreach (var e in Emitters( fall )) {
            if ( e.isActiveAndEnabled ) {
                e.SetupBuffer();
            }
        }
    }


    public override void OnInspectorGUI()
    {
        EditorGUI.BeginChangeCheck();
        bool editing = GUILayout.Toggle( fall.recreating , "Edit Top Points" , "Button" , GUILayout.Height( 28 ) );

        if ( EditorGUI.EndChangeCheck() ) {
            Undo.RecordObject( fall , "Edit Top Points" );
            fall.recreating = editing;
            dragging = -1;
            SceneView.RepaintAll();
        }

        if ( fall.recreating ) {
            EditorGUILayout.HelpBox( "Click : add a strand\nDrag a point : move it\nCtrl click a point : remove it" , MessageType.None );
        }

        using (new EditorGUILayout.HorizontalScope()) {
            if ( GUILayout.Button( "Regenerate" ) ) {
                Regenerate( fall , "Regenerate Waterfall" );
            }

            if ( GUILayout.Button( "Clear Top Points" ) ) {
                Undo.RecordObject( fall , "Clear Top Points" );
                fall.Reset();
            }
        }

        if ( GUILayout.Button( "Add / Refill Mist" ) ) {
            AddMist( fall );
        }

        bool baked = WaterfallLODBaker.IsBaked( fall );

        using (new EditorGUILayout.HorizontalScope()) {
            if ( GUILayout.Button( baked ? "Rebake LODs" : "Bake LODs" ) ) {
                WaterfallLODBaker.Bake( fall );
            }

            using (new EditorGUI.DisabledScope( !baked )) {
                if ( GUILayout.Button( "Remove LODs" ) ) {
                    WaterfallLODBaker.Remove( fall );
                }
            }
        }

        if ( baked ) {
            EditorGUILayout.LabelField( WaterfallLODBaker.Describe( fall ) , EditorStyles.miniLabel );
        }

        EditorGUILayout.Space();
        DrawDefaultInspector();
    }


    public void OnSceneGUI()
    {
        if ( !fall.recreating || fall.waterfallTopPoints == null ) {
            return;
        }

        var e = Event.current;
        var points = fall.waterfallTopPoints;
        int id = GUIUtility.GetControlID( FocusType.Passive );

        int near = dragging >= 0 ? dragging : NearestPoint( e.mousePosition );
        // ( not triggers, or we'd be clicking on the waterfall's own collider )
        bool hasHit = Physics.Raycast( HandleUtility.GUIPointToWorldRay( e.mousePosition ) , out var hit , Mathf.Infinity , ~0 , QueryTriggerInteraction.Ignore );

        switch (e.GetTypeForControl( id )) {
            case EventType.Layout:
                HandleUtility.AddDefaultControl( id );
                break;

            case EventType.MouseMove:
                SceneView.RepaintAll();
                break;

            case EventType.MouseDown when e.button == 0 && !e.alt:
                if ( near >= 0 && ( e.control || e.command ) ) {
                    Undo.RecordObject( fall , "Remove Waterfall Strand" );
                    points.RemoveAt( near );
                    Regenerate( fall , "Remove Waterfall Strand" );
                }
                else if ( near >= 0 ) {
                    dragging = near;
                    dragUndoGroup = Undo.GetCurrentGroup();
                    GUIUtility.hotControl = id;
                }
                else if ( hasHit ) {
                    Undo.RecordObject( fall , "Add Waterfall Strand" );
                    fall.AddTopPoint( hit.point );
                    Regenerate( fall , "Add Waterfall Strand" );
                }

                e.Use();
                break;

            case EventType.MouseDrag when GUIUtility.hotControl == id && dragging >= 0:
                if ( hasHit ) {
                    Undo.RecordObject( fall , "Move Waterfall Strand" );
                    points[dragging] = hit.point;
                }

                e.Use();
                break;

            case EventType.MouseUp when GUIUtility.hotControl == id:
                GUIUtility.hotControl = 0;
                dragging = -1;
                Regenerate( fall , "Move Waterfall Strand" );
                Undo.CollapseUndoOperations( dragUndoGroup );
                e.Use();
                break;

            case EventType.Repaint:
                DrawPoints( points , near );

                // where the water would go from here
                if ( dragging >= 0 ) {
                    DrawPath( points[dragging] );
                }
                else if ( near < 0 && hasHit && !e.alt ) {
                    DrawPath( hit.point );
                }

                break;
        }
    }

    int NearestPoint( Vector2 mouse )
    {
        int nearest = -1;
        float best = grabPixels;

        for ( int i = 0; i < fall.waterfallTopPoints.Count; i++ ) {
            var p = HandleUtility.WorldToGUIPointWithDepth( fall.waterfallTopPoints[i] );
            float d = Vector2.Distance( mouse , p );

            if ( p.z > 0 && d < best ) {
                best = d;
                nearest = i;
            }
        }

        return nearest;
    }

    void DrawPoints( List<Vector3> points , int near )
    {
        for ( int i = 0; i < points.Count; i++ ) {
            Handles.color = i == near ? Color.yellow : Color.cyan;
            Handles.SphereHandleCap( 0 , points[i] , Quaternion.identity , HandleUtility.GetHandleSize( points[i] ) * .12f , EventType.Repaint );

            if ( i > 0 ) {
                Handles.color = new Color( 0 , 1 , 1 , .4f );
                Handles.DrawLine( points[i - 1] , points[i] );
            }
        }
    }

    void DrawPath( Vector3 top )
    {
        Handles.color = Color.yellow;
        Handles.DrawAAPolyLine( 4 , fall.TracePath( top , false ).ToArray() );
    }


    // Rebuild it so it can be undone and actually gets saved with the scene, mist included
    public static void Regenerate( Waterfall fall , string undoName )
    {
        if ( fall.waterfallTopPoints == null || fall.waterfallTopPoints.Count == 0 ) {
            return;
        }

        var filter = fall.GetComponent<MeshFilter>();

        Undo.RecordObject( fall , undoName );
        Undo.RecordObject( filter , undoName );
        Undo.RecordObject( fall.GetComponent<MeshCollider>() , undoName );
        RecordEmitters( fall , undoName );

        fall.RegenerateMesh();

        Undo.RegisterCreatedObjectUndo( filter.sharedMesh , undoName );
        SetDirty( fall );

        if ( WaterfallLODBaker.IsBaked( fall ) ) {
            WaterfallLODBaker.Bake( fall );
        }
    }

    public static void AddMist( Waterfall fall )
    {
        const string undoName = "Waterfall Mist";
        Undo.RecordObject( fall , undoName );

        fall.bouncePointEmitter = GetOrAddEmitter( fall , fall.bouncePointEmitter , "EmitFromPoints" , "Waterfall 2.mat" , 10 );
        fall.waterfallTopEmitter = GetOrAddEmitter( fall , fall.waterfallTopEmitter , "EmitFromPointsTop" , "WaterfallEmitTop.mat" , 100 );
        fall.waterfallBottomEmitter = GetOrAddEmitter( fall , fall.waterfallBottomEmitter , "EmitFromPointsBottom" , "WaterfallEmitBottom.mat" , 1000 );

        RecordEmitters( fall , undoName );
        fall.ApplyMistSettings(); // a new emitter gets the fall's mist settings
        fall.RefillEmitters();
        SetDirty( fall );
    }

    static EmitFromPoints GetOrAddEmitter( Waterfall fall , EmitFromPoints emitter , string name , string material , int maxCount )
    {
        if ( emitter != null ) {
            return emitter;
        }

        var go = new GameObject( name );
        go.transform.SetParent( fall.transform , false );
        go.layer = fall.gameObject.layer;

        emitter = go.AddComponent<EmitFromPoints>();
        emitter.material = AssetDatabase.LoadAssetAtPath<Material>( folder + material );
        emitter.distanceToZero = 600;
        emitter.distanceToMax = 200;
        emitter.maxCountMulitplier = maxCount;

        Undo.RegisterCreatedObjectUndo( go , "Waterfall Mist" );
        return emitter;
    }

    static IEnumerable<EmitFromPoints> Emitters( Waterfall fall )
    {
        if ( fall.bouncePointEmitter ) yield return fall.bouncePointEmitter;
        if ( fall.waterfallTopEmitter ) yield return fall.waterfallTopEmitter;
        if ( fall.waterfallBottomEmitter ) yield return fall.waterfallBottomEmitter;
    }

    static void RecordEmitters( Waterfall fall , string undoName )
    {
        foreach (var e in Emitters( fall )) {
            Undo.RecordObject( e , undoName );
        }
    }

    static void SetDirty( Waterfall fall )
    {
        EditorUtility.SetDirty( fall );
        EditorUtility.SetDirty( fall.GetComponent<MeshFilter>() );
        EditorUtility.SetDirty( fall.GetComponent<MeshCollider>() );

        foreach (var e in Emitters( fall )) {
            EditorUtility.SetDirty( e );
        }
    }


    [MenuItem( "GameObject/Waterfall" , false , 24 )]
    static void Create( MenuCommand command )
    {
        var go = new GameObject( "waterfall" , typeof(MeshFilter) , typeof(MeshRenderer) , typeof(MeshCollider) );
        go.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>( folder + "Waterfall.mat" );

        // so God.IsOurWren can walk in and collect
        var collider = go.GetComponent<MeshCollider>();
        collider.convex = true;
        collider.isTrigger = true;

        // same as the newest one on Valley : falls towards wherever the object is
        var fall = go.AddComponent<Waterfall>();
        fall.towardsCenterVelocity = 4;
        fall.downVelocity = -2;
        fall.stepSize = 10;
        fall.widthCurve = AnimationCurve.Constant( 0 , 1 , 1 );
        fall.widthMultiplier = 11;
        fall.maxDistance = 160;
        fall.maxBounces = 50;
        fall.waterfallTopPoints = new List<Vector3>();
        fall.ResetPoints();
        fall.recreating = true;

        GameObjectUtility.SetParentAndAlign( go , command.context as GameObject );

        if ( SceneView.lastActiveSceneView != null ) {
            SceneView.lastActiveSceneView.MoveToView( go.transform );
        }

        Undo.RegisterCreatedObjectUndo( go , "Create Waterfall" );

        AddMist( fall );
        Selection.activeGameObject = go;
    }
}
