/*
    ProcessTerminator.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

#if UNITY_EDITOR

using System.Diagnostics;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace ZPlaySDK.Miscellaneous
{
    public class ProcessTerminator : IPostprocessBuildWithReport
    {
        public int callbackOrder { get { return 0; } }

        public void OnPostprocessBuild(BuildReport report)
        {
            foreach (Process p in Process.GetProcessesByName("adb"))
                p.CloseMainWindow();

            foreach (Process p in Process.GetProcessesByName("java"))
                p.CloseMainWindow();
        }//OnPostprocessBuild() end

    }//class end

}


#endif