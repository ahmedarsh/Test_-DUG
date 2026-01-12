/*
    PrivacyPolicy.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using UnityEngine;
using ShadyInspector;
using ZPlaySDK.Core;
using UnityEngine.UI;
using ZPlaySDK.Modules.Settings;

namespace ZPlaySDK.Modules.Dialogs
{
    [HideMonoScript]
    [Icon(SDKBase.SDKIcon)]
    public sealed class PrivacyPolicy : MonoBehaviour
    {
        [SerializeField] Button _closeButton           = null;
        [SerializeField] Text   _contentText           = null;
        [SerializeField] Button _termsOfServicesButton = null;
        [SerializeField] Button _privacyPolicyButton   = null;

        private void Awake()
        {
            _closeButton.onClick.AddListener(CloseDialog);
            _contentText.text = $"{Application.productName}\nBuild Version: {ZDK_Settings.Instance.Version} [{ZDK_Settings.Instance.BuildNumber}]";
            _termsOfServicesButton.onClick.AddListener(OpenTermsOfServices);
            _privacyPolicyButton.onClick.AddListener(OpenPrivacyPolicy);
        }//Awake() end

        internal void OpenDialog()
        {
            gameObject.SetActive(true);
            // ByteBrewEvents.PrivacyPanelEvent("Panel Open");
        }//OpenDialog() end

        private void CloseDialog()
        {
            gameObject.SetActive(false);
            // ByteBrewEvents.PrivacyPanelEvent("Panel Close");
        }//CloseDialog() end

        private void OpenTermsOfServices()
        {
            // ByteBrewEvents.PrivacyPanelEvent("Term of Services Click");
            Application.OpenURL(SDKBase.TermsOfServicesURL);
        }//OpenTermsOfServices() end

        private void OpenPrivacyPolicy()
        {
            // ByteBrewEvents.PrivacyPanelEvent("Privacy Policy Click");
            Application.OpenURL(SDKBase.PrivacyPolicyURL);
        }//OpenPrivacyPolicy() end

    }//class end

}//namespace end