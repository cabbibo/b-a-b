using System.Collections.Generic;
using UnityEngine;

namespace Plants
{
public enum HoldKind { Sit , Hang , Trunk }

// A place on a plant where a bird can hold on. along: which way the branch grows. thick: how far it is from there to the bark , on a trunk
public struct PlantHold { public Vector3 at , along; public float thick; }

// Finds those on any mesh , from what you ticked on the plant ( "Birds" , on the PlantSO ). Once for each plant , as it is before it's scaled.
public static class PlantHolds
{
    const int N = 4;        // the crown is looked at in N x N parts: the highest and the lowest of each
    static readonly Dictionary<PlantSO , List<PlantHold>[]> known = new Dictionary<PlantSO , List<PlantHold>[]>();
    static int changes = -1;

    public static List<PlantHold> Of( PlantSO p , HoldKind what )
    {
        if ( changes != PlantSO.Changes ) { known.Clear(); changes = PlantSO.Changes; }
        if ( !known.TryGetValue( p , out List<PlantHold>[] all ) ) known[p] = all = Find( p );
        return all[(int)what];
    }

    static List<PlantHold>[] Find( PlantSO p )
    {
        var to = new[] { new List<PlantHold>() , new List<PlantHold>() , new List<PlantHold>() };
        Mesh m = p.mesh;
        if ( m == null || !m.isReadable ) { if ( m != null ) Debug.LogWarning( "[Plants] " + p.name + " needs Read/Write on its mesh , so no bird can land on it." , p ); return to; }
        Vector3[] v = m.vertices;
        if ( v.Length == 0 ) return to;
        for ( int i = 0; i < v.Length; i++ ) v[i] *= p.meshScale;
        Vector3 lo = v[0] , hi = v[0];
        foreach ( Vector3 a in v ) { lo = Vector3.Min( lo , a ); hi = Vector3.Max( hi , a ); }
        float tall = hi.y - lo.y;
        int[] t = m.triangles;

        bool trunk = Round( v , t , lo.y + tall * .2f , out PlantHold low );
        if ( p.hasTrunk && trunk ) { to[2].Add( low ); if ( Round( v , t , lo.y + tall * .3f , out PlantHold up ) ) to[2].Add( up ); }

        Vector3 mid = trunk ? low.at : ( lo + hi ) * .5f;
        float   bark = trunk && p.hasTrunk ? low.thick * 1.5f : 0f;
        var top = new int[N * N]; var under = new int[N * N];
        for ( int i = 0; i < N * N; i++ ) top[i] = under[i] = -1;
        for ( int i = 0; i < v.Length; i++ ) {
            int k = Part( v[i].z , lo.z , hi.z ) * N + Part( v[i].x , lo.x , hi.x );
            if ( top[k] < 0 || v[i].y > v[top[k]].y ) top[k] = i;
            // not the trunk , and not what grows at its foot
            if ( v[i].y < lo.y + tall * .3f || Out( v[i] , mid ).magnitude < bark ) continue;
            if ( under[k] < 0 || v[i].y < v[under[k]].y ) under[k] = i;
        }
        for ( int i = 0; i < N * N; i++ ) {
            int k = i * 7 % ( N * N );      // not all on one side first
            if ( top[k] >= 0 ) {
                float h = ( v[top[k]].y - lo.y ) / Mathf.Max( tall , .0001f );
                if ( p.canLandOnBranches && h > .35f || p.canBeLandedOn && h > .75f ) to[0].Add( Hold( v[top[k]] , mid ) );
            }
            if ( p.canHangFromBranches && under[k] >= 0 ) to[1].Add( Hold( v[under[k]] , mid ) );
        }
        return to;
    }

    static int       Part( float a , float lo , float hi ) => Mathf.Clamp( (int)( ( a - lo ) / Mathf.Max( hi - lo , .0001f ) * N ) , 0 , N - 1 );
    static Vector3   Out( Vector3 a , Vector3 mid ) => new Vector3( a.x - mid.x , 0f , a.z - mid.z );
    static PlantHold Hold( Vector3 a , Vector3 mid ) { Vector3 o = Out( a , mid ); return new PlantHold { at = a , along = o.sqrMagnitude > 1e-10f ? o.normalized : Vector3.right }; }

