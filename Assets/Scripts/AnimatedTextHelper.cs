using TMPro;
using UnityEngine;

/*

    Put on a parent with TextMeshPro texts under it. Set activeID ( from code, an event, or animated
    on a Timeline ) and that text fades in while the others fade out, so animations don't have to
    turn texts on and off themselves.

        activeID   - which text ( in hierarchy order, 0 first ). -1 = none
        showAll    - all of them on ( for laying them out )
        fadeTime   - seconds to fade in / out
        visibility - 0 - 1 on top of it all ( animate it to fade the whole lot )

    Works in edit mode too ( scrubbing a Timeline shows it ).

*/
[ExecuteAlways]
public class AnimatedTextHelper : MonoBehaviour
{
    public int activeID = 0;

    [Tooltip( "All of them on, whatever activeID is ( for laying them out )" )]
    public bool showAll;

    public float fadeTime = .5f;

    [Range( 0 , 1 )]
    public float visibility = 1;

    [Tooltip( "Found under this object if empty ( in hierarchy order )" )]
    public TMP_Text[] texts;

    float[] fades = new float[0];
    float   lastTime;

    private void OnEnable()
    {
        Collect();
        lastTime = Time.realtimeSinceStartup;

        // start already showing the right one, no fade
        for ( int i = 0; i < fades.Length; i++ ) {
            fades[i] = showAll || i == activeID ? 1 : 0;
        }

        Apply();
    }

    // which text, by ID ( for UnityEvents )
    public void SetActive( int id )
    {
        activeID = id;
    }

    void Collect()
    {
        if ( texts == null || texts.Length == 0 ) {
            texts = GetComponentsInChildren<TMP_Text>( true );
        }

        if ( fades.Length != texts.Length ) {
            fades = new float[texts.Length];
        }
    }

    private void Update()
    {
        Collect();

        // real time, so it fades the same in edit mode
        float now = Time.realtimeSinceStartup;
        float dt = Mathf.Clamp( now - lastTime , 0 , .1f );
        lastTime = now;

        float step = fadeTime > 0 ? dt / fadeTime : 1;
        bool moving = false;

        for ( int i = 0; i < fades.Length; i++ ) {
            float target = showAll || i == activeID ? 1 : 0;
            float next = Mathf.MoveTowards( fades[i] , target , step );
            moving |= next != target;
            fades[i] = next;
        }

        Apply();

#if UNITY_EDITOR
        // keep fading in edit mode ( it only updates when something changes otherwise )
        if ( moving && !Application.isPlaying ) {
            UnityEditor.EditorApplication.QueuePlayerLoopUpdate();
        }
#endif
    }

    void Apply()
    {
        for ( int i = 0; i < texts.Length; i++ ) {
            if ( texts[i] == null ) {
                continue;
            }

            float a = fades[i] * visibility;
            texts[i].alpha = a;
            texts[i].enabled = a > .001f; // fully out : not drawn at all
        }
    }
}
