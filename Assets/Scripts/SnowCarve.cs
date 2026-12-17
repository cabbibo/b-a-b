using UnityEngine;
using WrenUtils;

/*

    SNOW CARVE. The mountain's snow , pushed in where the bird goes : fly close over it and it's pressed down under
    you , crash into it and it's a crater. AnalogSnowboarding's carve , for a bird.

    One texture over the whole terrain ( in its own xz ) : 0 = untouched snow , 1 = pressed all the way down ( the
    Snow Depth on the terrain's material ). Each frame the bird stamps a line from where it was to where it is , as
    deep as it is close to the snow ( so it's a trench , not dots , however fast it goes ). The terrain shader
    ( Islands/Mountain/Terrain ) traces down into the snow against it , so the trench is really there , lit inside.

    Put it on the terrain ( or anywhere , and give it the terrain ). Sets the globals _SnowCarveTex , _SnowCarveRect ( the terrain's corner xz , its size xz )
    and the _SNOW_CARVE keyword while it's on.

*/
public class SnowCarve : MonoBehaviour
{
    [Tooltip( "Texels over the whole terrain : more = sharper trenches , more memory" )]
    public int resolution = 2048;

    [Tooltip( "The snow. Empty = this object's terrain , else the one on the mountain's snow shader" )]
    public Terrain terrain;

    [Tooltip( "What carves. Empty = the bird" )]
    public Transform target;

    [Header( "The trench" )]
    [Tooltip( "Metres : how wide the trench is ( half of it ) right at the snow" )]
    public float radius = 3;

    [Tooltip( "Metres above the snow the bird starts pressing it in" )]
    public float reach = 8;

    [Tooltip( "How the trench deepens as the bird gets closer : 1 = evenly , higher = only really close" )]
    public float closenessPower = 2;

    [Header( "Crashing in" )]
    [Tooltip( "The crater , times radius" )]
    public float crashRadius = 3;

    [Header( "Over time" )]
    [Tooltip( "How fast the snow fills back in , per second ( 0 = never , the trenches stay )" )]
    public float refill = 0;

    [Tooltip( "Metres : further than this in a frame the bird jumped ( respawn , portal ) , so no line all the way there" )]
    public float maxStep = 60;

    [Tooltip( "Hidden/SnowCarveBrush , filled in when it's added ( kept here so builds have it )" )]
    public Shader brushShader;

    [Header( "Now ( to see it's working )" )]
    [Tooltip( "Metres the bird is above the snow ( carves under Reach )" )]
    public float aboveSnow;

    [Tooltip( "How deep it's carving right now , 0-1" )]
    public float carving;

    public RenderTexture carve { get; private set; }

    static SnowCarve active;

    Material brush;
    bool     warned;
    Vector3  last;
    bool     haveLast;

    static readonly int CarveTexId  = Shader.PropertyToID( "_SnowCarveTex" );
    static readonly int CarveRectId = Shader.PropertyToID( "_SnowCarveRect" );
    static readonly int FromId      = Shader.PropertyToID( "_From" );
    static readonly int ToId        = Shader.PropertyToID( "_To" );
    static readonly int RadiusId    = Shader.PropertyToID( "_RadiusUV" );
    static readonly int DepthId     = Shader.PropertyToID( "_Depth" );
    static readonly int RefillId    = Shader.PropertyToID( "_Refill" );


    void OnEnable()
    {
        Setup();
    }


    // ( again if the scripts were reloaded while playing : what isn't saved is gone then , and OnEnable doesn't come again )
    void Setup()
    {
        if ( terrain == null || terrain.terrainData == null ) terrain = FindTerrain();
        if ( terrain == null ) {
            if ( !warned ) Debug.LogWarning( "SnowCarve on " + name + " : no terrain with terrain data , give it the mountain's terrain" , this );
            warned = true;
            return;
        }

        if ( brushShader == null ) brushShader = Shader.Find( "Hidden/SnowCarveBrush" );
        if ( brushShader == null ) {
            Debug.LogWarning( "SnowCarve : no Hidden/SnowCarveBrush shader" );
            return;
        }

        if ( brush == null ) brush = new Material( brushShader ) { hideFlags = HideFlags.HideAndDontSave };

        if ( carve != null ) {
            carve.Release();
            Destroy( carve );
        }

        carve = new RenderTexture( resolution , resolution , 0 , RenderTextureFormat.RHalf ) {
            name = "Snow Carve" , wrapMode = TextureWrapMode.Clamp , filterMode = FilterMode.Bilinear
        };
        carve.Create();

        // untouched
        var was = RenderTexture.active;
        RenderTexture.active = carve;
        GL.Clear( false , true , Color.clear );
        RenderTexture.active = was;

        active   = this;
        haveLast = false;

        var tSize = terrain.terrainData.size;
        Debug.Log( "SnowCarve : carving " + terrain.name + " ( " + tSize.x + " x " + tSize.z + " m , a texel is " +
                   ( Mathf.Max( tSize.x , tSize.z ) / resolution ).ToString( "0.0" ) + " m )" , this );

        Shader.SetGlobalTexture( CarveTexId , carve );
        // ( not filled in for a global texture : the shader's blur and its trench walls go by it )
        Shader.SetGlobalVector( "_SnowCarveTex_TexelSize" , new Vector4( 1f / carve.width , 1f / carve.height , carve.width , carve.height ) );
        Shader.EnableKeyword( "_SNOW_CARVE" );
    }


