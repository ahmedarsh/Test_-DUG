using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SnakeHole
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

        private Dictionary<SnakeEntity, StorageSlot> _snakeToSlot = new Dictionary<SnakeEntity, StorageSlot>();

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
            _snakeToSlot.Clear();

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
        /// Attempts to store a snake in an available slot
        /// </summary>
        public bool TryStore(SnakeEntity snake)
        {
            if (snake == null)
                return false;

            // Check if snake is already stored
            if (_snakeToSlot.ContainsKey(snake))
            {
                Debug.Log($"StorageManager.TryStore: Snake {snake.name} is already stored in slot {GetSlotIndex(snake)}");
                return true;
            }

            // Find first available slot
            foreach (var slot in _slots)
            {
                if (slot.IsAvailable)
                {
                    if (slot.Store(snake))
                    {
                        _snakeToSlot[snake] = slot;
                        NotifyStorageChanged();
                        Debug.Log($"[StorageManager] Stored snake {snake.name} in slot {_slots.IndexOf(slot)}. Slot StoredSnake={slot.StoredSnake?.name ?? "null"}, IsOccupied={slot.IsOccupied}");
                        return true;
                    }
                }
            }

            Debug.LogWarning($"[StorageManager] TryStore failed: No available slots for snake {snake.name}. FreeSlotsCount={FreeSlotsCount}");
            return false;
        }

        /// <summary>
        /// Stores a snake in a SPECIFIC slot (used when snake routes to a specific slot)
        /// </summary>
        public bool StoreInSlot(SnakeEntity snake, StorageSlot slot)
        {
            if (snake == null || slot == null)
            {
                Debug.LogWarning($"[StorageManager] StoreInSlot failed: snake or slot is null. snake={snake?.name ?? "null"}, slot={slot?.name ?? "null"}");
                return false;
            }

            // Check if slot is available
            if (!slot.IsAvailable)
            {
                Debug.LogWarning($"[StorageManager] StoreInSlot failed: Slot {slot.name} is not available. IsLocked={slot.IsLocked}, IsOccupied={slot.IsOccupied}, StoredSnake={slot.StoredSnake?.name ?? "null"}");
                return false;
            }

            // Store in the specific slot
            if (slot.Store(snake))
            {
                _snakeToSlot[snake] = slot;
                NotifyStorageChanged();
                Debug.Log($"[StorageManager] Stored snake {snake.name} in specific slot {_slots.IndexOf(slot)}. Slot StoredSnake={slot.StoredSnake?.name ?? "null"}, IsOccupied={slot.IsOccupied}");
                return true;
            }

            return false;
        }

        /// <summary>
        /// Releases a snake from storage
        /// </summary>
        public void Release(SnakeEntity snake)
        {
            if (snake == null)
                return;

            if (_snakeToSlot.TryGetValue(snake, out StorageSlot slot))
            {
                slot.Release();
                _snakeToSlot.Remove(snake);
                NotifyStorageChanged();
            }
        }

        /// <summary>
        /// Checks if there is a stored snake of a specific color
        /// </summary>
        public bool HasStoredSnakeOfColor(int colorId, out SnakeEntity snake)
        {
            snake = null;
            foreach (var kvp in _snakeToSlot)
            {
                if (kvp.Key != null && kvp.Key.ColorId == colorId)
                {
                    snake = kvp.Key;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Gets all stored snakes of a specific color
        /// </summary>
        public List<SnakeEntity> GetStoredSnakesOfColor(int colorId)
        {
            List<SnakeEntity> result = new List<SnakeEntity>();
            foreach (var kvp in _snakeToSlot)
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
        /// Gets the slot index for a stored snake
        /// </summary>
        public int GetSlotIndex(SnakeEntity snake)
        {
            if (snake == null || !_snakeToSlot.ContainsKey(snake))
                return -1;

            StorageSlot slot = _snakeToSlot[snake];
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

