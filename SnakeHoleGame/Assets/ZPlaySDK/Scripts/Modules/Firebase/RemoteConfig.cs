/*
    PrivacyPolicy.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using System;
using UnityEngine;
using ShadyInspector;
using ZPlaySDK.Core;
using ZPlaySDK.Utilites;
using Firebase.Extensions;
using Firebase.RemoteConfig;
using System.Threading.Tasks;

namespace ZPlaySDK.Modules.FirebaseUtils
{
    [HideMonoScript]
    [Icon(SDKBase.SDKIcon)]
    public class RemoteConfig : MonoBehaviour
    {
        //===================================================
        // FIELDS
        //===================================================
        [DisplayAsString]
        [ShowInInspector]
        public bool RemoteConfigReady{get; private set;} = false;

        //===================================================
        // PRIVATE FIELDS
        //===================================================
        private bool _fetchComplete = false;
        private FirebaseRemoteConfig _remoteConfig = null;

        //===================================================
        // METHODS
        //===================================================
        internal void Initialize()
        {
            SDKLogs.ShowMessage("Initializing Firebase Remote Config");
            Task fetchTask = FirebaseRemoteConfig.DefaultInstance.FetchAsync(System.TimeSpan.Zero);
            fetchTask.ContinueWithOnMainThread(FetchComplete);
        }//Init() end

        private void FetchComplete(Task fetchTask)
        {
            if (!fetchTask.IsCompleted)
            {
                SDKLogs.ShowWarning("Fetch hasn't finished.");
                _fetchComplete = true;
                return;
            }//if end

            FirebaseRemoteConfig remoteConfig = FirebaseRemoteConfig.DefaultInstance;
            ConfigInfo info = remoteConfig.Info;

            if (info.LastFetchStatus != LastFetchStatus.Success)
            {
                SDKLogs.ShowWarning($"{nameof(FetchComplete)} was unsuccessful\n{nameof(info.LastFetchStatus)}: {info.LastFetchStatus}");
                _fetchComplete = true;
                return;
            }//if end

            // Fetch successful. Parameter values must be activated to use.
            remoteConfig.ActivateAsync().ContinueWithOnMainThread(
                task =>
                {
                    _remoteConfig = remoteConfig;
                    RemoteConfigReady = true;
                    _fetchComplete = true;
                    SDKLogs.ShowMessage($"Remote Config data loaded and ready for use. Last fetch time {info.FetchTime}.");
                    // GameData.Instance.FetchRemoteData();
                });
        }//FetchComplete() end

        /// <summary>
        /// Method returns value against key from Firebase Remote Config. If not fethced then returns your default value.
        /// Can return only bool, int, float and string types only.
        /// </summary>
        /// <param name="key">The key string for the remote config value.</param>
        /// <param name="defaultValue">The default value if remote value is not fetched.</param>
        /// <returns>void</returns>
        internal async Task<T> GetValue<T>(string key, T defaultValue)
        {
            while(_fetchComplete is false)
            {
                if(!await Tasks.Delay(0.1f))
                    return default;
            }//loop end

            if(RemoteConfigReady is false)
            {
                SDKLogs.ShowWarning("Remote Config not ready yet!");
                return defaultValue;
            }//if end

            if (!(typeof(T) == typeof(bool) || typeof(T) == typeof(int) || typeof(T) == typeof(float) || typeof(T) == typeof(string)))
                throw new ArgumentException("T must be bool, int, float, or string");
            
            ConfigValue configValue = _remoteConfig.GetValue(key);

            return typeof(T) switch
            {
                Type t when t == typeof(bool) => (T)(object)configValue.BooleanValue,
                Type t when t == typeof(string) => (T)(object)configValue.StringValue,
                Type t when t == typeof(int) => (T)Convert.ChangeType(configValue.LongValue, typeof(T)),
                Type t when t == typeof(float) => (T)Convert.ChangeType(configValue.DoubleValue, typeof(T)),
                _ => throw new ArgumentException("T must be bool, int, float, or string")
            };
        }//GetValue() end

    }//class end

}//namespace end