using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/*
 *
 * Window > Capture.
 *
 * While this window is open, D-UP on the controller starts and stops a take (and is taken
 * away from the game so it does not fly you home). Then pick the take and either Preview
 * it (watch the angles, scrub, grab stills) or Render it (writes the videos).
 *
 */
public class CaptureWindow : EditorWindow
{
    Vector2 scroll;
    bool    showShots    = true;
    bool    showAngles   = true;
    bool    showSettings = false;
    bool    showPreviews = true;
    double  lastRepaint;

    SerializedObject rigObject;


    [MenuItem( "Window/Capture" )]
    public static void Open()
    {
        var w = GetWindow<CaptureWindow>();
        w.titleContent = new GUIContent( "Capture" );
        w.Show();
    }


    void OnEnable()
    {
        CaptureRig.windowOpen = true;
        EditorApplication.update += Tick;
    }


    void OnDisable()
    {
        CaptureRig.windowOpen = false;
        EditorApplication.update -= Tick;
    }


    void Tick()
    {
        // keep the status and previews moving while playing
        if ( EditorApplication.isPlaying && EditorApplication.timeSinceStartup - lastRepaint > .1 ) {
            lastRepaint = EditorApplication.timeSinceStartup;
            Repaint();
        }
    }


    CaptureRig Rig()
    {
        if ( CaptureRig.instance != null ) return CaptureRig.instance;
        return FindObjectOfType<CaptureRig>();
    }


    void OnGUI()
    {
        CaptureRig rig = Rig();

        if ( rig == null ) {
            EditorGUILayout.HelpBox( "There is no Capture Rig in this scene yet.\n\nMake it OUT of play mode so the angles and shots you set up are saved with the scene.", MessageType.Info );

            if ( GUILayout.Button( "Create Capture Rig (with some starter angles and shots)" , GUILayout.Height( 30 ) ) ) {
                CreateRig();
            }

            return;
        }

        if ( rigObject == null || rigObject.targetObject != rig ) {
            rigObject = new SerializedObject( rig );
        }

        rigObject.Update();

        scroll = EditorGUILayout.BeginScrollView( scroll );

        DrawStatus( rig );
        DrawRecord( rig );
        DrawTakes( rig );
        DrawReplay( rig );
        DrawPreviews( rig );
        DrawSettings( rig );
        DrawShots( rig );
        DrawAngles( rig );

        EditorGUILayout.EndScrollView();

        rigObject.ApplyModifiedProperties();
    }


    // ------------------------------------------------------------------ status

    void DrawStatus( CaptureRig rig )
    {
        string head;
        Color  color;

        switch ( rig.state ) {
            case CaptureRig.State.Recording:
                head  = "● RECORDING";
                color = new Color( 1f , .35f , .3f );
                break;
            case CaptureRig.State.Previewing:
                head  = rig.paused ? "❚❚ PREVIEW (paused)" : "▶ PREVIEW";
                color = new Color( .4f , .8f , 1f );
                break;
            case CaptureRig.State.Rendering:
                head  = "⏺ RENDERING " + Mathf.RoundToInt( rig.progress * 100f ) + "%";
                color = new Color( 1f , .75f , .3f );
                break;
            default:
                head  = EditorApplication.isPlaying ? "Ready. D-Up to record, D-Right for a still, D-Down to render." : "Enter play mode to capture.";
                color = Color.white;
                break;
        }

        var style = new GUIStyle( EditorStyles.boldLabel ) { fontSize = 15 };
        style.normal.textColor = color;

        EditorGUILayout.Space( 4 );
        EditorGUILayout.LabelField( head , style , GUILayout.Height( 22 ) );

        if ( string.IsNullOrEmpty( rig.status ) == false ) {
            EditorGUILayout.HelpBox( rig.status , MessageType.None );
        }

        if ( rig.state == CaptureRig.State.Rendering ) {
            Rect r = GUILayoutUtility.GetRect( 18 , 18 , "TextField" );
            EditorGUI.ProgressBar( r , rig.progress , "Rendering… the game runs slowly on purpose, every frame is exact" );
        }
    }


    // ------------------------------------------------------------------ record

