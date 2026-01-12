/*
    AnalyticsManager.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using UnityEngine;
using ShadyInspector;
using ZPlaySDK.Core;
using Facebook.Unity;
using GameAnalyticsSDK;

#if UNITY_IOS || UNITY_IPHONE
using UnityEngine.iOS;
#endif

namespace ZPlaySDK.Modules.Analytics
{
    [HideMonoScript]
    [Icon(SDKBase.SDKIcon)]
    public sealed class AnalyticsHandler : MonoBehaviour
    {
        //===================================================
        // PRIVATE FIELDS
        //===================================================
        private BaseTenjin _baseTenjin = null;

        //===================================================
        // PROPERTIES
        //===================================================
        // internal bool IsAnalyticsReady => _isAnalyticsReady;

        //===================================================
        // METHODS
        //===================================================
        internal void Init(string tenjinId)
        {
            InitFacebook();
            GameAnalytics.Initialize();
            GameAnalyticsILRD.SubscribeMaxImpressions();
            TenjinConnect(tenjinId);
        }//Init() end

        //===================================================
        // FACEBOOK METHODS
        //===================================================
        private void InitFacebook()
        {
            if (!FB.IsInitialized)
            {
                FB.Init(() =>
                {
                    FB.ActivateApp();
                    InitFacebookTracking();
                });
            }//if end
            else
            {
                FB.ActivateApp();
                InitFacebookTracking();
            }//else end
        }//InitFacebook() end

        private void InitFacebookTracking()
        {
#if UNITY_IOS
            FB.Mobile.SetAdvertiserIDCollectionEnabled(true);
            FB.Mobile.SetAdvertiserTrackingEnabled(true); // iOS only call, do not need to be done on Android
#elif UNITY_ANDROID
            FB.Mobile.SetAdvertiserIDCollectionEnabled(true);
#endif
            FB.Mobile.SetAutoLogAppEventsEnabled(true);
        }//InitFacebookTracking() end

                //===================================================
        // TENJIN METHODS
        //===================================================
        private void TenjinConnect(string tenjinId)
        {
            _baseTenjin = Tenjin.getInstance(tenjinId);

#if UNITY_IOS
        
            if (IsValidVersion(Device.systemVersion))
            {
                System.Version systemVersion = new(Device.systemVersion);
                if (systemVersion.CompareTo(new System.Version("14.0")) >= 0)
                {
                    // Tenjin wrapper for requestTrackingAuthorization
                    _baseTenjin.RequestTrackingAuthorizationWithCompletionHandler((status) => {
                        Debug.Log("===> App Tracking Transparency Authorization Status: " + status);

                        // Sends install/open event to Tenjin
                        _baseTenjin.Connect();

                    });
                }
            }
            else
                _baseTenjin.Connect();
            
#elif UNITY_ANDROID

            // Sends install/open event to Tenjin
            _baseTenjin.Connect();

#endif
            string tenjinAnaliticsID = _baseTenjin.GetAnalyticsInstallationId();
            MaxSdk.SetUserId(tenjinAnaliticsID);
            
        }//TenjinConnect() end

#if UNITY_IOS
        private bool IsValidVersion(string versionString)
        {
            // Split the version string into components
            string[] versionComponents = versionString.Split('.');
        
            // Ensure the version has between 2 and 4 components
            if (versionComponents.Length >= 2 && versionComponents.Length <= 4)
            {
                return true;
            }
        
            Debug.LogWarning("Invalid version string: " + versionString);
            return false;
        }
#endif

        public void AppLovinImpressionFromJSON(MaxSdkBase.AdInfo impressionData)
        {
            var jsonDict = new System.Collections.Generic.Dictionary<string, object>
            {
                {"ad_unit_id", impressionData.AdUnitIdentifier},
                {"network_name", impressionData.NetworkName},
                {"revenue", impressionData.Revenue}, // Revenue in USD
                {"placement", impressionData.Placement},
                {"network_placement", impressionData.NetworkPlacement},
                {"country", MaxSdk.GetSdkConfiguration().CountryCode}
            };

            string json = JsonUtility.ToJson(new TenjinWrapper(jsonDict));
            _baseTenjin.AppLovinImpressionFromJSON(json);
        }//AppLovinImpressionFromJSON() end

        public void SendTenjinEvent(string name) =>
            _baseTenjin.SendEvent(name);

        public void SendTenjinEvent(string name, string value) => 
            _baseTenjin.SendEvent(name, value);

        public void Transaction(string ProductId, string CurrencyCode, int Quantity, double UnitPrice, string Receipt, string Signature) =>
            _baseTenjin.Transaction(ProductId, CurrencyCode, Quantity, UnitPrice, null, Receipt, Signature);
        
        //===================================================
        // GAME ANALYTICS METHODS
        //===================================================
        public void SendGAEvent(GAProgressionStatus status, string eventName) =>
            GameAnalytics.NewProgressionEvent(status, eventName);

        public void SendGADesignEvent(string category, string subCategory, string outcome) =>
            GameAnalytics.NewDesignEvent ($"{category}: {subCategory}: {outcome}");

        public void SendGADesignEvent(string category, string subCategory, string outcome, float value) =>
            GameAnalytics.NewDesignEvent ($"{category}: {subCategory}: {outcome}", value);

    }//class end
    
}//namespace end
