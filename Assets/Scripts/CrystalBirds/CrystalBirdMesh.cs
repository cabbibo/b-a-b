using System.Collections.Generic;
using UnityEngine;

namespace CrystalBirds
{
// A crystal bird as one still mesh , to see what the numbers make: gliding with its wings open , or standing with them put away.
// It only draws the few crystals that are the bird. It doesn't fly: that part comes when the favorites go in.
public static class CrystalBirdMesh
{
    // where one feather is
    struct Held { public Vector3 at , along , up; }

    class Pile
    {
        public List<Vector3> at = new List<Vector3>();
        public List<Vector3> normal = new List<Vector3>();
        public List<Color>   color = new List<Color>();
        public List<int>     corner = new List<int>();
    }

    // one cut stone: a point at the root , a corner on each side , an angled tip , a ridge above and a flatter one below
    static readonly int[] _belt = { 2 , 3 , 4 , 5 };
    static void Stone( Pile p , Held h , float length , Vector2 right , Vector2 left , float thick , Color c )
    {
        if ( length <= 0f ) return;
        Vector3 z = h.along.normalized , y = ( h.up - z * Vector3.Dot( h.up , z ) ).normalized , x = Vector3.Cross( y , z );
        float ridge = ( right.y - left.y ) * length * .3f , mid = ( left.x + right.x ) * .5f * length;
        Vector3[] v = {
            Vector3.zero , new Vector3( 0f , 0f , length ) ,
            new Vector3( right.y * length , 0f , right.x * length ) , new Vector3( ridge , thick * .62f , mid * .94f ) ,
            new Vector3( -left.y * length , 0f , left.x * length ) ,  new Vector3( ridge , -thick * .38f , mid ) };
        Vector3 middle = new Vector3( 0f , 0f , length * .5f );
        for ( int k = 0; k < 4; k++ ) {
            int a = _belt[k] , b = _belt[( k + 1 ) % 4];
            Face( p , h.at , x , y , z , v[0] , v[a] , v[b] , middle , c );
            Face( p , h.at , x , y , z , v[1] , v[b] , v[a] , middle , c );
        }
    }

    static void Face( Pile p , Vector3 o , Vector3 x , Vector3 y , Vector3 z , Vector3 a , Vector3 b , Vector3 c , Vector3 middle , Color col )
    {
        Vector3 n = Vector3.Cross( b - a , c - a );
        if ( Vector3.Dot( n , a - middle ) < 0f ) { Vector3 t = b; b = c; c = t; n = -n; }
        n = ( x * n.x + y * n.y + z * n.z ).normalized;
        foreach ( Vector3 v in new[] { a , b , c } ) {
            p.corner.Add( p.at.Count );
            p.at.Add( o + x * v.x + y * v.y + z * v.z );
            p.normal.Add( n );
            p.color.Add( col );
        }
    }

    // out to one side , swung back by a , lifted by e
    static Vector3 Out( float side , float a , float e )
    {
        a *= Mathf.Deg2Rad;  e *= Mathf.Deg2Rad;
        return new Vector3( side * Mathf.Cos( a ) * Mathf.Cos( e ) , Mathf.Sin( e ) , -Mathf.Sin( a ) * Mathf.Cos( e ) );
    }

    static Vector3 Square( Vector3 up , Vector3 along )
    {
        up -= along * Vector3.Dot( up , along );
        return up.sqrMagnitude < 1e-4f ? Vector3.Cross( along , Vector3.right ).normalized : up.normalized;
    }

    // a place given against a feather: aside , up , along
    static Vector3 On( Held h , Vector3 v , float side ) { return h.at + Vector3.Cross( h.up , h.along ) * ( v.x * side ) + h.up * v.y + h.along * v.z; }

