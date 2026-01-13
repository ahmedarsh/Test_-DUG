using System;

namespace SnakeHole
{
    /// <summary>
    /// Lightweight static events for game flow.
    /// Replaces old EventManager system.
    /// </summary>
    public static class GameEvents
    {
        // Level flow events
        // Parameters: (displayLevelNumber, levelFileId, isInfinite)
        public static event Action<int, int, bool> OnLevelStart;
        public static event Action<int, int, bool> OnLevelComplete;
        public static event Action<int, int, bool> OnLevelFail;
        public static event Action<int, int, bool> OnLevelExit;
        public static event Action<int, int, bool> OnLevelRetry;

        // Economy events
        public static event Action OnCoinsChanged;

        // Storage events
        public static event Action<int> OnStorageSlotUnlocked; // slotIndex

        // Settings events
        public static event Action OnSettingsChanged;

        // Safe invoke helpers
        public static void InvokeLevelStart(int displayLevel, int levelFileId, bool isInfinite)
        {
            OnLevelStart?.Invoke(displayLevel, levelFileId, isInfinite);
        }

        public static void InvokeLevelComplete(int displayLevel, int levelFileId, bool isInfinite)
        {
            OnLevelComplete?.Invoke(displayLevel, levelFileId, isInfinite);
        }

        public static void InvokeLevelFail(int displayLevel, int levelFileId, bool isInfinite)
        {
            OnLevelFail?.Invoke(displayLevel, levelFileId, isInfinite);
        }

        public static void InvokeLevelExit(int displayLevel, int levelFileId, bool isInfinite)
        {
            OnLevelExit?.Invoke(displayLevel, levelFileId, isInfinite);
        }

        public static void InvokeLevelRetry(int displayLevel, int levelFileId, bool isInfinite)
        {
            OnLevelRetry?.Invoke(displayLevel, levelFileId, isInfinite);
        }

        public static void InvokeCoinsChanged()
        {
            OnCoinsChanged?.Invoke();
        }

        public static void InvokeStorageSlotUnlocked(int slotIndex)
        {
            OnStorageSlotUnlocked?.Invoke(slotIndex);
        }

        public static void InvokeSettingsChanged()
        {
            OnSettingsChanged?.Invoke();
        }

        /// <summary>
        /// Clears all event handlers (useful for cleanup)
        /// </summary>
        public static void ClearAll()
        {
            OnLevelStart = null;
            OnLevelComplete = null;
            OnLevelFail = null;
            OnLevelExit = null;
            OnLevelRetry = null;
            OnCoinsChanged = null;
            OnStorageSlotUnlocked = null;
            OnSettingsChanged = null;
        }
    }
}
