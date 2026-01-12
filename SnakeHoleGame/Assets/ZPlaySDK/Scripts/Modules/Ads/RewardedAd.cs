/*
    RewardedAdManager.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using System;
using UnityEngine;
using ShadyInspector;
using ZPlaySDK.Data;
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
    public sealed class RewardedAd : MonoBehaviour
    {
        //===================================================
        // FIELDS
        //===================================================
        [DisplayAsString]
        [SerializeField] string _rewardedAdId = string.Empty;

        //===================================================
        // PRIVATE FIELDS
        //===================================================
        private int      _retryAttempt    = 0;   
        private string   _adFailedMessage = "null";
        private Callback _rewardSuccess   = null;
        private Callback _rewardFailed    = null;
        private int      _adCount         = 0;

        //===================================================
        // METHODS
        //===================================================
        internal void Init(string rewardedAdId)
        {
            _rewardedAdId = rewardedAdId;
            MaxSdkCallbacks.Rewarded.OnAdLoadedEvent         += OnRewardedAdLoadedEvent;
            MaxSdkCallbacks.Rewarded.OnAdLoadFailedEvent     += OnRewardedAdLoadFailedEvent;
            MaxSdkCallbacks.Rewarded.OnAdDisplayedEvent      += OnRewardedAdDisplayedEvent;
            MaxSdkCallbacks.Rewarded.OnAdDisplayFailedEvent  += OnRewardedAdFailedToDisplayEvent;
            MaxSdkCallbacks.Rewarded.OnAdClickedEvent        += OnRewardedAdClickedEvent;
            MaxSdkCallbacks.Rewarded.OnAdHiddenEvent         += OnRewardedAdHiddenEvent;
            MaxSdkCallbacks.Rewarded.OnAdReceivedRewardEvent += OnRewardedAdReceivedRewardEvent;
            MaxSdkCallbacks.Rewarded.OnAdRevenuePaidEvent    += OnRewardedAdRevenuePaidEvent; 
            LoadRewardedAd();
        }//Init() end

        private void LoadRewardedAd()
        {
            if(string.IsNullOrEmpty(_rewardedAdId))
            {
                SDKLogs.ShowWarning("Rewarded Ad not Initialized!");
                GameAnalytics.NewAdEvent(GAAdAction.FailedShow, GAAdType.RewardedVideo, "noRewardedAdAvailable", _adFailedMessage);
                return;
            }//if end

            MaxSdk.LoadRewardedAd(_rewardedAdId);
            GameAnalytics.NewAdEvent(GAAdAction.Request, GAAdType.RewardedVideo, null, null);
        }//LoadRewardedAd() end
        
        internal bool IsRewardedAvailable()
        {
            if(string.IsNullOrEmpty(_rewardedAdId))
            {
                SDKLogs.ShowWarning("Rewarded Ad not Initialized!");
                GameAnalytics.NewAdEvent(GAAdAction.FailedShow, GAAdType.RewardedVideo, "noRewardedAdAvailable", _adFailedMessage);
                return false;
            }//if end

            if (MaxSdk.IsRewardedAdReady(_rewardedAdId))
                return true;
            else
            {
                GameAnalytics.NewAdEvent(GAAdAction.FailedShow, GAAdType.RewardedVideo, "noRewardedAdAvailable", _adFailedMessage);
                return false;
            }//else end
        }//IsRewardedAvailable() end

        internal void ShowRewardedAd(RewardedAdPlacement name, Callback rewardSuccess, Callback noVideoAvailable)
        {
            if(string.IsNullOrEmpty(_rewardedAdId))
            {
                SDKLogs.ShowWarning("Rewarded Ad not Initialized!");
                noVideoAvailable?.Invoke();
                LoadRewardedAd();
                return;
            }//if end

            _rewardSuccess  = rewardSuccess;
            _rewardFailed   = noVideoAvailable;

            if (IsRewardedAvailable())
            {
                SDKLogs.ShowMessage("SDK~Rewarded Ad Displayed");
                MaxSdk.ShowRewardedAd(_rewardedAdId, name.ToString());
            }//if end
            else
            {
                // _rewardFailed += ()=>MessageUI.Instance?.ShowMessage("Ad Not Available!");
                _rewardFailed?.Invoke();
                _rewardFailed = null;
                LoadRewardedAd();
            }//else end
        }//ShowRewardedAd() end

        //===================================================
        // CALLBACK METHODS
        //===================================================
        private void OnRewardedAdLoadedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            GameAnalytics.NewAdEvent(GAAdAction.Loaded, GAAdType.RewardedVideo, adInfo.NetworkName, adInfo.NetworkPlacement);
            _retryAttempt = 0;
            SDKLogs.ShowMessage("SDK~Rewarded Ad Loaded: NetworkName->"+adInfo.NetworkName + " Placement->" + adInfo.Placement+" NetworkPlacement->" + adInfo.NetworkPlacement + " adInfo->" + adInfo);
        }//OnRewardedAdLoadedEvent() end

        private void OnRewardedAdLoadFailedEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo)
        {
            _adFailedMessage = errorInfo.Message;
            _retryAttempt++;
            double retryDelay = Math.Pow(2, Math.Min(6, _retryAttempt));
            Invoke(nameof(LoadRewardedAd), (float) retryDelay);
            SDKLogs.ShowMessage("SDK~Rewarded Ad Load Failed: " + errorInfo.Message);
        }//OnRewardedAdLoadFailedEvent() end

        private void OnRewardedAdDisplayedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            GameAnalytics.NewAdEvent(GAAdAction.Show, GAAdType.RewardedVideo, adInfo.NetworkName, adInfo.Placement);
        }//OnRewardedAdDisplayedEvent() end

        private void OnRewardedAdClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            GameAnalytics.NewAdEvent(GAAdAction.Clicked, GAAdType.RewardedVideo, adInfo.NetworkName, adInfo.Placement);
            SDKLogs.ShowMessage("SDK~Rewarded Ad Clicked : " + adInfo);
        }//OnRewardedAdClickedEvent() end

        private void OnRewardedAdFailedToDisplayEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo, MaxSdkBase.AdInfo adInfo)
        {
            GameAnalytics.NewAdEvent(GAAdAction.FailedShow, GAAdType.RewardedVideo, adInfo.NetworkName, adInfo.Placement);
            // _rewardFailed += ()=>MessageUI.Instance?.ShowMessage("Ad Not Available!");
            _rewardFailed?.Invoke();
            _rewardFailed = null;
            LoadRewardedAd();
            SDKLogs.ShowMessage("SDK~Rewarded Ad Failed To Display : " + adInfo);
        }//OnRewardedAdFailedToDisplayEvent() end

        private void OnRewardedAdHiddenEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            _rewardSuccess = null;
            _rewardFailed?.Invoke();
            _rewardFailed = null;
            LoadRewardedAd();
            SDKLogs.ShowMessage("SDK~Rewarded Ad Hidden : " + adInfo);
        }//OnRewardedAdHiddenEvent() end

        private void OnRewardedAdReceivedRewardEvent(string adUnitId, MaxSdk.Reward reward, MaxSdkBase.AdInfo adInfo)
        {
            _adCount++;
            _rewardFailed = null;
            _rewardSuccess?.Invoke();
            _rewardSuccess = null;
            LoadRewardedAd();
            // GameManager.Instance?.RewardedAdWatched();
            // ZDK_Manager.Instance?.AnalyticsHandler.RewardedVideoWatched(_adCount);
            SDKLogs.ShowMessage("SDK~Rewarded Ad Received Reward : " + adInfo);
        }

        private void OnRewardedAdRevenuePaidEvent(string adUnitId, MaxSdkBase.AdInfo impressionData)
        {
            SDKLogs.ShowMessage("SDK~Rewarded Ad Revenue Paid : " + adUnitId);
            GameAnalytics.NewAdEvent(GAAdAction.RewardReceived, GAAdType.RewardedVideo, impressionData.NetworkName, impressionData.Placement);
            ZDK_Manager.Instance?.FirebaseManager.RevenuePaidEvent(impressionData);
            ZDK_Manager.Instance?.AnalyticsHandler.AppLovinImpressionFromJSON(impressionData);
        }//OnRewardedAdRevenuePaidEvent() end

    }//class end
    
}//namespace end
