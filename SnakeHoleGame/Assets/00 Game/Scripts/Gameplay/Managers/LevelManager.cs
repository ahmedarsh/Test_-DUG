using System;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;


namespace ArrowsPuzzle
{
    public class LevelManager : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private LevelCollection _levelCollection;
        [SerializeField] private StreamingAssetsLevelLoader _streamingAssetsLoader;
        [SerializeField] private bool _useNewSystem = true; // Toggle to use new JSON system

        #endregion

        #region Unity messages

        private void Awake()
        {
            // Auto-find loader if not assigned
            if (_streamingAssetsLoader == null)
            {
                _streamingAssetsLoader = FindObjectOfType<StreamingAssetsLevelLoader>();
                if (_streamingAssetsLoader == null)
                {
                    GameObject loaderObj = new GameObject("StreamingAssetsLevelLoader");
                    _streamingAssetsLoader = loaderObj.AddComponent<StreamingAssetsLevelLoader>();
                }
            }
        }

        #endregion

        /// <summary>
        /// Gets current level - now supports both old and new systems
        /// </summary>
        public void GetCurrentLevel(Action<Level> callback)
        {
            if (_useNewSystem)
            {
                // NEW SYSTEM: Load from StreamingAssets
                GetCurrentLevelFromStreamingAssets(callback);
            }
            else
            {
                // OLD SYSTEM: Load from Addressables/Resources
                GetCurrentLevelFromAddressables(callback);
            }
        }

        /// <summary>
        /// Gets current level from StreamingAssets (new system)
        /// </summary>
        private void GetCurrentLevelFromStreamingAssets(Action<Level> callback)
        {
            if (_streamingAssetsLoader == null)
            {
                Debug.LogError("LevelManager: StreamingAssetsLevelLoader not assigned!");
                callback?.Invoke(null);
                return;
            }

            int level = PlayerPrefs.GetInt(Values.GameDataKeys.Level, 1);
            int levelIndex = level - 1; // Level_0.json, Level_1.json, etc.

            SnakeHoleLevelDataGameplay levelData = _streamingAssetsLoader.LoadGameplayLevelIndex(levelIndex);

            if (levelData == null)
            {
                Debug.LogError($"LevelManager: Failed to load gameplay level {levelIndex} from StreamingAssets!");
                callback?.Invoke(null);
                return;
            }

            // Convert to old Level format for compatibility (temporary bridge)
            // TODO: Update GameManager to use SnakeHoleLevelDataGameplay directly
            Level levelWrapper = new Level($"Level {level}", $"Level {level} Description");
            // Note: Level wrapper won't have old LevelData, but that's OK - we'll use builder directly
            callback?.Invoke(levelWrapper);
        }

        /// <summary>
        /// Gets current level from Addressables (old system - kept for compatibility)
        /// </summary>
        private void GetCurrentLevelFromAddressables(Action<Level> callback)
        {
#if UNITY_EDITOR
            int test = PlayerPrefs.GetInt(Values.GameDataKeys.Test, 0);
            
            if (test != 0)
            {
                PlayerPrefs.DeleteKey(Values.GameDataKeys.Test);
                var text = PlayerPrefs.GetString(Values.GameDataKeys.TestLevel, String.Empty);
                if (!string.IsNullOrEmpty(text))
                {
                    Level level = new Level("Test","Test Level");
                    level.LoadFromText(text);

                    callback?.Invoke(level);
                }
                else
                {
                    var levelAsset = _levelCollection.GetLevel(0);
                    LoadLevelAsset(levelAsset, callback);
                }
            }
            else
            {
                int level = PlayerPrefs.GetInt(Values.GameDataKeys.Level, 1);
                int levelIndex = (level - 1) % _levelCollection.Count + 1;

                var levelAsset = _levelCollection.GetLevel(levelIndex);
                LoadLevelAsset(levelAsset, callback);
            }
#else
            int level = PlayerPrefs.GetInt(Values.GameDataKeys.Level, 1);
            int levelIndex = (level-1) % _levelCollection.Count+1;

            var levelAsset = _levelCollection.GetLevel(levelIndex);
            LoadLevelAsset(levelAsset, callback);
#endif
        }

        /// <summary>
        /// Gets current gameplay level data in V2 format (for new system)
        /// Loads from StreamingAssets/gameplay/Level_{index}.json
        /// </summary>
        public void GetCurrentGameplayLevelData(Action<SnakeHoleLevelDataGameplay> callback)
        {
            if (_streamingAssetsLoader == null)
            {
                Debug.LogError("LevelManager: StreamingAssetsLevelLoader not assigned!");
                callback?.Invoke(null);
                return;
            }

            int level = PlayerPrefs.GetInt(Values.GameDataKeys.Level, 1);
            int levelIndex = level - 1;

            SnakeHoleLevelDataGameplay levelData = _streamingAssetsLoader.LoadGameplayLevelIndex(levelIndex);
            callback?.Invoke(levelData);
        }

        /// <summary>
        /// [DEPRECATED] Gets current level data in old format
        /// Use GetCurrentGameplayLevelData instead
        /// </summary>
        [System.Obsolete("Use GetCurrentGameplayLevelData instead")]
        public void GetCurrentLevelData(Action<SnakeHoleLevelData> callback)
        {
            Debug.LogWarning("LevelManager: GetCurrentLevelData is deprecated. Use GetCurrentGameplayLevelData instead.");
            callback?.Invoke(null);
        }

        private void LoadLevelAsset(LevelAssetData levelAssetData,Action<Level> callback)
        {
            var opt = Addressables.LoadAssetAsync<TextAsset>(levelAssetData.LevelAsset);
            if (opt.IsValid())
            {
                opt.Completed += handle =>
                {
                    if (handle.Status == AsyncOperationStatus.Succeeded)
                    {
                        Level level = new Level(levelAssetData.Name, levelAssetData.Description);
                        level.LoadFromText(handle.Result.text);

                        callback?.Invoke(level);
                    }
                    else
                    {
                        callback?.Invoke(null);
                    }
                };
            }
        }
    }
}
