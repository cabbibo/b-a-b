using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WrenUtils;

// Torch shadows for FlameDarkness : every torch gets a cube map of how far it can see in each direction
// ( the nearest caster ), baked once since the temple + torches don't move. The post step ( FlameDarkness.shader )
// checks each pixel against it : further from the torch than what the torch sees = behind a column.
// All the cubes go in one cube map array, in the same order as the torches ( the light buffer's ids ).
// Bakes all of them once on enable ( or with the button ), never again after. Turn this off for no shadows.
[ExecuteAlways]
[RequireComponent( typeof(FlameDarkness) )]
public class FlameTorchShadows : MonoBehaviour
{
    [Tooltip( "Everything under here with shadows on casts ( the Temple ). Torches themselves never do" )]
    public Transform casters;

    [Tooltip( "Which LOD of each LODGroup casts ( higher = lower poly, quicker bake, blockier shadows ). Careful : the Maze's LOD1 wraps right round some torches" )]
    public int casterLod = 0;

    public int resolution = 256; // per cube face

    [Range( 0 , 1 )]
    public float strength = 1;
    [Tooltip( "Meters : surfaces this much behind what the torch sees still count as lit ( stops the surface shadowing itself )" )]
    public float bias = 1;
    [Tooltip( "Plus this much more bias per meter away from the torch" )]
    public float biasPerMeter = .01f;
    [Tooltip( "Meters past the caster it takes to go fully dark" )]
    public float softness = 2;

    public float near = .5f;
    [Tooltip( "How far each torch's cube reaches, times its lit radius ( FlameDarkness )" )]
    public float rangeScale = 1.2f;

    [Header( "Debug" )]
    public int baked; // how many torches got baked

    FlameDarkness darkness;
    RenderTexture cubes;    // the array, one cube per torch
    RenderTexture cube;     // one torch's cube, rendered then copied into the array
    Camera        bakeCamera;
    CommandBuffer drawCasters;
    Material      distanceMaterial;

    readonly List<Renderer> casterList = new();

    private void OnEnable()
    {
        darkness = GetComponent<FlameDarkness>();
        Bake();
    }

    private void OnDisable()
    {
        Shader.SetGlobalFloat( "_FlameShadowStrength" , 0 );

        if ( bakeCamera != null ) {
            DestroyImmediate( bakeCamera.gameObject );
        }

        if ( distanceMaterial != null ) {
            DestroyImmediate( distanceMaterial );
        }

        drawCasters?.Release();
        drawCasters = null;

        if ( cubes != null ) cubes.Release();
        if ( cube != null ) cube.Release();
        cubes = null;
        cube = null;
    }

    // every torch's cube, all at once ( after moving torches / the temple, or changing the settings above )
    [EasyButtons.Button( "Bake Torch Cubic Shadowmaps" )]
    [ContextMenu( "Bake Torch Cubic Shadowmaps" )]
    public void Bake()
    {
        baked = 0;

        if ( darkness == null ) darkness = GetComponent<FlameDarkness>();

        // FlameDarkness might not have found its flames yet ( its OnEnable can come after ours )
        var flames = darkness.flames != null ? darkness.flames : darkness.GetComponentInChildren<TempleFlames>();
        int count = flames != null ? flames.torches.Count : 0;

        if ( count == 0 || casters == null ) return;

        Setup( flames , count );

        for ( int i = 0; i < count; i++ ) {
            BakeTorch( flames , i );
        }

        baked = count;
    }

    private static readonly PerfSampler s_perfUpdate = Perf.Sampler( "FlameTorchShadows.Update" , "World" );
    private void Update()
    {
        using var _perf = s_perfUpdate.Auto();

        if ( cubes == null || baked == 0 ) {
            Shader.SetGlobalFloat( "_FlameShadowStrength" , 0 );
            return;
        }

        Shader.SetGlobalTexture( "_FlameShadowCubes" , cubes );
        Shader.SetGlobalFloat( "_FlameShadowStrength" , strength );
        Shader.SetGlobalVector( "_FlameShadowParams" , new Vector4( bias , biasPerMeter , Mathf.Max( softness , .001f ) , 0 ) );
    }

