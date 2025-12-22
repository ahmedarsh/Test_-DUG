using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Represents a single storage slot that can hold a snake/arrow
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

        private Arrow _storedArrow = null;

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
        /// The arrow currently stored in this slot (null if empty)
        /// </summary>
        public Arrow StoredArrow => _storedArrow;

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
            _storedArrow = null;
        }

        /// <summary>
        /// Stores an arrow in this slot
        /// </summary>
        public bool Store(Arrow arrow)
        {
            if (!IsAvailable || arrow == null)
                return false;

            _storedArrow = arrow;
            IsOccupied = true;

            // Move arrow to slot position
            if (_snakeContainer != null)
            {
                arrow.transform.SetParent(_snakeContainer);
                arrow.transform.localPosition = Vector3.zero;
            }
            else
            {
                arrow.transform.SetParent(transform);
                arrow.transform.localPosition = Vector3.zero;
            }

            return true;
        }

        /// <summary>
        /// Releases the stored arrow from this slot
        /// </summary>
        public Arrow Release()
        {
            if (!_isOccupied || _storedArrow == null)
                return null;

            Arrow released = _storedArrow;
            _storedArrow = null;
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



