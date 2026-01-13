using System;
using System.Collections.Generic;
using GameAnalyticsSDK;
using UnityEngine;
using ZPlaySDK;
using ZPlaySDK.Data;

namespace SnakeHole
{
    /// <summary>
    /// Subscribes to GameEvents and sends GameAnalytics events via ZDK_Manager.AnalyticsHandler.
    /// Handles progression events (only in finite mode) and design events.
    /// </summary>
    public class GameAnalyticsReporter : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private GameFlowManager _flowManager;
        [SerializeField] private LevelProvider _levelProvider;

        #endregion

        #region Private properties

        private float _playthroughStartTime;
        private int _playthroughRevives = 0;
        private Dictionary<int, int> _levelStartCounts = new Dictionary<int, int>();
        private Dictionary<int, int> _levelFailCounts = new Dictionary<int, int>();
        private Dictionary<int, bool> _designEventSentFlags = new Dictionary<int, bool>();

        #endregion

        #region Unity messages

        private void Awake()
        {
            // Auto-find dependencies
            if (_flowManager == null)
                _flowManager = FindObjectOfType<GameFlowManager>();

            if (_levelProvider == null)
                _levelProvider = FindObjectOfType<LevelProvider>();

            // Load counters from SaveData
            LoadCountersFromSaveData();
        }

        private void OnEnable()
        {
            // Subscribe to game events
            GameEvents.OnLevelStart += OnLevelStart;
            GameEvents.OnLevelComplete += OnLevelComplete;
            GameEvents.OnLevelFail += OnLevelFail;
            GameEvents.OnLevelExit += OnLevelExit;
        }

        private void OnDisable()
        {
            // Unsubscribe
            GameEvents.OnLevelStart -= OnLevelStart;
            GameEvents.OnLevelComplete -= OnLevelComplete;
            GameEvents.OnLevelFail -= OnLevelFail;
            GameEvents.OnLevelExit -= OnLevelExit;
        }

        #endregion

        #region Event handlers

        private void OnLevelStart(int displayLevel, int levelFileId, bool isInfinite)
        {
            _playthroughStartTime = Time.time;
            _playthroughRevives = 0;

            // Increment start count for this level
            if (!_levelStartCounts.ContainsKey(levelFileId))
                _levelStartCounts[levelFileId] = 0;
            _levelStartCounts[levelFileId]++;

            // Save counters
            SaveCountersToSaveData();

            // Send progression event (only if NOT infinite)
            if (!isInfinite)
            {
                ZDK_Manager.Instance?.AnalyticsHandler.SendGAEvent(GAProgressionStatus.Start, $"Level_{levelFileId}");
                Debug.Log($"[GA] Progression Start: Level_{levelFileId}");
            }
        }

        private void OnLevelComplete(int displayLevel, int levelFileId, bool isInfinite)
        {
            float playtimeMinutes = Mathf.FloorToInt((Time.time - _playthroughStartTime) / 60f);

            // Send progression event (only if NOT infinite)
            if (!isInfinite)
            {
                ZDK_Manager.Instance?.AnalyticsHandler.SendGAEvent(GAProgressionStatus.Complete, $"Level_{levelFileId}");
                Debug.Log($"[GA] Progression Complete: Level_{levelFileId}");
            }

            // Send design events (once per level file id)
            SendDesignEventsOnComplete(levelFileId, playtimeMinutes);
        }

        private void OnLevelFail(int displayLevel, int levelFileId, bool isInfinite)
        {
            float playtimeMinutes = Mathf.FloorToInt((Time.time - _playthroughStartTime) / 60f);

            // Increment fail count
            if (!_levelFailCounts.ContainsKey(levelFileId))
                _levelFailCounts[levelFileId] = 0;
            _levelFailCounts[levelFileId]++;

            // Save counters
            SaveCountersToSaveData();

            // Send progression event (only if NOT infinite)
            if (!isInfinite)
            {
                ZDK_Manager.Instance?.AnalyticsHandler.SendGAEvent(GAProgressionStatus.Fail, $"Level_{levelFileId}");
                Debug.Log($"[GA] Progression Fail: Level_{levelFileId}");
            }

            // Send design events on fail
            SendDesignEventsOnFail(levelFileId, playtimeMinutes);
        }

        private void OnLevelExit(int displayLevel, int levelFileId, bool isInfinite)
        {
            // Send progression event (only if NOT infinite)
            if (!isInfinite)
            {
                ZDK_Manager.Instance?.AnalyticsHandler.SendGAEvent(GAProgressionStatus.Undefined, $"Level_{levelFileId}");
                Debug.Log($"[GA] Progression Exit: Level_{levelFileId}");
            }
        }

        #endregion

        #region Design events

        private void SendDesignEventsOnComplete(int levelFileId, float playtimeMinutes)
        {
            // Get counts for this level
            int startCount = _levelStartCounts.ContainsKey(levelFileId) ? _levelStartCounts[levelFileId] : 0;
            int failCount = _levelFailCounts.ContainsKey(levelFileId) ? _levelFailCounts[levelFileId] : 0;

            // Check if we've already sent startCount/failCount for this level
            bool alreadySent = _designEventSentFlags.ContainsKey(levelFileId) && _designEventSentFlags[levelFileId];

            if (!alreadySent)
            {
                // Send startCount
                ZDK_Manager.Instance?.AnalyticsHandler.SendGADesignEvent("Level", $"Level_{levelFileId}", "startCount", startCount);
                Debug.Log($"[GA] Design Event: Level_{levelFileId} startCount = {startCount}");

                // Send failCount (once per level)
                ZDK_Manager.Instance?.AnalyticsHandler.SendGADesignEvent("Level", $"Level_{levelFileId}", "failCount", failCount);
                Debug.Log($"[GA] Design Event: Level_{levelFileId} failCount = {failCount}");

                _designEventSentFlags[levelFileId] = true;
                SaveCountersToSaveData();
            }

            // Send reviveCountComplete
            ZDK_Manager.Instance?.AnalyticsHandler.SendGADesignEvent("Level", $"Level_{levelFileId}", "reviveCountComplete", _playthroughRevives);
            Debug.Log($"[GA] Design Event: Level_{levelFileId} reviveCountComplete = {_playthroughRevives}");

            // Send playtimeComplete
            ZDK_Manager.Instance?.AnalyticsHandler.SendGADesignEvent("Level", $"Level_{levelFileId}", "playtimeComplete", playtimeMinutes);
            Debug.Log($"[GA] Design Event: Level_{levelFileId} playtimeComplete = {playtimeMinutes} minutes");
        }

