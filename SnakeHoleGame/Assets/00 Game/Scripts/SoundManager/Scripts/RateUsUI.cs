//Shady
using UnityEngine;
using DG.Tweening;
using ShadyInspector;
using UnityEngine.UI;

using ZPlaySDK;

[HideMonoScript]
public class RateUsUI : MonoBehaviour
{
    [Title("RATE US UI")]
    [SerializeField] RectTransform _popup = null;
    [SerializeField] Button _closeButton = null;
    [SerializeField] Button _rateButton = null;

    [SerializeField] private string _rateUrlAndroid = "market://details?id=com.zplaygames.snakehole";
    [SerializeField] private string _rateUrlIOS = "market://details?id=com.zplaygames.snakehole";

   
   
#if Unity_IOS || UNITY_IPHONE
     public string RateURL => _rateUrlIOS;
#elif UNITY_ANDROID
     public string RateURL => _rateUrlAndroid;
#endif
    
    public void Init()
    {
        gameObject.SetActive(false);
        _closeButton.onClick.RemoveAllListeners();
        _closeButton.onClick.AddListener(ClosePanel);

        _rateButton.onClick.RemoveAllListeners();
        _rateButton.onClick.AddListener(Rate);

        // ZDK_Manager.Instance?.FirebaseManager.GetValue<float>("rateLevel", 3);
    }//Init() end

    public void OpenPanel()
    {
        _popup.localScale = Vector3.zero;
        gameObject.SetActive(true);
        _popup.DOScale(Vector3.one * 0.9f, 0.25f).SetEase(Ease.OutBack);
    }//OpenPanel() end

    private void ClosePanel()
    {
        _popup.DOScale(Vector3.zero, 0.25f).SetEase(Ease.InBack).OnComplete(()=>gameObject.SetActive(false));
    }//ClosePanel() end

    private void Rate()
    {
        Application.OpenURL(RateURL);
        ClosePanel();
    }//Rate() end

}//class end
