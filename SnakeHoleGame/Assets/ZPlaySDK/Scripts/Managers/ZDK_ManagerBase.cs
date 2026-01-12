/*
    ZDK_ManagerBase.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using UnityEngine;
using DG.Tweening;
using ShadyInspector;
using ZPlaySDK.Core;
using ZPlaySDK.Data;
using ZPlaySDK.Utilites;
using IngameDebugConsole;
using System.Collections;
using ZPlaySDK.Modules.Ads;
using ZPlaySDK.Modules.InApp;
using ZPlaySDK.Modules.Dialogs;
using ZPlaySDK.Modules.Settings;
using ZPlaySDK.Modules.Analytics;
using UnityEngine.SceneManagement;
using ZPlaySDK.Modules.FirebaseUtils;

namespace ZPlaySDK
{
	[HideMonoScript]
	[Icon(SDKBase.SDKIcon)]
	public abstract class ZDK_ManagerBase : MonoBehaviour 
	{
		//===================================================
		// FIELDS
		//===================================================
		// Instance
		private static ZDK_ManagerBase _instance  = null;
		// Fields
		private bool            _isInAppReady     = false;
    	private bool            _loadComplete     = false;
		private AsyncOperation  _async            = null;
		private PrivacyPolicy   _privacyPolicy    = null;
		// private GameTime        _gameTime         = null;
		private InternetChecker _internetChecker  = null;
		private FirebaseManager _firebaseManager  = null;
		// Handlers
		private AnalyticsHandler _analyticsHandler = null;
		private InAppHandler     _inAppHandler     = null;
		// Ad Fields
		private BannerAd       _bannerAd       = null;
		private InterstitialAd _interstitialAd = null;
		private RewardedAd     _rewardedAd     = null;

		//===================================================
		// PROTECTED FIELDS
		//===================================================
		protected string Version      {get; private set;} = string.Empty;
		protected float  LoadProgress {get; private set;} = 0f;
		protected bool   SceneActivation => _async == null ? false : _async.allowSceneActivation;
		
		//===================================================
		// PUBLIC PROPERTIES
		//===================================================
		public static ZDK_ManagerBase Instance => _instance;
		public FirebaseManager FirebaseManager => _firebaseManager;
		public AnalyticsHandler AnalyticsHandler => _analyticsHandler;
		public static bool RemoveAds {get; private set;} = false;
		// public double GetPlayTimeSeconds => _gameTime.GetPlayTimeSeconds;
		// public static int TotalAdCount => SDKPrefsHandler.SDKAdCount;
		public static bool InternetAvailable => InternetChecker.InternetAvailable || !ZDK_Settings.Instance.InternetRequired;

		//===================================================
		// PROTECTED METHODS
		//===================================================
		protected virtual void Start()
		{
			SDKLogs.ShowMessage($"SDKv{SDKBase.SDK_Version}\n{Application.productName} v{ZDK_Settings.Instance.Version} ({ZDK_Settings.Instance.BuildNumber})\nDevice Serial:{SystemInfo.deviceUniqueIdentifier}");
			Version = $"Version: {ZDK_Settings.Instance.Version} [{ZDK_Settings.Instance.BuildNumber}]";
			LoadProgress = 0;
			RemoveAds = SDKPrefsHandler.SDKRemoveAd;
			
			if (ZDK_Settings.Instance.Debug)
				InitDebugConsole();

			InternetCheckerInit(Init);
		}//Start() end

		protected virtual void Update()
		{
			if (_async != null && !_async.isDone)
			{
				if (LoadProgress < 0.8f)
				{
					LoadProgress = Mathf.Lerp(LoadProgress, _async.progress, Time.deltaTime);
				}//if end
				else if (LoadProgress >= 0.8f && LoadProgress != 1f)
				{
					if (_async.progress >= 0.9f && !_loadComplete)
					{
						_loadComplete = true;
						StartCoroutine(ActivateScene());
					}//if end
				}//else if end
			}//if end
		}//Update() end

		protected abstract void LoadCallback();

		//===================================================
		// PRIVATE METHODS
		//===================================================
		private void Awake()
		{
			Screen.sleepTimeout = SleepTimeout.NeverSleep;
			Application.targetFrameRate = 60;

			if(_instance == null)
			{	
				_instance = GetComponent<ZDK_ManagerBase>();
				DontDestroyOnLoad(this);
			}//if end
			else
			{
				if(this != _instance)
					Destroy(gameObject);
			}//else end
		}//Awake() end

		private void InitDebugConsole()
		{
			DebugLogManager InGameLogs = FindFirstObjectByType<DebugLogManager>();

			if (InGameLogs==null)
				Instantiate(Resources.Load<GameObject>("IngameDebugConsole"));

			Application.targetFrameRate = 60;
		}//InitDebugConsole() end
		
		private void InternetCheckerInit(Callback callBack)
		{
			if (ZDK_Settings.Instance.InternetRequired)
			{
				if (_internetChecker == null)
				{
					_internetChecker = Instantiate(Resources.Load<InternetChecker>("SDK~Internet Checker"), transform);
					_internetChecker.Init(callBack);
				}//if end
			}//if end
			else
				callBack?.Invoke();
		}//InternetCheckerInit() end	

		private void Init()
		{
			if(ZDK_Settings.Instance.EnableAds is false)
				RemoveAds = true;

			// if (_gameTime == null)
			// 	_gameTime = CreateSDKObject<GameTime>();

			// _gameTime.Init();
			
			MaxSdkCallbacks.OnSdkInitializedEvent += (MaxSdkBase.SdkConfiguration sdkConfiguration) => 
			{
			
// #if UNITY_IOS || UNITY_IPHONE
// 				if (MaxSdkUtils.CompareVersions(UnityEngine.iOS.Device.systemVersion, "14.5") != MaxSdkUtils.VersionComparisonResult.Lesser)
// 				{
// #if !UNITY_EDITOR
// 					iOS.AdSettings.SetAdvertiserTrackingEnabled(true);	
// #endif
// 				}//if end
// #endif

				// if (ZDK_Settings.Instance.InternalLogs)
				// {
				// 	if(ZDK_Settings.Instance.MaxMediationDebugger)
				// 	{
				// 		MaxSdk.ShowMediationDebugger();
				// 		MaxSdk.SetVerboseLogging(true);
				// 	}//if end
				// }//if end
				// else
					MaxSdk.SetVerboseLogging(false);

				MaxSdk.SetHasUserConsent(true);
				_isInAppReady   = false;

				if(_firebaseManager == null)
					_firebaseManager = CreateSDKObject<FirebaseManager>();

				_firebaseManager.Initialize();

				if(_analyticsHandler == null)
					_analyticsHandler = CreateSDKObject<AnalyticsHandler>();
				
				_analyticsHandler.Init(ZDK_Settings.Instance.GameIDs.Tenjin_Key);
				RequestAds();
                StartCoroutine(LoadScene());
            };//OnSdkInitializedEvent callback end

			// MaxSdk.SetSdkKey(SDKBase.AppLovinSDKKey);
			MaxSdk.InitializeSdk();
			SDKLogs.ShowMessage("SDK~MAX SDK Initialized");
		}//Init() end

		private T CreateSDKObject<T>() where T : MonoBehaviour
		{
			GameObject obj = new($"SDK~{typeof(T).Name}");
			obj.transform.SetParent(transform);
			return obj.AddComponent<T>();
		}//CreateSDKObject() end

		private IEnumerator LoadScene()
		{
			// if(SaveData.Instance.FirstRun)
			// 	_async = SceneManager.LoadSceneAsync((int)Scenes.MiniGame);
			// else
			// {
			// if(LivesManager.Instance.CanStartLevel)
			// {
			// 	Task asyncTask = LevelManager.Instance.LoadLevel(SaveData.Instance.Level);
			// 	while (!asyncTask.IsCompleted)
			// 	{
			// 		yield return null;
			// 	}

			// 	_async = SceneManager.LoadSceneAsync((int)Scenes.Gameplay);
			// }//if end
			// else
			// 	_async = SceneManager.LoadSceneAsync((int)Scenes.MainMenu);
			// }//else end
			
			
			_async = SceneManager.LoadSceneAsync(1);
        	_async.allowSceneActivation = false;
			yield return null;
		}//LoadScene() end

		private IEnumerator ActivateScene()
		{
			while(!_isInAppReady)
			{
				yield return new WaitForSeconds(0.1f);
				LoadProgress = Mathf.Lerp(LoadProgress, 1f, Time.deltaTime);

				if(LoadProgress >= 0.98f)
					break;

			}//loop end

			ActivateScene2();
		}//ActivateScene() end

		private void ActivateScene2()
		{
			DOTween.To(()=> LoadProgress, x=> LoadProgress = x, 1f, 0.2f).SetEase(Ease.InOutSine).OnComplete(()=>
			{
				LoadCallback();
				_async.allowSceneActivation = true;
				// TransitionUI.Instance.SplashSDK(()=>_async.allowSceneActivation = true);
			});//Tween end
		}//ActivateScene2() end

        private void RequestAds()
		{
			SDKLogs.ShowMessage("Initializing Ads");

			if(!MaxSdk.IsInitialized())
			{
				SDKLogs.ShowWarning("MAX not initialized!");
				return;
			}//if end
			
			if (ZDK_Settings.Instance.InAppsEnabled && ZDK_Settings.Instance.GetInApps.Length > 0)
			{
				if(_inAppHandler == null)
					_inAppHandler = CreateSDKObject<InAppHandler>();

				_inAppHandler.Init(()=>_isInAppReady = true);
			}//if end
			else
				_isInAppReady = true;

			if (!RemoveAds)
			{
				if(ZDK_Settings.Instance.BannerAdEnabled)
				{
					if(_bannerAd == null)
						_bannerAd = CreateSDKObject<BannerAd>();
					
					_bannerAd.Init(ZDK_Settings.Instance.GameIDs.BannerAdID);
				}//if end

				if (ZDK_Settings.Instance.InterstitialAdEnabled)
				{
					if(_interstitialAd == null)
						_interstitialAd = CreateSDKObject<InterstitialAd>();

					_interstitialAd.Init(ZDK_Settings.Instance.GameIDs.InterstitialAdID);
				}//if end
			}//if end
			else
				_isInAppReady = true;

			if(ZDK_Settings.Instance.RewardedAdEnabled)
			{
				if(_rewardedAd == null)
					_rewardedAd = CreateSDKObject<RewardedAd>();

				_rewardedAd.Init(ZDK_Settings.Instance.GameIDs.RewardedVideoAdID);
			}//if end

		}//RequestAds() end

		public void InternalPrivacyPolicyDialog()
		{
			if(_privacyPolicy == null)
				_privacyPolicy = Instantiate(Resources.Load<PrivacyPolicy>("PrivacyPolicy"), transform);
			
			_privacyPolicy.OpenDialog();
		}//PrivacyPolicyDialog() end

		//===================================================
		// PUBLIC METHODS
		//===================================================
		public void RemoveAllAds()
		{
			SDKPrefsHandler.SDKRemoveAd = true;
			DestroyBannerAd();
			Destroy(_interstitialAd);
			RemoveAds = true;
		}//RemoveAllAds() end

		public void ShowBannerAd()
		{
			if(RemoveAds || _bannerAd == null)
				return;

			_bannerAd.ShowBannerAd();
		}//ShowBannerAd() end

		public void HideBannerAd()
		{
			if(_bannerAd == null)
				return;

			_bannerAd.HideBannerAd();
		}//HideBannerAd() end

		public void DestroyBannerAd()
		{
			if(_bannerAd == null)
				return;

			_bannerAd.DestroyBannerAd();
			Destroy(_bannerAd);
		}//DestroyBannerAd() end

		public bool IsInterstitialAdAvailable()
		{
			if(RemoveAds || _interstitialAd == null)
				return false;
			
			return _interstitialAd.IsInterstitialAvailable();
		}//IsInterstitialAvailable() end

		public void ShowInterstitialAd(Callback successCallback, Callback failCallback)
		{
			if(RemoveAds || _interstitialAd == null)
			{
				failCallback?.Invoke();
				return;
			}//if end

			_interstitialAd.ShowInterstitial(successCallback, failCallback);
		}//ShowInterstitial() end

		public bool IsRewardedVideoAvailable()
		{
			if(_rewardedAd == null)
				return false;

			return _rewardedAd.IsRewardedAvailable();
		}//IsRewardedAvailable() end

		public void ShowRewardedVideoAd(RewardedAdPlacement placementName, Callback successCallback, Callback failCallback)
		{
			// failCallback += ()=>MessageUI.Instance?.ShowMessage("Ad Not Available!");
			if(_rewardedAd == null)
			{
				failCallback?.Invoke();
				return;
			}//if end

			_rewardedAd.ShowRewardedAd(placementName, successCallback, failCallback);
		}//ShowRewardedVideo() end

		public string GetLocalizedPrice(int id)
		{
			if(_inAppHandler != null && ZDK_Settings.Instance.InAppsEnabled && ZDK_Settings.Instance.GetInApps.Length > 0)
				return _inAppHandler.GetLocalizedPrice(id);
			else
			{
				SDKLogs.ShowWarning("In Apps not enabled or In App ID not defined");
				if(ZDK_Settings.Instance.GetInApps.Length > 0)
					return ZDK_Settings.Instance.GetInApps[id].Price;
				else
					return null;
			}//else end
		}//GetLocalizedPrice() end

		public void BuyInApp(int id, Callback success, Callback failCallback = null)
		{
			if (Application.isEditor)
			{
				success?.Invoke();
				return;
			}//if end

			if(_inAppHandler != null && _inAppHandler.IsInitialized && ZDK_Settings.Instance.InAppsEnabled && ZDK_Settings.Instance.GetInApps.Length > 0)
			{
				if(id < ZDK_Settings.Instance.GetInApps.Length)
					_inAppHandler.BuyInApp(id, success, failCallback);
				else
					SDKLogs.ShowWarning($"In App ID {id} not defined");
			}//if end
			else
			{
				SDKLogs.ShowWarning("In Apps not enabled or In App ID not defined");
				failCallback?.Invoke();
			}//else end
		}//BuyInApp() end

		public void RestoreInApp()
		{
			if (_inAppHandler != null && _inAppHandler.IsInitialized && ZDK_Settings.Instance.InAppsEnabled && ZDK_Settings.Instance.GetInApps.Length > 0)
				_inAppHandler.RestorePurchases();
			else
				SDKLogs.ShowWarning("In Apps not enabled or In App ID not defined");
		}//RestoreInApp() end

	}//class end
	
}//namespace end
