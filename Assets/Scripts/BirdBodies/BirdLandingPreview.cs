using UnityEngine;

// Put this on an empty object where a perch would be and press Play: one bird flies in, lands on it, sits a
// while, leaves and comes back from somewhere else. For judging and tuning BirdSpeciesSO.landing.
// Slow Time.timeScale down to look closer.
public class BirdLandingPreview : MonoBehaviour
{
    public BirdSpeciesSO species;
    [Tooltip( "How far out it starts , in world units." )]              public Vector2 distance = new Vector2( 5 , 10 );
    [Tooltip( "How far above the perch it starts , least and most." )]  public Vector2 height   = new Vector2( -1 , 3 );
    [Tooltip( "How far round it may come from , either side of this object's back." )] [Range( 0 , 180 )] public float around = 40;
    public float sitSeconds = 3;
    [Tooltip( "This is open ground , not a branch: herons , geese and condors step or hop to a stop." )] public bool ground = false;
    [Tooltip( "Lets the perch dip under the bird." )]                   public float give = .04f;

    private readonly BirdLanding _landing = new BirdLanding();
    private BirdBody _body;
    private float _sat , _dip , _dipVel;

    private void Start()
    {
        if ( species == null ) species = Resources.Load<BirdSpeciesSO>( "DesignConfigs/BirdBodies/BarnOwl/BarnOwl" );
        _body = new GameObject( "Landing bird" ).AddComponent<BirdBody>();
        _body.species = species;
        ComeIn();
    }

    private void ComeIn()
    {
        Vector3 out_ = Quaternion.AngleAxis( Random.Range( -around , around ) , Vector3.up ) * -transform.forward;
        Vector3 from = transform.position + out_ * Random.Range( distance.x , distance.y ) + Vector3.up * Random.Range( height.x , height.y );
        _landing.Begin( species , from , -out_ * species.cruiseSpeed , transform.position , _body.scale , ground );
        _sat = 0;
    }

    private void Update()
    {
        float dt = Mathf.Min( Time.deltaTime , .05f );
        if ( dt <= 0 ) return;
        for ( int i = 0; i < 4; i++ ) {
            _dipVel += ( -95 * ( _dip + give * _body.PerchLoad ) - 3.4f * _dipVel ) * dt * .25f;
            _dip    += _dipVel * dt * .25f;
        }
        if ( _landing.Touched && ( _sat += dt ) > sitSeconds ) ComeIn();
        _body.SetPose( _landing.Step( dt , transform.position + Vector3.up * ( ground ? 0 : _dip ) ) );
    }

    private void OnDrawGizmos() { Gizmos.DrawWireSphere( transform.position , .03f ); }
}
