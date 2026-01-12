/*
    SDKBuildGenerator.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using System;
using System.IO;
using UnityEngine;
using System.Collections.Generic;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build.Reporting;
#endif

namespace ZPlaySDK.Utilites
{
    public static class SDKBuildGenerator
    {
        #if UNITY_EDITOR

        //===================================================
        // FIELDS
        //===================================================
        private static readonly string _version = $"{PlayerSettings.bundleVersion}[{PlayerSettings.Android.bundleVersionCode}]";

        //===================================================
        // METHODS
        //===================================================

        /// <summary>
        /// Method return the Build path according to the OS.
        /// </summary>
        /// <param name="target">The Build Target type passed.</param>
        /// <returns>A string of the whole path</returns>
        public static string GetBuildPath(BuildTarget target)
        {
            string path  = System.Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

            //One check only for MacOSX because on MAC the Documents folder is inside the path returned by the above statement
            if(SystemInfo.operatingSystemFamily.Equals(OperatingSystemFamily.MacOSX))
                path += "/Documents";

            if(!Directory.Exists(path + "/_Builds"))
                Directory.CreateDirectory(path + "/_Builds");
            if(!Directory.Exists(path + "/_Builds/" + PlayerSettings.productName))
                Directory.CreateDirectory(path + "/_Builds/" + PlayerSettings.productName);
            path += "/_Builds/" + PlayerSettings.productName;

            switch(target)
            {
                case BuildTarget.iOS:
                    if(!Directory.Exists(path + "/iOS Build"))
                        Directory.CreateDirectory(path + "/iOS Build");
                    path += "/iOS Build";
                break;
                case BuildTarget.Android:
                    if(!Directory.Exists(path + "/Android Build"))
                        Directory.CreateDirectory(path + "/Android Build");
                    path += "/Android Build";
                break;
            }//switch end
            return path;
        }//GetBuildPath() end

        /// <summary>
        /// Method finds and returns the active scenes in build settings.
        /// </summary>
        /// <returns>Return an array of the currently active scenes.</returns>
        private static string[] GetActiveScenes()
        {
            List<string> scenes = new();
            
            foreach(EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if(scene.enabled)
                    scenes.Add(scene.path);
            }//loop end
            return scenes.ToArray();
        }//GetBuildScenes() end

        /// <summary>
        /// Method opens the OS explorer according to the path passed.
        /// </summary>
        /// <param name="path">The path to open.</param>
        private static void OpenInExplorer(string path) => EditorUtility.RevealInFinder(path);

        /// <summary>
        /// Method Generates an Android Platform Build.
        /// </summary>
        public static bool GenerateAndroidBuild(string buildPath, bool isDebug, bool appBundle, bool openPath)
        {
            string buildName = $"{buildPath}/{PlayerSettings.productName}-v{_version}";
            string todayDate = DateTime.Now.ToString("yyyyMMdd_HHmm");

            buildName += $"_{todayDate}";  

            buildName += isDebug ? "(Debug)" : "";

            buildName += appBundle ? ".aab" : ".apk";
            
            EditorUserBuildSettings.development          = false;
            EditorUserBuildSettings.buildAppBundle       = appBundle;
            // EditorUserBuildSettings.androidCreateSymbols = appBundle ? AndroidCreateSymbols.Debugging : AndroidCreateSymbols.Disabled;
            // EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Disabled;

            BuildPlayerOptions buildPlayerOptions = new()
            {
                scenes           = GetActiveScenes(),
                locationPathName = buildName,
                target           = BuildTarget.Android,
                options          = BuildOptions.None
            };

            BuildReport  report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            BuildSummary summary = report.summary;

            if(summary.result == BuildResult.Succeeded)
            {
                if(openPath)
                {
                    // OpenInExplorer(buildName);
                    OpenBuildPath();
                    Debug.Log("Build Generated Successfully for Android Platform");
                }//if end
                return true;
            }//if end
            else
                return false;
        }//MakeAndroidBuild() end
        
        public static void GenerateAppleBuild(bool debug)
        {
            if(UnityEditor.EditorUtility.DisplayDialog("BUILD MAKER", "Do you want to Generate Apple Build?\n\nWARNING\nIf your project is not currently on iOS Platform it will be switched.", "Yes", "No"))
                MakeiOSBuild(debug);
        }//GenerateAppleBuild() end
        
        /// <summary>
        /// Method Generates an iOS Platform Build.
        /// </summary>
        private static void MakeiOSBuild(bool debug)
        {
            string BuildPath = GetBuildPath(BuildTarget.iOS);
            BuildPlayerOptions buildPlayerOptions = new()
            {
                scenes = GetActiveScenes(),
                locationPathName = BuildPath,
                target = BuildTarget.iOS,
                options = debug ? BuildOptions.Development : BuildOptions.None
            };

            //This will append build for iOS if already build exists
            buildPlayerOptions.options = BuildOptions.None;
            if (File.Exists(Path.Combine(BuildPath, "Info.plist")))
            {
                Directory.Delete(BuildPath, true);
                GetBuildPath(BuildTarget.iOS);
            }//if end

            BuildReport report   = BuildPipeline.BuildPlayer(buildPlayerOptions);
            BuildSummary summary = report.summary;

            if(summary.result == BuildResult.Succeeded)
            {
                OpenBuildPath();
                Debug.Log("Build Generated Successfully for iOS Platform to path\n" + BuildPath);
            }//if end
        }//GenerateAppleBuild() end

        /// <summary>
        /// Method open the path at which the build has been generated.
        /// </summary>
        private static void OpenBuildPath()
        {
            string BuildPath = string.Empty;
            switch(EditorUserBuildSettings.activeBuildTarget)
            {
                case BuildTarget.iOS:
                    BuildPath = GetBuildPath(BuildTarget.iOS);

                    if (File.Exists(Path.Combine(BuildPath, "Info.plist")))
                    {
                        if (Directory.Exists(Path.Combine(BuildPath, "Unity-iPhone.xcworkspace")))
                            OpenInExplorer(Path.Combine(BuildPath, "Unity-iPhone.xcworkspace")); //if workspace then open to workspace //Unity-iPhone.xcworkspace
                        else if (Directory.Exists(Path.Combine(BuildPath, "Unity-iPhone.xcodeproj")))
                            OpenInExplorer(Path.Combine(BuildPath, "Unity-iPhone.xcodeproj"));   //else if xcodeproj found then open to xcodeproj
                        return;
                    }//if end
                    break;
                case BuildTarget.Android:
                    BuildPath = GetBuildPath(BuildTarget.Android);
                    
                    string file1 = Directory.GetFiles(BuildPath)[0];

                    if(File.Exists(Path.Combine(BuildPath, file1)))
                        OpenInExplorer(Path.Combine(BuildPath, file1));
                    else
                        OpenInExplorer(BuildPath);
                break;
                default:
                    BuildPath = Application.persistentDataPath;
                break;
            }//switch end
            OpenInExplorer(BuildPath); 
        }//OpenBuildPath() end

        #endif

    }//class end

}//namespace end