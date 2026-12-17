#if BUILD_CAPTURE || UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;

/*
 *
 * THE GAMEPAD OVERLAY in BirdCapture's videos and stills : the controller as it is right now , in sharp
 * white lines only over a soft dark shadow of themselves ( so it reads over anything ) . Pressed buttons
 * fill in , the triggers fill up a grey box , the sticks swing right out round a big grey reach with a
 * little tail of where they've just been.
 *
 * PS4        the PS4 line art ( ControllerLines , from Textures/ControllerLaters , shrunk into
 *            Resources/BirdCapture )
 * BIRD FACE  the menu controller's body ( ControllerFill ) traced round , the sticks for eyes
 *
 * Everything is placed in the art's own pixels ( 1762 x 1165 , y going down ) , with room above it for
 * the triggers and round it for the shadow. It's drawn white into one texture , then over its blurred
 * shadow into another ( premultiplied ) once a frame , then either laid over a finished frame
 * ( Composite , after post ) or drawn by a camera before its post ( AttachTo ).
 *
 * Reads the Input System's gamepad straight , so it shows whatever the controller is doing , free cam too.
 *
 */
public class CaptureGamepadOverlay
{
    // the art's canvas , the room above it for L2 / R2 , and round it for the shadow and the sticks' reach
    const float ArtW = 1762f , ArtH = 1165f , Top = 170f , Edge = 60f;

    const int W = 1024;
    static readonly int H = Mathf.RoundToInt( W * ( ArtH + Top + Edge * 2f ) / ( ArtW + Edge * 2f ) );

    // how far the sticks swing ( art pixels ) , and the look
    const float Reach = 125f;
    const int   Tail  = 12;
    static readonly Color White = Color.white , Plate = new Color( .4f , .4f , .4f , .4f );

    public RenderTexture texture;
    RenderTexture        shape; // the white lines , before their shadow
    public float Aspect => (float)W / H;

    readonly Material  mat , cmdMat;
    readonly Texture2D fill , lines;

    Mesh          quad;
    CommandBuffer cmd;
    Camera        host;

    // this frame's controller
    Vector2 ls , rs;
    readonly Vector2[] lsTail = new Vector2[Tail] , rsTail = new Vector2[Tail];
    float   l2 , r2;
    bool    l1 , r1 , l3 , r3 , south , east , west , north , up , down , left , right , start , select , ps;


    public CaptureGamepadOverlay()
    {
        Shader shader = Shader.Find( "Hidden/BirdCaptureOverlay" );

        if ( shader == null ) {
            Debug.LogWarning( "[BirdCapture] Hidden/BirdCaptureOverlay shader not found , no gamepad overlay" );
            return;
        }

        mat    = new Material( shader ) { hideFlags = HideFlags.DontSave };
        cmdMat = new Material( shader ) { hideFlags = HideFlags.DontSave };

        fill  = Resources.Load<Texture2D>( "BirdCapture/ControllerFill" );
        lines = Resources.Load<Texture2D>( "BirdCapture/ControllerLines" );
    }


    public bool Ready => mat != null;


    // ================================================================== draw the controller

