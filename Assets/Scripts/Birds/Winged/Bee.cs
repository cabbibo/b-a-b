using System.Collections.Generic;
using UnityEngine;

namespace LivingBirds
{
// Bees, two ways.
//
// Workers go between a hive and flowers: straight and fast when they know where they're going ( a beeline ), then
// side to side in front of the flower, closer and closer, legs down, and on. They walk round it, hum, and try the
// next one. Coming out of the hive they turn round and look back at it first, in arcs, to remember where it is.
//
// The swarm is a whole hive looking for a new home. It's a loose cloud where everyone flies fairly straight and
// turns back at the edge. The few that know the way streak through the top of it, over and over, and the cloud
// drifts after them. Then it pours itself onto a bough and hangs there like a drop of honey.

public enum BeeAct { Home , Leave , Line , Cast , Flower , Return , Queue , Cloud , Streak , Settle , Hang }

public class BeeFlower
{
    public Vector3 pos;
    public float   honey = 1f;
    public Bee     on;
}

public class BeeHive
{
    public Wilds   wild;
    public Vector3 door;
    public Vector3 face;
    public List<BeeFlower> flowers = new List<BeeFlower>();
    public List<Bee>       bees    = new List<Bee>();

    public void Settle( int many , uint seed )
    {
        for ( int i = 0; i < many; i++ ) {
            Bee b = new Bee( wild , door , seed + (uint)i * 3u );
            b.hive = this;
            b.Start();
            bees.Add( b );
            wild.all.Add( b );
        }
    }

    public void Step( float dt )
    {
        foreach ( BeeFlower f in flowers ) f.honey = Mathf.Min( 1f , f.honey + dt * .05f );
    }

    public BeeFlower Near( Vector3 p , float reach , Dice dice , BeeFlower not )
    {
        BeeFlower best = null;
        float     s    = 0f;
        for ( int i = 0; i < 14; i++ ) {
            BeeFlower f = flowers[(int)( dice.Next() * flowers.Count )];
            if ( f == not || f.on != null || f.honey < .3f ) continue;
            float d = ( f.pos - p ).magnitude;
            if ( d > reach ) continue;
            float q = f.honey / ( 2f + d );
            if ( q > s ) { s = q; best = f; }
        }
        return best;
    }
}

public class BeeSwarm
{
    public Wilds   wild;
    public Dice    dice;
    public Vector3 middle;
    public Vector3 go = new Vector3( 0f , 0f , 1f );       // which way it's heading
    public Vector3 drift;
    public List<Vector3> boughs = new List<Vector3>();     // where it can hang
    public List<AirWay>  ways   = new List<AirWay>();      // the way to each , where there are walls. Can be empty
    public int     to;                                     // the branch it's going to
    public int     at;                                     // the one it last hung from
    public bool    settling;
    public float   hangFor;
    public float   open;                                   // how blown apart it is, by you
    public List<Bee> bees = new List<Bee>();
    public float   long1 = 4.6f;                           // half its size: along, across, up
    public float   wide  = 3.1f;
    public float   tall  = 1.8f;
    float t;
    float best;                                            // how near it has got , and how long since it got nearer
    float stuck;

    public BeeSwarm( Wilds w , uint seed ) { wild = w; dice = new Dice( seed ); }

    public void Settle( int many , uint seed )
    {
        middle = boughs[0] + new Vector3( 0f , -1f , 0f );
        settling = true;
        hangFor  = 7f;
        for ( int i = 0; i < many; i++ ) {
            Bee b = new Bee( wild , middle , seed + (uint)i * 3u );
            b.swarm = this;
            b.place = ( i + .5f ) / many;
            b.act   = BeeAct.Hang;
            b.pos   = b.HangSpot();
            bees.Add( b );
            wild.all.Add( b );
        }
    }

    public Vector3 Bough() => boughs[at];

