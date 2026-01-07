using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace SnakeHole
{
    /// <summary>
    /// Main UI controller for level editor
    /// Handles save/load buttons and level name input
    /// </summary>
    public class SnakeLevelEditorUI : MonoBehaviour
    {
        #region Serialize properties

        [Header("References")]
        [SerializeField] private SnakeGridManager _gridManager;
        [SerializeField] private TMP_InputField _levelNameInput;
        [SerializeField] private Button _saveButton;
        [SerializeField] private Button _loadButton;
        [SerializeField] private Button _clearButton;
        [SerializeField] private Button _validateButton;
        [SerializeField] private TextMeshProUGUI _statusText;

        [Header("Grid Size Controls")]
        [SerializeField] private TMP_InputField _rowsInput;
        [SerializeField] private TMP_InputField _colsInput;
        [SerializeField] private Button _applyGridSizeButton;

        [Header("Confirmation Dialog")]
        [SerializeField] private GameObject _confirmDialog;
        [SerializeField] private TextMeshProUGUI _confirmMessageText;
        [SerializeField] private Button _confirmYesButton;
        [SerializeField] private Button _confirmNoButton;

        [Header("Holes Editor")]
        [SerializeField] private HolesEditorController _holesEditor;
        [SerializeField] private Button _generateHolesButton;
        [SerializeField] private Button _addHoleButton;
        [SerializeField] private Button _removeHoleButton;
        [SerializeField] private Button _openHolesPanelButton; // New button to open validation panel
        [SerializeField] private Transform _holesListContainer;
        [SerializeField] private GameObject _holeSlotUIPrefab;
        [SerializeField] private TextMeshProUGUI _validationText;
        [SerializeField] private GameObject _validationPanel;

        [Header("Auto Color Assignment")]
        [SerializeField] private Toggle _autoColorModeToggle;
        [SerializeField] private GameObject _manualColorPanel; // Panel with SnakeColorButton(s)
        [SerializeField] private Button _autoAssignColorsButton;
        [SerializeField] private Transform _levelColorSelectionContainer; // Container for color checkboxes
        [SerializeField] private GameObject _colorTogglePrefab; // Prefab for color selection toggle

        
        [Header("Background Images")]
        [SerializeField] private Button _openImageButton;
        [SerializeField] private GameObject _imagePickerPanel;
        [SerializeField] private Transform _imageGridRoot;
        [SerializeField] private GameObject _imageButtonPrefab;
       
        #endregion

        #region Private properties

        private bool _holesPanelVisible = false;
        private bool _autoColorMode = false;
        private List<int> _levelColorIndices = new List<int>(); // Color indices (maps to ColorType)
        private int[] _snakeThresholds = new int[] { 20, 40, 60, 80 };
        private int[] _holeThresholds = new int[] { 20, 40, 60, 80 };

        #endregion

        #region Private properties

        private int _pendingRows;
        private int _pendingCols;

        #endregion

        #region Unity messages

        private void Awake()
        {
            if (_gridManager == null)
                _gridManager = FindObjectOfType<SnakeGridManager>();

            if (_saveButton != null)
                _saveButton.onClick.AddListener(OnSaveClicked);

            if (_loadButton != null)
                _loadButton.onClick.AddListener(OnLoadClicked);

            if (_clearButton != null)
                _clearButton.onClick.AddListener(OnClearClicked);

            if (_validateButton != null)
                _validateButton.onClick.AddListener(OnValidateClicked);

            if (_levelNameInput != null)
                _levelNameInput.text = "Level_1";

            // Grid size controls
            if (_rowsInput != null)
            {
                _rowsInput.contentType = TMP_InputField.ContentType.IntegerNumber;
                _rowsInput.text = _gridManager != null ? _gridManager.Rows.ToString() : "10";
                _rowsInput.onEndEdit.AddListener(OnRowsInputChanged);
            }

            if (_colsInput != null)
            {
                _colsInput.contentType = TMP_InputField.ContentType.IntegerNumber;
                _colsInput.text = _gridManager != null ? _gridManager.Cols.ToString() : "10";
                _colsInput.onEndEdit.AddListener(OnColsInputChanged);
            }

            if (_applyGridSizeButton != null)
                _applyGridSizeButton.onClick.AddListener(OnApplyGridSizeClicked);

            // Confirmation dialog
            if (_confirmDialog != null)
                _confirmDialog.SetActive(false);

            if (_confirmYesButton != null)
                _confirmYesButton.onClick.AddListener(OnConfirmYesClicked);

            if (_confirmNoButton != null)
                _confirmNoButton.onClick.AddListener(OnConfirmNoClicked);

            // Holes editor
            if (_holesEditor == null)
                _holesEditor = FindObjectOfType<HolesEditorController>();

            if (_generateHolesButton != null)
                _generateHolesButton.onClick.AddListener(OnGenerateHolesClicked);

            if (_addHoleButton != null)
                _addHoleButton.onClick.AddListener(OnAddHoleClicked);

            if (_removeHoleButton != null)
                _removeHoleButton.onClick.AddListener(OnRemoveHoleClicked);

            if (_openHolesPanelButton != null)
                _openHolesPanelButton.onClick.AddListener(OnOpenHolesPanelClicked);

            // Background image picker
            if (_openImageButton != null)
                _openImageButton.onClick.AddListener(OnOpenImagePickerClicked);

            if (_imagePickerPanel != null)
                _imagePickerPanel.SetActive(false);

            // Auto color assignment
            if (_autoColorModeToggle != null)
                _autoColorModeToggle.onValueChanged.AddListener(OnAutoColorModeChanged);

            if (_autoAssignColorsButton != null)
                _autoAssignColorsButton.onClick.AddListener(OnAutoAssignColorsClicked);

            // Initialize color mode
            UpdateColorModeUI();

            // Subscribe to holes changed event
            if (_holesEditor != null)
            {
                _holesEditor.OnHolesChanged += () => UpdateHolesListUI();
                _holesEditor.OnHolesChanged += () => UpdateHoleValidation(showPanel: false);
            }

            // Hide validation panel initially
            if (_validationPanel != null)
                _validationPanel.SetActive(false);

            // Initialize level color selection UI
            InitializeLevelColorSelection();
        }

        private void OnDestroy()
        {
            // Unsubscribe from event
            if (_holesEditor != null)
            {
                _holesEditor.OnHolesChanged -= UpdateHolesListUI;
            }
        }

        #endregion

        #region Private methods

        private void OnSaveClicked()
        {
            if (_gridManager == null)
                return;

            string levelName = _levelNameInput != null ? _levelNameInput.text : "Level_1";
            if (string.IsNullOrEmpty(levelName))
            {
                UpdateStatus("Error: Level name is empty!", Color.red);
                return;
            }

            // Validate holes before saving
            if (_holesEditor != null)
            {
                Dictionary<int, string> errors;
                bool holesValid = _holesEditor.ValidateHolesMatchSnakes(out errors);
                if (!holesValid)
                {
                    string errorMsg = "Cannot save: Hole validation failed:\n";
                    foreach (var error in errors.Values)
                    {
                        errorMsg += error + "\n";
                    }
                    UpdateStatus(errorMsg.TrimEnd(), Color.red);
                    return;
                }
            }

            // Save to both editor and gameplay JSON files
            _gridManager.SaveLevelEditorAndGameplay(levelName, _levelColorIndices, _autoColorMode, _snakeThresholds, _holeThresholds);
            UpdateStatus($"Level '{levelName}' saved successfully (editor + gameplay)!", Color.green);
        }

        private void OnLoadClicked()
        {
            if (_gridManager == null)
                return;

            string levelName = _levelNameInput != null ? _levelNameInput.text : "Level_1";
            if (string.IsNullOrEmpty(levelName))
            {
                UpdateStatus("Error: Level name is empty!", Color.red);
                return;
            }

            // Load from editor JSON only
            var editorData = _gridManager.LoadEditorLevel(levelName);
            if (editorData == null)
            {
                UpdateStatus($"Error: Failed to load level '{levelName}' from editor folder!", Color.red);
                return;
            }

            // Apply editor data to scene
            _gridManager.ApplyEditorLevelData(editorData);
            
            // Load auto color mode settings
            _levelColorIndices = new List<int>(_gridManager.LoadedLevelColorIndices);
            _autoColorMode = _gridManager.LoadedAutoColorMode;
            _snakeThresholds = _gridManager.LoadedSnakeThresholds;
            _holeThresholds = _gridManager.LoadedHoleThresholds;
            
            // Update UI
            if (_autoColorModeToggle != null)
                _autoColorModeToggle.isOn = _autoColorMode;
            UpdateColorModeUI();
            RefreshLevelColorSelection();
            
            UpdateStatus($"Level '{levelName}' loaded successfully!", Color.green);
            
            // Show validation panel after loading
            UpdateHoleValidation(showPanel: true);
        }

        private void OnClearClicked()
        {
            if (_gridManager != null)
            {
                _gridManager.ClearAll();
            }

            // Also clear holes
            if (_holesEditor != null)
            {
                _holesEditor.ClearAllHoles();
            }

            // Clear background image
            if (_gridManager.BgController != null)
            {
                _gridManager.BgController.ClearBackground();
            }

            UpdateStatus("All placements, holes, and background cleared!", Color.yellow);
            UpdateHoleValidation(showPanel: false);
        }

        private void OnValidateClicked()
        {
            if (_gridManager == null)
                return;

            string errorMessage;
            bool isValid = _gridManager.ValidateSnakes(out errorMessage);

            // Also validate holes
            if (_holesEditor != null)
            {
                Dictionary<int, string> holeErrors;
                bool holesValid = _holesEditor.ValidateHolesMatchSnakes(out holeErrors);
                if (!holesValid)
                {
                    isValid = false;
                    foreach (var error in holeErrors.Values)
                    {
                        errorMessage += "\n" + error;
                    }
                }
            }

            if (isValid)
            {
                UpdateStatus("Validation: ✓ All snakes and holes are valid!", Color.green);
            }
            else
            {
                UpdateStatus($"Validation: ✗ {errorMessage}", Color.red);
            }
        }

        private void UpdateStatus(string message, Color color)
        {
            if (_statusText != null)
            {
                _statusText.text = message;
                _statusText.color = color;
            }
            Debug.Log(message);
        }

        private void OnRowsInputChanged(string value)
        {
            // Validate on change
            if (int.TryParse(value, out int rows))
            {
                rows = Mathf.Clamp(rows, 2, 40);
                if (_rowsInput != null && _rowsInput.text != rows.ToString())
                {
                    _rowsInput.text = rows.ToString();
                }
            }
        }

        private void OnColsInputChanged(string value)
        {
            // Validate on change
            if (int.TryParse(value, out int cols))
            {
                cols = Mathf.Clamp(cols, 2, 40);
                if (_colsInput != null && _colsInput.text != cols.ToString())
                {
                    _colsInput.text = cols.ToString();
                }
            }
        }

        private void OnApplyGridSizeClicked()
        {
            if (_gridManager == null)
            {
                UpdateStatus("Error: GridManager not found!", Color.red);
                return;
            }

            // Parse input values
            int newRows = 10;
            int newCols = 10;

            if (_rowsInput != null && !string.IsNullOrEmpty(_rowsInput.text))
            {
                if (!int.TryParse(_rowsInput.text, out newRows))
                {
                    UpdateStatus("Error: Invalid rows value!", Color.red);
                    return;
                }
            }

            if (_colsInput != null && !string.IsNullOrEmpty(_colsInput.text))
            {
                if (!int.TryParse(_colsInput.text, out newCols))
                {
                    UpdateStatus("Error: Invalid cols value!", Color.red);
                    return;
                }
            }

            // Clamp values
            newRows = Mathf.Clamp(newRows, 2, 40);
            newCols = Mathf.Clamp(newCols, 2, 40);

            // Update input fields if clamped
            if (_rowsInput != null)
                _rowsInput.text = newRows.ToString();
            if (_colsInput != null)
                _colsInput.text = newCols.ToString();

            // Try to rebuild (will return false if confirmation needed)
            bool rebuilt = _gridManager.RebuildGrid(newRows, newCols, confirmIfContentExists: true);
            
            if (!rebuilt)
            {
                // Show confirmation dialog
                _pendingRows = newRows;
                _pendingCols = newCols;
                ShowConfirmationDialog($"Rebuilding grid will clear all snakes and walls. Continue?");
            }
            else
            {
                UpdateStatus($"Grid resized to {newRows}x{newCols}", Color.green);
            }
        }

        private void ShowConfirmationDialog(string message)
        {
            if (_confirmDialog != null)
            {
                _confirmDialog.SetActive(true);
                if (_confirmMessageText != null)
                {
                    _confirmMessageText.text = message;
                }
            }
        }

        private void HideConfirmationDialog()
        {
            if (_confirmDialog != null)
            {
                _confirmDialog.SetActive(false);
            }
        }

        private void OnConfirmYesClicked()
        {
            HideConfirmationDialog();
            
            if (_gridManager != null)
            {
                // Rebuild without confirmation (force rebuild)
                _gridManager.RebuildGrid(_pendingRows, _pendingCols, confirmIfContentExists: false);
                UpdateStatus($"Grid resized to {_pendingRows}x{_pendingCols}", Color.green);
            }
        }

        private void OnConfirmNoClicked()
        {
            HideConfirmationDialog();
            UpdateStatus("Grid resize cancelled", Color.yellow);
        }

        private void OnGenerateHolesClicked()
        {
            if (_holesEditor == null)
            {
                UpdateStatus("Error: HolesEditorController not found!", Color.red);
                return;
            }

            _holesEditor.GenerateHolesFromSnakes();
            UpdateStatus("Holes generated from snakes!", Color.green);
            UpdateHoleValidation(showPanel: false);
        }

        private void OnAddHoleClicked()
        {
            if (_holesEditor == null)
            {
                UpdateStatus("Error: HolesEditorController not found!", Color.red);
                return;
            }

            // Use currently selected color from grid manager
            int colorIndex = _gridManager != null ? _gridManager.SelectedColorIndex : 0;
            if (colorIndex < 0 && _holesEditor.ColorLibrary != null && _holesEditor.ColorLibrary.Count > 0)
            {
                colorIndex = 0; // Fallback to first color
            }

            _holesEditor.AddHole(colorIndex);
            UpdateStatus("Hole added", Color.green);
            UpdateHoleValidation(showPanel: false);
        }

        private void OnRemoveHoleClicked()
        {
            if (_holesEditor == null)
            {
                UpdateStatus("Error: HolesEditorController not found!", Color.red);
                return;
            }

            _holesEditor.RemoveHole();
            UpdateStatus("Hole removed", Color.yellow);
            UpdateHoleValidation(showPanel: false);
        }

        private void OnOpenHolesPanelClicked()
        {
            _holesPanelVisible = !_holesPanelVisible;
            if (_validationPanel != null)
            {
                _validationPanel.SetActive(true);
            }
            UpdateHoleValidation(showPanel: _holesPanelVisible);
        }

        private void OnOpenImagePickerClicked()
        {
            if (_imagePickerPanel != null)
            {
                _imagePickerPanel.SetActive(true);
                PopulateImagePicker();
            }
        }

        private void PopulateImagePicker()
        {
            if (_imageGridRoot == null || _imageButtonPrefab == null || _gridManager.ColorLibrary == null)
            {
                Debug.LogWarning("[SnakeLevelEditorUI] PopulateImagePicker: Missing required references");
                return;
            }

            // Clear existing buttons
            foreach (Transform child in _imageGridRoot)
            {
                Destroy(child.gameObject);
            }

            var images = _gridManager.ColorLibrary.BackgroundImages;
            if (images == null || images.Count == 0)
            {
                Debug.LogWarning("[SnakeLevelEditorUI] PopulateImagePicker: No background images in library");
                return;
            }

            // Create button for each background image
            for (int i = 0; i < images.Count; i++)
            {
                if (images[i] == null)
                    continue;

                int index = i; // Capture for closure
                GameObject btnObj = Instantiate(_imageButtonPrefab, _imageGridRoot);

                Button btn = btnObj.GetComponent<Button>();
                if (btn == null)
                    btn = btnObj.GetComponentInChildren<Button>();

                var Img = btnObj.transform.GetChild(0).GetComponent<Image>();
                var sp=  images[index].GetComponent<SpriteRenderer>().sprite;

                if (Img != null && sp != null) Img.sprite = sp;
                
                if (btn != null)
                {
                    btn.onClick.AddListener(() =>
                    {
                        if (_gridManager.BgController != null && images[index] != null)
                        {
                            _gridManager.BgController.SetBackground(images[index], index);
                            UpdateStatus($"Background image {index} selected", Color.green);
                        }

                        if (_imagePickerPanel != null)
                            _imagePickerPanel.SetActive(false);
                    });
                }
            }
        }

        private void UpdateHolesListUI()
        {
            if (_holesEditor == null || _holesListContainer == null || _holeSlotUIPrefab == null)
                return;

            // Clear existing UI
            foreach (Transform child in _holesListContainer)
            {
                Destroy(child.gameObject);
            }

            // Create UI for each hole
            var holes = _holesEditor.Holes;
            for (int i = 0; i < holes.Count; i++)
            {
                var hole = holes[i];
                GameObject slotObj = Instantiate(_holeSlotUIPrefab, _holesListContainer);
                HoleSlotUI slotUI = slotObj.GetComponent<HoleSlotUI>();
                if (slotUI == null)
                    slotUI = slotObj.AddComponent<HoleSlotUI>();

                slotUI.Initialize(i, hole.column, hole.row, hole.colorIndex, _holesEditor);
                slotUI.SetSelected(i == _holesEditor.SelectedHoleIndex);
            }
        }

        private void UpdateHoleValidation(bool showPanel = false)
        {
            if (_holesEditor == null || _validationText == null)
                return;

            Dictionary<int, string> errors;
            bool isValid = _holesEditor.ValidateHolesMatchSnakes(out errors);

            // Always update validation text
            if (isValid)
            {
                _validationText.text = "✓ Holes match snakes";
                _validationText.color = Color.green;
            }
            else
            {
                string errorText = "✗ Validation errors:\n";
                foreach (var error in errors.Values)
                {
                    errorText += error + "\n";
                }
                _validationText.text = errorText.TrimEnd();
                _validationText.color = Color.red;
            }

            // Only show panel if explicitly requested (load or manual open)
            // if (_validationPanel != null)
            // {
            //     _validationPanel.SetActive(showPanel && !isValid);
            // }
        }

        #endregion

        #region Auto Color Assignment

        private void OnAutoColorModeChanged(bool isAuto)
        {
            _autoColorMode = isAuto;
            UpdateColorModeUI();
        }

        private void UpdateColorModeUI()
        {
            // Show/hide manual color panel
            if (_manualColorPanel != null)
            {
                _manualColorPanel.SetActive(!_autoColorMode);
            }

            // Show/hide auto color controls
            if (_autoAssignColorsButton != null)
            {
                _autoAssignColorsButton.gameObject.SetActive(_autoColorMode);
            }

            if (_levelColorSelectionContainer != null)
            {
                _levelColorSelectionContainer.gameObject.SetActive(_autoColorMode);
            }
            if ( _openHolesPanelButton != null)
            {
                _openHolesPanelButton.gameObject.SetActive(!_autoColorMode);
            }
            
        }

        private void InitializeLevelColorSelection()
        {
            if (_gridManager == null || _gridManager.ColorLibrary == null)
                return;

            if (_levelColorSelectionContainer == null || _colorTogglePrefab == null)
                return;

            // Initialize with default (first 4 colors) if empty
            if (_levelColorIndices.Count == 0)
            {
                for (int i = 0; i < 4 && i < _gridManager.ColorLibrary.Count; i++)
                {
                    _levelColorIndices.Add(i);
                }
            }

            RefreshLevelColorSelection();
        }

        private void RefreshLevelColorSelection()
        {
            if (_gridManager == null || _gridManager.ColorLibrary == null)
                return;

            if (_levelColorSelectionContainer == null || _colorTogglePrefab == null)
                return;

            // Clear existing
            foreach (Transform child in _levelColorSelectionContainer)
            {
                Destroy(child.gameObject);
            }

            // Create toggles for each color in library
            var colorLibrary = _gridManager.ColorLibrary;
            for (int i = 0; i < colorLibrary.Count; i++)
            {
                int colorIndex = i;
                GameObject toggleObj = Instantiate(_colorTogglePrefab, _levelColorSelectionContainer);
                Toggle toggle = toggleObj.GetComponent<Toggle>();
                if (toggle != null)
                {
                    // Set state based on _levelColorIndices
                    toggle.isOn = _levelColorIndices.Contains(colorIndex);

                    toggle.onValueChanged.AddListener((bool isOn) =>
                    {
                        if (isOn)
                        {
                            if (!_levelColorIndices.Contains(colorIndex))
                                _levelColorIndices.Add(colorIndex);
                        }
                        else
                        {
                            _levelColorIndices.Remove(colorIndex);
                        }
                    });
                }

                // Set color indicator if available (using ColorType)
                Image colorImage = toggleObj.transform.GetChild(0).GetComponent<Image>();
                if (colorImage != null)
                {
                    ColorType colorType = colorLibrary.GetColorTypeByIndex(colorIndex);
                    colorImage.color = colorLibrary.GetUnityColor(colorType);
                }
            }
        }

        /*void UpdateSnakes()
        {
            List<SnakeRuntimeData> snakes,
                List<int> levelColors,
            int[] thresholds,
                out List<int> usedColorOrder,
                SnakeGridManager gridManager = null,
            int seed = -1)
            {
                usedColorOrder = new List<int>();

                if (snakes == null || snakes.Count == 0)
                    return;

                if (levelColors == null || levelColors.Count < 2)
                {
                    Debug.LogError("LevelColorIndices must have at least 2 colors!");
                    return;
                }

                int totalSnakes = snakes.Count;

                // Step 1: Compute layers using SnakeGroup-based system
                if (gridManager != null)
                {
                    gridManager.ComputeSnakeLayers();
                }

        }*/
        private void OnAutoAssignColorsClicked()
        {
            if (_gridManager == null)
            {
                UpdateStatus("Error: GridManager not found!", Color.red);
                return;
            }

            if (_gridManager.ColorLibrary == null)
            {
                UpdateStatus("Error: SnakeColorLibrary not assigned!", Color.red);
                return;
            }

            // Validate designer-selected toggles
            if ( _levelColorIndices.Count < 2)
            {
                UpdateStatus("Error: Must select at least 2 colors for auto assignment!", Color.red);
                return;
            }
           
            _gridManager.ComputeSnakeLayers(() => OnSnakeLayeringDone());

          
        }

        void OnSnakeLayeringDone()
        {
              // Ensure layers list exists
            var snakesSorted = _gridManager.SnakesSortedByLayer;
            if (snakesSorted == null || snakesSorted.Count == 0)
            {
                UpdateStatus("No snakes found to assign colors!", Color.yellow);
                return;
            }

            // Convert toggle indexes -> ColorType using library mapping
            var selectedTypes = new List<ColorType>();
            foreach (var id in _levelColorIndices)
                selectedTypes.Add(_gridManager.ColorLibrary.GetColorTypeByIndex(id));

            // 1) Assign snake colors using Bus-Mania style allocator
            var snakeResult = SnakeProportionAllocator.AssignSnakeColorsBusManiaStyle(
                snakesSorted,
                selectedTypes,
                _gridManager.ColorLibrary,
                gridManager: _gridManager, // Pass gridManager so allocator can update runtime data
                seed: -1
            );

            // 2) Debug: Log color assignments before RefreshSnakeVisuals
            Debug.Log($"[SnakeLevelEditorUI] Before RefreshSnakeVisuals - Checking color assignments:");
            foreach (var snakeGroup in snakesSorted.Take(20)) // First 20 for debug
            {
                var runtimeData = _gridManager.GetAllSnakes().FirstOrDefault(s => s.snakeId == snakeGroup.SnakeId);
                int runtimeColorIndex = runtimeData != null ? runtimeData.colorIndex : -1;
                int groupColorIndex = snakeGroup.ColorIndex;
                string match = (runtimeColorIndex == groupColorIndex) ? "✓" : "✗";
                Debug.Log($"  Snake {snakeGroup.SnakeId}: Runtime={runtimeColorIndex}, SnakeGroup={groupColorIndex} {match}");
            }

            // 3) Apply visuals (material/color) after setting snakeGroup.colorId and runtime data
            _gridManager.RefreshSnakeVisuals();

            // 4) Build target counts per color (snakes per color)
            var snakesPerColor = new Dictionary<ColorType, int>();
            foreach (var s in _gridManager.GetAllSnakes())
            {
                // Convert colorIndex to ColorType using library
                if (s.colorIndex >= 0 && _gridManager.ColorLibrary != null)
                {
                    ColorType colorType = _gridManager.ColorLibrary.GetColorTypeByIndex(s.colorIndex);
                    if (!snakesPerColor.ContainsKey(colorType))
                        snakesPerColor[colorType] = 0;
                    snakesPerColor[colorType]++;
                }
            }

            // 5) Generate hole positions only (without colors)
            if (_holesEditor != null)
            {
                _holesEditor.GenerateHolePositionsOnly(snakesSorted.Count);
            }

            // 6) Generate hole color indices using Bus Mania passenger color logic
            var holeBoundaries = _gridManager.ColorLibrary.holeProportionBoundaries;
            int baseColorCount = _gridManager.ColorLibrary.baseColorCount;
            var rng = new System.Random(-1); // Use same seed as snake assignment for determinism

            var holeColorIndices = SnakeProportionAllocator.GenerateHoleColorIndexListBusManiaStyle(
                snakesSortedByLayer: snakesSorted,
                passengerBoundaries: holeBoundaries,
                baseColorCount: baseColorCount,
                library: _gridManager.ColorLibrary,
                usedColorOrder: snakeResult.usedColorOrder,
                rng: rng
            );

            // 7) Apply colors to holes
            if (_holesEditor != null && holeColorIndices.Count > 0)
            {
                _holesEditor.ApplyColorIndicesInOrder(holeColorIndices);
            }

            // 8) Debug: Log first 20 snakes and holes
            Debug.Log($"[SnakeLevelEditorUI] After Auto Assign - First 20 Snakes:");
            foreach (var snakeGroup in snakesSorted.Take(20))
            {
                var runtimeData = _gridManager.GetAllSnakes().FirstOrDefault(s => s.snakeId == snakeGroup.SnakeId);
                int runtimeColorIndex = runtimeData != null ? runtimeData.colorIndex : -1;
                ColorType colorType = runtimeColorIndex >= 0 ? _gridManager.ColorLibrary.GetColorTypeByIndex(runtimeColorIndex) : (ColorType)(-1);
                Debug.Log($"  Snake {snakeGroup.SnakeId}: layerId={snakeGroup.layerId}, colorIndex={runtimeColorIndex}, colorType={colorType}");
            }

            if (_holesEditor != null && _holesEditor.Holes.Count > 0)
            {
                Debug.Log($"[SnakeLevelEditorUI] After Auto Assign - First 20 Holes:");
                for (int i = 0; i < Mathf.Min(20, _holesEditor.Holes.Count); i++)
                {
                    var hole = _holesEditor.Holes[i];
                    ColorType colorType = hole.colorIndex >= 0 ? _gridManager.ColorLibrary.GetColorTypeByIndex(hole.colorIndex) : (ColorType)(-1);
                    Debug.Log($"  Hole {i}: row={hole.row}, col={hole.column}, colorIndex={hole.colorIndex}, colorType={colorType}");
                }
            }

            // Assert holes count equals snakes count
            if (_holesEditor != null)
            {
                int holesCount = _holesEditor.Holes.Count;
                int snakesCount = snakesSorted.Count;
                if (holesCount != snakesCount)
                {
                    Debug.LogError($"[SnakeLevelEditorUI] Mismatch: holes={holesCount}, snakes={snakesCount}");
                }
                else
                {
                    Debug.Log($"[SnakeLevelEditorUI] ✓ Holes count ({holesCount}) matches snakes count ({snakesCount})");
                }
            }

            // Debug summary
            string summary = "Auto Assigned Snakes: ";
            foreach (var kv in snakeResult.counts.OrderBy(k => k.Key))
                summary += $"{kv.Key}={kv.Value}, ";
            Debug.Log(summary);

            UpdateStatus($"Auto-assigned colors to {snakesSorted.Count} snakes and {_holesEditor.Holes.Count} holes!", Color.green);
            UpdateHoleValidation(showPanel: false);
        }

        /*private void OnAutoAssignColorsClicked()
        {
            if (_gridManager == null)
            {
                UpdateStatus("Error: GridManager not found!", Color.red);
                return;
            }

            // Validate level colors
            if (_levelColorIndices.Count < 2)
            {
                UpdateStatus("Error: Must select at least 2 colors for auto assignment!", Color.red);
                return;
            }

            // Get all snakes
            var snakes = _gridManager.GetAllSnakes();
            if (snakes == null || snakes.Count == 0)
            {
                UpdateStatus("No snakes found to assign colors!", Color.yellow);
                return;
            }

            // Run snake auto color assignment
            List<int> usedColorOrder;
            SnakeAutoColorAssigner.AssignSnakeColors(
                snakes,
                _levelColorIndices,
                _snakeThresholds,
                out usedColorOrder,
                gridManager: _gridManager,
                seed: -1);

            // Update snake visuals
            _gridManager.RefreshSnakeVisuals();

            // Count snakes per color index
            Dictionary<int, int> snakesPerColor = new Dictionary<int, int>();
            foreach (var snake in snakes)
            {
                if (!snakesPerColor.ContainsKey(snake.colorIndex))
                    snakesPerColor[snake.colorIndex] = 0;
                snakesPerColor[snake.colorIndex]++;
            }

            // Run hole auto color assignment
            List<HoleData> generatedHoles = HoleAutoColorAssigner.BuildHoles(
                snakes.Count,
                snakesPerColor,
                usedColorOrder,
                _holeThresholds,
                seed: -1);

            // Set holes
            if (_holesEditor != null)
            {
                _holesEditor.SetHoles(generatedHoles);
            }

            UpdateStatus($"Auto-assigned colors to {snakes.Count} snakes and {generatedHoles.Count} holes!", Color.green);
            UpdateHoleValidation(showPanel: false);
        }*/

        #endregion
    }
}

