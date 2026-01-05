using System;
using DG.Tweening;
using UnityEngine;

namespace SnakeHole
{
    /// <summary>
    /// Represents a single hole that can accept a snake/arrow of matching color
    /// </summary>
    public class Hole : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private float _enterAnimationDuration = 0.5f;

        [SerializeField] private float _enterScaleAmount = 1.2f;

        [SerializeField] private float _enterRotationAmount = 360f;

        [Header("Visual Effects")]
        [SerializeField] private GameObject _particlePrefab; // Juice splash particle effect
        [SerializeField] private Animator _animator; // Animation component for entry animation
        [SerializeField] private string _entryAnimationTrigger = "Enter"; // Animation trigger name

        #endregion

        #region Private properties

        private Vector3 _originalScale;

        private Quaternion _originalRotation;

        #endregion

        #region Public properties

        /// <summary>
        /// The color index this hole accepts (maps to ColorType)
        /// This is the single source of truth for hole color
        /// </summary>
        public int ColorIndex { get; set; }
        
        [System.Obsolete("Use ColorIndex instead")]
        public int ColorId => ColorIndex;

        /// <summary>
        /// The ColorType derived from ColorIndex (for debugging/inspection)
        /// Uses SnakeColorLibrary if available, otherwise casts ColorIndex to ColorType
        /// </summary>
        public ColorType ColorType
        {
            get
            {
                // Try to get ColorType from library if available
                var library = FindObjectOfType<SnakeColorLibrary>();
                if (library != null && ColorIndex >= 0)
                {
                    try
                    {
                        return library.GetColorTypeByIndex(ColorIndex);
                    }
                    catch
                    {
                        // Fallback to direct cast
                    }
                }
                // Fallback: direct cast (assumes ColorIndex matches ColorType enum values)
                return (ColorType)ColorIndex;
            }
        }

        /// <summary>
        /// The column index this hole belongs to (0, 1, or 2)
        /// </summary>
        public int ColumnIndex { get; private set; }

        /// <summary>
        /// The row index within the column (0 is top row)
        /// </summary>
        public int RowIndex { get; set; }

        /// <summary>
        /// Whether this hole is currently reserved for entry
        /// </summary>
        public bool IsReserved { get; private set; }

        #endregion

        #region Unity messages

