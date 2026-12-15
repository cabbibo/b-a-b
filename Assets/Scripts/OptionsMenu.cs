using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using TMPro;
using WrenUtils;


[ExecuteAlways]
public class OptionsMenu : MonoBehaviour
{


    public AudioClip activateOptionSound;
    public AudioClip selectionOptionSound;
    public Canvas canvas;

    public List<MenuOption> options;

    public OptionsMenu parentMenu;

    public int currentOption;

    // Start is called before the first frame update
    void OnEnable()
    {


        Create();

    }

    public virtual void Create()
    {

        for (int i = 0; i < options.Count; i++)
        {
            DeactivateOption(i);
        }

        ActivateOption(currentOption);

    }

    // Update is called once per frame
    void Update()
    {

        if (God.input.dUpPressed)
        {
            DeactivateOption(currentOption);
            currentOption--;
            if (currentOption < 0) { currentOption += options.Count; }
            ActivateOption(currentOption);
        }

        if (God.input.dDownPressed)
        {
            DeactivateOption(currentOption);
            currentOption++;
            if (currentOption == options.Count) { currentOption = 0; }
            ActivateOption(currentOption);
        }



        if (God.input.xPressed)
        {
            SelectCurrentOption();
        }

        if (God.input.circlePressed)
        {
            print("O PRESSED");

            //SelectCurrentOption();
        }

        if (God.input.dLeft)
        {
            CurrentOptionDLeft();
        }


        if (God.input.dRight)
        {
            CurrentOptionDRight();
        }

    }

    bool HasCurrent() => options != null && currentOption >= 0 && currentOption < options.Count;

    public void ActivateOption(int id)
    {
        if (options == null || id < 0 || id >= options.Count) { return; }

        God.audio.Play(activateOptionSound);
        options[id].Activate();

    }

    public void DeactivateOption(int id)
    {
        if (options == null || id < 0 || id >= options.Count) { return; }

        options[id].Deactivate();
    }


    public void SelectCurrentOption()
    {
        God.audio.Play(selectionOptionSound);
        if (!HasCurrent()) { return; }
        options[currentOption].Select();
    }

    public void Deselect()
    {

        if (parentMenu != null)
        {
            parentMenu.SelectCurrentOption();
        }
    }

    public void CurrentOptionDLeft()
    {
        if (!HasCurrent()) { return; }
        options[currentOption].DLeft();
    }

    public void CurrentOptionDRight()
    {
        if (!HasCurrent()) { return; }
        options[currentOption].DRight();
    }

}
