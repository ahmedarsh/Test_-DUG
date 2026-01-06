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

        [Header("Coil Configuration")]
        [SerializeField] private Transform _coilCenter; // Center point for the coil (if null, uses slot position)
        [SerializeField] private Transform _holesLookTarget; // Target transform toward board/holes (for head facing direction)
        [SerializeField] private float _coilRadius = 0.5f; // Radius of the coil circle
        [SerializeField] private float _coilTurns = 1.25f; // Number of turns in the coil (1.0 to 1.5 recommended)
        [SerializeField] private int _stepsPerTurn = 16; // Steps per turn for smooth path (12-18 recommended)
        [SerializeField] private float _coilDuration = 1.5f; // Duration for coil animation (affects speed)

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

        /// <summary>
        /// Gets the coil center position (world space)
        /// Falls back to slot position if CoilCenter is not set
        /// </summary>
        public Vector3 CoilCenterPosition => _coilCenter != null ? _coilCenter.position : transform.position;

        public Transform CoilCenter => _coilCenter;
        /// <summary>
        /// Gets the direction toward holes (normalized, XZ plane only)
        /// Uses HolesLookTarget if set, otherwise computes from a default direction
        /// </summary>
        public Vector3 HolesDirection
        {
            get
            {
                if (_holesLookTarget != null)
                {
                    Vector3 toHoles = (_holesLookTarget.position - CoilCenterPosition);
                    toHoles.y = 0; // XZ plane only
                    return toHoles.normalized;
                }
                // Fallback: assume holes are in +Z direction (or customize based on your layout)
                return Vector3.forward;
            }
        }

        /// <summary>
        /// Coil configuration properties
        /// </summary>
        public float CoilRadius => _coilRadius;
        public float CoilTurns => _coilTurns;
        public int StepsPerTurn => _stepsPerTurn;
        public float CoilDuration => _coilDuration;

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



