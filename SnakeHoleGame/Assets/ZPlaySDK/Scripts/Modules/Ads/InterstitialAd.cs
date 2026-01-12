/*
    InterstitialAdManager.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using System;
using UnityEngine;
using ShadyInspector;
using ZPlaySDK.Core;
using GameAnalyticsSDK;
using ZPlaySDK.Utilites;

#if UNITY_IOS || UNITY_IPHONE
using UnityEngine.iOS;
#endif

namespace ZPlaySDK.Modules.Ads
{
    [HideMonoScript]
    [Icon(SDKBase.SDKIcon)]
    public sealed class InterstitialAd : MonoBehaviour
    {
        //===================================================
        // PRIVATE FIELDS
        //===================================================
        [DisplayAsString]
        [SerializeField] string _interstitialAdId = string.Empty;

        //===================================================
        // PRIVATE FIELDS
        //===================================================
        private string   _adFailedMessage             = "null";
        private Callback _interstitialSuccessCallBack = null;
        private Callback _interstitialFailCallBack    = null;
        private int      _retryAttempt                = 0;
        private int      _adCount                     = 0;

        //===================================================
        // METHODS
        //===================================================
        internal void Init(string interstitialAdId)
        {
            _interstitialAdId = interstitialAdId;
            MaxSdkCallbacks.Interstitial.OnAdLoadedEvent        += OnInterstitialLoadedEvent;
            MaxSdkCallbacks.Interstitial.OnAdLoadFailedEvent    += OnInterstitialLoadFailedEvent;
            MaxSdkCallbacks.Interstitial.OnAdDisplayedEvent     += OnInterstitialDisplayedEvent;
            MaxSdkCallbacks.Interstitial.OnAdHiddenEvent        += OnInterstitialHiddenEvent;
            MaxSdkCallbacks.Interstitial.OnAdDisplayFailedEvent += OnInterstitialAdFailedToDisplayEvent;
            MaxSdkCallbacks.Interstitial.OnAdClickedEvent       += OnInterstitialAdClickedEventEvent;
            MaxSdkCallbacks.Interstitial.OnAdRevenuePaidEvent   += InterstitialOnOnAdRevenuePaidEvent;
            
            LoadInterstitial();
        }//InitializeInterstitialAd() end

        private void LoadInterstitial()
        {
            if(string.IsNullOrEmpty(_interstitialAdId))
            {
                SDKLogs.ShowWarning("Interstitial Ad not Initialized!");
                GameAnalytics.NewAdEvent(GAAdAction.FailedShow, GAAdType.Interstitial, "noInterstitialAvailable", _adFailedMessage);
                return;
            }//if end
                
            MaxSdk.LoadInterstitial(_interstitialAdId);
            SDKLogs.ShowMessage("SDK~Interstitial Requested");
        }//LoadInterstitial() end

        internal bool IsInterstitialAvailable()
        {
            if(string.IsNullOrEmpty(_interstitialAdId))
            {
                SDKLogs.ShowWarning("Interstitial Ad not Initialized!");
                GameAnalytics.NewAdEvent(GAAdAction.FailedShow, GAAdType.Interstitial, "noInterstitialAvailable", _adFailedMessage);
                return false;
            }//if end

            if(MaxSdk.IsInterstitialReady(_interstitialAdId) is false)
            {
                GameAnalytics.NewAdEvent(GAAdAction.FailedShow, GAAdType.Interstitial, "noInterstitialAvailable", _adFailedMessage);
                SDKLogs.ShowMessage("SDK~Interstitial No Ad Available");
            }//if end

            return MaxSdk.IsInterstitialReady(_interstitialAdId);
        }//IsInterstitialAvailable() end

        internal void ShowInterstitial(Callback successCallback, Callback failCallback)
        {
            if(string.IsNullOrEmpty(_interstitialAdId))
            {
                SDKLogs.ShowWarning("Interstitial Ad not Initialized!");
                failCallback?.Invoke();
                LoadInterstitial();
                return;
            }//if end

            _interstitialSuccessCallBack = successCallback;
            _interstitialFailCallBack    = failCallback;
            
            if (IsInterstitialAvailable())
            {
                SDKLogs.ShowMessage("SDK~Interstitial Show Ad");
                MaxSdk.ShowInterstitial(_interstitialAdId, name);
            }//if end
            else
            {
                _interstitialFailCallBack?.Invoke();
                _interstitialFailCallBack = null;
                LoadInterstitial();
            }//else end
        }//ShowInterstitial() end

        //===================================================
        // CALLBACK METHODS
        //===================================================
        private void OnInterstitialLoadedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            GameAnalytics.NewAdEvent(GAAdAction.Loaded, GAAdType.Interstitial, adInfo.NetworkName, adInfo.Placement);
            _retryAttempt = 0;
            SDKLogs.ShowMessage("SDK~Interstitial Ad Loaded : " + adInfo);
        }//OnInterstitialLoadedEvent() end

        private void OnInterstitialLoadFailedEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo)
        {
            _retryAttempt++;
            _adFailedMessage = errorInfo.Message;
            double retryDelay = Math.Pow(2, Math.Min(6, _retryAttempt));
            Invoke(nameof(LoadInterstitial), (float) retryDelay);
            SDKLogs.ShowMessage("SDK~Interstitial Ad Load Failed : " + errorInfo);
        }//OnInterstitialLoadFailedEvent() end

        private void OnInterstitialDisplayedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            GameAnalytics.NewAdEvent(GAAdAction.Show, GAAdType.Interstitial, adInfo.NetworkName, adInfo.Placement);
        }//OnInterstitialDisplayedEvent() end

        private void OnInterstitialAdFailedToDisplayEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo, MaxSdkBase.AdInfo adInfo)
        {
            GameAnalytics.NewAdEvent(GAAdAction.FailedShow, GAAdType.Interstitial, adInfo.NetworkName, adInfo.Placement);
            _interstitialFailCallBack?.Invoke();
            _interstitialFailCallBack = null;
            LoadInterstitial();
            SDKLogs.ShowMessage("SDK~Interstitial Ad Failed to Display : " + adInfo);
        }//OnInterstitialAdFailedToDisplayEvent() end

        private void OnInterstitialAdClickedEventEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            GameAnalytics.NewAdEvent(GAAdAction.Clicked, GAAdType.Interstitial, adInfo.NetworkName, adInfo.Placement);
            SDKLogs.ShowMessage("SDK~Interstitial Ad Clicked");
        }//OnInterstitialAdClickedEventEvent() end

        private void OnInterstitialHiddenEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            _adCount++;
            _interstitialSuccessCallBack?.Invoke();
            _interstitialSuccessCallBack = null;
            LoadInterstitial();
            SDKLogs.ShowMessage("SDK~Interstitial Ad Hidden : " + adInfo);
        }//OnInterstitialHiddenEvent() end

        private void InterstitialOnOnAdRevenuePaidEvent(string adUnitId, MaxSdkBase.AdInfo impressionData)
        {
            SDKLogs.ShowMessage("SDK~Interstitial Ad RevenuePaid : " + adUnitId);
            GameAnalytics.NewAdEvent(GAAdAction.RewardReceived, GAAdType.Interstitial, impressionData.NetworkName, impressionData.Placement);
            ZDK_Manager.Instance?.FirebaseManager.RevenuePaidEvent(impressionData);
            ZDK_Manager.Instance?.AnalyticsHandler.AppLovinImpressionFromJSON(impressionData);
        }//InterstitialOnOnAdRevenuePaidEvent() end

    }//class end
    
}//namespace end
