using System;
using System.Collections.Generic;
using LivingBirds;
using UnityEditor;
using UnityEngine;

namespace CrystalBirds
{
// Bird Island > Birds > How to make birds
//
// Shows how to make a bird , change it , put it in a scene and paint it on the land. Every step has a button that does it.
// All of them are about the bird in the picture.
public class CrystalBirdGuide : EditorWindow
{
    [MenuItem( "Bird Island/Birds/How to make birds" , false , -40 )]
    static void Open() { Open( Selection.activeObject as CrystalBirdSO ); }
    public static void Open( CrystalBirdSO about )
    {
        var w = GetWindow<CrystalBirdGuide>( "How to make birds" );
        w.minSize = new Vector2( 380 , 460 );
        if ( about != null ) { w.bird = about; if ( w.tab == 0 ) w.tab = 1; }
        w.Show();
    }

    static readonly string[] TABS = { "New bird" , "Change it" , "Put it in" , "Paint it" , "What it wants" , "Other birds" };

    [SerializeField] int           tab;
    [SerializeField] CrystalBirdSO bird;
    [SerializeField] string        called = "";
    [SerializeField] int           howMany = 40;
    [SerializeField] MarkOf        what = MarkOf.Flowers;
    [SerializeField] Vector2       at;
    [SerializeField] int           open = 1;        // which parts of Change it are open , a bit each

    readonly CrystalBirdPreview picture = new CrystalBirdPreview();
    List<CrystalBirdSO> all;
    SerializedObject    numbers;
    int                 step;
    GUIStyle            number , words , title;

    void OnEnable()        { Undo.undoRedoPerformed += Again; }
    void OnDisable()       { Undo.undoRedoPerformed -= Again; picture.Clear(); }
    void OnProjectChange() { all = null; Again(); }
    void Again()           { picture.old = true; Repaint(); }

    void OnGUI()
    {
        if ( all == null || all.Count == 0 || all.Exists( b => b == null ) ) all = CrystalBirdMenu.All();
        if ( all.Count == 0 ) {
            EditorGUILayout.HelpBox( "There are no crystal birds in the project." , MessageType.None );
            if ( GUILayout.Button( "Bring them back" ) ) { EditorApplication.ExecuteMenuItem( "Bird Island/Birds/Bring back missing crystal birds" ); all = null; GUIUtility.ExitGUI(); }
            return;
        }
        if ( bird == null ) bird = all[0];
        if ( words == null ) {
            words  = new GUIStyle( EditorStyles.label )     { wordWrap = true , fontSize = 13 , alignment = TextAnchor.MiddleLeft };
            number = new GUIStyle( EditorStyles.boldLabel ) { fontSize = 20 , alignment = TextAnchor.MiddleCenter };
            title  = new GUIStyle( EditorStyles.boldLabel ) { fontSize = 16 , alignment = TextAnchor.MiddleCenter };
        }

        Picture();
        tab  = GUILayout.SelectionGrid( tab , TABS , position.width < 560f ? 3 : 6 , GUILayout.Height( position.width < 560f ? 50 : 26 ) );
        step = 0;
        GUILayout.Space( 6 );
        at = EditorGUILayout.BeginScrollView( at );
        switch ( tab ) {
            case 0: New();    break;
            case 1: Change(); break;
            case 2: PutIn();  break;
            case 3: Paint();  break;
            case 4: Wants();  break;
            case 5: Others(); break;
        }
        EditorGUILayout.EndScrollView();
    }

    // ── the bird all of this is about ────────────────────────────────────────────────────────────
    void Picture()
    {
        Rect r = GUILayoutUtility.GetRect( 200 , 170 , GUILayout.ExpandWidth( true ) );
        if ( picture.Draw( r , bird , GUIStyle.none , true ) ) Repaint();
        using ( new EditorGUILayout.HorizontalScope() ) {
            if ( GUILayout.Button( "<" , GUILayout.Width( 34 ) , GUILayout.Height( 24 ) ) ) Go( -1 );
            GUILayout.Label( bird.name , title , GUILayout.Height( 24 ) );
            if ( GUILayout.Button( ">" , GUILayout.Width( 34 ) , GUILayout.Height( 24 ) ) ) Go( 1 );
        }
        var picked = (CrystalBirdSO)EditorGUILayout.ObjectField( bird , typeof( CrystalBirdSO ) , false );
        if ( picked != null ) bird = picked;
        GUILayout.Space( 4 );
    }
    void Go( int by )
    {
        int i = all.IndexOf( bird );
        bird = all[( ( i < 0 ? 0 : i + by ) + all.Count ) % all.Count];
        GUI.FocusControl( null );
    }

