/*
    SDKLogs.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using UnityEngine;
// using ZPlaySDK.Modules.Settings;

namespace ZPlaySDK.Utilites
{
    public static class SDKLogs
    {
        //===================================================
        // METHODS
        //===================================================
        public static void ShowMessage(string message)
        {
            // if(ZDK_Settings.Instance.InternalLogs)
                Debug.Log("<b><color=#22a7f0>SDK Log : </color></b>" + message);
        }//ShowMessage() end

        public static void ShowWarning(string message)
        {
            // if(ZDK_Settings.Instance.InternalLogs)
                Debug.LogWarning("<b><color=#22a7f0>SDK Log : </color></b>" + message);
        }//ShowWarning() end

        public static void ShowError(string message)
        {
            // if(ZDK_Settings.Instance.InternalLogs)
                Debug.LogError("<b><color=#22a7f0>SDK Log : </color></b>" + message);
        }//ShowError() end

    }//class end
    
}//namespace end
