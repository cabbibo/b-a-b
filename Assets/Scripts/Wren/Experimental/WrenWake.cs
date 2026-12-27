using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WrenUtils;

/*

    WAKE ( experimental ) : draw a tunnel of air behind you , then you or a friend can fly back through it , either way.

    Every bird has one of these and lays its own , on everyone's computer. All that's sent is one number ( "I'm drawing" , on
    a channel the bird already had spare , WrenInput.fDebug ) , everyone fills in the path from where they see that bird go.
    So it's the same shape for everyone give or take a little lag , and anyone who joins later won't have the old ones.

    Friends need wake switched on too , to see it and to be carried by it.

*/
public class WrenWake : MonoBehaviour
{
    public Wren wren;

    [Header( "Drawing it" )]
    [Tooltip( "Stops by itself after this long ( seconds )" )]
    public float drawFor = 6;

    [Tooltip( "How long it stays in the air ( seconds )" )]
    public float lasts = 25;

    [Tooltip( "How wide the tunnel is ( radius , meters )" )]
    public float radius = 7;

    [Tooltip( "How often it puts a point down ( meters )" )]
    public float spacing = 3;

    [Header( "Flying through it" )]
    [Tooltip( "How hard it pushes you along" )]
    public float push = 14;

    [Tooltip( "It stops pushing at this many times your normal top speed" )]
    public float topSpeed = 1.6f;

    [Tooltip( "How strongly it bends you along its path" )]
    public float hold = 3;

    [Tooltip( "How much steering loosens its hold , so you can always get out ( 1 = all of it )" )]
    [Range( 0 , 1 )] public float steerOut = .7f;

    [Tooltip( "Your own only catches you once it's this old ( seconds ) , so you aren't pulled along by what you're drawing" )]
    public float settle = 1;

    [Header( "Look" )]
    public Material material; // empty = Experimental/Wake
    [Tooltip( "Empty = the boost sound , quieter" )]
    public AudioClip enterClip;

    [System.NonSerialized] public bool drawing;

    public struct Point
    {
        public Vector3 position;
        public Vector3 direction;
        public Vector3 up;
        public float   born;
        public float   along;  // meters since this wake started
        public bool    starts; // not joined to the one before
    }

    // oldest first
    [System.NonSerialized] public readonly List<Point> points = new();

    const int MaxPoints = 512;
    const int Strands   = 7;

    float         startedAt;
    bool          wasDrawing;
    bool          inAWake; // ( local bird ) for the sound
    ComputeBuffer buffer;
    float[]       data;
    MaterialPropertyBlock mpb;


    public void Toggle()
    {
        drawing = !drawing;
        startedAt = Time.time;
    }


    void Update()
    {
        if ( wren == null || wren.state == null || God.wren == null ) return;

        if ( !God.wrenCanDo.wake ) {
            Clear();
            return;
        }

        if ( wren.state.isLocal ) {
            if ( wren.physics.onGround || !wren.canMove || Time.time - startedAt > drawFor ) drawing = false;
            wren.input.fDebug = drawing ? 1 : 0;
        } else {
            drawing = wren.input.fDebug > .5f;
        }

        Lay();
        Forget();
        Draw();
    }


    void Lay()
    {
        if ( !drawing ) {
            wasDrawing = false;
            return;
        }

        Vector3 p = wren.transform.position;

        if ( !wasDrawing ) {
            Add( p , true );
            wasDrawing = true;
            return;
        }

        float moved = Vector3.Distance( points.Count > 0 ? points[points.Count - 1].position : p , p );

        // teleported ( rewind , a portal ) : start again from here , don't draw a line across the sky
        if ( points.Count == 0 || moved > Mathf.Max( 30 , spacing * 8 ) ) {
            Add( p , true );
        } else if ( moved > spacing ) {
            Add( p , false );
        }
    }


