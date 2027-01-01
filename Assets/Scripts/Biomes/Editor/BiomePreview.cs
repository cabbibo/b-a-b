using System.Collections.Generic;
using CrystalBirds;
using LivingBirds;
using Plants;
using UnityEditor;
using UnityEngine;

namespace Biomes
{
// A piece of land with a biome on it , for the creator: the real plants from the same sums as on the island , its birds living there ,
// its crystals , and a golden stone for each thing to do. Drag turns it , the wheel comes closer.
public class BiomePreview
{
    public bool  old = true;        // something about it was changed
    public float across = 64f;
    public string Says { get; private set; } = "";

    // far under everything , so nothing that asks how close the wren is minds it
    static readonly Vector3 HERE = new Vector3( 0f , -5000f , 0f );
    const int MOST = 20000 , BATCH = 450;

    class Land : PlantGround
    {
        public Land( float across ) { size = new Vector3( across , 10f , across ); origin = HERE - new Vector3( across * .5f , 0f , across * .5f ); }
        static float Up( float x , float z ) => ( Mathf.PerlinNoise( x * .045f + 31.7f , z * .045f + 12.3f ) - .5f ) * 5f + ( Mathf.PerlinNoise( x * .15f + 3.1f , z * .15f + 7.7f ) - .5f ) * .8f;
        public override float   Height( float x , float z ) => HERE.y + Up( x , z );
        public override Vector3 Normal( float x , float z ) => new Vector3( Up( x - .5f , z ) - Up( x + .5f , z ) , 1f , Up( x , z - .5f ) - Up( x , z + .5f ) ).normalized;
    }

    class Many { public PlantSO of; public Matrix4x4[] at; }

    PreviewRenderUtility view;
    Material  earth , blit;
    Mesh      ground;
    Texture2D life;
    CrystalBirdDraw stones;
    MaterialPropertyBlock block;
    static readonly float[] ranks = new float[BATCH];        // all of them the last to go
    BiomeSO   of;
    int       version , changes;
    readonly List<Many>  plants = new List<Many>();
    readonly BiomeFlocks birds = new BiomeFlocks();
    double lived;
    readonly List<( Vector3 at , float size , float type , int seed )> gems = new List<( Vector3 , float , float , int )>();
    readonly List<( Vector3 at , float size )> todo = new List<( Vector3 , float )>();
    Vector2 turned = new Vector2( 35f , 24f );
    float   zoom = 1f;

    public void Clear()
    {
        view?.Cleanup(); view = null;
        stones?.Dispose(); stones = null;
        birds.Clear();
        Object.DestroyImmediate( earth ); Object.DestroyImmediate( blit ); Object.DestroyImmediate( ground ); Object.DestroyImmediate( life );
        old = true;
    }

