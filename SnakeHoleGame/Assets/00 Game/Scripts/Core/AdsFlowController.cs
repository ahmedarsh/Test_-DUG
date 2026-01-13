using System;
using UnityEngine;

namespace SnakeHole
{
    /// <summary>
    /// Wrapper for AdsManager that handles ad flow rules:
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

            // TODO: _adsManager.ShowBanner("level_bottom");
            Debug.Log("[Ads] Show banner: level_bottom");
        }

        /// <summary>
        /// Shows banner ad at bottom of complete screen
        /// </summary>
        public void ShowBannerComplete()
        {
            if (!_adsEnabled || SaveData.Instance.RemoveAds) return;

            // TODO: _adsManager.ShowBanner("complete_bottom");
            Debug.Log("[Ads] Show banner: complete_bottom");
        }

        /// <summary>
        /// Hides banner ad
        /// </summary>
        public void HideBanner()
        {
            // TODO: _adsManager.HideBanner();
            Debug.Log("[Ads] Hide banner");
        }

        #endregion

        #region Public methods - Interstitials

        /// <summary>
        /// Shows interstitial on Continue button (level complete)
        /// </summary>
        public void ShowInterstitialContinue(Action onClosed)
        {
            if (!_adsEnabled || SaveData.Instance.RemoveAds)
            {
                onClosed?.Invoke();
                return;
            }

            // TODO: _adsManager.ShowInterstitial("continue", onClosed);
            Debug.Log("[Ads] Show interstitial: continue");
            onClosed?.Invoke(); // Remove this when AdsManager is integrated
        }

        /// <summary>
        /// Shows interstitial on Retry button
        /// </summary>
        public void ShowInterstitialRetry(Action onClosed)
        {
            if (!_adsEnabled || SaveData.Instance.RemoveAds)
            {
                onClosed?.Invoke();
                return;
            }

            // TODO: _adsManager.ShowInterstitial("retry", onClosed);
            Debug.Log("[Ads] Show interstitial: retry");
            onClosed?.Invoke(); // Remove this when AdsManager is integrated
        }

        /// <summary>
        /// Shows interstitial on Settings button
        /// </summary>
        public void ShowInterstitialSettings(Action onClosed)
        {
            if (!_adsEnabled || SaveData.Instance.RemoveAds)
            {
                onClosed?.Invoke();
                return;
            }

            // TODO: _adsManager.ShowInterstitial("settings", onClosed);
            Debug.Log("[Ads] Show interstitial: settings");
            onClosed?.Invoke(); // Remove this when AdsManager is integrated
        }

        /// <summary>
        /// Shows interstitial on Fail popup Retry/Close
        /// </summary>
        public void ShowInterstitialFailRetry(Action onClosed)
        {
            if (!_adsEnabled || SaveData.Instance.RemoveAds)
            {
                onClosed?.Invoke();
                return;
            }

            // TODO: _adsManager.ShowInterstitial("fail_retry", onClosed);
            Debug.Log("[Ads] Show interstitial: fail_retry");
            onClosed?.Invoke(); // Remove this when AdsManager is integrated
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
                // TODO: _adsManager.ShowInterstitial("resume_2min", () => { });
                Debug.Log("[Ads] Show interstitial: resume_2min");
                UpdateLastAdTimestamp();
            }
        }

        #endregion

        #region Public methods - Rewarded

        /// <summary>
        /// Shows rewarded ad for storage slot unlock
        /// </summary>
        public void ShowRewardedStorageUnlock(Action onReward, Action onClosedOrFail)
        {
            if (SaveData.Instance.RemoveAds)
            {
                // If remove ads, just unlock directly
                onReward?.Invoke();
                return;
            }

            // Report ad event: clicked
            var gaReporter = FindObjectOfType<GameAnalyticsReporter>();
            gaReporter?.ReportAdEvent("adSlots", "rewarded_video", "clicked", null);

            // TODO: _adsManager.ShowRewarded("adSlots", 
            //   onReward: () => {
            //       UpdateLastAdTimestamp();
            //       gaReporter?.ReportAdEvent("adSlots", "rewarded_video", "reward_received", null);
            //       onReward?.Invoke();
            //   },
            //   onClosedOrFail: (reason) => {
            //       gaReporter?.ReportAdEvent("adSlots", "rewarded_video", "failed_show", reason);
            //       onClosedOrFail?.Invoke();
            //   }
            // );
            
            Debug.Log("[Ads] Show rewarded: adSlots");
            // For now, simulate reward (remove when AdsManager is integrated)
            UpdateLastAdTimestamp();
            gaReporter?.ReportAdEvent("adSlots", "rewarded_video", "reward_received", null);
            onReward?.Invoke();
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