    public static Mesh Make( CrystalBirdSO bird , bool standing , Mesh into = null )
    {
        Pile p = new Pile();
        // the way it sits: its middle this high , leaning back this far
        float pitch = standing ? bird.ground.stands * Mathf.Deg2Rad : 0f , c = Mathf.Cos( pitch ) , s = Mathf.Sin( pitch );
        Vector3 mid = standing ? Vector3.up * bird.ground.height : Vector3.zero;
        System.Func<Vector3 , Vector3> turn = v => new Vector3( v.x , v.y * c + v.z * s , -v.y * s + v.z * c );
        System.Func<Vector3 , Vector3> place = v => mid + turn( v );

        Held body = new Held { along = turn( Vector3.forward ) , up = turn( Vector3.up ) };
        body.at = place( bird.body.at ) - body.along * ( bird.body.length * bird.body.balance );
        if ( standing ) body = OffGround( body , bird.body.length , true );
        Stone( p , body , bird.body.length , bird.body.front , bird.body.back , bird.body.thick , bird.body.color );

        foreach ( Wing w in bird.wings )
            for ( int side = 1; side >= -1; side -= 2 ) {
                Held[] held = new Held[w.feathers.Length];
                for ( int i = 0; i < held.Length; i++ ) {
                    Feather f = w.feathers[i];
                    held[i] = standing ? Shut( w , f , side , held , place , turn ) : Open( w , f , side , held , place , turn );
                    if ( standing ) held[i] = OffGround( held[i] , f.length , false );
                    Stone( p , held[i] , f.length , side > 0 ? f.front : f.back , side > 0 ? f.back : f.front , f.thick , side < 0 && f.colorLeft.a > 0f ? f.colorLeft : f.color );
                }
            }

        foreach ( TailFeather t in bird.tail ) {
            float a = t.angle * Mathf.Deg2Rad * ( standing ? .86f * bird.ground.tailOpen : 1f ) , e = standing ? bird.ground.tailUp * Mathf.Deg2Rad : 0f;
            Held h = new Held { along = turn( new Vector3( Mathf.Sin( a ) * Mathf.Cos( e ) , Mathf.Sin( e ) , -Mathf.Cos( a ) * Mathf.Cos( e ) ) ) };
            h.up = Square( turn( Vector3.up ) , h.along );
            h.at = body.at + body.along * t.at.z + Vector3.right * t.at.x + body.up * t.at.y;
            if ( standing ) h = OffGround( h , t.length , false );
            Stone( p , h , t.length , t.front , t.back , t.thick , t.color );
        }

        if ( bird.trail.length > 0f )
            for ( int side = 1; side >= ( bird.trail.two > 0f ? -1 : 1 ); side -= 2 )
                foreach ( TrailStone t in bird.trail.stones ) {
                    Vector3 from = place( bird.trail.from + Vector3.right * ( side * bird.trail.two ) ) , back = Vector3.back;
                    if ( standing ) { back = new Vector3( side * bird.trail.apart , -Mathf.Min( .9f , from.y / Mathf.Max( .4f , t.along ) ) , -1f ).normalized;  }
                    Held h = new Held { along = back , up = Square( Vector3.up , back ) , at = from + back * ( t.along - t.length * .5f ) };
                    if ( standing ) h = OffGround( h , t.length , false );
                    Stone( p , h , t.length , new Vector2( t.widest , t.wide ) , new Vector2( t.widest , t.wide ) , t.thick , t.color );
                }

        Held last = body;  float longest = bird.body.length;
        foreach ( NeckStone n in bird.neck ) {
            float e = ( standing ? n.standing : n.flying ) * Mathf.Deg2Rad;
            Held h = new Held { along = new Vector3( 0f , Mathf.Sin( e ) , Mathf.Cos( e ) ) };
            h.up = Square( turn( Vector3.up ) , h.along );
            h.at = last.at + last.along * longest + ( last.along + h.along ).normalized * n.gap;
            Stone( p , h , n.length , n.front , n.back , n.thick , n.color );
            last = h;  longest = n.length;
        }

        if ( standing && bird.feet.show )
            for ( int side = 1; side >= -1; side -= 2 ) {
                Vector3 hip = place( new Vector3( side * bird.feet.apart , bird.feet.hipUp , bird.feet.hipForward ) ) , foot = new Vector3( hip.x , 0f , hip.z * .9f );
                Vector3 up = ( hip - foot + ( bird.feet.longLegs ? Vector3.zero : Vector3.up * .5f ) ).normalized;
                Held h = new Held { along = -up , up = Square( Vector3.forward , -up ) , at = foot + up * ( bird.feet.length * .98f - bird.feet.dips ) };
                Stone( p , h , bird.feet.length , new Vector2( .52f , bird.feet.wide * .9f ) , new Vector2( .40f , bird.feet.wide ) , bird.feet.length * bird.feet.wide * 1.4f , bird.feet.color );
            }

        Mesh m = into != null ? into : new Mesh { name = bird.name , hideFlags = HideFlags.DontSave };
        m.Clear();
        m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices( p.at );
        m.SetNormals( p.normal );
        m.SetColors( p.color );
        m.SetTriangles( p.corner , 0 );
        m.RecalculateBounds();
        return m;
    }

