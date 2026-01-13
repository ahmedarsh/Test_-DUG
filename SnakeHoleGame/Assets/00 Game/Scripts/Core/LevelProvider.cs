using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SnakeHole
{
    /// <summary>
    /// Handles finite and infinite level selection logic.
    /// After completing maxLevelId, game continues indefinitely with random selection.
    /// </summary>
    public class LevelProvider : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private SnakeColorLibrary _levelPoolConfig;

        #endregion

        #region Private properties

        private List<int> _last3SelectedIds = new List<int>();

        #endregion

        #region Public properties

        /// <summary>
        /// Current displayed level number (increments forever in infinite mode)
        /// </summary>
        public int DisplayLevelNumber => SaveData.Instance.CurrentMajorLevel;

        /// <summary>
        /// Current level file ID to load (actual level asset)
        /// </summary>
        public int CurrentLevelFileId => SaveData.Instance.CurrentLevelFileId;

        /// <summary>
        /// Whether we're in infinite mode (display level > max level count)
        /// </summary>
        public bool IsInfinite
        {
            get
            {
                if (_levelPoolConfig == null) return false;
                return SaveData.Instance.CurrentMajorLevel > _levelPoolConfig.maxLevelId;
            }
        }

        #endregion

        #region Unity messages

        private void Awake()
        {
            // Load last 3 history from SaveData
            LoadLast3History();
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Gets the level file ID for the current display level.
        /// In finite mode: 1:1 mapping (displayLevel = fileId).
        /// In infinite mode: random selection from pool (excluding last 3 and excluded list).
        /// </summary>
        public int GetLevelFileIdForDisplayLevel(int displayLevel)
        {
            if (_levelPoolConfig == null)
            {
                Debug.LogError("LevelProvider: LevelPoolConfig not assigned!");
                return displayLevel; // Fallback to 1:1 mapping
            }

            // Finite mode: 1:1 mapping
            if (displayLevel <= _levelPoolConfig.maxLevelId)
            {
                return displayLevel;
            }

            // Infinite mode: random selection
            return SelectRandomLevelFileId();
        }

        /// <summary>
        /// Selects a random level file ID from the pool, excluding:
        /// - Levels in excludedFromInfinite list
        /// - Last 3 selected level file IDs
        /// </summary>
        private int SelectRandomLevelFileId()
        {
            if (_levelPoolConfig == null) return 1;

            // Build allowed pool (1 to maxLevelId, excluding excluded list)
            List<int> allowedPool = new List<int>();
            for (int i = 1; i <= _levelPoolConfig.maxLevelId; i++)
            {
                if (!_levelPoolConfig.excludedFromInfinite.Contains(i))
                {
                    allowedPool.Add(i);
                }
            }

            // Remove last 3 selected IDs from allowed pool
            foreach (int lastId in _last3SelectedIds)
            {
                allowedPool.Remove(lastId);
            }

            // If pool is empty (shouldn't happen if maxLevelId > excludedCount + 3), fallback to all allowed
            if (allowedPool.Count == 0)
            {
                Debug.LogWarning("LevelProvider: Allowed pool is empty after exclusions. Using all allowed levels.");
                allowedPool.Clear();
                for (int i = 1; i <= _levelPoolConfig.maxLevelId; i++)
                {
                    if (!_levelPoolConfig.excludedFromInfinite.Contains(i))
                    {
                        allowedPool.Add(i);
                    }
                }
            }

            // Select random from allowed pool
            int selectedId = allowedPool[UnityEngine.Random.Range(0, allowedPool.Count)];

            // Update last 3 history
            _last3SelectedIds.Add(selectedId);
            if (_last3SelectedIds.Count > 3)
            {
                _last3SelectedIds.RemoveAt(0);
            }

            // Save to SaveData
            SaveLast3History();
            SaveData.Instance.CurrentLevelFileId = selectedId;
            SaveSystem.SaveProgress();

            return selectedId;
        }

        /// <summary>
        /// Called when starting a new level (not retry).
        /// Updates display level and selects level file ID.
        /// </summary>
        public void OnStartNewLevel()
        {
            int displayLevel = SaveData.Instance.CurrentMajorLevel;

            // If not infinite yet, just use display level as file ID
            if (displayLevel <= _levelPoolConfig.maxLevelId)
            {
                SaveData.Instance.CurrentLevelFileId = displayLevel;
            }
            else
            {
                // Infinite mode: select random
                SelectRandomLevelFileId();
            }

            SaveSystem.SaveProgress();
        }

        /// <summary>
        /// Called when completing a level.
        /// Increments display level and prepares for next level.
        /// </summary>
        public void OnLevelComplete()
        {
            SaveData.Instance.CurrentMajorLevel++;
            SaveSystem.SaveProgress();
        }

        /// <summary>
        /// Called on retry/fail/exit.
        /// Keeps CurrentLevelFileId unchanged (retry same level).
        /// </summary>
        public void OnRetryOrFail()
        {
            // CurrentLevelFileId stays the same - no reselection
            // Display level also stays the same
        }

        /// <summary>
        /// Loads last 3 history from SaveData
        /// </summary>
        private void LoadLast3History()
        {
            string historyJson = SaveData.Instance.InfiniteLast3History;
            if (!string.IsNullOrEmpty(historyJson))
            {
                try
                {
                    // JsonUtility doesn't support List directly, use wrapper
                    IntListWrapper wrapper = JsonUtility.FromJson<IntListWrapper>(historyJson);
                    if (wrapper != null && wrapper.items != null)
                    {
                        _last3SelectedIds = new List<int>(wrapper.items);
                    }
                    else
                    {
                        _last3SelectedIds = new List<int>();
                    }
                }
                catch
                {
                    _last3SelectedIds = new List<int>();
                }
            }
            else
            {
                _last3SelectedIds = new List<int>();
            }
        }

        /// <summary>
        /// Saves last 3 history to SaveData
        /// </summary>
        private void SaveLast3History()
        {
            IntListWrapper wrapper = new IntListWrapper { items = _last3SelectedIds.ToArray() };
            SaveData.Instance.InfiniteLast3History = JsonUtility.ToJson(wrapper);
        }

        [System.Serializable]
        private class IntListWrapper
        {
            public int[] items;
        }

        #endregion
    }
}
