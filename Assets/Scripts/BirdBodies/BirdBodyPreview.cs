using UnityEngine;

// Drop this on an empty object and press Play to see species side by side: flapping , gliding , hovering ,
// coming in to land and standing , with no brain needed. Change a preset while it runs and watch it.
// Leave the list empty to get every species in Resources/DesignConfigs/BirdBodies.
public class BirdBodyPreview : MonoBehaviour
{
    public BirdSpeciesSO[] species;
    [Tooltip( "Draws them all the same width, so a hummingbird can be seen beside a condor." )]
    public bool  sameSize = true;
    public float width   = 2;
    public float spacing = 2.6f;
    [Tooltip( "Rows: flap , glide , hover , then landing and standing in turn." )]
    public bool  everyPose = true;
    [Range( 0 , 1 )] public float effort = .5f;
    [Range( -60 , 60 )] public float bank = 0;

    private BirdBody[,] _birds;
    private static readonly BirdMotion[] _rows = { BirdMotion.Flapping , BirdMotion.Gliding , BirdMotion.Hovering , BirdMotion.Perched };

    private void Start()
    {
        if ( species == null || species.Length == 0 ) species = Resources.LoadAll<BirdSpeciesSO>( "DesignConfigs/BirdBodies" );
        int rows = everyPose ? _rows.Length : 1;
        _birds = new BirdBody[species.Length , rows];
        for ( int i = 0; i < species.Length; i++ )
            for ( int r = 0; r < rows; r++ ) {
                var go = new GameObject( species[i].name + " " + _rows[r] );
                go.transform.SetParent( transform , false );
                _birds[i , r] = go.AddComponent<BirdBody>();
                _birds[i , r].species = species[i];
            }
    }

    private void Update()
    {
        if ( _birds == null ) return;
        for ( int i = 0; i < _birds.GetLength( 0 ); i++ )
            for ( int r = 0; r < _birds.GetLength( 1 ); r++ ) {
                BirdBody b = _birds[i , r];
                b.scale = sameSize ? width / Mathf.Max( .01f , species[i].wingspan ) : 1;
                BirdMotion m = _rows[r];
                Vector3 at = new Vector3( ( i - ( species.Length - 1 ) * .5f ) * spacing , -r * spacing * .7f , 0 );
                if ( m == BirdMotion.Perched ) {
                    // fly off , flare back in , stand
                    float t = Mathf.Repeat( Time.time * .125f + i * .13f , 1 );
                    if      ( t < .12f ) m = BirdMotion.Flapping;
                    else if ( t < .26f ) m = BirdMotion.Landing;
                    float up = species[i].StandHeight * b.scale;
                    if ( m != BirdMotion.Perched ) at.y += up + Mathf.Sin( Mathf.Clamp01( t / .26f ) * Mathf.PI ) * width * .35f;
                }
                b.SetPose( new BirdBodyPose {
                    position = transform.TransformPoint( at ) ,
                    velocity = Vector3.zero ,
                    facing   = transform.forward ,
                    effort   = m == BirdMotion.Landing ? .8f : effort ,
                    motion   = m ,
                    bank     = bank ,
                } );
            }
    }
}
