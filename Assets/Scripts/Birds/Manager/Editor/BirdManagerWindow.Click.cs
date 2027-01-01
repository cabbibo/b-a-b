using System.Collections.Generic;
using CrystalBirds;
using UnityEditor;
using UnityEngine;

namespace LivingBirds
{
// Click a bird in the Scene view to select it. They aren't objects , they're only drawn , so Unity can't find them by itself.
//   Click          rings it , selects the flock , cage or painter it's from , and the bird manager tells you about it
//   Double click   follows it
// Handles and brushes that are under the mouse go first. Off and on: at the top of the "In the scene" tab.
public partial class BirdManagerWindow
{
    const string CLICKS = "BirdManager.ClickBirds";
    const float  REACH  = 6f;           // this many pixels next to it still counts

    static readonly int CLICK = "Click a bird".GetHashCode();
    static readonly List<BirdGroup> there = new List<BirdGroup>();
    static readonly List<BirdPick>  each  = new List<BirdPick>();
    static bool      clicks = true , hasUnder;
    static BirdPick  under;
    static BirdGroup underOf;
    static Vector2   mouseWas;
    static double    groupsAgain , underAgain;
    Object chosen; bool clicked;        // what was selected along with it

    [InitializeOnLoadMethod]
    static void Clicks()
    {
        clicks = EditorPrefs.GetBool( CLICKS , true );
        SceneView.duringSceneGui += Click;
        Selection.selectionChanged += Elsewhere;
    }

    static void ClickToggle()
    {
        bool now = EditorGUILayout.ToggleLeft( "Click birds in the Scene view to select them" , clicks );
        if ( now != clicks ) EditorPrefs.SetBool( CLICKS , clicks = now );
    }

    static void Click( SceneView v )
    {
        int   id = GUIUtility.GetControlID( CLICK , FocusType.Passive );
        Event e  = Event.current;
        if ( !clicks ) return;

        if ( e.type == EventType.Layout ) {
            if ( mouseOverWindow != v || e.alt || Tools.viewToolActive || Tools.current == Tool.None || Tools.current == Tool.Custom ) { hasUnder = false; return; }
            double now = EditorApplication.timeSinceStartup;
            if ( now > underAgain || ( e.mousePosition - mouseWas ).sqrMagnitude > 4f ) {
                underAgain = now + .1; mouseWas = e.mousePosition;
                hasUnder = Under( v.camera , e.mousePosition ) && !TerrainPaintToolWindow.Brushing && !WindLayersWindow.Brushing;
            }
            if ( hasUnder ) HandleUtility.AddControl( id , 4.5f );      // before empty space ( 5 ) , after any handle you're on
            return;
        }

        if ( e.type != EventType.MouseDown || e.button != 0 || e.alt || e.shift || e.control || e.command || !hasUnder || HandleUtility.nearestControl != id ) return;
        bool isOpen = HasOpenInstances<BirdManagerWindow>();
        var  w      = GetWindow<BirdManagerWindow>( "Bird manager" , false );
        if ( !isOpen ) w.minSize = new Vector2( 340 , 300 );
        w.tab = SCENE; w.one = under; w.lit = underOf.kind; w.hasOne = w.clicked = true; w.following = false;
        Selection.activeObject = w.chosen = underOf.from;
        if ( e.clickCount == 2 ) w.Follow();
        w.Repaint(); v.Repaint();
        e.Use();
    }

    // you selected something else , or nothing
    static void Elsewhere()
    {
        foreach ( BirdManagerWindow w in Resources.FindObjectsOfTypeAll<BirdManagerWindow>() ) {
            if ( !w.clicked || Selection.activeObject == w.chosen ) continue;
            w.clicked = w.hasOne = w.following = false; w.lit = "";
            w.Repaint(); SceneView.RepaintAll();
        }
    }

    // the nearest one under the mouse
    static bool Under( Camera cam , Vector2 mouse )
    {
        if ( EditorApplication.timeSinceStartup > groupsAgain ) {
            groupsAgain = EditorApplication.timeSinceStartup + .5;
            there.Clear();
            foreach ( IBirdHost h in BirdManager.Hosts ) if ( Application.isPlaying || FliesWhileYouEdit( h ) ) h.Groups( there );
        }
        Ray   ray  = HandleUtility.GUIPointToWorldRay( mouse );
        float best = float.MaxValue , wide = 0f;
        foreach ( BirdGroup g in there ) {
            if ( g.host is CrystalHost && g.state == "far" ) continue;          // those aren't drawn
            // is the flock anywhere near ? It may have moved a little since we asked
            Vector3 to = g.middle - ray.origin;
            if ( Vector3.Cross( ray.direction , to ).magnitude > g.radius + 10f + to.magnitude * .02f ) continue;
            each.Clear();
            g.host.Birds( g.what , each , 1000 );
            foreach ( BirdPick p in each ) {
                if ( !BirdManager.Shows( g.kind , p.bird ) || !p.host.Where( p , out BirdSpot s ) ) continue;
                float far = Vector3.Dot( s.pos - cam.transform.position , cam.transform.forward );
                if ( far < cam.nearClipPlane || far > best ) continue;
                float pixels = s.size * .35f / HandleUtility.GetHandleSize( s.pos ) * 80f;      // a handle is 80 pixels
                if ( Vector2.Distance( mouse , HandleUtility.WorldToGUIPoint( s.pos ) ) > pixels + REACH ) continue;
                best = far; wide = s.size; under = p; underOf = g;
            }
        }
        if ( best == float.MaxValue ) return false;
        // not through a hill
        float upTo = best / Mathf.Max( .1f , Vector3.Dot( ray.direction , cam.transform.forward ) ) - wide - .5f;
        if ( upTo > 0f ) foreach ( Terrain t in Terrain.activeTerrains ) if ( t.TryGetComponent( out TerrainCollider c ) && c.Raycast( ray , out _ , upTo ) ) return false;
        return true;
    }
}
}
