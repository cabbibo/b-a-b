using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;


using TMPro;
public class MenuOption : MonoBehaviour
{

    
    public UnityEvent[] selectEvents;
    public UnityEvent[] deselectEvents;
    public UnityEvent[] dLeftEvents;
    public UnityEvent[] dRightEvents;

    public Color onColor;
    public Color offColor;


    public TextMeshProUGUI text;

    public void OnEnable(){
        text = GetComponent<TextMeshProUGUI>();
    }
    public void Select(){
        for( var i = 0; i < selectEvents.Length; i++ ){
            selectEvents[i].Invoke();
        }
    }

    public void Deselect(){
        for( var i = 0; i < deselectEvents.Length; i++ ){
            deselectEvents[i].Invoke();
        }
    }

    [Tooltip( "How much bigger the selected option is" )]
    public float selectedScale = 1.3f;
    [Tooltip( "The selected option breathing , ever so slightly ( fraction of its size , and how fast )" )]
    public float oscillateAmount = .02f;
    public float oscillateSpeed = 2;
    [Tooltip( "The selected option rocking round the axis facing the camera , degrees each way ( and how fast )" )]
    public float rockDegrees = 0; // ( off : tilting through the opal's screen fixed pattern looked like the letters warping )
    public float rockSpeed = 1.3f;

    bool active;
    Vector3 baseScale;
    Quaternion baseRotation;
    bool hasBaseScale;

    public void Activate(){
        text.color = onColor;
        active = true;
    }

    public void Deactivate(){
        // ( solid : the grey's what dims it , the opal text reads it . Some Off Colors were see-through , those
        // options looked fainter than the rest )
        var off = offColor;
        off.a = onColor.a;
        text.color = off;
        active = false;
        if( hasBaseScale ){ transform.localScale = baseScale; transform.localRotation = baseRotation; }
    }

    // ( only playing : the menu sets itself up in edit mode too , and the size would get saved )
    void Update(){
        if( !Application.isPlaying || !active ) return;
        if( !hasBaseScale ){ baseScale = transform.localScale; baseRotation = transform.localRotation; hasBaseScale = true; }
        float s = selectedScale * ( 1 + Mathf.Sin( Time.unscaledTime * oscillateSpeed ) * oscillateAmount );
        transform.localScale = baseScale * s;
        transform.localRotation = baseRotation * Quaternion.Euler( 0 , 0 , Mathf.Sin( Time.unscaledTime * rockSpeed ) * rockDegrees );
    }


    public void DLeft(){
        for( var i = 0; i < dLeftEvents.Length; i++ ){
            dLeftEvents[i].Invoke();
        }
    }

    public void DRight(){
        for( var i = 0; i < dRightEvents.Length; i++ ){
            dRightEvents[i].Invoke();
        }
    }

}