    public void Draw( BirdCaptureSettings s )
    {
        if ( !Ready ) return;

        if ( texture == null ) {
            texture = new RenderTexture( W , H , 0 , RenderTextureFormat.ARGB32 ) { name = "Gamepad Overlay" , hideFlags = HideFlags.DontSave };
            shape   = new RenderTexture( W , H , 0 , RenderTextureFormat.ARGB32 ) { name = "Gamepad Overlay Lines" , hideFlags = HideFlags.DontSave };
            texture.Create();
            shape.Create();
        }

        Read();

        bool face = s.overlayStyle == 1;

        RenderTexture was = RenderTexture.active;
        RenderTexture.active = shape;
        GL.Clear( true , true , Color.clear );
        GL.PushMatrix();
        GL.LoadPixelMatrix( 0 , W , H , 0 ); // y going down , like the art

        // ---- the body , lines only
        var body = new Rect( 0 , 0 , ArtW , ArtH );

        if ( face ) {
            // traced round : the body nudged every way , then the body itself rubbed out
            for ( int i = 0; i < 16; i++ ) {
                float a = i * Mathf.PI / 8f;
                Tex( fill , new Rect( body.x + Mathf.Cos( a ) * 8f , body.y + Mathf.Sin( a ) * 8f , body.width , body.height ) , White );
            }
            Tex( fill , body , White , 4 );
        } else {
            Tex( lines , body , White );
        }

        // ---- the rest is shapes
        mat.mainTexture = Texture2D.whiteTexture;
        mat.SetPass( 0 );
        GL.Begin( GL.TRIANGLES );

        // triggers : a grey box that fills from the bottom , and the bumper under it
        Trigger( new Rect( 220 , -165 , 240 , 95 ) , l2 );
        Trigger( new Rect( 1304 , -165 , 240 , 95 ) , r2 );
        Bumper( new Rect( 220 , -55 , 240 , 34 ) , l1 );
        Bumper( new Rect( 1304 , -55 , 240 , 34 ) , r1 );

        // sticks
        float sy = face ? 623f : 600f;
        Stick( new Vector2( 594 , sy ) , ls , lsTail , l3 );
        Stick( new Vector2( 1160 , sy ) , rs , rsTail , r3 );

        if ( s.overlayButtons ) {
            // face buttons : triangle , square , circle , cross
            Button( new Vector2( 1428 , 230 ) , north , face );
            Button( new Vector2( 1295 , 358 ) , west , face );
            Button( new Vector2( 1562 , 360 ) , east , face );
            Button( new Vector2( 1428 , 492 ) , south , face );

            // d-pad
            Pad( new Rect( 290 , 232 , 70 , 82 ) , up , face );
            Pad( new Rect( 290 , 410 , 70 , 82 ) , down , face );
            Pad( new Rect( 196 , 327 , 82 , 70 ) , left , face );
            Pad( new Rect( 372 , 327 , 82 , 70 ) , right , face );

            // share , options , PS
            Oval( new Vector2( 517 , 195 ) , new Vector2( 26 , 46 ) , select , face );
            Oval( new Vector2( 1238 , 195 ) , new Vector2( 26 , 46 ) , start , face );
            Oval( new Vector2( 878 , 620 ) , new Vector2( 34 , 34 ) , ps , face );
        }

        GL.End();
        GL.PopMatrix();

        // over its own soft shadow
        mat.SetFloat( "_ShadowRadius" , 16f );
        mat.SetFloat( "_Shadow" , 1.6f );
        Graphics.Blit( shape , texture , mat , 3 );

        RenderTexture.active = was;
    }


    void Read()
    {
        var pad = Gamepad.current;

        if ( pad == null ) {
            ls = rs = Vector2.zero;
            l2 = r2 = 0f;
            l1 = r1 = l3 = r3 = south = east = west = north = up = down = left = right = start = select = ps = false;
            return;
        }

        ls     = pad.leftStick.ReadValue();
        rs     = pad.rightStick.ReadValue();
        Remember( lsTail , ls );
        Remember( rsTail , rs );
        l2     = pad.leftTrigger.ReadValue();
        r2     = pad.rightTrigger.ReadValue();
        l1     = pad.leftShoulder.isPressed;
        r1     = pad.rightShoulder.isPressed;
        l3     = pad.leftStickButton.isPressed;
        r3     = pad.rightStickButton.isPressed;
        south  = pad.buttonSouth.isPressed;
        east   = pad.buttonEast.isPressed;
        west   = pad.buttonWest.isPressed;
        north  = pad.buttonNorth.isPressed;
        up     = pad.dpad.up.isPressed;
        down   = pad.dpad.down.isPressed;
        left   = pad.dpad.left.isPressed;
        right  = pad.dpad.right.isPressed;
        start  = pad.startButton.isPressed;
        select = pad.selectButton.isPressed;
        ps     = PsButton( pad ) is ButtonControl b && b.isPressed;
    }


    static void Remember( Vector2[] tail , Vector2 v )
    {
        for ( int i = tail.Length - 1; i > 0; i-- ) tail[i] = tail[i - 1];
        tail[0] = v;
    }


    // the PS button ( PS4 and PS5 pads , through the Input System's HID layouts ) , null on other pads
    public static ButtonControl PsButton( Gamepad pad )
    {
        return pad != null ? pad.TryGetChildControl<ButtonControl>( "systemButton" ) : null;
    }


    // ================================================================== the parts

    void Trigger( Rect r , float v )
    {
        RoundBox( r , 30f , 0f , Plate );
        if ( v > .01f ) RoundBox( new Rect( r.x , r.yMax - r.height * v , r.width , r.height * v ) , 30f , 0f , White );
        RoundBox( r , 30f , 6f , White );
    }


    void Bumper( Rect r , bool on )
    {
        if ( on ) RoundBox( r , r.height * .5f , 0f , White );
        else { RoundBox( r , r.height * .5f , 0f , Plate ); RoundBox( r , r.height * .5f , 6f , White ); }
    }


