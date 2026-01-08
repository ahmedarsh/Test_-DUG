using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace SnakeHole
{
    /// <summary>
    /// Component that makes a snake clickable via raycast
    /// Handles grid cell interactions (scale down/up and sound)
    /// Attach to snake root GameObject with a Collider
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SnakeClickable : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private bool _debugClick = false;
        [SerializeField] private LayerMask _clickableLayer = -1; // All layers by default
        [SerializeField] private List<Renderer> _renderer = new List<Renderer>();

        [Header("Grid Interaction Settings")]
        [SerializeField] private float _gridCellScaleDownValue = 0.2f;
        [SerializeField] private float _gridCellTweenDuration = 0.2f;
        [SerializeField] private Ease _gridCellTweenEase = Ease.OutQuad;

        [Header("Audio Settings (Head Only)")]
        [SerializeField] private AudioClip _clickSound;
        [SerializeField] private float _clickSoundVolume = 1f;

        [Header("Hit Effect")]
        [SerializeField] private Animator _animator=null;
        [SerializeField] private ParticleSystem hitPs=null;
        #endregion

        #region Private properties

        private SnakeEntity _snakeEntity;
        private Collider _collider;
        private AudioSource _audioSource;
        private HashSet<GameObject> _overlappingGridCells = new HashSet<GameObject>();
        private Dictionary<GameObject, Tween> _activeTweens = new Dictionary<GameObject, Tween>();
        private bool _isHead = false;
        private static bool _isSpawnPhase = true; // Track if we're in spawn phase
        private static Dictionary<GameObject, Vector3> _gridCellOriginalScales = new Dictionary<GameObject, Vector3>(); // Store original scales
        private static Dictionary<GameObject, HashSet<SnakeClickable>> _gridCellOccupants = new Dictionary<GameObject, HashSet<SnakeClickable>>(); // Track which clickables are on each cell

        #endregion

        #region Public properties

        public List<Renderer> Renderers => _renderer;

        public static bool IsSpawnPhase
        {
            get => _isSpawnPhase;
            set => _isSpawnPhase = value;
        }

        #endregion

        #region Unity messages

        private void Awake()
        {
            _snakeEntity = GetComponent<SnakeEntity>();
            if (_snakeEntity == null)
            {
                _snakeEntity = GetComponentInParent<SnakeEntity>();
            }

            _collider = GetComponent<Collider>();
            if (_collider == null)
            {
                Debug.LogError($"SnakeClickable on {gameObject.name}: No Collider found! Add a Collider component.");
            }

            // Check if this is the head segment
            _isHead = gameObject.CompareTag("Head");

            // Add AudioSource only to head segments
            if (_isHead)
            {
                _audioSource = GetComponent<AudioSource>();
                if (_audioSource == null)
                {
                    _audioSource = gameObject.AddComponent<AudioSource>();
                }
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0f; // 2D sound
                _audioSource.volume = _clickSoundVolume;
                
                if (!_animator) _animator = GetComponentInChildren<Animator>();
                
                RandomiseBlinkAnimation();
            }
        }

        public void RandomiseBlinkAnimation()
        {
            if(_isHead)
                _animator.speed = Random.Range(0.9f, 1.1f);
        }

        public void PlayHitEffect()
        {
            if (_isHead)
            {
                _animator.SetTrigger("Hit");
                hitPs.Play();
            }
        }
        private void OnTriggerEnter(Collider other)
        {
            // Check if we entered a grid cell
            // Grid cells should have a collider but no specific component - we identify them by name pattern
            if (other.gameObject.name.StartsWith("GridCell_"))
            {
                HandleGridCellEnter(other.gameObject);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            // Check if we exited a grid cell
            if (other.gameObject.name.StartsWith("GridCell_"))
            {
                HandleGridCellExit(other.gameObject);
            }
        }

        private void OnDestroy()
        {
            // Clean up all active tweens
            foreach (var tween in _activeTweens.Values)
            {
                if (tween != null && tween.IsActive())
                {
                    tween.Kill();
                }
            }
            _activeTweens.Clear();
        }

        #endregion

        #region Private methods

        private void HandleGridCellEnter(GameObject gridCell)
        {
            if (gridCell == null) return;

            // Track this grid cell
            if (_overlappingGridCells.Add(gridCell))
            {
                // Register this clickable as occupying the cell
                if (!_gridCellOccupants.ContainsKey(gridCell))
                {
                    _gridCellOccupants[gridCell] = new HashSet<SnakeClickable>();
                }
                _gridCellOccupants[gridCell].Add(this);

                // Store original scale if not already stored
                if (!_gridCellOriginalScales.ContainsKey(gridCell))
                {
                    _gridCellOriginalScales[gridCell] = gridCell.transform.localScale;
                }

                // Scale down the grid cell
                ScaleDownGridCell(gridCell);

                // Play sound only if:
                // 1. This is the head
                // 2. Not in spawn phase
                // 3. Snake is moving
                if (_isHead && !_isSpawnPhase && _snakeEntity != null && _snakeEntity.IsMoving)
                {
                    PlayClickSound();
                }
            }
        }

        private void HandleGridCellExit(GameObject gridCell)
        {
            if (gridCell == null) return;

            // Remove this grid cell from tracking
            if (_overlappingGridCells.Remove(gridCell))
            {
                // Unregister this clickable from the cell
                if (_gridCellOccupants.ContainsKey(gridCell))
                {
                    _gridCellOccupants[gridCell].Remove(this);
                    
                    // If no more occupants, scale back up
                    if (_gridCellOccupants[gridCell].Count == 0)
                    {
                        ScaleUpGridCell(gridCell);
                    }
                }
            }
        }

        private void ScaleDownGridCell(GameObject gridCell)
        {
            if (gridCell == null) return;

            // Kill existing tween for this cell if any
            if (_activeTweens.ContainsKey(gridCell))
            {
                var existingTween = _activeTweens[gridCell];
                if (existingTween != null && existingTween.IsActive())
                {
                    existingTween.Kill();
                }
            }

            // Use stored original scale if available, otherwise get current scale and store it
            Vector3 originalScale;
            if (_gridCellOriginalScales.ContainsKey(gridCell))
            {
                originalScale = _gridCellOriginalScales[gridCell];
            }
            else
            {
                originalScale = gridCell.transform.localScale;
                _gridCellOriginalScales[gridCell] = originalScale;
            }
            
            Tween tween = gridCell.transform.DOScale(originalScale * _gridCellScaleDownValue, _gridCellTweenDuration)
                .SetEase(_gridCellTweenEase);

            _activeTweens[gridCell] = tween;
        }

        private void ScaleUpGridCell(GameObject gridCell)
        {
            if (gridCell == null) return;

            // Kill existing tween for this cell if any
            if (_activeTweens.ContainsKey(gridCell))
            {
                var existingTween = _activeTweens[gridCell];
                if (existingTween != null && existingTween.IsActive())
                {
                    existingTween.Kill();
                }
            }

            // Get original scale from stored dictionary
            Vector3 targetScale = Vector3.one; // Default
            if (_gridCellOriginalScales.ContainsKey(gridCell))
            {
                targetScale = _gridCellOriginalScales[gridCell];
            }

            Tween tween = gridCell.transform.DOScale(targetScale, _gridCellTweenDuration)
                .SetEase(_gridCellTweenEase);

            _activeTweens[gridCell] = tween;
        }

        private void PlayClickSound()
        {
            if (_isHead && _clickSound != null && _audioSource != null)
            {
                _audioSource.PlayOneShot(_clickSound, _clickSoundVolume);
            }
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Checks if a world position hits this snake's collider
        /// </summary>
        public bool CheckClick(Vector3 worldPosition, Camera camera)
        {
            if (_collider == null || _snakeEntity == null)
                return false;

            if (_snakeEntity.IsMoving)
                return false;

            // Use raycast from camera to world position
            Ray ray = camera.ScreenPointToRay(camera.WorldToScreenPoint(worldPosition));
            
            // Alternative: direct distance check if using trigger collider
            if (_collider.bounds.Contains(worldPosition))
            {
                if (_debugClick)
                {
                    Debug.Log($"[SnakeClickable] Click detected on {gameObject.name} at {worldPosition}");
                }
                return true;
            }

            // Raycast check
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, Mathf.Infinity, _clickableLayer))
            {
                if (hit.collider == _collider)
                {
                    if (_debugClick)
                    {
                        Debug.Log($"[SnakeClickable] Raycast hit {gameObject.name} at {hit.point}");
                    }
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Gets the associated SnakeEntity
        /// </summary>
        public SnakeEntity GetSnakeEntity()
        {
            return _snakeEntity;
        }

        /// <summary>
        /// Manually trigger scale down for a grid cell (for spawn phase)
        /// </summary>
        public void TriggerGridCellScaleDown(GameObject gridCell)
        {
            if (gridCell != null)
            {
                _overlappingGridCells.Add(gridCell);
                
                // Register this clickable as occupying the cell
                if (!_gridCellOccupants.ContainsKey(gridCell))
                {
                    _gridCellOccupants[gridCell] = new HashSet<SnakeClickable>();
                }
                _gridCellOccupants[gridCell].Add(this);

                // Store original scale if not already stored
                if (!_gridCellOriginalScales.ContainsKey(gridCell))
                {
                    _gridCellOriginalScales[gridCell] = gridCell.transform.localScale;
                }

                ScaleDownGridCell(gridCell);
            }
        }

        #endregion
    }
}