    static Held Open( Wing w , Feather f , float side , Held[] held , System.Func<Vector3 , Vector3> place , System.Func<Vector3 , Vector3> turn )
    {
        if ( f.hangsFrom >= 0 && f.hangsFrom < held.Length ) {
            Held arm = held[f.hangsFrom];
            float a = f.hangsAngle * Mathf.Deg2Rad;
            Held h = new Held { along = Vector3.Cross( arm.up , arm.along ) * ( side * Mathf.Sin( a ) ) + arm.along * Mathf.Cos( a ) , up = arm.up };
            h.at = On( arm , f.hangsAt , side );
            return h;
        }
        Vector2 own = side < 0f ? f.otherSide : Vector2.zero;
        Held o = new Held { along = turn( Out( side , f.angle + own.x , w.held - w.droop * f.order + f.turn + own.y ) ) };
        o.up = Square( turn( Vector3.up ) , o.along );
        o.at = place( new Vector3( side * f.root.x , f.root.y , f.root.z ) );
        return o;
    }

    static Held Shut( Wing w , Feather f , float side , Held[] held , System.Func<Vector3 , Vector3> place , System.Func<Vector3 , Vector3> turn )
    {
        Held h = new Held();
        bool hangs = f.hangsFrom >= 0 && f.hangsFrom < held.Length;
        if ( f.foldsLikeAnArm ) {
            Vector2 own = side < 0f ? f.shut.otherSide : Vector2.zero;
            float lean = f.shut.onEdge * Mathf.Deg2Rad;
            h.along = turn( Out( side , f.shut.angle + own.x , f.shut.slope + own.y ) );
            h.up    = Square( turn( new Vector3( side * Mathf.Cos( lean ) , Mathf.Sin( lean ) , 0f ) ) , h.along );
            if ( hangs ) { h.at = On( held[f.hangsFrom] , f.shut.at , side );  return h; }
        }
        else {
            h.along = turn( Out( side , f.oldFold.x , f.oldFold.y ) );
            float roll = f.oldFold.z * Mathf.Deg2Rad;
            Vector3 up = Square( Vector3.up , Out( side , f.oldFold.x , f.oldFold.y ) ) , front = Vector3.Cross( Out( side , f.oldFold.x , f.oldFold.y ) , Vector3.up ).normalized * side;
            h.up = Square( turn( up * Mathf.Cos( roll ) + front * Mathf.Sin( roll ) ) , h.along );
        }
        h.at = place( new Vector3( side * f.sits.x , f.sits.y , f.sits.z ) );
        return h;
    }

    // what would go into the ground lies along it. The body turns about its middle , everything else about its root
    static Held OffGround( Held h , float length , bool body )
    {
        const float LOW = .05f;
        if ( body ) {
            if ( h.at.y >= LOW ) return h;
            Vector3 middle = h.at + h.along * ( length * .5f );
            float up = Mathf.Clamp( ( middle.y - LOW ) / ( length * .5f ) , -.95f , .95f );
            h.along = Level( h.along , up );
            h.at    = middle - h.along * ( length * .5f );
        }
        else {
            h.at.y = Mathf.Max( h.at.y , LOW );
            float up = ( LOW - h.at.y ) / length;
            if ( h.along.y < up ) h.along = Level( h.along , up );
        }
        h.up = Square( h.up , h.along );
        return h;
    }

    static Vector3 Level( Vector3 v , float y )
    {
        Vector3 flat = new Vector3( v.x , 0f , v.z );
        if ( flat.sqrMagnitude < 1e-6f ) flat = Vector3.back;
        return flat.normalized * Mathf.Sqrt( 1f - y * y ) + Vector3.up * y;
    }
}
}