    // the reach is a grey disc the thumb swings right out to the edge of , a line out to it , and a
    // tail of where it's just been
    void Stick( Vector2 c , Vector2 v , Vector2[] tail , bool pressed )
    {
        const float thumbSize = 44f;
        float       reach     = Reach + thumbSize;

        Disc( c , reach , Plate );
        Ring( c , reach , 5f , White );
        Disc( c , 7f , White );

        for ( int i = tail.Length - 1; i > 0; i-- ) {
            float   f = 1f - (float)i / tail.Length;
            Vector2 a = c + new Vector2( tail[i].x , -tail[i].y ) * Reach;
            Vector2 b = c + new Vector2( tail[i - 1].x , -tail[i - 1].y ) * Reach;
            Line( a , b , 6f + 16f * f , new Color( 1f , 1f , 1f , .8f * f ) );
        }

        // the thumb : solid white , and a ring round it when it's pushed in
        Vector2 thumb = c + new Vector2( v.x , -v.y ) * Reach;
        Line( c , thumb , 10f , White );
        Disc( thumb , thumbSize , White );
        if ( pressed ) Ring( thumb , thumbSize + 18f , 8f , White );
    }


    void Button( Vector2 c , bool on , bool face )
    {
        if ( on ) Disc( c , 50f , Color.white );
        else if ( face ) Ring( c , 46f , 8f , Color.white ); // the PS4 art has the rings already
    }


    void Pad( Rect r , bool on , bool face )
    {
        if ( on ) Box( r , Color.white );
        else if ( face ) Outline( r , 7f , Color.white );
    }


    void Oval( Vector2 c , Vector2 radii , bool on , bool face )
    {
        if ( on ) Ellipse( c , radii , 0f , Color.white );
        else if ( face ) Ellipse( c , radii , 7f , Color.white );
    }


    // ================================================================== drawing , in art pixels

    static Vector2 P( float x , float y )
    {
        float k = W / ( ArtW + Edge * 2f );
        return new Vector2( ( x + Edge ) * k , ( y + Top + Edge ) * k );
    }


    void Tex( Texture2D t , Rect r , Color c , int pass = 0 )
    {
        if ( t == null ) return;

        mat.mainTexture = t;
        mat.SetPass( pass );

        Vector2 a = P( r.xMin , r.yMin ) , b = P( r.xMax , r.yMax );

        // half a texel in , so the art's far edge doesn't wrap round onto this one
        float u0 = .5f / t.width , v0 = .5f / t.height , u1 = 1f - u0 , v1 = 1f - v0;

        GL.Begin( GL.QUADS );
        GL.Color( c );
        GL.TexCoord2( u0 , v1 ); GL.Vertex3( a.x , a.y , 0 );
        GL.TexCoord2( u1 , v1 ); GL.Vertex3( b.x , a.y , 0 );
        GL.TexCoord2( u1 , v0 ); GL.Vertex3( b.x , b.y , 0 );
        GL.TexCoord2( u0 , v0 ); GL.Vertex3( a.x , b.y , 0 );
        GL.End();
    }


    // ( inside GL.Begin( TRIANGLES ) , white texture )
    static void Tri( Vector2 a , Vector2 b , Vector2 c )
    {
        GL.Vertex3( a.x , a.y , 0 );
        GL.Vertex3( b.x , b.y , 0 );
        GL.Vertex3( c.x , c.y , 0 );
    }


    static void Box( Rect r , Color c )
    {
        if ( r.width <= 0f || r.height <= 0f ) return;

        GL.Color( c );
        Vector2 a = P( r.xMin , r.yMin ) , b = P( r.xMax , r.yMin ) , d = P( r.xMin , r.yMax ) , e = P( r.xMax , r.yMax );
        Tri( a , b , e );
        Tri( a , e , d );
    }


    static void Outline( Rect r , float t , Color c )
    {
        Box( new Rect( r.xMin , r.yMin , r.width , t ) , c );
        Box( new Rect( r.xMin , r.yMax - t , r.width , t ) , c );
        Box( new Rect( r.xMin , r.yMin + t , t , r.height - t * 2f ) , c );
        Box( new Rect( r.xMax - t , r.yMin + t , t , r.height - t * 2f ) , c );
    }


