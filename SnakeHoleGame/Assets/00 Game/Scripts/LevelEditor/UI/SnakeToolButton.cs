using UnityEngine;
using UnityEngine.UI;

namespace ArrowsPuzzle
{
    /// <summary>
    /// UI button for selecting placement tools (Head, Body, Tail, Wall, Eraser)
    /// Based on PlacementSelector reference
    /// </summary>
    public class SnakeToolButton : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private PlacementKind _toolKind;
        [SerializeField] private SnakeGridManager _gridManager;
        [SerializeField] private Button _button;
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

            if (_selectedIndicator != null)
                _selectedIndicator.gameObject.SetActive(false);
        }

        #endregion

        #region Private methods

        private void OnButtonClicked()
        {
            if (_gridManager != null)
            {
                _gridManager.SelectTool(_toolKind);
            }
        }

        #endregion

        #region Public methods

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

