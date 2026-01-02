using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Loads gameplay level data from StreamingAssets/gameplay directory
    /// Uses V2 minimal JSON format (SnakeHoleLevelDataGameplay)
    /// </summary>
    public class StreamingAssetsLevelLoader : MonoBehaviour
    {
        #region Private properties

        private const string GameplaySubfolder = "gameplay";
        private const string LevelFilePrefix = "Level_";
        private const string LevelFileExtension = ".json";

        #endregion

        #region Public methods

        /// <summary>
        /// Loads a gameplay level by file name from StreamingAssets/gameplay
        /// </summary>
        public SnakeHoleLevelDataGameplay LoadGameplayLevel(string levelFileName)
        {
            if (string.IsNullOrEmpty(levelFileName))
            {
                Debug.LogError("StreamingAssetsLevelLoader: levelFileName is null or empty!");
                return null;
            }

            // Ensure file has .json extension
            if (!levelFileName.EndsWith(LevelFileExtension))
            {
                levelFileName += LevelFileExtension;
            }

            string filePath = GetGameplayLevelFilePath(levelFileName);

            if (!File.Exists(filePath))
            {
                Debug.LogError($"StreamingAssetsLevelLoader: Gameplay level file not found: {filePath}");
                return null;
            }

            try
            {
                string json = File.ReadAllText(filePath);
                SnakeHoleLevelDataGameplay levelData = JsonUtility.FromJson<SnakeHoleLevelDataGameplay>(json);

                if (levelData == null)
                {
                    Debug.LogError($"StreamingAssetsLevelLoader: Failed to parse JSON from: {filePath}");
                    return null;
                }

                // Validate loaded data
                if (levelData.rows <= 0 || levelData.cols <= 0)
                {
                    Debug.LogError($"StreamingAssetsLevelLoader: Invalid grid size: {levelData.rows}x{levelData.cols}");
                    return null;
                }

                Debug.Log($"StreamingAssetsLevelLoader: Successfully loaded gameplay level from {filePath}");
                return levelData;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"StreamingAssetsLevelLoader: Error loading gameplay level {filePath}: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// Loads a gameplay level by index (Level_0.json, Level_1.json, etc.)
        /// </summary>
        public SnakeHoleLevelDataGameplay LoadGameplayLevelIndex(int levelIndex)
        {
            if (levelIndex < 0)
            {
                Debug.LogError($"StreamingAssetsLevelLoader: Invalid level index: {levelIndex}");
                return null;
            }

            string fileName = $"{LevelFilePrefix}{levelIndex}{LevelFileExtension}";
            return LoadGameplayLevel(fileName);
        }

        #region Legacy methods (for backward compatibility - deprecated)

        /// <summary>
        /// [DEPRECATED] Loads a level by file name from StreamingAssets/Levels
        /// Use LoadGameplayLevel instead
        /// </summary>
        [System.Obsolete("Use LoadGameplayLevel instead")]
        public SnakeHoleLevelData LoadLevel(string levelFileName)
        {
            // Legacy method - kept for compatibility but should not be used
            Debug.LogWarning("StreamingAssetsLevelLoader: LoadLevel is deprecated. Use LoadGameplayLevel instead.");
            return null;
        }

        /// <summary>
        /// [DEPRECATED] Loads a level by index (level_0.json, level_1.json, etc.)
        /// Use LoadGameplayLevelIndex instead
        /// </summary>
        [System.Obsolete("Use LoadGameplayLevelIndex instead")]
        public SnakeHoleLevelData LoadLevelIndex(int levelIndex)
        {
            // Legacy method - kept for compatibility but should not be used
            Debug.LogWarning("StreamingAssetsLevelLoader: LoadLevelIndex is deprecated. Use LoadGameplayLevelIndex instead.");
            return null;
        }

        #endregion

        /// <summary>
        /// Gets all gameplay level file names in StreamingAssets/gameplay
        /// </summary>
        public List<string> GetAllGameplayLevelFiles()
        {
            List<string> levelFiles = new List<string>();

            string gameplayPath = GetGameplayLevelsDirectoryPath();

            if (!Directory.Exists(gameplayPath))
            {
                Debug.LogWarning($"StreamingAssetsLevelLoader: Gameplay directory not found: {gameplayPath}");
                return levelFiles;
            }

            try
            {
                string[] files = Directory.GetFiles(gameplayPath, $"{LevelFilePrefix}*{LevelFileExtension}", SearchOption.TopDirectoryOnly);
                
                foreach (string file in files)
                {
                    string fileName = Path.GetFileName(file);
                    levelFiles.Add(fileName);
                }

                // Sort by name (Level_0.json, Level_1.json, etc.)
                levelFiles.Sort();
            }
            catch (System.Exception e)
            {
                Debug.LogError($"StreamingAssetsLevelLoader: Error scanning gameplay directory: {e.Message}");
            }

            return levelFiles;
        }

        /// <summary>
        /// Gets the total number of gameplay level files available
        /// </summary>
        public int GetGameplayLevelCount()
        {
            return GetAllGameplayLevelFiles().Count;
        }

        #endregion

        #region Private methods

        /// <summary>
        /// Gets the full file path for a gameplay level file
        /// </summary>
        private string GetGameplayLevelFilePath(string fileName)
        {
            return Path.Combine(GetGameplayLevelsDirectoryPath(), fileName);
        }

        /// <summary>
        /// Gets the gameplay levels directory path (StreamingAssets/gameplay)
        /// </summary>
        private string GetGameplayLevelsDirectoryPath()
        {
            return Path.Combine(Application.streamingAssetsPath, GameplaySubfolder);
        }

        #endregion
    }
}






