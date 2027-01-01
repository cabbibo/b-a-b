using System.Collections.Generic;
using UnityEngine;
using WrenUtils;

namespace Plants
{
// Plants lean away when a bird flies by , swing back , and pass it on to their neighbours. All of it on the graphics card:
// a square of springs that travels with you ( plantPush.compute ) , read by every painted plant at its foot ( PlantBend.cginc ).
//
// Nothing to set up. It's there while something that bends is drawn , and gone when nothing is.
// How much: "Bends" on Flowers and grass ( all of them ) and on each plant.
// Anything else that should push:  PlantPush.Push( where , how far round , how hard ) every frame.
[DefaultExecutionOrder( 900 )]      // after the birds have moved
public class PlantPush : MonoBehaviour
{
    const int   SIZE   = 256 , MOST = 16;
    const float ACROSS = 96f;               // units
    const float TEXEL  = ACROSS / SIZE;

    public static float stiff = 42f , slow = 2.6f , spread = 90f , round = 6f , force = 34f;

    static PlantPush it;
    static float     wanted = -9f;

    struct One { public Vector3 was , now; public float round , force; }
    readonly List<One> pushes = new List<One>();
    readonly Dictionary<Object , Vector3> before = new Dictionary<Object , Vector3>();
    readonly Vector4[] was = new Vector4[MOST] , now = new Vector4[MOST] , way = new Vector4[MOST];

    ComputeShader   shader;
    RenderTexture[] lean = new RenderTexture[2] , high = new RenderTexture[2];
    int             side;
    Vector2Int      corner;     // in texels
    bool            fresh;

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    static void Forget() { it = null; wanted = -9f; Shader.SetGlobalVector( "_PlantPushAt" , Vector4.zero ); }

    // Whoever draws plants that bend says so every frame.
    public static void Wanted()
    {
        if ( !Application.isPlaying ) return;
        wanted = Time.unscaledTime;
        if ( it != null || !SystemInfo.supportsComputeShaders ) return;
        it = new GameObject( "Plants bending" ) { hideFlags = HideFlags.HideInHierarchy }.AddComponent<PlantPush>();
        DontDestroyOnLoad( it.gameObject );
    }

    // who: the thing itself , so it's known where it was a frame ago
    public static void Push( Object who , Vector3 at , float round , float force )
    {
        if ( it == null || who == null ) return;
        if ( !it.before.TryGetValue( who , out Vector3 from ) || ( from - at ).sqrMagnitude > 900f ) from = at;     // new , or put somewhere else
        it.before[who] = at;
        it.pushes.Add( new One { was = from , now = at , round = round , force = force } );
    }