    // ── one step: what to do , and the button that does it ───────────────────────────────────────
    void Step( string say , string button = null , Action does = null , bool can = true ) { Step( say , button == null ? null : new[] { button } , i => does() , can ); }
    void Step( string say , string[] buttons , Action<int> does , bool can = true )
    {
        using ( new EditorGUILayout.VerticalScope( EditorStyles.helpBox ) ) {
            using ( new EditorGUILayout.HorizontalScope() ) {
                GUILayout.Label( ( ++step ).ToString() , number , GUILayout.Width( 30 ) , GUILayout.MinHeight( 30 ) );
                GUILayout.Label( say , words , GUILayout.MinHeight( 30 ) );
            }
            if ( buttons == null ) return;
            using ( new EditorGUILayout.HorizontalScope() ) using ( new EditorGUI.DisabledScope( !can ) ) {
                GUILayout.Space( 34 );
                for ( int i = 0; i < buttons.Length; i++ ) if ( GUILayout.Button( buttons[i] , GUILayout.Height( 24 ) ) ) { does( i ); GUIUtility.ExitGUI(); }
            }
        }
    }
    static void Menu( string item ) { EditorApplication.ExecuteMenuItem( "Bird Island/Birds/" + item ); }
    static bool Still { get { return !Application.isPlaying; } }

    // ── New bird ─────────────────────────────────────────────────────────────────────────────────
    void New()
    {
        Step( "Find a bird that's close to what you want , with the arrows under the picture. Any landing , walk or way of flying works on any of them." );
        using ( new EditorGUILayout.HorizontalScope() ) { GUILayout.Space( 34 ); called = EditorGUILayout.TextField( "Name yours" , called ); }
        Step( "Make it. It starts as a copy , and the first one stays as it is." , "Make my own from " + bird.name , () => {
            bird = CrystalBirdMenu.Copy( bird , called );
            called = ""; all = null; tab = 1;
        } );
        Step( "Change it until it's yours." , "Change it" , () => tab = 1 );
    }

