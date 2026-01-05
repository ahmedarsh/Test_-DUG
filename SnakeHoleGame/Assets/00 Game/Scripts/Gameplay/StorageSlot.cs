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

        #endregion

        #region Private properties

        private bool _isLocked = false;

        private bool _isOccupied = false;

        private SnakeEntity _storedSnake = null;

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
        /// Whether this slot is available for storage (not locked and not occupied)
        /// </summary>
        public bool IsAvailable => !_isLocked && !_isOccupied;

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
        }

        /// <summary>
        /// Stores a snake in this slot
        /// </summary>
        public bool Store(SnakeEntity snake)
        {
            if (!IsAvailable || snake == null)
                return false;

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
                _occupiedIndicator.SetActive(_isOccupied && !_isLocked);
            }
        }

        #endregion
    }
}



