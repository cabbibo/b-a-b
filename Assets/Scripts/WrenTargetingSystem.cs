using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Normal.Realtime;
using WrenUtils;

/*

    TARGETING ( WrenCanDo > Targeting. City Ruins teaches it )

    Hold the button and a circle comes up , with a mark on every bird inside it. Aim with the stick on the other side : the
    bird the pointer's on fills up , and when it's full , let go of the button and you've got it. In the middle of the circle
    that's quick , near the edge you really have to hold it there ( TargetingAim ). Let go before anything's full and nothing
    changes.

    It stays targeted , however far you go or wherever you look , until you tap the button. Hold and aim at something else to
    swap. The only other way it goes is if the thing itself does.

    Anything that wants to know what's targeted :

        God.wren.experiments.targeting.Current           the thing ( null = nothing )
        God.wren.experiments.targeting.CurrentPosition   where to go / pull toward / look
        God.wren.experiments.targeting.CurrentVelocity   how fast it's going , and which way
        WrenTargetingSystem.OnLock / OnLetGo             the moment it changes

    What can be targeted : birds. The crystal birds closest to you ( CrystalTargets ) , every other player , and anything whose
    Targetable says it's a bird. With Birds Only off also what ping points at , God.targetableObjects and every Targetable.

    Once you've got one : Always Look keeps the view on it while you go past , and Help bends your flight toward it when
    you're close ( TargetingHelp ).

*/
[DefaultExecutionOrder( 60 )] // after the camera ( OverallCameraManager , 50 ) , the marks are drawn by where it is
public class WrenTargetingSystem : MonoBehaviour
{
    public Wren           wren;
    public WrenCameraWork cameraWork;

    public TargetingAim aim = new();

    public TargetingHelp help = new();

    [Header( "What you can pick" )]
    [Tooltip( "Only birds : crystal birds , other players , and a Targetable that says it's one. Off : everything ping points at too" )]
    public bool birdsOnly = true;

    [Tooltip( "Turn on if up on the stick should move the pointer down" )]
    public bool flipUpDown;

    [Tooltip( "Nothing closer than this can be picked ( meters ). What you've already got stays , however close" )]
    public float nearest = 15;

    [Tooltip( "Nothing further than this can be picked ( meters , 0 = however far )" )]
    public float furthest = 0;

    [Tooltip( "Held it a touch too long for a tap , but never aimed : still lets go , up to this long after the circle comes up ( seconds )" )]
    public float slowTap = .15f;

    public enum WhileAiming { Glide , KeepTurning }

    [Header( "How the bird flies while you aim" )]
    [Tooltip( "Glide : the aiming stick's wing copies the other one. With that thumb down on the D-pad , you glide straight on.\n" +
              "KeepTurning : both wings hold what the aiming stick was doing when you started" )]
    public WhileAiming whileAiming = WhileAiming.Glide;

    [Tooltip( "How long the wings take to change over , and to change back ( seconds )" )]
    public float changeOver = .2f;

    [Header( "Bullet time while you aim ( only your bird , aiming stays full speed )" )]
    [Tooltip( "How fast you go meanwhile , next to your real speed. 1 = none" )]
    [Range( .1f , 1f )] public float bulletTime = .6f;
    [Tooltip( "How long it takes to come in ( seconds )" )]
    public float bulletEaseIn = .25f;
    [Tooltip( "How long it takes to wear off ( seconds )" )]
    public float bulletEaseOut = .35f;

    public enum CameraHold { No , WhileItsAhead , Always }

    [Header( "Once you've got one" )]
    [Tooltip( "The view never leaves it : not when you go past , not when it's behind you. Off : Camera Hold and Free View Within decide" )]
    public bool alwaysLook = true;

    [Tooltip( "Always Look : the view never swings round faster than this , so going past isn't a whip ( degrees a second )" )]
    public float lookRoundSpeed = 220;

    [Tooltip( "Keep it in the middle of the view. WhileItsAhead lets go of the camera when you turn away from it , or you'd be flying blind" )]
    public CameraHold cameraHold = CameraHold.WhileItsAhead;

    [Tooltip( "The view comes free this close to it , or it'd whip round as you go past ( meters ). It's still targeted" )]
    public float freeViewWithin = 15;

    [Tooltip( "How loosely the camera follows it round. 0 : stays right on it ( snappy ) , 1 : drifts round to it , lagging behind as you turn" )]
    [Range( 0 , 1 )] public float cameraLooseness = 0;

