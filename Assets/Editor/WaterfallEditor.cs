using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/*

    Waterfall tools

    GameObject > Waterfall makes a new one, with its mist. Put it at the water level the fall lands in.

    Edit Top Points, then in the scene view :
        - double click            add a strand ( the line shows where the water will go before you click )
        - drag a point            move it
        - double click a point    remove it
        - click a point           shows its handles :
                                      green ring           turns the way it starts
                                      blue arrow           how fast it sets off
                                      orange arrow up      how far off of the ground it bounces
                                      red cube             how wide it is at the top
                                      red cube at the end  how wide it is at the bottom
        - click a strand's end    selects it too
        - click nothing , or esc  selects nothing , and the line's back
        - shift click             more than one, they all get handles and dragging any does all of them
        - alt                     still orbits like normal
    The fall regenerates when you let go. All of it can be undone.

    GameObject > Waterfalls ( Many ) makes one object for all of them : strands run downhill til they hit water , and points
    can be grouped so each group's its own waterfall ( WaterfallGroups ).

    Add / Refill Mist gives it any mist emitters it's missing and puts its saved points back on them,
    without touching the mesh.

    Dig Into Terrain is in WaterfallDigger, it makes a riverbed under the water.

    Bake LODs is in WaterfallLODBaker. Once baked they get rebaked whenever the fall regenerates.

*/
[CustomEditor( typeof(Waterfall) )]
public class WaterfallEditor : Editor
{
    const string folder = "Assets/Waterfall/";
    const string shapeUndo = "Shape Waterfall Strand";
    static readonly Color liftColor = new Color( 1 , .55f , .1f );
    const float grabPixels = 14;
    const float speedLength = .1f; // how far out the speed arrow goes per unit of speed
    const float dragPixels = 4; // less than this is just a click , so double clicking doesn't nudge the point

    int dragging = -1;
    bool moved;
    Vector2 pressedAt;
    Vector2 grabOffset; // from the mouse to the point , so it doesn't jump to the mouse
    int dragUndoGroup;

    // they all have handles , dragging any of them changes them all
    readonly List<int> selected = new List<int>();
    // every strand's path , traced again when something changed
    List<List<Vector3>> paths;
    readonly List<bool> gotToWater = new List<bool>();
    int pathsDirtyCount;
    Matrix4x4 pathsMatrix;

    bool turning; // or dragging any of the other handles

    Waterfall fall => (Waterfall)target;


    void OnEnable()
    {
        Undo.undoRedoPerformed += OnUndo;

        // not OnSceneGUI : Unity skips that when the scene view's gizmos are off , or we're folded up in the inspector
        SceneView.duringSceneGui += EditPoints;
    }

    void OnDisable()
    {
        Undo.undoRedoPerformed -= OnUndo;
        SceneView.duringSceneGui -= EditPoints;
    }

    // undo puts the points back, but the emitters draw from buffers made out of them
    void OnUndo()
    {
        if ( target == null ) {
            return;
        }

        paths = null;

        foreach (var e in Emitters( fall )) {
            if ( e.isActiveAndEnabled ) {
                e.SetupBuffer();
            }
        }
    }


