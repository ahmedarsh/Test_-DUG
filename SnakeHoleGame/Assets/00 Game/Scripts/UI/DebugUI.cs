using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ZPlaySDK;
using ZPlaySDK.Data;

namespace SnakeHole
{
    /// <summary>
    /// Debug UI for testing: level selector, force complete, force fail
    /// </summary>
    public class DebugUI : MonoBehaviour
    {
        #region Serialize properties

        [Header("Level Selector")]
       // [SerializeField] private GameObject _debugPanel = null;
        [SerializeField] private TMP_InputField _levelInputField = null;
        [SerializeField] private Button _playLevelButton = null;

        [Header("Force Actions")]
        [SerializeField] private Button _forceCompleteButton = null;
        [SerializeField] private Button _forceFailButton = null;

        [Header("References")]
        [SerializeField] private GameFlowManager _flowManager = null;
        [SerializeField] private LevelProvider _levelProvider = null;

        #endregion

        #region Unity messages

        private void Awake()
        {
            // Auto-find references
            if (_flowManager == null)
                _flowManager = FindObjectOfType<GameFlowManager>();

            if (_levelProvider == null)
                _levelProvider = FindObjectOfType<LevelProvider>();

            // Wire buttons
            if (_playLevelButton != null)
            {
                _playLevelButton.onClick.RemoveAllListeners();
                _playLevelButton.onClick.AddListener(OnPlayLevelClicked);
            }

            if (_forceCompleteButton != null)
            {
                _forceCompleteButton.onClick.RemoveAllListeners();
                _forceCompleteButton.onClick.AddListener(OnForceCompleteClicked);
            }

            if (_forceFailButton != null)
            {
                _forceFailButton.onClick.RemoveAllListeners();
                _forceFailButton.onClick.AddListener(OnForceFailClicked);
            }

            // Hide debug panel by default (can be toggled with a key or button)
                
           
            gameObject.SetActive(Debug.isDebugBuild || Application.isEditor);
            
        }

       

        #endregion

        #region Private methods

        private void OnPlayLevelClicked()
        {
            if (_levelInputField == null || _flowManager == null)
                return;

            string levelText = _levelInputField.text;
            if (int.TryParse(levelText, out int levelNumber))
            {
                // Set the level in SaveData
                SaveData.Instance.CurrentMajorLevel = levelNumber;
                SaveData.Instance.CurrentLevelFileId = levelNumber;
                SaveSystem.SaveProgress();

                // Restart level with new level number
                _flowManager.RetryLevel();
            }
            else
            {
                Debug.LogWarning($"[DebugUI] Invalid level number: {levelText}");
            }
        }

        private void OnForceCompleteClicked()
        {
            if (_flowManager == null)
                return;

            // Reset everything first (clear storage, holes, snakes)
            ResetGameState();

            // Force level complete
            _flowManager.CompleteLevel();
        }

        private void OnForceFailClicked()
        {
            if (_flowManager == null)
                return;

            // Reset everything first (clear storage, holes, snakes)
            ResetGameState();

            // Force level fail
            _flowManager.FailLevel();
        }

        /// <summary>
        /// Resets all game state for debug purposes
        /// </summary>
        private void ResetGameState()
        {
            // Get all managers
            var levelBuilder = FindObjectOfType<SnakeHoleLevelBuilder>();
            var storageManager = FindObjectOfType<StorageManager>();
            var holesManager = FindObjectOfType<HolesManager>();
            var coordinator = FindObjectOfType<SnakeHoleCoordinator>();
            var gamePlay = FindObjectOfType<GamePlay>();

            // Clear level builder (removes all snakes, walls, grid cells)
            if (levelBuilder != null)
            {
                levelBuilder.ClearLevel();
            }

            // Clear storage (removes all stored snakes)
            if (storageManager != null)
            {
                storageManager.ClearAllStorage();
            }

            // Reset holes (clears reservations)
            if (holesManager != null)
            {
                holesManager.ResetAllHoles();
            }

            // Reset coordinator (clears queues and dictionaries)
            if (coordinator != null)
            {
                coordinator.ResetCoordinator();
            }

            // Clear GamePlay state
            if (gamePlay != null)
            {
                gamePlay.Clear();
            }

            Debug.Log("[DebugUI] ResetGameState: All game state cleared.");
        }

        #endregion
    }
}
