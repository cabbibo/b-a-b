using System.Collections;
using UnityEngine;
using WrenUtils;

namespace CrystalBirds
{
// Lets you press Play on "crystal birds" by itself. When the game is running ( BaseScene ) the real wren is there and this switches itself off.
//
// Flying round: WASD , the arrows or the left stick. Space or the bottom face button: slow. Shift: fast.
// Watching one: N and B , or the shoulder buttons , go from kind to kind. The mouse with a button held , or the right stick , goes round it , the wheel closer. Esc or Q: flying round again.
// G: they stop living close together , or in their cages , and each goes where it likes , all over the island. G again: back.
// While you watch: F fly the way it flies , L land , K walk , E eat , P show off , R startle it , J out of the water , T everybody up. 1 to 4: how many crystals , 0: by distance.
public class CrystalBirdCamera : MonoBehaviour
{
    public CrystalBirdGarden garden;
    [Tooltip( "Units a second." )]
    public float speed = 9f;
    [Tooltip( "Start by watching the first one." )]
    public bool  startWatching = true;

    Camera  cam;
    float   yaw , pitch , now , round = 35f , up = 14f , away = 3.2f , quiet;
    float   under;                                  // 1: the eye is under the water
    int     which = -1;
    Vector3 at;
    GUIStyle keys;

