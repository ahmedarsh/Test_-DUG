using UnityEngine;
using UnityEngine.UI;

namespace ArrowsPuzzle
{
    /// <summary>
    /// UI button for selecting colors from color library
    /// Uses ColorType enum and auto-applies color from library
    /// </summary>
    public class SnakeColorButton : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private ColorType _colorType = ColorType.Red;
        [SerializeField] private SnakeGridManager _gridManager;
        [SerializeField] private Button _button;
        [SerializeField] private Image _colorSwatch;
        [SerializeField] private Image _selectedIndicator;

        [System.Obsolete("Use _colorType instead")]
        [SerializeField] private int _colorId; // Legacy field

        #endregion

        #region Unity messages

        private void Awake()
        {
            if (_button == null)
                _button = GetComponent<Button>();

            if (_button != null)
            {
                _button.onClick.AddListener(OnButtonClicked);
            }

            if (_gridManager == null)
                _gridManager = FindObjectOfType<SnakeGridManager>();

            UpdateColorSwatch();

            if (_selectedIndicator != null)
                _selectedIndicator.gameObject.SetActive(false);
        }

        private void OnValidate()
        {
            // Auto-update color swatch in editor
            if (Application.isPlaying)
                UpdateColorSwatch();
        }

        #endregion

        #region Private methods

        private void OnButtonClicked()
        {
            if (_gridManager != null)
            {
                // Select by ColorType (converts to index internally)
                int colorIndex = GetColorIndexInternal();
                _gridManager.SelectColor(colorIndex);
            }
        }

        private void UpdateColorSwatch()
        {
            if (_colorSwatch != null && _gridManager != null && _gridManager.ColorLibrary != null)
            {
                // Get color from library using ColorType
                Color color = _gridManager.ColorLibrary.GetUnityColor(_colorType);
                _colorSwatch.color = color;

                // Optionally apply material if available
                Material mat = _gridManager.ColorLibrary.GetMaterial(_colorType);
                if (mat != null && _colorSwatch.material != mat)
                {
                    _colorSwatch.material = mat;
                }
            }
        }

        private int GetColorIndexInternal()
        {
            if (_gridManager != null && _gridManager.ColorLibrary != null)
            {
                return _gridManager.ColorLibrary.GetIndex(_colorType);
            }
            return (int)_colorType; // Fallback to enum value
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Sets the color type
        /// </summary>
        public void SetColorType(ColorType colorType)
        {
            _colorType = colorType;
            UpdateColorSwatch();
        }

        /// <summary>
        /// Sets the color by index (maps to ColorType)
        /// </summary>
        public void SetColorIndex(int colorIndex)
        {
            if (_gridManager != null && _gridManager.ColorLibrary != null)
            {
                _colorType = _gridManager.ColorLibrary.GetColorTypeByIndex(colorIndex);
            }
            else
            {
                _colorType = (ColorType)colorIndex; // Fallback
            }
            UpdateColorSwatch();
        }

        [System.Obsolete("Use SetColorType or SetColorIndex instead")]
        public void SetColorId(int colorId)
        {
            SetColorIndex(colorId);
        }

        /// <summary>
        /// Gets the color type
        /// </summary>
        public ColorType GetColorType() => _colorType;

        /// <summary>
        /// Gets the color index
        /// </summary>
        public int GetColorIndex()
        {
            return GetColorIndexInternal();
        }

        /// <summary>
        /// Sets the selected state visual
        /// </summary>
        public void SetSelected(bool selected)
        {
            if (_selectedIndicator != null)
                _selectedIndicator.gameObject.SetActive(selected);
        }

        #endregion
    }
}

