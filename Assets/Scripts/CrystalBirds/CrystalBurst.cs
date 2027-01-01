using System.Collections.Generic;
using UnityEngine;
using WrenUtils;
using static CrystalBirds.CM;

namespace CrystalBirds
{
// You hit a bird and it comes apart into the very crystals it was made of. They fly on the way you were going , open out ,
// and are pulled into the crystal in the middle of the wren. Only when one gets there does it count , and come out again behind you ,
// in its own color and its own cut ( ShardTrail ).
//
// Of( ... ): a crystal bird as it is this moment. Like( ... ): the older birds , which come apart into the crystals of the crystal bird that is most like them.
// Plain( ... ): anything else , in one color.
public class CrystalBurst : MonoBehaviour
{
    const float OPEN = .42f , PULL = 1.5f;          // seconds they fly by themselves , more or less , and the longest the way in may take

    class One
    {
        public CrystalBirdDraw.Loose l; public Matrix4x4 shape;     // shape: how it is turned and how big , round its own middle
        public Vector3 p , v , axis; public Quaternion q = Quaternion.identity; public float spin , wait , t , type; public int gives; public bool pulled;      // pulled: p and v are from the wren's middle then
    }
    readonly List<One> all = new List<One>(); readonly List<ShardLook> came = new List<ShardLook>();
    CrystalBirdDraw draw; Vector3 coreWas; bool hadCore;

    static CrystalBurst it;
    public static Transform standIn;                // you , when there is no wren
    static CrystalBurst It { get {
        if ( it == null ) { var go = new GameObject( "Crystals on their way to you" ); DontDestroyOnLoad( go ); it = go.AddComponent<CrystalBurst>(); }
        return it;
    } }

    // ── What comes apart ────────────────────────────────────────────────────────────────────────
    static CrystalBirdDraw taker; static readonly List<CrystalBirdDraw.Loose> pieces = new List<CrystalBirdDraw.Loose>();

    // at , size , back , shown: the same as it is drawn with. hit: how you go. crystals: what all of it is worth
    public static void Of( CrystalBird b , Vector3 at , float size , double back , float shown , Vector3 hit , int crystals , float type )
    {
        if ( !Application.isPlaying ) return;
        pieces.Clear(); if ( taker == null ) taker = new CrystalBirdDraw(); taker.into = pieces; taker.Bird( b , at , size , back , shown , true ); taker.into = null;
        It.Open( hit , crystals , type );
    }
    // span: how wide it is , in meters
    public static void Of( CrystalBirdSO q , Vector3 pos , Vector3 fwd , float span , Vector3 hit , int crystals , float type )
    {
        if ( !Application.isPlaying ) return; if ( q == null ) { Plain( pos , span , Typed( type ) , hit , crystals , type ); return; }
        float size = span / (float)( 2 * Max( .4 , q.halfWide ) ); if ( fwd.sqrMagnitude < 1e-6f ) fwd = Vector3.forward;
        CrystalBird b = CrystalBird.Lent( q , new CrystalFlock( 1 ) , 1 + Random.Range( 0 , 9999 ) ); V3 z = Nrm( new V3( fwd ) ) , y = Square( V3.up , z );
        var a = new CrystalBird.Pose { turned = new M3( Cross( y , z ) , y , z ) , at = new V3( 0 , 1000 , 0 ) , beat = .6 };
        for ( int i = 0; i < 30; i++ ) { a.phase = i * .04; b.Follows( a ); }
        b.floor = b.floorWas = pos.y - b.p.y * size;
        Of( b , pos - new Vector3( (float)( b.p.x * size ) , 0f , (float)( b.p.z * size ) ) , size , 0 , 4f , hit , crystals , type );
    }
    public static void Like( LivingBirds.LivingBirdSO old , Vector3 pos , Vector3 fwd , float span , Vector3 hit , int crystals , float type ) { Of( CrystalBirdsInstead.For( old ) , pos , fwd , span , hit , crystals , type ); }
    public static void Plain( Vector3 pos , float wide , Color c , Vector3 hit , int crystals , float type , int many = 22 )
    {
        if ( !Application.isPlaying ) return; pieces.Clear();
        for ( int i = 0; i < many; i++ ) {
            float l = wide * Random.Range( .12f , .3f ); Matrix4x4 m = Matrix4x4.TRS( pos + Random.insideUnitSphere * wide * .4f , Random.rotationUniform , new Vector3( l * .42f , l * .24f , l ) ); Color k = Color.Lerp( c , i % 3 == 0 ? Color.white : i % 3 == 1 ? Color.black : c , .16f );
            pieces.Add( new CrystalBirdDraw.Loose { at = m , mesh = 1 + ( i % 2 == 0 ? (int)Cutting.Diamond : (int)Cutting.Kite ) , paint = new Vector4( k.r , k.g , k.b , 0f ) , line = new Vector4( .2f , .1f , .3f , 0f ) } );
        }
        It.Open( hit , crystals , type );
    }
    // the colors the trail always had for each type
    public static Color Typed( float type ) { return type > 6.5f ? Color.white : Color.HSVToRGB( Mathf.Repeat( type / 7f , 1f ) , .75f , 1f ); }