        private void SendDesignEventsOnFail(int levelFileId, float playtimeMinutes)
        {
            // Send reviveCountFail
            ZDK_Manager.Instance?.AnalyticsHandler.SendGADesignEvent("Level", $"Level_{levelFileId}", "reviveCountFail", _playthroughRevives);
            Debug.Log($"[GA] Design Event: Level_{levelFileId} reviveCountFail = {_playthroughRevives}");

            // Send playtimeFail
            ZDK_Manager.Instance?.AnalyticsHandler.SendGADesignEvent("Level", $"Level_{levelFileId}", "playtimeFail", playtimeMinutes);
            Debug.Log($"[GA] Design Event: Level_{levelFileId} playtimeFail = {playtimeMinutes} minutes");
        }

        /// <summary>
        /// Call this when a revive is used
        /// </summary>
        public void OnReviveUsed()
        {
            _playthroughRevives++;
        }

        #endregion

        #region Ad events

        /// <summary>
        /// Call this when an ad event occurs
        /// </summary>
        public void ReportAdEvent(string placement, string adType, string action, string failReason = null)
        {
            // Ad events are handled directly by AdsFlowController using ZDK_Manager
            // This method is kept for compatibility but may not be needed
            Debug.Log($"[GA] Ad Event: placement={placement}, type={adType}, action={action}, failReason={failReason}");
        }

        #endregion

        #region Save/Load counters

        private void LoadCountersFromSaveData()
        {
            // Load start counts
            if (!string.IsNullOrEmpty(SaveData.Instance.LevelStartCountsJson))
            {
                try
                {
                    var wrapper = JsonUtility.FromJson<IntDictWrapper>(SaveData.Instance.LevelStartCountsJson);
                    if (wrapper != null && wrapper.items != null)
                    {
                        _levelStartCounts = new Dictionary<int, int>();
                        foreach (var item in wrapper.items)
                        {
                            _levelStartCounts[item.key] = item.value;
                        }
                    }
                }
                catch { }
            }

            // Load fail counts
            if (!string.IsNullOrEmpty(SaveData.Instance.LevelFailCountsJson))
            {
                try
                {
                    var wrapper = JsonUtility.FromJson<IntDictWrapper>(SaveData.Instance.LevelFailCountsJson);
                    if (wrapper != null && wrapper.items != null)
                    {
                        _levelFailCounts = new Dictionary<int, int>();
                        foreach (var item in wrapper.items)
                        {
                            _levelFailCounts[item.key] = item.value;
                        }
                    }
                }
                catch { }
            }

            // Load design event flags
            if (!string.IsNullOrEmpty(SaveData.Instance.LevelDesignSentFlagsJson))
            {
                try
                {
                    var wrapper = JsonUtility.FromJson<BoolDictWrapper>(SaveData.Instance.LevelDesignSentFlagsJson);
                    if (wrapper != null && wrapper.items != null)
                    {
                        _designEventSentFlags = new Dictionary<int, bool>();
                        foreach (var item in wrapper.items)
                        {
                            _designEventSentFlags[item.key] = item.value;
                        }
                    }
                }
                catch { }
            }
        }

        private void SaveCountersToSaveData()
        {
            // Save start counts
            var startWrapper = new IntDictWrapper
            {
                items = new List<IntDictItem>()
            };
            foreach (var kvp in _levelStartCounts)
            {
                startWrapper.items.Add(new IntDictItem { key = kvp.Key, value = kvp.Value });
            }
            SaveData.Instance.LevelStartCountsJson = JsonUtility.ToJson(startWrapper);

            // Save fail counts
            var failWrapper = new IntDictWrapper
            {
                items = new List<IntDictItem>()
            };
            foreach (var kvp in _levelFailCounts)
            {
                failWrapper.items.Add(new IntDictItem { key = kvp.Key, value = kvp.Value });
            }
            SaveData.Instance.LevelFailCountsJson = JsonUtility.ToJson(failWrapper);

            // Save design event flags
            var flagsWrapper = new BoolDictWrapper
            {
                items = new List<BoolDictItem>()
            };
            foreach (var kvp in _designEventSentFlags)
            {
                flagsWrapper.items.Add(new BoolDictItem { key = kvp.Key, value = kvp.Value });
            }
            SaveData.Instance.LevelDesignSentFlagsJson = JsonUtility.ToJson(flagsWrapper);

            SaveSystem.SaveProgress();
        }

        [System.Serializable]
        private class IntDictWrapper
        {
            public List<IntDictItem> items;
        }

        [System.Serializable]
        private class IntDictItem
        {
            public int key;
            public int value;
        }

        [System.Serializable]
        private class BoolDictWrapper
        {
            public List<BoolDictItem> items;
        }

        [System.Serializable]
        private class BoolDictItem
        {
            public int key;
            public bool value;
        }

        #endregion
    }
}
