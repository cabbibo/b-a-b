using System.Collections;
using System.Collections.Generic;
using UnityEngine;


[ExecuteAlways]
public class Crysplosion : MonoBehaviour
{
    public bool exploding = false;
    public bool reseting  = false;

    [Tooltip("How much of the way it moves each frame (at 60fps). .05 is a nice burst, 1 = instant.")]
    public float explosionSpeed = .05f;
    [Tooltip("How much of the way it moves each frame (at 60fps). .05 is a nice gather, 1 = instant.")]
    public float resetSpeed     = .05f;


    [Range( 0 , 1f )]
    public float explosionValue;


    public float explositionSize = 10;
    public int   explosionType;

    public MaterialPropertyBlock mpb;

    public MeshRenderer meshRenderer;


    // Start is called before the first frame update
    private void Start()
    {

    }

    double lastEditTime;

    /*
     * In play mode this is the speed as is, once per frame, exactly like before. In edit mode
     * Update runs at whatever rate the editor feels like, so the speed is converted to "per
     * 60fps frame" using real time, and edit mode animates at the same pace as play mode.
     */
    float Step( float speed )
    {
        if ( Application.isPlaying ) {
            return speed;
        }

        return 1 - Mathf.Pow( 1 - Mathf.Clamp01( speed ) , editDelta * 60 );
    }

    float editDelta;

    // Update is called once per frame
    private void Update()
    {
#if UNITY_EDITOR
        if ( !Application.isPlaying ) {
            double now = UnityEditor.EditorApplication.timeSinceStartup;
            // capped so the first tick after the editor sat idle doesn't jump ahead
            editDelta = Mathf.Clamp( (float)( now - lastEditTime ) , 0 , 1 / 30f );
            lastEditTime = now;
        }
#endif

        if ( exploding ) {


            explosionValue = Mathf.Lerp( explosionValue , 1 , Step( explosionSpeed ) );

            if ( explosionValue > .95f ) {
                explosionValue = 1;
                exploding = false;
            }
        }

        if ( reseting ) {

            explosionValue = Mathf.Lerp( explosionValue , 0 , Step( resetSpeed ) );

            if ( explosionValue < 0.01f ) {
                explosionValue = 0;
                reseting = false;
            }

        }


        if ( mpb == null ) {
            mpb = new MaterialPropertyBlock();
        }


        meshRenderer.GetPropertyBlock( mpb );
        mpb.SetFloat( "_ExplosionValue" , explosionValue );
        mpb.SetFloat( "_ExplosionSize" , explositionSize );
        mpb.SetInt( "_ExplosionType" , explosionType );
        meshRenderer.SetPropertyBlock( mpb );


    }

    public void Explode( float speed )
    {

        exploding = true;
        reseting = false; // otherwise a reset still running fights the explosion

    }


    public void Reset( float startExplosionValue )
    {

        reseting = true;
        exploding = false; // otherwise an explosion still running fights the reset
        explosionValue = startExplosionValue;
        // play come together sound!

    }

    public void Reset()
    {
        Reset( 1 );

    }
}