    public void Step( float dt )
    {
        t += dt;
        // you, coming through
        float want = 0f;
        if ( wild.youAreHere ) {
            float d = ( wild.you - middle ).magnitude;
            want = Mathf.Clamp01( 1.4f - d / 6f ) * Mathf.Clamp01( wild.yourVelocity.magnitude / 9f );
            if ( settling && d < 3.2f && wild.yourVelocity.magnitude > 8f ) hangFor = 0f;
        }
        open += ( want - open ) * Vec.Ease( want > open ? 7f : .9f , dt );

        if ( settling ) {
            Vector3 b = Bough() + new Vector3( 0f , -1.2f , 0f );
            middle += ( b - middle ) * Vec.Ease( .9f , dt );
            drift   = drift * Mathf.Exp( -dt );
            hangFor -= dt;
            if ( hangFor < 0f ) {
                settling = false;
                t  = 0f;
                best = 1e9f;
                to = ( to + 1 + (int)( dice.Next() * ( boughs.Count - 1f ) ) ) % boughs.Count;
            }
            return;
        }
        // first it just goes up and boils, then it moves off, slowly at first
        Vector3 goal = t < 4f ? Bough() + new Vector3( 0f , 1.2f , 0f ) : boughs[to] + new Vector3( 0f , -.6f , 0f );
        Vector3 way  = goal - middle;
        float   l    = way.magnitude;
        // round the walls , not at them
        float   left = l;
        bool    knows = false;
        if ( t >= 4f && to < ways.Count && l > 3f ) {
            Vector3 p = ways[to].Next( middle , 9f );
            if ( ( p - middle ).sqrMagnitude > .5f ) { way = p - middle; left = ways[to].Left( middle ); knows = true; }
        }
        // no nearer for a while: somewhere else will do
        if ( left < best - .5f ) { best = left; stuck = 0f; }
        else if ( t > 5f ) stuck += dt;
        if ( stuck > 12f ) { stuck = 0f; best = 1e9f; to = ( to + 1 ) % boughs.Count; }
        Vector3 flat = Vec.Unit( Vec.Flat( way ) , go );
        go = Vec.Unit( go + ( flat - go ) * Vec.Ease( 1.2f , dt ) , flat );
        float   v    = Mathf.Min( 3.6f , Mathf.Max( 0f , t - 3f ) * .7f ) * Mathf.Clamp01( l / 6f );
        Vector3 d1   = Vec.Unit( way , go );
        // over things, not through them
        float   ahead = wild.Clear( middle , d1 , 1.6f , 8f );
        if ( !knows && ahead < 7f && l > 5f ) d1 = Vec.Unit( d1 * .35f + wild.Away( middle ) * .8f + Vec.up * .8f , Vec.up );
        drift  += ( d1 * v - drift ) * Vec.Ease( 1.4f , dt );
        middle += drift * dt;
        float   low = Mathf.Max( wild.groundAt( middle.x , middle.z ) , wild.Sea( middle.x , middle.z ) ) + 2.4f;
        if ( middle.y < low ) middle.y = low;
        if ( l < 2.4f && t > 5f ) { settling = true; at = to; hangFor = dice.Range( 14f , 24f ); }
    }
}

public class Bee : Winged
{
    public BeeAct    act = BeeAct.Home;
    public BeeHive   hive;
    public BeeSwarm  swarm;
    public BeeFlower flower;
    public float     place;                     // 0..1, where in the hanging drop

    float   stay;
    int     sips;
    float   load;
    float   castSide;
    Vector3 out1;
    float   walk;
    float   turnIn;
    Vector3 wantDir = new Vector3( 1f , 0f , 0f );
    bool    knows;                              // one of the few that know the way
    float   legs;

    public Bee( Wilds w , Vector3 at , uint seed ) : base( w , at , seed )
    {
        span   = .36f;
        speed  = 6.4f + 1.6f * luck;
        fat    = .22f;
        grip   = 7f;
        strong = 60f;
        nerve  = 3f;
        catchRadius = 1.1f;
        knows  = dice.Next() < .07f;
        beat   = 1f;
        out1   = Vec.Unit( new Vector3( dice.Range( -1f , 1f ) , dice.Range( -.4f , .4f ) , dice.Range( -1f , 1f ) ) , fwd );
        wantDir = out1;
    }

    void Go( BeeAct a ) { act = a; clock = 0f; }

    public void Start() { act = BeeAct.Home; stay = dice.Range( 0f , 14f ); pos = hive.door - hive.face * .3f; }

    public override bool Hidden() => act == BeeAct.Home && clock > .3f;