    void DrawRecord( CaptureRig rig )
    {
        Header( "Record" );

        using ( new EditorGUI.DisabledScope( EditorApplication.isPlaying == false ) ) {
            EditorGUILayout.BeginHorizontal();

            if ( rig.state == CaptureRig.State.Recording ) {
                if ( GUILayout.Button( "■  Stop Take  (D-Up)" , GUILayout.Height( 28 ) ) ) rig.StopRecording();
            } else {
                using ( new EditorGUI.DisabledScope( rig.Busy ) ) {
                    if ( GUILayout.Button( "●  Record Take  (D-Up)" , GUILayout.Height( 28 ) ) ) rig.StartRecording();
                }
            }

            if ( GUILayout.Button( "📷  Still Now  (D-Right)" , GUILayout.Height( 28 ) , GUILayout.Width( 110 ) ) ) rig.TakeStill();

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.LabelField( "Recording only writes down the bird + game camera each frame, so it costs almost nothing. Turn Live Preview off for full speed flying." , EditorStyles.wordWrappedMiniLabel );
    }


    // ------------------------------------------------------------------ takes

    void DrawTakes( CaptureRig rig )
    {
        Header( "Takes" );

        if ( rig.takes.Count == 0 ) {
            EditorGUILayout.LabelField( "No takes yet this session. Record one, or load one from disk." , EditorStyles.miniLabel );
        }

        for ( int i = 0; i < rig.takes.Count; i++ ) {
            CaptureTake t = rig.takes[i];

            EditorGUILayout.BeginHorizontal();

            bool on = EditorGUILayout.Toggle( rig.selectedTake == i , EditorStyles.radioButton , GUILayout.Width( 18 ) );

            if ( on && rig.selectedTake != i && rig.Busy == false ) rig.selectedTake = i;

            EditorGUILayout.LabelField( t.name , GUILayout.MinWidth( 120 ) );
            EditorGUILayout.LabelField( t.Duration.ToString( "0.0" ) + "s" , GUILayout.Width( 50 ) );
            EditorGUILayout.LabelField( t.frames.Count + " fr" , GUILayout.Width( 60 ) );

            using ( new EditorGUI.DisabledScope( rig.Busy ) ) {
                if ( GUILayout.Button( "✕" , GUILayout.Width( 22 ) ) ) {
                    rig.RemoveTake( i );
                    GUIUtility.ExitGUI();
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.BeginHorizontal();

        using ( new EditorGUI.DisabledScope( EditorApplication.isPlaying == false || rig.Busy ) ) {
            if ( GUILayout.Button( "Load Take…" ) ) {
                string folder = rig.TakesFolder();
                Directory.CreateDirectory( folder );
                string path = EditorUtility.OpenFilePanel( "Load capture take" , folder , "babtake" );

                if ( string.IsNullOrEmpty( path ) == false ) rig.LoadTake( path );
            }
        }

        if ( GUILayout.Button( "Open Captures Folder" ) ) {
            string folder = string.IsNullOrEmpty( rig.lastOutputFolder )
                    ? Path.Combine( CaptureRig.ProjectRoot() , rig.outputFolder )
                    : rig.lastOutputFolder;
            Directory.CreateDirectory( folder );
            EditorUtility.RevealInFinder( folder );
        }

        EditorGUILayout.EndHorizontal();
    }


    // ------------------------------------------------------------------ replay

    void DrawReplay( CaptureRig rig )
    {
        Header( "Replay" );

        CaptureTake take = rig.SelectedTake;
        bool        can  = EditorApplication.isPlaying && take != null;

        EditorGUILayout.BeginHorizontal();

        if ( rig.state == CaptureRig.State.Previewing ) {
            if ( GUILayout.Button( "■  Stop Preview" , GUILayout.Height( 26 ) ) ) rig.StopReplay();
            rig.paused = GUILayout.Toggle( rig.paused , rig.paused ? "▶  Resume" : "❚❚  Pause" , "Button" , GUILayout.Height( 26 ) , GUILayout.Width( 100 ) );
        } else if ( rig.state == CaptureRig.State.Rendering ) {
            if ( GUILayout.Button( "■  Stop Render  (D-Down)" , GUILayout.Height( 26 ) ) ) rig.StopReplay();
        } else {
            using ( new EditorGUI.DisabledScope( can == false || rig.Busy ) ) {
                if ( GUILayout.Button( "▶  Preview" , GUILayout.Height( 26 ) ) ) rig.StartPreview();

                if ( GUILayout.Button( "⏺  Render Videos  (D-Down)" , GUILayout.Height( 26 ) ) ) rig.StartRender();
            }
        }

        EditorGUILayout.EndHorizontal();

        if ( rig.state == CaptureRig.State.Previewing && take != null ) {
            float t = EditorGUILayout.Slider( "Scrub" , rig.playhead , take.StartTime , take.EndTime );

            if ( Mathf.Abs( t - rig.playhead ) > .0001f ) rig.scrubTo = t;

            EditorGUILayout.LabelField( "Pause on a nice moment and hit 📷 Still Now for full size stills of every shot." , EditorStyles.wordWrappedMiniLabel );
        }

        // moments triptychs are stills, one button each
        using ( new EditorGUI.DisabledScope( can == false || rig.Busy ) ) {
            for ( int i = 0; i < rig.shots.Count; i++ ) {
                CaptureShot s = rig.shots[i];

                if ( s.enabled && s.layout == CaptureShot.Layout.TriptychMoments ) {
                    if ( GUILayout.Button( "🖼  Moments Still: " + s.name ) ) rig.StartMomentsStill( i );
                }
            }
        }

        if ( take != null ) {
            int videoShots = 0;

            foreach ( var s in rig.shots ) {
                if ( s.enabled && s.camera != null && s.VideoAllowed ) videoShots++;
            }

            float framesOut = take.Duration / Mathf.Max( .01f , rig.replaySpeed ) * rig.frameRate;
            EditorGUILayout.LabelField( "Render: " + videoShots + " video shot(s), about " + Mathf.RoundToInt( framesOut ) + " frames each" +
                                        ( rig.replaySpeed < .999f ? " (" + rig.replaySpeed.ToString( "0.##" ) + "x slow motion)" : "" ) +
                                        ( rig.writeMp4 ? ", MP4" : "" ) + ( rig.writePngFrames ? ", PNG frames" : "" ) ,
                                        EditorStyles.wordWrappedMiniLabel );
        }
    }


    // ------------------------------------------------------------------ previews

    void DrawPreviews( CaptureRig rig )
    {
        showPreviews = Foldout( showPreviews , "Previews" );

        if ( showPreviews == false ) return;

        EditorGUILayout.PropertyField( rigObject.FindProperty( "livePreview" ) , new GUIContent( "Live Preview While Flying" ) );

        float width = EditorGUIUtility.currentViewWidth - 30f;
        float col   = Mathf.Max( 120f , ( width - 10f ) / 2f );
        int   n     = 0;

        EditorGUILayout.BeginHorizontal();

        foreach ( var s in rig.shots ) {
            if ( s.enabled == false || s.output == null ) continue;

            float aspect = (float)s.output.width / s.output.height;
            float h      = Mathf.Min( col / aspect , 260f );
            float w      = h * aspect;

            EditorGUILayout.BeginVertical( GUILayout.Width( col ) );
            Rect r = GUILayoutUtility.GetRect( w , h , GUILayout.Width( w ) , GUILayout.Height( h ) );
            EditorGUI.DrawPreviewTexture( r , s.output );
            EditorGUILayout.LabelField( s.name , EditorStyles.miniLabel , GUILayout.Width( col ) );
            EditorGUILayout.EndVertical();

            n++;

            if ( n % 2 == 0 ) {
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.BeginHorizontal();
            }
        }

        EditorGUILayout.EndHorizontal();

        if ( n == 0 ) {
            EditorGUILayout.LabelField( "Previews show up during a Preview replay, or while flying with Live Preview on." , EditorStyles.wordWrappedMiniLabel );
        }
    }


    // ------------------------------------------------------------------ settings

    void DrawSettings( CaptureRig rig )
    {
        showSettings = Foldout( showSettings , "Settings" );

        if ( showSettings == false ) return;

        using ( new EditorGUI.DisabledScope( rig.Busy ) ) {
            Prop( "frameRate" );
            Prop( "replaySpeed" );
            Prop( "settleFrames" );
            Prop( "smoothGameCamera" );
            Prop( "superSample" );
            Prop( "previewScale" );
            Prop( "writeMp4" );
            Prop( "writePngFrames" );
            Prop( "flipVideo" );
            Prop( "outputFolder" );
            Prop( "saveTakesToDisk" );
            Prop( "maxTakeSeconds" );
            Prop( "listenWithoutWindow" );
        }
    }


    // ------------------------------------------------------------------ shots

    void DrawShots( CaptureRig rig )
    {
        showShots = Foldout( showShots , "Shots (" + rig.shots.Count + ")" );

        if ( showShots == false ) return;

        SerializedProperty list = rigObject.FindProperty( "shots" );

        using ( new EditorGUI.DisabledScope( rig.Busy ) ) {
            for ( int i = 0; i < list.arraySize; i++ ) {
                SerializedProperty s    = list.GetArrayElementAtIndex( i );
                CaptureShot        shot = i < rig.shots.Count ? rig.shots[i] : null;

                EditorGUILayout.BeginVertical( EditorStyles.helpBox );
                EditorGUILayout.BeginHorizontal();

                SerializedProperty enabled = s.FindPropertyRelative( "enabled" );
                enabled.boolValue = EditorGUILayout.Toggle( enabled.boolValue , GUILayout.Width( 16 ) );

                s.isExpanded = EditorGUILayout.Foldout( s.isExpanded ,
                        s.FindPropertyRelative( "name" ).stringValue + "   —   " + ( shot != null ? shot.Describe() : "" ) , true );

                if ( GUILayout.Button( "✕" , GUILayout.Width( 22 ) ) ) {
                    list.DeleteArrayElementAtIndex( i );
                    break;
                }

                EditorGUILayout.EndHorizontal();

                if ( s.isExpanded ) {
                    EditorGUI.indentLevel++;
                    Rel( s , "name" );
                    Rel( s , "aspect" );

                    if ( shot != null && shot.aspect == CaptureShot.Aspect.Custom ) {
                        Rel( s , "customSize" );
                    } else {
                        Rel( s , "shortSide" );
                    }

                    Rel( s , "layout" );

                    if ( shot != null && shot.layout != CaptureShot.Layout.Single ) {
                        Rel( s , "arrangement" );
                        Rel( s , "gap" );
                        Rel( s , "gapColor" );
                    }

                    Rel( s , "camera" , shot != null && shot.layout == CaptureShot.Layout.TriptychAngles ? "Angle A" : "Angle" );

                    if ( shot != null && shot.layout == CaptureShot.Layout.TriptychAngles ) {
                        Rel( s , "cameraB" , "Angle B" );
                        Rel( s , "cameraC" , "Angle C" );
                    }

                    if ( shot != null && shot.layout == CaptureShot.Layout.TriptychMoments ) {
                        Rel( s , "momentTimes" , "Moments (0-1)" );
                    }

                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.BeginHorizontal();

            if ( GUILayout.Button( "+ Single" ) ) AddShot( rig , "Shot" , CaptureShot.Aspect.Landscape_16x9 , CaptureShot.Layout.Single );
            if ( GUILayout.Button( "+ Vertical 9:16" ) ) AddShot( rig , "Vertical" , CaptureShot.Aspect.Portrait_9x16 , CaptureShot.Layout.Single );
            if ( GUILayout.Button( "+ Triptych" ) ) AddShot( rig , "Triptych" , CaptureShot.Aspect.Landscape_16x9 , CaptureShot.Layout.TriptychAngles );
            if ( GUILayout.Button( "+ Moments" ) ) AddShot( rig , "Moments" , CaptureShot.Aspect.Landscape_16x9 , CaptureShot.Layout.TriptychMoments );

            EditorGUILayout.EndHorizontal();
        }
    }


    void AddShot( CaptureRig rig , string name , CaptureShot.Aspect aspect , CaptureShot.Layout layout )
    {
        rigObject.ApplyModifiedProperties();
        Undo.RecordObject( rig , "Add Capture Shot" );

        CaptureCamera first = rig.GetComponentInChildren<CaptureCamera>();

        rig.shots.Add( new CaptureShot { name = name , aspect = aspect , layout = layout , camera = first } );
        Dirty( rig );
        rigObject.Update();
    }


    // ------------------------------------------------------------------ angles

    void DrawAngles( CaptureRig rig )
    {
        CaptureCamera[] all = FindObjectsOfType<CaptureCamera>();

        showAngles = Foldout( showAngles , "Angles (" + all.Length + ")" );

        if ( showAngles == false ) return;

        if ( EditorApplication.isPlaying ) {
            EditorGUILayout.HelpBox( "In play mode: angles you add or move here are lost when you stop. Set them up out of play mode to keep them." , MessageType.Warning );
        }

        foreach ( var cam in all ) {
            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.LabelField( cam.name , GUILayout.MinWidth( 100 ) );

            EditorGUI.BeginChangeCheck();
            var mode = (CaptureCamera.Mode)EditorGUILayout.EnumPopup( cam.mode , GUILayout.Width( 95 ) );

            if ( EditorGUI.EndChangeCheck() ) {
                Undo.RecordObject( cam , "Capture Angle Mode" );
                cam.mode = mode;
                Dirty( cam );
            }

            if ( GUILayout.Button( "Select" , GUILayout.Width( 52 ) ) ) Selection.activeGameObject = cam.gameObject;

            using ( new EditorGUI.DisabledScope( cam.mode != CaptureCamera.Mode.Tripod ) ) {
                if ( GUILayout.Button( new GUIContent( "To View" , "Put this tripod where the Scene view camera is" ) , GUILayout.Width( 58 ) ) ) {
                    MoveToSceneView( cam.transform );
                }
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.Space( 2 );
        EditorGUILayout.LabelField( "Add an angle:" , EditorStyles.miniBoldLabel );
        EditorGUILayout.BeginHorizontal();

        if ( GUILayout.Button( new GUIContent( "Tripod Here" , "A tripod where the Scene view camera is" ) ) ) {
            var c = AddAngle( rig , "Tripod" , CaptureCamera.Mode.Tripod );
            MoveToSceneView( c.transform );
            c.autoZoom = true;
        }

        if ( GUILayout.Button( "Chase" ) ) AddAngle( rig , "Chase" , CaptureCamera.Mode.Drone );

        if ( GUILayout.Button( "Front" ) ) {
            var c = AddAngle( rig , "Front (face)" , CaptureCamera.Mode.Drone );
            c.droneOffset = new Vector3( 0f , .4f , 4f );
            c.lookSpeed   = 6f;
        }

        if ( GUILayout.Button( "Side" ) ) {
            var c = AddAngle( rig , "Side" , CaptureCamera.Mode.Drone );
            c.droneOffset = new Vector3( 6f , .5f , 0f );
        }

        EditorGUILayout.EndHorizontal();
        EditorGUILayout.BeginHorizontal();

        if ( GUILayout.Button( "Orbit" ) ) AddAngle( rig , "Orbit" , CaptureCamera.Mode.Orbit );

        if ( GUILayout.Button( "Flyby" ) ) {
            var c = AddAngle( rig , "Flyby" , CaptureCamera.Mode.Flyby );
            c.autoZoom = true;
        }

        if ( GUILayout.Button( "Game Camera" ) ) AddAngle( rig , "Game Camera" , CaptureCamera.Mode.GameCamera );

        EditorGUILayout.EndHorizontal();
    }


    static CaptureCamera AddAngle( CaptureRig rig , string name , CaptureCamera.Mode mode )
    {
        var go = new GameObject( name );
        Undo.RegisterCreatedObjectUndo( go , "Add Capture Angle" );
        go.transform.SetParent( rig.transform , false );

        var c = go.AddComponent<CaptureCamera>();
        c.mode = mode;

        Selection.activeGameObject = go;
        Dirty( rig );
        return c;
    }


    static void MoveToSceneView( Transform t )
    {
        SceneView view = SceneView.lastActiveSceneView;

        if ( view == null || view.camera == null ) return;

        Undo.RecordObject( t , "Move Capture Angle" );
        t.SetPositionAndRotation( view.camera.transform.position , view.camera.transform.rotation );
        Dirty( t );
    }


    // ------------------------------------------------------------------ starter rig

    static void CreateRig()
    {
        var go = new GameObject( "Capture Rig" );
        Undo.RegisterCreatedObjectUndo( go , "Create Capture Rig" );
        var rig = go.AddComponent<CaptureRig>();

        CaptureCamera game  = Make( go , "Game Camera" , CaptureCamera.Mode.GameCamera );
        CaptureCamera chase = Make( go , "Chase" , CaptureCamera.Mode.Drone );

        CaptureCamera front = Make( go , "Front (face)" , CaptureCamera.Mode.Drone );
        front.droneOffset = new Vector3( 0f , .4f , 4f );
        front.lookSpeed   = 6f;

        CaptureCamera orbit = Make( go , "Orbit" , CaptureCamera.Mode.Orbit );

        CaptureCamera flyby = Make( go , "Flyby" , CaptureCamera.Mode.Flyby );
        flyby.autoZoom = true;

        CaptureCamera tripod = Make( go , "Tripod" , CaptureCamera.Mode.Tripod );
        tripod.autoZoom = true;
        MoveToSceneView( tripod.transform );

        rig.shots = new List<CaptureShot>
        {
            new CaptureShot { name = "Game 16x9" , camera = game },
            new CaptureShot { name = "Chase 9x16" , aspect = CaptureShot.Aspect.Portrait_9x16 , camera = chase },
            new CaptureShot
            {
                name = "Triptych 16x9" , layout = CaptureShot.Layout.TriptychAngles ,
                camera = game , cameraB = flyby , cameraC = front , gap = 8
            },
            new CaptureShot
            {
                name = "Triptych 9x16" , enabled = false , aspect = CaptureShot.Aspect.Portrait_9x16 ,
                layout = CaptureShot.Layout.TriptychAngles , arrangement = CaptureShot.Arrangement.Stacked ,
                camera = chase , cameraB = flyby , cameraC = front , gap = 8
            },
            new CaptureShot { name = "Flyby Cinema" , enabled = false , aspect = CaptureShot.Aspect.Cinema_239x1 , camera = flyby },
            new CaptureShot { name = "Orbit Square" , enabled = false , aspect = CaptureShot.Aspect.Square_1x1 , camera = orbit },
            new CaptureShot { name = "Moments" , layout = CaptureShot.Layout.TriptychMoments , camera = chase , gap = 8 },
        };

        Selection.activeGameObject = go;
        Dirty( rig );
    }


    static CaptureCamera Make( GameObject parent , string name , CaptureCamera.Mode mode )
    {
        var go = new GameObject( name );
        go.transform.SetParent( parent.transform , false );
        var c = go.AddComponent<CaptureCamera>();
        c.mode = mode;
        return c;
    }


    // ------------------------------------------------------------------ little helpers

    static void Dirty( Object o )
    {
        EditorUtility.SetDirty( o );

        if ( EditorApplication.isPlaying == false ) {
            var comp = o as Component;

            if ( comp != null ) EditorSceneManager.MarkSceneDirty( comp.gameObject.scene );
        }
    }


    void Prop( string name )
    {
        SerializedProperty p = rigObject.FindProperty( name );

        if ( p != null ) EditorGUILayout.PropertyField( p );
    }


    static void Rel( SerializedProperty parent , string name , string label = null )
    {
        SerializedProperty p = parent.FindPropertyRelative( name );

        if ( p == null ) return;

        if ( label != null ) EditorGUILayout.PropertyField( p , new GUIContent( label ) , true );
        else EditorGUILayout.PropertyField( p , true );
    }


    static void Header( string text )
    {
        EditorGUILayout.Space( 6 );
        EditorGUILayout.LabelField( text , EditorStyles.boldLabel );
    }


    static bool Foldout( bool open , string text )
    {
        EditorGUILayout.Space( 6 );
        return EditorGUILayout.Foldout( open , text , true , EditorStyles.foldoutHeader );
    }
}