    void Setup( TempleFlames flames , int count )
    {
        baked = 0;

        if ( cubes != null ) cubes.Release();
        if ( cube != null ) cube.Release();

        cubes = new RenderTexture( resolution , resolution , 0 , RenderTextureFormat.RHalf ) {
            dimension = TextureDimension.CubeArray , volumeDepth = count * 6 , filterMode = FilterMode.Bilinear ,
            name = "Flame Torch Shadow Cubes" , hideFlags = HideFlags.HideAndDontSave
        };
        cubes.Create();

        cube = new RenderTexture( resolution , resolution , 16 , RenderTextureFormat.RHalf ) {
            dimension = TextureDimension.Cube , name = "Flame Torch Shadow Cube" , hideFlags = HideFlags.HideAndDontSave
        };
        cube.Create();

        if ( distanceMaterial == null ) {
            distanceMaterial = new Material( Shader.Find( "Hidden/FlameTorchShadowDistance" ) ) { hideFlags = HideFlags.HideAndDontSave };
        }

        // renders nothing itself ( culling mask 0 ) : just clears, then drawCasters draws the casters into each face
        if ( bakeCamera == null ) {
            var go = new GameObject( "Flame Torch Shadow Camera" ) { hideFlags = HideFlags.HideAndDontSave };
            bakeCamera = go.AddComponent<Camera>();
            bakeCamera.enabled = false;
            bakeCamera.cullingMask = 0;
            bakeCamera.clearFlags = CameraClearFlags.SolidColor;
            bakeCamera.backgroundColor = Color.clear; // 1 / distance = 0 : nothing there
            bakeCamera.allowHDR = false;
            bakeCamera.allowMSAA = false;
            bakeCamera.renderingPath = RenderingPath.Forward;

            drawCasters = new CommandBuffer { name = "Flame Torch Shadow Casters" };
            bakeCamera.AddCommandBuffer( CameraEvent.AfterForwardOpaque , drawCasters );
        }

        // the casters : shadows on, the chosen LOD of each LODGroup, never a torch
        var skip = new HashSet<Renderer>();

        foreach (var group in casters.GetComponentsInChildren<LODGroup>( true )) {
            var lods = group.GetLODs();
            int keep = Mathf.Clamp( casterLod , 0 , lods.Length - 1 );

            for ( int l = 0; l < lods.Length; l++ ) {
                if ( l == keep ) continue;
                foreach (var r in lods[l].renderers) if ( r != null ) skip.Add( r );
            }
        }

        casterList.Clear();

        foreach (var r in casters.GetComponentsInChildren<Renderer>()) {
            if ( skip.Contains( r ) || r.shadowCastingMode == ShadowCastingMode.Off || !( r is MeshRenderer ) ) continue;
            if ( IsTorch( flames , r.transform ) ) continue;
            casterList.Add( r );
        }
    }

    bool IsTorch( TempleFlames flames , Transform t )
    {
        foreach (var torch in flames.torches) {
            if ( torch != null && t.IsChildOf( torch ) ) return true;
        }

        return false;
    }

    // the torch's cube : only the casters it can reach, then into its slot in the array
    void BakeTorch( TempleFlames flames , int i )
    {
        if ( flames.torches[i] == null ) return;

        Vector3 center = flames.TorchCenter( i );
        // as far as the torch lights, or its fog reaches when lit ( the override distance, or its lit fog falloff / radius,
        // times the extension , further with a falloffMult under 1 ), whichever's further
        float   reach  = darkness.litRadius * flames.TorchScale( i );
        float   fog    = darkness.fogFalloffDistance > 0 ? darkness.fogFalloffDistance
                       : ( darkness.fogLitFalloff > 0 ? darkness.fogLitFalloff * flames.TorchScale( i ) : reach ) / Mathf.Min( 1 , Mathf.Max( darkness.falloffMult , .01f ) );
        float   range  = Mathf.Max( reach , fog * darkness.fogLightExtension ) * rangeScale;

        drawCasters.Clear();
        drawCasters.SetGlobalVector( "_FlameShadowCenter" , center );

        foreach (var r in casterList) {
            if ( r == null || r.bounds.SqrDistance( center ) > range * range ) continue;

            var mf = r.GetComponent<MeshFilter>();
            int subs = mf != null && mf.sharedMesh != null ? mf.sharedMesh.subMeshCount : 1;

            for ( int s = 0; s < subs; s++ ) {
                drawCasters.DrawRenderer( r , distanceMaterial , s , 0 );
            }
        }

        bakeCamera.transform.SetPositionAndRotation( center , Quaternion.identity );
        bakeCamera.nearClipPlane = near;
        bakeCamera.farClipPlane = Mathf.Max( range , near + 1 );
        bakeCamera.RenderToCubemap( cube , 63 );

        for ( int f = 0; f < 6; f++ ) {
            Graphics.CopyTexture( cube , f , 0 , cubes , i * 6 + f , 0 );
        }
    }
}