    public override string Says()
    {
        if ( act == BeeAct.Home )   return "In the hive.";
        if ( act == BeeAct.Leave )  return "Looking back, to remember the door.";
        if ( act == BeeAct.Line )   return "Off to the flowers.";
        if ( act == BeeAct.Cast )   return "Side to side, closer and closer.";
        if ( act == BeeAct.Flower ) return "On a flower.";
        if ( act == BeeAct.Return ) return "Going home full.";
        if ( act == BeeAct.Queue )  return "Waiting for the door.";
        if ( act == BeeAct.Hang )   return "Hanging on to each other.";
        if ( act == BeeAct.Settle ) return "Coming in to hang.";
        return act == BeeAct.Streak ? "This one knows the way." : "Milling about in the cloud.";
    }

    public override void Step( float dt )
    {
        clock += dt;
        NoticeYou( dt );
        if ( swarm != null ) { DoSwarm( dt ); return; }
        if      ( act == BeeAct.Home )   DoHome( dt );
        else if ( act == BeeAct.Leave )  DoLeave( dt );
        else if ( act == BeeAct.Cast )   DoCast( dt );
        else if ( act == BeeAct.Flower ) DoFlower( dt );
        else if ( act == BeeAct.Queue )  DoQueue( dt );
        else                             DoLine( dt );
    }

    // A bee can face one way and go another, so the body is told where to look by itself.
    void Buzz( Vector3 face , float dt , float hang )
    {
        Vector3 f = Vec.Unit( Vec.Flat( face ) , Vec.Unit( Vec.Flat( fwd ) , new Vector3( 0f , 0f , 1f ) ) );
        // slow bees fly head up, tail down
        float   s = Mathf.Clamp01( vel.magnitude / speed );
        float   a = .75f * ( 1f - s ) + .1f;
        Frame( f * Mathf.Cos( a ) + Vec.up * Mathf.Sin( a ) , Vec.Unit( Vec.up * Mathf.Cos( a ) - f * Mathf.Sin( a ) + pull * .035f , up ) , dt , 12f , 10f );
        phase += dt * 11f;
        beat  += ( 1f - beat ) * Vec.Ease( 20f , dt );
        legs  += ( hang - legs ) * Vec.Ease( 7f , dt );
        pose   = legs;
        foldL += -foldL * Vec.Ease( 20f , dt );
        foldR += -foldR * Vec.Ease( 20f , dt );
    }

    // ── Workers ──────────────────────────────────────────────────────────────────────────────────
    void DoHome( float dt )
    {
        vel = new Vector3( 0f , 0f , 0f );
        size += ( 0f - size ) * Vec.Ease( 9f , dt );
        if ( wild.dusk > .5f ) return;
        stay -= dt;
        if ( stay > 0f ) return;
        pos  = hive.door + hive.face * .1f;
        fwd  = hive.face;
        load = 0f;
        castSide = dice.Next() < .5f ? -1f : 1f;
        if ( dice.Next() < .45f ) Go( BeeAct.Leave );
        else { flower = hive.Near( pos , 60f , dice , null ); Go( flower == null ? BeeAct.Leave : BeeAct.Line ); }
    }

    // Backwards out of the door, facing it, in arcs that get wider.
    void DoLeave( float dt )
    {
        size += ( 1f - size ) * Vec.Ease( 12f , dt );
        float   r = .7f + clock * 1.1f;
        float   a = Mathf.Sin( clock * 3.1f ) * .95f * castSide;
        Vector3 s = Vec.Cross( Vec.up , hive.face );
        Vector3 q = hive.door + ( hive.face * Mathf.Cos( a ) + s * Mathf.Sin( a ) ) * r + new Vector3( 0f , .15f + clock * .28f , 0f );
        Move( ( q - pos ) * 6f , dt , 1.4f );
        Buzz( hive.door - pos , dt , .4f );
        if ( clock < 3.2f ) return;
        flower = hive.Near( pos , 60f , dice , null );
        Go( BeeAct.Line );
    }

