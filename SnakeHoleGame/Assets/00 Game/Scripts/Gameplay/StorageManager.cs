using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Manages 5 storage slots: first 3 open by default, last 2 locked (ad-unlockable)
    /// </summary>
    public class StorageManager : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private StorageSlot _slotPrefab;

        [SerializeField] private Transform _slotsParent;

        [SerializeField] private int _totalSlots = 5;

        [SerializeField] private int _openSlotsByDefault = 3;
        [SerializeField] private List<Transform> storagePoints = new List<Transform>();

        #endregion

        #region Private properties

        private List<StorageSlot> _slots = new List<StorageSlot>();

        private Dictionary<Arrow, StorageSlot> _arrowToSlot = new Dictionary<Arrow, StorageSlot>();

        #endregion

        #region Public properties

        /// <summary>
        /// Number of currently occupied slots
        /// </summary>
        public int OccupiedSlotsCount
        {
            get
            {
                return _slots.Count(s => s.IsOccupied);
            }
        }

        /// <summary>
        /// Number of open (unlocked) slots
        /// </summary>
        public int OpenSlotsCount
        {
            get
            {
                return _slots.Count(s => !s.IsLocked);
            }
        }

        /// <summary>
        /// Number of free (available) slots
        /// </summary>
        public int FreeSlotsCount
        {
            get
            {
                return _slots.Count(s => s.IsAvailable);
            }
        }

        /// <summary>
        /// Number of locked slots remaining
        /// </summary>
        public int LockedSlotsRemaining
        {
            get
            {
                return _slots.Count(s => s.IsLocked);
            }
        }

        /// <summary>
        /// Total number of slots
        /// </summary>
        public int TotalSlots => _slots.Count;

        #endregion

        #region Unity messages

        private void Awake()
        {
            InitializeSlots();
        }

        #endregion

        #region Private methods

        private void InitializeSlots()
        {
            _slots.Clear();
            _arrowToSlot.Clear();

            if (_slotPrefab == null)
            {
                Debug.LogError("StorageSlot prefab is not assigned!");
                return;
            }

            for (int i = 0; i < _totalSlots; i++)
            {
                StorageSlot slot = Instantiate(_slotPrefab, _slotsParent != null ? _slotsParent : transform);
                bool isLocked = i >= _openSlotsByDefault;
                slot.Initialize(isLocked);
                slot.transform.localPosition = storagePoints[i].localPosition;
                slot.transform.localRotation = storagePoints[i].localRotation;
                _slots.Add(slot);
                
            }
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Attempts to store an arrow in an available slot
        /// </summary>
        public bool TryStore(Arrow arrow)
        {
            if (arrow == null)
                return false;

            // Find first available slot
            foreach (var slot in _slots)
            {
                if (slot.IsAvailable)
                {
                    if (slot.Store(arrow))
                    {
                        _arrowToSlot[arrow] = slot;
                        NotifyStorageChanged();
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Releases an arrow from storage
        /// </summary>
        public void Release(Arrow arrow)
        {
            if (arrow == null)
                return;

            if (_arrowToSlot.TryGetValue(arrow, out StorageSlot slot))
            {
                slot.Release();
                _arrowToSlot.Remove(arrow);
                NotifyStorageChanged();
            }
        }

        /// <summary>
        /// Checks if there is a stored snake of a specific color
        /// </summary>
        public bool HasStoredSnakeOfColor(int colorId, out Arrow arrow)
        {
            arrow = null;
            foreach (var kvp in _arrowToSlot)
            {
                if (kvp.Key != null && kvp.Key.ColorId == colorId)
                {
                    arrow = kvp.Key;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Gets all stored arrows of a specific color
        /// </summary>
        public List<Arrow> GetStoredArrowsOfColor(int colorId)
        {
            List<Arrow> result = new List<Arrow>();
            foreach (var kvp in _arrowToSlot)
            {
                if (kvp.Key != null && kvp.Key.ColorId == colorId)
                {
                    result.Add(kvp.Key);
                }
            }
            return result;
        }

        /// <summary>
        /// Unlocks the next locked slot (called after rewarded ad)
        /// </summary>
        public void UnlockNextLockedSlot()
        {
            foreach (var slot in _slots)
            {
                if (slot.IsLocked)
                {
                    slot.Unlock();
                    NotifyStorageChanged();
                    return;
                }
            }
        }

        /// <summary>
        /// Checks if storage is completely full (all open slots occupied)
        /// </summary>
        public bool IsFull()
        {
            return FreeSlotsCount == 0;
        }

        /// <summary>
        /// Gets all storage slots (for coordinator access)
        /// </summary>
        public List<StorageSlot> GetAllSlots()
        {
            return new List<StorageSlot>(_slots);
        }

        /// <summary>
        /// Gets the slot index for a stored arrow
        /// </summary>
        public int GetSlotIndex(Arrow arrow)
        {
            if (arrow == null || !_arrowToSlot.ContainsKey(arrow))
                return -1;

            StorageSlot slot = _arrowToSlot[arrow];
            return _slots.IndexOf(slot);
        }

        /// <summary>
        /// Notifies listeners about storage state change
        /// </summary>
        private void NotifyStorageChanged()
        {
            EventManager.GamePlay.OnStorageChangedEvent(OccupiedSlotsCount, OpenSlotsCount, TotalSlots);
        }

        #endregion
    }
}

