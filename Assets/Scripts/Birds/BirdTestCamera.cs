using System.Collections;
using UnityEngine;
using WrenUtils;

namespace LivingBirds
{
// Lets you press Play on "new birds test" by itself. When the game is running ( BaseScene ) the real wren
// is there and this switches itself off.
//
// WASD or arrows or the left stick to steer , it always flies forward. Hold Space ( or the bottom face button ) to creep.
// T ( or the top face button ) makes everybody near you take off. C ( or the left face button ) gives them more crystals , and round again.
// B ( or the left shoulder ) goes from the new crystal birds to the older ones and back , the painted flocks , bats , swallows and bees too. With the older ones out , C goes from painted to light crystals to heavy ones.
public class BirdTestCamera : MonoBehaviour
{
    public Birdscape birds;
    [Tooltip( "Units a second. The wren cruises at about 25." )]
    public float speed = 25f;
    public float creep = 6.5f;
    [Tooltip( "The bird you fly as." )]
    public BirdSpeciesSO body;
    public float wingspan = 1.8f;

    Transform you;
    BirdBody  shape;
    Camera    cam;
    float     yaw , pitch , roll , now;

    private IEnumerator Start()
    {
        // the game loads its scenes one after another: give it a moment to turn up
        for ( float t = 0f; t < .6f; t += Time.unscaledDeltaTime ) {
            if ( God.instance != null ) { gameObject.SetActive( false ); yield break; }
            yield return null;
        }

        yaw = transform.eulerAngles.y;
        now = speed;
        you = new GameObject( "You ( standing in )" ).transform;
        you.position = transform.position;
        shape = you.gameObject.AddComponent<BirdBody>();
        shape.species = body;
        if ( body != null ) shape.scale = wingspan / Mathf.Max( .01f , body.wingspan );

        cam = Camera.main;
        if ( cam == null ) {
            var go = new GameObject( "Camera ( standing in )" );
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            cam.farClipPlane = 3000f;
            cam.fieldOfView  = 65f;
            go.AddComponent<AudioListener>();
        }
        birds.standIn = you;

        // a flat sea , since the real one lives in BaseScene
        var sea = GameObject.CreatePrimitive( PrimitiveType.Plane );
        sea.name = "Sea ( standing in )";
        Destroy( sea.GetComponent<Collider>() );
        sea.transform.position   = new Vector3( birds.transform.position.x , birds.water , birds.transform.position.z );
        sea.transform.localScale = Vector3.one * 400f;
        Renderer r = sea.GetComponent<Renderer>();
        r.material.color = new Color( .10f , .42f , .46f );
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private void LateUpdate()
    {
        if ( you == null ) return;
        float dt = Mathf.Min( Time.deltaTime , .1f );
        float x  = Mathf.Clamp( Input.GetAxis( "Horizontal" ) , -1f , 1f );
        float y  = Mathf.Clamp( Input.GetAxis( "Vertical" ) , -1f , 1f );
        if ( birds.Land != null && ( Input.GetKeyDown( KeyCode.T ) || Input.GetKeyDown( KeyCode.JoystickButton3 ) ) ) { birds.TakeOff( 90f ); WingedThings.TakeOff( 90f ); }
        if ( Input.GetKeyDown( KeyCode.C ) || Input.GetKeyDown( KeyCode.JoystickButton2 ) ) {
            if ( birds.who == Birdscape.Who.TheOlderBirds ) birds.crystals = (CrystalLook)( ( (int)birds.crystals + 1 ) % 3 );
            else if ( birds.New != null && birds.New.garden != null ) birds.New.garden.detail = (CrystalBirds.CrystalBirdGarden.Crystals)( ( (int)birds.New.garden.detail + 1 ) % 5 );
        }
        if ( Input.GetKeyDown( KeyCode.B ) || Input.GetKeyDown( KeyCode.JoystickButton4 ) ) birds.who = birds.who == Birdscape.Who.TheOlderBirds ? Birdscape.Who.TheNewCrystalBirds : Birdscape.Who.TheOlderBirds;
        bool  slow = Input.GetKey( KeyCode.Space ) || Input.GetKey( KeyCode.JoystickButton0 );

        yaw  += x * dt * 78f;
        pitch = Mathf.Lerp( pitch , y * 52f , 1f - Mathf.Exp( -dt * 4f ) );
        roll  = Mathf.Lerp( roll  , x * 52f , 1f - Mathf.Exp( -dt * 5f ) );
        now   = Mathf.Lerp( now   , slow ? creep : speed , 1f - Mathf.Exp( -dt * 1.6f ) );

        Vector3 way = Quaternion.Euler( -pitch , yaw , 0f ) * Vector3.forward;
        Vector3 p   = you.position + way * now * dt;
        if ( birds.Land != null ) p.y = Mathf.Max( p.y , birds.Land.Surface( p.x , p.z ) + 1f );
        you.position = p;

        BirdBodyPose pose = new BirdBodyPose();
        pose.position = p;
        pose.velocity = way * now;
        pose.facing   = way;
        pose.bank     = roll;
        pose.effort   = slow ? .8f : Mathf.Clamp01( .5f + pitch * .01f );
        pose.motion   = pitch < -6f && !slow ? BirdMotion.Gliding : BirdMotion.Flapping;
        shape.SetPose( pose );

        Vector3 at = p - Quaternion.Euler( -pitch * .7f , yaw , 0f ) * Vector3.forward * 7.6f + Vector3.up * 2.3f;
        if ( birds.Land != null ) at.y = Mathf.Max( at.y , birds.Land.Surface( at.x , at.z ) + .8f );
        cam.transform.position = Vector3.Lerp( cam.transform.position + way * now * dt , at , 1f - Mathf.Exp( -dt * 9f ) );
        if ( ( cam.transform.position - at ).sqrMagnitude > 900f ) cam.transform.position = at;
        cam.transform.rotation = Quaternion.LookRotation( p + way * 12f - cam.transform.position , Vector3.up ) * Quaternion.Euler( 0f , 0f , -roll * .2f );
    }
}
}
