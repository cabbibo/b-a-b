using UnityEngine;

namespace LivingBirds
{
// One bird on its own for the bird manager's window , also when you're not playing. It beats its wings with the same code
// and the same shader as in the game , but isn't in the scene.
public class BirdSpecimen
{
    public readonly BirdSpeciesSO species;
    public readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

    BirdShape shape;
    Material  paint;
    BirdBody  body;
    int       version = -1;

    public bool Works  => shape != null && shape.levels != null && paint != null && body != null;
    public int  Levels => shape != null && shape.levels != null ? shape.levels.Length : 0;
    public Mesh Level( int i ) => shape.levels[i];
    public Material Paint => paint;

    public BirdSpecimen( BirdSpeciesSO s )
    {
        species = s;
        if ( s == null || s.material == null ) return;
        shape = BirdShape.Load( s );
        if ( shape == null || shape.levels == null ) return;
        foreach ( Mesh m in shape.levels ) if ( m != null ) m.hideFlags = HideFlags.HideAndDontSave;
        paint = new Material( s.material ) { hideFlags = HideFlags.HideAndDontSave };
        var go = new GameObject( "Bird specimen" ) { hideFlags = HideFlags.HideAndDontSave };
        go.SetActive( false );                          // so it never joins the birds in the scene
        body = go.AddComponent<BirdBody>();
        body.species = s;
    }

    public void Step( float dt , BirdMotion motion )
    {
        if ( !Works ) return;
        if ( version != species.version ) { version = species.version; species.Apply( paint ); }
        body.scale = 1f / Mathf.Max( .01f , species.wingspan );         // one unit from wing tip to wing tip
        body.SetPose( new BirdBodyPose { position = Vector3.zero , facing = Vector3.forward , effort = .5f , motion = motion } );
        body.Step( Mathf.Clamp( dt , .001f , .05f ) );
        body.Follow( Mathf.Clamp( dt , .001f , .05f ) , false );
        block.Clear();
        block.SetVector( "_BirdBeat"  , body.beat );
        block.SetVector( "_BirdBody"  , body.body );
        block.SetVector( "_BirdStand" , body.stand );
        block.SetVector( "_BirdMore"  , body.more );
        block.SetVector( "_BirdLand"  , body.land );
        block.SetVector( "_BirdStep"  , body.step );
        block.SetVector( "_BirdOdd"   , body.odd );
        block.SetVector( "_BirdFeet"  , body.feet );
        if ( !body.Follows ) return;
        block.SetVector( "_BirdLag"    , body.lag );
        block.SetVector( "_BirdTrailA" , body.trailA );
        block.SetVector( "_BirdTrailB" , body.trailB );
        block.SetVector( "_BirdTrailC" , body.trailC );
    }

    // one unit from wing tip to wing tip , with its middle here
    public Matrix4x4 At( Vector3 p ) => Matrix4x4.Translate( p - ( body.Pose.motion == BirdMotion.Perched ? body.DrawnPosition : Vector3.zero ) ) * body.matrix;

    public void Destroy()
    {
        if ( shape != null && shape.levels != null ) foreach ( Mesh m in shape.levels ) if ( m != null ) Object.DestroyImmediate( m );
        if ( paint != null ) Object.DestroyImmediate( paint );
        if ( body != null )  Object.DestroyImmediate( body.gameObject );
        shape = null; paint = null; body = null;
    }
}
}
