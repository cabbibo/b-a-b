using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/*
 *
 * ONE TAKE : everything needed to put the bird back exactly where it was, frame by frame.
 *
 * Recording is cheap on purpose. Nothing is rendered while you fly, the bird and the game
 * camera are just written down, a few hundred bytes a frame. All the expensive work (big
 * renders, many angles, encoding) happens later in the replay, where the clock is locked
 * and it does not matter how long each frame takes.
 *
 * What is NOT in here : the GPU feather simulation and the trails. Those carry their own
 * state from frame to frame on the graphics card, so the replay drives the bones and lets
 * the feathers follow them again. They will look right, they will not be identical.
 *
 */
[Serializable]
public class CaptureFrame
{
    public float time; // seconds of game time since the take started

    public Vector3    position;
    public Quaternion rotation;

    public Vector3 velocity;       // physics.vel
    public Vector3 lerpedVelocity; // wren.lerpedVelocity
    public Vector3 lerpedForward;  // wren.lerpedForward
    public float   scale;          // wren._ScaleMultiplier

    public Vector3    camPosition;
    public Quaternion camRotation;
    public float      camFov;

    public bool    onGround;
    public float   lockedValue;
    public float   lockAge; // Time.time - _LockStartTime, so it survives a different clock in the replay
    public float   explosionValue;
    public Vector3 explosionVector;
    public Vector3 featherVelocity;

    public int leftTrail;
    public int rightTrail;

    public Vector3[] pose = new Vector3[PoseUtil.Count];
}


public class CaptureTake
{
    public string name  = "Take";
    public string scene = "";
    public List<CaptureFrame> frames = new List<CaptureFrame>();

    // the game camera path, smoothed, cached for whatever smoothing was last asked for
    [NonSerialized] Vector3[]    smoothCamPos;
    [NonSerialized] Quaternion[] smoothCamRot;
    [NonSerialized] float        smoothedFor = -1f;

    public float StartTime => frames.Count > 0 ? frames[0].time : 0f;
    public float EndTime   => frames.Count > 0 ? frames[frames.Count - 1].time : 0f;
    public float Duration  => EndTime - StartTime;


    // the frame index at or just before t
    public int IndexAt( float t )
    {
        int lo = 0;
        int hi = frames.Count - 1;

        if ( hi < 0 ) {
            return 0;
        }

        if ( t <= frames[0].time ) {
            return 0;
        }

        if ( t >= frames[hi].time ) {
            return hi;
        }

        while ( hi - lo > 1 ) {
            int mid = ( lo + hi ) / 2;

            if ( frames[mid].time <= t ) {
                lo = mid;
            } else {
                hi = mid;
            }
        }

        return lo;
    }


    /*
     * In between two recorded frames. The replay usually runs at a different rate from
     * the one you flew at (slow motion, or a steady 60 where the game was wobbling around
     * 45), so almost every replay frame falls between two recorded ones.
     */
    public void Sample( float t , CaptureFrame into , float smoothCamera )
    {
        if ( frames.Count == 0 ) {
            return;
        }

        int   a = IndexAt( t );
        int   b = Mathf.Min( a + 1 , frames.Count - 1 );
        float span = frames[b].time - frames[a].time;
        float k    = span > 0.00001f ? Mathf.Clamp01( ( t - frames[a].time ) / span ) : 0f;

        CaptureFrame A = frames[a];
        CaptureFrame B = frames[b];
        CaptureFrame near = k < .5f ? A : B;

        into.time           = t;
        into.position       = Vector3.Lerp( A.position , B.position , k );
        into.rotation       = Quaternion.Slerp( A.rotation , B.rotation , k );
        into.velocity       = Vector3.Lerp( A.velocity , B.velocity , k );
        into.lerpedVelocity = Vector3.Lerp( A.lerpedVelocity , B.lerpedVelocity , k );
        into.lerpedForward  = Vector3.Lerp( A.lerpedForward , B.lerpedForward , k );
        into.scale          = Mathf.Lerp( A.scale , B.scale , k );

        if ( smoothCamera > 0f ) {
            Smooth( smoothCamera );
            into.camPosition = Vector3.Lerp( smoothCamPos[a] , smoothCamPos[b] , k );
            into.camRotation = Quaternion.Slerp( smoothCamRot[a] , smoothCamRot[b] , k );
        } else {
            into.camPosition = Vector3.Lerp( A.camPosition , B.camPosition , k );
            into.camRotation = Quaternion.Slerp( A.camRotation , B.camRotation , k );
        }

        into.camFov = Mathf.Lerp( A.camFov , B.camFov , k );

        into.onGround        = near.onGround;
        into.lockedValue     = Mathf.Lerp( A.lockedValue , B.lockedValue , k );
        into.lockAge         = Mathf.Lerp( A.lockAge , B.lockAge , k );
        into.explosionValue  = Mathf.Lerp( A.explosionValue , B.explosionValue , k );
        into.explosionVector = Vector3.Lerp( A.explosionVector , B.explosionVector , k );
        into.featherVelocity = Vector3.Lerp( A.featherVelocity , B.featherVelocity , k );
        into.leftTrail       = near.leftTrail;
        into.rightTrail      = near.rightTrail;

        if ( into.pose == null || into.pose.Length != PoseUtil.Count ) {
            into.pose = new Vector3[PoseUtil.Count];
        }

        for ( int i = 0; i < PoseUtil.Count; i++ ) {
            into.pose[i] = Vector3.Lerp( A.pose[i] , B.pose[i] , k );
        }
    }