    void Make( BiomeSO b )
    {
        of = b; version = b.version; changes = PlantSO.Changes; old = false;
        var land = new Land( across );
        plants.Clear(); gems.Clear(); todo.Clear();

        // full paint everywhere
        const int N = 4;
        var paint = new ushort[N * N * 4];
        for ( int i = 0; i < paint.Length; i++ ) paint[i] = (ushort)PlantMath.ONE;
        int tiles = Mathf.CeilToInt( across / PlantMath.TILE ) , all = 0 , cut = 0;
        // when it's too many to draw here , fewer of each , still spread over all of it
        float many = 0f; foreach ( BiomeSO.Grows g in b.plants ) if ( g.plant != null ) many += b.plantDensity * b.Part( g ) * g.plant.perHundred * across * across / 1e4f;
        float some = Mathf.Min( 1f , MOST / Mathf.Max( 1f , many ) );
        // who stands under whom , the same as on the island
        PlantRoom room = null;
        void Sow( int k , int x , int z , List<PlantOne> into ) { BiomeSO.Grows g = b.plants[k]; if ( x >= 0 && z >= 0 && x < tiles && z < tiles ) PlantMath.Grow( g.plant , b.plantDensity * b.Part( g ) , PlantMath.Name( g.plant.name ) , paint , N , 0 , land , HERE.y - 100f , x , z , some , into , 1f , g.How , room , k ); }
        room = new PlantRoom( b.plants.ConvertAll( g => g.plant != null && b.plantDensity * b.Part( g ) > 0f ? PlantRoom.Of( g.plant , g.size , g.How , g.growsUnder ? 0f : b.avoidLarger , g.TakesUpSpace ) : null ).ToArray() , land.origin , Sow );
        foreach ( BiomeSO.Grows g in b.plants ) {
            if ( g.plant == null || g.plant.mesh == null || g.plant.meshMaterial == null ) continue;
            float amount = Mathf.Max( 0f , b.plantDensity * b.Part( g ) );
            if ( amount <= 0f ) continue;
            var grown = new List<PlantOne>();
            for ( int z = 0; z < tiles; z++ ) for ( int x = 0; x < tiles; x++ ) Sow( b.plants.IndexOf( g ) , x , z , grown );
            int n = grown.Count;
            cut += Mathf.RoundToInt( n / some ) - n; all += n;
            for ( int from = 0; from < n; from += BATCH ) {
                var m = new Many { of = g.plant , at = new Matrix4x4[Mathf.Min( BATCH , n - from )] };
                for ( int i = 0; i < m.at.Length; i++ ) { PlantOne o = grown[from + i]; o.size *= g.size; m.at[i] = PlantMath.Place( o ) * Matrix4x4.Scale( Vector3.one * g.plant.meshScale ); }
                plants.Add( m );
            }
        }

        birds.Set( b , land.Height , HERE , across );
        uint luck = 17u;
        float want = b.crystals.Count == 0 ? 0f : b.crystalsPer * across * across / 1e4f;
        for ( int i = 0; i < Mathf.Min( 200 , want > 0f ? Mathf.Max( 1 , Mathf.RoundToInt( want ) ) : 0 ); i++ ) {
            Vector3 p = HERE + new Vector3( ( CrowdMath.Luck( luck++ ) - .5f ) * across * .94f , 0f , ( CrowdMath.Luck( luck++ ) - .5f ) * across * .94f );
            p.y = land.Height( p.x , p.z );
            float w = ( i + .5f ) / Mathf.Max( 1f , want ) , type = 0f , big = 1f;
            foreach ( BiomeSO.Gems g in b.crystals ) { type = g.type; big = g.size * PlantMath.Vary( g.sizeNoise , CrowdMath.Luck( luck ^ 0x5bd1e995u ) ); w -= b.Part( g ); if ( w <= 0f ) break; }
            gems.Add( ( p , Mathf.Lerp( b.crystalSize.x , b.crystalSize.y , CrowdMath.Luck( luck++ ) ) * big , type , i * 7 + 3 ) );
        }
        if ( b.activitiesPer > 0f ) for ( int i = 0; i < Mathf.Min( 5 , b.activities.Count ); i++ ) {
            float a = i * 2.4f + .6f; Vector3 p = HERE + new Vector3( Mathf.Cos( a ) , 0f , Mathf.Sin( a ) ) * across * ( .08f + .07f * i );
            p.y = land.Height( p.x , p.z ) + 5f;
            todo.Add( ( p , b.activities[i].size * PlantMath.Vary( b.activities[i].sizeNoise , CrowdMath.Luck( luck++ ) ) ) );
        }

        Earth( land , b.Colors );
        Says = all.ToString( "N0" ) + " plants" + ( cut > 0 ? " ( and " + cut.ToString( "N0" ) + " more that aren't drawn here )" : "" ) + ( birds.Drawn > 0 ? " , " + birds.Drawn + " birds" + ( birds.Left >= 1f ? " ( and " + birds.Left.ToString( "N0" ) + " more )" : "" ) : "" ) + ( todo.Count > 0 ? " , gold = something to do" : "" );
    }

