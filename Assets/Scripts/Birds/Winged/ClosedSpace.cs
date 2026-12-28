using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// A box round a place with walls: a cave , a hall full of columns , a canyon. When the scene starts it feels out
// every collider and terrain in the box , once , and from then on anything that flies in it knows how much room
// it has , without a single raycast.
//
// Not only for bats. Any bird can ask:  AirSpace air = ClosedSpace.At( pos );  then air.Room , air.Away and air.Clear.
//
// Menu: Bird Island > Birds > Winged > Closed space ( cave or hall )
public class ClosedSpace : MonoBehaviour
{
    [Tooltip( "How big the box is. Make it a bit bigger than the place , so they can find the way in and out." )]
    public Vector3 size = new Vector3( 60f , 30f , 60f );
    [Tooltip( "How finely it feels things out. A column should be at least two of these thick." )]
    [Range( .4f , 4f )] public float cell = 1f;
    [Tooltip( "What counts as solid." )]
    public LayerMask solid = ~0;
    [Tooltip( "Leave these out: doors that open , things that move." )]
    public List<Collider> ignore = new List<Collider>();

    public static readonly List<ClosedSpace> all = new List<ClosedSpace>();
    public AirSpace Air { get; private set; }

    static readonly Collider[] touched = new Collider[32];

    public static AirSpace At( Vector3 p )
    {
        foreach ( ClosedSpace c in all ) if ( c.Air != null && c.Air.Holds( p ) ) return c.Air;
        return null;
    }

    private void OnEnable()  { all.Add( this ); }
    private void OnDisable() { all.Remove( this ); }

    // Can be called again if the walls change.
    public AirSpace Feel()
    {
        Vector3  min = transform.position - size * .5f;
        AirSpace a   = new AirSpace( min , size , Mathf.Max( .25f , cell ) );
        float[]  hit = new float[a.nx * a.ny * a.nz];
        const int B  = 6;       // look at big boxes first , and only into the ones that hold something
        for ( int k = 0; k < a.nz; k += B ) for ( int j = 0; j < a.ny; j += B ) for ( int i = 0; i < a.nx; i += B ) {
            int k1 = Mathf.Min( k + B , a.nz ) , j1 = Mathf.Min( j + B , a.ny ) , i1 = Mathf.Min( i + B , a.nx );
            Vector3 from = a.Point( i , j , k ) , to = a.Point( i1 - 1 , j1 - 1 , k1 - 1 );
            if ( !Solid( ( from + to ) * .5f , ( to - from ) * .5f + Vector3.one * a.cell * .5f ) ) continue;
            for ( int e = k; e < k1; e++ ) for ( int d = j; d < j1; d++ ) for ( int b = i; b < i1; b++ )
                if ( Solid( a.Point( b , d , e ) , Vector3.one * a.cell * .5f ) ) hit[a.At( b , d , e )] = 1f;
        }
        // a terrain's collider is only a skin , so everything under it is solid too
        foreach ( Terrain t in Terrain.activeTerrains ) {
            Vector3 o = t.transform.position , s = t.terrainData.size;
            for ( int k = 0; k < a.nz; k++ ) for ( int i = 0; i < a.nx; i++ ) {
                Vector3 p = a.Point( i , 0 , k );
                if ( p.x < o.x || p.z < o.z || p.x > o.x + s.x || p.z > o.z + s.z ) continue;
                float h = o.y + t.SampleHeight( p );
                bool  hole = t.terrainData.IsHole( Mathf.Clamp( (int)( ( p.x - o.x ) / s.x * t.terrainData.holesResolution ) , 0 , t.terrainData.holesResolution - 1 ) ,
                                                   Mathf.Clamp( (int)( ( p.z - o.z ) / s.z * t.terrainData.holesResolution ) , 0 , t.terrainData.holesResolution - 1 ) );
                if ( hole ) continue;
                for ( int j = 0; j < a.ny && a.min.y + j * a.cell < h; j++ ) if ( under == Under.Solid ) hit[a.At( i , j , k )] = 1f;
            }
        }
        a.FromMarks( hit );
        Air = a;
        return a;
    }

    public enum Under { Solid , Open }
    [Tooltip( "What's under the terrain. Pick Open for a cave that's below the terrain's surface." )]
    public Under under = Under.Solid;

    bool Solid( Vector3 at , Vector3 half )
    {
        int n = Physics.OverlapBoxNonAlloc( at , half , touched , Quaternion.identity , solid , QueryTriggerInteraction.Ignore );
        for ( int i = 0; i < n; i++ ) {
            Collider c = touched[i];
            if ( ignore.Contains( c ) ) continue;
            if ( c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic ) continue;      // loose things , and you
            return true;
        }
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color( .5f , .7f , 1f , .9f );
        Gizmos.DrawWireCube( transform.position , size );
        if ( Air == null ) return;
        // the walls it felt
        Gizmos.color = new Color( .5f , .7f , 1f , .25f );
        int step = Mathf.Max( 1 , Mathf.CeilToInt( Mathf.Pow( Air.far.Length / 60000f , 1f / 3f ) ) );
        for ( int k = 0; k < Air.nz; k += step ) for ( int j = 0; j < Air.ny; j += step ) for ( int i = 0; i < Air.nx; i += step ) {
            float f = Air.far[Air.At( i , j , k )];
            if ( f < 0f && f > -Air.cell ) Gizmos.DrawCube( Air.Point( i , j , k ) , Vector3.one * Air.cell * .3f );
        }
    }
}
}
