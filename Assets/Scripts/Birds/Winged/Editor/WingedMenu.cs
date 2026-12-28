using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LivingBirds
{
// Bird Island > Birds > Winged. Puts one in front of the Scene view.
public static class WingedMenu
{
    const string M = "Bird Island/Birds/Winged/";

    [MenuItem( M + "Try all five here ( makes a cave , a hall and a hive )" , priority = 200 )]
    static void TryAll()
    {
        Vector3 at = Front( 45f );
        float   sea = SeaHeight();
        Vector3 up  = new Vector3( 0f , Mathf.Max( at.y , sea + 1f ) , 0f );
        var root = new GameObject( "Winged test place" );
        Undo.RegisterCreatedObjectUndo( root , "Winged test place" );
        root.transform.position = new Vector3( at.x , up.y , at.z );
        Transform t = root.transform;
        Material rock = Paint( new Color( .32f , .28f , .46f ) ) , stone = Paint( new Color( .78f , .68f , .52f ) );

        // a cave: floor , walls , roof , one way in and a hole to the sky. Pillars to steer round
        Transform cave = Group( "Cave" , t , new Vector3( -26f , 0f , 0f ) );
        Box( cave , rock , new Vector3( 0f , -.5f , 0f )   , new Vector3( 26f , 1f , 26f ) );
        Box( cave , rock , new Vector3( -13f , 8f , 0f )   , new Vector3( 1f , 17f , 26f ) );
        Box( cave , rock , new Vector3( 0f , 8f , 13f )    , new Vector3( 26f , 17f , 1f ) );
        Box( cave , rock , new Vector3( 0f , 8f , -13f )   , new Vector3( 26f , 17f , 1f ) );
        Box( cave , rock , new Vector3( 13f , 12f , 0f )   , new Vector3( 1f , 9f , 26f ) );
        Box( cave , rock , new Vector3( 13f , 4f , 9f )    , new Vector3( 1f , 8f , 8f ) );
        Box( cave , rock , new Vector3( 13f , 4f , -9f )   , new Vector3( 1f , 8f , 8f ) );
        Box( cave , rock , new Vector3( 0f , 17f , 5f )    , new Vector3( 26f , 1f , 16f ) );
        Box( cave , rock , new Vector3( 5f , 17f , -8f )   , new Vector3( 16f , 1f , 10f ) );
        Pole( cave , rock , new Vector3( -5f , 8f , 4f ) , 1.6f , 17f );
        Pole( cave , rock , new Vector3( 5f , 8f , -5f ) , 1.3f , 17f );
        Space( cave , new Vector3( 0f , 11f , 0f ) , new Vector3( 46f , 34f , 46f ) , 1f );
        Home( "Bats" , cave , new Vector3( 0f , 10f , 0f ) , WingedHome.Lives.Bats , 40 , 13f );

        // a hall of columns
        Transform hall = Group( "Hall" , t , new Vector3( 18f , 0f , 0f ) );
        Box( hall , stone , new Vector3( 0f , -.5f , 0f ) , new Vector3( 38f , 1f , 28f ) );
        for ( int i = 0; i < 5; i++ ) for ( int j = 0; j < 4; j++ ) Pole( hall , stone , new Vector3( -15f + i * 7.5f , 6f , -11f + j * 7.35f ) , 1f , 12f );
        for ( int j = 0; j < 4; j++ ) Box( hall , stone , new Vector3( 0f , 13.2f , -11f + j * 7.35f ) , new Vector3( 32.5f , 2.6f , 1.9f ) );
        Box( hall , stone , new Vector3( 0f , 15f , 0f ) , new Vector3( 34f , 1f , 26f ) );
        Space( hall , new Vector3( 0f , 11f , 0f ) , new Vector3( 64f , 30f , 54f ) , 1f );
        Home( "Cliff swallows" , hall , new Vector3( 0f , 9f , 0f ) , WingedHome.Lives.CliffSwallows , 28 , 16f );

        // bees between them , on whatever ground is there
        Transform bees = Home( "Bees" , t , new Vector3( -4f , 2f , -24f ) , WingedHome.Lives.Bees , 30 , 22f ).transform;
        Box( t , Paint( new Color( .36f , .5f , .2f ) ) , new Vector3( -4f , -.5f , -30f ) , new Vector3( 44f , 1f , 30f ) );
        Transform tree = Group( "Tree" , t , new Vector3( 8f , 0f , -34f ) );
        Pole( tree , Paint( new Color( .4f , .28f , .2f ) ) , new Vector3( 0f , 3f , 0f ) , .4f , 7f );
        Box( tree , Paint( new Color( .4f , .28f , .2f ) ) , new Vector3( -1.8f , 5.6f , 0f ) , new Vector3( 4f , .35f , .35f ) );
        WingedHome swarm = Home( "Swarm" , t , new Vector3( 5.4f , 5.4f , -34f ) , WingedHome.Lives.BeeSwarm , 160 , 40f );
        swarm.places.Add( Point( "Bough" , swarm.transform , new Vector3( 5.4f , 5.4f , -34f ) , t ) );
        swarm.places.Add( Point( "Under the roof" , swarm.transform , new Vector3( 10.5f , 11.8f , -11f ) , t ) );

        // and the sea , out in front
        Vector3 deep = new Vector3( at.x , sea , at.z ) + new Vector3( 0f , 0f , -110f );
        Home( "Flying fish" , t , deep - t.position + new Vector3( 0f , -3f , 0f ) , WingedHome.Lives.FlyingFish , 34 , 40f );
        Home( "Manta rays" , t , deep - t.position + new Vector3( 0f , -9f , -20f ) , WingedHome.Lives.MantaRays , 4 , 30f );
        Finish( root );
        Debug.Log( "[Winged] made a test place. The flying fish and mantas are 110 units along -Z from it: move them to deep water if that's land. Delete \"Winged test place\" when you're done with it." );
    }

    [MenuItem( M + "Bats ( in a cave )" , priority = 220 )]                   static void Bats()     { WithSpace( "Bats" , WingedHome.Lives.Bats , 40 , 18f ); }
    [MenuItem( M + "Cliff swallows ( in a hall or on a cliff )" , priority = 221 )] static void Swallows() { WithSpace( "Cliff swallows" , WingedHome.Lives.CliffSwallows , 28 , 24f ); }
    [MenuItem( M + "Flying fish" , priority = 222 )] static void Fish()   { AtSea( "Flying fish" , WingedHome.Lives.FlyingFish , 34 , 45f , 3f ); }
    [MenuItem( M + "Manta rays" , priority = 223 )]  static void Mantas() { AtSea( "Manta rays" , WingedHome.Lives.MantaRays , 4 , 34f , 9f ); }
    [MenuItem( M + "Bees and a hive" , priority = 224 )] static void Bees() { Finish( Home( "Bees" , null , OnGround( Front( 12f ) ) + Vector3.up * 2f , WingedHome.Lives.Bees , 30 , 25f ).gameObject ); }
    [MenuItem( M + "Swarm of bees" , priority = 225 )]   static void Swarm() { Finish( Home( "Swarm" , null , Front( 12f ) , WingedHome.Lives.BeeSwarm , 160 , 60f ).gameObject ); }
    [MenuItem( M + "Closed space ( cave or hall )" , priority = 240 )]
    static void JustSpace() { Finish( Space( null , Front( 30f ) , new Vector3( 60f , 30f , 60f ) , 1f ).gameObject ); }

    static void WithSpace( string name , WingedHome.Lives l , int many , float roam )
    {
        Vector3    p = Front( 20f );
        WingedHome h = Home( name , null , p , l , many , roam );
        bool any = false;
        foreach ( ClosedSpace c in Object.FindObjectsOfType<ClosedSpace>() ) if ( new Bounds( c.transform.position , c.size ).Contains( p ) ) any = true;
        if ( !any ) Undo.AddComponent<ClosedSpace>( h.gameObject ).size = new Vector3( roam * 2.6f , roam * 1.5f , roam * 2.6f );
        Finish( h.gameObject );
    }

    static void AtSea( string name , WingedHome.Lives l , int many , float roam , float deep )
    {
        Vector3 p = Front( 60f );
        p.y = SeaHeight() - deep;
        Finish( Home( name , null , p , l , many , roam ).gameObject );
    }

    // ── Bits ─────────────────────────────────────────────────────────────────────────────────────
    static Vector3 Front( float far )
    {
        SceneView v = SceneView.lastActiveSceneView;
        if ( v == null || v.camera == null ) return Vector3.zero;
        Transform c = v.camera.transform;
        return Physics.Raycast( c.position , c.forward , out RaycastHit hit , far * 3f ) ? hit.point : c.position + c.forward * far;
    }

    static Vector3 OnGround( Vector3 p ) => Physics.Raycast( p + Vector3.up * 30f , Vector3.down , out RaycastHit hit , 200f ) ? hit.point : p;

    static float SeaHeight()
    {
        Birdscape b = Object.FindObjectOfType<Birdscape>();
        return b != null ? b.water : 0f;
    }

    static WingedHome Home( string name , Transform under , Vector3 at , WingedHome.Lives l , int many , float roam )
    {
        var go = new GameObject( name );
        Undo.RegisterCreatedObjectUndo( go , name );
        go.transform.SetParent( under , false );
        go.transform.localPosition = at;
        WingedHome h = go.AddComponent<WingedHome>();
        h.lives   = l;
        h.howMany = many;
        h.roam    = roam;
        h.seed    = Random.Range( 1 , 9999 );
        h.eaten   = l != WingedHome.Lives.MantaRays;
        return h;
    }

    static ClosedSpace Space( Transform under , Vector3 at , Vector3 size , float cell )
    {
        var go = new GameObject( "Closed space" );
        Undo.RegisterCreatedObjectUndo( go , "Closed space" );
        go.transform.SetParent( under , false );
        go.transform.localPosition = at;
        ClosedSpace c = go.AddComponent<ClosedSpace>();
        c.size = size;
        c.cell = cell;
        return c;
    }

    static Transform Group( string name , Transform under , Vector3 at )
    {
        Transform t = new GameObject( name ).transform;
        t.SetParent( under , false );
        t.localPosition = at;
        return t;
    }

    static Transform Point( string name , Transform under , Vector3 at , Transform root )
    {
        Transform t = new GameObject( name ).transform;
        t.position = root.TransformPoint( at );
        t.SetParent( under , true );
        return t;
    }

    static Material Paint( Color c )
    {
        Material m = new Material( Shader.Find( "Standard" ) ) { color = c };
        m.SetFloat( "_Glossiness" , .05f );
        return m;
    }

    static void Box( Transform under , Material m , Vector3 at , Vector3 size )
    {
        GameObject g = GameObject.CreatePrimitive( PrimitiveType.Cube );
        g.transform.SetParent( under , false );
        g.transform.localPosition = at;
        g.transform.localScale    = size;
        g.GetComponent<Renderer>().sharedMaterial = m;
    }

    static void Pole( Transform under , Material m , Vector3 at , float radius , float tall )
    {
        GameObject g = GameObject.CreatePrimitive( PrimitiveType.Cylinder );
        g.transform.SetParent( under , false );
        g.transform.localPosition = at;
        g.transform.localScale    = new Vector3( radius * 2f , tall * .5f , radius * 2f );
        // Unity gives cylinders a round-ended collider that sticks out at the top: use the real shape
        Object.DestroyImmediate( g.GetComponent<Collider>() );
        g.AddComponent<MeshCollider>();
        g.GetComponent<Renderer>().sharedMaterial = m;
    }

    static void Finish( GameObject go )
    {
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty( go.scene );
        if ( SceneView.lastActiveSceneView != null ) SceneView.lastActiveSceneView.FrameSelected();
    }
}

[CustomEditor( typeof( ClosedSpace ) )]
public class ClosedSpaceEditor : Editor
{
    string said;
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        ClosedSpace c = (ClosedSpace)target;
        Vector3 n = c.size / Mathf.Max( .25f , c.cell );
        EditorGUILayout.HelpBox( ( n.x * n.y * n.z / 1000f ).ToString( "0" ) + " thousand cells. Keep it under about 600 thousand." , n.x * n.y * n.z > 900000f ? MessageType.Warning : MessageType.None );
        if ( GUILayout.Button( "Show the walls it feels" ) ) {
            var w = System.Diagnostics.Stopwatch.StartNew();
            c.Feel();
            said = "Felt out in " + w.ElapsedMilliseconds + " ms. The dots in the Scene view are walls.";
            SceneView.RepaintAll();
        }
        if ( !string.IsNullOrEmpty( said ) ) EditorGUILayout.HelpBox( said , MessageType.None );
    }
}
}
