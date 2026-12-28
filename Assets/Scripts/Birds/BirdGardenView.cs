using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// Draws the stand-in trees and flowers of the test garden, so there is something to land on before the
// real ones are painted. Every perch the birds know about is a twig you can see.
public static class BirdGardenView
{
    class Shape
    {
        public List<Vector3> v = new List<Vector3>();
        public List<Vector3> n = new List<Vector3>();
        public List<Color>   c = new List<Color>();
        public List<int>     t = new List<int>();

        public void Leaf( Vector3 root , Vector3 along , Vector3 across , Vector3 up , Color col )
        {
            int i = v.Count;
            v.Add( root ); v.Add( root + along * .5f + across ); v.Add( root + along * .5f - across ); v.Add( root + along );
            for ( int k = 0; k < 4; k++ ) { n.Add( up ); c.Add( k == 0 ? col * .7f : col ); }
            t.Add( i ); t.Add( i + 1 ); t.Add( i + 2 ); t.Add( i + 1 ); t.Add( i + 3 ); t.Add( i + 2 );
        }

        public void Tube( List<Vector3> path , float r0 , float r1 , Color col )
        {
            const int SIDES = 5;
            int start = v.Count;
            for ( int i = 0; i < path.Count; i++ ) {
                Vector3 d = ( path[Mathf.Min( i + 1 , path.Count - 1 )] - path[Mathf.Max( i - 1 , 0 )] ).normalized;
                Vector3 x = Vector3.Cross( Mathf.Abs( d.y ) > .9f ? Vector3.right : Vector3.up , d ).normalized , y = Vector3.Cross( d , x );
                float   r = Mathf.Lerp( r0 , r1 , (float)i / ( path.Count - 1 ) );
                for ( int j = 0; j < SIDES; j++ ) {
                    float a = j * Mathf.PI * 2f / SIDES;
                    Vector3 o = x * Mathf.Cos( a ) + y * Mathf.Sin( a );
                    v.Add( path[i] + o * r ); n.Add( o ); c.Add( col );
                }
                if ( i == 0 ) continue;
                for ( int j = 0; j < SIDES; j++ ) {
                    int a = start + ( i - 1 ) * SIDES + j , b = start + ( i - 1 ) * SIDES + ( j + 1 ) % SIDES;
                    t.Add( a ); t.Add( b ); t.Add( a + SIDES ); t.Add( b ); t.Add( b + SIDES ); t.Add( a + SIDES );
                }
            }
        }

        public GameObject Make( string name , Transform parent , Vector3 at , Material m )
        {
            var mesh = new Mesh { name = name , indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices( v ); mesh.SetNormals( n ); mesh.SetColors( c ); mesh.SetTriangles( t , 0 );
            mesh.RecalculateBounds();
            var go = new GameObject( name );
            go.transform.SetParent( parent , false );
            go.transform.position = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }
    }

    static List<Vector3> Bend( Vector3 a , Vector3 b , Vector3 c , int n )
    {
        var p = new List<Vector3>();
        for ( int i = 0; i <= n; i++ ) { float t = (float)i / n; p.Add( Vector3.Lerp( Vector3.Lerp( a , b , t ) , Vector3.Lerp( b , c , t ) , t ) ); }
        return p;
    }

    static readonly Color[] leaves = { new Color( .86f , .42f , .34f ) , new Color( .88f , .62f , .24f ) , new Color( .30f , .58f , .44f ) , new Color( .80f , .50f , .58f ) , new Color( .52f , .64f , .30f ) };
    static readonly Color[] petals = { new Color( .95f , .30f , .42f ) , new Color( 1f , .56f , .20f ) , new Color( .78f , .38f , .82f ) , new Color( .97f , .78f , .22f ) , new Color( .38f , .46f , .88f ) , new Color( 1f , .94f , .88f ) };

