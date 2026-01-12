/*
    PrivacyPolicy.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

//Shady
using Firebase;
using UnityEngine;
using ShadyInspector;
using ZPlaySDK.Core;
using ZPlaySDK.Utilites;
using Firebase.Analytics;
using Firebase.Extensions;
using Firebase.Crashlytics;
using System.Threading.Tasks;
using ZPlaySDK.Modules.Settings;

namespace ZPlaySDK.Modules.FirebaseUtils
{
    [HideMonoScript]
    [Icon(SDKBase.SDKIcon)]
    public class FirebaseManager: MonoBehaviour
    {
        //===================================================
        // FIELDS
        //===================================================
        [SerializeField] RemoteConfig _remoteConfig = null;
        [SerializeField] StorageData  _storageData  = null;

        //===================================================
        // PROPERTIES
        //===================================================
        public static bool IsFirebaseInitialized {get; private set;} = false;

        //===================================================
        // METHODS
        //===================================================
        internal async void Initialize()
        {  
            IsFirebaseInitialized = false;
            SDKLogs.ShowMessage("Initializing Firebase!");
            
            await FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(task => {
                var dependencyStatus = task.Result;
                if (dependencyStatus == DependencyStatus.Available)
                {
                    FirebaseApp app = FirebaseApp.DefaultInstance;
                    Crashlytics.ReportUncaughtExceptionsAsFatal = true;
                    IsFirebaseInitialized = true;
                    SDKLogs.ShowMessage("Firebase Initialized");

                    if(ZDK_Settings.Instance.RemoteConfigEnabled)
                    {
                        _remoteConfig = CreateObject<RemoteConfig>();
                        _remoteConfig?.Initialize();
                    }//if end

                    if(ZDK_Settings.Instance.FirebaseStorageEnabled)
                    {
                        _storageData = CreateObject<StorageData>();
                        _storageData?.Initialize();
                    }//if end
                }//if end
                else
                {
                    SDKLogs.ShowError(System.String.Format("Could not resolve all Firebase dependencies: {0}", dependencyStatus));
                }//else end
            });
        }//FirebaseInit() end

        private T CreateObject<T>() where T : MonoBehaviour
		{
			GameObject obj = new($"SDK~{typeof(T).Name}");
			obj.transform.SetParent(transform);
			return obj.AddComponent<T>();
		}//CreateSDKObject() end

        //===================================================
        // ANALYTICS METHODS
        //===================================================
        public void LogEvent(string str) //one time
        {
            if(IsFirebaseInitialized)
                FirebaseAnalytics.LogEvent(str);
        }//LogEvent() end

        public void LogEvent(string name, params Parameter[] parameters)
        {
            if(IsFirebaseInitialized)
                FirebaseAnalytics.LogEvent(name, parameters);
        }//LogEvent() end

        public async void RevenuePaidEvent(MaxSdkBase.AdInfo impressionData)
        {
            while(!IsFirebaseInitialized)
            {
                if(!await Tasks.Delay(1f))
                    return;
            }//loop end

            double revenue = impressionData.Revenue;
            var impressionParameters = new[]
            {
                new Firebase.Analytics.Parameter("ad_platform", "AppLovin"),
                new Firebase.Analytics.Parameter("ad_source", impressionData.NetworkName),
                new Firebase.Analytics.Parameter("ad_unit_name", impressionData.AdUnitIdentifier),
                new Firebase.Analytics.Parameter("ad_format", impressionData.AdFormat),
                new Firebase.Analytics.Parameter("value", revenue),
                new Firebase.Analytics.Parameter("currency", "USD"), // All AppLovin revenue is sent in USD
            };
            Firebase.Analytics.FirebaseAnalytics.LogEvent("ad_impression", impressionParameters);
        }//RevenuePaidEvent() end

        //===================================================
        // REMOTE CONFIG METHODS
        //===================================================
        internal async Task<T> GetValue<T>(string key, T defaultValue)
        {
            if(!IsFirebaseInitialized)
                return defaultValue;
            else
                return await _remoteConfig?.GetValue(key, defaultValue);
        }//GetValue() end

        //===================================================
        // STORAGE METHODS
        //===================================================
        public void DownloadLevelFiles(int startLevel)
        {
            if(IsFirebaseInitialized)
                _storageData?.DownloadLevelFiles(startLevel);
        }//DownloadLevelFiles() end

    }//class end

}//namespace end