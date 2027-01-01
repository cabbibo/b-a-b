using LivingBirds;
using UnityEngine;

namespace Biomes
{
// The colors of the biomes on the ground: every biome's scheme , blended by the paint , as four small pictures of the island
// ( ground , steep , shade , lines ). Only for terrains whose shader reads them ( BiomeColors.cginc ).
public partial class PaintedBiomes
{
    static readonly int Colors = Shader.PropertyToID( "_BiomeColors" ) , ColorsAt = Shader.PropertyToID( "_BiomeColorsAt" );

    Texture2DArray colors;
    Terrain        colored;

    void EndGround()
    {
        Tell( Vector4.zero );
        colored = null;
        if ( colors != null ) { if ( Application.isPlaying ) Destroy( colors ); else DestroyImmediate( colors ); }
        colors = null;
    }

    // on the terrain itself , so other islands with the same material keep their own look
    void Tell( Vector4 at )
    {
        if ( colored == null ) return;
        var block = new MaterialPropertyBlock();
        colored.GetSplatMaterialPropertyBlock( block );
        if ( colors != null ) block.SetTexture( Colors , colors );
        block.SetVector( ColorsAt , at );
        colored.SetSplatMaterialPropertyBlock( block );
    }

    void Ground()
    {
        const int N = CrowdPaint.N;
        IslandData i = Island(); Vector3 size = Size();
        if ( i == null || size.x <= 0f ) return;
        if ( colored != i.terrain ) { Tell( Vector4.zero ); colored = i.terrain; }

        // rgb: times how much , so it blends right where a biome ends. a: how much
        var sum = new Color[4][]; bool any = false;
        for ( int k = 0; k < 4; k++ ) sum[k] = new Color[N * N];
        for ( int b = 0; b < brushes.Count; b++ ) {
            if ( brushes[b].biome == null || brushes[b].what != What.Whole ) continue;
            BiomeSO.Scheme s = brushes[b].biome.Colors;
            if ( s.howMuch <= 0f ) continue;
            float[] paint = PaintOf( b , out float full );
            if ( paint == null || full <= 0f ) continue;
            any = true;
            Color[] of = { s.ground , s.steep , s.shade , s.lines };
            for ( int k = 0; k < 4; k++ ) {
                Color c = QualitySettings.activeColorSpace == ColorSpace.Linear ? of[k].linear : of[k]; c.a = 1f;
                Color[] to = sum[k];
                for ( int p = 0; p < to.Length; p++ ) if ( paint[p] > 0f ) to[p] += c * ( paint[p] * s.howMuch );
            }
        }
        if ( !any ) { Tell( Vector4.zero ); return; }

        if ( colors == null ) colors = new Texture2DArray( N , N , 4 , TextureFormat.RGBAHalf , false , true ) { name = "Colors of the biomes" , wrapMode = TextureWrapMode.Clamp , filterMode = FilterMode.Bilinear , hideFlags = HideFlags.HideAndDontSave };
        for ( int k = 0; k < 4; k++ ) {
            Color[] to = sum[k];
            for ( int p = 0; p < to.Length; p++ ) if ( to[p].a > 1f ) to[p] /= to[p].a;       // more biomes than ground
            colors.SetPixels( to , k );
        }
        colors.Apply( false );
        Vector3 from = i.transform.position;
        Tell( new Vector4( from.x , from.z , 1f / size.x , 1f / size.z ) );
    }
}
}