    // where the bird will be at time t, for the flyby camera to set up ahead of it
    public Vector3 PositionAt( float t )
    {
        if ( frames.Count == 0 ) {
            return Vector3.zero;
        }

        int   a    = IndexAt( t );
        int   b    = Mathf.Min( a + 1 , frames.Count - 1 );
        float span = frames[b].time - frames[a].time;
        float k    = span > 0.00001f ? Mathf.Clamp01( ( t - frames[a].time ) / span ) : 0f;
        return Vector3.Lerp( frames[a].position , frames[b].position , k );
    }


    /*
     * The game camera is moved in FixedUpdate, so its recorded path has little steps in
     * it that you never notice at full speed and absolutely notice in slow motion. This
     * averages the path over a window of `seconds` either side.
     */
    void Smooth( float seconds )
    {
        if ( smoothCamPos != null && smoothCamPos.Length == frames.Count && Mathf.Approximately( smoothedFor , seconds ) ) {
            return;
        }

        int n = frames.Count;
        smoothCamPos = new Vector3[n];
        smoothCamRot = new Quaternion[n];
        smoothedFor  = seconds;

        int lo = 0;
        int hi = 0;

        for ( int i = 0; i < n; i++ ) {
            float t = frames[i].time;

            while ( lo < i && frames[lo].time < t - seconds ) lo++;
            while ( hi < n - 1 && frames[hi + 1].time <= t + seconds ) hi++;

            Vector3 p = Vector3.zero;
            Vector3 f = Vector3.zero;
            Vector3 u = Vector3.zero;

            for ( int j = lo; j <= hi; j++ ) {
                p += frames[j].camPosition;
                f += frames[j].camRotation * Vector3.forward;
                u += frames[j].camRotation * Vector3.up;
            }

            int count = hi - lo + 1;
            smoothCamPos[i] = p / count;
            smoothCamRot[i] = f.sqrMagnitude > .0001f ? Quaternion.LookRotation( f , u ) : frames[i].camRotation;
        }
    }


    public void InvalidateSmoothing()
    {
        smoothCamPos = null;
        smoothedFor  = -1f;
    }


    // ---------------------------------------------------------------- disk

    const int FileVersion = 1;

    public void Save( string path )
    {
        Directory.CreateDirectory( Path.GetDirectoryName( path ) );

        using ( var w = new BinaryWriter( File.Open( path , FileMode.Create ) ) ) {
            w.Write( "BABTAKE" );
            w.Write( FileVersion );
            w.Write( name ?? "" );
            w.Write( scene ?? "" );
            w.Write( PoseUtil.Count );
            w.Write( frames.Count );

            foreach ( var f in frames ) {
                w.Write( f.time );
                W( w , f.position );
                W( w , f.rotation );
                W( w , f.velocity );
                W( w , f.lerpedVelocity );
                W( w , f.lerpedForward );
                w.Write( f.scale );
                W( w , f.camPosition );
                W( w , f.camRotation );
                w.Write( f.camFov );
                w.Write( f.onGround );
                w.Write( f.lockedValue );
                w.Write( f.lockAge );
                w.Write( f.explosionValue );
                W( w , f.explosionVector );
                W( w , f.featherVelocity );
                w.Write( f.leftTrail );
                w.Write( f.rightTrail );

                for ( int i = 0; i < PoseUtil.Count; i++ ) {
                    W( w , f.pose[i] );
                }
            }
        }
    }


