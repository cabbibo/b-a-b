using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/*

    Digs a waterfall into the terrain, so it runs in a riverbed with banks on both sides.

    Follows the water ( blended strands too ) : under it the ground goes down to Dig Depth below the water,
    then slopes back up to how it was over Bank Width. Only ever lowers, and only where the water's on
    ( or under ) the ground, not where it's falling through the air.

    The water gets traced again after, down in the bed, so digging again goes deeper.
    One undo puts the terrain and the fall back.

*/
public static class WaterfallDigger
{
    const string undoName = "Dig Waterfall Into Terrain";

    public struct Strand
    {
        public List<Vector3> path;
        public float[] widths;
        public float lift; // how far off of the ground the water's meant to be
    }

    public static void Dig( Waterfall fall )
    {
        if ( fall.waterfallTopPoints == null || fall.waterfallTopPoints.Count == 0 ) {
            return;
        }

        Undo.IncrementCurrentGroup();
        int group = Undo.GetCurrentGroup();
        Undo.RecordObject( fall , undoName );

        fall.TraceAll();

        var strands = fall.Paths.Select( ( path , i ) => new Strand {
            path = path ,
            widths = path.Select( ( p , j ) => fall.TracedWidth( i , j ) ).ToArray() ,
            lift = fall.BounceLift( i )
        } ).ToList();

        // the top points go down with the ground they're on
        var groundBefore = fall.waterfallTopPoints.Select( GroundAt ).ToList();
        float deepest = 0;

        foreach (var terrain in Terrain.activeTerrains) {
            if ( terrain.terrainData != null && terrain.gameObject.layer == LayerMask.NameToLayer( "Terrain" ) ) {
                deepest = Mathf.Max( deepest , DigTerrain( terrain , strands , fall ) );
            }
        }

        if ( deepest <= 0 ) {
            Debug.Log( $"[Waterfall] {fall.name} : nothing to dig, the water isn't close enough to the ground" , fall );
        }

        for ( int i = 0; i < fall.waterfallTopPoints.Count; i++ ) {
            float? after = GroundAt( fall.waterfallTopPoints[i] );

            if ( after.HasValue && groundBefore[i].HasValue ) {
                fall.waterfallTopPoints[i] += Vector3.down * Mathf.Max( 0 , groundBefore[i].Value - after.Value );
            }
        }

        WaterfallEditor.Regenerate( fall , undoName , true );
        Undo.SetCurrentGroupName( undoName );
        Undo.CollapseUndoOperations( group );
    }

    static float? GroundAt( Vector3 p )
    {
        bool hasHit = Physics.Raycast( p + Vector3.up * 1000 , Vector3.down , out var hit , 5000 , LayerMask.GetMask( "Terrain" ) );
        return hasHit ? hit.point.y : (float?)null;
    }

    // Returns how many meters down it went at the deepest spot
    static float DigTerrain( Terrain terrain , List<Strand> strands , Waterfall fall )
    {
        var data = terrain.terrainData;
        var origin = terrain.transform.position;
        var size = data.size;
        int res = data.heightmapResolution;
        var texel = new Vector2( size.x , size.z ) / ( res - 1 );

        // just the part around the fall
        float reach = strands.Max( s => s.widths.Max() ) * .5f + fall.digBankWidth;
        var points = strands.SelectMany( s => s.path );
        int x0 = Mathf.Clamp( Mathf.FloorToInt( ( points.Min( p => p.x ) - reach - origin.x ) / texel.x ) , 0 , res );
        int z0 = Mathf.Clamp( Mathf.FloorToInt( ( points.Min( p => p.z ) - reach - origin.z ) / texel.y ) , 0 , res );
        int x1 = Mathf.Clamp( Mathf.CeilToInt( ( points.Max( p => p.x ) + reach - origin.x ) / texel.x ) + 1 , 0 , res );
        int z1 = Mathf.Clamp( Mathf.CeilToInt( ( points.Max( p => p.z ) + reach - origin.z ) / texel.y ) + 1 , 0 , res );

        if ( x1 <= x0 || z1 <= z0 ) {
            return 0;
        }

        var heights = data.GetHeights( x0 , z0 , x1 - x0 , z1 - z0 );
        var meters = new float[z1 - z0 , x1 - x0];

        for ( int z = 0; z < z1 - z0; z++ ) {
            for ( int x = 0; x < x1 - x0; x++ ) {
                meters[z , x] = origin.y + heights[z , x] * size.y;
            }
        }

        // ( the water's straight between its points, the ground can poke through it by up to about a step )
        var corner = new Vector2( origin.x + x0 * texel.x , origin.z + z0 * texel.y );
        var dug = Carve( meters , corner , texel , strands , fall.digDepth , fall.digBankWidth , fall.digDepth + fall.stepSize );
        float deepest = 0;

        for ( int z = 0; z < z1 - z0; z++ ) {
            for ( int x = 0; x < x1 - x0; x++ ) {
                float down = meters[z , x] - dug[z , x];

                // ( the rest keeps its exact height )
                if ( down > 0 ) {
                    heights[z , x] = Mathf.Clamp01( ( dug[z , x] - origin.y ) / size.y );
                    deepest = Mathf.Max( deepest , down );
                }
            }
        }

        if ( deepest > 0 ) {
            Undo.RegisterCompleteObjectUndo( data , undoName );
            data.SetHeights( x0 , z0 , heights );
            EditorUtility.SetDirty( data );
        }

        return deepest;
    }