    public override void OnInspectorGUI()
    {
        if ( fall.manager != null ) {
            EditorGUILayout.HelpBox( $"One of {fall.manager.name}'s waterfalls. Its points and settings are all on there" , MessageType.Info );

            if ( GUILayout.Button( "Select " + fall.manager.name , GUILayout.Height( 28 ) ) ) {
                Selection.activeGameObject = fall.manager.gameObject;
            }
            return;
        }

        EditorGUI.BeginChangeCheck();
        bool editing = GUILayout.Toggle( fall.recreating , "Edit Top Points" , "Button" , GUILayout.Height( 28 ) );

        if ( EditorGUI.EndChangeCheck() ) {
            Undo.RecordObject( fall , "Edit Top Points" );
            fall.recreating = editing;
            dragging = -1;
            SceneView.RepaintAll();
        }

        if ( fall.recreating ) {
            EditorGUILayout.HelpBox( "Double click : add a point\nDrag a point : move it\nDouble click a point : remove it\nClick a point : its handles\n    green ring : turn , blue arrow : start speed\n    orange arrow : bounce offset off of the ground\n    red cubes : width at the top , and down at the end\nClick a strand's end : selects it too\nShift click : select more , handles change all of them\nEsc or click nothing : unselect" , MessageType.None );

            using (new EditorGUILayout.HorizontalScope()) {
                if ( GUILayout.Button( "Select All Points" ) ) {
                    selected.Clear();
                    for ( int i = 0; i < fall.waterfallTopPoints.Count; i++ ) selected.Add( i );
                    SceneView.RepaintAll();
                }

                using (new EditorGUI.DisabledScope( selected.Count == 0 )) {
                    if ( GUILayout.Button( "Reset Shape" ) ) {
                        Undo.RecordObject( fall , "Reset Waterfall Strands" );
                        ChangeSelected( i => {
                            fall.topAngles[i] = fall.topPushes[i] = fall.bounceLifts[i] = 0;
                            fall.startWidths[i] = fall.endWidths[i] = 0;
                        } );
                        Regenerate( fall , "Reset Waterfall Strands" );
                    }
                }
            }
        }

        if ( fall.many ) {
            GroupButtons();
        }

        using (new EditorGUILayout.HorizontalScope()) {
            if ( GUILayout.Button( "Regenerate" ) ) {
                // the mist too , with any emitters it's missing
                if ( !fall.many && ( !fall.bouncePointEmitter || !fall.waterfallTopEmitter || !fall.waterfallBottomEmitter ) ) {
                    AddMist( fall );
                }
                Regenerate( fall , "Regenerate Waterfall" , true );
            }

            if ( GUILayout.Button( "Clear Top Points" ) ) {
                Undo.RecordObject( fall , "Clear Top Points" );
                fall.Reset();
                if ( fall.many ) WaterfallGroups.Regenerate( fall , "Clear Top Points" );
            }
        }

        if ( GUILayout.Button( "Add / Refill Mist" ) ) {
            AddMist( fall );
        }

        if ( GUILayout.Button( new GUIContent( "Dig Into Terrain" , "Lowers the terrain under the water into a riverbed with banks ( Dig Depth and Dig Bank Width below ). Again goes deeper , undo puts it back" ) ) ) {
            WaterfallDigger.Dig( fall );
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


    void GroupButtons()
    {
        int groupsHere = SelectedGroups().Count();
        int loose = Enumerable.Range( 0 , fall.waterfallTopPoints.Count ).Count( i => fall.TopGroup( i ) == 0 );

        EditorGUILayout.LabelField( $"{fall.groups.Count} groups , {loose} points not in one ( those don't have a collider )" , EditorStyles.miniLabel );

        using (new EditorGUI.DisabledScope( !fall.recreating || selected.Count == 0 ))
        using (new EditorGUILayout.HorizontalScope()) {
            if ( GUILayout.Button( new GUIContent( "Group" , "The selected points become their own waterfall , with its own collider , LODs and mist" ) ) ) {
                WaterfallGroups.Group( fall , selected );
            }

            using (new EditorGUI.DisabledScope( groupsHere == 0 )) {
                if ( GUILayout.Button( "Ungroup" ) ) {
                    WaterfallGroups.Ungroup( fall , selected );
                }
            }
        }

        using (new EditorGUI.DisabledScope( !fall.recreating || groupsHere == 0 ))
        using (new EditorGUILayout.HorizontalScope()) {
            if ( GUILayout.Button( new GUIContent( "Select Group Points" , "Everything in the same group as what's selected" ) ) ) {
                var groups = SelectedGroups().ToList();
                selected.Clear();
                selected.AddRange( Enumerable.Range( 0 , fall.waterfallTopPoints.Count ).Where( i => groups.Contains( fall.TopGroup( i ) ) ) );
                SceneView.RepaintAll();
            }

            if ( GUILayout.Button( new GUIContent( "Even Group Tops" , "All of the group's top points go up to its highest one" ) ) ) {
                WaterfallGroups.EvenTops( fall , SelectedGroups().ToList() );
            }
        }
    }

    IEnumerable<int> SelectedGroups()
    {
        return selected.Where( i => i < fall.waterfallTopPoints.Count ).Select( fall.TopGroup ).Where( g => g > 0 ).Distinct();
    }


    void EditPoints( SceneView view )
    {
        if ( target == null || fall.manager != null || !fall.recreating || fall.waterfallTopPoints == null ) {
            return;
        }

        var e = Event.current;
        var points = fall.waterfallTopPoints;
        int id = GUIUtility.GetControlID( FocusType.Passive );

        // ( an undo can take away the one being dragged )
        if ( dragging >= points.Count ) {
            dragging = -1;
        }

        selected.RemoveAll( i => i >= points.Count );
        TracePaths();

        // other tools' windows can leave this on something else
        Handles.zTest = UnityEngine.Rendering.CompareFunction.Always;

        // the point under the mouse , or else the strand whose end is
        int near = dragging >= 0 ? dragging : Nearest( e.mousePosition , i => points[i] );
        int nearEnd = near >= 0 ? -1 : Nearest( e.mousePosition , EndPoint );
        if ( nearEnd >= 0 ) nearEnd = fall.EndStrand( nearEnd ); // the main one , if some joined
        int nearAny = Mathf.Max( near , nearEnd );

        // ( not through GetTypeForControl , that skips keys when we don't have the keyboard )
        if ( e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape && selected.Count > 0 && GUIUtility.hotControl == 0 ) {
            selected.Clear();
            Repaint();
            view.Repaint();
            e.Use();
            return;
        }

        foreach (int i in selected) {
            PointHandles( i );
        }

        // let go of a handle
        if ( turning && GUIUtility.hotControl == 0 ) {
            turning = false;
            Regenerate( fall , shapeUndo );
            Undo.CollapseUndoOperations( dragUndoGroup );
        }

        switch (e.GetTypeForControl( id )) {
            case EventType.Layout:
                HandleUtility.AddDefaultControl( id );

                // whichever's closest to the mouse gets the click , a point or a handle
                if ( nearAny >= 0 ) {
                    var at = near >= 0 ? points[near] : EndPoint( nearEnd );
                    HandleUtility.AddControl( id , Vector2.Distance( e.mousePosition , HandleUtility.WorldToGUIPoint( at ) ) * .3f );
                }

                break;

            case EventType.MouseMove:
                view.Repaint();
                break;

            case EventType.MouseDown when e.button == 0 && !e.alt && HandleUtility.nearestControl == id:
                if ( nearAny >= 0 && e.shift ) {
                    if ( !selected.Remove( nearAny ) ) {
                        selected.Add( nearAny );
                    }
                }
                else if ( nearEnd >= 0 ) {
                    Select( nearEnd );
                }
                else if ( near >= 0 && e.clickCount == 2 ) {
                    Undo.RecordObject( fall , "Remove Waterfall Strand" );
                    fall.RemoveTopPoint( near );
                    selected.Clear();
                    Regenerate( fall , "Remove Waterfall Strand" );
                }
                else if ( near >= 0 ) {
                    Select( near );
                    dragging = near;
                    moved = false;
                    pressedAt = e.mousePosition;
                    grabOffset = HandleUtility.WorldToGUIPoint( points[near] ) - e.mousePosition;
                    dragUndoGroup = Undo.GetCurrentGroup();
                    GUIUtility.hotControl = id;
                }
                else if ( e.clickCount == 2 && RaycastGround( e.mousePosition , out var added ) ) {
                    Undo.RecordObject( fall , "Add Waterfall Strand" );
                    Select( fall.AddTopPoint( added ) );
                    Regenerate( fall , "Add Waterfall Strand" );
                }
                else if ( !e.shift ) {
                    selected.Clear();
                }

                // single clicks too , or they'd select something else
                Repaint();
                e.Use();
                break;

            case EventType.MouseDrag when GUIUtility.hotControl == id:
                moved |= Vector2.Distance( e.mousePosition , pressedAt ) > dragPixels;

                if ( moved && dragging >= 0 && RaycastGround( e.mousePosition + grabOffset , out var to ) ) {
                    Undo.RecordObject( fall , "Move Waterfall Strand" );
                    points[dragging] = to;
                    paths = null;
                }

                e.Use();
                break;

            case EventType.MouseUp when GUIUtility.hotControl == id:
                GUIUtility.hotControl = 0;

                if ( moved && dragging >= 0 ) {
                    Regenerate( fall , "Move Waterfall Strand" );
                    Undo.CollapseUndoOperations( dragUndoGroup );
                }

                dragging = -1;
                e.Use();
                break;

            case EventType.Repaint:
                DrawPoints( points , near );
                DrawEnds( nearEnd );

                // where the water would go from here ( just for adding one , so not with something selected )
                if ( dragging >= 0 ) {
                    DrawStrand( dragging );
                }
                else if ( turning ) {
                    foreach (int i in selected) {
                        DrawStrand( i );
                    }
                }
                else if ( selected.Count == 0 && nearAny < 0 && !e.alt && HandleUtility.nearestControl == id && RaycastGround( e.mousePosition , out var hover ) ) {
                    Handles.color = Color.yellow;
                    Handles.DrawAAPolyLine( 4 , fall.TracePath( hover , false ).ToArray() );
                }

                break;
        }
    }

    void Select( int i )
    {
        selected.Clear();
        selected.Add( i );
    }

    // Each one works out how much the active point changed , and changes all the selected ones by that much
    void PointHandles( int active )
    {
        var p = fall.waterfallTopPoints[active];
        float size = HandleUtility.GetHandleSize( p );
        var forward = StartDirection( active );
        var side = Vector3.Cross( Vector3.up , forward );

        // the way it starts
        EditorGUI.BeginChangeCheck();
        Handles.color = Handles.yAxisColor;
        var turned = Handles.Disc( Quaternion.LookRotation( forward ) , p , Vector3.up , size , false , 0 );

        if ( EditorGUI.EndChangeCheck() ) {
            float by = Vector3.SignedAngle( forward , turned * Vector3.forward , Vector3.up );
            ShapeSelected( i => fall.topAngles[i] = Mathf.DeltaAngle( 0 , fall.topAngles[i] + by ) );
        }

        // how fast it starts. Begins just outside the ring , further out is faster
        float far = size * ( 1.2f + StartSpeed( active ) * speedLength );

        if ( Pull( p , forward , far , size * .25f , Handles.zAxisColor , Handles.ConeHandleCap , out float faster ) ) {
            float by = faster / ( size * speedLength );
            ShapeSelected( i => fall.topPushes[i] += Mathf.Max( by , -StartSpeed( i ) ) );
        }

        // how far off of the ground it bounces , in real meters
        if ( Pull( p , Vector3.up , size * .7f + fall.BounceLift( active ) , size * .25f , liftColor , Handles.ConeHandleCap , out float higher ) ) {
            ShapeSelected( i => fall.bounceLifts[i] = Mathf.Max( 0 , fall.bounceLifts[i] + higher ) );
        }

        // width at the top , the cube follows its real edge
        var path = paths[active];
        float width = fall.StrandWidth( active , 0 , path.Count );

        if ( Pull( p , side , size * 1.4f + width * .5f , size * .15f , Handles.xAxisColor , Handles.CubeHandleCap , out float wider ) ) {
            ShapeSelected( i => fall.startWidths[i] += Mathf.Max( wider * 2 , -WidthAt( i , false ) ) );
        }

        // and at the bottom ( the bottom of the one it joins , if it does )
        int ending = fall.EndStrand( active );

        if ( ending != active ) {
            path = paths[ending];
        }

        var end = path[path.Count - 1];
        var endSide = Waterfall.StrandSide( path , path.Count - 1 );
        if ( endSide == Vector3.zero ) endSide = side; // straight down

        float endSize = HandleUtility.GetHandleSize( end );
        float endWidth = fall.StrandWidth( ending , path.Count - 1 , path.Count );
        if ( ending < fall.joinedWidths.Count ) endWidth += fall.joinedWidths[ending];

        if ( Pull( end , endSide , endSize * .5f + endWidth * .5f , endSize * .15f , Handles.xAxisColor , Handles.CubeHandleCap , out float endWider ) ) {
            ShapeSelected( i => fall.endWidths[i] += Mathf.Max( endWider * 2 , -WidthAt( i , true ) ) , true );
        }
    }

    // a handle on a line out from a point. True while it's being dragged , by : how many meters it just went
    static bool Pull( Vector3 from , Vector3 direction , float distance , float size , Color color , Handles.CapFunction cap , out float by )
    {
        var at = from + direction * distance;
        Handles.color = color;
        Handles.DrawLine( from , at );

        EditorGUI.BeginChangeCheck();
        var to = Handles.Slider( at , direction , size , cap , 0 );
        by = Vector3.Dot( to - at , direction );
        return EditorGUI.EndChangeCheck();
    }

    float WidthAt( int i , bool end )
    {
        int count = paths[i].Count;
        return fall.StrandWidth( i , end ? count - 1 : 0 , count );
    }

    float StartSpeed( int i )
    {
        return fall.StartVelocity( fall.waterfallTopPoints[i] , 0 , fall.TopPush( i ) ).magnitude;
    }

    // while a handle's dragged
    void ShapeSelected( System.Action<int> change , bool endings = false )
    {
        if ( !turning ) {
            turning = true;
            dragUndoGroup = Undo.GetCurrentGroup();
        }

        Undo.RecordObject( fall , shapeUndo );
        ChangeSelected( change , endings );
        TracePaths( true );
    }

    // The dirty count goes up with anything that's changed on the fall , in the inspector too
    void TracePaths( bool again = false )
    {
        int dirtyCount = EditorUtility.GetDirtyCount( fall );
        var matrix = fall.transform.localToWorldMatrix;

        if ( !again && paths != null && paths.Count == fall.waterfallTopPoints.Count && dirtyCount == pathsDirtyCount && matrix == pathsMatrix ) {
            return;
        }

        gotToWater.Clear();
        paths = fall.StartPoints().Select( ( p , i ) => {
            var path = fall.TraceStrand( i , p , false );
            gotToWater.Add( fall.reachedWater );
            return path;
        } ).ToList();
        pathsDirtyCount = dirtyCount;
        pathsMatrix = matrix;
    }

    // where strand i's water ends up , further along if it joins another one
    Vector3 EndPoint( int i )
    {
        int ending = fall.EndStrand( i );
        var path = paths[ending < paths.Count ? ending : i];
        return path[path.Count - 1];
    }

    // endings : the strands that the selected ones end up in ( once each ) , not themselves
    void ChangeSelected( System.Action<int> change , bool endings = false )
    {
        fall.MatchTopSettings();

        foreach (int i in endings ? selected.Select( fall.EndStrand ).Distinct() : selected) {
            if ( i < fall.waterfallTopPoints.Count ) {
                change( i );
            }
        }
    }

    // flat , and never zero ( without its push , so it still points somewhere when it's stopped )
    Vector3 StartDirection( int i )
    {
        float angle = fall.TopAngle( i );
        var v = fall.StartVelocity( fall.waterfallTopPoints[i] , angle , 0 );
        v.y = 0;

        if ( v.sqrMagnitude < .0001f ) {
            v = Quaternion.AngleAxis( angle , Vector3.up ) * fall.transform.forward;
            v.y = 0;
        }

        return v.sqrMagnitude > .0001f ? v.normalized : Vector3.forward;
    }

    // ( not triggers, or we'd be clicking on the waterfall's own collider )
    static bool RaycastGround( Vector2 mouse , out Vector3 point )
    {
        bool hasHit = Physics.Raycast( HandleUtility.GUIPointToWorldRay( mouse ) , out var hit , Mathf.Infinity , ~0 , QueryTriggerInteraction.Ignore );
        point = hit.point;
        return hasHit;
    }

    int Nearest( Vector2 mouse , System.Func<int, Vector3> position )
    {
        int nearest = -1;
        float best = grabPixels;

        for ( int i = 0; i < fall.waterfallTopPoints.Count; i++ ) {
            var p = HandleUtility.WorldToGUIPointWithDepth( position( i ) );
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
            float size = HandleUtility.GetHandleSize( points[i] );
            bool isSelected = selected.Contains( i );
            Handles.color = isSelected ? Color.white : i == near ? Color.yellow : PointColor( i );
            Handles.SphereHandleCap( 0 , points[i] , Quaternion.identity , size * ( isSelected ? .32f : .2f ) , EventType.Repaint );

            // which way it starts , and how wide
            var forward = StartDirection( i );
            var side = Vector3.Cross( Vector3.up , forward ) * fall.StrandWidth( i , 0 , 2 ) * .5f;
            Handles.DrawLine( points[i] , points[i] + forward * size * .5f );
            Handles.DrawAAPolyLine( 4 , points[i] - side , points[i] + side );

            if ( i > 0 && fall.TopGroup( i ) == fall.TopGroup( i - 1 ) && ( !fall.many || fall.TopGroup( i ) > 0 ) ) {
                var color = PointColor( i );
                color.a = .4f;
                Handles.color = color;
                Handles.DrawLine( points[i - 1] , points[i] );
            }
        }
    }

    // each group its own
    Color PointColor( int i )
    {
        int group = fall.TopGroup( i );
        return group > 0 ? Color.HSVToRGB( ( group * .381966f + .1f ) % 1 , .65f , 1 ) : Color.cyan;
    }

    void DrawEnds( int nearEnd )
    {
        for ( int i = 0; i < paths.Count; i++ ) {
            bool isSelected = selected.Contains( i );

            // ( one that joins another is drawn as that one's end , only on its own when it's selected )
            if ( !isSelected && fall.EndStrand( i ) != i ) {
                continue;
            }

            var end = EndPoint( i );
            // red : never got to any water
            bool lost = fall.untilWater && !gotToWater[Mathf.Min( fall.EndStrand( i ) , gotToWater.Count - 1 )];
            Handles.color = isSelected ? Color.white : i == nearEnd ? Color.yellow : lost ? Color.red : PointColor( i );
            Handles.SphereHandleCap( 0 , end , Quaternion.identity , HandleUtility.GetHandleSize( end ) * ( isSelected ? .32f : .2f ) , EventType.Repaint );
        }
    }

    // both edges of it and a line down the middle , while it's being changed
    void DrawStrand( int i )
    {
        var path = paths[i];
        var left = new Vector3[path.Count];
        var right = new Vector3[path.Count];

        for ( int j = 0; j < path.Count; j++ ) {
            var side = Waterfall.StrandSide( path , j ) * fall.StrandWidth( i , j , path.Count ) * .5f;
            left[j] = path[j] - side;
            right[j] = path[j] + side;
        }

        Handles.color = Color.white;
        Handles.DrawAAPolyLine( 2 , path.ToArray() );
        Handles.DrawAAPolyLine( 2 , left );
        Handles.DrawAAPolyLine( 2 , right );
    }


    // Rebuild it so it can be undone and actually gets saved with the scene, mist included
    // everything : with groups , the ones nothing changed on too ( the ground could have )
    public static void Regenerate( Waterfall fall , string undoName , bool everything = false )
    {
        if ( fall.many ) {
            WaterfallGroups.Regenerate( fall , undoName , everything );
            return;
        }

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

        if ( fall.many ) {
            foreach (var part in WaterfallGroups.Parts( fall )) AddMist( part );
            return;
        }

        Undo.RecordObject( fall , undoName );

        fall.bouncePointEmitter = GetOrAddEmitter( fall , fall.bouncePointEmitter , "EmitFromPoints" , "Waterfall 2.mat" , 40 );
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
        foreach (var part in WaterfallGroups.Parts( fall )) {
            foreach (var e in Emitters( part )) yield return e;
        }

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
        var fall = CreateObject( "waterfall" );
        var go = fall.gameObject;
        fall.recreating = true;

        GameObjectUtility.SetParentAndAlign( go , command.context as GameObject );

        if ( SceneView.lastActiveSceneView != null ) {
            SceneView.lastActiveSceneView.MoveToView( go.transform );
        }

        Undo.RegisterCreatedObjectUndo( go , "Create Waterfall" );

        AddMist( fall );
        Selection.activeGameObject = go;
    }

    [MenuItem( "GameObject/Waterfalls ( Many )" , false , 24 )]
    static void CreateMany( MenuCommand command )
    {
        var go = new GameObject( "waterfalls" );
        var fall = go.AddComponent<Waterfall>();
        SetDefaults( fall );
        fall.many = true;
        fall.untilWater = true;
        fall.recreating = true;

        GameObjectUtility.SetParentAndAlign( go , command.context as GameObject );

        // at sea level , for the ones that go all the way down to the ocean ( it doesn't have a collider )
        var ocean = Object.FindObjectOfType<Crest.OceanRenderer>();
        go.transform.position = new Vector3( go.transform.position.x , ocean != null ? ocean.transform.position.y : go.transform.position.y , go.transform.position.z );

        Undo.RegisterCreatedObjectUndo( go , "Create Waterfalls" );
        Selection.activeGameObject = go;
    }

    // with everything it needs to be a waterfall
    public static Waterfall CreateObject( string name )
    {
        var go = new GameObject( name , typeof(MeshFilter) , typeof(MeshRenderer) , typeof(MeshCollider) );
        go.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>( folder + "Waterfall.mat" );

        // so God.IsOurWren can walk in and collect
        var collider = go.GetComponent<MeshCollider>();
        collider.convex = true;
        collider.isTrigger = true;

        var fall = go.AddComponent<Waterfall>();
        SetDefaults( fall );
        return fall;
    }

    // same as the newest one on Valley : falls towards wherever the object is
    static void SetDefaults( Waterfall fall )
    {
        fall.towardsCenterVelocity = 4;
        fall.downVelocity = -2;
        fall.stepSize = 10;
        fall.widthCurve = AnimationCurve.Constant( 0 , 1 , 1 );
        fall.widthMultiplier = 11;
        fall.maxDistance = 160;
        fall.maxBounces = 50;
        fall.waterfallTopPoints = new List<Vector3>();
        fall.ResetPoints();
    }
}
