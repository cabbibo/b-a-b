using System;
using UnityEngine;

/*
 *
 * ONE OUTPUT FILE : what shape it is, how big, and which angle(s) fill it.
 *
 * SINGLE             one angle fills the frame.
 * TRIPTYCH ANGLES    three angles of the same moment, side by side or stacked. Works for
 *                    video and stills.
 * TRIPTYCH MOMENTS   one angle at three moments of the take. Stills only : there is one
 *                    bird, and it cannot be in three places in the same frame. Use the
 *                    "Moments Still" button in the Capture window.
 *
 * The panels share the frame, so a 9:16 stacked triptych gives you three wide-ish panels
 * on a phone screen, and a 16:9 side by side triptych gives you three tall ones.
 *
 */
[Serializable]
public class CaptureShot
{
    public enum Aspect
    {
        Landscape_16x9,
        Portrait_9x16,
        Square_1x1,
        Portrait_4x5,
        Cinema_239x1,
        Custom
    }

    public enum Layout
    {
        Single,
        TriptychAngles,
        TriptychMoments
    }

    public enum Arrangement
    {
        SideBySide,
        Stacked
    }

    public string name    = "Shot";
    public bool   enabled = true;

    [Header("Shape")]
    public Aspect aspect = Aspect.Landscape_16x9;

    [Tooltip("The short side in pixels. 1080 = 1080p, 2160 = 4K.")]
    public int shortSide = 1080;

    [Tooltip("Only used with Aspect = Custom.")]
    public Vector2Int customSize = new Vector2Int( 1920 , 1080 );

    [Header("Layout")]
    public Layout      layout      = Layout.Single;
    public Arrangement arrangement = Arrangement.SideBySide;

    [Tooltip("Pixels between triptych panels.")]
    public int   gap      = 0;

    [Tooltip("The gap goes round the outside of the triptych too, not only between the panels.")]
    public bool  border   = false;
    public Color gapColor = Color.black;

    [Header("Angles")]
    [Tooltip("The angle for Single and Moments, and the first panel of an Angles triptych.")]
    public CaptureCamera camera;
    public CaptureCamera cameraB;
    public CaptureCamera cameraC;

    [Tooltip("Moments triptych: where in the take each panel is, 0 = start, 1 = end.")]
    public Vector3 momentTimes = new Vector3( .2f , .5f , .8f );

    // ------------------------------------------------------------ runtime, owned by the rig
    [NonSerialized] public RenderTexture   output;
    [NonSerialized] public Camera[]        lenses;
    [NonSerialized] public RenderTexture[] panelRender; // what the lens draws into (HDR, maybe supersampled)
    [NonSerialized] public RenderTexture[] panelFinal;  // the same at final size, 8 bit, ready to copy in


    public int PanelCount => layout == Layout.Single ? 1 : 3;

    public bool VideoAllowed => layout != Layout.TriptychMoments;


    public Vector2Int Size()
    {
        Vector2Int s;

        if ( aspect == Aspect.Custom ) {
            s = customSize;
        } else {
            float ratio = Ratio(); // width / height
            int   shortPx = Mathf.Max( 16 , shortSide );

            s = ratio >= 1f
                    ? new Vector2Int( Mathf.RoundToInt( shortPx * ratio ) , shortPx )
                    : new Vector2Int( shortPx , Mathf.RoundToInt( shortPx / ratio ) );
        }

        // even, because H.264 will not take odd
        s.x = Mathf.Max( 16 , s.x & ~1 );
        s.y = Mathf.Max( 16 , s.y & ~1 );
        return s;
    }


    public float Ratio()
    {
        switch ( aspect ) {
            case Aspect.Landscape_16x9: return 16f / 9f;
            case Aspect.Portrait_9x16:  return 9f / 16f;
            case Aspect.Square_1x1:     return 1f;
            case Aspect.Portrait_4x5:   return 4f / 5f;
            case Aspect.Cinema_239x1:   return 2.39f;
            default:                    return customSize.y > 0 ? (float)customSize.x / customSize.y : 1f;
        }
    }


    public CaptureCamera PanelCamera( int i )
    {
        if ( layout == Layout.TriptychAngles ) {
            if ( i == 1 ) return cameraB != null ? cameraB : camera;
            if ( i == 2 ) return cameraC != null ? cameraC : camera;
        }

        return camera;
    }


    /*
     * Pixel rect of panel i inside a frame of `size`, with y going DOWN from the top, which
     * is how anyone thinks about "top panel, middle panel, bottom panel".
     */
    public RectInt PanelRect( int i , Vector2Int size )
    {
        if ( PanelCount == 1 ) {
            return new RectInt( 0 , 0 , size.x , size.y );
        }

        int g = Mathf.Max( 0 , gap );
        int b = border ? g : 0;

        if ( arrangement == Arrangement.SideBySide ) {
            int w = Mathf.Max( 2 , ( size.x - b * 2 - g * 2 ) / 3 ) & ~1;
            return new RectInt( b + i * ( w + g ) , b , w , size.y - b * 2 );
        } else {
            int h = Mathf.Max( 2 , ( size.y - b * 2 - g * 2 ) / 3 ) & ~1;
            return new RectInt( b , b + i * ( h + g ) , size.x - b * 2 , h );
        }
    }


    public string Describe()
    {
        Vector2Int s = Size();
        string     what = layout == Layout.Single ? "single" : layout == Layout.TriptychAngles ? "triptych (angles)" : "triptych (moments, stills only)";
        return s.x + "x" + s.y + " " + what;
    }
}
