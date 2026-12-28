using UnityEngine;
using WrenUtils;
using OceanRenderer = Crest.OceanRenderer;
using ShapeWaves = Crest.ShapeWaves;
using WindZone = WrenUtils.WindZone;

// Tells the weather about the game : the camera , the sea , which way the wind blows , how high the land goes .
// Makes itself when the game starts , nothing to add to a scene .
[DefaultExecutionOrder( -40 )] // ( after MainTaskWatcher , before WeatherManager )
public class WeatherWorld : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.AfterSceneLoad )]
    static void Make()
    {
        var go = new GameObject( "Weather World" );
        DontDestroyOnLoad( go );
        go.AddComponent<WeatherWorld>();
    }

    Vector3       wind = new Vector3( .92f , 0 , .4f );
    Vector3       gust;
    float         ground;
    OceanRenderer ocean;
    ShapeWaves    waves;
    Terrain       land;
    float         landTop;
    Vector2       middle;

    void Update()
    {
        if ( God.instance == null || God.weatherManager == null ) return;

        var  w        = new WeatherManager.World { camera = God.camera , sea = WeatherManager.NoSea };
        bool arriving = God.sceneController == null || God.sceneController.inLoadingTransition;
        w.arriving    = arriving;

        // the sea
        var sea = OceanRenderer.Instance;
        if ( sea != ocean ) {
            ocean = sea;
            waves = sea != null ? FindObjectOfType<ShapeWaves>() : null;
        }
        if ( sea != null && sea.isActiveAndEnabled ) {
            Vector3 middle = sea.Root.position;
            w.sea       = sea.SeaLevel;
            w.under     = sea.ViewerHeightAboveWater < 0;
            w.seaMiddle = new Vector4( middle.x , middle.y , middle.z , sea.CurrentLodCount );
        }

        Blow( arriving );
        w.wind = wind;
        w.gust = gust;

        Land( w.camera , w.sea , arriving );
        w.ground  = Mathf.Max( ground , w.sea );
        w.middle  = middle;
        w.ceiling = land != null ? landTop : Mathf.Max( w.sea , 0 ) + 900;

        God.weatherManager.world = w;
        WeatherEffect.Keep( w.camera );

        // the thunder goes through the same mixer as the rest
        var lightning = God.weatherManager.lightningManager;
        if ( lightning != null && lightning.mixer == null && God.audio != null && God.audio.defaultMixer != null ) {
            var groups = God.audio.defaultMixer.FindMatchingGroups( "default" );
            if ( groups.Length > 0 ) lightning.mixer = groups[0];
        }
    }

    // the way you've painted it , or the way the waves are going , and any wind zone you're in on top
    void Blow( bool arriving )
    {
        Vector3 way = Vector3.zero;
        if ( God.hasIslandData && God.islandData != null ) way = God.islandData.currentWindDirection;
        way.y = 0;

        if ( way.sqrMagnitude < .02f * .02f ) {
            Vector2 run = waves != null ? waves.PrimaryWaveDirection : new Vector2( .92f , .4f );
            way = new Vector3( run.x , 0 , run.y );
        }

        Vector3 zones = Vector3.zero;
        foreach (var zone in WindZone.all) {
            if ( zone != null && zone.wrenInside ) zones += zone.WindDirection * zone.windPower;
        }

        // slowly , or a whole sky of rain would swing round at once
        float k = arriving ? 1 : 1 - Mathf.Exp( -Time.deltaTime * .8f );
        wind = Vector3.Slerp( wind , way.normalized , k ).normalized;
        gust = Vector3.Lerp( gust , Vector3.ClampMagnitude( zones , 22 ) , k );
    }

    // the clouds are a way above the highest of it
    void Land( Camera cam , float sea , bool arriving )
    {
        var now = God.terrain;
        if ( now != land ) {
            land = now;
            if ( land != null && land.terrainData != null ) {
                Vector3 at   = land.transform.position;
                Vector3 size = land.terrainData.size;
                landTop = at.y + land.terrainData.bounds.max.y + 400;
                middle  = new Vector2( at.x + size.x / 2 , at.z + size.z / 2 );
            } else {
                middle = Vector2.zero;
            }
            arriving = true;
        }
        if ( land == null || cam == null ) return;

        float h = land.SampleHeight( cam.transform.position ) + land.transform.position.y;
        ground = arriving ? h : Mathf.Lerp( ground , h , 1 - Mathf.Exp( -Time.deltaTime * .7f ) );
    }
}
