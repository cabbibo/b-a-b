using System.Collections.Generic;
using UnityEngine;

namespace CrystalBirds
{
// Big slow birds that live on rising air. They go round in an updraft without a beat of their wings until they are at the top of it , look about for another one ,
// and glide there , a long way down across the island. When one goes , some of the others go with it. Without another one in reach they come round and in again at the bottom.
//
// They use every Updraft in the scene that is within Goes As Far As. Put this one near the first of them.
//
// Menu: Bird Island > Birds > Put soaring birds here
public class CrystalThermal : CrystalSky
{
    [Header( "Who" )]
    public CrystalBirdSO kind;
    [Range( 0 , 60 )] public int howMany = 9;
    [Range( .1f , 4f )] public float size = 1.3f;
    public float speed = 9.5f;

    [Header( "Where" )]
    [Tooltip( "How far it is to the furthest updraft they know about , in meters." )] public float goesAsFarAs = 900f;
    [Range( 0f , 1f )] [Tooltip( "0: they stay in the one they are in. 1: at the top they always go and look for another." )] public float restless = .7f;
    [Range( 0f , 1f )] [Tooltip( "How many of the others go along when one leaves." )] public float together = .55f;

    class Soars { public One o; public Updraft at; public bool glides; public float turn = 1f , wide , t , bored , goes = -1f , sink; public Updraft with; public Vector3 v , pull; }
    Soars[] birds = new Soars[0]; System.Random dice = new System.Random( 5 ); float Next() { return (float)dice.NextDouble(); }
    Vector3 middle;
    protected override Vector3 Middle { get { return birds.Length > 0 ? middle : transform.position; } }
    protected override float Reach { get { return goesAsFarAs * .5f; } }
    protected override int Says() { unchecked { return ( ( kind != null ? kind.GetInstanceID() : 0 ) * 31 + howMany ) * 31 + (int)( size * 1000f ); } }

    readonly List<Updraft> known = new List<Updraft>(); float look1 = -9f;
    void Look() { if ( clock < look1 && known.TrueForAll( u => u != null && u.isActiveAndEnabled ) ) return; look1 = (float)clock + 2f; known.Clear(); foreach ( Updraft u in Updraft.All ) if ( ( u.transform.position - transform.position ).magnitude < goesAsFarAs ) known.Add( u ); known.Sort( ( a , b ) => ( a.transform.position - transform.position ).sqrMagnitude.CompareTo( ( b.transform.position - transform.position ).sqrMagnitude ) ); }

    protected override void Make()
    {
        birds = new Soars[0]; look1 = -9f; middle = transform.position; if ( kind == null ) return; birds = new Soars[howMany];
        for ( int i = 0; i < howMany; i++ ) { One o = Add( kind , size ); o.phase = o.luck; birds[i] = new Soars { o = o , wide = .62f + .55f * o.luck , turn = 1f , bored = 20f + 60f * Next() }; }
    }