    [Tooltip( "How far behind the bird the camera sits while it's on it , next to the usual distance. 1 = the usual , 2 = twice as far back" )]
    [Range( .3f , 4 )] public float distanceToBird = 1;

    [Tooltip( "Friends see a mark on what you've targeted" )]
    public bool   showFriends     = true;
    public string guidePrefabName = "TargetMark";

    [Header( "Look and sound" )]
    public Material material; // empty = Experimental/Targeting
    [Tooltip( "Empty = the menu select sound" )]
    public AudioClip hoverClip;
    [Tooltip( "Empty = the ping sound" )]
    public AudioClip lockClip;


    public static event Action<Transform> OnLock;
    public static event Action<Transform> OnLetGo;

    public Transform Current         => current;
    public Vector3   CurrentPosition => current != null ? current.TransformPoint( currentOffset ) : Vector3.zero;
    public Vector3   CurrentVelocity { get; private set; }

    // one's full : let go of the button now and you've got it
    public bool Ready => aiming && aim.pick != 0;

    // the pointer's on this one , or has been
    public bool Holding( Transform thing ) => aiming && thing != null && aim.Held( thing.GetInstanceID() ) > 0;

    [NonSerialized] public bool aiming;


    // a thing you could target
    class Mark
    {
        public Transform thing;
        public Vector3   offset;
        public Color     color;
        public Vector2   at;      // on screen
        public bool      onScreen;
        public bool      seen;    // still there this frame
        public bool      inside;  // in the circle
        public float     grown;
        public float     on;      // the pointer's on it
        public float     held;    // how full it is
        public float     picked;  // full : it's the one you'd get
        public float     distance;
    }

    const int MaxMarks = 24;

    readonly List<Mark>              marks = new();
    readonly List<TargetingAim.Spot> spots = new();

    Transform current;
    Vector3   currentOffset;
    Color     currentColor = Color.white;
    bool      holdingCamera;
    GameObject friendsMark;

    bool    aimWithRight;
    bool    justOpened;
    bool    buttonLetGo;
    int     lastPick;
    float   open;         // 0 closed , 1 open , eased
    float   lockAge;
    Vector3 wasAt;        // where what you've got was last frame
    bool    wasThere;
    float   opened;       // when the circle came up

    // what the last tap let go of , in case that tap was the first of a double one
    Transform tappedOff;
    Vector3   tappedOffset;
    Color     tappedColor;
    float   taken;        // how much of the aiming stick we've got , 0 to 1
    float   closedAt = -1000;
    Vector2 stickAtOpen;  // what that wing was doing
    Vector2 drawnPointer;

    readonly Vector4[] markData  = new Vector4[MaxMarks];
    readonly Vector4[] markColor = new Vector4[MaxMarks];
    MaterialPropertyBlock mpb;

    static readonly PerfSampler s_perf = Perf.Sampler( "WrenTargetingSystem.LateUpdate" , "Wren" );


    // ------------------------------------------------------------------ the button ( from WrenExperiments )

    public void Open( bool buttonOnTheLeft )
    {
        aiming = justOpened = true;
        buttonLetGo = false;
        aimWithRight = buttonOnTheLeft;
        lastPick = 0;
        opened = Time.unscaledTime;
        drawnPointer = Vector2.zero;
        stickAtOpen = aimWithRight ? new Vector2( wren.input.rightX , wren.input.rightY ) : new Vector2( wren.input.leftX , wren.input.leftY );
        aim.Open( Stick );
    }

    public void LetGo()
    {
        buttonLetGo = true;
    }

    // a tap : lets go of what you've got. False = there was nothing , so the tap's free to be something else ( a call )
    public bool Tap()
    {
        tappedOff = null;
        if ( current == null ) return false;

        tappedOff = current;
        tappedOffset = currentOffset;
        tappedColor = currentColor;

        Release();
        LetGoSound();
        return true;
    }

    // it was a double tap ( slow time ) , so it never meant to let go
    public void TakeBack()
    {
        if ( tappedOff != null && current == null ) Lock( tappedOff , tappedOffset , tappedColor , false );
        tappedOff = null;
    }

    void LetGoSound()
    {
        God.audio.Play( hoverClip != null ? hoverClip : God.sounds.menuSelectClip , .8f , .4f );
    }

    void Close()
    {
        if ( !aiming ) return;
        aiming = false;
        closedAt = Time.time;
    }