    void Earth( Land land , BiomeSO.Scheme c )
    {
        const int N = 48;
        var at = new Vector3[( N + 1 ) * ( N + 1 )]; var color = new Color[at.Length]; var tris = new int[N * N * 6];
        Color soil = new Color( .42f , .37f , .27f ); Vector3 sun = new Vector3( .45f , .8f , .4f ).normalized;
        for ( int z = 0 , i = 0 , t = 0; z <= N; z++ ) for ( int x = 0; x <= N; x++ , i++ ) {
            Vector3 p = land.origin + new Vector3( x / (float)N * across , 0f , z / (float)N * across );
            p.y = land.Height( p.x , p.z );
            at[i] = p;
            Vector3 up = land.Normal( p.x , p.z );
            Color face = Color.Lerp( c.steep , c.ground , Mathf.SmoothStep( 0f , 1f , ( up.y - .55f ) / .3f ) );
            color[i] = Color.Lerp( soil , Color.Lerp( c.shade , face , .4f + .6f * Vector3.Dot( up , sun ) ) , c.howMuch ); color[i].a = 1f;
            if ( x == N || z == N ) continue;
            tris[t++] = i; tris[t++] = i + N + 1; tris[t++] = i + 1; tris[t++] = i + 1; tris[t++] = i + N + 1; tris[t++] = i + N + 2;
        }
        if ( ground == null ) ground = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        ground.Clear();
        ground.vertices = at; ground.colors = color; ground.triangles = tris;
        ground.RecalculateNormals(); ground.RecalculateBounds();
    }

    static readonly int Life = Shader.PropertyToID( "_BiomeLife" ) , LifeAt = Shader.PropertyToID( "_BiomeLifeAt" );