    protected override void Fly( float dt )
    {
        Look(); if ( known.Count == 0 || birds.Length == 0 ) { foreach ( Soars s in birds ) s.o.there = 0f; return; }
        middle = Vector3.zero; for ( int i = 0; i < birds.Length; i++ ) { Flies( birds[i] , i , dt ); middle += birds[i].o.pos / birds.Length; }
    }
    void Flies( Soars b , int i , float dt )
    {
        One o = b.o; float t = (float)clock; o.there = 1f;
        if ( b.at == null || !b.at.isActiveAndEnabled ) {
            // the first time , and when somebody took its air away. Most of them begin in the nearest , all the way up it
            bool first = o.pos == Vector3.zero; b.at = known[first && i % 4 == 3 ? i / 4 % known.Count : 0]; b.turn = b.at.transform.position.x + b.at.transform.position.z > 0f ? 1f : -1f; b.glides = !first; b.t = 0f;
            if ( first ) { float a = o.luck * 6.28f; o.pos = b.at.transform.position + new Vector3( Mathf.Cos( a ) , 0f , Mathf.Sin( a ) ) * b.at.radius * b.wide + Vector3.up * Mathf.Lerp( 14f , b.at.height * .9f , ( i + .5f ) / birds.Length ); b.v = Vector3.Cross( Vector3.up , o.pos - b.at.transform.position ).normalized * speed * b.turn; Jump( o ); }
        }
        b.t += dt; Updraft u = b.at; Vector3 c = o.pos - u.transform.position; float high = c.y; c.y = 0f; float d = c.magnitude , R = u.radius * b.wide + 1.5f * Wave( t * .3f , o.luck ); Vector3 out1 = d > .1f ? c / d : Vector3.right , round = Vector3.Cross( Vector3.up , out1 ) * b.turn , want;
        float ground = Ground( o.pos.x , o.pos.z ); bool flaps = false;
        if ( b.glides && d < R * 1.7f && ( high < u.height * .8f ) ) { b.glides = false; b.t = 0f; b.bored = 25f + 70f * Next(); b.turn = Turns( u , b ); }
        if ( b.glides ) {
            // straight there , as slowly down as it can. The nearer the top it left , the less it has to beat its wings on the way
            Vector3 to = u.transform.position + out1 * R + round * R * .6f + Vector3.up * Mathf.Min( u.height * .3f , 30f ) - o.pos; float far = new Vector2( to.x , to.z ).magnitude , down = Mathf.Clamp( to.y / Mathf.Max( 1f , far / ( speed * 1.45f ) ) , -3.4f , 1.2f );
            want = new Vector3( to.x , 0f , to.z ).normalized * speed * 1.45f + Vector3.Cross( Vector3.up , new Vector3( to.x , 0f , to.z ).normalized ) * ( 2.6f * Wave( t * .21f , o.luck * 3f ) ); want.y = down + .5f * Wave( t * .5f , o.luck );
            Vector3 soon = o.pos + b.v * 3f; float hill = Mathf.Max( ground , Ground( soon.x , soon.z ) ) + 11f; if ( o.pos.y < hill ) { want.y = Mathf.Max( want.y , Mathf.Min( 4f , ( hill - o.pos.y ) * .5f + 1f ) ); }
            flaps = want.y > .3f; if ( b.t > 240f ) b.at = null;
        }
        else {
            // round and round. In the middle of it the air is faster , at the edge it trembles
            float k = u.At( o.pos ) , up1 = Mathf.Lerp( -1.1f , Mathf.Max( .6f , u.rises * .22f ) , k ); want = round * speed + out1 * Mathf.Clamp( ( R - d ) * .5f , -speed , speed * .7f ); want.y = up1 + .35f * Wave( t * 1.1f , o.luck ); if ( d > R * 2.5f ) want = -out1 * speed + round * speed * .4f + Vector3.up * -.5f;
            if ( o.pos.y < ground + 9f ) { want.y = 2.5f; flaps = true; }
            bool top = high > u.height * ( .84f + .14f * o.luck );
            if ( b.goes > 0f && ( b.goes -= dt ) <= 0f && b.with != null ) Off( b , b.with );
            else if ( top || b.t > b.bored && high > u.height * .45f ) Leaves( b , top );
        }
        Vector3 pull = Vector3.ClampMagnitude( ( want - b.v ) * 1.6f , 7f ); b.pull = Vector3.Lerp( b.pull , pull , 1f - Mathf.Exp( -dt * 4f ) ); b.v += b.pull * dt; o.pos += b.v * dt; o.vel = b.v;
        Vector3 fwd = b.v.normalized , lean = b.pull - fwd * Vector3.Dot( b.pull , fwd ); lean.y *= .3f; o.fwd = Vector3.Slerp( o.fwd , fwd , dt * 6f ).normalized; o.up = Vector3.Slerp( o.up , ( Vector3.up * 9.8f + lean * 1.25f + Vector3.Cross( Vector3.up , fwd ) * .5f * Wave( t * 1.3f , o.luck ) ).normalized , dt * 3f ).normalized;
        // now and then one or two slow beats
        float beat = flaps ? .8f : Mathf.Clamp01( ( Wave( t * .27f , o.luck * 9f ) - .72f ) * 7f ); o.beat = Mathf.Lerp( o.beat , .04f + .8f * beat , dt * 3f ); o.phase += dt * 1.05f; o.look = Mathf.Lerp( o.look , .8f * Mathf.Clamp( Wave( t * .4f , o.luck * 5f ) * 1.7f , -1f , 1f ) , dt * 3f ); o.shut = Mathf.Lerp( o.shut , b.glides ? .16f : 0f , dt );
    }
    // everybody in one of them goes round the same way
    float Turns( Updraft u , Soars me ) { foreach ( Soars s in birds ) if ( s != me && s.at == u && !s.glides ) return s.turn; return Next() < .5f ? -1f : 1f; }

    void Leaves( Soars b , bool top )
    {
        Updraft to = null; float best = 0f;
        if ( Next() < restless ) foreach ( Updraft u in known ) {
            // could it get there without a beat , and is it worth it: rather one with nobody in it
            if ( u == b.at ) continue; Vector3 d = u.transform.position - b.o.pos; float down = -d.y - u.height * .12f; d.y = 0f; int there = 0; foreach ( Soars s in birds ) if ( s.at == u ) there++;
            float k = ( .4f + Next() ) / ( 1f + .25f * there ) / ( 1f + d.magnitude / 400f ) * ( down * 5f > d.magnitude ? 1f : .5f ); if ( k > best ) { best = k; to = u; }
        }
        if ( to == null ) { b.bored = b.t + 15f + 40f * Next(); if ( top ) { b.glides = true; b.t = 0f; b.o.fwd = b.o.fwd; Round( b ); } return; }
        Updraft from = b.at; Off( b , to );
        foreach ( Soars s in birds ) if ( s != b && s.at == from && !s.glides && s.goes <= 0f && Next() < together ) { s.goes = .8f + 7f * Next(); s.with = to; }
    }
    void Off( Soars b , Updraft to ) { b.at = to; b.glides = true; b.t = 0f; b.goes = -1f; b.with = null; }
    // nowhere else to go: wide out , down , and in again at the bottom
    void Round( Soars b ) { b.wide = .62f + .55f * Next(); }

    public int Between { get { int n = 0; foreach ( Soars s in birds ) if ( s.glides ) n++; return n; } }

    void OnDrawGizmosSelected() { Gizmos.color = new Color( .3f , .8f , 1f ); foreach ( Updraft u in Updraft.All ) if ( ( u.transform.position - transform.position ).magnitude < goesAsFarAs ) Gizmos.DrawLine( transform.position , u.transform.position + Vector3.up * u.height * .5f ); }
}
}
