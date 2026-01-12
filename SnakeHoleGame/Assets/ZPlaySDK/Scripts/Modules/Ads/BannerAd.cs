/*
    BannerAd.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using UnityEngine;
using ShadyInspector;
using ZPlaySDK.Core;
using ZPlaySDK.Data;
using GameAnalyticsSDK;
using ZPlaySDK.Utilites;
using static MaxSdkBase;
using ZPlaySDK.Modules.Settings;

#if UNITY_IOS || UNITY_IPHONE
using UnityEngine.iOS;
#endif

namespace ZPlaySDK.Modules.Ads
{
    [HideMonoScript]
    [Icon(SDKBase.SDKIcon)]
    public sealed class BannerAd : MonoBehaviour
    {
        //===================================================
        // FIELDS
        //===================================================
        [DisplayAsString]
        [SerializeField] string _bannerAdID = null;

        //===================================================
        // METHODS
        //===================================================
        internal void Init(string bannerAdId)
        {
            _bannerAdID = bannerAdId;
            AdViewConfiguration adViewConfiguration = new AdViewConfiguration(ZDK_Settings.Instance.BannerPosition);
            MaxSdk.CreateBanner(_bannerAdID, adViewConfiguration);
            
            // MaxSdk.CreateBanner(_bannerAdID, GetBannerPosition());
            MaxSdk.SetBannerExtraParameter(_bannerAdID, "adaptive_banner", "true");

            if (ZDK_Settings.Instance.UseBannerColor)
                MaxSdk.SetBannerBackgroundColor(_bannerAdID, ZDK_Settings.Instance.BannerColor == BannerColor.Black ? Color.black : Color.white);   

            MaxSdk.SetBannerExtraParameter(_bannerAdID, "adaptive_banner", "true");
            MaxSdkCallbacks.Banner.OnAdLoadedEvent      += OnBannerAdLoadedEvent;
            MaxSdkCallbacks.Banner.OnAdLoadFailedEvent  += OnBannerAdLoadFailedEvent;
            MaxSdkCallbacks.Banner.OnAdClickedEvent     += OnBannerAdClickedEvent;
            MaxSdkCallbacks.Banner.OnAdRevenuePaidEvent += OnBannerAdRevenuePaidEvent;
            // ShowBannerAd();
        }//InitializeBannerAd() end

        internal void ShowBannerAd()
        {
            if(string.IsNullOrEmpty(_bannerAdID))
            {
                SDKLogs.ShowWarning("Banner Ad not Initialized!");
                return;
            }//if end

            MaxSdk.ShowBanner(_bannerAdID);
        }//ShowBannerAd() end

        internal void HideBannerAd()
        {
            if(string.IsNullOrEmpty(_bannerAdID))
            {
                SDKLogs.ShowWarning("Banner Ad not Initialized!");
                return;
            }//if end

            MaxSdk.HideBanner(_bannerAdID);
        }//HideBannerAd() end
        
        internal void DestroyBannerAd()
        {
            if(string.IsNullOrEmpty(_bannerAdID))
            {
                SDKLogs.ShowWarning("Banner Ad not Initialized!");
                return;
            }//if end

            MaxSdk.DestroyBanner(_bannerAdID);
        }//DestroyBannerAd() end

        //===================================================
        // CALLBACK METHODS
        //===================================================
        private void OnBannerAdLoadedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            GameAnalytics.NewAdEvent(GAAdAction.Loaded, GAAdType.Banner, adInfo.NetworkName, adInfo.Placement);
            SDKLogs.ShowMessage("Banner Ad Loaded : " + adInfo);
        }//OnBannerAdLoadedEvent() end

        private void OnBannerAdLoadFailedEvent(string adUnitId, MaxSdkBase.ErrorInfo errorInfo)
        {
            GameAnalytics.NewAdEvent(GAAdAction.FailedShow, GAAdType.Banner, "failedToLoad", errorInfo.Message);
            SDKLogs.ShowMessage("SDK~Banner Ad Load Failed : " + errorInfo);
        }//OnBannerAdLoadFailedEvent() end

        private void OnBannerAdClickedEvent(string adUnitId, MaxSdkBase.AdInfo adInfo)
        {
            GameAnalytics.NewAdEvent(GAAdAction.Clicked, GAAdType.Banner, adInfo.NetworkName, adInfo.Placement);
            SDKLogs.ShowMessage("SDK~Banner Ad Clicked : " + adInfo);
        }//OnBannerAdClickedEvent() end

        private void OnBannerAdRevenuePaidEvent(string adUnitId, MaxSdkBase.AdInfo impressionData)
        {
            GameAnalytics.NewAdEvent(GAAdAction.Show, GAAdType.Banner, impressionData.NetworkName, impressionData.Placement);
            GameAnalytics.NewAdEvent(GAAdAction.RewardReceived, GAAdType.Banner, impressionData.NetworkName, impressionData.Placement);
            ZDK_Manager.Instance?.FirebaseManager.RevenuePaidEvent(impressionData);
            ZDK_Manager.Instance?.AnalyticsHandler.AppLovinImpressionFromJSON(impressionData);
        }//OnBannerAdRevenuePaidEvent() end

    }//class end
    
}//namespace end