    public static CaptureTake Load( string path )
    {
        using ( var r = new BinaryReader( File.OpenRead( path ) ) ) {
            if ( r.ReadString() != "BABTAKE" ) {
                throw new Exception( "Not a capture take file: " + path );
            }

            r.ReadInt32(); // version

            var take = new CaptureTake();
            take.name  = r.ReadString();
            take.scene = r.ReadString();

            int poseCount = r.ReadInt32();
            int count     = r.ReadInt32();

            for ( int n = 0; n < count; n++ ) {
                var f = new CaptureFrame();
                f.time            = r.ReadSingle();
                f.position        = V( r );
                f.rotation        = Q( r );
                f.velocity        = V( r );
                f.lerpedVelocity  = V( r );
                f.lerpedForward   = V( r );
                f.scale           = r.ReadSingle();
                f.camPosition     = V( r );
                f.camRotation     = Q( r );
                f.camFov          = r.ReadSingle();
                f.onGround        = r.ReadBoolean();
                f.lockedValue     = r.ReadSingle();
                f.lockAge         = r.ReadSingle();
                f.explosionValue  = r.ReadSingle();
                f.explosionVector = V( r );
                f.featherVelocity = V( r );
                f.leftTrail       = r.ReadInt32();
                f.rightTrail      = r.ReadInt32();

                for ( int i = 0; i < poseCount; i++ ) {
                    Vector3 v = V( r );

                    if ( i < PoseUtil.Count ) {
                        f.pose[i] = v;
                    }
                }

                take.frames.Add( f );
            }

            return take;
        }
    }


    static void W( BinaryWriter w , Vector3 v )
    {
        w.Write( v.x ); w.Write( v.y ); w.Write( v.z );
    }

    static void W( BinaryWriter w , Quaternion q )
    {
        w.Write( q.x ); w.Write( q.y ); w.Write( q.z ); w.Write( q.w );
    }

    static Vector3 V( BinaryReader r )
    {
        return new Vector3( r.ReadSingle() , r.ReadSingle() , r.ReadSingle() );
    }

    static Quaternion Q( BinaryReader r )
    {
        return new Quaternion( r.ReadSingle() , r.ReadSingle() , r.ReadSingle() , r.ReadSingle() );
    }
}


// every euler in a Pose, in a fixed order, so a frame can carry the whole pose as one array
public static class PoseUtil
{
    public const int Count = 23;

    public static void Read( Pose p , Vector3[] into )
    {
        into[0]  = p.wingRot1_L;  into[1]  = p.wingRot2_L;  into[2]  = p.wingRot3_L;  into[3]  = p.wingRot4_L;
        into[4]  = p.wingRot1_R;  into[5]  = p.wingRot2_R;  into[6]  = p.wingRot3_R;  into[7]  = p.wingRot4_R;
        into[8]  = p.tailRot;     into[9]  = p.hipRot;      into[10] = p.spineRot;    into[11] = p.shoulderRot;
        into[12] = p.neckRot;     into[13] = p.headRot;
        into[14] = p.tailRot1;    into[15] = p.tailRot2;    into[16] = p.tailRot3;
        into[17] = p.legRot1_L;   into[18] = p.legRot2_L;   into[19] = p.legRot3_L;
        into[20] = p.legRot1_R;   into[21] = p.legRot2_R;   into[22] = p.legRot3_R;
    }

    public static void Write( Pose p , Vector3[] from )
    {
        p.wingRot1_L  = from[0];  p.wingRot2_L  = from[1];  p.wingRot3_L  = from[2];  p.wingRot4_L  = from[3];
        p.wingRot1_R  = from[4];  p.wingRot2_R  = from[5];  p.wingRot3_R  = from[6];  p.wingRot4_R  = from[7];
        p.tailRot     = from[8];  p.hipRot      = from[9];  p.spineRot    = from[10]; p.shoulderRot = from[11];
        p.neckRot     = from[12]; p.headRot     = from[13];
        p.tailRot1    = from[14]; p.tailRot2    = from[15]; p.tailRot3    = from[16];
        p.legRot1_L   = from[17]; p.legRot2_L   = from[18]; p.legRot3_L   = from[19];
        p.legRot1_R   = from[20]; p.legRot2_R   = from[21]; p.legRot3_R   = from[22];
    }
}