    static void Line( Vector2 a , Vector2 b , float t , Color c )
    {
        Vector2 d = b - a;
        if ( d.sqrMagnitude < .01f ) return;

        Vector2 n = new Vector2( -d.y , d.x ).normalized * t * .5f;
        GL.Color( c );
        Tri( P( a.x + n.x , a.y + n.y ) , P( b.x + n.x , b.y + n.y ) , P( b.x - n.x , b.y - n.y ) );
        Tri( P( a.x + n.x , a.y + n.y ) , P( b.x - n.x , b.y - n.y ) , P( a.x - n.x , a.y - n.y ) );
    }


    // a box with round corners ( r ) , thickness 0 = filled
    static void RoundBox( Rect b , float r , float t , Color c )
    {
        r = Mathf.Min( r , b.width * .5f , b.height * .5f );

        if ( t <= 0f ) {
            Box( new Rect( b.x , b.y + r , b.width , b.height - r * 2f ) , c );
            Box( new Rect( b.x + r , b.y , b.width - r * 2f , r ) , c );
            Box( new Rect( b.x + r , b.yMax - r , b.width - r * 2f , r ) , c );
        } else {
            Box( new Rect( b.x + r , b.y , b.width - r * 2f , t ) , c );
            Box( new Rect( b.x + r , b.yMax - t , b.width - r * 2f , t ) , c );
            Box( new Rect( b.x , b.y + r , t , b.height - r * 2f ) , c );
            Box( new Rect( b.xMax - t , b.y + r , t , b.height - r * 2f ) , c );
        }

        // the corners , quarter circles ( y going down : 180 to 270 is up and left )
        Arc( new Vector2( b.x + r , b.y + r ) , r , t , 180f , c );
        Arc( new Vector2( b.xMax - r , b.y + r ) , r , t , 270f , c );
        Arc( new Vector2( b.xMax - r , b.yMax - r ) , r , t , 0f , c );
        Arc( new Vector2( b.x + r , b.yMax - r ) , r , t , 90f , c );
    }


    // a quarter circle from degrees from , thickness 0 = filled
    static void Arc( Vector2 c , float r , float t , float from , Color col )
    {
        const int N = 10;
        GL.Color( col );

        for ( int i = 0; i < N; i++ ) {
            float   a0 = ( from + i * 90f / N ) * Mathf.Deg2Rad , a1 = ( from + ( i + 1 ) * 90f / N ) * Mathf.Deg2Rad;
            Vector2 d0 = new Vector2( Mathf.Cos( a0 ) , Mathf.Sin( a0 ) ) , d1 = new Vector2( Mathf.Cos( a1 ) , Mathf.Sin( a1 ) );
            Vector2 o0 = c + d0 * r , o1 = c + d1 * r;

            if ( t <= 0f ) { Tri( P( c.x , c.y ) , P( o0.x , o0.y ) , P( o1.x , o1.y ) ); continue; }

            Vector2 i0 = c + d0 * Mathf.Max( 0f , r - t ) , i1 = c + d1 * Mathf.Max( 0f , r - t );
            Tri( P( i0.x , i0.y ) , P( o0.x , o0.y ) , P( o1.x , o1.y ) );
            Tri( P( i0.x , i0.y ) , P( o1.x , o1.y ) , P( i1.x , i1.y ) );
        }
    }


    static void Disc( Vector2 c , float r , Color col ) => Ellipse( c , new Vector2( r , r ) , 0f , col );


    static void Ring( Vector2 c , float r , float t , Color col ) => Ellipse( c , new Vector2( r , r ) , t , col );


    // thickness 0 = filled
    static void Ellipse( Vector2 c , Vector2 radii , float thickness , Color col )
    {
        const int N = 40;
        GL.Color( col );

        for ( int i = 0; i < N; i++ ) {
            float a0 = i * Mathf.PI * 2f / N , a1 = ( i + 1 ) * Mathf.PI * 2f / N;
            var   d0 = new Vector2( Mathf.Cos( a0 ) * radii.x , Mathf.Sin( a0 ) * radii.y );
            var   d1 = new Vector2( Mathf.Cos( a1 ) * radii.x , Mathf.Sin( a1 ) * radii.y );

            Vector2 o0 = P( c.x + d0.x , c.y + d0.y ) , o1 = P( c.x + d1.x , c.y + d1.y );

            if ( thickness <= 0f ) {
                Tri( P( c.x , c.y ) , o0 , o1 );
                continue;
            }

            Vector2 i0 = P( c.x + d0.x - d0.normalized.x * thickness , c.y + d0.y - d0.normalized.y * thickness );
            Vector2 i1 = P( c.x + d1.x - d1.normalized.x * thickness , c.y + d1.y - d1.normalized.y * thickness );
            Tri( i0 , o0 , o1 );
            Tri( i0 , o1 , i1 );
        }
    }


