using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;


public enum ToggleType
{
    Sounds,Vibrations,Music
}
public abstract class ButtonToggleBase : MonoBehaviour
{
    public ToggleType toggleType;
   // public bool isOn = true;
    //[SerializeField] protected Color OnColor, OffColor;
    [SerializeField] protected List<GameObject> onButton,offButton;
    //[SerializeField] protected Text _text;

    protected abstract void OnOnSelected();
    protected abstract void OnOffSelected();

    private void Start()
    {
        string key = "IsFirstTime" + toggleType;
        if (PlayerPrefs.GetInt(key )== 0)
        {
            GetSetPref=true;
            PlayerPrefs.SetInt(key, 1);
            //print("set Pref");
        }

        Invoke("checkToggle",0.1f);
    }

    void checkToggle()
    {
       // Debug.LogError(GetSetPref+"   is On  "+toggleType);
        //isOn = GetSetPref;
        if (GetSetPref)
        {
            Off();
        }
        else
        {
            On();
        }
    }
    public void Toggle()
    {
        GetSetPref = !GetSetPref;
        checkToggle();
       // print(GetSetPref);
        //GetSetPref=isOn;
        
        SoundManager.Instance.Play(SoundName.Button);
    }

    void On()
    {
        //print("is On");
        foreach (var btn in onButton)
        {
            btn.SetActive(false);
        }
        foreach (var btn in offButton)
        {
            btn.SetActive(true);
        }
        
        OnOnSelected();
    }

    void Off()
    {
        //print("is Off");
        foreach (var btn in onButton)
        {
            btn.SetActive(true);
        }
        foreach (var btn in offButton)
        {
            btn.SetActive(false);
        }
        OnOffSelected();
    }
    
    
    public bool GetSetPref
    {
        get
        {
            string key =   toggleType.ToString();
            return Convert.ToBoolean(PlayerPrefs.GetInt(key));
        }
        set
        {
            int val = Convert.ToInt32(value);
            string keyVal = toggleType.ToString();
            PlayerPrefs.SetInt(keyVal,val);
        }
        
    } 
   
}