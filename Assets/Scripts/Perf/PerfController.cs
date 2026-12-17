using System;
using UnityEngine;

// ------------------------------------------------------------------------------------------------
// PerfController : three quality levels ( Light / Medium / Ultra ) the player picks in the
// Options menu. Each level is a Preset of Unity quality settings ( shadows , lod bias , aa ... )
// you tune on the asset : Assets > Create > Bird Island > Perf Controller , saved into a
// Resources folder as "PerfController". With no asset the defaults below are used.
//
// Changing a preset on the asset while playing re-applies it straight away.
//
// For our own systems ( bird LODs , particle counts ... ) : read PerfController.detail
// ( 0..1 ) and / or listen to PerfController.OnLevelChanged. Later this is where dynamic
// LOD can push the level / detail around at runtime.
// ------------------------------------------------------------------------------------------------

public enum PerfLevel { Light, Medium, Ultra }

[CreateAssetMenu(menuName = "Bird Island/Perf Controller", fileName = "PerfController")]
public class PerfController : ScriptableObject
{
    [Serializable]
    public class Preset
    {
        [Header("Shadows")]
        public ShadowQuality shadows = ShadowQuality.All;
        public ShadowResolution shadowResolution = ShadowResolution.High;
        public float shadowDistance = 150;
        [Tooltip("0 , 2 or 4")]
        public int shadowCascades = 2;

        [Header("Detail")]
        [Tooltip("How far out LOD Groups keep their detailed meshes : 2 = twice as far before dropping to a simpler LOD , .5 = half")]
        public float lodBias = 1;
        [Tooltip("0 = every LOD can show , 1 = never the most detailed ( LOD0 ) , 2 = never LOD0 or LOD1 ...")]
        public int maximumLODLevel = 0;
        [Tooltip("0 = full res textures , 1 = half , 2 = quarter")]
        public int textureMipLimit = 0;
        public AnisotropicFiltering anisotropicFiltering = AnisotropicFiltering.Enable;

        [Header("Terrain ( LODs don't touch terrains : these do )")]
        [Tooltip("Off : every terrain keeps its own settings")]
        public bool overrideTerrain = true;
        [Tooltip("Lower = more triangles , the detail kept further out ( 1 = finest , Unity's default 5 )")]
        public float terrainPixelError = 5;
        [Tooltip("Meters the grass / detail meshes draw out to")]
        public float terrainDetailDistance = 80;
        [Tooltip("0..1 , how much of the grass / details are drawn")]
        public float terrainDetailDensity = 1;
        [Tooltip("Meters the terrain trees draw out to")]
        public float terrainTreeDistance = 2000;
        [Tooltip("Meters till trees turn into flat billboards")]
        public float terrainBillboardStart = 100;
        [Tooltip("Meters past which the terrain uses its cheap low res base map texture")]
        public float terrainBasemapDistance = 1000;

        [Header("Lights / Effects")]
        public int pixelLightCount = 4;
        [Tooltip("0 , 2 , 4 or 8")]
        public int antiAliasing = 2;
        public bool softParticles = true;
        public bool realtimeReflectionProbes = true;

        [Header("Frame")]
        public int vSyncCount = 1;
        public int targetFrameRate = -1;

        [Header("Ours")]
        [Tooltip("0..1 , for our own systems to scale by ( bird counts , lod distances ... )")]
        [Range(0, 1)]
        public float detail = 1;

        public void Apply()
        {
            QualitySettings.shadows = shadows;
            QualitySettings.shadowResolution = shadowResolution;
            QualitySettings.shadowDistance = shadowDistance;
            QualitySettings.shadowCascades = shadowCascades;
            QualitySettings.lodBias = lodBias;
            QualitySettings.maximumLODLevel = maximumLODLevel;
            QualitySettings.globalTextureMipmapLimit = textureMipLimit;
            QualitySettings.anisotropicFiltering = anisotropicFiltering;
            QualitySettings.pixelLightCount = pixelLightCount;
            QualitySettings.antiAliasing = antiAliasing;
            QualitySettings.softParticles = softParticles;
            QualitySettings.realtimeReflectionProbes = realtimeReflectionProbes;
            QualitySettings.vSyncCount = vSyncCount;
            Application.targetFrameRate = targetFrameRate;

            QualitySettings.terrainQualityOverrides = overrideTerrain ? AllTerrainOverrides : 0;
            QualitySettings.terrainPixelError = terrainPixelError;
            QualitySettings.terrainDetailDistance = terrainDetailDistance;
            QualitySettings.terrainDetailDensityScale = terrainDetailDensity;
            QualitySettings.terrainTreeDistance = terrainTreeDistance;
            QualitySettings.terrainBillboardStart = terrainBillboardStart;
            QualitySettings.terrainBasemapDistance = terrainBasemapDistance;
        }

        const TerrainQualityOverrides AllTerrainOverrides =
            TerrainQualityOverrides.PixelError | TerrainQualityOverrides.DetailDistance | TerrainQualityOverrides.DetailDensity |
            TerrainQualityOverrides.TreeDistance | TerrainQualityOverrides.BillboardStart | TerrainQualityOverrides.BasemapDistance;