    void Reset()
    {
        brushShader = Shader.Find( "Hidden/SnowCarveBrush" );
    }


    void OnDisable()
    {
        if ( active == this ) {
            active = null;
            Shader.DisableKeyword( "_SNOW_CARVE" );
        }

        if ( carve != null ) {
            carve.Release();
            Destroy( carve );
        }

        if ( brush != null ) Destroy( brush );
    }


    void Update()
    {
        if ( terrain == null || brush == null || carve == null ) Setup();
        if ( terrain == null || terrain.terrainData == null || brushShader == null ) return;

        var size   = terrain.terrainData.size;
        var corner = terrain.transform.position;
        Shader.SetGlobalVector( CarveRectId , new Vector4( corner.x , corner.z , size.x , size.z ) );

        if ( refill > 0 ) {
            brush.SetFloat( RefillId , refill * Time.deltaTime );
            Graphics.Blit( null , carve , brush , 1 );
        }

        var t = target != null ? target : God.wren != null ? God.wren.transform : null;
        if ( t == null ) {
            haveLast = false;
            return;
        }

        var now = t.position;
        if ( !haveLast || ( now - last ).magnitude > maxStep ) last = now;

        // how close to the snow ( its top , where the shader lifts the terrain to )
        float above     = now.y - SnowTop( now );
        float closeness = 1 - Mathf.Clamp01( above / Mathf.Max( reach , .01f ) );

        aboveSnow = above;
        carving   = closeness > 0 ? Mathf.Pow( closeness , closenessPower ) : 0;

        if ( closeness > 0 ) Stamp( last , now , radius * Mathf.Lerp( .5f , 1 , closeness ) , Mathf.Pow( closeness , closenessPower ) );

        last     = now;
        haveLast = true;
    }


    // the bird crashed ( Wren.Crash ) : a crater where it went in
    public static void Crashed( Vector3 point )
    {
        if ( active == null ) return;
        active.Stamp( point , point , active.radius * active.crashRadius , 1 );
    }


    // a line of snow pressed in from a to b , depth 0-1 ( only ever deeper : what's there already stays )
    void Stamp( Vector3 a , Vector3 b , float metres , float depth )
    {
        if ( depth <= 0 || carve == null || brush == null || terrain == null || terrain.terrainData == null ) return;

        var size = terrain.terrainData.size;

        // never thinner than a couple of texels , or it falls between them and leaves nothing
        metres = Mathf.Max( metres , 2 * Mathf.Max( size.x , size.z ) / carve.width );

        brush.SetVector( FromId , UV( a ) );
        brush.SetVector( ToId , UV( b ) );
        brush.SetVector( RadiusId , new Vector4( metres / size.x , metres / size.z , 0 , 0 ) );
        brush.SetFloat( DepthId , depth );
        Graphics.Blit( null , carve , brush , 0 );
    }


    // this object's , else the mountain's ( the one with the snow shader ) , else any with terrain data
    Terrain FindTerrain()
    {
        var own = GetComponent<Terrain>();
        if ( own != null && own.terrainData != null ) return own;

        Terrain any = null;
        foreach (var t in Terrain.activeTerrains) {
            if ( t == null || t.terrainData == null ) continue;
            if ( t.materialTemplate != null && t.materialTemplate.HasProperty( "_CarveDepth" ) ) return t;
            if ( any == null ) any = t;
        }

        return any;
    }


    Vector2 UV( Vector3 world )
    {
        var size   = terrain.terrainData.size;
        var corner = terrain.transform.position;
        return new Vector2( ( world.x - corner.x ) / size.x , ( world.z - corner.z ) / size.z );
    }


    float SnowTop( Vector3 world )
    {
        var mat   = terrain.materialTemplate;
        float lift = mat != null && mat.HasProperty( "_CarveDepth" ) ? mat.GetFloat( "_CarveDepth" ) : 0;
        return terrain.SampleHeight( world ) + terrain.transform.position.y + lift;
    }
}
