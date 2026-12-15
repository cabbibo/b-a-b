using UnityEngine;
using UnityEngine.UI;
using TMPro;
using WrenUtils;

// A volume slider in the Options menu , one per GameAudio channel ( Master / Music / Sound Effects ) :
// the label , then a slider just to the right of it. The slider's fill and knob use the text's
// iridescence ( UI/Bird Iridescent , values copied from the label's material ) , and dim with the
// label when the option isn't the selected one.
// D-right / d-left turn it up / down ( hold to keep going ) , select turns it up and wraps round to 0 ,
// the mouse can drag it too.
// Made at play from a copy of the last option ( see AddTo ) so no scene needs editing.
public class AudioVolumeOption : MonoBehaviour
{
    public GameAudio.Channel channel;

    static readonly string[] labels = { "Master" , "Music" , "Sound Effects" };

    // slider size , in label font sizes
    const float Width     = 7f;
    const float Height    = .32f;
    const float Gap       = .8f;  // between the label and the slider
    const float TrackLine = .3f;  // track thickness , of Height

    TextMeshProUGUI text;
    Slider          slider;
    Image           track , fill , knob;
    Material        iri;
    bool            setting; // our own slider.value changes : not the player

    readonly MenuRepeat left  = new();
    readonly MenuRepeat right = new();

    static readonly int[] iriIDs = {
        Shader.PropertyToID( "_IriFace" ) , Shader.PropertyToID( "_IriBrightness" ) ,
        Shader.PropertyToID( "_IriScale" ) , Shader.PropertyToID( "_IriAngle" ) , Shader.PropertyToID( "_IriSpeed" )
    };

    void OnEnable()
    {
        text = GetComponent<TextMeshProUGUI>();
        Refresh();
    }

    void OnDestroy()
    {
        if ( iri != null ) { Destroy( iri ); }
    }

    public void Refresh()
    {
        if ( text == null ) { return; }

        text.text = labels[(int)channel];

        if ( slider == null ) { Build(); }

        setting = true;
        slider.value = Mathf.Round( GameAudio.Get( channel ) / GameAudio.Step );
        setting = false;
    }

    void Build()
    {
        var shader = Shader.Find( "UI/Bird Iridescent" );
        iri = new Material( shader != null ? shader : Canvas.GetDefaultCanvasMaterial().shader ) { name = "Volume Slider" , hideFlags = HideFlags.DontSave };

        float size = text.fontSize;
        float h    = size * Height;

        var root = NewRect( "Slider" , text.transform );
        root.sizeDelta = new Vector2( size * Width , h );

        // track : a thin line across the middle
        track = NewImage( "Track" , root , null );
        Stretch( track.rectTransform , new Vector2( 0 , .5f - TrackLine * .5f ) , new Vector2( 1 , .5f + TrackLine * .5f ) );

        // fill : the full height , iridescent
        var fillArea = NewRect( "Fill Area" , root );
        Stretch( fillArea , Vector2.zero , Vector2.one );
        fill = NewImage( "Fill" , fillArea , iri );
        Stretch( fill.rectTransform , Vector2.zero , Vector2.one );

        // knob : a little upright bar , taller than the slider
        var handleArea = NewRect( "Handle Area" , root );
        Stretch( handleArea , Vector2.zero , Vector2.one );
        knob = NewImage( "Knob" , handleArea , iri );
        knob.rectTransform.anchorMin = new Vector2( 0 , -.35f );
        knob.rectTransform.anchorMax = new Vector2( 0 , 1.35f );
        knob.rectTransform.sizeDelta = new Vector2( h * .55f , 0 );

        slider = root.gameObject.AddComponent<Slider>();
        slider.transition   = Selectable.Transition.None;
        slider.navigation   = new Navigation { mode = Navigation.Mode.None }; // the d-pad goes through OptionsMenu
        slider.direction    = Slider.Direction.LeftToRight;
        slider.fillRect     = fill.rectTransform;
        slider.handleRect   = knob.rectTransform;
        slider.targetGraphic = knob;
        slider.minValue     = 0;
        slider.maxValue     = Mathf.Round( 1 / GameAudio.Step );
        slider.wholeNumbers = true;
        slider.onValueChanged.AddListener( v => {
            if ( !setting ) { GameAudio.Set( channel , v * GameAudio.Step ); }
        } );

        text.ForceMeshUpdate();
        Place();
    }

