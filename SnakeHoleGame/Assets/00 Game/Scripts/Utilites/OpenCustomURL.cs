using UnityEngine;
using UnityEngine.UI;
[RequireComponent(typeof(Button))]
public class OpenCustomURL:MonoBehaviour
{
    
    public string buttonURL;
    Button   button;

    void Start()
    {
        button = GetComponent<Button>();
        if (button)
            button.onClick.AddListener(() => Open(buttonURL));
    }

    public void Open(string url)
    {
        Application.OpenURL(url);
        
        SoundManager.Instance.Play(SoundName.Button);
    }
}
