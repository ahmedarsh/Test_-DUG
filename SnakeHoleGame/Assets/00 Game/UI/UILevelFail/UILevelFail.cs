using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeHole
{
    /// <summary>
    /// Level fail UI that handles failure guide positioning and fail popup
    /// Based on FitSort LevelFailUI reference
    /// </summary>
    public class UILevelFail : UIBasePanel
    {
        #region Serialize properties

        [Header("Failure Guide")]
        [SerializeField] private RectTransform _failureGuide = null;
        [SerializeField] private Button _failureGuideButton = null; // Optional: button on failure guide to unlock

        [Header("Fail Popup")]
        [SerializeField] private RectTransform _failedPanel = null;
        [SerializeField] private TMP_Text _levelNoFailText = null;
        [SerializeField] private Button _failedCloseButton = null;
        [SerializeField] private Button _tryAgainButton = null;

        [Header("References")]
        [SerializeField] private GameFlowManager _flowManager = null;
        [SerializeField] private AdsFlowController _adsController = null;
        [SerializeField] private StorageManager _storageManager = null;
        [SerializeField] private Canvas _canvas = null;
        [SerializeField] private Camera _mainCamera = null;

        #endregion

        #region Private properties

        private bool _adStorageExists = false;

        #endregion

        #region Unity messages

        private void Awake()
        {
            // Auto-find references if not assigned
            if (_flowManager == null)
                _flowManager = FindObjectOfType<GameFlowManager>();

            if (_adsController == null)
                _adsController = FindObjectOfType<AdsFlowController>();

            if (_storageManager == null)
                _storageManager = FindObjectOfType<StorageManager>();

            if (_canvas == null)
                _canvas = GetComponentInParent<Canvas>();

            if (_mainCamera == null)
                _mainCamera = Camera.main;
        }

        private void OnEnable()
        {
            // Subscribe to events
            GameEvents.OnLevelFail += OnLevelFail;
            GameEvents.OnStorageSlotUnlocked += OnStorageSlotUnlocked;
        }

        private void OnDisable()
        {
            // Unsubscribe from events
            GameEvents.OnLevelFail -= OnLevelFail;
            GameEvents.OnStorageSlotUnlocked -= OnStorageSlotUnlocked;
        }

        private void Start()
        {
            Init();
        }

        #endregion

        #region Public methods

        public void Init()
        {
            //gameObject.SetActive(false);

            if (_failureGuide != null)
            {
                _failureGuide.gameObject.SetActive(false);
            }

            if (_failedPanel != null)
            {
                _failedPanel.gameObject.SetActive(false);
            }

            // Wire buttons
            if (_failedCloseButton != null)
            {
                _failedCloseButton.onClick.RemoveAllListeners();
                _failedCloseButton.onClick.AddListener(TryAgain);
            }

            if (_tryAgainButton != null)
            {
                _tryAgainButton.onClick.RemoveAllListeners();
                _tryAgainButton.onClick.AddListener(TryAgain);
            }

            // Wire failure guide button (if exists) to unlock slot
            if (_failureGuideButton != null)
            {
                _failureGuideButton.onClick.RemoveAllListeners();
                _failureGuideButton.onClick.AddListener(UnlockSlotWithAd);
            }
        }

        /// <summary>
        /// Called when failure occurs - checks storage availability and shows appropriate UI
        /// </summary>
        public void FailureOccured(bool canShowFail)
        {
            // Check if ad storage is available to unlock
            _adStorageExists = _storageManager != null && _storageManager.LockedSlotsRemaining > 0;

            if (_adStorageExists)
            {
                // Show failure guide at first available ad storage position
                ShowFailureGuideAtAdStorage();
                return;
            }

            // No ad storage available - show fail popup
            if (canShowFail)
            {
                LevelFailed();
            }
        }

        #endregion

        #region Event handlers

        private void OnLevelFail(int displayLevel, int levelFileId, bool isInfinite)
        {
            // Play level fail sound
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.Play(SoundName.LevelFail);
            }

            // This is called when GameFlowManager.FailLevel() is called
            // At this point, we know all storage is full and no ad storage available
            LevelFailed();
        }

        #endregion

        #region Private methods

        /// <summary>
        /// Shows failure guide at the first available ad storage slot position
        /// </summary>
        private void ShowFailureGuideAtAdStorage()
        {
            if (_storageManager == null || _failureGuide == null)
                return;

            // Get first locked slot using StorageManager helper
            StorageSlot firstLockedSlot = _storageManager.GetFirstLockedSlot();

            if (firstLockedSlot != null)
            {
                // Convert world position to screen position, then to canvas local position
                Vector3 worldPos = firstLockedSlot.transform.position;
                Vector3 screenPos = GetScreenPosition(worldPos, Vector2.zero);

                _failureGuide.localPosition = screenPos;
                _failureGuide.gameObject.SetActive(true);
            }
            else
            {
                // No locked slots available - hide guide
                HideFailureGuide();
            }
        }

        /// <summary>
        /// Converts world position to canvas local position
        /// </summary>
        public Vector3 GetScreenPosition(Vector3 worldPos, Vector2 padding)
        {
            if (_mainCamera == null || _canvas == null)
                return Vector3.zero;

            // Step 1: Convert world position to screen position
            Vector3 screenPosition = _mainCamera.WorldToScreenPoint(worldPos);

            // Step 2: Convert screen position to local position in the Canvas
            Vector2 canvasPosition;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvas.GetComponent<RectTransform>(),
                screenPosition,
                _canvas.worldCamera,
                out canvasPosition
            );

            canvasPosition.x += padding.x;
            canvasPosition.y += padding.y;

            return canvasPosition;
        }

        /// <summary>
        /// Shows the level failed popup
        /// </summary>
        private void LevelFailed()
        {
            // Hide failure guide
            if (_failureGuide != null)
            {
                _failureGuide.gameObject.SetActive(false);
            }

            // Update level text
            if (_levelNoFailText != null && _flowManager != null)
            {
                _levelNoFailText.text = $"Level {_flowManager.DisplayLevelNumber} Failed!";
            }

            gameObject.SetActive(true);

            if (_failedPanel != null)
            {
                Show();
                _failedPanel.localScale = Vector3.zero;
                _failedPanel.gameObject.SetActive(true);
                _failedPanel.DOScale(Vector3.one * 0.9f, 0.25f).SetEase(Ease.OutBack);
            }
        }

        /// <summary>
        /// Called when player clicks Retry or Close button
        /// </summary>
        private void TryAgain()
        {
            // Play button sound
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.Play(SoundName.Button);
            }

            // Hide failure guide if visible
            if (_failureGuide != null)
            {
                _failureGuide.gameObject.SetActive(false);
            }

            // Show interstitial ad
            _adsController?.ShowInterstitialFailRetry(() =>
            {
                // Hide popup
                if (_failedPanel != null)
                {
                    _failedPanel.gameObject.SetActive(false);
                }
                Hide();
                gameObject.SetActive(false);

                // Retry level (this will restart the level)
                _flowManager?.RetryLevel();
            });
        }

        /// <summary>
        /// Called when player clicks failure guide (to unlock slot with rewarded ad)
        /// </summary>
        private void UnlockSlotWithAd()
        {
            if (_storageManager == null || _adsController == null)
                return;

            // Show rewarded ad for storage unlock
            _adsController.ShowRewardedStorageUnlock(
                onReward: () =>
                {
                    // Unlock slot (this will fire OnStorageSlotUnlocked event)
                    _storageManager.UnlockNextLockedSlot();
                    SaveData.Instance.UnlockedStorageSlotsCount = _storageManager.OpenSlotsCount;
                    GameEvents.InvokeStorageSlotUnlocked(_storageManager.OpenSlotsCount - 1);
                    SaveSystem.SaveProgress();

                    // Hide failure guide (also handled by OnStorageSlotUnlocked event)
                    HideFailureGuide();
                    gameObject.SetActive(false);

                    // Game can continue - slot is now available
                },
                onClosedOrFail: () =>
                {
                    // Ad failed or closed - show fail popup
                    HideFailureGuide();
                    LevelFailed();
                }
            );
        }

        /// <summary>
        /// Event handler: Called when a storage slot is unlocked (from any source)
        /// </summary>
        private void OnStorageSlotUnlocked(int slotIndex)
        {
            // Hide failure guide when a slot is unlocked
            HideFailureGuide();
        }

        /// <summary>
        /// Hides the failure guide
        /// </summary>
        private void HideFailureGuide()
        {
            if (_failureGuide != null)
            {
                _failureGuide.gameObject.SetActive(false);
            }
        }

        #endregion
    }
}
