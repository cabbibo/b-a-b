using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class CurveMaterialController : MonoBehaviour
{
    public float direction;
    public float saturation;
    public float lightness;
    public float amount;
    public float hue;

    [Tooltip( "Amount counts from the curve's other end ( set going off : it erases from where it started , following " +
              "along the way it came on , not shrinking back )" )]
    public bool fadeFromOtherEnd;

    [Tooltip( "How fast 'amount' goes 0 -> 1 in LerpOn (amount per second)" )]
    public float lerpOnSpeed = 1;

    [Tooltip( "How fast 'amount' goes 1 -> 0 in LerpOff (amount per second)" )]
    public float lerpOffSpeed = 1;

    Coroutine lerpRoutine;


    // Call these (e.g. from UnityEvents). Starting one stops the other, picking up from the current amount.
    public void LerpOn()
    {
        StartLerp( lerpOn() );
    }

    public void LerpOff()
    {
        StartLerp( lerpOff() );
    }

    void StartLerp( IEnumerator routine )
    {
        if ( lerpRoutine != null ) {
            StopCoroutine( lerpRoutine );
        }

        lerpRoutine = StartCoroutine( routine );
    }

    IEnumerator lerpOn()
    {
        while (amount < 1) {
            amount = Mathf.MoveTowards( amount , 1 , lerpOnSpeed * Time.deltaTime );
            yield return null;
        }

        lerpRoutine = null;
    }

    IEnumerator lerpOff()
    {
        while (amount > 0) {
            amount = Mathf.MoveTowards( amount , 0 , lerpOffSpeed * Time.deltaTime );
            yield return null;
        }

        lerpRoutine = null;
    }


    // Start is called before the first frame update
    void Start()
    {
        
    }

    MaterialPropertyBlock mpb;
    new Renderer renderer;


    // Update is called once per frame
    void Update()
    {

        if( mpb == null ){
            mpb = new MaterialPropertyBlock();
            renderer = GetComponent<Renderer>();
        }


        renderer.GetPropertyBlock(mpb); // ( keeping what else is on it : a crystal drop look's hue )
        mpb.SetFloat("_Saturation",saturation);
        mpb.SetFloat("_Amount",amount);
        mpb.SetFloat("_Lightness",lightness);
        mpb.SetFloat("_Hue",hue);
        mpb.SetFloat("_FadeOtherEnd",fadeFromOtherEnd ? 1 : 0);

        renderer.SetPropertyBlock(mpb);
    
    
    }
}