    // ── Change it ────────────────────────────────────────────────────────────────────────────────
    void Change()
    {
        if ( numbers == null || numbers.targetObject != bird ) numbers = new SerializedObject( bird );
        numbers.Update();
        EditorGUI.BeginChangeCheck();
        float was = EditorGUIUtility.labelWidth; EditorGUIUtility.labelWidth = 150f;

        if ( Part( 0 , "What it does" ) ) {
            One( "flies" , "Flies" ); One( "landing" , "Lands" ); One( "walk" , "Walks" ); One( "takeOff" , "Takes off" ); One( "sits" , "Sits" );
            if ( CrystalTree.Off( bird.sits ) ) One( "holdsOn" , "Holds on" );
            One( "flocks" , "In a flock" ); One( "swims" , "In the water" ); One( "eats" , "Eats" ); One( "hunts" , "Hunts" );
            if ( bird.hunts != Hunts.WhatIsThere ) One( "hunting.every" , "Every so many seconds" );
            if ( bird.hunts == Hunts.Fishes ) { One( "hunting.from" , "Falls from , meters" ); One( "hunting.hangs" , "Hangs there first" ); }
            One( "fright" , "When it's scared" ); One( "shows" , "Shows off" );
        }
        if ( Part( 5 , "When you come close" ) ) {
            One( "wakes" , "It" );
            if ( bird.wakes != Wakes.ByItself ) { One( "waking.within" , "When you're this near" ); One( "waking.others" , "And the ones beside it" ); }
            if ( CrystalBird.Downhill( bird ) ) { One( "waking.pops" , "Pops up this hard" ); One( "waking.bounce" , "Bouncy" ); }
            One( "upWhen" , "Awake" ); One( "chase.runs" , "Runs when you chase it" );
            if ( bird.chase.runs ) { One( "chase.within" , "When you're this close" ); One( "chase.breath" , "Out of breath after , seconds" ); One( "chase.pace" , "As fast as you" ); One( "chase.jinks" , "Slips away" ); One( "chase.crystalsAtHome" , "Crystals for following it home" ); }
            One( "caught.canBe" , "You can catch it" );
            if ( bird.caught.canBe ) { One( "caught.crystals" , "Crystals for that" ); One( "caught.backAfter" , "Back after , seconds" ); }
        }
        if ( Part( 1 , "Its shape" ) ) {
            if ( bird.figure.stones.Length > 0 ) { One( "figure.longer" , "Longer" ); One( "figure.wider" , "Wider" ); One( "figure.thicker" , "Thicker" ); One( "figure.further" , "Further out" ); One( "figure.headSize" , "Head" ); One( "figure.late" , "Stiff to soft" ); }
            else {
                One( "body.length" , "Body" );
                if ( bird.wings.Length > 0 ) { One( "wings.Array.data[0].from" , "First feather points" ); One( "wings.Array.data[0].to" , "Last feather points" ); One( "wings.Array.data[0].held" , "Wings high or low" ); One( "wings.Array.data[0].droop" , "Tips droop" ); }
                One( "trail.length" , "Tail that trails" ); One( "feet.show" , "Feet" );
            }
            One( "lines" , "Line color" );
        }
        if ( Part( 2 , "How it moves" ) ) {
            One( "beat.perSecond" , "Beats a second" ); One( "beat.glides" , "Glides" ); One( "flight.speed" , "Speed" ); One( "flight.quick" , "Heavy to light" ); One( "flight.turnsTight" , "Tight turns" ); One( "flight.wind" , "Thrown by wind" );
            One( "touch.steps" , "Big steps" ); One( "touch.stepsInARow" , "Steps in a row" ); One( "touch.pauses" , "Pauses" );
        }
        if ( Part( 3 , "Its character" ) ) {
            One( "mind.nerves" , "Nerves" ); One( "mind.nosy" , "Nosy" ); One( "mind.sociable" , "Sociable" ); One( "mind.playful" , "Playful" ); One( "mind.fleesWithin" , "Flees when this near" ); One( "mind.together" , "How many fly with it" );
        }
        if ( Part( 4 , "Where it likes to be" ) ) {
            One( "around.roams" , "Gets around" ); One( "around.homeSize" , "Home , in meters" ); One( "likes.aboveGround" , "How high" ); One( "likes.valleysToRidges" , "Valleys to ridges" );
            One( "likes.forests" , "Forests" ); One( "likes.rivers" , "Rivers" ); One( "likes.openSea" , "Open sea" ); One( "likes.cliffs" , "Cliffs" ); One( "likes.flowers" , "Flowers" ); One( "likes.ruins" , "Ruins" );
        }

        EditorGUIUtility.labelWidth = was;
        numbers.ApplyModifiedProperties();
        if ( EditorGUI.EndChangeCheck() ) picture.old = true;

        GUILayout.Space( 4 );
        using ( new EditorGUILayout.HorizontalScope() ) {
            if ( GUILayout.Button( "Every feather and number" , GUILayout.Height( 24 ) ) ) { Selection.activeObject = bird; EditorGUIUtility.PingObject( bird ); }
            string first = CrystalBirdMenu.FirstMade( bird );
            if ( first != null && GUILayout.Button( "Back to how it was" , GUILayout.Height( 24 ) ) ) { Undo.RecordObject( bird , "Back to how it was" ); bird.DoesNothingAboutYou(); JsonUtility.FromJsonOverwrite( first , bird ); bird.changed++; EditorUtility.SetDirty( bird ); picture.old = true; GUIUtility.ExitGUI(); }
        }
        EditorGUILayout.HelpBox( "Do this while you play , and the ones that are flying change with it. It stays when you stop." , MessageType.None );
    }
    bool Part( int i , string name )
    {
        bool was = ( open & 1 << i ) != 0 , now = EditorGUILayout.Foldout( was , name , true , EditorStyles.foldoutHeader );
        if ( now != was ) open ^= 1 << i;
        return now;
    }
    void One( string path , string name )
    {
        SerializedProperty p = numbers.FindProperty( path );
        if ( p != null ) EditorGUILayout.PropertyField( p , new GUIContent( name , p.tooltip ) , true );
    }

    // ── Put it in ────────────────────────────────────────────────────────────────────────────────
    void PutIn()
    {
        Step( "Point the Scene view at where " + bird.name + " should be." );
        Step( "Put some there. You can bend the path with Unity's spline tool." , new[] { "A flock" , "In a cage" , "On a path" } , i => {
            if ( i == 0 ) CrystalBirdMenu.PutFlock( bird ); else if ( i == 1 ) CrystalBirdMenu.PutCage( bird ); else CrystalBirdMenu.PutOnAPath( bird );
        } , Still );
        Step( "Press Play. How many there are is on the thing you just made , under How Many." );
        Step( "To see them all , open the test scene. ] and [ change the bird in front of you , F3 counts them." , "Open crystal birds" , CrystalBirdMenu.OpenScene , Still );
    }

