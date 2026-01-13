//Shady
using TMPro;
using UnityEngine;
using DG.Tweening;
using System.Collections;
using Shady.Core.Singletons;
using ShadyInspector;
using ZPlaySDK.Core;

[HideMonoScript]
public class MessageUI : Singleton<MessageUI>
{
    //===================================================
    // FIELDS
    //===================================================
    [Title("MESSAGE UI")]
    [SerializeField] GameObject  _canvas      = null;
    [SerializeField] CanvasGroup _messageBG   = null;
    [SerializeField] TMP_Text    _messageText = null;

    //===================================================
    // METHODS
    //===================================================
    internal override void Init()
    {
        base.Init();

        if (InstanceNotSelf)
            return;

        Initialize();
    }//Init() end

    private void Initialize()
    {
        _canvas.SetActive(false);
    }//Init() end

    public void ShowMessage(string message, Callback callback = null)
    {
        StopAllCoroutines();
        DOTween.Kill(_messageText.transform);
        DOTween.Kill(_messageBG);
        _messageText.text = message;
        _messageText.transform.localScale = Vector3.one;
       
        StartCoroutine(AnimateMessage(callback));
    }//ShowMessage() end

    private IEnumerator AnimateMessage(Callback callback = null)
    {
        Taptic.Warning();
        _messageBG.alpha = 1f;
        _canvas.SetActive(true);
        _messageText.transform.DOScale(Vector3.one * 1.1f, 0.5f).SetUpdate(true);
        yield return new WaitForSecondsRealtime(0.6f);
        _messageBG.DOFade(0f, 0.2f).SetUpdate(true).OnComplete(()=>
        {
            _canvas.SetActive(false);
            callback?.Invoke();
        });
    }//AnimateMessage() end

}//class end