        private void Awake()
        {
            _originalScale = transform.localScale;
            _originalRotation = transform.rotation;
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Initializes the hole with color index, column, and row indices
        /// </summary>
        public void Initialize(int colorIndex, int columnIndex, int rowIndex)
        {
            ColorIndex = colorIndex;
            ColumnIndex = columnIndex;
            RowIndex = rowIndex;
            IsReserved = false;
        }

        [System.Obsolete("Use Initialize with colorIndex instead")]
        public void Initialize(int colorId, int columnIndex, int rowIndex, bool legacy)
        {
            Initialize(colorId, columnIndex, rowIndex);
        }

        /// <summary>
        /// Reserves this hole to prevent double-entry
        /// </summary>
        public void Reserve()
        {
            IsReserved = true;
        }

        /// <summary>
        /// Makes the arrow/snake enter this hole with animation, then calls onComplete
        /// Supports both Arrow and SnakeEntity
        /// </summary>
        public void EnterHole(Arrow arrow, Action onComplete)
        {
            if (arrow == null)
            {
                onComplete?.Invoke();
                return;
            }

            EnterHoleInternal(arrow.transform, arrow.gameObject, onComplete);
        }

        /// <summary>
        /// Makes a SnakeEntity enter this hole with animation, then calls onComplete
        /// Waits for all body parts to enter before completing
        /// </summary>
        public void EnterHole(SnakeEntity snakeEntity, Action onComplete)
        {
            if (snakeEntity == null)
            {
                onComplete?.Invoke();
                return;
            }

            // Start entry process - snake will burrow in
            StartCoroutine(EnterHoleSnakeCoroutine(snakeEntity, onComplete));
        }

        /// <summary>
        /// Internal method to handle entry for both Arrow and SnakeEntity
        /// </summary>
        private void EnterHoleInternal(Transform snakeTransform, GameObject snakeObject, Action onComplete)
        {
            if (snakeTransform == null)
            {
                onComplete?.Invoke();
                return;
            }

            // Activate particle effect (juice splash)
            if (_particlePrefab != null)
            {
                GameObject particles = Instantiate(_particlePrefab, transform);
                particles.transform.position = transform.position;
                particles.SetActive(true);
                
                // Auto-destroy particles after animation
                ParticleSystem ps = particles.GetComponent<ParticleSystem>();
                if (ps != null)
                {
                    Destroy(particles, ps.main.duration + ps.main.startLifetime.constantMax);
                }
                else
                {
                    Destroy(particles, 2f); // Fallback duration
                }
            }

            // Play animation component if available
            if (_animator != null && !string.IsNullOrEmpty(_entryAnimationTrigger))
            {
                _animator.SetTrigger(_entryAnimationTrigger);
            }

            // Move snake to hole position (if not already there)
            float moveDuration = _enterAnimationDuration * 0.3f;
            snakeTransform.DOMove(transform.position, moveDuration)
                .SetEase(Ease.InQuad)
                .OnComplete(() =>
                {
                    // Snake is at hole - start burrowing animation
                    // Wait for snake to fully enter (all body parts), then spin and shrink hole
                    StartCoroutine(WaitForSnakeEntryThenShrink(snakeObject, onComplete));
                });
        }

        /// <summary>
        /// Coroutine to handle SnakeEntity entry - waits for all segments to enter
        /// </summary>
        private System.Collections.IEnumerator EnterHoleSnakeCoroutine(SnakeEntity snakeEntity, Action onComplete)
        {
            // Activate particle effect (juice splash)
            if (_particlePrefab != null)
            {
                GameObject particles = Instantiate(_particlePrefab, transform);
                particles.transform.position = transform.position;
                particles.SetActive(true);
                
                ParticleSystem ps = particles.GetComponent<ParticleSystem>();
                if (ps != null)
                {
                    Destroy(particles, ps.main.duration + ps.main.startLifetime.constantMax);
                }
                else
                {
                    Destroy(particles, 2f);
                }
            }

            // Play animation component if available
            if (_animator != null && !string.IsNullOrEmpty(_entryAnimationTrigger))
            {
                _animator.SetTrigger(_entryAnimationTrigger);
            }

            // Move snake head to hole position
            Transform headTransform = snakeEntity.HeadTransform;
            if (headTransform != null)
            {
                float moveDuration = _enterAnimationDuration * 0.3f;
                headTransform.DOMove(transform.position, moveDuration)
                    .SetEase(Ease.InQuad);
            }

            // Wait for snake to fully enter (all body parts including tail)
            // Check if snake controller is still moving or if all segments are at hole
            SnakeController controller = snakeEntity.GetComponent<SnakeController>();
            if (controller != null)
            {
                // Wait until snake is not moving (all segments have entered)
                while (controller.IsMoving)
                {
                    yield return null;
                }

                // Additional wait to ensure all segments are visually at hole
                yield return new WaitForSeconds(0.2f);
            }
            else
            {
                // Fallback: wait for fixed duration
                yield return new WaitForSeconds(_enterAnimationDuration * 0.5f);
            }

            // Snake fully entered - now spin and shrink hole
            StartCoroutine(SpinAndShrinkHole(snakeEntity.gameObject, onComplete));
        }

        /// <summary>
        /// Waits for snake to fully enter, then spins and shrinks the hole
        /// </summary>
        private System.Collections.IEnumerator WaitForSnakeEntryThenShrink(GameObject snakeObject, Action onComplete)
        {
            // Wait for entry animation duration
            yield return new WaitForSeconds(_enterAnimationDuration * 0.5f);

            // Snake fully entered - spin and shrink hole
            StartCoroutine(SpinAndShrinkHole(snakeObject, onComplete));
        }

        /// <summary>
        /// Spins the hole while shrinking, then deactivates snake and hole
        /// </summary>
        private System.Collections.IEnumerator SpinAndShrinkHole(GameObject snakeObject, Action onComplete)
        {
            // Create spin and shrink sequence
            Sequence shrinkSequence = DOTween.Sequence();
            
            // Scale up slightly while rotating
            shrinkSequence.Append(transform.DOScale(_originalScale * _enterScaleAmount, _enterAnimationDuration * 0.4f)
                .SetEase(Ease.OutQuad));
            
            shrinkSequence.Join(transform.DORotate(
                _originalRotation.eulerAngles + Vector3.forward * _enterRotationAmount,
                _enterAnimationDuration * 0.4f,
                RotateMode.FastBeyond360)
                .SetEase(Ease.OutQuad));
            
            // Then shrink to zero
            shrinkSequence.Append(transform.DOScale(Vector3.zero, _enterAnimationDuration * 0.3f)
                .SetEase(Ease.InQuad));
            
            shrinkSequence.OnComplete(() =>
            {
                // Deactivate snake and hole
                if (snakeObject != null)
                {
                    snakeObject.SetActive(false);
                }
                gameObject.SetActive(false);
                onComplete?.Invoke();
            });

            yield return shrinkSequence.WaitForCompletion();
        }

        #endregion
    }
}