    // Cut it through at this height: the middle of the trunk , and how thick it is. Leaves that hang down that far are further out
    static bool Round( Vector3[] v , int[] t , float y , out PlantHold hold )
    {
        var x = new List<float>(); var z = new List<float>();
        for ( int i = 0; i < t.Length; i += 3 ) for ( int e = 0; e < 3; e++ ) {
            Vector3 a = v[t[i + e]] , b = v[t[i + ( e + 1 ) % 3]];
            if ( a.y > y == b.y > y ) continue;
            Vector3 c = Vector3.Lerp( a , b , ( y - a.y ) / ( b.y - a.y ) );
            x.Add( c.x ); z.Add( c.z );
        }
        hold = new PlantHold();
        if ( x.Count < 4 ) return false;
        var far = new List<float>( x );
        var xs  = new List<float>( x ); var zs = new List<float>( z ); xs.Sort(); zs.Sort();
        hold.at = new Vector3( xs[xs.Count / 2] , y , zs[zs.Count / 2] );
        for ( int i = 0; i < far.Count; i++ ) far[i] = new Vector2( x[i] - hold.at.x , z[i] - hold.at.z ).magnitude;
        far.Sort();
        hold.thick = far[far.Count / 2];
        return true;
    }
}

public partial class PaintedPlants
{
    public const int HOLDS = 24;        // at most this many of a kind in one smallest square
    readonly Dictionary<int , List<PlantHold>> holds = new Dictionary<int , List<PlantHold>>();
    static readonly List<PlantHold> nowhere = new List<PlantHold>();

    // Does anything that grows here have such places ?
    public bool Offers( HoldKind what )
    {
        for ( int r = 0; r < plants.Count; r++ ) if ( Is( r ) && plants[r].plant.Offers( what ) ) return true;
        return false;
    }

    // Where birds can hold on in one smallest square , on the very plants you see there. Don't change the list
    public List<PlantHold> Holds( int x , int z , HoldKind what )
    {
        if ( !ready ) Begin();
        if ( !ready || x < 0 || z < 0 || x >= squares || z >= squares ) return nowhere;
        if ( seeds == null || seeds.Length != plants.Count || changes != PlantSO.Changes ) Regrow();
        int key = ( z * squares + x ) * 3 + (int)what;
        if ( holds.TryGetValue( key , out List<PlantHold> to ) ) return to;
        if ( holds.Count > 4000 ) holds.Clear();
        holds[key] = to = new List<PlantHold>();
        room?.Tidy();
        for ( int r = 0; r < plants.Count && to.Count < HOLDS; r++ ) {
            if ( !Is( r ) || !plants[r].plant.Offers( what ) ) continue;
            List<PlantHold> on = PlantHolds.Of( plants[r].plant , what );
            if ( on.Count == 0 ) continue;
            grown.Clear();
            Sow( r , x , z , grown );
            // one on each , then a second on each
            for ( int s = 0; s < on.Count && to.Count < HOLDS; s++ ) for ( int i = 0; i < grown.Count && to.Count < HOLDS; i++ ) {
                PlantOne  o = grown[i];
                PlantHold h = on[( s + i * 5 ) % on.Count];
                o.size *= plants[r].size;
                Matrix4x4 m = PlantMath.Place( o );
                h.at     = m.MultiplyPoint3x4( h.at );
                h.along  = m.MultiplyVector( h.along ).normalized;
                h.thick *= o.size;
                if ( what == HoldKind.Hang && h.at.y < o.pos.y + 2f ) continue;      // room to hang
                to.Add( h );
            }
        }
        return to;
    }

    // all of them round a place
    public void Holds( Vector3 at , float round , HoldKind what , List<PlantHold> into )
    {
        if ( !ready ) Begin();
        if ( !ready ) return;
        const float T = PlantMath.TILE;
        Vector3 l = at - ground.origin;
        for ( int z = Mathf.FloorToInt( ( l.z - round ) / T ); z <= Mathf.FloorToInt( ( l.z + round ) / T ); z++ ) for ( int x = Mathf.FloorToInt( ( l.x - round ) / T ); x <= Mathf.FloorToInt( ( l.x + round ) / T ); x++ )
            foreach ( PlantHold h in Holds( x , z , what ) ) if ( ( h.at.x - at.x ) * ( h.at.x - at.x ) + ( h.at.z - at.z ) * ( h.at.z - at.z ) < round * round ) into.Add( h );
    }
}
}
