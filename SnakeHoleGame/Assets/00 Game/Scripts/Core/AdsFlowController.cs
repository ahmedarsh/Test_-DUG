using System;
using UnityEngine;
using ZPlaySDK;
using ZPlaySDK.Core;
using ZPlaySDK.Data;

namespace SnakeHole
{
    /// <summary>
    /// Wrapper for ZDK_Manager that handles ad flow rules:
    /// - Banners after level 4
    /// - Interstitials on Continue, Retry, Settings, Fail, Resume (2min)
    /// - Rewarded ads for storage unlock
    /// </summary>
    public class AdsFlowController : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private GameFlowManager _flowManager;
        [SerializeField] private StorageManager _storageManager;
        // TODO: Assign AdsManager reference here
        // [SerializeField] private AdsManager _adsManager;

        #endregion

        #region Private properties

        private bool _adsEnabled = false; // Enabled after level 4

        #endregion

        #region Unity messages

        private void Awake()
        {
            if (_flowManager == null)
                _flowManager = FindObjectOfType<GameFlowManager>();

            if (_storageManager == null)
                _storageManager = FindObjectOfType<StorageManager>();
        }

        private void OnEnable()
        {
            // Subscribe to game events
            GameEvents.OnLevelStart += OnLevelStart;
            GameEvents.OnLevelComplete += OnLevelComplete;
        }

        private void OnDisable()
        {
            GameEvents.OnLevelStart -= OnLevelStart;
            GameEvents.OnLevelComplete -= OnLevelComplete;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (!pauseStatus) // Resumed
            {
                CheckResumeInterstitial();
            }
        }

        #endregion

        #region Event handlers

        private void OnLevelStart(int displayLevel, int levelFileId, bool isInfinite)
        {
            // Enable ads after level 4
            if (displayLevel >= 4)
            {
                _adsEnabled = true;
            }
        }

        private void OnLevelComplete(int displayLevel, int levelFileId, bool isInfinite)
        {
            // Banner on complete screen (handled by UI)
        }

        #endregion

        #region Public methods - Banners

        /// <summary>
        /// Shows banner ad at bottom of level screen
        /// </summary>
        public void ShowBannerLevel()
        {
            if (!_adsEnabled || SaveData.Instance.RemoveAds) return;
            ZDK_Manager.Instance?.ShowBannerAd();
        }

        /// <summary>
        /// Shows banner ad at bottom of complete screen
        /// </summary>
        public void ShowBannerComplete()
        {
            if (!_adsEnabled || SaveData.Instance.RemoveAds) return;
            ZDK_Manager.Instance?.ShowBannerAd();
        }

        /// <summary>
        /// Hides banner ad
        /// </summary>
        public void HideBanner()
        {
            ZDK_Manager.Instance?.HideBannerAd();
        }

        #endregion

        #region Public methods - Interstitials

        /// <summary>
        /// Shows interstitial on Continue button (level complete)
        /// </summary>
        public void ShowInterstitialContinue(Callback onClosed)
        {
            if (!_adsEnabled || SaveData.Instance.RemoveAds)
            {
                onClosed?.Invoke();
                return;
            }

            ZDK_Manager.Instance?.ShowInterstitialAd(onClosed, null);
        }

        /// <summary>
        /// Shows interstitial on Retry button
        /// </summary>
        public void ShowInterstitialRetry(Callback onClosed)
        {
            if (!_adsEnabled || SaveData.Instance.RemoveAds)
            {
                onClosed?.Invoke();
                return;
            }

            ZDK_Manager.Instance?.ShowInterstitialAd(onClosed, null);
        }

        /// <summary>
        /// Shows interstitial on Settings button
        /// </summary>
        public void ShowInterstitialSettings(Callback onClosed)
        {
            if (!_adsEnabled || SaveData.Instance.RemoveAds)
            {
                onClosed?.Invoke();
                return;
            }

            ZDK_Manager.Instance?.ShowInterstitialAd(onClosed, null);
        }

        /// <summary>
        /// Shows interstitial on Fail popup Retry/Close
        /// </summary>
        public void ShowInterstitialFailRetry(Callback onClosed)
        {
            if (!_adsEnabled || SaveData.Instance.RemoveAds)
            {
                onClosed?.Invoke();
                return;
            }

            ZDK_Manager.Instance?.ShowInterstitialAd(onClosed, null);
        }

        /// <summary>
        /// Shows interstitial on app resume (2 minutes after last ad)
        /// </summary>
        private void CheckResumeInterstitial()
        {
            if (!_adsEnabled || SaveData.Instance.RemoveAds) return;

            long lastAdUnix = SaveData.Instance.LastAdShownUnix;
            if (lastAdUnix == 0) return;

            long currentUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long secondsSinceLastAd = currentUnix - lastAdUnix;

            if (secondsSinceLastAd >= 120) // 2 minutes
            {
                ZDK_Manager.Instance?.ShowInterstitialAd(() => { UpdateLastAdTimestamp(); }, null);
            }
        }

        #endregion

        #region Public methods - Rewarded

        /// <summary>
        /// Shows rewarded ad for storage slot unlock
        /// </summary>
        public void ShowRewardedStorageUnlock(Callback onReward, Callback onClosedOrFail)
        {
            if (SaveData.Instance.RemoveAds)
            {
                // If remove ads, just unlock directly
                onReward?.Invoke();
                return;
            }

            ZDK_Manager.Instance?.ShowRewardedVideoAd(
                RewardedAdPlacement.adSlots,
                () =>
                {
                    // On reward success
                    UpdateLastAdTimestamp();
                    onReward?.Invoke();
                },
                () =>
                {
                    // On closed or failed
                    onClosedOrFail?.Invoke();
                }
            );
        }

        #endregion

        #region Helper methods

        /// <summary>
        /// Updates last ad timestamp in SaveData
        /// </summary>
        public void UpdateLastAdTimestamp()
        {
            SaveData.Instance.LastAdShownUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            SaveSystem.SaveProgress();
        }

        #endregion
    }
}