    public static void Build( BirdGarden g , Transform parent , LayerMask solid )
    {
        Shader s = Resources.Load<Shader>( "Shaders/BirdGarden/BirdGarden" );
        if ( s == null ) s = Shader.Find( "Diffuse" );
        var mat  = new Material( s );
        var root = new GameObject( "Test garden" ).transform;
        root.SetParent( parent , false );
        var dice = new Dice( 41 );

        foreach ( GardenTree t in g.trees ) {
            var   shape = new Shape();
            float H     = t.height;
            Color bark  = t.bare ? new Color( .80f , .74f , .68f ) : new Color( .46f , .33f , .28f );
            Vector3 lean = new Vector3( dice.Range( -.06f , .06f ) , 0f , dice.Range( -.06f , .06f ) ) * H;
            var trunk = Bend( new Vector3( 0f , -.5f , 0f ) , new Vector3( -lean.x * .6f , H * .3f , -lean.z * .6f ) , lean + Vector3.up * H * .62f , 6 );
            shape.Tube( trunk , H * .042f , H * .016f , bark );
            for ( int i = 0; i < t.perches.Count; i++ ) {
                Vector3 to = t.perches[i] - t.pos + Vector3.down * .03f , from = trunk[2 + i % 4];
                Vector3 mid = new Vector3( Mathf.Lerp( from.x , to.x , .55f ) , Mathf.Min( to.y - .2f , Mathf.Lerp( from.y , to.y , .65f ) ) - H * .05f , Mathf.Lerp( from.z , to.z , .55f ) );
                var limb = Bend( from , mid , to , 7 );
                Vector3 on = ( to - mid ).normalized;
                limb.Add( to + new Vector3( on.x , on.y * .3f + .15f , on.z ) );
                shape.Tube( limb , H * .017f , .02f , bark );
                var along = new Vector3[limb.Count]; var thick = new float[limb.Count];
                for ( int j = 0; j < limb.Count; j++ ) { along[j] = limb[j] + t.pos; thick[j] = Mathf.Lerp( H * .017f , .02f , j / ( limb.Count - 1f ) ); }
                BirdHolds.Branch( along , thick );      // so each foot finds the wood
            }
            if ( !t.bare ) {
                int   which = Mathf.FloorToInt( Mathf.Repeat( Mathf.Sin( Mathf.Floor( t.pos.x / 70f ) * 127.1f + Mathf.Floor( t.pos.z / 70f ) * 311.7f ) * 43758.5f , 1f ) * leaves.Length );
                Color col   = leaves[Mathf.Clamp( which , 0 , leaves.Length - 1 )];
                int   n     = Mathf.RoundToInt( 420 + t.spread * 130f );
                for ( int i = 0; i < n; i++ ) {
                    float a = dice.Next() * Mathf.PI * 2f , y = dice.Next() * 2f - 1f , q = Mathf.Sqrt( 1f - y * y ) , k = .6f + .38f * Mathf.Sqrt( dice.Next() );
                    Vector3 o = new Vector3( Mathf.Sin( a ) * q , y , Mathf.Cos( a ) * q );
                    k *= 1f + .16f * Mathf.Sin( a * 3f + t.pos.x );
                    Vector3 p = new Vector3( lean.x + o.x * t.spread * k , H * .62f + o.y * H * .38f * k , lean.z + o.z * t.spread * k );
                    bool perch = false;
                    foreach ( Vector3 e in t.perches ) if ( ( p + t.pos - e - Vector3.up * .5f ).sqrMagnitude < 1.4f ) perch = true;
                    if ( perch ) continue;      // room to sit
                    Vector3 along  = Vector3.Lerp( new Vector3( dice.Range( -1f , 1f ) , dice.Range( -1f , .4f ) , dice.Range( -1f , 1f ) ).normalized , o , .35f ).normalized * dice.Range( .5f , .95f );
                    Vector3 across = Vector3.Cross( along , o ).normalized * along.magnitude * .3f;
                    float   lit    = Mathf.Lerp( .5f , 1.1f , ( k - .55f ) / .5f ) * dice.Range( .88f , 1.1f );
                    Color   c      = col * lit; c.a = 1f;
                    shape.Leaf( p , along , across , ( o + Vector3.up * .4f ).normalized , c );
                }
            }
            GameObject go = shape.Make( t.bare ? "Bare tree" : "Tree" , root , t.pos , mat );
            var trunkHit = go.AddComponent<CapsuleCollider>();
            trunkHit.center = Vector3.up * H * .3f;
            trunkHit.height = H * .7f;
            trunkHit.radius = H * .035f;
        }

        // flowers , one mesh a patch
        var patches = new Dictionary<int , Shape>();
        foreach ( GardenFlower f in g.flowers ) {
            if ( !patches.ContainsKey( f.patch ) ) patches[f.patch] = new Shape();
            Shape   shape = patches[f.patch];
            Color   col   = petals[f.patch % petals.Length];
            Vector3 top   = f.pos;
            shape.Tube( Bend( top + Vector3.down * f.stem , top + new Vector3( .1f , -f.stem * .5f , 0f ) , top , 4 ) , .03f , .02f , new Color( .34f , .55f , .30f ) );
            float turn = dice.Next() * 6.28f;
            for ( int i = 0; i < 11; i++ ) {
                bool  inner = i >= 6;
                float a     = turn + ( inner ? ( i + .5f ) / 5f : i / 6f ) * Mathf.PI * 2f;
                Vector3 o   = new Vector3( Mathf.Sin( a ) , 0f , Mathf.Cos( a ) ) , side = new Vector3( o.z , 0f , -o.x );
                Vector3 along = ( o + Vector3.up * ( inner ? .9f : .25f ) ).normalized * ( inner ? .34f : .5f );
                shape.Leaf( top , along , side * .13f , ( Vector3.up - o * .3f ).normalized , inner ? Color.Lerp( col , Color.white , .3f ) : col );
            }
        }
        foreach ( KeyValuePair<int , Shape> p in patches ) p.Value.Make( "Flowers" , root , Vector3.zero , mat );
    }
}
}