    private IEnumerator Start()
    {
        // the game loads its scenes one after another: give it a moment to turn up
        for ( float t = 0f; t < .6f; t += Time.unscaledDeltaTime ) {
            if ( God.instance != null ) { gameObject.SetActive( false ); yield break; }
            yield return null;
        }
        yaw = transform.eulerAngles.y;
        cam = Camera.main;
        if ( cam == null ) {
            var go = new GameObject( "Camera ( standing in )" );
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            cam.nearClipPlane = .05f;
            cam.farClipPlane  = 3000f;
            cam.fieldOfView   = 55f;
            go.AddComponent<AudioListener>();
            if ( FindObjectOfType<Crest.OceanRenderer>() != null ) go.AddComponent<Crest.UnderwaterRenderer>();   // so there is an under the water when the scene plays by itself
        }
        cam.transform.SetPositionAndRotation( transform.position , transform.rotation );

        if ( startWatching ) Watch( 0 );
        if ( Crest.OceanRenderer.Instance != null ) yield break;        // there is a sea here
        // a flat one , then
        var sea = GameObject.CreatePrimitive( PrimitiveType.Plane );
        sea.name = "Sea ( standing in )";
        Destroy( sea.GetComponent<Collider>() );
        sea.transform.position   = new Vector3( garden.transform.position.x , garden.Sea , garden.transform.position.z );
        sea.transform.localScale = Vector3.one * 400f;
        Renderer r = sea.GetComponent<Renderer>();
        // you can see into it
        Material m = r.material; m.color = new Color( .10f , .42f , .46f , .62f );
        m.SetFloat( "_Mode" , 2f ); m.SetInt( "_SrcBlend" , (int)UnityEngine.Rendering.BlendMode.SrcAlpha ); m.SetInt( "_DstBlend" , (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha ); m.SetInt( "_ZWrite" , 0 ); m.EnableKeyword( "_ALPHABLEND_ON" ); m.renderQueue = 3000;
        // and out of it
        var roof = Instantiate( sea , sea.transform.position , Quaternion.Euler( 180f , 0f , 0f ) ); roof.name = "Sea from below ( standing in )"; roof.transform.localScale = sea.transform.localScale;
        roof.GetComponent<Renderer>().material.color = new Color( .62f , .86f , .90f , .55f ); roof.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Watch( int i )
    {
        int n = garden.homes.Count;
        if ( n == 0 ) return;
        which = ( i % n + n ) % n;
        garden.standIn = null;          // you're only looking: it doesn't mind you
        quiet = 0f;
        CrystalBird b = garden.homes[which].flock.birds[0];
        away = Mathf.Max( 1.4f , (float)b.q.halfWide * garden.size * 3.1f );
        at   = garden.Where( garden.homes[which] , b );
    }
    void Let() { which = -1; yaw = cam.transform.eulerAngles.y; pitch = 0f; now = 0f; garden.standIn = cam.transform; }

    private void LateUpdate()
    {
        if ( cam == null || garden == null ) return;
        float dt = Mathf.Min( Time.deltaTime , .1f );

        if ( Input.GetKeyDown( KeyCode.N ) || Input.GetKeyDown( KeyCode.JoystickButton5 ) ) Watch( which + 1 );
        if ( Input.GetKeyDown( KeyCode.B ) || Input.GetKeyDown( KeyCode.JoystickButton4 ) ) Watch( which < 0 ? garden.homes.Count - 1 : which - 1 );
        if ( which >= 0 && ( Input.GetKeyDown( KeyCode.Escape ) || Input.GetKeyDown( KeyCode.Q ) || Input.GetKeyDown( KeyCode.JoystickButton1 ) ) ) Let();
        for ( int k = 0; k < 5; k++ ) if ( Input.GetKeyDown( KeyCode.Alpha0 + k ) ) garden.detail = (CrystalBirdGarden.Crystals)k;
        if ( Input.GetKeyDown( KeyCode.G ) ) { garden.goWhereTheyLike = !garden.goWhereTheyLike; garden.Settle(); if ( which >= 0 ) Watch( which ); }
        if ( Input.GetKeyDown( KeyCode.T ) || Input.GetKeyDown( KeyCode.JoystickButton3 ) )
            foreach ( CrystalBirdGarden.Home h in garden.homes ) if ( h.awake ) foreach ( CrystalBird b in h.flock.birds ) if ( b.down ) b.GoUp();

        if ( which >= 0 && which < garden.homes.Count ) Look( garden.homes[which] , dt ); else { under = 0f; Roam( dt ); }
        Water( cam.transform.position.y < garden.Sea );
    }

    // everything further off is more and more the color of the water
    bool wet , fog; Color fogs; float thick; FogMode how; CameraClearFlags clear; Color back;
    void Water( bool on )
    {
        if ( on == wet ) return;
        wet = on;
        if ( on ) {
            fog = RenderSettings.fog; fogs = RenderSettings.fogColor; thick = RenderSettings.fogDensity; how = RenderSettings.fogMode; clear = cam.clearFlags; back = cam.backgroundColor;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = .034f / Mathf.Max( .2f , garden.size ); RenderSettings.fogColor = cam.backgroundColor = new Color( .13f , .42f , .52f ); cam.clearFlags = CameraClearFlags.SolidColor;
        }
        else { RenderSettings.fog = fog; RenderSettings.fogColor = fogs; RenderSettings.fogDensity = thick; RenderSettings.fogMode = how; cam.clearFlags = clear; cam.backgroundColor = back; }
    }
    private void OnDisable() { if ( cam != null && wet ) Water( false ); }

    void Look( CrystalBirdGarden.Home h , float dt )
    {
        CrystalBird b = h.flock.birds[0];
        if ( Input.GetKeyDown( KeyCode.F ) ) foreach ( CrystalBird a in h.flock.birds ) a.GoFly( 15 );
        if ( Input.GetKeyDown( KeyCode.L ) ) b.ComeDown();
        if ( Input.GetKeyDown( KeyCode.K ) ) b.Stroll();
        if ( Input.GetKeyDown( KeyCode.E ) ) b.Peck();
        if ( Input.GetKeyDown( KeyCode.P ) ) b.ShowOff();
        if ( Input.GetKeyDown( KeyCode.R ) ) b.Startle();
        if ( Input.GetKeyDown( KeyCode.J ) ) b.Leap();

        bool held = Input.GetMouseButton( 0 ) || Input.GetMouseButton( 1 );
        if ( held ) { round += Input.GetAxis( "Mouse X" ) * 4f; up = Mathf.Clamp( up - Input.GetAxis( "Mouse Y" ) * 3f , -8f , 80f ); quiet = 0f; }
        else { quiet += dt; round += dt * 5f * Mathf.Clamp01( quiet - 1f ); }        // left alone , it goes round slowly
        round += Input.GetAxis( "Horizontal" ) * dt * -70f;
        away   = Mathf.Clamp( away * Mathf.Exp( -Input.mouseScrollDelta.y * .12f - Input.GetAxis( "Vertical" ) * dt * 1.2f ) , .5f , 40f );

        // it hurries after the bird , a little late , so that you see it move
        Vector3 p = garden.Where( h , b ) + Vector3.up * .05f * garden.size;
        at = Vector3.Lerp( at , p + b.v.ToUnity * garden.size * .12f , 1f - Mathf.Exp( -dt * ( b.down ? 4f : 6f ) ) );
        if ( ( at - p ).sqrMagnitude > 400f ) at = p;
        Quaternion q = Quaternion.Euler( up , round , 0f );
        Vector3    c = at - q * Vector3.forward * away;
        // it goes under with the ones that swim , and comes up a moment before they do
        under = Mathf.MoveTowards( under , b.sub && b.leaps < 2 ? 1f : 0f , dt * 2.4f );
        float above = Mathf.Max( c.y , Ground( c ) + .25f ) , below = Mathf.Max( Mathf.Min( c.y , garden.Sea - .35f ) , (float)garden.Land( c.x , c.z ) + .25f );
        c.y = under > 0f ? Mathf.Lerp( above , below , Mathf.SmoothStep( 0f , 1f , under ) ) : above;
        cam.transform.SetPositionAndRotation( c , Quaternion.LookRotation( at - c , Vector3.up ) );
    }
    float Ground( Vector3 p ) { return Mathf.Max( garden.Sea , (float)garden.Land( p.x , p.z ) ); }

    void Roam( float dt )
    {
        garden.standIn = cam.transform;
        float x = Mathf.Clamp( Input.GetAxis( "Horizontal" ) , -1f , 1f ) , y = Mathf.Clamp( Input.GetAxis( "Vertical" ) , -1f , 1f );
        bool  slow = Input.GetKey( KeyCode.Space ) || Input.GetKey( KeyCode.JoystickButton0 ) , fast = Input.GetKey( KeyCode.LeftShift );
        yaw  += x * dt * 80f;
        pitch = Mathf.Lerp( pitch , y * 48f , 1f - Mathf.Exp( -dt * 4f ) );
        now   = Mathf.Lerp( now , slow ? 1.2f : fast ? speed * 3.5f : speed , 1f - Mathf.Exp( -dt * 2f ) );
        Quaternion q = Quaternion.Euler( -pitch , yaw , 0f );
        Vector3    p = cam.transform.position + q * Vector3.forward * now * dt;
        p.y = Mathf.Max( p.y , Ground( p ) + .5f );
        cam.transform.SetPositionAndRotation( p , Quaternion.Slerp( cam.transform.rotation , q , 1f - Mathf.Exp( -dt * 8f ) ) );
    }

    private void OnGUI()
    {
        if ( cam == null || Event.current.type != EventType.Repaint ) return;
        if ( keys == null ) keys = new GUIStyle( GUI.skin.label ) { fontSize = 13 };
        string s = which >= 0 ? ( which + 1 ) + " of " + garden.homes.Count + "     N , B  next , before     F fly   L land   K walk   E eat   P show off   R startle   J leap     1 to 4  crystals , 0 by distance     G  let them go where they like     Q  fly round"
                              : "N  watch them one by one     T  everybody up     Space slow , Shift fast     1 to 4  crystals , 0 by distance     G  let them go where they like";
        GUI.Label( new Rect( 14f , Screen.height - 28f , 1200f , 22f ) , s , keys );
    }
}
}
