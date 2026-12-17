using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace WrenUtils
{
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

        // Update is called once per frame
        void Update()
        {

            if (wrenInside)
            {
                if (!God.wren.state.onGround)
                {
                    God.wren.physics.AddForce(WindDirection * windPower, God.wren.transform.position);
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