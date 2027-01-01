using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;


[DefaultExecutionOrder( -10 )] // before the bird's physics step , like WindZone
public class WindCircle : MonoBehaviour
{

    public float radius;
    public float speed;

    public bool inWind = false;

    public void Update()
    {
        if ( !FrameRate.After ) Push( 1 );
    }

    public void FixedUpdate()
    {
        if ( FrameRate.After ) Push( FrameRate.TunedAt * Time.fixedDeltaTime ); // ( like WindZone )
    }

    void Push( float times )
    {
        if (God.wren != null)
        {

            Vector3 dif = God.wren.transform.position - transform.position;
            dif.y = 0;
            if (dif.magnitude > radius)
            {
                God.wren.physics.AddForce(dif.normalized * speed * times);
                inWind = true;
                // TODO add wind sound / particles

            }
            else
            {
                inWind = false;
            }

        }

    }


    public void OnDrawGizmos()
    {
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, radius);
    }



}