    public void Draw( Rect r , BiomeSO b , bool before )
    {
        Event e = Event.current;
        if ( r.Contains( e.mousePosition ) ) {
            if ( e.type == EventType.MouseDrag )   { turned += new Vector2( e.delta.x , e.delta.y ) * .5f; turned.y = Mathf.Clamp( turned.y , 4f , 88f ); e.Use(); }
            if ( e.type == EventType.ScrollWheel ) { zoom = Mathf.Clamp( zoom * Mathf.Exp( e.delta.y * .05f ) , .12f , 2f ); e.Use(); }
        }
        if ( e.type != EventType.Repaint || r.width < 16f || r.height < 16f ) return;
        if ( old || of != b || version != b.version || changes != PlantSO.Changes ) Make( b );

        if ( view == null ) {
            view = new PreviewRenderUtility();
            view.camera.fieldOfView   = 38f;
            view.camera.nearClipPlane = .2f;
            view.camera.farClipPlane  = 900f;
            view.camera.clearFlags    = CameraClearFlags.SolidColor;
            view.lights[0].intensity  = 1.2f;
            view.lights[0].transform.rotation = Quaternion.Euler( 48f , 30f , 0f );
            view.lights[1].intensity  = .4f;
            view.ambientColor         = new Color( .5f , .54f , .6f );
        }
        if ( earth == null ) { earth = new Material( Shader.Find( "Hidden/Internal-Colored" ) ) { hideFlags = HideFlags.HideAndDontSave }; earth.SetInt( "_ZWrite" , 1 ); earth.SetInt( "_Cull" , 0 ); }
        if ( blit == null && Shader.Find( "Hidden/BiomePreview" ) is Shader s ) blit = new Material( s ) { hideFlags = HideFlags.HideAndDontSave };
        stones ??= new CrystalBirdDraw();
        block  ??= new MaterialPropertyBlock();

        float how = before ? b.howMuch : 0f , bare = b.before == BeforeLook.Bare ? how : 0f , frozen = b.before == BeforeLook.Frozen ? how : 0f , grey = b.before == BeforeLook.Grey ? how : bare * .5f;
        // the island's picture of what's alive isn't about this piece of land: one of our own for as long as this takes
        Texture was = Shader.GetGlobalTexture( Life ); Vector4 wasAt = Shader.GetGlobalVector( LifeAt );
        if ( life == null ) life = new Texture2D( 1 , 1 , TextureFormat.RGBA32 , false , true ) { hideFlags = HideFlags.HideAndDontSave };
        life.SetPixel( 0 , 0 , new Color( 0f , frozen , bare , 0f ) ); life.Apply();
        Shader.SetGlobalTexture( Life , life );
        Shader.SetGlobalVector( LifeAt , new Vector4( -1e5f , -1e5f , 1e-6f , 1e-6f ) );

        view.BeginPreview( r , GUIStyle.none );
        Camera c = view.camera;
        c.backgroundColor = new Color( .62f , .76f , .88f );
        Quaternion q = Quaternion.Euler( turned.y , turned.x , 0f );
        c.transform.rotation = q;
        c.transform.position = HERE + Vector3.up * 2.5f - q * Vector3.forward * across * 1.35f * zoom;
        try {
            Graphics.DrawMesh( ground , Matrix4x4.identity , earth , 1 , c , 0 );
            foreach ( Many m in plants ) {
                block.Clear();
                block.SetFloatArray( "_FieldRank" , ranks );
                block.SetVector( "_FieldGrow" , new Vector4( 1e6f , 0f , 1f , 2f ) );
                block.SetVector( "_FieldSwitch" , new Vector4( 1e7f , 6f , .25f , 1e8f ) );
                block.SetVector( "_FieldEye" , c.transform.position );
                Graphics.DrawMeshInstanced( m.of.mesh , 0 , m.of.meshMaterial , m.at , m.at.Length , block , UnityEngine.Rendering.ShadowCastingMode.Off , false , 1 , c );
            }
            float now = (float)( EditorApplication.timeSinceStartup % 10000.0 );
            if ( stones.Ready() ) {
                stones.Begin();
                if ( !before || !b.birdsWait ) {
                    if ( frozen <= 0f ) birds.Live( EditorApplication.timeSinceStartup - lived );
                    birds.Draw( stones );
                }
                lived = EditorApplication.timeSinceStartup;
                if ( bare < .95f ) foreach ( var g in gems ) PaintedBiomes.Group( stones , g.at , g.size * ( 1f - bare ) , g.type , g.seed , true );
                foreach ( var ( p , big ) in todo ) stones.Stone( true , p + Vector3.up * ( Mathf.Sin( now * 1.4f + p.x ) * .3f - 1.5f ) , Vector3.up , now * .8f , new Vector3( 1.6f , 1.6f , 3f ) * big , Cutting.Diamond , CrystalBirds.CrystalShape.Gemstone , 0 , new Color( 1f , .82f , .3f ) , new Color( .5f , .3f , .05f ) );
                stones.Draw( 1 , c );
            }
            c.Render();
        } finally {
            Shader.SetGlobalTexture( Life , was != null ? was : Texture2D.blackTexture );
            Shader.SetGlobalVector( LifeAt , wasAt );
        }
        Texture t = view.EndPreview();
        if ( blit != null && grey + frozen > 0f ) {
            // into a picture of its own first: straight into the window the colors would come out too dark
            RenderTexture to = RenderTexture.GetTemporary( t.width , t.height , 0 , RenderTextureFormat.Default , RenderTextureReadWrite.Default ) , on = RenderTexture.active;
            blit.SetFloat( "_Grey" , grey ); blit.SetFloat( "_Frozen" , frozen );
            bool srgb = GL.sRGBWrite;
            GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Graphics.Blit( t , to , blit );
            GL.sRGBWrite = srgb;
            RenderTexture.active = on;
            GUI.DrawTexture( r , to , ScaleMode.StretchToFill , false );
            RenderTexture.ReleaseTemporary( to );
        }
        else GUI.DrawTexture( r , t , ScaleMode.StretchToFill , false );
    }
}
}
