using System;
using System.Collections;
using DG.Tweening;
using Sirenix.OdinInspector;
using SnakeHole;
using UnityEngine;
using UnityEngine.SceneManagement;


namespace SnakeHole
{
    [RequireComponent(typeof(GamePlay))]
    public class GameManager : MonoBehaviour
    {
        #region Serialize properties
        
        [SerializeField, Required] private MapManager _mapManager;

        [SerializeField, Required] private GamePlay _gamePlay;

        [SerializeField, Required] private LevelManager _levelManager;

        [SerializeField] private SnakeHoleCoordinator _coordinator;

        [SerializeField] private SnakeHoleLevelBuilder _levelBuilder;
       
        [SerializeField] private HolesManager _holesManager;

        [SerializeField] private bool _useNewSystem = true; // Toggle to use new JSON system

        #endregion

        #region Public properties

        public static GameManager Instance;
        public MapManager MapManager => _mapManager;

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
            EventManager.ClearAllEventHandlers();

            EventManager.GamePlay.OnGameInit += GamePlay_OnGameInit;
            EventManager.GamePlay.OnGameOver += GameOver;
            EventManager.GamePlay.OnGameCompleted += GameCompleted;
            EventManager.GamePlay.OnGameReplay += GamePlay_OnGameReplay;
            EventManager.GamePlay.OnNextLevel += GamePlayOnOnNextLevel;
            EventManager.GamePlay.OnEnableInteraction += GamePlay_OnEnableInteraction;
            EventManager.GamePlay.OnGamePlay += GamePlay_OnGamePlay;
            EventManager.GamePlay.OnNeedHint += GamePlay_OnNeedHint;
            EventManager.GamePlay.OnHinted += GamePlay_OnHinted;
            EventManager.GamePlay.OnUpperFailNoSpace += GamePlay_OnUpperFailNoSpace;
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
            EventManager.GamePlay.OnGameOverEvent();
        }

        private void GamePlay_OnNeedHint()
        {
            _mapManager.FindHint((snake) =>
            {
                EventManager.GamePlay.OnHintedEvent(snake);
            });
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

        private IEnumerator Start()
        {
            EnableInteract = false;
            _gamePlay = GetComponent<GamePlay>();
            _gamePlay.OnSnakeCleared += _gamePlay_OnSnakeCleared;
            Level = PlayerPrefs.GetInt(Values.GameDataKeys.Level, 1);
            
            // Find coordinator if not assigned
            if (_coordinator == null)
            {
                _coordinator = FindObjectOfType<SnakeHoleCoordinator>();
            }
            
            EventManager.GamePlay.OnGameStartedEvent(this);

            yield return null;
            EventManager.GamePlay.OnGameInitEvent(this);
        }

        #endregion

        #region Event handlers

        private void GamePlay_OnGameReplay()
        {
            LoadGameScene();
        }

        private void GamePlayOnOnNextLevel()
        {
            Level++;
            PlayerPrefs.SetInt(Values.GameDataKeys.Level, Level);
            PlayerPrefs.Save();

            LoadGameScene();
        }

        private void LoadGameScene()
        {
            DOTween.KillAll();
            SceneManager.LoadScene(Values.Game.GameSceneName);
        }

        private void GamePlay_OnGameInit(GameManager gameManager)
        {
            if (_useNewSystem)
            {
                // NEW SYSTEM: Load from StreamingAssets and build with SnakeHoleLevelBuilder
                LoadLevelNewSystem();
            }
            else
            {
                // OLD SYSTEM: Load from Addressables and use MapManager.Create
                _levelManager.GetCurrentLevel((level =>
                {
                    EventManager.GamePlay.OnLevelLoadedEvent(level);
                    _mapManager.Create(level, (() =>
                    {
                        EventManager.GamePlay.OnLevelCreatedEvent(this, level);
                        EventManager.GamePlay.OnGamePlayEvent();
                    }));
                }));
            }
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
                    // Level built successfully
                    EventManager.GamePlay.OnLevelCreatedEvent(this, null); // Pass null for old Level, or create wrapper
                    EventManager.GamePlay.OnGamePlayEvent();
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
                EventManager.GamePlay.OnGameCompletedEvent();
            }
        }

        /// <summary>
        /// Checks if level is cleared: all snakes removed, coordinator resolved, storage empty
        /// </summary>
        private bool IsLevelCleared()
        {
            // Check if all snakes are removed from map
            if (_mapManager.Snakes != null && _mapManager.Snakes.Count != 0)
            {
                return false;
            }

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
        

        public void GameCompleted()
        {
            EventManager.UIEvents.OnRequestShowUILevelCompletedEvent(0, false);
           /* _mapManager.ShowWinDots(0.5f,()=>
            {
                
            });*/
        }
        public void GameOver()
        {
            EventManager.UIEvents.OnRequestShowUIGameOverEvent(0.5f,false);
        }

        #endregion


    }
}
