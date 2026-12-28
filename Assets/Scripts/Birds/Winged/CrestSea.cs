using UnityEngine;

namespace LivingBirds
{
// Gets the waves out of Crest for everything with wings , in two questions a frame.
//
// Crest works the sea out on the graphics card. Heights come back a few frames late , it has room for 4096 points
// a frame in all , and each separate asker costs it bookkeeping. So nobody asks for themselves: one map of points
// a long way round you , and a finer one close to you where a fish has to meet the water exactly. In between , the
// maps know how fast each point is rising and carry it on to now.
public class CrestSea
{
    public readonly SeaPatch wide = new SeaPatch( 40 , 3f );        // 1600 points , 120 units across
    public readonly SeaPatch fine = new SeaPatch( 26 , 1f );        //  676 points ,  26 units across
    public bool  real;                                              // false = a flat sea at the height you gave
    public float late;                                              // seconds old , for the curious

    // The one everybody reads. Whoever is first asks for that frame.
    //   CrestSea sea = CrestSea.Shared;  sea.AskOnce( you , flat , dt );  sea.Height( x , z )
    public static CrestSea Shared { get { return shared ?? ( shared = new CrestSea() ); } }
    static CrestSea shared;
    int asked = -1;

    [RuntimeInitializeOnLoadMethod( RuntimeInitializeLoadType.SubsystemRegistration )]
    static void Forget() { shared = null; }

    public void AskOnce( Vector3 at , float flat , float dt )
    {
        if ( asked == Time.frameCount ) return;
        asked = Time.frameCount;
        Ask( at , flat , dt );
    }

    // where the surface is: the fine map close to you , the wide one around it , flat beyond
    public float Height( float x , float z )
    {
        float h = wide.Height( x , z ) , k = fine.Cover( x , z );
        return k <= 0f ? h : h + ( fine.level + fine.Raw( x , z ) - h ) * k;
    }

    readonly Vector3[] askW , askF , velW , velF;
    readonly float[]   hiW  , hiF;
    const int ID_WIDE = 0x57494E47 , ID_FINE = 0x57494E48;

    public CrestSea()
    {
        askW = new Vector3[wide.n * wide.n]; velW = new Vector3[askW.Length]; hiW = new float[askW.Length];
        askF = new Vector3[fine.n * fine.n]; velF = new Vector3[askF.Length]; hiF = new float[askF.Length];
    }

    // at = where the map should be. A bit ahead of you if you're moving.
    public void Ask( Vector3 at , float flat , float dt )
    {
        Crest.OceanRenderer ocean = Crest.OceanRenderer.Instance;
        real = ocean != null;
        wide.level = fine.level = real ? ocean.SeaLevel : flat;
        wide.MoveTo( at.x , at.z );
        fine.MoveTo( at.x , at.z );
        // too high up to see a wave
        if ( !real || ocean.CollisionProvider == null || Mathf.Abs( at.y - ocean.SeaLevel ) > 160f ) {
            for ( int i = 0; i < wide.high.Length; i++ ) { wide.high[i] *= .9f; wide.rise[i] = 0f; }
            for ( int i = 0; i < fine.high.Length; i++ ) { fine.high[i] *= .9f; fine.rise[i] = 0f; }
            return;
        }
        // one answer comes back for each question still on its way , so counting those says how old the newest is
        Crest.QueryBase asked = ocean.CollisionProvider as Crest.QueryBase;
        late = Mathf.Min( .2f , ( ( asked != null ? asked.RequestCount : 2 ) + 1 ) * dt );
        One( ocean , ID_WIDE , wide , askW , hiW , velW );
        One( ocean , ID_FINE , fine , askF , hiF , velF );
        wide.late += ( late - wide.late ) * .1f;        // smoothed , or the whole sea would twitch with the frame rate
        fine.late  = wide.late;
    }

    static void One( Crest.OceanRenderer ocean , int id , SeaPatch p , Vector3[] ask , float[] hi , Vector3[] vel )
    {
        for ( int a = 0; a < ask.Length; a++ ) ask[a] = new Vector3( p.XOf( a ) , ocean.SeaLevel , p.ZOf( a ) );
        int said = ocean.CollisionProvider.Query( id , p.cell * 2f , ask , hi , null , vel );
        if ( !ocean.CollisionProvider.RetrieveSucceeded( said ) ) return;
        for ( int a = 0; a < hi.Length; a++ ) {
            p.high[a] = hi[a] - ocean.SeaLevel;
            // a point that has just jumped to the front of the map has a speed that means nothing
            float v = vel[a].y;
            p.rise[a] = v > -7f && v < 7f ? v : 0f;
        }
    }
}
}
