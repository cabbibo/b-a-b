using UnityEngine;
using WrenUtils;
// ( just these : Crest has a [Range] of its own )
using OceanRenderer = Crest.OceanRenderer;

/*

    Water on the camera

    Coming out : a film of water covers it , tears , gathers into drops and runs off , faster when you're
    flying faster . Going in : the same thing with air , sliding up .

    It's a real little film and not a picture of drops : it thins as it dries , wherever it gets too thin it
    tears open , and what's left pulls itself together ( oceanLens.shader ) . So it's different every time .

    Runs after everything else on the camera , and only while there's water on it .
    Crest already does the fog and the line of water across the middle .

*/
public class OceanLens : MonoBehaviour
{

    [Tooltip( "How much the water bends the picture , coming out" )]
    [Range( 0 , 2 )] public float water = 1;
    [Tooltip( "And the air , going in" )]
    [Range( 0 , 2 )] public float air = 1;

    [Tooltip( "Seconds the water takes to run off" )]
    public float waterTime = 4.2f;
    [Tooltip( "Seconds the air takes to slide off" )]
    public float airTime = 1.5f;

    [Tooltip( "How fast the drops run" )]
    public float runSpeed = 1;
    [Tooltip( "How much flying fast blows them out to the edges" )]
    public float blow = 1;
    [Tooltip( "How big the drops are . 1 = the film is 200 pixels high , 2 = 100" )]
    [Range( .4f , 3 )] public float dropSize = 1;
    [Range( 0 , 1 )] public float shine = .6f;

    [Tooltip( "How much the picture sways the whole time you're under" )]
    [Range( 0 , 3 )] public float sway = 1;


    bool  under;
    bool  known;
    bool  isAir;
    bool  fill;
    float wet;
    float age;
    float dry;
    float seed;
    float swaying;

    Material       material;
    RenderTexture  film;
    RenderTexture  other;
    OceanLensImage image;


    void LateUpdate()
    {
        var cam = God.camera;
        if ( cam == null ) return;

        bool hasOcean = OceanRenderer.Instance != null;
        bool nowUnder = hasOcean && OceanRenderer.Instance.ViewerHeightAboveWater < 0;

        if ( !hasOcean ) {
            wet   = 0;
            known = false;
        } else if ( !known ) {
            known = true;
        } else if ( nowUnder != under ) {
            Splash( nowUnder );
        }
        under = nowUnder;

        float dt = Time.deltaTime;
        if ( wet > 0 ) {
            float full = Mathf.Max( isAir ? airTime : waterTime , .05f );
            age += dt;
            dry += dt * ( isAir ? .45f : .48f ) / full;
            wet  = Mathf.Clamp01( ( full - age ) / ( full * .35f ) );
        }
        swaying = Mathf.MoveTowards( swaying , under ? 1 : 0 , dt * 3 );

        // nothing on the camera , nothing to do
        bool needed = wet > 0 || swaying * sway > 0;
        if ( needed && ( image == null || image.gameObject != cam.gameObject ) ) {
            if ( image != null ) Destroy( image );
            image      = cam.gameObject.AddComponent<OceanLensImage>();
            image.lens = this;
        }
        if ( image != null ) image.enabled = needed;
    }

    void Splash( bool withAir )
    {
        isAir = withAir;
        fill  = true;
        wet   = 1;
        age   = 0;
        dry   = withAir ? .5f : .3f;
        seed  = Random.value * 40;
    }


    public void Render( RenderTexture from , RenderTexture to )
    {
        if ( material == null ) {
            var shader = Resources.Load<Shader>( "Shaders/Special/oceanLens" );
            if ( shader != null ) material = new Material( shader );
        }
        if ( material == null ) {
            Graphics.Blit( from , to );
            return;
        }

        float aspect = from.width / (float)from.height;
        material.SetFloat( "_Aspect" , aspect );
        material.SetFloat( "_Seed" , seed );

        if ( wet > 0 ) Run( aspect );

        material.SetTexture( "_Film" , wet > 0 ? (Texture)film : Texture2D.blackTexture );
        material.SetFloat( "_Wet" , wet * ( isAir ? air : water ) );
        material.SetFloat( "_Air" , isAir ? 1 : 0 );
        material.SetFloat( "_Shine" , shine );
        material.SetFloat( "_Sway" , swaying * sway );
        Graphics.Blit( from , to , material , 1 );
    }

    void Run( float aspect )
    {
        int small = Mathf.Clamp( Mathf.RoundToInt( 200 / dropSize ) , 32 , 512 );
        int w     = aspect > 1 ? Mathf.RoundToInt( small * aspect ) : small;
        int h     = aspect > 1 ? small : Mathf.RoundToInt( small / aspect );

        if ( film == null || film.width != w || film.height != h ) {
            Release();
            film  = NewFilm( w , h );
            other = NewFilm( w , h );
            fill  = true;
        }

        var     t     = image.transform;
        Vector2 down  = new Vector2( -t.right.y , -t.up.y );
        float   speed = God.wren != null ? God.wren.physics.rb.velocity.magnitude : 0;

        // air goes up , water goes down
        down *= ( isAir ? -.75f : .55f ) * runSpeed;

        material.SetVector( "_Down" , down );
        material.SetFloat( "_Blow" , isAir ? .3f : Mathf.Clamp01( speed / 60 ) * 1.5f * blow );
        material.SetFloat( "_Dry" , dry );

        int   steps = fill ? 2 : Mathf.Clamp( Mathf.RoundToInt( Time.deltaTime * 120 ) , 1 , 4 );
        float dt    = Mathf.Min( Time.deltaTime / steps , .012f );

        for ( int i = 0; i < steps; i++ ) {
            material.SetFloat( "_Fill" , fill ? 1 : 0 );
            material.SetFloat( "_Dt" , dt );
            Graphics.Blit( film , other , material , 0 );
            ( film , other ) = ( other , film );
            fill = false;
        }
    }

    static RenderTexture NewFilm( int w , int h )
    {
        var t = new RenderTexture( w , h , 0 , RenderTextureFormat.RHalf , RenderTextureReadWrite.Linear ) {
            name       = "Water on the camera" ,
            filterMode = FilterMode.Bilinear ,
            wrapMode   = TextureWrapMode.Clamp
        };
        t.Create();
        return t;
    }

    void Release()
    {
        if ( film != null ) { film.Release(); Destroy( film ); }
        if ( other != null ) { other.Release(); Destroy( other ); }
        film = other = null;
    }

    void OnDisable()
    {
        wet   = swaying = 0;
        known = false;
        if ( image != null ) Destroy( image );
        image = null;
        Release();
        if ( material != null ) Destroy( material );
        material = null;
    }

}


// goes on the camera by itself
public class OceanLensImage : MonoBehaviour
{
    [System.NonSerialized] public OceanLens lens;

    void OnRenderImage( RenderTexture from , RenderTexture to )
    {
        if ( lens != null ) lens.Render( from , to );
        else Graphics.Blit( from , to );
    }
}
