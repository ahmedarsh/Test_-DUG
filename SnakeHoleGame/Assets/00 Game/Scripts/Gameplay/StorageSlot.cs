using System.Collections.Generic;
using JetBrains.Annotations;
using UnityEngine;

namespace SnakeHole
{
    /// <summary>
    /// Represents a single storage slot that can hold a snake
    /// </summary>
    public class StorageSlot : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private GameObject _lockedIndicator;

        [SerializeField] private GameObject _occupiedIndicator;

        [SerializeField] private Transform _snakeContainer;
        [SerializeField] private AudioSource snakeEnterSound;
        [SerializeField] private ParticleSystem enterPS;

        [Header("Coil Configuration")]
        [SerializeField]
        [ItemCanBeNull]
        private List<Transform> _storagePath=new List<Transform>(); // Center point for the coil (if null, uses slot position)
        
        #endregion

        #region Private properties

        private bool _isLocked = false;

        private bool _isOccupied = false;

        private SnakeEntity _storedSnake = null;

        private bool _isReserved = false;
        private bool _soundPlayed = false;

        private SnakeEntity _reservedSnake = null;
        
        #endregion

        #region Public properties

        /// <summary>
        /// Whether this slot is locked (requires ad unlock)
        /// </summary>
        public bool IsLocked
        {
            get => _isLocked;
            private set
            {
                _isLocked = value;
                UpdateVisuals();
            }
        }

        /// <summary>
        /// Whether this slot is currently occupied by a snake
        /// </summary>
        public bool IsOccupied
        {
            get => _isOccupied;
            private set
            {
                _isOccupied = value;
                UpdateVisuals();
            }
        }

        /// <summary>
        /// The snake currently stored in this slot (null if empty)
        /// </summary>
        public SnakeEntity StoredSnake => _storedSnake;

        /// <summary>
        /// Whether this slot is reserved (snake is en route)
        /// </summary>
        public bool IsReserved => _isReserved;

        /// <summary>
        /// Whether this slot is available for storage (not locked, not occupied, and not reserved)
        /// </summary>
        public bool IsAvailable => !_isLocked && !_isOccupied && !_isReserved;

        /// <summary>
        /// Gets the coil center position (world space)
        /// Falls back to slot position if CoilCenter is not set
        /// </summary>
       // public Vector3 CoilCenterPosition => _coilCenter != null ? _coilCenter.position : transform.position;

        public List<Transform> StoragePath => _storagePath;
        /// <summary>
        /// Gets the direction toward holes (normalized, XZ plane only)
        /// Uses HolesLookTarget if set, otherwise computes from a default direction
        /// </summary>
       

        /// <summary>
        /// Coil configuration properties
        /// </summary>
       

        #endregion

        #region Unity messages

        private void Awake()
        {
            UpdateVisuals();
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Initializes the slot with locked state
        /// </summary>
        public void Initialize(bool isLocked)
        {
            IsLocked = isLocked;
            IsOccupied = false;
            _storedSnake = null;
            _isReserved = false;
            _reservedSnake = null;
        }

        /// <summary>
        /// Reserves this slot for a snake (called at click time before movement)
        /// </summary>
        public bool Reserve(SnakeEntity snake)
        {
            if (snake == null) return false;
            if (!IsAvailable) return false;
            
            _isReserved = true;
            _reservedSnake = snake;
            UpdateVisuals();
            return true;
        }

        /// <summary>
        /// Unreserves this slot (called if movement is cancelled)
        /// </summary>
        public void Unreserve(SnakeEntity snake = null)
        {
            // If snake is provided, only unreserve if it matches (safety)
            if (snake != null && _reservedSnake != snake) return;
            
            _isReserved = false;
            _reservedSnake = null;
            _soundPlayed = false;
            UpdateVisuals();
        }

        /// <summary>
        /// Checks if this slot is reserved by a specific snake
        /// </summary>
        public bool IsReservedBy(SnakeEntity snake) => _isReserved && _reservedSnake == snake;

        /// <summary>
        /// Stores a snake in this slot
        /// Allows storing if slot is available OR if it's reserved by this snake
        /// </summary>
        public bool Store(SnakeEntity snake)
        {
            if (snake == null)
                return false;

            // Allow storing if available OR reserved by this snake
            if (!IsAvailable && !IsReservedBy(snake))
                return false;

            // Clear reservation when storing
            _isReserved = false;
            _reservedSnake = null;

            _storedSnake = snake;
            IsOccupied = true;

            // Move snake to slot position
            if (_snakeContainer != null)
            {
                snake.transform.SetParent(_snakeContainer);
                snake.transform.localPosition = Vector3.zero;
                snake.transform.localRotation = Quaternion.identity;
            }
            else
            {
                snake.transform.SetParent(transform);
                snake.transform.localPosition = Vector3.zero;
                snake.transform.localRotation = Quaternion.identity;
            }

            UpdateVisuals();
            return true;
        }

        /// <summary>
        /// Releases the stored snake from this slot
        /// </summary>
        public SnakeEntity Release()
        {
            if (!_isOccupied || _storedSnake == null)
                return null;

            SnakeEntity released = _storedSnake;
            _storedSnake = null;
            IsOccupied = false;

            return released;
        }

        /// <summary>
        /// Unlocks this slot (called after rewarded ad)
        /// </summary>
        public void Unlock()
        {
            if (_isLocked)
            {
                IsLocked = false;
            }
        }

        /// <summary>
        /// Called when user clicks on a locked storage slot to unlock with ad
        /// </summary>
        public void WatchAdToUnlockSlot()
        {
            // This will be called from GamePlay when slot is clicked
            // The actual ad logic is handled in GameFlowManager
        }

        /// <summary>
        /// Updates visual indicators based on state
        /// </summary>
        private void UpdateVisuals()
        {
            if (_lockedIndicator != null)
            {
                _lockedIndicator.SetActive(_isLocked);
            }

            if (_occupiedIndicator != null)
            {
                // Show occupied indicator if occupied OR reserved (visual feedback)
                _occupiedIndicator.SetActive((_isOccupied || _isReserved) && !_isLocked);
            }
        }

        void OnTriggerEnter(Collider other)
        {
            if(other.gameObject.CompareTag("Head") && !_soundPlayed)
            {
                enterPS.Play();
                snakeEnterSound.Play();
                _soundPlayed = true;
            }
        }
        #endregion
    }
}



