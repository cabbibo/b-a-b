using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using WrenUtils;

public class MenuController : MonoBehaviour
{

    public AudioClip selectSound;
    public AudioClip deselectSound;
    public AudioClip startSound;
    public AudioClip menuOpenSound;
    public AudioClip menuCloseSound;
    public AudioClip highlightSound;


    public MenuSelector mainMenu;
    public OptionsMenu optionsMenu;
    public GameObject credits;
    public OptionsMenu exitMenu;
    public OptionsMenu startMenu;

    public Canvas canvas;

    public bool menuOn;

    // public bool autoLoad = true;

    public string currentMenu = "";

    [Header("Menu Post")]
    [Tooltip("Post processing while the menu is up ( at the loading area ) . Empty = the Loading Area's ( the loading look )")]
    public PostParameters menuPostParameters;

    [Tooltip("Post processing on just the menu ( its text , not the world behind ) while it's up : a Post-processing " +
             "Profile ( Create > Post-processing Profile ) , add any effects to it . Empty = none ( the Menu GUI Post " +
             "component next to this does it , in edit mode too )")]
    public UnityEngine.Rendering.PostProcessing.PostProcessProfile guiPostProfile;
    [Range(0, 1)] public float guiPostWeight = 1;

    // the menu text's opal ( Bird Opal ) : the selected option is white , the rest grey , and the shader picks
    // these by that . Set on the menu text's material ( the font's own , so it's kept )
    [Header("Menu Text")]
    [Tooltip("Empty = the menu text's own material")]
    public Material menuTextMaterial;
    [Range(0, 1)] public float selectedDarkness = 0;
    [Range(-1, 4)] public float selectedContrast = 0;
    [Range(0, 4)] public float selectedBrightness = 1.6f;
    [Range(0, 1)] public float unselectedDarkness = .85f;
    [Range(-1, 4)] public float unselectedContrast = 0;
    [Range(0, 4)] public float unselectedBrightness = 1;
    [Tooltip("The tutorial prompts' text ( COLLECT , FLAP ... ) : a copy of the menu text's , kept the same , but always the selected look whatever colour it's given")]
    public Material tutorialTextMaterial;
    [Tooltip("The tutorial's images ( the controller's outline , its yellow buttons / sticks / arrows ) : UI/Bird Opal , its opal kept the same as the menu text's ( bright images the selected look , dark ones the unselected )")]
    public Material tutorialImageMaterial;
    [Tooltip("The tutorial images' opal patch size against the text's ( 1 = the same , above 1 = bigger patches )")]
    [Range(.1f, 4)] public float tutorialImageOpalSize = 1.6f;
    [Tooltip("The tutorial images' shimmer speed against the text's ( 1 = the same )")]
    [Range(0, 4)] public float tutorialImageShimmerSpeed = 1;
    [Tooltip("The controller's outline : a copy of the tutorial image material , kept the same , but this much as bright")]
    public Material tutorialOutlineMaterial;
    [Range(0, 2)] public float tutorialOutlineBrightness = .7f;
    [Tooltip("The outline's darkness and contrast : high = almost black , only little glints of fire")]
    [Range(0, 1)] public float tutorialOutlineDarkness = .95f;
    [Range(-1, 8)] public float tutorialOutlineContrast = 2;
    [Tooltip("The outline's fire ( the glints ) : the contrast blows up anything over 1 , so keep it low")]
    [Range(0, 8)] public float tutorialOutlineFire = 1;
    [Tooltip("The outline's opal patch size and shimmer speed against the text's ( 1 = the same )")]
    [Range(.1f, 4)] public float tutorialOutlineOpalSize = 1.6f;
    [Range(0, 4)] public float tutorialOutlineShimmerSpeed = 1;

    Material MenuTextMaterial
    {
        get
        {
            if (menuTextMaterial != null) return menuTextMaterial;
            var t = canvas != null ? canvas.GetComponentInChildren<TMPro.TMP_Text>(true) : null;
            return t != null ? t.fontSharedMaterial : null;
        }
    }

