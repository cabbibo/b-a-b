using System.Collections.Generic;
using UnityEngine;

namespace CrystalBirds
{
// Goes on the object that holds the cages , like MetaPreyController does in "BirdPrefabWorkspace": the same corner and the same key ( F3 ) ,
// for the crystal birds. How many there are , what they are up to , what it costs , and a line for each cage.
//
// ] and [ put the next or the one before in the cage in front of you , out of all the kinds there are.
public class CrystalBirdCages : MonoBehaviour
{
    public CrystalBirdGarden garden;

    [Header( "Display" )]
    public bool    show      = true;
    public KeyCode toggleKey = KeyCode.F3;
    [Tooltip( "Pixels from the top right corner." )]
    public Vector2 margin    = new Vector2( 10 , 10 );
    public int     width     = 360;

    [Header( "Another bird in the cage in front of you" )]
    public bool    canChange = true;
    public KeyCode nextKey   = KeyCode.RightBracket;
    public KeyCode beforeKey = KeyCode.LeftBracket;

    class Line { public string name , kind; public int all , flying , coming , down , under; }
    readonly List<Line> lines = new List<Line>();
    int all , flying , coming , down , under;

    void Update()
    {
        if ( garden == null ) return;
        if ( Input.GetKeyDown( toggleKey ) ) show = !show;
        if ( canChange && ( Input.GetKeyDown( nextKey ) || Input.GetKeyDown( beforeKey ) ) ) Next( Input.GetKeyDown( nextKey ) ? 1 : -1 );
        if ( show ) Count();
    }

    void Count()
    {
        lines.Clear(); all = flying = coming = down = under = 0;
        foreach ( CrystalBirdPlace p in CrystalBirdPlace.All ) {
            if ( p.homes.Count == 0 ) continue;
            var l = new Line { name = p.name , kind = p.homes[0].kind.name };
            foreach ( CrystalBirdGarden.Home h in p.homes ) foreach ( CrystalBird b in h.flock.birds ) { l.all++; if ( b.sub ) l.under++; else if ( b.down ) l.down++; else if ( b.coming ) l.coming++; else l.flying++; }
            all += l.all; flying += l.flying; coming += l.coming; down += l.down; under += l.under;
            lines.Add( l );
        }
        lines.Sort( ( a , b ) => string.CompareOrdinal( a.name , b.name ) );
    }

    // the cage you look at: near , and in the middle of the view
    public CrystalBirdPlace InFront()
    {
        Camera cam = Camera.main; if ( cam == null ) return null;
        CrystalBirdPlace to = null; float best = 1e9f;
        foreach ( CrystalBirdPlace p in CrystalBirdPlace.All ) {
            Vector3 d = ( p.box != null ? p.box.position : p.transform.position ) - cam.transform.position; float far = d.magnitude;
            float s = far * ( far < 60f ? 1f : 1.6f - Vector3.Dot( d / far , cam.transform.forward ) );
            if ( s < best ) { best = s; to = p; }
        }
        return to;
    }
    List<CrystalBirdSO> known;
    void Next( int by )
    {
        CrystalBirdPlace p = InFront(); if ( p == null ) return;
        if ( known == null ) { known = new List<CrystalBirdSO>( garden.kinds ); foreach ( CrystalBirdSO q in Resources.LoadAll<CrystalBirdSO>( "DesignConfigs/GemBirds" ) ) if ( !known.Contains( q ) ) known.Add( q ); }      // and the ones you made
        int n = known.Count , i = known.IndexOf( p.kind );
        for ( int k = 0; k < n; k++ ) {
            i = ( i + by + n ) % n;
            CrystalBirdSO q = known[i];
            if ( q != null && q != p.kind && garden.Suits( q , p ) ) { p.Change( q ); return; }
        }
    }

    void OnGUI()
    {
        if ( !show || garden == null ) return;
        GUILayout.BeginArea( new Rect( Screen.width - width - (int)margin.x , margin.y , width , Screen.height - margin.y - 10 ) );
        GUI.Box( new Rect( 0 , 0 , width , LINE * ( 8 + lines.Count ) + 12 ) , "" );
        GUILayout.Space( 4 );
        double ms = garden.livingMs + garden.drawingMs;
        Label( "<b>CRYSTAL BIRDS</b>   " + lines.Count + " cages" );
        Label( "<b>Birds:</b> " + all );
        Label( "<color=#55dd55>Flying " + flying + "</color>   <color=#ffff55>Landing " + coming + "</color>   <color=#ff8800>Down " + down + "</color>   <color=#55ddff>Under water " + under + "</color>" );
        Label( "Living <b>" + garden.livingMs.ToString( "0.00" ) + " ms</b>   drawing <b>" + garden.drawingMs.ToString( "0.00" ) + " ms</b>   all <color=" + ( ms > 4 ? "#ff5555" : "#55dd55" ) + "><b>" + ms.ToString( "0.00" ) + " ms</b></color>" );
        Label( "<b>── Per cage ──</b>" );
        foreach ( Line l in lines ) Label( l.name + ": <b>" + l.kind + "</b>  " + l.all + "  <color=#55dd55>" + l.flying + "</color>/<color=#ffff55>" + l.coming + "</color>/<color=#ff8800>" + l.down + "</color>" + ( l.under > 0 ? "/<color=#55ddff>" + l.under + "</color>" : "" ) );
        Label( "<size=10>[" + toggleKey + " to toggle]  flying/landing/down" + ( canChange ? "     ] and [  another bird in the cage in front of you" : "" ) + "</size>" );
        GUILayout.EndArea();
    }
    const float LINE = 18f;
    GUIStyle rich;
    void Label( string s )
    {
        if ( rich == null ) { rich = new GUIStyle( GUI.skin.label ) { richText = true , wordWrap = false }; rich.normal.textColor = Color.white; }
        GUILayout.Label( s , rich );
    }
}
}
