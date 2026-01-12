/*
    GameIDs.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using System;
using UnityEngine;
using ShadyInspector;
using System.Collections.Generic;

namespace ZPlaySDK.Data
{
    [Serializable]
    public sealed class GameIDs
    {
        //===================================================
        // FIELDS
        //===================================================
        public List<IDs> IDs = new();
    }//class end

    [Serializable]
    [DeclareFoldoutGroup("Project ID's", Expanded = false)]
    public sealed class IDs
    {
        //===================================================
        // FIELDS
        //===================================================
        [Group("Project ID's")]
        [Title("Project")]
        [LabelWidth(80)]
        [DisplayAsString]
        public string Platform = string.Empty;
        
        [Group("Project ID's")]
        [LabelWidth(80)]
        [DisplayAsString]
        public string GameName = string.Empty;

        [Group("Project ID's")]
        [LabelWidth(80)]
        [DisplayAsString]
        public string BundleID = string.Empty;
        
        [Group("Project ID's")]
        [LabelWidth(80)]
        [DisplayAsString]
        public string RateURL = string.Empty;
        
        [Space]
        [Title("AdMob")]
        [Group("Project ID's")]
        [LabelText("App ID")]
        [LabelWidth(80)]
        [DisplayAsString]
        public string AdmobAppID = string.Empty;
        
        [Space]
        [Group("Project ID's")]
        [Title("App Lovin")]
        [LabelText("SDK Key")]
        [LabelWidth(80)]
        [DisplayAsString]
        public string AppLovinSDKKey = string.Empty;

        [Group("Project ID's")]
        [LabelText("Banner")]
        [LabelWidth(80)]
        [DisplayAsString]
        public string BannerAdID = string.Empty;

        [Group("Project ID's")]
        [LabelText("Interstitial")]
        [LabelWidth(80)]
        [DisplayAsString]
        public string InterstitialAdID = string.Empty;

        [Group("Project ID's")]
        [LabelText("Rewarded")]
        [LabelWidth(80)]
        [DisplayAsString]
        public string RewardedVideoAdID = string.Empty;

        [Group("Project ID's")]
        [Title("Facebook")]
        [LabelText("App ID")]
        [LabelWidth(80)]
        [DisplayAsString]
        public string FacebookAppID = string.Empty;
        
        [Group("Project ID's")]
        [LabelWidth(80)]
        [DisplayAsString]
        public string ClientToken = string.Empty;
        
        [Group("Project ID's")]
        [Title("Game Analytics")]
        [LabelText("Game Key")]
        [LabelWidth(80)]
        [DisplayAsString]
        public string GA_GameKey = string.Empty;
        [Group("Project ID's")]
        [LabelText("Secret Key")]
        [LabelWidth(80)]
        [DisplayAsString]
        public string GA_SecretKey = string.Empty;
        
        [Group("Project ID's")]
        [Title("Tenjin")]
        [LabelWidth(80)]
        [LabelText("SDK Key")]
        [DisplayAsString]
        public string Tenjin_Key = string.Empty;


    }//class end
    
}//namespace end