    void DoLine( float dt )
    {
        size += ( 1f - size ) * Vec.Ease( 12f , dt );
        bool    home = act == BeeAct.Return;
        if ( !home && flower == null ) { flower = hive.Near( pos , 60f , dice , null ); if ( flower == null ) { Go( BeeAct.Return ); return; } }
        Vector3 goal = home ? hive.door + hive.face * 1.3f + new Vector3( 0f , .1f , 0f ) : flower.pos + new Vector3( 0f , .5f , 0f );
        Vector3 d    = goal - pos;
        float   l    = d.magnitude;
        if ( l < ( home ? .9f : 1.5f ) ) {
            Go( home ? BeeAct.Queue : BeeAct.Cast );
            stay = dice.Range( .2f , 1.8f );
            castSide = dice.Next() < .5f ? -1f : 1f;
            return;
        }
        // over the top of things on a long trip
        float   high = Mathf.Min( 2.2f , l * .22f );
        Vector3 to   = Vec.Unit( d + new Vector3( 0f , high * 1.3f , 0f ) , fwd ) * ( speed * ( home ? .92f : 1.1f ) * Vec.Lerp( .35f , 1f , l / 4f ) );
        to += Vec.Cross( Vec.up , Vec.Unit( d , fwd ) ) * ( Mathf.Sin( wild.time * 7f + luck * 40f ) * .9f );
        to.y += Mathf.Sin( wild.time * 9f + luck * 60f ) * .5f;
        to = Shy( to );
        Move( Around( to , dt , .5f ) , dt , 1f );
        Buzz( vel , dt , load * .5f );
    }

    Vector3 Shy( Vector3 to )
    {
        if ( fear < .3f || !wild.youAreHere || distance > 5f ) return to;
        return to + Vec.Unit( pos - wild.you , Vec.up ) * ( speed * 1.6f );
    }

    // In front of the flower, swinging side to side, each swing smaller.
    void DoCast( float dt )
    {
        if ( flower == null || ( flower.on != null && flower.on != this ) ) { flower = hive.Near( pos , 9f , dice , flower ); if ( flower == null ) Go( BeeAct.Return ); else Go( BeeAct.Line ); return; }
        float   T = 1.5f;
        float   k = Mathf.Min( 1f , clock / T );
        Vector3 d = Vec.Unit( Vec.Flat( flower.pos - pos ) , fwd );
        Vector3 s = Vec.Cross( Vec.up , d );
        float   r = Vec.Lerp( .95f , 0f , k );
        Vector3 q = flower.pos - d * r + s * ( Mathf.Sin( clock * 8.5f ) * .55f * ( 1f - k ) * castSide ) + new Vector3( 0f , .12f + .45f * ( 1f - k ) * ( 1f - k ) , 0f );
        Move( ( q - pos ) * 7f , dt , 1.5f );
        Buzz( flower.pos - pos , dt , .3f + .7f * k );
        if ( fear > .5f ) { Go( BeeAct.Line ); flower = null; return; }
        if ( k >= 1f && ( flower.pos - pos ).magnitude < .35f ) { flower.on = this; Go( BeeAct.Flower ); stay = dice.Range( 1.6f , 4.8f ); walk = dice.Next() * 6.28f; sips++; }
        else if ( clock > 3.5f ) { flower = null; Go( BeeAct.Line ); }
    }