    void Add( Vector3 p , bool starts )
    {
        if ( points.Count >= MaxPoints ) points.RemoveAt( 0 );
        if ( points.Count == 0 ) starts = true;

        var point = new Point { position = p , born = Time.time , starts = starts , direction = wren.transform.forward };

        if ( !starts ) {
            int last = points.Count - 1;
            var before = points[last];
            Vector3 step = p - before.position;

            point.along = before.along + step.magnitude;
            point.direction = step.normalized;

            // the one before now knows where it's going , so the bend is shared between them
            before.direction = before.starts ? point.direction : ( before.direction + point.direction ).normalized;
            points[last] = before;
        }

        // carry the same way up along it , or the strands twist whenever the bird rolls
        Vector3 up = !starts ? points[points.Count - 1].up : wren.transform.up;
        point.up = Vector3.ProjectOnPlane( up , point.direction ).normalized;
        if ( point.up.sqrMagnitude < .5f ) point.up = Vector3.Cross( point.direction , wren.transform.right ).normalized;

        points.Add( point );
    }


    void Forget()
    {
        int old = 0;
        while ( old < points.Count && Time.time - points[old].born > lasts ) old++;

        if ( old > 0 ) {
            points.RemoveRange( 0 , old );
            if ( points.Count > 0 ) {
                var first = points[0];
                first.starts = true;
                points[0] = first;
            }
        }
    }


    // ------------------------------------------------------------------ flying through them

    // The local bird , each physics step , before its own forces : carried by whichever wake it's in , its own or a friend's.
    // mine = the local bird's , its settings are the ones used
    public static void CarryInWakes( Wren bird , WrenWake mine )
    {
        Vector3 p = bird.transform.position;
        float best = 0;
        Vector3 along = Vector3.zero;
        Vector3 center = p;
        float radius = 1;

        foreach ( var w in God.wrens ) {
            var wake = w != null && w.experiments != null ? w.experiments.wake : null;
            if ( wake == null || !wake.isActiveAndEnabled ) continue;

            float youngest = w == bird ? wake.settle : 0;

            if ( Nearest( wake.points , p , Time.time - youngest , out Vector3 c , out Vector3 d , out float distance ) ) {
                float strength = Strength( distance , wake.radius );
                if ( strength > best ) {
                    best = strength;
                    along = d;
                    center = c;
                    radius = wake.radius;
                }
            }
        }

        var rb = bird.physics.rb;
        Vector3 velocity = rb.velocity;
        float speed = velocity.magnitude;
        bool caught = false;

        if ( best > 0 && speed > 1 && !rb.isKinematic && !bird.physics.hovering &&
             !( bird.experiments.flip != null && bird.experiments.flip.flipping ) ) {

            var i = bird.input;
            float steering = Mathf.Clamp01( Mathf.Max( new Vector2( i.leftX , i.leftY ).magnitude , new Vector2( i.rightX , i.rightY ).magnitude ) );

            Vector3 carried = Carry( velocity , p , center , along , radius , best , mine.hold * ( 1 - steering * mine.steerOut ) ,
                Time.fixedDeltaTime , out float lined );

            if ( lined > 0 ) {
                rb.velocity = carried;

                if ( speed < bird.physics.maxSpeed * mine.topSpeed ) {
                    bird.physics.AddForce( carried.normalized * mine.push * best * lined );
                }

                caught = best * lined > .5f;
            }
        }

        if ( caught && !mine.inAWake ) {
            if ( mine.enterClip != null ) God.audio.Play( mine.enterClip );
            else God.audio.Play( God.sounds.boostClip , 1.2f , .35f );
        }

        mine.inAWake = caught;
    }


    // all of it inside the tunnel , gone half as far out again
    public static float Strength( float distance , float radius )
    {
        return 1 - Mathf.SmoothStep( 0 , 1 , Mathf.InverseLerp( radius , radius * 1.5f , distance ) );
    }


    // Bend the velocity along the path , whichever way along it we're already going , and in toward the middle. Speed stays the
    // same. Flying across it ( lined = 0 ) does nothing , so you're never snatched by one you're only passing.
    public static Vector3 Carry( Vector3 velocity , Vector3 p , Vector3 center , Vector3 along , float radius , float strength ,
        float hold , float dt , out float lined )
    {
        float speed = velocity.magnitude;
        float match = Vector3.Dot( velocity / speed , along );
        if ( match < 0 ) along = -along;

        lined = Mathf.InverseLerp( .3f , .7f , Mathf.Abs( match ) );
        if ( lined <= 0 ) return velocity;

        Vector3 inward = Vector3.ProjectOnPlane( center - p , along ) / radius;
        Vector3 want = ( along + Vector3.ClampMagnitude( inward , 1 ) * .6f ).normalized;

        float k = 1 - Mathf.Exp( -hold * strength * lined * dt );
        return Vector3.Slerp( velocity / speed , want , k ).normalized * speed;
    }


