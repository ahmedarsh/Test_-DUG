/*
    SDKInternetManager.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using UnityEngine;
using ShadyInspector;
using ZPlaySDK.Core;

#pragma warning disable 0414

namespace ZPlaySDK.Utilites
{
    [HideMonoScript]
    public sealed class InternetChecker : MonoBehaviour
    {
        //===================================================
        // FIELDS
        //===================================================
        [DisplayAsString]
        [SerializeField] string _reachabilityText = null;
        [SerializeField] GameObject _noInternetPanel = null;

        //===================================================
        // PRIVATE FIELDS
        //===================================================
        private static bool _onRetry = true;

        //===================================================
        // PROPERTIES
        //===================================================
        private static bool NetworkAvailable => Application.internetReachability == NetworkReachability.ReachableViaCarrierDataNetwork ||
                                                Application.internetReachability == NetworkReachability.ReachableViaLocalAreaNetwork;

        public static bool InternetAvailable => NetworkAvailable && _onRetry;

        //===================================================
        // METHODS
        //===================================================
        internal async void Init(Callback callBack)
        {
            _onRetry        = NetworkAvailable;
            gameObject.name = "SDK~Internet Checker";
            _noInternetPanel.SetActive(!InternetAvailable);

            while (!InternetAvailable)
            {
                if(!await Tasks.Delay(0.5f))
                    break;
            }//loop end

            callBack?.Invoke();
            StartChecking();
        }//Init() end

        private async void StartChecking()
        {
            while (Application.isPlaying)
            {
                if(!await Tasks.Delay(2f))
                    break;

                if (!Application.isPlaying)
                    break;

                if (_onRetry)
                {
                    if (!InternetAvailable)
                    {
                        Time.timeScale    = 0f;
                        _onRetry          = false;
                        _reachabilityText = "Not Reachable";
                        _noInternetPanel.SetActive(true);
                    }//if end
                }//if end
            }//loop end
        }//StartChecking() end

        public void OnRetry()
        {
            _onRetry = NetworkAvailable;
            SDKLogs.ShowMessage($"Internet Available {InternetAvailable}");

            if (InternetAvailable)
            {
                Time.timeScale    = 1f;
                _reachabilityText = "Connected";
                _noInternetPanel.SetActive(false);
            }//if end
        }//OnRetry() end

    }//class end

}//namespace end