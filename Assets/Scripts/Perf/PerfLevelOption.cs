using UnityEngine;
using UnityEngine.Events;
using TMPro;
using WrenUtils;

// "Quality   Medium" in the Options menu. Select or d-right goes up a level , d-left down.
// Made at play from a copy of the last option ( see AddTo ) so no scene needs editing.
public class PerfLevelOption : MonoBehaviour
{
    public string label = "Quality";

    TextMeshProUGUI text;

    void OnEnable()
    {
        text = GetComponent<TextMeshProUGUI>();
        Refresh();
    }

    public void Refresh()
    {
        if ( text != null ) { text.text = label + "   " + PerfController.current; }
    }

    public void Next()
    {
        PerfController.Next();
        Refresh();
    }

    // OptionsMenu calls these every frame the d-pad is held , so only act on the press
    public void Left()
    {
        if ( !God.input.dLeftPressed ) { return; }
        PerfController.Previous();
        Refresh();
    }

    public void Right()
    {
        if ( !God.input.dRightPressed ) { return; }
        Next();
    }


    // adds the option under the menu's last one , once
    public static void AddTo( OptionsMenu menu )
    {
        if ( menu == null || menu.options == null || menu.options.Count == 0 ) { return; }

        foreach ( var o in menu.options ) {
            if ( o != null && o.GetComponent<PerfLevelOption>() != null ) { return; }
        }

        var option = CloneLastOption( menu , "Quality" );
        var perf   = option.gameObject.AddComponent<PerfLevelOption>();

        option.selectEvents   = new[] { Event( perf.Next  ) };
        option.dLeftEvents    = new[] { Event( perf.Left  ) };
        option.dRightEvents   = new[] { Event( perf.Right ) };
    }


    // takes the menu's Invert Y option ( ToggleInvert ) out of the menu , hidden , and moves the
    // options below it up into its place. The setting itself stays as it is , just not shown.
    public static void HideInvert( OptionsMenu menu )
    {
        if ( menu == null || menu.options == null ) { return; }

        for ( int i = menu.options.Count - 1; i >= 0; i-- ) {
            var o = menu.options[i];
            // not our copies of it : their copied ToggleInvert is only gone at the end of the frame
            if ( o == null || o.GetComponent<ToggleInvert>() == null || o.GetComponent<AddedOption>() != null ) { continue; }

            // everything below moves up by the same amount : the next one into its place
            if ( i + 1 < menu.options.Count ) {
                float up = ( (RectTransform)o.transform ).anchoredPosition.y -
                           ( (RectTransform)menu.options[i + 1].transform ).anchoredPosition.y;

                for ( int j = i + 1; j < menu.options.Count; j++ ) {
                    var a = (RectTransform)menu.options[j].transform;
                    a.anchoredPosition += new Vector2( 0 , up );
                }
            }

            o.Deactivate();
            o.gameObject.SetActive( false );
            menu.options.RemoveAt( i );

            if ( menu.currentOption > i ) { menu.currentOption--; }
            if ( menu.currentOption >= menu.options.Count ) { menu.currentOption = 0; }
            if ( menu.options.Count > 0 ) { menu.options[menu.currentOption].Activate(); }
        }
    }


    // the added options are smaller than the menu's own , so they all fit
    public const float Compact = .65f;

    // a copy of the menu's last option , as a bare label one gap below it , added to the menu.
    // Its events are empty : set them.
    public static MenuOption CloneLastOption( OptionsMenu menu , string name )
    {
        var last = menu.options[menu.options.Count - 1];
        var lastAdded = last.GetComponent<AddedOption>(); // null : last is one of the menu's own
        var go   = Instantiate( last.gameObject , last.transform.parent );
        go.name  = name;

        // a bare label : no check marks or toggles from the copied option
        for ( int i = go.transform.childCount - 1; i >= 0; i-- ) { Destroy( go.transform.GetChild( i ).gameObject ); }
        foreach ( var mb in go.GetComponents<MonoBehaviour>() ) {
            if ( !( mb is MenuOption ) && !( mb is TMP_Text ) ) { Destroy( mb ); }
        }

        // the menu's own gap ( between its last two options ) , smaller for the added ones
        var lastRt = (RectTransform)last.transform;
        float gap;
        if ( lastAdded != null ) {
            gap = lastAdded.gap;
        } else {
            float ownGap = 50;
            if ( menu.options.Count > 1 ) {
                ownGap = Mathf.Abs( ( (RectTransform)menu.options[menu.options.Count - 2].transform ).anchoredPosition.y - lastRt.anchoredPosition.y );
            }
            gap = ownGap * Compact;

            var tmp = go.GetComponent<TMP_Text>();
            if ( tmp != null ) { tmp.fontSize *= Compact; tmp.fontSizeMin *= Compact; tmp.fontSizeMax *= Compact; }
        }

        // the first one sits half a big gap + half a small one down
        float step = lastAdded != null ? gap : ( gap / Compact + gap ) * .5f;
        ( (RectTransform)go.transform ).anchoredPosition = lastRt.anchoredPosition - new Vector2( 0 , step );
        go.AddComponent<AddedOption>().gap = gap;

        var option = go.GetComponent<MenuOption>();
        option.selectEvents   = new UnityEvent[0];
        option.deselectEvents = new UnityEvent[0];
        option.dLeftEvents    = new UnityEvent[0];
        option.dRightEvents   = new UnityEvent[0];

        menu.options.Add( option );
        option.Deactivate();
        return option;
    }

    public static UnityEvent Event( UnityAction a )
    {
        var e = new UnityEvent();
        e.AddListener( a );
        return e;
    }
}
