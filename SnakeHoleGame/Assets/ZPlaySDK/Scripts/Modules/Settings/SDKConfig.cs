/*
    SDKConfig.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

#if UNITY_EDITOR

using System;
using UnityEditor;
using UnityEngine;
using ZPlaySDK.Core;
using ZPlaySDK.Miscellaneous;
// using Facebook.Unity;
using GameAnalyticsSDK;
// using Facebook.Unity.Settings;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using AppLovinMax.Scripts.IntegrationManager.Editor;

#pragma warning disable 0618

namespace ZPlaySDK.Modules.Settings
{
	internal static class SDKConfig
	{
		/// <summary>
		/// Configures all the external SDKs present (AppLovin, Facebook, GameAnalytics, Admob, ByteBrew).
		/// </summary>
		internal static void ConfigureSDKs()
		{
			ApplovinSetup();
			// FacebookSetup();
			GameAnalyticsSetup();

#if UNITY_EDITOR
			EditorUtility.SetDirty(AppLovinSettings.Instance);
			EditorUtility.SetDirty(AppLovinInternalSettings.Instance);
			EditorUtility.SetDirty(GameAnalytics.SettingsGA);
			// EditorUtility.SetDirty(FacebookSettings.Instance);
			AssetDatabase.SaveAssets();
			AssetDatabase.Refresh();
			EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
			ManifestMod.GenerateManifest();
#endif
		}//SDKConfig() end

		/// <summary>
		/// Confgiuring AppLovin and setting IDs.
		/// </summary>
		private static void ApplovinSetup()
		{
			AppLovinSettings.Instance.SdkKey                               = ZDK_Settings.Instance.GameIDs.AppLovinSDKKey;
			AppLovinSettings.Instance.QualityServiceEnabled                = true;
			AppLovinSettings.Instance.SaveAsync();
			AppLovinInternalSettings.Instance.ConsentFlowEnabled           = true;
			AppLovinInternalSettings.Instance.ShouldShowTermsAndPrivacyPolicyAlertInGDPR = true;
			AppLovinInternalSettings.Instance.UserTrackingUsageLocalizationEnabled = true;
			AppLovinInternalSettings.Instance.ConsentFlowEnabled           = true;
			AppLovinInternalSettings.Instance.ConsentFlowPrivacyPolicyUrl  = SDKBase.PrivacyPolicyURL;
			AppLovinInternalSettings.Instance.ConsentFlowTermsOfServiceUrl = SDKBase.TermsOfServicesURL;
			AppLovinInternalSettings.Instance.Save();
			
#if UNITY_ANDROID
			AppLovinSettings.Instance.AdMobAndroidAppId = ZDK_Settings.Instance.GameIDs.AdmobAppID;
#elif UNITY_IOS || UNITY_IPHONE
			AppLovinSettings.Instance.AdMobIosAppId = ZDK_Settings.Instance.GameIDs.AdmobAppID;
#endif
		}//AppLovinSetup() end

		// private static void FacebookSetup()
		// {
		// 	FacebookSettings.AppLabels = new List<string>(new[] { ZDK_Settings.Instance.GameIDs.GameName });
		// 	FacebookSettings.AppIds    = new List<string>(new[] { ZDK_Settings.Instance.GameIDs.FacebookAppID });
		// 	FacebookSettings.ClientTokens = new(){ZDK_Settings.Instance.GameIDs.ClientToken};
			
		// 	if (FB.IsInitialized is false)
		// 		FB.Init();

		// 	GameObject obj = GameObject.Find("UnityFacebookSDKPlugin");

		// 	if (obj != null)
		// 		GameObject.DestroyImmediate(obj);
		// }//FacebookSetup() end

		private static void GameAnalyticsSetup()
		{
			for (; 0 < GameAnalytics.SettingsGA.Platforms.Count ;)
			{
				GameAnalytics.SettingsGA.RemovePlatformAtIndex(0);
			}

			if (ZDK_Settings.Instance.Platform == "Android")
				GameAnalytics.SettingsGA.AddPlatform(RuntimePlatform.Android);
			else if (ZDK_Settings.Instance.Platform.ToUpper() == "IOS")
				GameAnalytics.SettingsGA.AddPlatform(RuntimePlatform.IPhonePlayer);

			GameAnalytics.SettingsGA.UpdateGameKey(0, ZDK_Settings.Instance.GameIDs.GA_GameKey);
			GameAnalytics.SettingsGA.UpdateSecretKey(0, ZDK_Settings.Instance.GameIDs.GA_SecretKey);
			GameAnalytics.SettingsGA.SubmitFpsAverage             = true;
			GameAnalytics.SettingsGA.SubmitFpsCritical            = true;
			GameAnalytics.SettingsGA.NativeErrorReporting         = true;
			GameAnalytics.SettingsGA.SubmitErrors                 = true;
			GameAnalytics.SettingsGA.InfoLogBuild                 = true;
			GameAnalytics.SettingsGA.InfoLogEditor                = true;
			GameAnalytics.SettingsGA.UsePlayerSettingsBuildNumber = true;
			GameAnalytics.SettingsGA.FpsCriticalThreshold         = 15;

			UpdateDefines("gameanalytics_enabled", true, new BuildTargetGroup[] { BuildTargetGroup.iOS, BuildTargetGroup.Android });
		}//GameAnalyticsSetup() end

		private static void UpdateDefines(string entry, bool enabled, BuildTargetGroup[] groups)
		{
			foreach (var group in groups)
			{
				var defines = new List<string>(PlayerSettings.GetScriptingDefineSymbolsForGroup(group).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
				var edited = false;
				if (enabled && !defines.Contains(entry))
				{
					defines.Add(entry);
					edited = true;
				}
				else if (!enabled && defines.Contains(entry))
				{
					defines.Remove(entry);
					edited = true;
				}
				if (edited)
				{
					PlayerSettings.SetScriptingDefineSymbolsForGroup(group, string.Join(";", defines.ToArray()));
				}
			}
		}//UpdateDefines end

	}//class end
	
}//namespace end

#endif