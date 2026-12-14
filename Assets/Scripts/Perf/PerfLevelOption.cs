using UnityEngine;
using UnityEngine.Events;
using TMPro;
using WrenUtils;

// "Quality : < Medium >" in the Options menu. Select or d-right goes up a level , d-left down.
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
        if ( text != null ) { text.text = label + " : < " + PerfController.current + " >"; }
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

        var last = menu.options[menu.options.Count - 1];
        var go   = Instantiate( last.gameObject , last.transform.parent );
        go.name  = "Quality";

        // a bare label : no check marks or toggles from the copied option
        for ( int i = go.transform.childCount - 1; i >= 0; i-- ) { Destroy( go.transform.GetChild( i ).gameObject ); }
        foreach ( var mb in go.GetComponents<MonoBehaviour>() ) {
            if ( !( mb is MenuOption ) && !( mb is TMP_Text ) ) { Destroy( mb ); }
        }

        // one gap below the last option ( the gap between the last two , if there are two )
        var lastRt = (RectTransform)last.transform;
        float gap  = 50;
        if ( menu.options.Count > 1 ) {
            gap = Mathf.Abs( ( (RectTransform)menu.options[menu.options.Count - 2].transform ).anchoredPosition.y - lastRt.anchoredPosition.y );
        }
        ( (RectTransform)go.transform ).anchoredPosition = lastRt.anchoredPosition - new Vector2( 0 , gap );

        var perf   = go.AddComponent<PerfLevelOption>();
        var option = go.GetComponent<MenuOption>();

        option.selectEvents   = new[] { Event( perf.Next  ) };
        option.deselectEvents = new UnityEvent[0];
        option.dLeftEvents    = new[] { Event( perf.Left  ) };
        option.dRightEvents   = new[] { Event( perf.Right ) };

        menu.options.Add( option );
        option.Deactivate();
    }

    static UnityEvent Event( UnityAction a )
    {
        var e = new UnityEvent();
        e.AddListener( a );
        return e;
    }
}