    private void LateUpdate()
    {
        if ( Time.unscaledTime - wanted > 1f ) { Release(); return; }
        if ( Time.deltaTime <= 0f || !Middle( out Vector3 you ) ) { pushes.Clear(); return; }
        if ( shader == null && ( shader = Resources.Load<ComputeShader>( "Shaders/Compute/plantPush" ) ) == null ) { enabled = false; return; }
        if ( lean[0] == null || !lean[0].IsCreated() ) Make();

        var at    = new Vector2Int( Mathf.RoundToInt( you.x / TEXEL ) - SIZE / 2 , Mathf.RoundToInt( you.z / TEXEL ) - SIZE / 2 );
        var moved = fresh ? new Vector2Int( SIZE * 2 , SIZE * 2 ) : at - corner;
        corner = at; fresh = false;

        float dt = Mathf.Min( Time.deltaTime , 1f / 30f );
        int   n  = 0;
        foreach ( One o in pushes ) {
            if ( n == MOST ) break;
            float up = o.now.y - Ground( o.now );
            if ( up > 60f || up < -5f ) continue;
            Vector3 v = ( o.now - o.was ) / Time.deltaTime;
            float speed = new Vector2( v.x , v.z ).magnitude , fast = Mathf.Clamp01( speed / 18f );
            was[n] = new Vector4( o.was.x , o.was.y , o.was.z , o.round );
            // a fast one is over it for a shorter time , so it has to push harder to move it more
            now[n] = new Vector4( o.now.x , o.now.y , o.now.z , o.force * Mathf.Lerp( .3f , 1f , fast ) * Mathf.Pow( Mathf.Max( 1f , speed / 18f ) , 1.15f ) );
            way[n] = new Vector4( v.x , v.z , 0f , 0f ) / Mathf.Max( speed , 18f );
            way[n].z = Mathf.Max( 0f , up );
            n++;
        }
        pushes.Clear();
        if ( before.Count > 64 ) before.Clear();

        int other = 1 - side;
        shader.SetInt( "_Size" , SIZE );
        shader.SetInts( "_Shift" , moved.x , moved.y );
        shader.SetVector( "_Corner" , (Vector2)corner * TEXEL );
        shader.SetFloat( "_Texel" , TEXEL );
        shader.SetFloat( "_DT" , dt );
        shader.SetFloat( "_Stiff" , stiff );
        shader.SetFloat( "_Slow" , slow );
        shader.SetFloat( "_Spread" , spread );
        shader.SetFloat( "_Most" , 1.3f );
        shader.SetInt( "_Many" , n );
        shader.SetVectorArray( "_Was" , was );
        shader.SetVectorArray( "_Now" , now );
        shader.SetVectorArray( "_Way" , way );
        shader.SetTexture( 0 , "_From" , lean[side] );
        shader.SetTexture( 0 , "_FromHigh" , high[side] );
        shader.SetTexture( 0 , "_To" , lean[other] );
        shader.SetTexture( 0 , "_ToHigh" , high[other] );
        shader.Dispatch( 0 , SIZE / 8 , SIZE / 8 , 1 );
        side = other;

        Shader.SetGlobalTexture( "_PlantPush" , lean[side] );
        Shader.SetGlobalTexture( "_PlantPushHigh" , high[side] );
        Shader.SetGlobalVector( "_PlantPushAt" , new Vector4( corner.x * TEXEL , corner.y * TEXEL , 1f / ACROSS , 1f ) );
    }

    // you , and every other wren that's here. In a test scene: what stands in for you
    bool Middle( out Vector3 you )
    {
        bool any = LivingBirds.BirdManager.You( out you );
        if ( God.instance != null && God.wren != null ) {
            foreach ( Wren w in God.wrens ) if ( w != null ) Push( w , w.transform.position , round , force );
        } else if ( any ) Push( this , you , round , force );
        return any;
    }

    static float Ground( Vector3 p )
    {
        foreach ( Terrain t in Terrain.activeTerrains ) {
            Vector3 l = p - t.transform.position , s = t.terrainData.size;
            if ( l.x >= 0f && l.z >= 0f && l.x <= s.x && l.z <= s.z ) return t.transform.position.y + t.SampleHeight( p );
        }
        return p.y - 2f;
    }

    void Make()
    {
        for ( int i = 0; i < 2; i++ ) {
            lean[i] = Texture( RenderTextureFormat.ARGBHalf , "Plants bending" );
            high[i] = Texture( RenderTextureFormat.RHalf , "Plants bending , height" );
        }
        fresh = true;
    }

    static RenderTexture Texture( RenderTextureFormat f , string name )
    {
        var t = new RenderTexture( SIZE , SIZE , 0 , f , RenderTextureReadWrite.Linear ) { enableRandomWrite = true , wrapMode = TextureWrapMode.Clamp , filterMode = FilterMode.Bilinear , name = name };
        t.Create();
        return t;
    }

    void Release()
    {
        if ( lean[0] == null ) return;
        Shader.SetGlobalVector( "_PlantPushAt" , Vector4.zero );
        for ( int i = 0; i < 2; i++ ) { lean[i].Release(); high[i].Release(); Destroy( lean[i] ); Destroy( high[i] ); lean[i] = high[i] = null; }
        before.Clear(); pushes.Clear();
    }

    private void OnDestroy() { Release(); if ( it == this ) it = null; }
}
}
