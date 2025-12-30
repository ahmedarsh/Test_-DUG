using System;
using DG.Tweening;
using UnityEngine;

namespace ArrowsPuzzle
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
        /// </summary>
        public void EnterHole(Arrow arrow, Action onComplete)
        {
            if (arrow == null)
            {
                onComplete?.Invoke();
                return;
            }

            // Move arrow to hole position
            arrow.transform.DOMove(transform.position, _enterAnimationDuration * 0.3f)
                .SetEase(Ease.InQuad)
                .OnComplete(() =>
                {
                    // Play enter animation: scale and rotate
                    Sequence enterSequence = DOTween.Sequence();
                    
                    enterSequence.Append(transform.DOScale(_originalScale * _enterScaleAmount, _enterAnimationDuration * 0.4f)
                        .SetEase(Ease.OutQuad));
                    
                    enterSequence.Join(transform.DORotate(
                        _originalRotation.eulerAngles + Vector3.forward * _enterRotationAmount,
                        _enterAnimationDuration * 0.4f,
                        RotateMode.FastBeyond360)
                        .SetEase(Ease.OutQuad));
                    
                    enterSequence.Append(transform.DOScale(Vector3.zero, _enterAnimationDuration * 0.3f)
                        .SetEase(Ease.InQuad));
                    
                    enterSequence.OnComplete(() =>
                    {
                        // Deactivate arrow and hole
                        arrow.gameObject.SetActive(false);
                        gameObject.SetActive(false);
                        onComplete?.Invoke();
                    });
                });
        }

        #endregion
    }
}