    void Open( Vector3 hit , int crystals , float type )
    {
        int n = pieces.Count; if ( n == 0 ) return;
        Vector3 mid = Vector3.zero; foreach ( CrystalBirdDraw.Loose l in pieces ) mid += Middle( l ); mid /= n;
        float fast = Mathf.Min( hit.magnitude , 60f ); hit = Vector3.ClampMagnitude( hit , 60f );
        for ( int i = 0; i < n; i++ ) {
            CrystalBirdDraw.Loose l = pieces[i]; Vector3 p = Middle( l ) , off = p - mid , away = ( off.sqrMagnitude > 1e-6f ? off.normalized : Vector3.up ) + Random.insideUnitSphere * .6f;
            Matrix4x4 m = l.at; Vector3 half = (Vector3)m.GetColumn( 2 ) * .5f; m.SetColumn( 3 , new Vector4( -half.x , -half.y , -half.z , 1f ) );
            all.Add( new One { l = l , shape = m , p = p , v = hit * Random.Range( .85f , 1.2f ) + away * ( Random.Range( 1.5f , 4.5f ) + fast * .14f ) , axis = Random.onUnitSphere , spin = Random.Range( 200f , 900f ) ,
                wait = OPEN * Random.Range( .7f , 1.5f ) , type = type , gives = (int)( (long)( i + 1 ) * crystals / n - (long)i * crystals / n ) } );
        }
    }
    static Vector3 Middle( CrystalBirdDraw.Loose l ) { return (Vector3)l.at.GetColumn( 3 ) + (Vector3)l.at.GetColumn( 2 ) * .5f; }

    // ── On their way ────────────────────────────────────────────────────────────────────────────
    static bool Core( out Vector3 at )
    {
        at = Vector3.zero;
        if ( God.instance != null && God.wren != null ) { Transform t = God.wren.bird != null && God.wren.bird.shoulder != null ? God.wren.bird.shoulder : God.wren.transform; at = t.position; return true; }
        if ( standIn != null ) { at = standIn.position + standIn.forward * .8f - standIn.up * .45f; return true; }
        return false;
    }

    void OnEnable()  { if ( draw == null ) draw = new CrystalBirdDraw(); }
    void OnDisable() { Pay(); if ( draw != null ) draw.Dispose(); draw = null; }
    // nobody loses what they caught because the scene went away
    void Pay() { if ( God.instance != null && God.wren != null ) foreach ( One o in all ) if ( o.gives > 0 ) God.wren.shards.CollectShards( o.gives , o.type ); all.Clear(); }

    void LateUpdate()
    {
        if ( all.Count == 0 ) { hadCore = false; return; }
        float dt = Mathf.Min( Time.deltaTime , .05f ); Vector3 core; bool here = Core( out core );
        Vector3 coreV = here && hadCore && Time.deltaTime > 0f ? Vector3.ClampMagnitude( ( core - coreWas ) / Time.deltaTime , 120f ) : Vector3.zero; coreWas = core; hadCore = here;
        came.Clear(); float type = 0f;
        for ( int i = all.Count - 1; i >= 0; i-- ) {
            One o = all[i]; o.t += dt; o.q = Quaternion.AngleAxis( o.spin * dt , o.axis ) * o.q;
            if ( !o.pulled ) {
                o.v *= Mathf.Exp( -.8f * dt ); o.v.y -= 3f * dt; o.p += o.v * dt;
                if ( here && o.t > o.wait ) { o.pulled = true; o.t = 0f; o.p -= core; o.v -= coreV; }
                else if ( o.t > 4f ) { Drop( i ); continue; }
            }
            else {
                // slowly at first , then all at once , round and in
                if ( !here ) { Drop( i ); continue; }
                o.v *= Mathf.Exp( -4f * dt ); o.p += o.v * dt; o.p *= Mathf.Exp( -dt * ( .6f + 34f * o.t * o.t ) );
                o.p = Quaternion.AngleAxis( 260f * dt * Mathf.Clamp01( o.t * 2f ) , coreV.sqrMagnitude > 1f ? coreV.normalized : Vector3.up ) * o.p;
                if ( o.p.sqrMagnitude < .04f || o.t > PULL ) {
                    if ( came.Count > 0 && o.type != type ) { Give( type , core ); }
                    type = o.type; for ( int k = 0; k < o.gives; k++ ) came.Add( new ShardLook( o.l ) );
                    Drop( i );
                }
            }
        }
        if ( came.Count > 0 ) Give( type , core );
        if ( draw == null || !draw.Ready() ) return;
        draw.Begin();
        foreach ( One o in all ) {
            float k = o.pulled ? Mathf.Clamp( o.p.magnitude / 2f , .16f , 1f ) : 1f; Matrix4x4 m = Matrix4x4.TRS( o.pulled ? core + o.p : o.p , o.q , new Vector3( k , k , k ) ) * o.shape;
            draw.Put( ref o.l , m );
        }
        draw.Draw( gameObject.layer );
    }
    void Drop( int i ) { all[i] = all[all.Count - 1]; all.RemoveAt( all.Count - 1 ); }
    void Give( float type , Vector3 at ) { if ( God.instance != null && God.wren != null ) God.wren.shards.CollectShards( came , type , at ); came.Clear(); }
}

// What one crystal in the trail looks like: which cut , its color , its lines , how long and how wide it is
public struct ShardLook
{
    public Vector4 shape , paint , line , size;      // size: how long , how wide and how thick for that , which cut and 1 more. 0: nobody has said , then it goes by its type
    public ShardLook( CrystalBirdDraw.Loose l )
    {
        shape = l.shape; paint = l.paint; line = l.line; float x = l.at.GetColumn( 0 ).magnitude , y = l.at.GetColumn( 1 ).magnitude , z = Mathf.Max( 1e-4f , l.at.GetColumn( 2 ).magnitude );
        size = new Vector4( z , x / z , y / z , CrystalBirdDraw.Plainly( l.mesh ) + 1 );
    }
}
}
