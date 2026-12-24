using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using TMPro;


[ExecuteAlways]
public class MenuSelector : OptionsMenu
{


    public MenuOption continueGame;
    public MenuOption newGame;
    public MenuOption preferences;
    public MenuOption credits;
    public MenuOption quit;

    // under Continue, only with a saved game : made at play from a copy of Continue if empty
    public MenuOption teleportToPortal;
    public string     teleportText  = "Teleport To Last Portal";
    public float      optionSpacing = 37; // how far apart the options sit, the ones below move down this much



    public override void Create()
    {



        options = new List<MenuOption>();

        int gameStarted = PlayerPrefs.GetInt("_GameStarted");


        if (gameStarted == 1)
        {
            // print("GAME HAS BEEN STARTED");
            options.Add(continueGame);
            continueGame.gameObject.SetActive(true);

            // only once we're in the game ( an island loaded ), not the menu on first load.
            // ( and only while playing : this runs in edit mode too, and shouldn't add things to the scene )
            bool inGame = Application.isPlaying && WrenUtils.God.sceneController != null && WrenUtils.God.sceneController.sceneLoaded;

            if (inGame && MakeTeleportOption())
            {
                options.Add(teleportToPortal);
                teleportToPortal.gameObject.SetActive(true);
            }
            else if (teleportToPortal != null)
            {
                teleportToPortal.gameObject.SetActive(false);
            }
        }
        else
        {
            continueGame.gameObject.SetActive(false);

            if (teleportToPortal != null)
            {
                teleportToPortal.gameObject.SetActive(false);
            }
        }

        // the ones below Continue make room when the teleport option is there
        ShiftBelowContinue(teleportToPortal != null && teleportToPortal.gameObject.activeSelf ? optionSpacing : 0);

        options.Add(newGame);
        options.Add(preferences);
        options.Add(credits);
        options.Add(quit);



        for (int i = 0; i < options.Count; i++)
        {
            DeactivateOption(i);
        }

        // always open on the first option : Continue (or New Game when there's no save)
        currentOption = 0;
        ActivateOption(currentOption);


    }


    // a copy of Continue, one slot under it, that teleports to the last portal instead
    bool MakeTeleportOption()
    {
        if (teleportToPortal != null)
        {
            return true;
        }

        var menu = WrenUtils.God.sceneController != null ? WrenUtils.God.sceneController.menuController : null;

        if (menu == null)
        {
            menu = FindObjectOfType<MenuController>();
        }

        if (menu == null || continueGame == null)
        {
            return false;
        }

        // ( Continue back to its own size first : selected , it's scaled up , and the copy would keep that as its size )
        continueGame.Deactivate();
        var go = Instantiate(continueGame.gameObject, continueGame.transform.parent);
        go.name = "Teleport To Last Portal";
        go.transform.SetSiblingIndex(continueGame.transform.GetSiblingIndex() + 1);

        var rt = (RectTransform)go.transform;
        rt.anchoredPosition = ((RectTransform)continueGame.transform).anchoredPosition - new Vector2(0, optionSpacing);

        teleportToPortal = go.GetComponent<MenuOption>();

        // its own action, not Continue's
        var select = new UnityEvent();
        select.AddListener(menu.OnTeleportToLastPortal);
        teleportToPortal.selectEvents = new[] { select };
        teleportToPortal.deselectEvents = new UnityEvent[0];
        teleportToPortal.dLeftEvents = new UnityEvent[0];
        teleportToPortal.dRightEvents = new UnityEvent[0];

        var label = go.GetComponent<TextMeshProUGUI>();

        if (label != null)
        {
            label.text = teleportText;
        }

        return true;
    }


    // where the options under Continue were placed, so they can be moved down and back
    readonly Dictionary<RectTransform, Vector2> placedAt = new Dictionary<RectTransform, Vector2>();

    void ShiftBelowContinue(float down)
    {
        foreach (var option in new[] { newGame, preferences, credits, quit })
        {
            if (option == null)
            {
                continue;
            }

            var rt = (RectTransform)option.transform;

            if (!placedAt.ContainsKey(rt))
            {
                placedAt[rt] = rt.anchoredPosition;
            }

            rt.anchoredPosition = placedAt[rt] - new Vector2(0, down);
        }
    }








}
