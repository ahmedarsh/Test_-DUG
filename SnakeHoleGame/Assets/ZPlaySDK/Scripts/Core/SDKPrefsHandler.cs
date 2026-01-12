/*
    SDKPrefsHandler.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using UnityEngine;

namespace ZPlaySDK.Core
{
    public static class SDKPrefsHandler
    {
        //===================================================
        // PRIVATE FIELDS
        //===================================================
        private const string _SDKGameInstalled = "SDK~GameInstalled";
        private const string _SDKGameTime      = "SDK~GameTime";
        private const string _SDKRemoveAd      = "SDK~RemoveAd";
        private const string _SDKLevel         = "SDK~Level";
        // private const string _SDKAdCount       = "SDK~TotalAd_Count";
        private const string _SDKBackgroundTime = "SDK~BackgroundTime";

        //===================================================
        // METHODS
        //===================================================
        public static bool SDKGameInstalled
        {
            get => PlayerPrefs.GetInt(_SDKGameInstalled, 0) == 0 ? false : true;
            set => PlayerPrefs.SetInt(_SDKGameInstalled, value == true ? 1 : 0);
        }//SDKGameInstalled end

        public static string SDKGameTime
        {
            get => PlayerPrefs.GetString(_SDKGameTime, null);
            set => PlayerPrefs.SetString(_SDKGameTime, value);
        }//SDKGameTime end

        public static bool SDKRemoveAd
        {
            get => PlayerPrefs.GetInt(_SDKRemoveAd, 0) == 0 ? false : true;
            set => PlayerPrefs.SetInt(_SDKRemoveAd, value == true ? 1 : 0);
        }//SDKGameInstalled end

        public static int SDKLevel
        {
            get => PlayerPrefs.GetInt(_SDKLevel, 1);
            set => PlayerPrefs.SetInt(_SDKLevel, value);
        }//SDKLevel end

        // internal static int SDKAdCount
        // {
        //     get => PlayerPrefs.GetInt(_SDKAdCount, 0);
        //     set => PlayerPrefs.SetInt(_SDKAdCount, value);
        // }//SDKLevel end

        public static string SDKBackgroundTime
        {
            get => PlayerPrefs.GetString(_SDKBackgroundTime, null);
            set => PlayerPrefs.SetString(_SDKBackgroundTime, value);
        }//SDKGameTime end

    }//class end
}//namespace end