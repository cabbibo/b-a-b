using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using WrenUtils;

// Plop on the Flame Carrying : it gets dark, and only the torches + the bird light things up
// ( bigger when lit / carrying a flame ). `strength` is the one value : 0 off, 1 pitch black.
// With an `area`, it fades in over fadeTime when the bird enters and back out when it leaves.
// Makes its own post processing volume ( FlameDarknessEffect ) while enabled, nothing to add to a profile.
public class FlameDarkness : MonoBehaviour
{
    [Range( 0 , 1 )]
    public float strength = 1;

    [Header( "Area" )]
    [Tooltip( "Darkness fades in ( up to strength ) while the bird is inside this, out when it leaves. Empty = everywhere" )]
    public Collider area;
    public float fadeTime = 5;

    [Range( 0 , 1 )]
    public float fade; // how far faded in right now ( debug )

    [Header( "Softness" )]
    public int downsample = 4; // light worked out at screen size / this ( bigger = cheaper + softer )
    [Range( 0 , 8 )]
    public int blur = 3;       // blur passes over the light

    [Header( "Lights" )]
    public TempleFlames flames; // found in children if empty

    // both scale with the torch. Unlit ones still glow a little, so you can find them in the dark
    [UnityEngine.Serialization.FormerlySerializedAs( "torchLightRadius" )]
    public float litRadius   = 30;
    public float unlitRadius = 6;
    // the bird : lit while carrying a flame ( shrinking back to unlit as the flame runs out ),
    // unlit the rest of the time, a little glow so you can see where you are
    [UnityEngine.Serialization.FormerlySerializedAs( "carriedLightRadius" )]
    public float birdLitRadius = 20;
    [UnityEngine.Serialization.FormerlySerializedAs( "birdLightRadius" )]
    public float birdUnlitRadius = 8;

    public Color lightColor         = new( 1 , .6f , .3f );
    public float lightIntensity     = 2;
    public float ambient            = 0;  // how much light everywhere ( 0 = pitch black at full strength )
    public float flicker            = .1f;
    public float flickerSpeed       = 3;

    const int MaxLights = 32; // matches MAX_FLAME_LIGHTS in the shader

    readonly Vector4[] lights = new Vector4[MaxLights];

    PostProcessVolume   volume;
    FlameDarknessEffect effect;

    private void OnEnable()
    {
        if ( flames == null ) {
            flames = GetComponentInChildren<TempleFlames>();
        }

        effect = ScriptableObject.CreateInstance<FlameDarknessEffect>();
        effect.enabled.Override( true );
        effect.strength.Override( 0 );
        effect.downsample.Override( downsample );
        effect.blur.Override( blur );

        volume = PostProcessManager.instance.QuickVolume( VolumeLayer() , 100 , effect );
    }

    private void OnDisable()
    {
        if ( volume != null ) {
            RuntimeUtilities.DestroyVolume( volume , true , true );
            volume = null;
        }

        Shader.SetGlobalInt( "_FlameLightCount" , 0 );
    }

    // the layer the camera's PostProcessLayer looks for volumes on
    int VolumeLayer()
    {
        var layer = God.camera != null ? God.camera.GetComponent<PostProcessLayer>() : null;

        if ( layer != null ) {
            int mask = layer.volumeLayer.value;

            for ( int i = 0; i < 32; i++ ) {
                if ( ( mask & ( 1 << i ) ) != 0 ) {
                    return i;
                }
            }
        }

        return gameObject.layer;
    }

    private void Update()
    {
        // fade in while the bird is in the area, out when it leaves
        bool inside = area == null || ( God.wren != null && InArea( God.wren.transform.position ) );
        fade = Mathf.MoveTowards( fade , inside ? 1 : 0 , Time.deltaTime / Mathf.Max( .01f , fadeTime ) );

        if ( effect != null ) {
            effect.strength.value = strength * Mathf.SmoothStep( 0 , 1 , fade );
            effect.downsample.value = downsample;
            effect.blur.value = blur;
        }

        int count = 0;

        if ( God.wren != null ) {
            float onFire = flames != null && flames.wrenCarryingFlame ? Mathf.Clamp01( flames.fireValue ) : 0;
            float radius = Mathf.Lerp( birdUnlitRadius , birdLitRadius , onFire );

            if ( radius > 0 ) {
                lights[count++] = Light( God.wren.transform.position , radius , 98 );
            }
        }

        if ( flames != null ) {
            for ( int i = 0; i < flames.torches.Count && count < MaxLights; i++ ) {
                if ( flames.torches[i] == null ) {
                    continue;
                }

                bool isLit = i < flames.lit.Count && flames.lit[i];
                float radius = ( isLit ? litRadius : unlitRadius ) * flames.TorchScale( i );

                if ( radius > 0 ) {
                    lights[count++] = Light( flames.TorchCenter( i ) , radius , i );
                }
            }

        }

        Shader.SetGlobalVectorArray( "_FlameLights" , lights );
        Shader.SetGlobalInt( "_FlameLightCount" , count );
        Shader.SetGlobalColor( "_FlameLightColor" , lightColor * lightIntensity );
        Shader.SetGlobalFloat( "_FlameAmbient" , ambient );
    }

    // inside the area collider ( box / sphere / capsule / convex mesh : ClosestPoint is the point itself when inside )
    bool InArea( Vector3 p )
    {
        return ( area.ClosestPoint( p ) - p ).sqrMagnitude < .0001f;
    }

    Vector4 Light( Vector3 pos , float radius , int id )
    {
        float f = 1 + ( Mathf.PerlinNoise( Time.time * flickerSpeed , id * 7.3f ) - .5f ) * 2 * flicker;
        return new Vector4( pos.x , pos.y , pos.z , radius * f );
    }
}