    // heights : [z , x] in world meters, corner : where [0 , 0] is, texel : meters between them
    // Returns the new ones, never higher and never more than most lower
    public static float[,] Carve( float[,] heights , Vector2 corner , Vector2 texel , List<Strand> strands , float depth , float bank , float most )
    {
        int nz = heights.GetLength( 0 );
        int nx = heights.GetLength( 1 );
        var result = (float[,])heights.Clone();
        var nearest = new float[nz , nx];
        var bed = new float[nz , nx];
        var half = new float[nz , nx];

        foreach (var strand in strands) {
            float reach = strand.widths.Max() * .5f + bank;

            int fromX = Mathf.Clamp( Mathf.FloorToInt( ( strand.path.Min( p => p.x ) - reach - corner.x ) / texel.x ) , 0 , nx );
            int fromZ = Mathf.Clamp( Mathf.FloorToInt( ( strand.path.Min( p => p.z ) - reach - corner.y ) / texel.y ) , 0 , nz );
            int toX = Mathf.Clamp( Mathf.CeilToInt( ( strand.path.Max( p => p.x ) + reach - corner.x ) / texel.x ) + 1 , 0 , nx );
            int toZ = Mathf.Clamp( Mathf.CeilToInt( ( strand.path.Max( p => p.z ) + reach - corner.y ) / texel.y ) + 1 , 0 , nz );

            for ( int z = fromZ; z < toZ; z++ ) {
                for ( int x = fromX; x < toX; x++ ) {
                    nearest[z , x] = float.MaxValue;
                }
            }

            // each spot goes by the part of the strand it's closest to from above. The first one if it's a tie, which
            // is the highest : otherwise the bottom of a cliff would dig into the cliff behind it
            for ( int j = 0; j < strand.path.Count - 1; j++ ) {
                Vector3 a = strand.path[j];
                Vector3 b = strand.path[j + 1];
                var flatA = new Vector2( a.x , a.z );
                var along = new Vector2( b.x - a.x , b.z - a.z );
                float length = along.sqrMagnitude;

                int sx0 = Mathf.Clamp( Mathf.FloorToInt( ( Mathf.Min( a.x , b.x ) - reach - corner.x ) / texel.x ) , fromX , toX );
                int sz0 = Mathf.Clamp( Mathf.FloorToInt( ( Mathf.Min( a.z , b.z ) - reach - corner.y ) / texel.y ) , fromZ , toZ );
                int sx1 = Mathf.Clamp( Mathf.CeilToInt( ( Mathf.Max( a.x , b.x ) + reach - corner.x ) / texel.x ) + 1 , fromX , toX );
                int sz1 = Mathf.Clamp( Mathf.CeilToInt( ( Mathf.Max( a.z , b.z ) + reach - corner.y ) / texel.y ) + 1 , fromZ , toZ );

                for ( int z = sz0; z < sz1; z++ ) {
                    for ( int x = sx0; x < sx1; x++ ) {
                        var p = new Vector2( corner.x + x * texel.x , corner.y + z * texel.y );
                        float t = length > .0001f ? Mathf.Clamp01( Vector2.Dot( p - flatA , along ) / length ) : 0;
                        float d = ( p - flatA - along * t ).magnitude;

                        if ( d < nearest[z , x] - .001f ) {
                            nearest[z , x] = d;
                            bed[z , x] = Mathf.Lerp( a.y , b.y , t ) - strand.lift - depth;
                            half[z , x] = Mathf.Lerp( strand.widths[j] , strand.widths[j + 1] , t ) * .5f;
                        }
                    }
                }
            }

            for ( int z = fromZ; z < toZ; z++ ) {
                for ( int x = fromX; x < toX; x++ ) {
                    float out01 = ( nearest[z , x] - half[z , x] ) / Mathf.Max( bank , .01f );

                    if ( nearest[z , x] == float.MaxValue || out01 >= 1 ) {
                        continue;
                    }

                    float ground = heights[z , x];
                    float down = Mathf.Clamp( ground - bed[z , x] , 0 , most ) * Mathf.SmoothStep( 1 , 0 , out01 );
                    result[z , x] = Mathf.Min( result[z , x] , ground - down );
                }
            }
        }

        return result;
    }
}
