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

    // an island's text material ( ScenePostSettings' Text Material ) , null puts each text's own back
    Material ownLarge, ownSmall, ownInfo;
    public void SetMaterial(Material m)
    {
        if (ownLarge == null) { ownLarge = textLarge.fontSharedMaterial; ownSmall = textSmall.fontSharedMaterial; ownInfo = textInfo.fontSharedMaterial; }
        textLarge.fontSharedMaterial = m != null ? m : ownLarge;
        textSmall.fontSharedMaterial = m != null ? m : ownSmall;
        textInfo.fontSharedMaterial = m != null ? m : ownInfo;
    }

    // an island's own font ( ScenePostSettings' Text Font ) drawn with m ( null = the font's default material ) ,
    // a null font puts each text's own font and material back
    TMPro.TMP_FontAsset ownLargeFont, ownSmallFont, ownInfoFont;
    public TMPro.TMP_FontAsset OwnInfoFont => ownInfoFont != null ? ownInfoFont : textInfo.font;
    public void SetFont(TMPro.TMP_FontAsset f, Material m)
    {
        if (ownLargeFont == null) { ownLargeFont = textLarge.font; ownSmallFont = textSmall.font; ownInfoFont = textInfo.font; }
        if (ownLarge == null) { ownLarge = textLarge.fontSharedMaterial; ownSmall = textSmall.fontSharedMaterial; ownInfo = textInfo.fontSharedMaterial; }
        textLarge.font = f != null ? f : ownLargeFont;
        textSmall.font = f != null ? f : ownSmallFont;
        textInfo.font = f != null ? f : ownInfoFont;
        if (f == null) { SetMaterial(null); return; }
        if (m == null) m = f.material;
        textLarge.fontSharedMaterial = m;
        textSmall.fontSharedMaterial = m;
        textInfo.fontSharedMaterial = m;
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

    // "X : Continue" for anything waiting on X ( cut scenes , crystal drops , leaderboards ) : small , bottom right ,
    // on an overlay canvas so it's drawn after the post ( like the menu ) . Made the first time , in Prompt Font ( else the menu's )
    [Header("Prompt")]
    public float promptSize = 26;
    public Vector2 promptMargin = new Vector2(40, 32);
    public Color promptColor = new Color(1, 1, 1, .85f);
    [Tooltip("The prompt's font ( its own material comes with it ) . Empty = the menu's")]
    public TMPro.TMP_FontAsset promptFont;

    [Tooltip("A prompt with Fast Forward / Rewind in it shows this long , then fades ( holding one of its buttons keeps it up , that line bigger )")]
    public float promptFadeAfter = 3;
    public float promptFadeTime = .75f;
    [Tooltip("How much bigger the line of the button being held is")]
    public float promptHeldSize = 1.3f;

    TMPro.TextMeshProUGUI prompt;
    string promptText;
    string[] promptLines;
    bool promptFades;
    float promptShownAt;

    public void ShowPrompt(string text)
    {
        if (prompt == null) MakePrompt();
        if (text != promptText || !prompt.enabled || promptHiding) promptShownAt = Time.unscaledTime; // ( the same one again keeps its clock )
        promptHiding = false;
        promptText = text;
        promptLines = text.Split(new[] { " || " }, System.StringSplitOptions.None); // ( each button on its own line )
        promptFades = text.Contains("Fast Forward") || text.Contains("Rewind");
        prompt.text = string.Join("\n", promptLines);
        prompt.fontSize = promptSize; // ( each time : changed in the inspector , it follows )
        prompt.color = promptColor;
        if (promptFont != null && prompt.font != promptFont) prompt.font = promptFont;
        prompt.enabled = true;
    }

    // fading prompts : the held button's line bigger , the whole thing fading Prompt Fade After seconds after it
    // showed ( or after letting go )
    void Update()
    {
        if (prompt == null || !prompt.enabled || !promptFades) return;

        var input = God.instance != null ? God.input : null;
        bool anyHeld = false;
        var lines = new string[promptLines.Length];
        for (int i = 0; i < promptLines.Length; i++)
        {
            bool held = input != null && PromptHeld(promptLines[i], input);
            anyHeld |= held;
            lines[i] = held ? "<size=" + Mathf.RoundToInt(promptHeldSize * 100) + "%>" + promptLines[i] + "</size>" : promptLines[i];
        }
        if (anyHeld && !promptHiding) promptShownAt = Time.unscaledTime;

        string text = string.Join("\n", lines);
        if (prompt.text != text) prompt.text = text;

        float fade = 1 - Mathf.Clamp01((Time.unscaledTime - promptShownAt - promptFadeAfter) / Mathf.Max(promptFadeTime, .01f));
        if (promptHiding)
        {
            fade = Mathf.Min(fade, 1 - Mathf.Clamp01((Time.unscaledTime - promptHideAt) / Mathf.Max(promptFadeTime, .01f)));
            if (fade <= 0) { promptHiding = false; prompt.enabled = false; return; }
        }
        var c = promptColor;
        c.a *= fade;
        prompt.color = c;
    }

    // the button a prompt line is for ( "X : ..." , "O : ..." )
    static bool PromptHeld(string line, ControllerTest input)
    {
        line = line.TrimStart();
        if (line.StartsWith("X")) return input.x;
        if (line.StartsWith("O")) return input.circle;
        if (line.StartsWith("[]") || line.StartsWith("□")) return input.square;
        if (line.StartsWith("/\\") || line.StartsWith("△")) return input.triangle;
        return false;
    }

    // a fading one ( Fast Forward / Rewind ) fades out over Prompt Fade Time , the rest go straight away
    bool promptHiding;
    float promptHideAt;
    public void HidePrompt()
    {
        if (prompt == null || !prompt.enabled) return;
        if (promptFades && Application.isPlaying)
        {
            if (!promptHiding) { promptHiding = true; promptHideAt = Time.unscaledTime; }
            return;
        }
        prompt.enabled = false;
    }

    void MakePrompt()
    {
        var go = new GameObject("Prompt Canvas");
        if (!Application.isPlaying) go.hideFlags = HideFlags.DontSave; // ( the slide preview , SlideEditor )
        go.transform.SetParent(transform, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = go.AddComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 1;

        var t = new GameObject("Prompt").AddComponent<TMPro.TextMeshProUGUI>();
        t.transform.SetParent(go.transform, false);
        t.gameObject.hideFlags = go.hideFlags;
        var r = t.rectTransform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 0);
        r.anchoredPosition = new Vector2(-promptMargin.x, promptMargin.y);
        r.sizeDelta = new Vector2(900, 300); // ( room for a few lines , growing up from the bottom )
        t.alignment = TMPro.TextAlignmentOptions.BottomRight;
        t.fontSize = promptSize;
        t.color = promptColor;
        t.raycastTarget = false;

        var menuText = promptFont == null && God.instance != null && God.menu != null ? God.menu.GetComponentInChildren<TMPro.TextMeshProUGUI>(true) : null;
        if (promptFont != null) t.font = promptFont;
        else if (menuText != null) t.font = menuText.font;

        prompt = t;
    }

    // a slide's text out in the scene : at the spot , its scale times the text's usual size
    public void PlaceInfoText(Transform spot)
    {
        StickToCamera(false); // ( off the camera , if it was )
        textInfo.transform.SetPositionAndRotation(spot.position, spot.rotation);
        textInfo.transform.localScale = infoHomeScale * spot.lossyScale.x;
    }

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