    // the real stick , before the flight curves and invert get to it
    Vector2 Stick
    {
        get {
            var c = wren.input.controller;
            if ( c == null ) return Vector2.zero;
            Vector2 s = aimWithRight ? c.baseRight : c.baseLeft;
            return flipUpDown ? new Vector2( s.x , -s.y ) : s;
        }
    }


    // from WrenInput , once it's read the sticks : one of them's busy aiming , so work out what its wing does meanwhile
    public void ShapeFlight( WrenInput i )
    {
        // after , wait for the stick to come home before the wing gets it back , or it'd yank you round
        bool home = Stick.magnitude < .25f || Time.time - closedAt > .6f;
        float want = aiming ? 1 : taken > 0 && !home ? 1 : 0;
        taken = Mathf.MoveTowards( taken , want , Time.deltaTime / Mathf.Max( .01f , changeOver ) );

        if ( taken <= 0 ) return;

        // which wing that stick flies ( swapLR crosses them over )
        bool rightWing = aimWithRight != ( i.controller != null && i.controller.swapLR );

        Vector2 left = new Vector2( i.leftX , i.leftY );
        Vector2 right = new Vector2( i.rightX , i.rightY );

        if ( whileAiming == WhileAiming.KeepTurning ) {
            left = Vector2.Lerp( left , stickAtOpen , taken );
            right = Vector2.Lerp( right , stickAtOpen , taken );
        } else if ( rightWing ) {
            right = Vector2.Lerp( right , left , taken );
        } else {
            left = Vector2.Lerp( left , right , taken );
        }

        i.leftX = left.x;
        i.leftY = left.y;
        i.rightX = right.x;
        i.rightY = right.y;
    }


    // ------------------------------------------------------------------ every frame , once everything's moved

    void LateUpdate()
    {
        if ( wren == null || wren.experiments == null || !wren.state.isLocal || God.wren != wren ) return;

        using var _perf = s_perf.Auto();

        bool allowed = God.wrenCanDo.targeting && wren.canMove && !wren.frozenForMenu && !wren.state.inInterface &&
                       !God.instance.inCutScene;

        if ( !allowed ) {
            Close();
            BulletTime();
        }
        if ( !God.wrenCanDo.targeting ) Release();

        open = Mathf.MoveTowards( open , aiming ? 1 : 0 , Time.unscaledDeltaTime / ( aiming ? .18f : .12f ) );

        var cam = God.camera != null ? God.camera : Camera.main;
        if ( cam == null ) return;

        if ( aiming ) FindTargets();
        UpdateMarks( cam );
        if ( aiming ) Aim( cam );
        UpdateLock();
        BulletTime();

        if ( open > 0 || current != null ) Draw( cam );
        else marks.Clear();
    }


    void BulletTime()
    {
        var slow = wren.experiments.slowTime;
        if ( slow == null ) return;

        slow.aimingTo = aiming ? bulletTime : 1;
        slow.aimingEaseIn = bulletEaseIn;
        slow.aimingEaseOut = bulletEaseOut;
    }


    void Aim( Camera cam )
    {
        spots.Clear();
        foreach ( var m in marks ) {
            // ( not the one you've already got , it'd sit in the middle and stick )
            if ( m.seen && m.inside && m.thing != current ) spots.Add( new TargetingAim.Spot { id = m.thing.GetInstanceID() , at = m.at } );
        }

        // ( the frame it opens the circle's only just up , so a button let go already waits one )
        bool letGo = buttonLetGo && !justOpened;
        justOpened = false;

        var result = aim.Step( Stick , letGo , spots , Time.unscaledDeltaTime );

        // drawn leaning onto the bird it's on
        Vector2 at = aim.pointer;
        foreach ( var s in spots ) {
            if ( s.id == aim.on ) at = Vector2.Lerp( at , s.at , .6f );
        }
        drawnPointer = Vector2.Lerp( drawnPointer , at , 1 - Mathf.Exp( -18 * Time.unscaledDeltaTime ) );

        if ( aim.pick != lastPick && aim.pick != 0 ) {
            God.audio.Play( hoverClip != null ? hoverClip : God.sounds.menuSelectClip , 1.3f , .25f );
        }
        lastPick = aim.pick;

        if ( result == TargetingAim.Result.Aiming ) return;

        Close();

        if ( result == TargetingAim.Result.LockOn ) {
            var m = marks.Find( x => x.thing != null && x.thing.GetInstanceID() == aim.pick );
            if ( m != null ) Lock( m.thing , m.offset , m.color );
        } else if ( current != null && !aim.everAimed && Time.unscaledTime - opened < slowTap ) {
            Release();
            LetGoSound();
        }
    }