    // ── Paint it ─────────────────────────────────────────────────────────────────────────────────
    void Paint()
    {
        IslandData island = FindObjectOfType<IslandData>();
        if ( island == null || island.terrain == null ) {
            Step( "Open an island first. The painter has a list of them at the top." , "Open the painter" , TerrainPaintToolWindow.Open , Still );
            return;
        }
        PaintedBirds p = FindObjectOfType<PaintedBirds>();
        howMany = EditorGUILayout.IntSlider( "How many" , howMany , 1 , 400 );
        Step( "Paint where " + bird.name + ( CrystalBird.Swims( bird ) ? " lives. It swims , so paint over water." : " lives." ) , "Paint " + bird.name + " on " + island.name , () => {
            p = PaintedBirdsEditor.Make();
            PaintedBirds.Crystals r = p.crystals.Find( q => q.bird == bird );
            if ( r == null ) r = PaintedBirdsEditor.AddCrystals( p , bird , howMany , PaintedBirdsEditor.FreeBrush( p ) );
            if ( (int)r.paintedOn < 16 ) TerrainPaintToolWindow.OpenBirds( (int)r.paintedOn );
        } , Still );
        Step( "Drag over the ground in the Scene view. Darker paint gets more of them. Hold C to rub it out." );
        Step( "Press Set To Current in the painter , save the scene , and press Play." );
        Step( "Birds that only come once a task is done are painted as an area." , "Bird areas" , BirdManagerWindow.OpenAreas );
        if ( p == null || p.crystals.Count == 0 ) return;
        GUILayout.Space( 6 );
        GUILayout.Label( "Painted on " + island.name , EditorStyles.boldLabel );
        PaintedBirdsEditor.CrystalRows( p , null );
    }

    // ── What it wants ────────────────────────────────────────────────────────────────────────────
    void Wants()
    {
        Step( "Paint something to eat. They go looking for it." , "Paint food" , () => TerrainPaintToolWindow.OpenFood( 0 ) , Still );
        Step( "Paint flowers." , "Paint flowers" , () => TerrainPaintToolWindow.OpenPlants( 0 ) , Still );
        using ( new EditorGUILayout.HorizontalScope() ) { GUILayout.Space( 34 ); what = (MarkOf)EditorGUILayout.EnumPopup( "What is there" , what ); }
        Step( "Point the Scene view at a spot and say what it is , like a nest or ruins. Hills , cliffs , trees and water they see by themselves." , "Put it there" , () => CrystalBirdMenu.PutMark( what ) , Still );
        Step( "What " + bird.name + " likes and how it gets around is part of the bird." , "Change that" , () => { tab = 1; open |= 1 << 4; } );
        Step( "One flock can have its own stops and branches. Fill in Places and Perches on it." , "Show me a flock" , () => {
            CrystalBirdPlace f = FindObjectOfType<CrystalBirdPlace>();
            if ( f == null ) { ShowNotification( new GUIContent( "There's no flock in this scene yet" ) ); return; }
            Selection.activeGameObject = f.gameObject; EditorGUIUtility.PingObject( f );
        } );
    }

    // ── Other birds ──────────────────────────────────────────────────────────────────────────────
    void Others()
    {
        Step( "Thousands at once , like starlings and geese. Painted the same way , and they fly as crystal birds too. Who , on the thing you made , brings back the older ones." , "Painted birds" , () => Menu( "Paint birds on this island" ) , Still );
        Step( "A few that live in the land. They come out as crystal birds. Who , on the thing you made , brings back the older ones." , "Living birds" , () => Menu( "Put living birds in this scene" ) , Still );
        Step( "A new one of those: pick one in the Project window , then Make another like this." , "Show me them" , () => {
            List<LivingBirdSO> l = LivingBirdsMenu.All(); if ( l.Count == 0 ) return;
            EditorUtility.FocusProjectWindow(); Selection.activeObject = l[0]; EditorGUIUtility.PingObject( l[0] );
        } );
        Step( "A flock that follows a curve." , "On a curve" , () => Menu( "New flock on a curve" ) , Still );
        Step( "The older penguins , that slide to the sea and start again at the top. The crystal one is Slides to the sea." , "Place they come back to" , () => Menu( "New place birds come back to" ) , Still );
        Step( "Who's on this island , and follow one while you play." , "Bird manager" , BirdManagerWindow.Open );
    }
}
}