    public static bool Nearest( List<Point> points , Vector3 p , float bornBefore , out Vector3 center , out Vector3 direction ,
        out float distance )
    {
        center = direction = Vector3.zero;
        distance = float.MaxValue;
        bool found = false;

        for ( int i = 1; i < points.Count; i++ ) {
            if ( points[i].starts ) continue;
            if ( points[i].born > bornBefore ) break; // ( oldest first , so the rest are too new as well )

            Vector3 a = points[i - 1].position;
            Vector3 ab = points[i].position - a;
            float t = Mathf.Clamp01( Vector3.Dot( p - a , ab ) / Mathf.Max( ab.sqrMagnitude , .0001f ) );
            Vector3 c = a + ab * t;
            float d = Vector3.Distance( p , c );

            if ( d < distance ) {
                distance = d;
                center = c;
                direction = Vector3.Lerp( points[i - 1].direction , points[i].direction , t ).normalized;
                found = true;
            }
        }

        return found;
    }


    // ------------------------------------------------------------------ drawing them

    void Draw()
    {
        if ( points.Count < 2 ) return;

        if ( material == null ) {
            var shader = Resources.Load<Shader>( "Shaders/Experimental/Wake" );
            if ( shader == null ) return;
            material = new Material( shader );
        }

        if ( buffer == null ) {
            buffer = new ComputeBuffer( MaxPoints + 1 , 12 * sizeof(float) );
            data = new float[( MaxPoints + 1 ) * 12];
            mpb = new MaterialPropertyBlock();
        }

        // while it's being drawn it runs right up to the bird
        int count = points.Count;
        for ( int i = 0; i < count; i++ ) Write( i , points[i] );

        if ( drawing && wasDrawing ) {
            var last = points[count - 1];
            Vector3 p = wren.transform.position;
            float gap = Vector3.Distance( last.position , p );

            if ( gap > .05f && gap < Mathf.Max( 30 , spacing * 8 ) ) {
                last.position = p;
                last.along += gap;
                last.born = Time.time;
                last.starts = false;
                Write( count , last );
                count++;
            }
        }

        buffer.SetData( data , 0 , 0 , count * 12 );

        mpb.SetBuffer( "_Points" , buffer );
        mpb.SetFloat( "_Radius" , radius );
        mpb.SetFloat( "_Lasts" , lasts );
        mpb.SetFloat( "_Now" , Time.time );
        mpb.SetFloat( "_Hue" , wren.state.hue1 );

        Graphics.DrawProcedural( material , new Bounds( transform.position , Vector3.one * 50000 ) , MeshTopology.Triangles ,
            ( count - 1 ) * Strands * 6 , 1 , null , mpb , ShadowCastingMode.Off , false , 0 );
    }

    void Write( int i , Point p )
    {
        int o = i * 12;
        data[o + 0] = p.position.x;
        data[o + 1] = p.position.y;
        data[o + 2] = p.position.z;
        data[o + 3] = p.born;
        data[o + 4] = p.direction.x;
        data[o + 5] = p.direction.y;
        data[o + 6] = p.direction.z;
        data[o + 7] = p.along;
        data[o + 8] = p.up.x;
        data[o + 9] = p.up.y;
        data[o + 10] = p.up.z;
        data[o + 11] = p.starts ? 1 : 0;
    }


    void Clear()
    {
        points.Clear();
        drawing = wasDrawing = inAWake = false;
        if ( wren.state.isLocal ) wren.input.fDebug = 0;
    }

    void OnDisable()
    {
        points.Clear();
        drawing = wasDrawing = false;
        if ( buffer != null ) {
            buffer.Dispose();
            buffer = null;
        }
    }
}