    // ------------------------------------------------------------------ what there is to target

    void FindTargets()
    {
        foreach ( var m in marks ) m.seen = false;

        var pointers = !birdsOnly && wren.interfaceUtils != null ? wren.interfaceUtils.interfacePointer : null;
        if ( pointers != null ) {
            for ( int i = 0; i < pointers.pointerList.Count; i++ ) {
                float   type = i < pointers.pointerTypes.Count ? pointers.pointerTypes[i] : 0;
                Vector4 data = i < pointers.extraData.Count ? pointers.extraData[i] : Vector4.zero;
                Found( pointers.pointerList[i] , Vector3.zero , PointerColor( type , data ) );
            }
        }

        foreach ( var w in God.wrens ) {
            if ( w != null && w != wren ) Found( w.transform , Vector3.zero , Color.HSVToRGB( Mathf.Repeat( w.state.hue1 , 1 ) , .6f , 1 ) );
        }

        if ( !birdsOnly ) {
            foreach ( var t in God.targetableObjects ) Found( t , Vector3.zero , Color.white );
        }

        foreach ( var t in Targetable.all ) {
            if ( t.isBird || !birdsOnly ) Found( t.transform , t.offset , t.color , t.nearest );
        }
    }

    // portals and custom points carry their own colour , the rest go by what kind they are ( like the sky columns )
    static Color PointerColor( float type , Vector4 data )
    {
        if ( type == 2 || type == CustomPOI.PointerType ) return Color.HSVToRGB( Mathf.Repeat( data.x , 1 ) , data.y * .75f , 1 );
        return Color.HSVToRGB( Mathf.Repeat( type * .1f , 1 ) , .55f , 1 );
    }

    void Found( Transform thing , Vector3 offset , Color color , float from = -1 )
    {
        if ( thing == null || !thing.gameObject.activeInHierarchy ) return;

        float distance = Vector3.Distance( thing.TransformPoint( offset ) , wren.transform.position );
        if ( distance < ( from >= 0 ? from : nearest ) || ( furthest > 0 && distance > furthest ) ) return;

        var m = marks.Find( x => x.thing == thing );
        if ( m == null ) {
            m = new Mark { thing = thing };
            marks.Add( m );
        }

        m.offset = offset;
        m.color = color;
        m.distance = distance;
        m.seen = true;
    }

    void UpdateMarks( Camera cam )
    {
        float dt = Time.unscaledDeltaTime;

        for ( int i = marks.Count - 1; i >= 0; i-- ) {
            var m = marks[i];

            if ( m.thing == null ) {
                marks.RemoveAt( i );
                continue;
            }

            m.onScreen = OnScreen( cam , m.thing.TransformPoint( m.offset ) , out m.at );

            int id = m.thing.GetInstanceID();
            m.inside = m.onScreen && aim.Inside( id , m.at );

            bool show = aiming && m.seen && m.inside && m.thing != current;
            m.grown = Mathf.Lerp( m.grown , show ? 1 : 0 , 1 - Mathf.Exp( -12 * dt ) );
            m.on = Mathf.Lerp( m.on , show && aim.on == id ? 1 : 0 , 1 - Mathf.Exp( -14 * dt ) );
            m.picked = Mathf.Lerp( m.picked , show && aim.pick == id ? 1 : 0 , 1 - Mathf.Exp( -20 * dt ) );
            if ( aiming ) m.held = aim.Held( id );

            if ( !show && !m.seen && m.grown < .01f ) marks.RemoveAt( i );
        }

        // more than we can show : the nearest ones win
        if ( marks.Count > MaxMarks ) {
            marks.Sort( ( a , b ) => a.distance.CompareTo( b.distance ) );
            marks.RemoveRange( MaxMarks , marks.Count - MaxMarks );
        }
    }

    // from the middle of the screen , in screen heights
    static bool OnScreen( Camera cam , Vector3 world , out Vector2 at )
    {
        Vector3 v = cam.WorldToViewportPoint( world );
        at = new Vector2( ( v.x - .5f ) * cam.aspect , v.y - .5f );
        return v.z > 0 && v.x > .02f && v.x < .98f && v.y > .02f && v.y < .98f;
    }


