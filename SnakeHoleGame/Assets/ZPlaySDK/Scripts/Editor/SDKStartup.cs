/*
    SDKStartUp.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using UnityEngine;
using UnityEditor;
using ZPlaySDK.Core;
using ZPlaySDK.Modules.Settings;

namespace ZPlaySDK.Editor
{
    [InitializeOnLoad]
    public class SDKStartup
    {
        private static string _key = "SDK~Imported" + Application.productName;

        static SDKStartup()
        {
            // Import Message
            if(!EditorPrefs.HasKey(_key))
            {	
                EditorPrefs.SetInt(_key, 1);
                EditorUtility.DisplayDialog("ZPlay", $"ZPlay SDK v{SDKBase.SDK_Version} | Imported Successfully!\n\nPlease read out the Changelog and Documentation.\nStrictly! Do not make any custom changes inside SDK scripts.", "Okay");
            }//if end
            
            // Project startup 
            if (!SessionState.GetBool("SDK~Startup", false))
            {
                SessionState.SetBool("SDK~Startup", true);
                UpdateProject();
            }//if end
        }//SDKStartup() end

        private static void UpdateProject()
        {
            EditorApplication.delayCall += () =>
            {
                ZDK_Settings.Instance.UpdateProject();
            };
        }//UpdateProject() end

    }//class end
}