    // ================================================================== putting it in a frame

    /*
     * Where it goes in a panel , in pixels with y going down from the top of the panel ( like
     * CaptureShot.PanelRect ).
     */
    public Rect Place( Vector2Int panel , BirdCaptureSettings s )
    {
        float w      = panel.x * s.overlaySize;
        float h      = w / Aspect;
        float margin = Mathf.Min( panel.x , panel.y ) * .04f;

        float x = s.overlayCorner == 0 || s.overlayCorner == 3 ? margin
                : s.overlayCorner == 1 ? ( panel.x - w ) * .5f
                : panel.x - w - margin;

        float y = s.overlayCorner >= 3 ? margin : panel.y - h - margin;

        return new Rect( x , y , w , h );
    }


    // over a finished frame , after its post processing . r in pixels , y going down
    public void Composite( RenderTexture target , Rect r , float opacity )
    {
        if ( !Ready || texture == null || target == null ) return;

        RenderTexture was = RenderTexture.active;
        RenderTexture.active = target;
        GL.PushMatrix();
        GL.LoadPixelMatrix( 0 , target.width , target.height , 0 );

        mat.mainTexture = texture;
        mat.SetFloat( "_Opacity" , opacity );
        mat.SetPass( 1 );

        GL.Begin( GL.QUADS );
        GL.Color( Color.white );
        GL.TexCoord2( 0 , 1 ); GL.Vertex3( r.xMin , r.yMin , 0 );
        GL.TexCoord2( 1 , 1 ); GL.Vertex3( r.xMax , r.yMin , 0 );
        GL.TexCoord2( 1 , 0 ); GL.Vertex3( r.xMax , r.yMax , 0 );
        GL.TexCoord2( 0 , 0 ); GL.Vertex3( r.xMin , r.yMax , 0 );
        GL.End();

        GL.PopMatrix();
        RenderTexture.active = was;
    }


    /*
     * Drawn by this camera after its transparent things and before its post processing , so the
     * bloom and grading go over it too ( the fog may too : it doesn't write depth ). r in the camera's
     * own pixels , y going down. Null takes it off whatever camera it was on.
     */
    public void AttachTo( Camera cam , Rect r , Vector2Int size , float opacity )
    {
        if ( host != cam ) {
            if ( host != null && cmd != null ) host.RemoveCommandBuffer( CameraEvent.AfterForwardAlpha , cmd );
            host = cam;
            if ( host == null || !Ready ) return;

            cmd ??= new CommandBuffer { name = "BirdCapture gamepad overlay" };
            host.AddCommandBuffer( CameraEvent.AfterForwardAlpha , cmd );
        }

        if ( host == null || !Ready ) return;

        if ( quad == null ) {
            quad = new Mesh { name = "Gamepad Overlay Quad" , hideFlags = HideFlags.DontSave };
            quad.MarkDynamic();
        }

        // pixels to clip space , y up
        float x0 = r.xMin / size.x * 2f - 1f , x1 = r.xMax / size.x * 2f - 1f;
        float y0 = 1f - r.yMax / size.y * 2f , y1 = 1f - r.yMin / size.y * 2f;

        quad.vertices  = new[] { new Vector3( x0 , y1 ) , new Vector3( x1 , y1 ) , new Vector3( x1 , y0 ) , new Vector3( x0 , y0 ) };
        quad.uv        = new[] { new Vector2( 0 , 1 ) , new Vector2( 1 , 1 ) , new Vector2( 1 , 0 ) , new Vector2( 0 , 0 ) };
        quad.colors    = new[] { Color.white , Color.white , Color.white , Color.white };
        quad.triangles = new[] { 0 , 1 , 2 , 0 , 2 , 3 };
        quad.bounds    = new Bounds( Vector3.zero , Vector3.one * 1000f );

        cmdMat.mainTexture = texture;
        cmdMat.SetFloat( "_Opacity" , opacity );

        cmd.Clear();
        cmd.DrawMesh( quad , Matrix4x4.identity , cmdMat , 0 , 2 );
    }


    public void Release()
    {
        AttachTo( null , default , Vector2Int.one , 0f );

        if ( texture != null ) { texture.Release(); Object.Destroy( texture ); }
        if ( shape != null ) { shape.Release(); Object.Destroy( shape ); }
        if ( quad != null ) Object.Destroy( quad );
        if ( mat != null ) Object.Destroy( mat );
        if ( cmdMat != null ) Object.Destroy( cmdMat );
        cmd?.Release();
    }
}
#endif
