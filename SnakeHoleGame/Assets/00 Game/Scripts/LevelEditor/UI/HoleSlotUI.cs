using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ArrowsPuzzle
{
    /// <summary>
    /// UI component for displaying and selecting a hole slot
    /// </summary>
    public class HoleSlotUI : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private Button _slotButton;
        [SerializeField] private Image _colorIndicator;
        [SerializeField] private TextMeshProUGUI _columnRowText;
        [SerializeField] private GameObject _selectedIndicator;

        #endregion

        #region Private properties

        private int _holeIndex;
        private int _column;
        private int _row;
        private int _colorIndex; // Index in ColorLibrary (maps to ColorType)
        private HolesEditorController _controller;

        #endregion

        #region Unity messages

        private void Awake()
        {
            if (_slotButton == null)
                _slotButton = GetComponent<Button>();

            if (_slotButton != null)
                _slotButton.onClick.AddListener(OnSlotClicked);
        }

        #endregion

        #region Public methods

        public void Initialize(int holeIndex, int column, int row, int colorIndex, HolesEditorController controller)
        {
            _holeIndex = holeIndex;
            _column = column;
            _row = row;
            _colorIndex = colorIndex;
            _controller = controller;

            UpdateVisuals();
        }

        [System.Obsolete("Use Initialize with colorIndex instead")]
        public void Initialize(int holeIndex, int column, int row, int colorId, HolesEditorController controller, bool legacy)
        {
            Initialize(holeIndex, column, row, colorId, controller);
        }

        public void SetSelected(bool selected)
        {
            if (_selectedIndicator != null)
                _selectedIndicator.SetActive(selected);
        }

        public void UpdateColor(int colorIndex, Color color)
        {
            _colorIndex = colorIndex;
            if (_colorIndicator != null)
                _colorIndicator.color = color;
        }

        [System.Obsolete("Use UpdateColor with colorIndex instead")]
        public void UpdateColor(int colorId, Color color, bool legacy)
        {
            UpdateColor(colorId, color);
        }

        #endregion

        #region Private methods

        private void UpdateVisuals()
        {
            if (_columnRowText != null)
            {
                _columnRowText.text = $"C{_column} R{_row}";
            }

            if (_colorIndicator != null && _controller != null && _controller.ColorLibrary != null)
            {
                // Get color using ColorType
                ColorType colorType = _controller.ColorLibrary.GetColorTypeByIndex(_colorIndex);
                _colorIndicator.color = _controller.ColorLibrary.GetUnityColor(colorType);
            }
        }

        private void OnSlotClicked()
        {
            if (_controller != null)
            {
                _controller.SelectHole(_holeIndex);
            }
        }

        #endregion
    }
}