    // just right of the label's text , centred on it. Every frame , so it follows the label's
    // actual text ( the label is set after the slider is made , and can change size )
    void Place()
    {
        var b    = text.textBounds; // relative to the label's pivot
        var rt   = text.rectTransform;
        var root = (RectTransform)slider.transform;

        root.anchorMin = root.anchorMax = rt.pivot;
        root.pivot = new Vector2( 0 , .5f );
        root.sizeDelta = new Vector2( text.fontSize * Width , text.fontSize * Height );
        root.anchoredPosition = new Vector2( b.max.x + text.fontSize * Gap , b.center.y );
    }

    void LateUpdate()
    {
        if ( slider == null ) { return; }

        Place();

        // same look as the label : its iridescence , and dimmed with it when not selected
        var m = text.fontSharedMaterial;
        if ( m != null ) {
            foreach ( int id in iriIDs ) {
                if ( m.HasProperty( id ) ) { iri.SetFloat( id , m.GetFloat( id ) ); }
            }
        }

        var c = text.color;
        fill.color  = c;
        knob.color  = c;
        track.color = new Color( c.r , c.g , c.b , c.a * .35f );
    }

    void Change( float by )
    {
        GameAudio.Set( channel , GameAudio.Get( channel ) + by );
        Refresh();
    }

    public void Next()
    {
        float v = GameAudio.Get( channel );
        GameAudio.Set( channel , v >= 1 - .001f ? 0 : v + GameAudio.Step );
        Refresh();
    }

    // OptionsMenu calls these every frame the d-pad is held
    public void Left()
    {
        if ( left.Step( God.input.dLeftPressed ) ) { Change( -GameAudio.Step ); }
    }

    public void Right()
    {
        if ( right.Step( God.input.dRightPressed ) ) { Change( GameAudio.Step ); }
    }


    static RectTransform NewRect( string name , Transform parent )
    {
        var go = new GameObject( name , typeof( RectTransform ) );
        go.layer = parent.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent( parent , false );
        return rt;
    }

    static Image NewImage( string name , Transform parent , Material mat )
    {
        var img = NewRect( name , parent ).gameObject.AddComponent<Image>();
        img.raycastTarget = true;
        if ( mat != null ) { img.material = mat; }
        return img;
    }

    static void Stretch( RectTransform rt , Vector2 min , Vector2 max )
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }


    // adds Master / Music / Sound Effects under the menu's last option , once each
    public static void AddTo( OptionsMenu menu )
    {
        if ( menu == null || menu.options == null || menu.options.Count == 0 ) { return; }

        foreach ( GameAudio.Channel c in System.Enum.GetValues( typeof( GameAudio.Channel ) ) ) {
            if ( Has( menu , c ) ) { continue; }

            var option = PerfLevelOption.CloneLastOption( menu , labels[(int)c] );
            var vol    = option.gameObject.AddComponent<AudioVolumeOption>();
            vol.channel = c;
            vol.Refresh();

            option.selectEvents = new[] { PerfLevelOption.Event( vol.Next  ) };
            option.dLeftEvents  = new[] { PerfLevelOption.Event( vol.Left  ) };
            option.dRightEvents = new[] { PerfLevelOption.Event( vol.Right ) };
        }
    }

    static bool Has( OptionsMenu menu , GameAudio.Channel c )
    {
        foreach ( var o in menu.options ) {
            if ( o == null ) { continue; }

            // the option's own one is the last added ( a copied one may still be waiting to be destroyed )
            var all = o.GetComponents<AudioVolumeOption>();
            if ( all.Length > 0 && all[all.Length - 1].channel == c ) { return true; }
        }

        return false;
    }
}