        // what unity has set right now ( used to put the editor's settings back after play )
        public static Preset FromCurrent()
        {
            return new Preset
            {
                shadows = QualitySettings.shadows,
                shadowResolution = QualitySettings.shadowResolution,
                shadowDistance = QualitySettings.shadowDistance,
                shadowCascades = QualitySettings.shadowCascades,
                lodBias = QualitySettings.lodBias,
                maximumLODLevel = QualitySettings.maximumLODLevel,
                textureMipLimit = QualitySettings.globalTextureMipmapLimit,
                anisotropicFiltering = QualitySettings.anisotropicFiltering,
                pixelLightCount = QualitySettings.pixelLightCount,
                antiAliasing = QualitySettings.antiAliasing,
                softParticles = QualitySettings.softParticles,
                realtimeReflectionProbes = QualitySettings.realtimeReflectionProbes,
                vSyncCount = QualitySettings.vSyncCount,
                targetFrameRate = Application.targetFrameRate,
                overrideTerrain = QualitySettings.terrainQualityOverrides != 0,
                terrainPixelError = QualitySettings.terrainPixelError,
                terrainDetailDistance = QualitySettings.terrainDetailDistance,
                terrainDetailDensity = QualitySettings.terrainDetailDensityScale,
                terrainTreeDistance = QualitySettings.terrainTreeDistance,
                terrainBillboardStart = QualitySettings.terrainBillboardStart,
                terrainBasemapDistance = QualitySettings.terrainBasemapDistance,
            };
        }
    }

    public PerfLevel defaultLevel = PerfLevel.Ultra;

    public Preset light = new Preset
    {
        shadows = ShadowQuality.HardOnly,
        shadowResolution = ShadowResolution.Low,
        shadowDistance = 60,
        shadowCascades = 0,
        lodBias = .5f,
        maximumLODLevel = 1,
        textureMipLimit = 1,
        anisotropicFiltering = AnisotropicFiltering.Disable,
        pixelLightCount = 1,
        antiAliasing = 0,
        softParticles = false,
        realtimeReflectionProbes = false,
        terrainPixelError = 12,
        terrainDetailDistance = 40,
        terrainDetailDensity = .4f,
        terrainTreeDistance = 600,
        terrainBillboardStart = 50,
        terrainBasemapDistance = 300,
        detail = .4f,
    };

    public Preset medium = new Preset();

    public Preset ultra = new Preset
    {
        shadows = ShadowQuality.All,
        shadowResolution = ShadowResolution.VeryHigh,
        shadowDistance = 6000, // the old Ultra quality level's ( its cascade splits are made for it )
        shadowCascades = 4,
        lodBias = 4,                    // the detailed meshes hold twice as far out as they used to
        anisotropicFiltering = AnisotropicFiltering.ForceEnable,
        pixelLightCount = 8,
        antiAliasing = 4,
        terrainPixelError = 1,          // finest
        terrainDetailDistance = 300,
        terrainTreeDistance = 6000,
        terrainBillboardStart = 500,
        terrainBasemapDistance = 8000,  // ( the islands' terrains are 8192 across : the real shader all the way out )
        detail = 1,
    };

    public Preset For(PerfLevel level)
    {
        return level == PerfLevel.Light ? light : level == PerfLevel.Ultra ? ultra : medium;
    }


    // -------------------------------------------------- static side

    const string SaveKey = "_PerfLevel";

    static PerfController _config;
    public static PerfController config
    {
        get
        {
            if (_config == null) { _config = Resources.Load<PerfController>("PerfController"); }
            if (_config == null) { _config = CreateInstance<PerfController>(); }
            return _config;
        }
    }

    public static PerfLevel current { get; private set; }
    public static float detail => config.For(current).detail;

    public static event Action<PerfLevel> OnLevelChanged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
#if UNITY_EDITOR
        // setting QualitySettings in play mode sticks after play : put the editor's ones back
        var editorSettings = Preset.FromCurrent();
        UnityEditor.EditorApplication.playModeStateChanged += s => {
            if ( s == UnityEditor.PlayModeStateChange.EnteredEditMode ) { editorSettings.Apply(); }
        };
#endif
#if UNITY_EDITOR
        // always Ultra in the editor ( not whatever was last picked in the Options menu )
        Set(PerfLevel.Ultra);
#else
        Set((PerfLevel)PlayerPrefs.GetInt(SaveKey, (int)config.defaultLevel));
#endif
    }

    public static void Set(PerfLevel level)
    {
        current = (PerfLevel)Mathf.Clamp((int)level, 0, 2);
        config.For(current).Apply();
        PlayerPrefs.SetInt(SaveKey, (int)current);
        OnLevelChanged?.Invoke(current);
    }

    public static void Next() => Set((PerfLevel)(((int)current + 1) % 3));
    public static void Previous() => Set((PerfLevel)(((int)current + 2) % 3));

    // tweaking the asset while playing shows up straight away
    void OnValidate()
    {
        if (Application.isPlaying && this == _config) { Set(current); }
    }
}
