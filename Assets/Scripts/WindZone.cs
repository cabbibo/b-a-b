using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace WrenUtils
{
    [DefaultExecutionOrder( -10 )] // before the bird's physics step ( Wren ) , or the push lands a step behind it and twists it
    [ExecuteAlways] // ( on in edit mode too , so the wind particles see it there )
    public class WindZone : MonoBehaviour
    {

        public float windPower;

        // which of this's own directions the wind blows along
        public enum Axis { Forward , Back , Up , Down , Right , Left }
        public Axis axis = Axis.Forward;

        [Tooltip( "How hard it blows the GPU wind particles ( x Wind Power ) . .1 = like painted wind that pushes the bird as hard" )]
        public float particleStrength = .1f;

        public Vector3 WindDirection => axis switch {
            Axis.Back  => -transform.forward ,
            Axis.Up    => transform.up ,
            Axis.Down  => -transform.up ,
            Axis.Right => transform.right ,
            Axis.Left  => -transform.right ,
            _          => transform.forward
        };



        // all the ones on , for the GPU wind particles ( BindWindPaintInfo )
        public static readonly List<WindZone> all = new List<WindZone>();

        void OnEnable() { if ( !all.Contains( this ) ) all.Add( this ); }
        void OnDisable() { all.Remove( this ); }

        // for the particles : world into its trigger's shape ( a unit box / sphere ) , and the wind in it
        public struct GPUData
        {
            public Matrix4x4 worldToShape;
            public Vector4   wind; // xyz wind , w : 0 box , 1 sphere
        }

        public GPUData GetGPUData()
        {
            var c = GetComponent<Collider>();
            Matrix4x4 shape;
            float sphere = 0;

            if ( c is BoxCollider b ) {
                shape = transform.localToWorldMatrix * Matrix4x4.TRS( b.center , Quaternion.identity , b.size );
            } else if ( c is SphereCollider s ) {
                shape = transform.localToWorldMatrix * Matrix4x4.TRS( s.center , Quaternion.identity , Vector3.one * s.radius * 2 );
                sphere = 1;
            } else if ( c != null ) {
                shape = Matrix4x4.TRS( c.bounds.center , Quaternion.identity , c.bounds.size ); // ( anything else : its box )
            } else {
                shape = Matrix4x4.zero; // ( no trigger : nowhere )
            }

            Vector3 wind = WindDirection * windPower * particleStrength;
            return new GPUData { worldToShape = shape.inverse , wind = new Vector4( wind.x , wind.y , wind.z , sphere ) };
        }
        public bool wrenInside;

        [Tooltip( "Instead of pushing ( and bouncing you off ) , just takes away your speed going against the wind , so you slow down and can't go in" )]
        public bool justStop = false;
        [Tooltip( "How fast it takes that speed away ( higher = stops you sooner )" )]
        public float stopSpeed = 4;
        [Tooltip( "With Just Stop : still pushes you with Wind Power too ( a soft push , so it lifts you back out )" )]
        public bool alsoPush = false;

        void FixedUpdate()
        {
            // as many steps a second at any frame rate , so as hard as it blew at the frame rate it was tuned at
            if ( FrameRate.After ) Push( FrameRate.TunedAt * Time.fixedDeltaTime );

            if ( !Application.isPlaying || !justStop || !wrenInside || God.wren.state.onGround ) return;

            var rb   = God.wren.physics.rb;
            var dir  = WindDirection;
            float into = Vector3.Dot( rb.velocity , -dir ); // speed going against the wind
            if ( into > 0 ) {
                rb.velocity += dir * into * ( 1 - Mathf.Exp( -stopSpeed * Time.fixedDeltaTime ) );
            }
        }

        // Update is called once per frame
        void Update()
        {
            if ( !FrameRate.After ) Push( 1 );
        }

        void Push( float times )
        {

            if (Application.isPlaying && wrenInside && (!justStop || alsoPush))
            {
                if (!God.wren.state.onGround)
                {
                    God.wren.physics.AddForce(WindDirection * windPower * times, God.wren.transform.position);
                }
            }
        }

        void OnTriggerEnter(Collider c)
        {

            if (God.IsOurWren(c))
            {
                wrenInside = true;
            }


        }

        void OnTriggerExit(Collider c)
        {
            if (God.IsOurWren(c))
            {
                wrenInside = false;
            }
        }



    }
}