    // Walking round it, tail pumping, and a hum that shakes the whole bee now and then.
    void DoFlower( float dt )
    {
        walk += dt * ( 1.1f + Mathf.Sin( wild.time * 2.3f + luck * 20f ) ) * castSide;
        Vector3 o = new Vector3( Mathf.Sin( walk ) , 0f , Mathf.Cos( walk ) );
        Vector3 t = new Vector3( Mathf.Cos( walk ) , 0f , -Mathf.Sin( walk ) ) * castSide;
        float   hum = Vec.Smooth( .6f , .9f , Mathf.Sin( wild.time * 1.9f + luck * 50f ) );
        Vector3 q = flower.pos + o * .13f + new Vector3( 0f , .07f , 0f );
        pos += ( q - pos ) * Vec.Ease( 12f , dt );
        vel  = new Vector3( 0f , 0f , 0f );
        Frame( Vec.Unit( t - o * .5f + new Vector3( 0f , -.25f + .1f * Mathf.Sin( wild.time * 6f ) , 0f ) , fwd ) , Vec.Unit( Vec.up + o * .25f , Vec.up ) , dt , 9f , 9f );
        beat  += ( hum * .35f - beat ) * Vec.Ease( 14f , dt );
        phase += dt * 11f;
        foldL += ( .85f - foldL ) * Vec.Ease( 12f , dt );
        foldR += ( .85f - foldR ) * Vec.Ease( 12f , dt );
        legs  += ( .6f - legs ) * Vec.Ease( 9f , dt );
        pose   = legs;
        flower.honey = Mathf.Max( 0f , flower.honey - dt * .3f );
        stay -= dt;
        bool off = fear > .4f;
        if ( stay > 0f && !off && flower.honey > .05f ) return;
        load = Mathf.Min( 1f , load + .3f );
        BeeFlower was = flower;
        flower.on = null;
        vel    = new Vector3( 0f , 1.6f , 0f ) - fwd * 1.2f;        // backwards off it
        flower = load > .85f || off ? null : hive.Near( pos , 8f , dice , was );
        Go( flower == null ? BeeAct.Return : BeeAct.Line );
    }

    void DoQueue( float dt )
    {
        Vector3 s = Vec.Cross( Vec.up , hive.face );
        Vector3 q = hive.door + hive.face * ( .75f + .3f * luck ) + s * ( Mathf.Sin( wild.time * 2.7f + luck * 30f ) * .3f ) + new Vector3( 0f , Mathf.Sin( wild.time * 3.9f + luck * 9f ) * .14f , 0f );
        if ( clock > stay ) q = hive.door - hive.face * .15f;
        Move( ( q - pos ) * ( clock > stay ? 5f : 6f ) , dt , 1.4f );
        Buzz( hive.door - pos , dt , .8f );
        if ( clock > stay && ( hive.door - pos ).magnitude < .3f ) { Go( BeeAct.Home ); stay = dice.Range( 2f , 9f ); sips = 0; }
        else if ( clock > stay + 4f ) { Go( BeeAct.Home ); stay = 2f; }
    }

    // ── The swarm ────────────────────────────────────────────────────────────────────────────────

    // A drop of bees: narrow where it holds the bough, fat near the bottom.
    public Vector3 HangSpot()
    {
        float y = place;
        float r = ( .1f + .5f * Mathf.Sqrt( y ) * ( 1f - y * y * y ) ) * 1.05f;
        float a = luck * 6.283f * 7f + wild.time * .04f * ( luck - .5f );
        return swarm.Bough() + new Vector3( Mathf.Sin( a ) * r , -.05f - 2f * y , Mathf.Cos( a ) * r );
    }

