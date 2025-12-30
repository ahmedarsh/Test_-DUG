using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Loads level data from StreamingAssets/Levels directory
    /// Supports the new JSON format with snakes and walls
    /// </summary>
    public class StreamingAssetsLevelLoader : MonoBehaviour
    {
        #region Private properties

        private const string LevelsSubfolder = "Levels";
        private const string LevelFilePrefix = "level_";
        private const string LevelFileExtension = ".json";

        #endregion

        #region Public methods

        /// <summary>
        /// Loads a level by file name from StreamingAssets/Levels
        /// </summary>
        public SnakeHoleLevelData LoadLevel(string levelFileName)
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

            string filePath = GetLevelFilePath(levelFileName);

            if (!File.Exists(filePath))
            {
                Debug.LogError($"StreamingAssetsLevelLoader: Level file not found: {filePath}");
                return null;
            }

            try
            {
                string json = File.ReadAllText(filePath);
                SnakeHoleLevelData levelData = JsonUtility.FromJson<SnakeHoleLevelData>(json);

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

                Debug.Log($"StreamingAssetsLevelLoader: Successfully loaded level from {filePath}");
                return levelData;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"StreamingAssetsLevelLoader: Error loading level {filePath}: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// Loads a level by index (level_0.json, level_1.json, etc.)
        /// </summary>
        public SnakeHoleLevelData LoadLevelIndex(int levelIndex)
        {
            if (levelIndex < 0)
            {
                Debug.LogError($"StreamingAssetsLevelLoader: Invalid level index: {levelIndex}");
                return null;
            }

            string fileName = $"{LevelFilePrefix}{levelIndex}{LevelFileExtension}";
            return LoadLevel(fileName);
        }

        /// <summary>
        /// Gets all level file names in StreamingAssets/Levels
        /// </summary>
        public List<string> GetAllLevelFiles()
        {
            List<string> levelFiles = new List<string>();

            string levelsPath = GetLevelsDirectoryPath();

            if (!Directory.Exists(levelsPath))
            {
                Debug.LogWarning($"StreamingAssetsLevelLoader: Levels directory not found: {levelsPath}");
                return levelFiles;
            }

            try
            {
                string[] files = Directory.GetFiles(levelsPath, $"*{LevelFileExtension}", SearchOption.TopDirectoryOnly);
                
                foreach (string file in files)
                {
                    string fileName = Path.GetFileName(file);
                    levelFiles.Add(fileName);
                }

                // Sort by name (level_0.json, level_1.json, etc.)
                levelFiles.Sort();
            }
            catch (System.Exception e)
            {
                Debug.LogError($"StreamingAssetsLevelLoader: Error scanning levels directory: {e.Message}");
            }

            return levelFiles;
        }

        /// <summary>
        /// Gets the total number of level files available
        /// </summary>
        public int GetLevelCount()
        {
            return GetAllLevelFiles().Count;
        }

        #endregion

        #region Private methods

        /// <summary>
        /// Gets the full file path for a level file
        /// </summary>
        private string GetLevelFilePath(string fileName)
        {
            return Path.Combine(GetLevelsDirectoryPath(), fileName);
        }

        /// <summary>
        /// Gets the levels directory path (StreamingAssets/Levels)
        /// </summary>
        private string GetLevelsDirectoryPath()
        {
            return Path.Combine(Application.streamingAssetsPath, LevelsSubfolder);
        }

        #endregion
    }
}






