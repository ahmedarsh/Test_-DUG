/*
    SDKBase.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using System.IO;
using UnityEngine;

namespace ZPlaySDK.Core
{
    public delegate void Callback();

    public static class SDKBase
    {
        // SDK Data
        public const string   SDK_Version        = "26.1.1";
        public const string   CompanyName        = "ZPlay";
        public const string PrivacyPolicyURL   = "https://www.zplay.com/privacy-policy";
        public const string TermsOfServicesURL = "https://www.zplay.com/terms-of-service";

        // KeyStore Data
        public const string KeyStorePath  = "Assets/ZPlaySDK/EditorResources/ZPlayKeystore.keystore";
        public const string KeyStoreAlias = "zplay";
        public const string KeyStorePass  = "zplay_123";
        
        // Paths
        public const string SDKIcon     = "Assets/ZPlaySDK/EditorResources/Icon/ZPlay_Icon.png";
        public const string AndroidLogo = "Assets/ZPlaySDK/EditorResources/Logo/Android_Logo.png";
        public const string iOsLogo   = "Assets/ZPlaySDK/EditorResources/Logo/iOS_Logo.png";
        
        public static string LevelsAssetsPath
        {
            get
            {
                if(Application.platform is not RuntimePlatform.Android)
                {
                    if (!Directory.Exists(Path.Combine(Application.streamingAssetsPath, "Levels")))
                        Directory.CreateDirectory(Path.Combine(Application.streamingAssetsPath, "Levels"));
                }//if end

                return Path.Combine(Application.streamingAssetsPath, "Levels"); 
            }//get end
        }//LevelsAssetsPath end
        
        public static string LevelAssetPath(int level) => Path.Combine(LevelsAssetsPath, "Level " + level + ".json");

        public static string CachePath
        {
            get
            {
                string path = Path.Combine(Application.persistentDataPath, "Levels");
                
                if(!Directory.Exists(path))
                    Directory.CreateDirectory(path);

                return path;
            }//get end
        }//CachePath end

        public static string LevelPath(int level) => Path.Combine(CachePath, $"Level {level}.json");

        public static bool IsLevelExistInCache(int level) => File.Exists(LevelPath(level));

        public static int TotalLevelsInCache() => Directory.GetFiles(CachePath).Length;

    }//class end
    
}//namespace end