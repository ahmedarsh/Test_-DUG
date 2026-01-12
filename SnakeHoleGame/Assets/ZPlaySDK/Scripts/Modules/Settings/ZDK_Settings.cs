/*
    ZDK_Settings.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using System.IO;
using UnityEngine;
using ShadyInspector;
using ZPlaySDK.Core;
using ZPlaySDK.Data;
using GameAnalyticsSDK;
using ZPlaySDK.Utilites;
using static MaxSdkBase;
using System.Threading.Tasks;
using UnityEngine.Purchasing;
using IDs = ZPlaySDK.Data.IDs;
using System.Collections.Generic;

#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
#endif

#pragma warning disable 0414

namespace ZPlaySDK.Modules.Settings
{
    [HideMonoScript]
    [Icon(SDKBase.SDKIcon)]
    public sealed class ZDK_Settings : ScriptableObject
    {

        #region Fields
        //===================================================
        // FIELDS
        //===================================================
        [DrawTexture("$GetIcon", Width = 200, Height = 50, Center = true, HorizontalLine = true)]
        [Switch]
        [SdfIcon(nameof(GetDebugIcon))]
        [SerializeField] bool _debug = false;
        [Title("Project Settings")]
        [ShowIf(nameof(IsAndroid))]
        [HideLabel]
        [InlineProperty]
        [SerializeField] ProjectVersion _androidVersion = new();
        [HideIf(nameof(IsAndroid))]
        [HideLabel]
        [InlineProperty]
        [SerializeField] ProjectVersion _iOSVersion = new();
        [EnumToggleButtons]
        [PropertySpace]
        [SdfIcon(nameof(GetOrientationIcon))]
        [SerializeField] Orientation _orientation = Orientation.Portrait;
        [ShowIf(nameof(IsAndroid), true)]
        [Space]
        [Switch]
        [SdfIcon(nameof(GetKeyStoreIcon))]
        [SerializeField] bool _applyKeystore = false;

        [Title("Logs")]
        [OnValueChanged(nameof(SetLogLevel))]
        [LabelText("SDK Logs")]
        [Switch]
        [SdfIcon(SdfIconType.CodeSlash)]
        [SerializeField] bool _sdkLogs = true;
        [Switch]
        [SdfIcon(SdfIconType.TerminalPlus)]
        [SerializeField] bool _deviceConsole = true;
        [Switch]
        [SdfIcon(SdfIconType.TerminalX)]
        [SerializeField] bool _maxMediationDebugger = false;

        [Space]
        [Title("Firebase")]
        [Switch]
        [SdfIcon(nameof(GetRemoteConfigIcon))]
        [SerializeField] bool _remoteConfig = true;
        [Switch]
        [SdfIcon(nameof(GetStorageIcon))]
        [SerializeField] bool _firebaseStorage = true;
        [Space]
        [ShowIf(nameof(_firebaseStorage))]
        [Unit("Levels")]
        [SdfIcon(SdfIconType.BoxArrowDown)]
        [SerializeField] int _levelsToLoad = 2;
        [ShowIf(nameof(_firebaseStorage))]
        [Unit("URL")]
        [SdfIcon(SdfIconType.Globe)]
        [SerializeField] string _storageURL = "gs://water-mania.firebasestorage.app";

        [Title("Ad Settings")]
        [Switch]
        [SdfIcon(nameof(GetAdIcon))]
        [SerializeField] bool _enableAds = true;
        [Switch]
        [SdfIcon(nameof(GetInternetIcon))]
        [SerializeField] bool _internetRequired = false;
        [Space]
        [EnumPaging]
        [ShowIf(nameof(BannerAdEnabled))]
        [SdfIcon(SdfIconType.Columns)]
        [SerializeField] AdViewPosition _bannerPosition = AdViewPosition.BottomCenter;
        [ShowIf(nameof(BannerAdEnabled))]
        [Switch]
        [SdfIcon(nameof(GetBannerColorIcon))]
        [SerializeField] bool _useBannerColor = true;
        [ShowIf(nameof(BannerAdEnabled))]
        [ShowIf(nameof(_useBannerColor))]
        [EnumToggleButtons]
        [SdfIcon(SdfIconType.DropletHalf)]
        [SerializeField] BannerColor _bannerColor = BannerColor.Black;

        [PropertySpace(10)]
        [HideLabel]
        [InlineProperty]
        // [SdfIcon(SdfIconType.Stack)]
        [SerializeField] IDs _gameIds = new();

        [PropertySpace(5)]
        [LabelText("In App ID's")]
        [TableList(Draggable = false, HideRemoveButton = true, HideAddButton = true, MakeCountReadOnly = true, ShowIndexLabels = true, ShowElementLabels = true)]
        // [SdfIcon(SdfIconType.Shop)]
        [SerializeField] List<InAppPackage> _inAppPackages = null;

        //===================================================
        // PRIVATE FIELDS
        //===================================================
        private bool _canUpdate = true;

        #endregion

        #region Properties

        //===================================================
        // PROPERTIES
        //===================================================
        public bool    Debug          => _debug;
        private string CurrentPlatform => IsAndroid() ? "Android" : "iOS";
        internal string Platform => _gameIds.Platform;
        public string Version => IsAndroid() ? _androidVersion.Version : _iOSVersion.Version;
        public int BuildNumber => IsAndroid() ? _androidVersion.BuildNumber : _iOSVersion.BuildNumber;
        public string BundleID => _gameIds.BundleID;
        public bool RemoteConfigEnabled => _remoteConfig;
        public bool FirebaseStorageEnabled => _firebaseStorage;
        public int LevelsToLoad => _levelsToLoad;
        public string StorageURL => _storageURL;
        internal bool EnableAds => !Application.isEditor || _enableAds;
        internal bool InternalLogs => _sdkLogs;
        internal bool DeviceConsole => _deviceConsole;
        internal bool MaxMediationDebugger => _maxMediationDebugger;
        internal bool InternetRequired => _internetRequired;
        public bool UseBannerColor => _useBannerColor;
        public BannerColor BannerColor => _bannerColor;
        internal bool BannerAdEnabled => !string.IsNullOrEmpty(_gameIds.BannerAdID);
        internal bool InterstitialAdEnabled => !string.IsNullOrEmpty(_gameIds.InterstitialAdID);
        internal bool RewardedAdEnabled => !string.IsNullOrEmpty(_gameIds.RewardedVideoAdID);
        public bool GameAnalyticsEnabled => !string.IsNullOrEmpty(_gameIds.GA_GameKey);
        public bool FacebookEnabled => !string.IsNullOrEmpty(_gameIds.FacebookAppID);
        internal bool InAppsEnabled => _inAppPackages != null && _inAppPackages.Count > 0;
        internal bool TenjinEnabled => !string.IsNullOrEmpty(_gameIds.Tenjin_Key);

        public AdViewPosition BannerPosition => _bannerPosition;
        public IDs GameIDs => _gameIds;
        
        private Texture2D GetIcon => EditorGUIUtility.Load(IsAndroid() ? SDKBase.AndroidLogo : SDKBase.iOsLogo) as Texture2D;
        private Texture2D GetAdvancedIcon => EditorGUIUtility.Load(SDKBase.SDKIcon) as Texture2D;
        private SdfIconType GetDebugIcon => _debug ? SdfIconType.BugFill : SdfIconType.Bug;
        private SdfIconType GetOrientationIcon => _orientation == Orientation.Portrait ? SdfIconType.Phone : SdfIconType.PhoneLandscape;
        private SdfIconType GetKeyStoreIcon => _applyKeystore ? SdfIconType.KeyFill : SdfIconType.Key;
        private SdfIconType GetRemoteConfigIcon => _remoteConfig ? SdfIconType.CloudArrowDown : SdfIconType.Cloud;
        private SdfIconType GetStorageIcon => _firebaseStorage ? SdfIconType.CloudArrowDown : SdfIconType.Cloud;
        private SdfIconType GetAdIcon => _enableAds ? SdfIconType.BadgeAdFill : SdfIconType.BadgeAd;
        private SdfIconType GetInternetIcon => _internetRequired ? SdfIconType.Wifi : SdfIconType.WifiOff;
        private SdfIconType GetBannerColorIcon => _useBannerColor ? SdfIconType.DropletFill : SdfIconType.Droplet;
        
        #endregion

        #region Singleton Implementation

        private const string AssetName = "ZDK_Settings";
        private const string AssetPath = "Assets/ZPlaySDK/Resources";
        private const string AssetExtension = ".asset";
        private static ZDK_Settings _instance = null;

        public static ZDK_Settings Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Resources.Load(AssetName) as ZDK_Settings;

                    if (_instance == null)
                    {
                        _instance = CreateInstance<ZDK_Settings>();
#if UNITY_EDITOR
                        AssetDatabase.CreateAsset(_instance, Path.Combine(AssetPath, $"{AssetName}{AssetExtension}"));
#endif
                    }//if end
                }//if end

                return _instance;
            }//get end
        }//Instance end

#if UNITY_EDITOR

        [MenuItem("ZPlay SDK/ZDK Settings %#z")]
        public static void SelectSettings() => Selection.activeObject = Instance;

#endif

        #endregion

        #region Methods

        //===================================================
        // METHODS
        //===================================================
        
        private bool IsAndroid()
        {
#if UNITY_ANDROID
            return true;
#else
            return false;
#endif
        }//IsAndroid() end


        private void SetLogLevel()
        {
            GameAnalytics.SettingsGA.InfoLogEditor = _sdkLogs;
            GameAnalytics.SettingsGA.InfoLogBuild = _sdkLogs;
            GameAnalytics.SettingsGA.VerboseLogBuild = _sdkLogs;

#if UNITY_EDITOR
            EditorUtility.SetDirty(GameAnalytics.SettingsGA);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
#endif
        }//SetLogLevel() end

        public string GetInAppID(int index) => _inAppPackages[index].ID;

        public InAppPackage[] GetInApps => _inAppPackages.ToArray();

#if UNITY_EDITOR
        [Title("SETUP PROJECT")]
        [PropertySpace(10)]
        [EnableIf(nameof(_canUpdate), true)]
        [Button(ButtonSizes.Large, "UPDATE PROJECT"), GUIColor(0.1f, 0.7f, 1.0f, 1f)]
        public void UpdateProject()
        {
#if !UNITY_ANDROID && !UNITY_IOS
            EditorUtility.DisplayDialog("ZPlaySDK Warning", "Please shift your Build Platform to Android or iOS to use this SDK.", "Okay");
            UnityEngine.Debug.Log("<b><color=yellow>ZPlaySDK Warning: Please shift your Build Platform to Android or iOS to use this SDK.</color></b>");
            return; // Exit the method early
#endif
            if (_canUpdate is false)
                return;
                
            EditorApplication.delayCall += () =>
            {
                _canUpdate = false;
                GameIDs ids = JsonUtility.FromJson<GameIDs>(Resources.Load<TextAsset>("GameIdsFile").ToString());
                _gameIds = ids.IDs.Find(ids => ids.Platform.ToUpper() == EditorUserBuildSettings.activeBuildTarget.ToString().ToUpper());

                LoadInAppCSV();

                PlayerSettings.companyName = SDKBase.CompanyName;
                PlayerSettings.productName = _gameIds.GameName;
                PlayerSettings.bundleVersion = Version;

                if (_orientation == Orientation.Portrait)
                {
                    PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
                }//if end
                else if (_orientation == Orientation.Landscape)
                {
                    PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
                    PlayerSettings.useAnimatedAutorotation = true;
                    PlayerSettings.allowedAutorotateToPortrait = false;
                    PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
                    PlayerSettings.allowedAutorotateToLandscapeLeft = _orientation == Orientation.Landscape;
                    PlayerSettings.allowedAutorotateToLandscapeRight = _orientation == Orientation.Landscape;
                }//else end

                if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
                {
                    PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, _gameIds.BundleID);
                    PlayerSettings.Android.bundleVersionCode = BuildNumber;
                    PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)25;
                    PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35;
                    PlayerSettings.Android.useCustomKeystore = _applyKeystore;
                    PlayerSettings.Android.keystoreName = _applyKeystore ? SDKBase.KeyStorePath : string.Empty;
                    PlayerSettings.Android.keystorePass = _applyKeystore ? SDKBase.KeyStorePass : string.Empty;
                    PlayerSettings.Android.keyaliasName = _applyKeystore ? SDKBase.KeyStoreAlias : string.Empty;
                    PlayerSettings.Android.keyaliasPass = _applyKeystore ? SDKBase.KeyStorePass : string.Empty;
                }//if end
                else if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.iOS)
                {
                    PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
                    PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, _gameIds.BundleID);
                    PlayerSettings.iOS.buildNumber = BuildNumber.ToString();
                    PlayerSettings.iOS.targetOSVersionString = "15.0";
                    PlayerSettings.iOS.appleEnableAutomaticSigning = true;
                }//else if end

                SDKConfig.ConfigureSDKs();
                
                EditorApplication.delayCall += () =>
                {
                    EditorUtility.RequestScriptReload();
                    _canUpdate = true;
                    UnityEngine.Debug.Log($"<b><color=#22a7f0>ZPlaySDK v{SDKBase.SDK_Version} | PROJECT UPDATED</color></b>");
                };
            };
        }//FetchIDs() end

        private void LoadInAppCSV()
        {
            string filename = null;

#if UNITY_ANDROID
            filename = "InAppID(Android)";
#elif UNITY_IOS
            filename = "InAppID(iOS)";
#endif

            TextAsset csvFile = Resources.Load<TextAsset>(filename);
            if (csvFile == null)
            {
                SDKLogs.ShowMessage("InApp CSV file not found in Resources: " + filename);
                _inAppPackages = null;
                return;
            }//if end

            _inAppPackages = new();
            string[] lines = csvFile.text.Split('\n');

            for (int i = 1; i < lines.Length; i++) // Skip header row
            {
                string[] values = lines[i].Split(',');
                if (values.Length >= 2)
                {
                    InAppPackage package = new()
                    {
                        ID = values[0].Trim(),
                        Type = (ProductType)ConvertType(values[1].Trim()),
                        Price = values.Length > 2 ? values[2].Trim() : ""
                    };
                    _inAppPackages.Add(package);
                    _inAppPackages[i - 1].Index = i - 1;
                }//if end
            }//loop end
        }//LoadInAppCSV() end

        private int ConvertType(string type) => type.ToLower() == "non-consumable" ? 1 : 0; // Default to 0 (consumable)
        
        [Title("BUILD GENERATOR")]
        [HideIf(nameof(IsAndroid))]
        [PropertySpace(10)]
        [Button(ButtonSizes.Large, "GENERATE DEBUG BUILD iOS"), GUIColor(1.0f, 0.4f, 0.4f, 1f)]
        private void GenerateDebugBuildiOS()
        {
            _debug = true;
            _deviceConsole = true;
            
            EditorApplication.delayCall += () =>
            {
                EditorUtility.SetDirty(this);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                EditorUserBuildSettings.development = true;
                SDKBuildGenerator.GenerateAppleBuild(_debug);
            };
        }//GenerateDebugBuildiOS() end
        
        [HideIf(nameof(IsAndroid))]
        [PropertySpace(10)]
        [Button(ButtonSizes.Large, "GENERATE RELEASE BUILD iOS"), GUIColor(0f, 1.0f, 0.6f, 1f)]
        private void GenerateReleaseBuildiOS()
        {
            _debug = false;
            _deviceConsole = false;
            _maxMediationDebugger = false;
            EditorApplication.delayCall += () =>
            {
                EditorUtility.SetDirty(this);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                EditorUserBuildSettings.development = false;
                SDKBuildGenerator.GenerateAppleBuild(_debug);
            };
        }//GenerateReleaseBuildiOS() end
        
        [Title("BUILD GENERATOR")]
        [ShowIf(nameof(IsAndroid))]
        [PropertySpace(10)]
        [Button(ButtonSizes.Large, "GENERATE DEBUG APK"), GUIColor(1.0f, 0.4f, 0.4f, 1f)]
        private async void GenerateDebugApk()
        {
            if (EditorUtility.DisplayDialog("BUILD GENERATOR", "Do you want to Generate Debug APK?\n\nWARNING\nIf your project is not on Android platform it will be switched.", "Yes", "No"))
            {
                string buildPath = SDKBuildGenerator.GetBuildPath(BuildTarget.Android);

                if (Directory.Exists(buildPath))
                    Directory.Delete(buildPath, true);

                buildPath = SDKBuildGenerator.GetBuildPath(BuildTarget.Android);

                _debug = true;
                _sdkLogs = true;
                EditorUtility.SetDirty(Instance);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                await Task.Delay(100);
                SDKBuildGenerator.GenerateAndroidBuild(buildPath, _debug, false, true);
            }
        }//GenerateDebugApk() end
        
        [ShowIf(nameof(IsAndroid))]
        [PropertySpace(10)]
        [Button(ButtonSizes.Large, "GENERATE ANDROID BUILDS"), GUIColor(0f, 1.0f, 0.6f, 1f)]
        private async void GenerateBuilds()
        {
            if(EditorUtility.DisplayDialog("BUILD GENERATOR", "Do you want to Generate Android Builds?\n\nWARNING\nIf your project is not on Android platform it will be switched.", "Yes", "No"))
            {
                string buildPath = SDKBuildGenerator.GetBuildPath(BuildTarget.Android);
                
                if(Directory.Exists(buildPath))
                    Directory.Delete(buildPath, true);

                buildPath = SDKBuildGenerator.GetBuildPath(BuildTarget.Android);

                //Making apk build with console on
                // BuildReportTool.Options.CollectBuildInfo               = false;
                // BuildReportTool.Options.AutoShowWindowAfterNormalBuild = false;
                _debug = true;
                _sdkLogs = true;
                EditorUtility.SetDirty(Instance);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                await Task.Delay(100);
                if(SDKBuildGenerator.GenerateAndroidBuild(buildPath, _debug, false, false))
                {
                    //Making apk build with console off
                    // _deviceConsole = false;
                    _debug = false;
                    _sdkLogs = false;
                    EditorUtility.SetDirty(Instance);
                    AssetDatabase.SaveAssets();
                    AssetDatabase.Refresh();
                    
                    await Task.Delay(100);
                    if(SDKBuildGenerator.GenerateAndroidBuild(buildPath, _debug, false, false))
                    {
                        //Making aab App Bundle
                        // BuildReportTool.Options.CollectBuildInfo               = true;
                        // BuildReportTool.Options.AutoShowWindowAfterNormalBuild = true;
                        // _deviceConsole        = false;
                        // _maxMediationDebugger = false;
                        // _adapterDebug = false;
                        _debug = false;
                        _sdkLogs = false;
                        _maxMediationDebugger = false;
                        EditorUtility.SetDirty(Instance);
                        AssetDatabase.SaveAssets();
                        AssetDatabase.Refresh();
                        await Task.Delay(100);
                        SDKBuildGenerator.GenerateAndroidBuild(buildPath, _debug, true, true);
                    }//if end
                }//if end
            }//if end
        }//GenerateBuild() end

#endif

        #endregion

    }//class end

}//namespace end