    // ------------------------------------------------------------------ having one

    public void Lock( Transform thing , Vector3 offset , Color color , bool sound = true )
    {
        if ( thing == current ) return;

        Release();

        current = thing;
        currentOffset = offset;
        currentColor = color;
        lockAge = 0;
        wasThere = false;
        CurrentVelocity = Vector3.zero;

        // ( taking one back after a double tap isn't a new one )
        if ( sound ) wren.Used( WrenCanDo.Ability.Targeting );

        if ( sound ) God.audio.Play( lockClip != null ? lockClip : God.sounds.interfacePingClip , 1.2f , .7f );
        ShowFriends();
        OnLock?.Invoke( current );
    }

    public void Release()
    {
        if ( ReferenceEquals( current , null ) ) return;

        var was = current;
        current = null;
        HoldCamera( false , was );

        if ( friendsMark != null ) Realtime.Destroy( friendsMark );
        friendsMark = null;

        OnLetGo?.Invoke( was );
    }

    void UpdateLock()
    {
        if ( ReferenceEquals( current , null ) ) return;

        lockAge += Time.unscaledDeltaTime;

        // the thing itself is gone ( or switched off ). Nothing else lets go of it but you
        if ( current == null || !current.gameObject.activeInHierarchy ) {
            Release();
            return;
        }

        FollowVelocity();

        if ( friendsMark != null ) friendsMark.transform.position = CurrentPosition;

        if ( alwaysLook ) {
            HoldCamera( true , current );
            return;
        }

        bool hold = cameraHold == CameraHold.Always;
        if ( cameraHold == CameraHold.WhileItsAhead ) {
            float angle = Vector3.Angle( wren.transform.forward , CurrentPosition - wren.transform.position );
            hold = angle < ( holdingCamera ? 100 : 70 );
        }

        // going past it : free the view , and don't grab it back till there's some room again
        float distance = Vector3.Distance( CurrentPosition , wren.transform.position );
        if ( distance < freeViewWithin * ( holdingCamera ? 1 : 1.6f ) ) hold = false;

        if ( aiming ) hold = holdingCamera; // ( don't swing the view while they're picking )

        HoldCamera( hold , current );
    }

    // crystal birds have no rigidbody , so go by how far it moved
    void FollowVelocity()
    {
        float   dt = Time.deltaTime;
        Vector3 now = CurrentPosition;
        if ( dt <= 0 ) return;

        Vector3 v = ( now - wasAt ) / dt;
        if ( wasThere && v.magnitude < 150 ) { // ( more than that and it's been put somewhere else )
            CurrentVelocity = CurrentVelocity == Vector3.zero ? v : Vector3.Lerp( CurrentVelocity , v , 1 - Mathf.Exp( -8 * dt ) );
        }

        wasAt = now;
        wasThere = true;
    }


    // from WrenExperiments , each physics step after the flight forces : a hand with getting to what you've got
    public void Help( float dt )
    {
        var rb = wren.physics.rb;
        if ( current == null || aiming || rb.isKinematic || wren.physics.onGround || wren.physics.hovering ) return;

        Vector3 was = rb.velocity;
        Vector3 now = help.Steer( wren.transform.position , was , CurrentPosition , CurrentVelocity , dt );
        if ( now == was ) return;

        // the bird turns with its velocity , so the wings meet the air just as they did and don't fight it. ( MoveRotation shows up
        // when this step's done , along with the new velocity , and keeps the bird smooth between steps )
        Quaternion turn = Quaternion.FromToRotation( was , now );
        rb.velocity = now;
        rb.angularVelocity = turn * rb.angularVelocity;

        rb.MoveRotation( turn * rb.rotation );
    }


    // the camera already knows how to look at something ( WrenCameraWork.objectTargeted ). Places and tutorials use it too , so
    // leave it alone when it's theirs
    void HoldCamera( bool on , Transform thing )
    {
        var c = cameraWork;
        if ( c == null ) return;

        if ( on ) {
            if ( c.objectTargeted == null ) {
                c.objectTargeted = thing;
                c.objectTargetedPosition = currentOffset;
            }
            holdingCamera = c.objectTargeted == thing;
        } else {
            if ( holdingCamera && ReferenceEquals( c.objectTargeted , thing ) ) {
                c.objectTargeted = null;
                c.objectTargetedPosition = Vector3.zero;
            }
            holdingCamera = false;
        }

        // ours only while we hold it : places and tutorials that look at things keep the usual
        c.targetingLooseness = holdingCamera ? cameraLooseness : -1;
        c.targetingDistance  = holdingCamera ? distanceToBird : -1;
        c.targetingSwing     = holdingCamera && alwaysLook ? lookRoundSpeed : -1;
    }

