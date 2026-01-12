/*
    ZPlayEditor.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

#if UNITY_EDITOR

using System.IO;
using UnityEngine;
using UnityEditor;
using GameAnalyticsSDK;
using ZPlaySDK.Modules.Settings;
using UnityEditor.SceneManagement;

namespace ZPlaySDK.Editor
{
	public class SDKSetup : EditorWindow
	{
		[MenuItem("ZPlay SDK/SDK Setup", false, 100)]
		private static void Create()
		{
			if (FindAnyObjectByType<ZDK_Manager>() == null)
				new GameObject("ZDK~ZDK Manager").AddComponent<ZDK_Manager>();

			if (FindAnyObjectByType<GameAnalytics>() == null)
				new GameObject("GameAnalytics").AddComponent<GameAnalytics>();

			EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
			EditorUtility.DisplayDialog("ZPlay SDK", "SDK Successfully Configured", "Okay");
			
			ZDK_Settings.Instance.UpdateProject();
			ZDK_Settings.SelectSettings();
		}//Create() end

		// [MenuItem("ZPlay SDK/Remove SDK")]
		// private static void RemoveSDK()
		// {
		// 	if(EditorUtility.DisplayDialog("ZPlay SDK", "WARNING\nDo you want to remove the SDK?", "Yes", "No"))
		// 	{
		// 		string[] directories = new string[] {   "Adjust",
		// 												"ByteBrewSDK",
		// 												"Editor Default Resources",
		// 												"ExternalDependencyManager",
		// 												"FacebookSDK",
		// 												"GameAnalytics",
		// 												"GoogleMobileAds",
		// 												"GooglePlayPlugins",
		// 												"MaxSdk",
		// 												"Plugins/Android",
		// 												"Plugins/iOS",
		// 												"Plugins/tvOS",
		// 												"Resources/GameAnalytics",
		// 												"RevenueCat",
		// 												"StreamingAssets",
		// 												"Firebase",
		// 												"ZPlay SDK"
		// 											};

		// 		// string[] files = new string[] { "google-services.json",
		// 		// 								"GoogleService-Info.plist"};

		// 		// foreach (string path in files)
		// 		// {
		// 		// 	if(File.Exists(Path.Combine("Assets", path)))
		// 		// 	{
		// 		// 		File.Delete(Path.Combine("Assets", path));
		// 		// 		File.Delete(Path.Combine("Assets", path + ".meta"));
		// 		// 	}//if end
		// 		// }//loop end

		// 		foreach (string path in directories)
		// 		{
		// 			if(Directory.Exists(Path.Combine("Assets", path)))
		// 			{
		// 				Directory.Delete(Path.Combine("Assets", path), true);
		// 				File.Delete(Path.Combine("Assets", path + ".meta"));
		// 			}//if end
		// 		}//loop end

		// 		AssetDatabase.Refresh();
		// 	}//if end
		// }//RemoveSDK() end

	}//class end
	
}//namespace end

#endif