    void ApplyMenuText()
    {
        var m = MenuTextMaterial;
        if (m == null || !m.HasProperty("_OpalDimDarkness")) return;
        m.SetFloat("_OpalDarkness", selectedDarkness);
        m.SetFloat("_OpalLitContrast", selectedContrast);
        m.SetFloat("_OpalLitBrightness", selectedBrightness);
        m.SetFloat("_OpalDimDarkness", unselectedDarkness);
        m.SetFloat("_OpalDimContrast", unselectedContrast);
        m.SetFloat("_OpalDimBrightness", unselectedBrightness);
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(m);
#endif

        // the tutorial's images : every _Opal value the menu text has ( and its version )
        var im = tutorialImageMaterial;
        if (im != null && im != m)
        {
            var sh = m.shader;
            for (int i = 0; i < sh.GetPropertyCount(); i++)
            {
                string n = sh.GetPropertyName(i);
                if (!n.StartsWith("_Opal") || !im.HasProperty(n)) continue;
                var type = sh.GetPropertyType(i);
                if (type == UnityEngine.Rendering.ShaderPropertyType.Color || type == UnityEngine.Rendering.ShaderPropertyType.Vector) im.SetVector(n, m.GetVector(n));
                else if (type == UnityEngine.Rendering.ShaderPropertyType.Float || type == UnityEngine.Rendering.ShaderPropertyType.Range) im.SetFloat(n, m.GetFloat(n));
            }
            foreach (var k in new[] { "_OPAL_FIRE", "_OPAL_CRYSTAL", "_OPAL_BLACK" })
            {
                if (m.IsKeywordEnabled(k)) im.EnableKeyword(k); else im.DisableKeyword(k);
            }
            if (m.HasProperty("_OpalScreenScale")) im.SetFloat("_OpalScreenScale", m.GetFloat("_OpalScreenScale") / Mathf.Max(tutorialImageOpalSize, .01f));
            im.SetFloat("_OpalShimmerSpeed", m.GetFloat("_OpalShimmerSpeed") * tutorialImageShimmerSpeed);
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(im);
#endif

            // the outline : the images' , dimmer
            var o = tutorialOutlineMaterial;
            if (o != null && o != im)
            {
                o.CopyPropertiesFromMaterial(im);
                o.SetFloat("_OpalLitBrightness", im.GetFloat("_OpalLitBrightness") * tutorialOutlineBrightness);
                o.SetFloat("_OpalDimBrightness", im.GetFloat("_OpalDimBrightness") * tutorialOutlineBrightness);
                o.SetFloat("_OpalDarkness", tutorialOutlineDarkness);
                o.SetFloat("_OpalDimDarkness", tutorialOutlineDarkness);
                o.SetFloat("_OpalLitContrast", tutorialOutlineContrast);
                o.SetFloat("_OpalDimContrast", tutorialOutlineContrast);
                o.SetFloat("_OpalFire", tutorialOutlineFire);
                o.SetFloat("_OpalScreenScale", m.GetFloat("_OpalScreenScale") / Mathf.Max(tutorialOutlineOpalSize, .01f));
                o.SetFloat("_OpalShimmerSpeed", m.GetFloat("_OpalShimmerSpeed") * tutorialOutlineShimmerSpeed);
#if UNITY_EDITOR
                UnityEditor.EditorUtility.SetDirty(o);
#endif
            }
        }

        // the tutorial's : the menu's , but grey / coloured text ( the prompts pulse their colour ) looks selected too
        var t = tutorialTextMaterial;
        if (t == null || t == m) return;
        t.CopyPropertiesFromMaterial(m);
        t.SetFloat("_OpalDimDarkness", selectedDarkness);
        t.SetFloat("_OpalDimContrast", selectedContrast);
        t.SetFloat("_OpalDimBrightness", selectedBrightness);
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(t);
#endif
    }

    // ( dragging a slider , playing or not )
    void OnValidate()
    {
        ApplyMenuText();
    }

    // Start is called before the first frame update

    void OnEnable()
    {
        God.audio.Play(menuOpenSound);
        TurnMenuOn();
    }

