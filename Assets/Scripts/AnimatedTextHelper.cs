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

        textFile   - optional. one .txt with a line of underscores ( ___ or more ) between each
                     section. section 0 goes in text 0, section 1 in text 1, ... ( hierarchy order )
                     leave empty to keep whatever the texts already say.

        section    - optional. so one file can hold every cut scene in a scene : a line starting with #
                     names a section ( # Start Animation ), it runs till the next # line. only that
                     section is used ( split on underscores as above ). empty = the whole file

            # Start Animation
            first text
            ___
            second text

            # Second Cut Scene
            ...

        the Copy Texts As Section button : copies what the texts say now in that
        format, to paste into the file.

*/
[ExecuteAlways]
public class AnimatedTextHelper : MonoBehaviour
{
    public int activeID = 0;

    [Tooltip("All of them on, whatever activeID is ( for laying them out )")]
    public bool showAll;

    public float fadeTime = .5f;

    [Range(0, 1)]
    public float visibility = 1;

    [Tooltip("Found under this object if empty ( in hierarchy order )")]
    public TMP_Text[] texts;

    [Tooltip("Optional : one text file, sections split by a line of underscores ( ___ ), fills the texts in order")]
    public TextAsset textFile;

    [Tooltip("Optional : which # section of the text file ( empty = the whole file )")]
    public string section;

    float[] fades = new float[0];
    float lastTime;

    TextAsset loadedFile;
    string loadedText;
    string loadedSection;

    private void OnEnable()
    {
        Collect();
        loadedFile = null; // force a reload
        LoadTextFile();
        lastTime = Time.realtimeSinceStartup;

        // start already showing the right one, no fade
        for (int i = 0; i < fades.Length; i++)
        {
            fades[i] = showAll || i == activeID ? 1 : 0;
        }

        Apply();
    }

    // which text, by ID ( for UnityEvents )
    public void SetActive(int id)
    {
        activeID = id;
    }

    void Collect()
    {
        if (texts == null || texts.Length == 0)
        {
            texts = GetComponentsInChildren<TMP_Text>(true);
        }

        if (fades.Length != texts.Length)
        {
            fades = new float[texts.Length];
        }
    }

    // splits textFile on underscore lines and puts each section in its text
    void LoadTextFile()
    {
        if (textFile == null)
        {
            loadedFile = null;
            return;
        }

        string raw = textFile.text;

        // only redo it when the file ( or what's in it, edited in edit mode ) changed
        if (textFile == loadedFile && raw == loadedText && section == loadedSection)
        {
            return;
        }

        loadedFile = textFile;
        loadedText = raw;
        loadedSection = section;

        if (!string.IsNullOrWhiteSpace(section))
        {
            raw = Section(raw, section);

            if (raw == null)
            {
                Debug.LogWarning($"AnimatedTextHelper ( {name} ) : {textFile.name} has no # {section} section", this);
                return;
            }
        }

        string[] sections = Split(raw);

        for (int i = 0; i < texts.Length && i < sections.Length; i++)
        {
            if (texts[i] != null && texts[i].text != sections[i])
            {
                texts[i].text = sections[i];
            }
        }

        if (sections.Length != texts.Length)
        {
            Debug.LogWarning($"AnimatedTextHelper ( {name} ) : {textFile.name} has {sections.Length} sections but there are {texts.Length} texts", this);
        }
    }

    // the lines under "# sectionName" till the next # line ( null if there isn't one )
    public static string Section(string raw, string sectionName)
    {
        string[] lines = raw.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

        var found = new System.Text.StringBuilder();
        bool inside = false, any = false;

        foreach (string line in lines)
        {
            string t = line.Trim();

            if (t.StartsWith("#"))
            {
                inside = string.Equals(t.TrimStart('#').Trim(), sectionName.Trim(), System.StringComparison.OrdinalIgnoreCase);
                any |= inside;
                continue;
            }

            if (inside)
            {
                found.Append(line).Append('\n');
            }
        }

        return any ? found.ToString().Trim('\n') : null;
    }

#if UNITY_EDITOR
    // names each text "04 But it wasn't like before" ( its ID + its first line ) and puts them in ID order
    // in the hierarchy ( after anything else under the same parent ). Undoable
    [EasyButtons.Button("Name And Order Texts")]
    public void NameAndOrderTexts()
    {
        Collect();

        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] == null) continue;

            string line = texts[i].text.Replace("\r", "").Split('\n')[0].Trim();
            line = System.Text.RegularExpressions.Regex.Replace(line, "<.*?>", ""); // ( no rich text tags )
            if (line.Length > 40) line = line.Substring(0, 40).Trim() + "...";

            var t = texts[i].transform;
            UnityEditor.Undo.RecordObject(t.gameObject, "Name And Order Texts");
            t.gameObject.name = i.ToString("00") + " " + line;
            UnityEditor.Undo.SetTransformParent(t, t.parent, "Name And Order Texts"); // ( records the order )
            t.SetAsLastSibling();
        }

        Debug.Log($"AnimatedTextHelper ( {name} ) : named and ordered {texts.Length} texts", this);
    }
#endif

    // what the texts say now, as a section to paste into a text file
    [EasyButtons.Button("Copy Texts As Section")]
    public void CopyTextsAsSection()
    {
        Collect();

        var sb = new System.Text.StringBuilder("# " + (string.IsNullOrWhiteSpace(section) ? name : section) + "\n");
        for (int i = 0; i < texts.Length; i++)
        {
            if (i > 0) sb.Append("____\n");
            sb.Append(texts[i] != null ? texts[i].text : "").Append('\n');
        }

        GUIUtility.systemCopyBuffer = sb.ToString();
        Debug.Log($"AnimatedTextHelper ( {name} ) : copied {texts.Length} texts as a section", this);
    }

    public static string[] Split(string raw)
    {
        string[] lines = raw.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

        var sections = new System.Collections.Generic.List<string>();
        var current = new System.Text.StringBuilder();

        void Finish()
        {
            sections.Add(current.ToString().Trim('\n'));
            current.Clear();
        }

        foreach (string line in lines)
        {
            string t = line.Trim();

            // a line that's only underscores ( 3+ ) splits sections
            if (t.Length >= 3 && t.Trim('_').Length == 0)
            {
                Finish();
                continue;
            }

            if (current.Length > 0)
            {
                current.Append('\n');
            }
            current.Append(line);
        }

        Finish();

        // a trailing separator / blank end shouldn't make an empty last section
        if (sections.Count > 1 && sections[sections.Count - 1].Length == 0)
        {
            sections.RemoveAt(sections.Count - 1);
        }

        return sections.ToArray();
    }

    private void Update()
    {
        Collect();

        // in edit mode keep checking so editing the .txt shows up straight away
        if (!Application.isPlaying || textFile != loadedFile)
        {
            LoadTextFile();
        }

        // real time, so it fades the same in edit mode
        float now = Time.realtimeSinceStartup;
        float dt = Mathf.Clamp(now - lastTime, 0, .1f);
        lastTime = now;

        float step = fadeTime > 0 ? dt / fadeTime : 1;
        bool moving = false;

        for (int i = 0; i < fades.Length; i++)
        {
            float target = showAll || i == activeID ? 1 : 0;
            float next = Mathf.MoveTowards(fades[i], target, step);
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
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] == null)
            {
                continue;
            }

            float a = fades[i] * visibility;
            texts[i].alpha = a;
            texts[i].enabled = a > .001f; // fully out : not drawn at all
        }
    }
}
