using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SnakeHole
{
    /// <summary>
    /// Single source of truth for game flow state.
    /// Controls level start, complete, fail, retry, and exit.
    /// Boots directly into level screen (no menu).
    /// </summary>
    public class GameFlowManager : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private LevelProvider _levelProvider;
        [SerializeField] private GameManager _gameManager;
        [SerializeField] private LevelManager _levelManager;
        [SerializeField] private StorageManager _storageManager;
        [SerializeField] private SnakeHoleCoordinator _coordinator;
        [SerializeField] private HolesManager _holesManager;
        [SerializeField] private SnakeHoleLevelBuilder _levelBuilder;

        #endregion

        #region Private properties

        private FlowState _currentState = FlowState.Playing;
        private bool _isInitialized = false;

        #endregion

        #region Public properties

        public FlowState CurrentState => _currentState;
        public int DisplayLevelNumber => _levelProvider != null ? _levelProvider.DisplayLevelNumber : SaveData.Instance.CurrentMajorLevel;
        public int CurrentLevelFileId => _levelProvider != null ? _levelProvider.CurrentLevelFileId : SaveData.Instance.CurrentLevelFileId;
        public bool IsInfinite => _levelProvider != null && _levelProvider.IsInfinite;

        #endregion

        #region Unity messages

        private void Awake()
        {
            // Ensure SaveData is loaded
            _ = SaveData.Instance;

            // Auto-find dependencies if not assigned
            if (_levelProvider == null)
                _levelProvider = FindObjectOfType<LevelProvider>();

            if (_gameManager == null)
                _gameManager = FindObjectOfType<GameManager>();

            if (_levelManager == null)
                _levelManager = FindObjectOfType<LevelManager>();

            if (_storageManager == null)
                _storageManager = FindObjectOfType<StorageManager>();

            if (_coordinator == null)
                _coordinator = FindObjectOfType<SnakeHoleCoordinator>();

            if (_holesManager == null)
                _holesManager = FindObjectOfType<HolesManager>();

            if (_levelBuilder == null)
                _levelBuilder = FindObjectOfType<SnakeHoleLevelBuilder>();
        }

        private void Start()
        {
            // Boot directly into level (no menu)
            StartCoroutine(BootSequence());
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            // Check for resume interstitial (2 minutes after last ad)
            if (!pauseStatus) // Resumed
            {
                CheckResumeInterstitial();
            }
        }

        #endregion

        #region Boot sequence

        private IEnumerator BootSequence()
        {
            yield return null; // Wait one frame for all systems to initialize

            // Start first level
            StartLevel(false);
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Starts a level (called on boot, retry, or continue next level)
        /// </summary>
        public void StartLevel(bool isRetry = false)
        {
            // Reset everything before starting new level
            ResetGameState();

            if (!isRetry && _levelProvider != null)
            {
                _levelProvider.OnStartNewLevel();
            }

            _currentState = FlowState.Playing;

            // Load and build level
            StartCoroutine(LoadAndStartLevel(isRetry));
        }

        /// <summary>
        /// Called when level is completed (win condition)
        /// </summary>
        public void CompleteLevel()
        {
            if (_currentState != FlowState.Playing)
                return;

            _currentState = FlowState.CompletedPopup;

            // Update level provider
            if (_levelProvider != null)
            {
                _levelProvider.OnLevelComplete();
            }

            // Update SaveData
            SaveData.Instance.LastCompletedLevel = DisplayLevelNumber;
            SaveSystem.SaveProgress();

            // Fire event
            GameEvents.InvokeLevelComplete(DisplayLevelNumber, CurrentLevelFileId, IsInfinite);
        }

        /// <summary>
        /// Called when level fails (no more storage slots, deadlock)
        /// Shows fail popup and triggers LevelFail event
        /// </summary>
        public void FailLevel()
        {
            if (_currentState != FlowState.Playing)
                return;

            _currentState = FlowState.FailedPopup;

            // Fire event
            GameEvents.InvokeLevelFail(DisplayLevelNumber, CurrentLevelFileId, IsInfinite);
        }

        /// <summary>
        /// Called by Retry button or fail popup close
        /// </summary>
        public void RetryLevel()
        {
            if (_levelProvider != null)
            {
                _levelProvider.OnRetryOrFail();
            }

            // Fire event
            GameEvents.InvokeLevelRetry(DisplayLevelNumber, CurrentLevelFileId, IsInfinite);

            // Restart level
            StartLevel(true);
        }

        /// <summary>
        /// Called by Continue button on level complete popup
        /// </summary>
        public void ContinueNextLevel()
        {
            _currentState = FlowState.Playing;
            StartLevel(false);
        }

        /// <summary>
        /// Called by Settings "Exit Level" button
        /// </summary>
        public void ExitLevelToRetry()
        {
            if (_levelProvider != null)
            {
                _levelProvider.OnRetryOrFail();
            }

            // Fire event
            GameEvents.InvokeLevelExit(DisplayLevelNumber, CurrentLevelFileId, IsInfinite);

            // Restart level (same as retry)
            StartLevel(true);
        }

        /// <summary>
        /// Opens settings panel
        /// </summary>
        public void OpenSettings()
        {
            _currentState = FlowState.SettingsOpen;
        }

        /// <summary>
        /// Closes settings panel
        /// </summary>
        public void CloseSettings()
        {
            if (_currentState == FlowState.SettingsOpen)
            {
                _currentState = FlowState.Playing;
            }
        }

        /// <summary>
        /// Unlocks a storage slot with rewarded ad
        /// </summary>
        public void UnlockStorageSlotWithRewardedAd(StorageSlot slot, System.Action onRewardSuccess, System.Action onRewardFailed)
        {
            if (slot == null || !slot.IsLocked)
            {
                onRewardFailed?.Invoke();
                return;
            }

            // Get AdsFlowController
            AdsFlowController adsController = FindObjectOfType<AdsFlowController>();
            if (adsController == null)
            {
                Debug.LogWarning("[GameFlowManager] AdsFlowController not found!");
                onRewardFailed?.Invoke();
                return;
            }

            // Show rewarded ad
            adsController.ShowRewardedStorageUnlock(
                () =>
                {
                    // On reward: unlock the slot
                    _storageManager.UnlockNextLockedSlot();
                    SaveData.Instance.UnlockedStorageSlotsCount = _storageManager.OpenSlotsCount;
                    GameEvents.InvokeStorageSlotUnlocked(_storageManager.OpenSlotsCount - 1);
                    SaveSystem.SaveProgress();
                    onRewardSuccess?.Invoke();
                },
                () =>
                {
                    // On failed/cancelled
                    onRewardFailed?.Invoke();
                });
        }

        #endregion

        #region Private methods

        private IEnumerator LoadAndStartLevel(bool isRetry)
        {
            // Wait for level to be ready
            yield return null;

            // Fire LevelStart event
            GameEvents.InvokeLevelStart(DisplayLevelNumber, CurrentLevelFileId, IsInfinite);

            // Level loading is handled by GameManager/LevelManager
            // This just triggers the event
        }

        private void CheckResumeInterstitial()
        {
            // Check if 2 minutes have passed since last ad
            long lastAdUnix = SaveData.Instance.LastAdShownUnix;
            if (lastAdUnix == 0) return;

            long currentUnix = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long secondsSinceLastAd = currentUnix - lastAdUnix;

            if (secondsSinceLastAd >= 120) // 2 minutes
            {
                // Show resume interstitial (handled by AdsFlowController)
                // This will be called from AdsFlowController when it subscribes to app lifecycle
            }
        }

        /// <summary>
        /// Resets all game state: clears storage, holes, coordinator, and level builder
        /// </summary>
        private void ResetGameState()
        {
            // Clear level builder (removes all snakes, walls, grid cells)
            if (_levelBuilder != null)
            {
                _levelBuilder.ClearLevel();
            }

            // Clear storage (removes all stored snakes)
            if (_storageManager != null)
            {
                _storageManager.ClearAllStorage();
            }

            // Reset holes (clears reservations)
            if (_holesManager != null)
            {
                _holesManager.ResetAllHoles();
            }

            // Reset coordinator (clears queues and dictionaries)
            if (_coordinator != null)
            {
                _coordinator.ResetCoordinator();
            }

            // Clear GamePlay state
            if (_gameManager != null && _gameManager.GamePlay != null)
            {
                _gameManager.GamePlay.Clear();
            }

            Debug.Log("[GameFlowManager] ResetGameState: All game state cleared.");
        }

        #endregion

        #region Nested types

        public enum FlowState
        {
            Playing,
            FailedPopup,
            CompletedPopup,
            SettingsOpen
        }

        #endregion
    }
}
