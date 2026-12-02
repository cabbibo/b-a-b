using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;
public class TextManager : MonoBehaviour
{


    public TMPro.TextMeshPro textLarge;
    public TMPro.TextMeshPro textSmall;
    public TMPro.TextMeshPro textInfo;


    public Transform tmpTextTransform;

    public void OnEnable()
    {
        SetLargeText("");
        SetSmallText("");
        SetInfoText("");

    }

    public void SetLargeText(string text)
    {
        CalculateTextPosition(God.camera.transform, 1.5f);
        textLarge.transform.position = tmpTextTransform.position;
        textLarge.transform.rotation = tmpTextTransform.rotation;
        textLarge.text = text;
    }

    public void SetSmallText(string text)
    {
        CalculateTextPosition(God.camera.transform, 1.5f);
        textSmall.transform.position = tmpTextTransform.position;
        textSmall.transform.rotation = tmpTextTransform.rotation;
        textSmall.text = text;
    }

    public void SetInfoText(string text)
    {
        CalculateTextPosition(God.camera.transform, 1.5f);
        textInfo.transform.position = tmpTextTransform.position;
        textInfo.transform.rotation = tmpTextTransform.rotation;
        textInfo.text = text;
    }



    public void SetLargeText(string text, Transform t)
    {
        CalculateTextPosition(t, 1.5f);
        textLarge.transform.position = tmpTextTransform.position;
        textLarge.transform.rotation = tmpTextTransform.rotation;
        textLarge.text = text;
    }

    public void SetSmallText(string text, Transform t)
    {
        CalculateTextPosition(t, 1.5f);
        textSmall.transform.position = tmpTextTransform.position;
        textSmall.transform.rotation = tmpTextTransform.rotation;
        textSmall.text = text;
    }

    public void SetInfoText(string text, Transform t)
    {
        CalculateTextPosition(t, 1.5f);
        textInfo.transform.position = tmpTextTransform.position;
        textInfo.transform.rotation = tmpTextTransform.rotation;

        textInfo.text = text;
    }

    // slides : the text rides on the camera so it stays readable while the camera moves / orbits
    // ( for now, can move back out to the slides later )
    public float slideTextScale = 1; // tweak how much of the screen the slide text fills

    Transform infoHome;
    Transform largeHome;
    Vector3   infoHomeScale;
    Vector3   largeHomeScale;
    Vector3   infoWorldScale;  // how big they are in the world normally, kept the same on the camera
    Vector3   largeWorldScale;

    public void StickToCamera(bool on)
    {
        if (infoHome == null) { infoHome = textInfo.transform.parent; infoHomeScale = textInfo.transform.localScale; infoWorldScale = textInfo.transform.lossyScale; }
        if (largeHome == null) { largeHome = textLarge.transform.parent; largeHomeScale = textLarge.transform.localScale; largeWorldScale = textLarge.transform.lossyScale; }

        StickToCamera(textInfo.transform, infoHome, infoHomeScale, infoWorldScale, on);
        StickToCamera(textLarge.transform, largeHome, largeHomeScale, largeWorldScale, on);
    }

    void StickToCamera(Transform t, Transform home, Vector3 homeScale, Vector3 worldScale, bool on)
    {
        var cam = God.camera.transform;

        if (on)
        {
            // the camera itself is scaled ( ~143 ), so undo that : 1.5 world units out, at the
            // same world size the text always had ( same as before it rode on the camera )
            float camScale = Mathf.Max(cam.lossyScale.x, .0001f);

            t.SetParent(cam, false);
            t.localPosition = Vector3.forward * 1.5f / camScale;
            t.localRotation = Quaternion.identity;
            t.localScale = worldScale * slideTextScale / camScale;
        }
        else if (t.parent == cam)
        {
            t.SetParent(home, true);
            t.localScale = homeScale;
        }
    }

    public void CalculateTextPosition(Transform lookFrom, float distance)
    {
        tmpTextTransform.position = lookFrom.position + lookFrom.forward * distance;
        tmpTextTransform.rotation = lookFrom.rotation;

    }




}