    void DoSwarm( float dt )
    {
        Vector3 v = wild.yourVelocity;
        float   ys = v.magnitude;

        if ( act == BeeAct.Hang ) {
            Vector3 q = HangSpot();
            float   shake = swarm.open;
            pos += ( q - pos ) * Vec.Ease( 10f , dt );
            pos += new Vector3( Mathf.Sin( wild.time * 23f + luck * 99f ) , 0f , Mathf.Cos( wild.time * 19f + luck * 77f ) ) * ( .012f + .06f * shake );
            vel  = new Vector3( 0f , 0f , 0f );
            Vector3 o = Vec.Unit( Vec.Flat( q - swarm.Bough() ) , fwd );
            Frame( Vec.Unit( Vec.up + Vec.Cross( Vec.up , o ) * ( Mathf.Sin( wild.time * .7f + luck * 40f ) * .9f ) , Vec.up ) , o , dt , 5f , 9f );
            // shivers run down the drop
            float wave = Vec.Smooth( .75f , 1f , Mathf.Sin( wild.time * 3f - place * 7f ) );
            foldL += ( .92f - .45f * wave - foldL ) * Vec.Ease( 16f , dt );
            foldR += ( .92f - .45f * wave - foldR ) * Vec.Ease( 16f , dt );
            beat  += -beat * Vec.Ease( 9f , dt );
            legs   = .7f;
            pose   = legs;
            // off from the bottom up
            if ( !swarm.settling && clock > 1f && dice.Next() < dt * ( .3f + 4f * Mathf.Max( 0f , place - .6f ) + clock * .02f + 5f * swarm.open ) ) {
                Go( BeeAct.Cloud );
                vel = o * 2.5f + new Vector3( 0f , -.6f , 0f );
                wantDir = o;
            }
            if ( swarm.settling ) clock = 0f;
            return;
        }

        Vector3 c  = pos - swarm.middle;
        Vector3 rt = Vec.Cross( Vec.up , swarm.go );
        float   la = Vector3.Dot( c , swarm.go );
        float   lr = Vector3.Dot( c , rt );
        float   grow = 1f + swarm.open * 1.2f;
        float   e  = la * la / ( swarm.long1 * swarm.long1 * grow ) + lr * lr / ( swarm.wide * swarm.wide * grow ) + c.y * c.y / ( swarm.tall * swarm.tall * grow );
        Vector3 to;

        if ( swarm.settling && act != BeeAct.Settle && dice.Next() < dt * ( .25f + clock * .03f ) ) Go( BeeAct.Settle );
        if ( !swarm.settling && act == BeeAct.Settle ) Go( BeeAct.Cloud );

        if ( act == BeeAct.Settle ) {
            Vector3 q = HangSpot();
            Vector3 d = q - pos;
            float   l = d.magnitude;
            to = Vec.Unit( d , fwd ) * Mathf.Min( speed , .8f + l * 2.4f ) + Vec.Cross( Vec.up , Vec.Unit( d , fwd ) ) * ( Mathf.Sin( wild.time * 6f + luck * 30f ) * Mathf.Min( 1.6f , l * .6f ) );
            if ( l < .22f ) { Go( BeeAct.Hang ); return; }
        } else if ( act == BeeAct.Streak ) {
            // straight through the top of the cloud, fast. Out of the front, they drop and come back slowly underneath
            to = swarm.go * 12f + rt * ( -lr * .5f ) + new Vector3( 0f , ( swarm.tall * .55f - c.y ) * 2f , 0f );
            if ( la > swarm.long1 * 1.15f ) { Go( BeeAct.Cloud ); wantDir = Vec.Unit( swarm.go * -1f + new Vector3( 0f , -.5f , 0f ) , wantDir ); turnIn = 2f; }
        } else {
            // everybody else: a line across the cloud, and round again at the edge
            turnIn -= dt;
            if ( e > 1f && turnIn < 1.2f ) {
                Vector3 inn = Vec.Unit( c * -1f , fwd );
                wantDir = Vec.Unit( inn + new Vector3( dice.Range( -1f , 1f ) , dice.Range( -.6f , .6f ) , dice.Range( -1f , 1f ) ) * .8f , inn );
                turnIn  = 1.6f + dice.Next();
            } else if ( turnIn < 0f ) {
                wantDir = Vec.Unit( wantDir + new Vector3( dice.Range( -1f , 1f ) , dice.Range( -.5f , .5f ) , dice.Range( -1f , 1f ) ) * .7f , wantDir );
                turnIn  = dice.Range( .5f , 1.6f );
            }
            to = wantDir * ( speed * ( .55f + .35f * luck ) ) + swarm.drift;
            if ( e > 1.6f ) to += c * ( -1.5f * Mathf.Min( 1f , 5f / c.magnitude ) );
            to.y += Mathf.Sin( wild.time * 6f + luck * 70f ) * .7f;
            if ( knows && !swarm.settling && la < swarm.long1 * -.2f && dice.Next() < dt * 1.4f ) Go( BeeAct.Streak );
        }

        // you: they open round you like smoke, get dragged along a little, and shut behind you
        if ( wild.youAreHere && distance < 5f ) {
            float   near = 1f - distance / 5f;
            Vector3 away = Vec.Unit( pos - wild.you , Vec.up );
            Vector3 dirn = Vec.Unit( v , fwd );
            Vector3 side = Vec.Unit( away - dirn * Vector3.Dot( away , dirn ) , away );
            to += ( side * 1.1f + dirn * .35f ) * ( near * Mathf.Min( 22f , 3f + ys ) );
        }
        Move( Around( to , dt , .35f ) , dt , act == BeeAct.Streak ? .7f : .8f );
        Buzz( vel , dt , act == BeeAct.Settle ? .8f : .15f );
    }
}
}