    // Update is called once per frame
    void Update()
    {


        // a load from the menu is going : the menu's already hidden , and stays shut until it's done
        if (loadingFromMenu)
        {
            return;
        }

        // can only do this if we aren't in the middle of fading!
        if (God.input.menuPressed && God.wren != null)
        {


            // if our menu is off, we turn it on!
            if (!menuOn)
            {

                TurnMenuOn();

            }
            else
            {

                // If we are in main menu, going 'back'
                // will take us out of the menu
                if (currentMenu == "main")
                {


                    OnContinue();
                }
                else
                {
                    // just show the main menu
                    ActivateMainMenu();
                }

            }
        }


        if (God.input.circlePressed && menuOn)
        {
            // If we are in main menu, going 'back'
            // will take us out of the menu
            if (currentMenu == "main")
            {

                OnContinue();

            }
            else
            {
                // just show the main menu
                ActivateMainMenu();
            }

        }

    }


    public void Continue()
    {

    }



    public void TurnMenuOff()
    {

        God.audio.Play(menuCloseSound);
        LeaveMenuView();

    }



    public void TurnMenuOff(float l)
    {


        //        print("menu turning off");
        God.audio.Play(menuCloseSound);
        // DeactivateMenu();
        LeaveMenuView();

        // God.fade.FadeIn(.5f);
    }


    // With a LoadingArea in the scene the menu sits in front of it (wormhole there and back),
    // otherwise the old fade to black
    bool usingLoadingArea;

    void EnterMenuView()
    {
        usingLoadingArea = God.sceneController != null && God.sceneController.MenuUsesLoadingArea;

        if (usingLoadingArea)
        {
            God.sceneController.SetMenuArea(true);
        }
        else
        {
            God.postController.FadeOut();
        }
    }

    void LeaveMenuView()
    {
        if (usingLoadingArea)
        {
            // gives the bird back once the wormhole home is done
            usingLoadingArea = false;
            God.sceneController.SetMenuArea(false);
            return;
        }

        God.postController.FadeIn();

        if (God.wren != null)
        {
            God.wren.FreezeForMenu(false);
            God.wren.canMove = true;
        }
    }




    public void TurnMenuOn()
    {

        //        print("somewhere the menu is turning on");
        EnterMenuView();
        ActivateMainMenu();
        God.audio.Play(menuOpenSound);
        if (God.wren != null)
        {
            God.wren.canMove = false;
            God.wren.FreezeForMenu(true);
            God.SetWrenSavedPosition(God.wren.transform.position);
        }

    }

    // after everyone's Update : nothing else ( cutscenes, tutorials, scene arrival ) gets
    // to hand the bird back while the menu is up
    void LateUpdate()
    {
        if (menuOn && God.wren != null)
        {
            God.wren.canMove = false;
            God.wren.FreezeForMenu(true);
        }
    }

    public void DeactivateMenu()
    {
        Time.timeScale = 1;
        canvas.enabled = false;
        mainMenu.gameObject.SetActive(false);
        optionsMenu.gameObject.SetActive(false);
        startMenu.gameObject.SetActive(false);
        credits.SetActive(false);
        exitMenu.gameObject.SetActive(false);
        menuOn = false;
        currentMenu = "";
    }


    public void ActivateMainMenu()
    {
        Time.timeScale = 0;
        canvas.enabled = true;
        mainMenu.gameObject.SetActive(true);
        optionsMenu.gameObject.SetActive(false);
        startMenu.gameObject.SetActive(false);
        credits.SetActive(false);
        exitMenu.gameObject.SetActive(false);
        menuOn = true;
        currentMenu = "main";
    }


    public void ActivateOptionsMenu()
    {
        canvas.enabled = true;
        mainMenu.gameObject.SetActive(false);
        optionsMenu.gameObject.SetActive(true);
        startMenu.gameObject.SetActive(false);
        credits.SetActive(false);
        exitMenu.gameObject.SetActive(false);
        menuOn = true;
        currentMenu = "options";

        // added first : they're copies of the menu's own last option ( Invert Y , which is then hidden )
        PerfLevelOption.AddTo(optionsMenu);
        AudioVolumeOption.AddTo(optionsMenu);
        PerfLevelOption.HideInvert(optionsMenu);
    }

    public void ActivateCredits()
    {

        print("hello");
        canvas.enabled = true;
        mainMenu.gameObject.SetActive(false);
        optionsMenu.gameObject.SetActive(false);
        startMenu.gameObject.SetActive(false);
        credits.SetActive(true);
        exitMenu.gameObject.SetActive(false);
        menuOn = true;
        currentMenu = "credits";
    }

