using UnityEngine;
using UnityEngine.UI;

namespace ArrowsPuzzle
{
    /// <summary>
    /// UI button for selecting colors from color library
    /// Based on PlacementWithColorSelector reference
    /// </summary>
    public class SnakeColorButton : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private int _colorId;
        [SerializeField] private SnakeGridManager _gridManager;
        [SerializeField] private Button _button;
        [SerializeField] private Image _colorSwatch;
        [SerializeField] private Image _selectedIndicator;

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

        #endregion

        #region Private methods

        private void OnButtonClicked()
        {
            if (_gridManager != null)
            {
                _gridManager.SelectColor(_colorId);
            }
        }

        private void UpdateColorSwatch()
        {
            if (_colorSwatch != null && _gridManager != null && _gridManager.ColorLibrary != null)
            {
                Color color = _gridManager.ColorLibrary.GetUnityColor(_colorId);
                _colorSwatch.color = color;
            }
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Sets the color ID
        /// </summary>
        public void SetColorId(int colorId)
        {
            _colorId = colorId;
            UpdateColorSwatch();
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

