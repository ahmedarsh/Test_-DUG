using System;
using System.Collections;
using DG.Tweening;
using ShadyInspector;
using UnityEngine;
using UnityEngine.SceneManagement;


namespace SnakeHole
{
    [RequireComponent(typeof(GamePlay))]
    public class GameManager : MonoBehaviour
    {
        #region Serialize properties
        
       // [SerializeField, Required] private MapManager _mapManager;

        [SerializeField, Required] private GamePlay _gamePlay;

        [SerializeField, Required] private LevelManager _levelManager;

        [SerializeField] private SnakeHoleCoordinator _coordinator;

        [SerializeField] private SnakeHoleLevelBuilder _levelBuilder;
       
        [SerializeField] private HolesManager _holesManager;

        [SerializeField] private bool _useNewSystem = true; // Toggle to use new JSON system

        [SerializeField] private GameFlowManager _flowManager;

        #endregion

        #region Public properties

        public static GameManager Instance;
       // public MapManager MapManager => _mapManager;

        public GamePlay GamePlay => _gamePlay;
        
        public HolesManager HolesManager => _holesManager;
        
        public SnakeHoleLevelBuilder levelBuilder => _levelBuilder;

        public int Lives { get; private set; } = MaxLives;

        public const int MaxLives = 3;

        public int Level { get; private set; }

        public bool IsPlaying { get;private set;}

        public bool IsGameOver { get; private set; }

        public bool IsGameCompleted { get; private set; }

        public bool EnableInteract { get; private set; }
        public SnakeHoleLevelBuilder SnakeHoleLevelBuilder => _levelBuilder;

        #endregion

        #region Unity messages

        private void Awake()
        {
            if (!Instance) Instance = this;
#if !UNITY_EDITOR
            Application.targetFrameRate = 60;
#endif
            // Auto-find GameFlowManager if not assigned
            if (_flowManager == null)
                _flowManager = FindObjectOfType<GameFlowManager>();
        }

        private void OnEnable()
        {
            // Subscribe to level events to reload level on start/retry
            GameEvents.OnLevelStart += OnLevelStart;
            GameEvents.OnLevelRetry += OnLevelRetry;
        }

        private void OnDisable()
        {
            // Unsubscribe from events
            GameEvents.OnLevelStart -= OnLevelStart;
            GameEvents.OnLevelRetry -= OnLevelRetry;
        }

        private void GamePlay_OnHinted(SnakeEntity snake)
        {
            // TODO: Implement hint visual for snake if needed
            if (snake != null)
            {
                // Hint functionality for snake can be added here
            }
        }

        private void GamePlay_OnUpperFailNoSpace()
        {
            if (IsGameCompleted || IsGameOver)
                return;

            IsGameOver = true;
            // Fail level via GameFlowManager
            if (_flowManager != null)
            {
                _flowManager.FailLevel();
            }
        }

       

        private void GamePlay_OnGamePlay()
        {
            EnableInteract = true;
            IsPlaying = true;
        }

        private void GamePlay_OnEnableInteraction(bool enable)
        {
            if (enable)
            {
                StartCoroutine(_Delay());
                IEnumerator _Delay()
                {
                    yield return null;
                    EnableInteract = true;

                    _gamePlay.enabled = true;
                }
            }
            else
            {
                EnableInteract = false;
                _gamePlay.Clear();
                _gamePlay.enabled = false;
            }

        }

        private void Start()
        {
            EnableInteract = false;
            _gamePlay = GetComponent<GamePlay>();
            _gamePlay.OnSnakeCleared += _gamePlay_OnSnakeCleared;
            Level = SaveData.Instance.CurrentLevelFileId;
            
            // Find coordinator if not assigned
            if (_coordinator == null)
            {
                _coordinator = FindObjectOfType<SnakeHoleCoordinator>();
            }
            
            // Level loading is now handled by OnLevelStart event handler
            // GameFlowManager will call StartLevel() which triggers GameEvents.OnLevelStart
            // OnLevelStart will call LoadLevelNewSystem()
        }

        #endregion

        #region Event handlers

        // GamePlay_OnGameReplay and GamePlayOnOnNextLevel are now handled by GameFlowManager
        // RetryLevel() and ContinueNextLevel() methods in GameFlowManager handle scene reloading

        /// <summary>
        /// Event handler: Called when level starts (boot, continue, or retry)
        /// </summary>
        private void OnLevelStart(int displayLevel, int levelFileId, bool isInfinite)
        {
            // Reset game state
            IsGameOver = false;
            IsGameCompleted = false;
            IsPlaying = false;
            EnableInteract = false;

            // Update level
            Level = levelFileId;

            // Reload level
            LoadLevelNewSystem();
        }

        /// <summary>
        /// Event handler: Called when level retries
        /// </summary>
        private void OnLevelRetry(int displayLevel, int levelFileId, bool isInfinite)
        {
            // Reset game state
            IsGameOver = false;
            IsGameCompleted = false;
            IsPlaying = false;
            EnableInteract = false;

            // Update level (should be same as current)
            Level = levelFileId;

            // Reload level
            LoadLevelNewSystem();
        }

        /// <summary>
        /// Loads level using new JSON system from StreamingAssets
        /// </summary>
        private void LoadLevelNewSystem()
        {
            if (_levelBuilder == null)
            {
                _levelBuilder = FindObjectOfType<SnakeHoleLevelBuilder>();
                if (_levelBuilder == null)
                {
                    Debug.LogError("GameManager: SnakeHoleLevelBuilder not found! Cannot load level.");
                    return;
                }
            }

            if (_levelManager == null)
            {
                Debug.LogError("GameManager: LevelManager not assigned!");
                return;
            }

            // Get gameplay level data from StreamingAssets/gameplay/
            _levelManager.GetCurrentGameplayLevelData((levelData =>
            {
                if (levelData == null)
                {
                    Debug.LogError("GameManager: Failed to load gameplay level data from StreamingAssets/gameplay/!");
                    return;
                }

                // Build level using SnakeHoleLevelBuilder
                _levelBuilder.BuildGameplayLevel(levelData, () =>
                {
                    // Level built successfully - enable interaction
                    EnableInteract = true;
                    IsPlaying = true;
                });
            }));
        }

        private void _gamePlay_OnSnakeCleared(SnakeEntity snake)
        {
            if (IsGameCompleted)
            {
                return;
            }

            if (IsGameOver)
            {
                return;
            }
            if (IsLevelCleared())
            {
                IsGameCompleted = true;
                // Complete level via GameFlowManager
                if (_flowManager != null)
                {
                    _flowManager.CompleteLevel();
                }
            }
        }

        /// <summary>
        /// Checks if level is cleared: all snakes removed, coordinator resolved, storage empty
        /// </summary>
        private bool IsLevelCleared()
        {
            // Check if all snakes are removed from map

            // Check if coordinator has resolved all removed snakes
            if (_coordinator != null && !_coordinator.IsAllResolved)
            {
                return false;
            }

            return true;
        }

        // Removed: Arrow hit handler no longer needed - snakes use blocking system instead
        // If needed, can add snake hit handler here
            /*public   void GameOver()
            {
                EventManager.GamePlay.OnLostLivesEvent(Lives, MaxLives);
                if (Lives == 0)
                {
                    IsGameOver = true;
                    EventManager.GamePlay.OnGameOverEvent();
                }
            }*/
        

        // GameCompleted() and GameOver() are now handled by GameFlowManager
        // UI popups subscribe to GameEvents.OnLevelComplete and GameEvents.OnLevelFail

        #endregion


    }
}