    public void ActivateExitMenu()
    {
        canvas.enabled = true;
        mainMenu.gameObject.SetActive(false);
        optionsMenu.gameObject.SetActive(false);
        startMenu.gameObject.SetActive(false);
        credits.SetActive(false);
        exitMenu.gameObject.SetActive(true);
        menuOn = true;
        currentMenu = "exit";
    }


    public void ActivateStartMenu()
    {

        canvas.enabled = true;
        mainMenu.gameObject.SetActive(false);
        optionsMenu.gameObject.SetActive(false);
        startMenu.gameObject.SetActive(true);
        credits.SetActive(false);
        exitMenu.gameObject.SetActive(false);
        menuOn = true;
        currentMenu = "start";

        // TODO : Skips and deactivates if we dont have a new game yet!

    }


    public void QuitGame()
    {
        Application.Quit();
    }


    public void OnContinue()
    {
        // DeactivateMenu();

        if (God.sceneController.sceneLoaded == true)
        {
            DeactivateMenu();
            TurnMenuOff();
        }
        else
        {
            God.sceneController.OnSceneLoadEvent.AddListener(OnSceneLoaded);//m_MyEvent.AddListener(MyAction);
            HideForLoading(); // first : a load that finishes at once calls OnSceneLoaded inside HardStart
            God.sceneController.HardStart();

        }

    }


    // Continue, then straight to the start of the portal we last came through
    public void OnTeleportToLastPortal()
    {
        if (God.sceneController.sceneLoaded == true)
        {
            OnContinue();
            TeleportToLastPortal();
        }
        else
        {
            // island isn't loaded yet ( menu at the start ) : once it is, then teleport
            God.sceneController.OnSceneLoadEvent.AddListener(TeleportOnceLoaded);
            OnContinue();
        }
    }

    void TeleportOnceLoaded()
    {
        God.sceneController.OnSceneLoadEvent.RemoveListener(TeleportOnceLoaded);
        TeleportToLastPortal();
    }

    // the portal we arrived through ( currentBiomeID ), else the current quest's, else the first
    public static void TeleportToLastPortal()
    {
        var scene = God.currentScene;

        if (God.wren == null || scene == null || scene.portals == null || scene.portals.Length == 0)
        {
            Debug.LogWarning("[Menu] No portal to teleport to");
            return;
        }

        var portals = scene.portals;
        int i = God.state.currentBiomeID >= 0 && God.state.currentBiomeID < portals.Length ? God.state.currentBiomeID
              : God.state.currentQuestID >= 0 && God.state.currentQuestID < portals.Length ? God.state.currentQuestID
              : 0;

        if (portals[i] == null || portals[i].startPoint == null)
        {
            Debug.LogWarning("[Menu] Portal " + i + " has no start point");
            return;
        }

        God.wren.SetFullPosition(portals[i].startPoint.position);
    }


    public void OnNewGameSelected()
    {

        God.sceneController.ResetSave();
        God.sceneController.OnSceneLoadEvent.AddListener(OnSceneLoaded);//m_MyEvent.AddListener(MyAction);
        HideForLoading();
        God.sceneController.HardStart();



        // print("need to start a new game here");

    }


    // set while a load started from the menu ( Continue / New Game ) is going
    bool loadingFromMenu;

    // the menu itself goes the moment the load starts , so nothing else in it can be picked. The rest
    // ( the post processing , the bird held still , the way back from the menu view ) waits for the load ,
    // in OnSceneLoaded , as before
    void HideForLoading()
    {
        loadingFromMenu = true;
        canvas.enabled = false;
        mainMenu.gameObject.SetActive(false);
        optionsMenu.gameObject.SetActive(false);
        startMenu.gameObject.SetActive(false);
        credits.SetActive(false);
        exitMenu.gameObject.SetActive(false);
        currentMenu = "";
    }

    // Turn off the menu but only once scene is loaded
    public void OnSceneLoaded()
    {
        loadingFromMenu = false;
        God.sceneController.OnSceneLoadEvent.RemoveListener(OnSceneLoaded);
        DeactivateMenu();
        TurnMenuOff(.5f);

    }


}