    // the old mark , only for the others : we've got our own drawn over the screen
    void ShowFriends()
    {
        var realtime = God.wrenMaker != null ? God.wrenMaker._realtime : null;
        if ( !showFriends || realtime == null || !realtime.connected || God.wrens.Count < 2 ) return;

        friendsMark = Realtime.Instantiate( guidePrefabName , position: CurrentPosition , rotation: Quaternion.identity ,
            ownedByClient: true , preventOwnershipTakeover: true , useInstance: realtime );
        if ( friendsMark == null ) return;

        var rt = friendsMark.GetComponent<RealtimeTransform>();
        if ( rt != null ) rt.RequestOwnership();

        foreach ( var r in friendsMark.GetComponentsInChildren<Renderer>() ) r.enabled = false;
    }


    // ------------------------------------------------------------------ drawing it

    // an oval just inside the screen
    static Vector2 EdgeOfScreen( Vector2 dir , float aspect )
    {
        float high = .46f;
        float wide = high * aspect;
        return dir / Mathf.Sqrt( dir.x * dir.x / ( wide * wide ) + dir.y * dir.y / ( high * high ) );
    }

    void Draw( Camera cam )
    {
        if ( material == null ) {
            var shader = Resources.Load<Shader>( "Shaders/Experimental/Targeting" );
            if ( shader == null ) return;
            material = new Material( shader );
        }

        mpb ??= new MaterialPropertyBlock();

        int count = Mathf.Min( marks.Count , MaxMarks );
        Vector4 picked = new Vector4( drawnPointer.x , drawnPointer.y , 0 , 0 );
        Color pickedColor = Color.white;

        for ( int i = 0; i < count; i++ ) {
            var m = marks[i];
            // w : how full it is , 0 to 1 , and on to 2 as it becomes the one you'd get
            markData[i] = new Vector4( m.at.x , m.at.y , m.grown , Mathf.Max( m.held , m.picked ) + m.picked );
            markColor[i] = m.color;

            if ( m.on > picked.w ) {
                picked = new Vector4( m.at.x , m.at.y , 0 , m.on );
                pickedColor = Color.Lerp( Color.white , m.color , m.held );
            }
        }

        // the one we've got , held to the edge of the screen when it's off it
        Vector4 lockData = Vector4.zero;
        if ( current != null ) {
            Vector3 v = cam.transform.InverseTransformPoint( CurrentPosition );
            bool on = OnScreen( cam , CurrentPosition , out Vector2 at );

            if ( !on ) {
                Vector2 dir = new Vector2( v.x , v.y );
                dir = dir.sqrMagnitude > .0001f ? dir.normalized : Vector2.up;
                at = EdgeOfScreen( dir , cam.aspect );
            }

            lockData = new Vector4( at.x , at.y , 1 , on ? 0 : 1 );
        }

        mpb.SetFloat( "_Aspect" , cam.aspect );
        mpb.SetFloat( "_Open" , open );
        mpb.SetFloat( "_Circle" , aim.circleRadius );
        mpb.SetFloat( "_Clock" , Time.unscaledTime );
        mpb.SetFloat( "_LockAge" , lockAge );
        mpb.SetVector( "_Pointer" , drawnPointer );
        mpb.SetVector( "_Picked" , picked );
        mpb.SetVector( "_PickedColor" , pickedColor );
        mpb.SetVector( "_Lock" , lockData );
        mpb.SetVector( "_LockColor" , currentColor );
        mpb.SetVectorArray( "_Marks" , markData );
        mpb.SetVectorArray( "_MarkColors" , markColor );

        Graphics.DrawProcedural( material , new Bounds( cam.transform.position , Vector3.one * 1000 ) , MeshTopology.Triangles ,
            ( 4 + count ) * 6 , 1 , cam , mpb , ShadowCastingMode.Off , false , gameObject.layer );
    }


    void OnDisable()
    {
        aiming = false;
        open = 0;
        taken = 0;
        if ( wren != null && wren.experiments != null ) BulletTime();
        marks.Clear();
        if ( !ReferenceEquals( current , null ) ) Release();
    }
}
