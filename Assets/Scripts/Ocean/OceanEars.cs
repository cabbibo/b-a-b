using UnityEngine;
using WrenUtils;
// ( just these : Crest has a [Range] of its own )
using OceanRenderer = Crest.OceanRenderer;

/*

    Underwater everything goes muffled : one low pass filter on the listener , so it's every sound in the
    game . It shuts fast as you go in and opens a bit slower as you come out .

*/
public class OceanEars : MonoBehaviour
{

    [Tooltip( "Only sounds lower than this get through under water ( Hz ) . Lower = more muffled" )]
    public float muffledTo = 650;

    [Tooltip( "How much it rings at that note ( 1 = not at all )" )]
    [Range( 1 , 5 )] public float ring = 1.6f;

    [Tooltip( "How muffled it is when the bird's under but the camera isn't yet" )]
    [Range( 0 , 1 )] public float whenOnlyTheBirdIsUnder = .6f;

    [Tooltip( "Seconds to shut , going in" )]
    public float shutTime = .12f;
    [Tooltip( "Seconds to open , coming out" )]
    public float openTime = .35f;

    [Header( "Splash sounds ( optional )" )]
    public AudioClip splashIn;
    public AudioClip splashOut;
    [Range( 0 , 1 )] public float splashVolume = .7f;


    const float open = 22000;

    [Header( "Data" )]
    [Tooltip( "0 = open , 1 = under" )]
    public float muffled;

    OceanSurf          surf;
    AudioLowPassFilter filter;
    AudioSource        source;


    void OnEnable()
    {
        surf = GetComponent<OceanSurf>();
        if ( surf == null ) return;
        surf.OnDive += Dive;
        surf.OnPop  += Pop;
    }

    void OnDisable()
    {
        if ( surf != null ) {
            surf.OnDive -= Dive;
            surf.OnPop  -= Pop;
        }
        muffled = 0;
        if ( filter != null ) Destroy( filter );
        filter = null;
    }

    void Dive( Vector3 at , Vector3 vel , float hit ) => Play( splashIn , Mathf.Lerp( .5f , 1 , hit / 20 ) );
    void Pop( Vector3 at , Vector3 vel , float gain ) => Play( splashOut , Mathf.Lerp( .5f , 1 , gain / 15 ) );

    void Play( AudioClip clip , float loud )
    {
        if ( clip == null ) return;
        if ( source == null ) {
            source              = gameObject.AddComponent<AudioSource>();
            source.playOnAwake  = false;
            source.spatialBlend = 0;
        }
        source.PlayOneShot( clip , loud * splashVolume );
    }


    void Update()
    {
        bool  hasOcean  = OceanRenderer.Instance != null;
        bool  camUnder  = hasOcean && OceanRenderer.Instance.ViewerHeightAboveWater < 0;
        bool  birdUnder = hasOcean && God.wren != null && surf != null && ( surf.on ? surf.under : BirdUnder() );
        float target    = camUnder ? 1 : birdUnder ? whenOnlyTheBirdIsUnder : 0;

        muffled += ( target - muffled ) * ( 1 - Mathf.Exp( -Time.unscaledDeltaTime * 3 / Mathf.Max( target > muffled ? shutTime : openTime , .01f ) ) );

        if ( muffled < .005f && target == 0 ) {
            muffled = 0;
            if ( filter != null ) filter.enabled = false;
            return;
        }

        if ( filter == null && !FindListener() ) return;

        // evenly up and down the notes , not the numbers
        filter.enabled           = true;
        filter.cutoffFrequency   = open * Mathf.Pow( Mathf.Clamp( muffledTo , 20 , open ) / open , muffled );
        filter.lowpassResonanceQ = Mathf.Lerp( 1 , ring , muffled );
    }

    OceanInfoManager water;

    bool BirdUnder()
    {
        if ( water == null ) water = GetComponent<OceanInfoManager>();
        return water != null && water.distanceToSurface < 0;
    }

    // it has to be on the same object as the listener to be on every sound
    bool FindListener()
    {
        var listener = God.camera != null ? God.camera.GetComponent<AudioListener>() : null;
        if ( listener == null || !listener.isActiveAndEnabled ) listener = FindFirstObjectByType<AudioListener>();
        if ( listener == null ) return false;

        filter = listener.gameObject.AddComponent<AudioLowPassFilter>();
        return true;
    }

}
