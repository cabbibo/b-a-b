#if BUILD_CAPTURE || UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;

/*
 *
 * BIRDCAPTURE'S FREE CAM : where the game camera goes while it's on ( BirdCapture puts the game camera
 * here every frame , so it's the real camera with all its post processing ).
 *
 * It carries speed : pushing gets it moving and letting go lets it drift to a stop ( moveSmoothing ) ,
 * and the look eases after the stick / mouse ( lookSmoothing ). Runs on unscaled time , so it works
 * with the world frozen.
 *
 *     keyboard + mouse   WASD move , E / Space up , Q / C down , Shift fast , Ctrl slow ,
 *                        hold the right mouse button to look , scroll to zoom
 *     controller         left stick move , right stick look , R2 up , L2 down , hold L3 fast ,
 *                        L1 / R1 zoom out / in
 *
 */
public class CaptureFreeCam
{
    public Vector3    position;
    public float      fov = 50f;
    public Quaternion rotation => Quaternion.Euler( pitch , yaw , 0f );

    float   yaw , pitch , targetYaw , targetPitch , targetFov;
    Vector3 velocity;


    public void Begin( Transform from , float startFov )
    {
        position = from.position;
        Vector3 e = from.rotation.eulerAngles;
        yaw      = targetYaw   = e.y;
        pitch    = targetPitch = Mathf.DeltaAngle( 0f , e.x );
        fov      = targetFov   = startFov;
        velocity = Vector3.zero;
    }


    public void Tick( BirdCaptureSettings s , float dt )
    {
        var kb    = Keyboard.current;
        var mouse = Mouse.current;
        var pad   = Gamepad.current;

        Vector3 move  = Vector3.zero; // x right , y up ( world ) , z forward
        float   speed = 1f;
        Vector2 look  = Vector2.zero; // degrees this frame , y up
        float   zoom  = 0f;           // degrees of fov this frame

        if ( kb != null ) {
            if ( kb.wKey.isPressed ) move.z += 1f;
            if ( kb.sKey.isPressed ) move.z -= 1f;
            if ( kb.dKey.isPressed ) move.x += 1f;
            if ( kb.aKey.isPressed ) move.x -= 1f;
            if ( kb.eKey.isPressed || kb.spaceKey.isPressed ) move.y += 1f;
            if ( kb.qKey.isPressed || kb.cKey.isPressed ) move.y -= 1f;
            if ( kb.shiftKey.isPressed ) speed *= s.fastMultiplier;
            if ( kb.ctrlKey.isPressed ) speed *= .25f;
        }

        if ( mouse != null ) {
            if ( mouse.rightButton.isPressed ) {
                Vector2 d = mouse.delta.ReadValue();
                look += d * s.mouseSensitivity;
            }

            zoom -= mouse.scroll.ReadValue().y / 120f * 3f;
        }

        if ( pad != null ) {
            Vector2 l = pad.leftStick.ReadValue();
            move.x += l.x;
            move.z += l.y;
            move.y += pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
            if ( pad.leftStickButton.isPressed ) speed *= s.fastMultiplier;

            Vector2 r = pad.rightStick.ReadValue();
            look += r * s.lookSpeed * dt;

            if ( pad.leftShoulder.isPressed ) zoom += 30f * dt;
            if ( pad.rightShoulder.isPressed ) zoom -= 30f * dt;
        }

        if ( move.sqrMagnitude > 1f ) move.Normalize();

        // flat move turns with the look , up / down is always straight up / down
        Vector3 wanted = ( rotation * new Vector3( move.x , 0f , move.z ) + Vector3.up * move.y ) * s.moveSpeed * speed;

        velocity  = Vector3.Lerp( velocity , wanted , 1f - Mathf.Exp( -s.moveSmoothing * dt ) );
        position += velocity * dt;

        targetYaw   += look.x;
        targetPitch  = Mathf.Clamp( targetPitch - look.y , -89f , 89f );
        targetFov    = Mathf.Clamp( targetFov + zoom , 4f , 110f );

        float k = 1f - Mathf.Exp( -s.lookSmoothing * dt );
        yaw   = Mathf.Lerp( yaw , targetYaw , k );
        pitch = Mathf.Lerp( pitch , targetPitch , k );
        fov   = Mathf.Lerp( fov , targetFov , k );
    }
}
#endif
