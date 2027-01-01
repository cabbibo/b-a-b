using UnityEngine;
using WrenUtils;

namespace CrystalBirds
{
// A small loose flock for the targeting tutorial. Until you've targeted one they stay in the middle of your view , wherever you turn , in a ring
// with nobody in the middle: so you do have to aim.
// Once you have , they just fly on , so you can catch up with them and go past. Made by the tutorial ( AbilityTutorial.Targeting ) , nobody has to place it.
public class PracticeBirds : CrystalSky
{
    public CrystalBirdSO kind;
    public int   howMany = 6;
    [Tooltip( "How wide one is , in meters." )] public float wingspan = 3.2f;
    [Tooltip( "How far in front of you they stay." )] public float ahead = 48f;
    [Range( .1f , .4f )] [Tooltip( "How big the ring of them is on your screen , in screen heights. Smaller than the targeting circle , or some are out of it." )] public float ring = .2f;
    [Tooltip( "How fast they fly when they aren't keeping up with you." )] public float speed = 11f;
    [Tooltip( "The middle of them is never lower over the ground than this." )] public float clear = 8f;
    public float beats = 2.2f;

    [System.NonSerialized] public bool fliesAhead = true;

    Vector3 middle , go , view = Vector3.forward , way = Vector3.forward; bool begun , leaving; float here , wide = 12f;

    public static PracticeBirds Bring( Transform under , CrystalBirdSO kind , int howMany )
    {
        if ( kind == null ) kind = Resources.Load<CrystalBirdSO>( "DesignConfigs/GemBirds/Low over the water" );
        if ( kind == null ) { Debug.LogWarning( "[Practice birds] no crystal bird to use. Choose one on the tutorial ( Practice Kind )." ); return null; }
        var o = new GameObject( "Practice birds" ); o.SetActive( false ); o.transform.SetParent( under , false ); o.transform.position = God.wren.transform.position;
        PracticeBirds me = o.AddComponent<PracticeBirds>(); me.kind = kind; me.howMany = howMany; me.backAfter = 6f; o.SetActive( true ); return me;
    }

    // up and away , and gone
    public void Leave() { leaving = true; fliesAhead = false; }

    protected override Vector3 Middle { get { return begun ? middle : transform.position; } }

    protected override void Make()
    {
        float size = wingspan / Mathf.Max( .1f , (float)kind.halfWide * 2f );
        for ( int i = 0; i < howMany; i++ ) Add( kind , size ).there = 0f;
    }

    protected override void Fly( float dt )
    {
        Vector3 you , yours; if ( !You( out you , out yours ) ) return;

        // down the middle of the view , but never steeply up or down
        Camera cam = God.camera != null ? God.camera : Camera.main; Vector3 eye = cam != null ? cam.transform.position : you , looks = cam != null ? cam.transform.forward : God.wren.transform.forward;
        looks.y = Mathf.Clamp( looks.y , -.35f , .35f ); if ( looks.sqrMagnitude > .2f ) view = looks.normalized;
        Vector3 goal = eye + view * ahead;
        if ( cam != null ) wide = Mathf.Lerp( wide , ahead * 2f * Mathf.Tan( cam.fieldOfView * .5f * Mathf.Deg2Rad ) * ring , begun ? 1f - Mathf.Exp( -2f * dt ) : 1f );

        if ( !begun ) { begun = true; middle = goal; go = yours; }

        Vector3 want;
        if ( fliesAhead ) {
            want = yours + Vector3.ClampMagnitude( ( goal - middle ) * 3f , 45f );
            Vector3 flat = new Vector3( view.x , 0f , view.z ); if ( flat.sqrMagnitude > .01f ) way = flat.normalized;
        }
        else {
            way = Quaternion.AngleAxis( 9f * dt , Vector3.up ) * way;
            want = way * speed + ( leaving ? Vector3.up * 9f : Vector3.zero );
        }
        go = Vector3.Lerp( go , want , 1f - Mathf.Exp( -( fliesAhead ? 6f : 1.1f ) * dt ) );
        middle += go * dt;

        float low = Ground( middle.x , middle.z ) + clear;
        if ( middle.y < low ) middle.y = Mathf.Lerp( middle.y , low , 1f - Mathf.Exp( -3f * dt ) );

        here = Mathf.MoveTowards( here , leaving ? 0f : 1f , dt / ( leaving ? 3f : 1.2f ) );
        if ( leaving && here <= 0f ) { if ( gameObject.activeSelf ) Destroy( gameObject ); return; }

        Vector3 right = Vector3.Cross( Vector3.up , way ); float t = (float)clock;
        for ( int i = 0; i < all.Count; i++ ) {
            One o = all[i];
            // round the ring , drifting , some a little further out
            float a = i * 6.2832f / all.Count + .3f * Mathf.Sin( t * .4f + o.luck * 9f ) + t * .12f , r = wide * ( .88f + .32f * o.luck );
            Vector3 p = middle + right * ( Mathf.Cos( a ) * r ) + Vector3.up * ( Mathf.Sin( a ) * r + .8f * Mathf.Sin( t * 1.1f + o.luck * 9f ) ) + way * ( 5f * Mathf.Sin( t * .37f + o.luck * 20f ) );

            p.y = Mathf.Max( p.y , Ground( p.x , p.z ) + 2.5f );

            bool first = o.there <= 0f; Vector3 moves = first ? go : ( p - o.pos ) / dt;
            o.there = here; o.pos = p; o.vel = moves;

            Vector3 was = o.fwd;
            if ( moves.magnitude > 2f ) o.fwd = first ? moves.normalized : Vector3.Slerp( o.fwd , moves.normalized , 1f - Mathf.Exp( -5f * dt ) );
            float turn = first ? 0f : Vector3.SignedAngle( was , o.fwd , Vector3.up ) / dt;
            o.up = Vector3.Slerp( o.up , Quaternion.AngleAxis( -Mathf.Clamp( turn * .8f , -40f , 40f ) , o.fwd ) * Vector3.up , first ? 1f : 1f - Mathf.Exp( -4f * dt ) );
            if ( first ) Jump( o );

            o.phase = t * beats + o.luck; o.beat = Mathf.Lerp( .9f , .35f , Mathf.Clamp01( Mathf.Sin( t * .5f + o.luck * 12f ) * 2f - .6f ) );
        }
    }
}
}
