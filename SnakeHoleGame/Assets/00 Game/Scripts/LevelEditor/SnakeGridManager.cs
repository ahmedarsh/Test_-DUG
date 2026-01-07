using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SnakeHole
{
    /// <summary>
    /// Runtime 3D grid manager for Snake Hole level editor
    /// Redesigned for drag-to-draw snake creation
    /// </summary>
    public class SnakeGridManager : MonoBehaviour
    {
        #region Serialize properties

        [Header("Grid Settings")]
        [SerializeField] private int _rows = 10;
        [SerializeField] private int _cols = 10;
        [SerializeField] private float _cellSize = 1f;
        [SerializeField] private float _gap = 0.1f;
        [SerializeField] private int _minGridSize = 2;
        [SerializeField] private int _maxGridSize = 40;

        [Header("Prefabs")]
        [SerializeField] private GameObject _cellPrefab;
        [SerializeField] private GameObject _headPrefab;
        [SerializeField] private GameObject _bodyPrefab;
        [SerializeField] private GameObject _tailPrefab;
        [SerializeField] private GameObject _wallPrefab;

        [Header("References")]
        [SerializeField] private Transform _gridRoot;
        [SerializeField] private Transform _placementsRoot;
        [SerializeField] private Transform _snakesRoot; // Parent for snake groups
        [SerializeField] private Camera _editorCamera;
        [SerializeField] private LayerMask _cellLayerMask = -1;
        [SerializeField] private HolesEditorController _holesEditor;
        [SerializeField] private BackgroundImageController _backgroundController;

        [Header("Color Library")]
        [SerializeField] private SnakeColorLibrary _colorLibrary;

        [Header("Visual Feedback")]
        [SerializeField] private LineRenderer _dragLineRenderer;
        [SerializeField] private Color _gapHighlightColor = Color.red;
        [SerializeField] private Color _dragPreviewColor = Color.cyan;

        [Header("Snake Rotation")]
        [SerializeField] private float _snakeYawOffsetDegrees = 0f; // If mesh faces +X instead of +Z, set to +/-90

        #endregion

        #region Private properties

        private SnakeGridCell[,] _cells;
        private PlacementKind _selectedTool = PlacementKind.None;
        private int _selectedColorIndex = 0; // Index in ColorLibrary (maps to ColorType)
        
        // Snake drawing state
        private bool _isDrawingSnake = false;
        private List<SnakeGridCell> _currentSnakePath = new List<SnakeGridCell>();
        private int _nextSnakeId = 0;
        private Dictionary<int, SnakeRuntimeData> _snakes = new Dictionary<int, SnakeRuntimeData>();
        
        // Gap fill mode
        private bool _isGapFillMode = false;
        private List<SnakeGridCell> _gapCells = new List<SnakeGridCell>();
        private SnakeGridCell _lastHoveredCell;

        // Layer computation
        private List<SnakeGroup> _snakesSortedByLayer = new List<SnakeGroup>();

        #endregion

        #region Public properties

        public int Rows => _rows;
        public int Cols => _cols;
        public float CellSize => _cellSize;
        public float Gap => _gap;
        public Transform GridRoot => _gridRoot;
        public SnakeColorLibrary ColorLibrary => _colorLibrary;
        public bool IsGapFillMode => _isGapFillMode;
        public int SelectedColorIndex => _selectedColorIndex;
        [System.Obsolete("Use SelectedColorIndex instead")]
        public int SelectedColorId => _selectedColorIndex;
        public BackgroundImageController BgController => _backgroundController;
        public List<SnakeGroup> SnakesSortedByLayer => _snakesSortedByLayer;

        #endregion

        #region Unity messages

        private void Start()
        {
            if (_editorCamera == null)
                _editorCamera = Camera.main;

            if (_gridRoot == null)
            {
                GameObject gridRootObj = new GameObject("GridRoot");
                _gridRoot = gridRootObj.transform;
            }

            if (_placementsRoot == null)
            {
                GameObject placementsRootObj = new GameObject("PlacementsRoot");
                _placementsRoot = placementsRootObj.transform;
            }

            if (_snakesRoot == null)
            {
                GameObject snakesRootObj = new GameObject("SnakesRoot");
                _snakesRoot = snakesRootObj.transform;
            }

            // Create line renderer for drag preview if not assigned
            if (_dragLineRenderer == null)
            {
                GameObject lineObj = new GameObject("DragLineRenderer");
                _dragLineRenderer = lineObj.AddComponent<LineRenderer>();
                _dragLineRenderer.material = new Material(Shader.Find("Sprites/Default"));
                _dragLineRenderer.startWidth = 0.1f;
                _dragLineRenderer.endWidth = 0.1f;
                _dragLineRenderer.useWorldSpace = true;
                _dragLineRenderer.enabled = false;
            }

            GenerateGrid();
            UpdateCamera();
        }

        private void Update()
        {
            HandleInput();
            UpdateDragPreview();
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Selects a placement tool
        /// </summary>
        public void SelectTool(PlacementKind kind, int colorIndex = -1)
        {
            // Cancel any ongoing snake drawing
            CancelSnakeDrawing();

            _selectedTool = kind;
            if (colorIndex >= 0)
            {
                _selectedColorIndex = colorIndex;
            }
        }

        /// <summary>
        /// Selects color index for placement (maps to ColorType)
        /// </summary>
        public void SelectColor(int colorIndex)
        {
            _selectedColorIndex = colorIndex;
        }

        /// <summary>
        /// Clears all placements
        /// </summary>
        public void ClearAll()
        {
            CancelSnakeDrawing();
            
            for (int row = 0; row < _rows; row++)
            {
                for (int col = 0; col < _cols; col++)
                {
                    if (_cells[row, col] != null)
                    {
                        _cells[row, col].Clear();
                    }
                }
            }
            
            // Clear all snake parent groups
            if (_snakesRoot != null)
            {
                foreach (Transform child in _snakesRoot)
                {
                    Destroy(child.gameObject);
                }
            }
            
            _snakes.Clear();
            _nextSnakeId = 0;
        }

        /// <summary>
        /// Saves level to JSON with new snake entity format and holes
        /// [DEPRECATED] Use SaveLevelEditorAndGameplay instead
        /// </summary>
        [System.Obsolete("Use SaveLevelEditorAndGameplay instead")]
        public void SaveLevel(string levelName, List<int> levelColorIndices = null, bool autoColorMode = false, int[] snakeThresholds = null, int[] holeThresholds = null)
        {
            SnakeHoleLevelData levelData = BuildLevelData();

            // Include holes if holes editor is available
            if (_holesEditor != null)
            {
                levelData.holes = _holesEditor.GetHoles();
                levelData.holeThresholds = holeThresholds != null ? holeThresholds : _holesEditor.HoleThresholds;
                levelData.snakeThresholds = snakeThresholds != null ? snakeThresholds : _holesEditor.SnakeThresholds;
            }

            // Include auto color mode settings
            if (levelColorIndices != null)
            {
                levelData.levelColorIndices = new List<int>(levelColorIndices);
            }
            levelData.autoColorMode = autoColorMode;

            // Include background image index
            if (_backgroundController != null)
            {
                levelData.backgroundImageIndex = _backgroundController.CurrentBackgroundIndex;
            }

            string json = JsonUtility.ToJson(levelData, true);
            string path = GetSavePath(levelName);
            
            // Ensure directory exists
            string directory = Path.GetDirectoryName(path);
            if (!Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(path, json);
            Debug.Log($"Level saved to: {path}");
        }

        /// <summary>
        /// Builds editor level data from current runtime/editor scene state
        /// </summary>
        public SnakeHoleLevelDataEditor BuildEditorLevelData(List<int> levelColorIndices = null, bool autoColorMode = false, int[] snakeThresholds = null, int[] holeThresholds = null)
        {
            var editorData = new SnakeHoleLevelDataEditor
            {
                rows = _rows,
                cols = _cols,
                cellSize = _cellSize,
                gap = _gap,
                snakes = new List<SnakeDataEditor>(),
                walls = new List<WallData>(),
                holes = new List<HoleDataEditor>()
            };

            // Export snakes
            foreach (var snake in _snakes.Values)
            {
                editorData.snakes.Add(new SnakeDataEditor
                {
                    snakeId = snake.snakeId,
                    colorIndex = snake.colorIndex,
                    colorId = snake.colorIndex, // Sync for backward compatibility
                    cells = new List<GridPos>(snake.cells)
                });
            }

            // Export walls
            for (int row = 0; row < _rows; row++)
            {
                for (int col = 0; col < _cols; col++)
                {
                    var cell = _cells[row, col];
                    if (cell != null && cell.IsWall)
                    {
                        editorData.walls.Add(new WallData { row = row, col = col });
                    }
                }
            }

            // Include holes if holes editor is available
            if (_holesEditor != null)
            {
                var holes = _holesEditor.GetHoles();
                foreach (var hole in holes)
                {
                    editorData.holes.Add(new HoleDataEditor
                    {
                        column = hole.column,
                        row = hole.row,
                        colorIndex = hole.colorIndex,
                        colorId = hole.colorIndex // Sync for backward compatibility
                    });
                }
                editorData.holeThresholds = holeThresholds != null ? holeThresholds : _holesEditor.HoleThresholds;
                editorData.snakeThresholds = snakeThresholds != null ? snakeThresholds : _holesEditor.SnakeThresholds;
            }

            // Include auto color mode settings
            if (levelColorIndices != null)
            {
                editorData.levelColorIndices = new List<int>(levelColorIndices);
            }
            editorData.autoColorMode = autoColorMode;

            // Include background image index
            if (_backgroundController != null)
            {
                editorData.backgroundImageIndex = _backgroundController.CurrentBackgroundIndex;
            }

            return editorData;
        }

        /// <summary>
        /// Saves level to both editor and gameplay JSON files
        /// Editor JSON: StreamingAssets/LevelEditor/<LevelName>.json (full data)
        /// Gameplay JSON: StreamingAssets/gameplay/<LevelName>.json (V2 minimal)
        /// </summary>
        public void SaveLevelEditorAndGameplay(string levelName, List<int> levelColorIndices = null, bool autoColorMode = false, int[] snakeThresholds = null, int[] holeThresholds = null)
        {
            // Build editor data from current state
            var editorData = BuildEditorLevelData(levelColorIndices, autoColorMode, snakeThresholds, holeThresholds);

            // Convert to gameplay data (V2 minimal)
            var gameplayData = SnakeLevelDataConverter.ToGameplay(editorData);

            // Serialize both
            string jsonEditor = JsonUtility.ToJson(editorData, true);
            string jsonGameplay = JsonUtility.ToJson(gameplayData, true);
            
         
            string compressedJSONGP = jsonGameplay.Replace(" ", "").Replace("\n", "").Replace("\r", "");

            // Create directories
            string editorDir = Path.Combine(Application.streamingAssetsPath, "LevelEditor");
            string gameplayDir = Path.Combine(Application.streamingAssetsPath, "gameplay");
            Directory.CreateDirectory(editorDir);
            Directory.CreateDirectory(gameplayDir);

            // Write files
            string editorPath = Path.Combine(editorDir, levelName + ".json");
            string gameplayPath = Path.Combine(gameplayDir, levelName + ".json");

            File.WriteAllText(editorPath, jsonEditor);
            File.WriteAllText(gameplayPath, compressedJSONGP);

            Debug.Log($"Editor level saved to: {editorPath}");
            Debug.Log($"Gameplay level saved to: {gameplayPath}");
        }

        /// <summary>
        /// Loads editor level from StreamingAssets/LevelEditor/<LevelName>.json
        /// </summary>
        public SnakeHoleLevelDataEditor LoadEditorLevel(string levelName)
        {
            string editorDir = Path.Combine(Application.streamingAssetsPath, "LevelEditor");
            string path = Path.Combine(editorDir, levelName + ".json");

            if (!File.Exists(path))
            {
                Debug.LogError($"Editor level file not found: {path}");
                return null;
            }

            string json = File.ReadAllText(path);
            SnakeHoleLevelDataEditor levelData = JsonUtility.FromJson<SnakeHoleLevelDataEditor>(json);

            // Handle backward compatibility: if loaded data has legacy fields, sync them
            foreach (var snake in levelData.snakes)
            {
                if (snake.colorIndex < 0 && snake.colorId >= 0)
                    snake.colorIndex = snake.colorId;
                else if (snake.colorIndex >= 0)
                    snake.colorId = snake.colorIndex;
            }

            foreach (var hole in levelData.holes)
            {
                if (hole.colorIndex < 0 && hole.colorId >= 0)
                    hole.colorIndex = hole.colorId;
                else if (hole.colorIndex >= 0)
                    hole.colorId = hole.colorIndex;
            }

            if (levelData.levelColorIndices == null || levelData.levelColorIndices.Count == 0)
            {
                if (levelData.levelColorIds != null && levelData.levelColorIds.Count > 0)
                {
                    levelData.levelColorIndices = new List<int>(levelData.levelColorIds);
                }
            }

            return levelData;
        }

        /// <summary>
        /// Applies editor level data to the scene (rebuilds grid, creates snakes, walls, holes, etc.)
        /// </summary>
        public void ApplyEditorLevelData(SnakeHoleLevelDataEditor levelData)
        {
            if (levelData == null)
            {
                Debug.LogError("[SnakeGridManager] ApplyEditorLevelData: levelData is null");
                return;
            }

            // Update grid size if needed
            if (levelData.rows != _rows || levelData.cols != _cols)
            {
                _rows = levelData.rows;
                _cols = levelData.cols;
                GenerateGrid();
            }

            // Clear existing placements
            ClearAll();

            // Load snakes
            foreach (var snakeData in levelData.snakes)
            {
                // Convert SnakeDataEditor to SnakeData for CreateSnakeFromData
                SnakeData legacySnakeData = new SnakeData
                {
                    snakeId = snakeData.snakeId,
                    colorIndex = snakeData.colorIndex,
                    colorId = snakeData.colorId,
                    cells = new List<GridPos>(snakeData.cells)
                };
                CreateSnakeFromData(legacySnakeData);
            }

            // Load walls
            foreach (var wallData in levelData.walls)
            {
                SnakeGridCell cell = GetCell(wallData.row, wallData.col);
                if (cell != null)
                {
                    PlaceWallAtCell(cell);
                }
            }

            // Load holes if holes editor is available
            if (_holesEditor != null && levelData.holes != null)
            {
                // Convert HoleDataEditor to HoleData for SetHoles
                List<HoleData> legacyHoles = new List<HoleData>();
                foreach (var hole in levelData.holes)
                {
                    legacyHoles.Add(new HoleData
                    {
                        column = hole.column,
                        row = hole.row,
                        colorIndex = hole.colorIndex,
                        colorId = hole.colorId
                    });
                }
                _holesEditor.SetHoles(legacyHoles);
            }

            // Load background image
            if (_backgroundController != null && _colorLibrary != null)
            {
                if (levelData.backgroundImageIndex >= 0 && 
                    levelData.backgroundImageIndex < _colorLibrary.BackgroundImages.Count)
                {
                    var backgroundPrefab = _colorLibrary.BackgroundImages[levelData.backgroundImageIndex];
                    if (backgroundPrefab != null)
                    {
                        _backgroundController.LoadBackground(backgroundPrefab, levelData.backgroundImageIndex);
                    }
                }
                else
                {
                    // Clear background if index is invalid
                    _backgroundController.ClearBackground();
                }
            }

            // Store loaded editor settings for UI access
            _loadedLevelColorIndices = levelData.levelColorIndices != null 
                ? new List<int>(levelData.levelColorIndices) 
                : new List<int>();
            _loadedAutoColorMode = levelData.autoColorMode;
            _loadedHoleThresholds = levelData.holeThresholds != null 
                ? (int[])levelData.holeThresholds.Clone() 
                : new int[] { 20, 40, 60, 80 };
            _loadedSnakeThresholds = levelData.snakeThresholds != null 
                ? (int[])levelData.snakeThresholds.Clone() 
                : new int[] { 20, 40, 60, 80 };
            _loadedBackgroundImageIndex = levelData.backgroundImageIndex;
        }

        /// <summary>
        /// Loads level from JSON with new snake entity format
        /// [DEPRECATED] Use LoadEditorLevel and ApplyEditorLevelData instead
        /// </summary>
        [System.Obsolete("Use LoadEditorLevel and ApplyEditorLevelData instead")]
        public void LoadLevel(string levelName)
        {
            string path = GetSavePath(levelName);
            if (!File.Exists(path))
            {
                Debug.LogError($"Level file not found: {path}");
                return;
            }

            string json = File.ReadAllText(path);
            SnakeHoleLevelData levelData = JsonUtility.FromJson<SnakeHoleLevelData>(json);

            // Update grid size if needed
            if (levelData.rows != _rows || levelData.cols != _cols)
            {
                _rows = levelData.rows;
                _cols = levelData.cols;
                GenerateGrid();
            }

            // Clear existing placements
            ClearAll();

            // Load snakes
            foreach (var snakeData in levelData.snakes)
            {
                CreateSnakeFromData(snakeData);
            }

            // Load walls
            foreach (var wallData in levelData.walls)
            {
                SnakeGridCell cell = GetCell(wallData.row, wallData.col);
                if (cell != null)
                {
                    PlaceWallAtCell(cell);
                }
            }

            // Load holes if holes editor is available
            if (_holesEditor != null && levelData.holes != null)
            {
                _holesEditor.SetHoles(levelData.holes);
            }

            // Load background image
            if (_backgroundController != null && _colorLibrary != null)
            {
                if (levelData.backgroundImageIndex >= 0 && 
                    levelData.backgroundImageIndex < _colorLibrary.BackgroundImages.Count)
                {
                    var backgroundPrefab = _colorLibrary.BackgroundImages[levelData.backgroundImageIndex];
                    if (backgroundPrefab != null)
                    {
                        _backgroundController.LoadBackground(backgroundPrefab, levelData.backgroundImageIndex);
                    }
                }
                else
                {
                    // Clear background if index is invalid
                    _backgroundController.ClearBackground();
                }
            }

            // Load auto color mode settings (will be accessed by UI)
            // Handle backward compatibility: use levelColorIndices if available, else levelColorIds
            if (levelData.levelColorIndices != null && levelData.levelColorIndices.Count > 0)
            {
                _loadedLevelColorIndices = new List<int>(levelData.levelColorIndices);
            }
            else if (levelData.levelColorIds != null && levelData.levelColorIds.Count > 0)
            {
                // Legacy: convert colorIds to colorIndices
                _loadedLevelColorIndices = new List<int>(levelData.levelColorIds);
            }
            else
            {
                _loadedLevelColorIndices = new List<int>();
            }
            _loadedAutoColorMode = levelData.autoColorMode;
            _loadedSnakeThresholds = levelData.snakeThresholds != null ? levelData.snakeThresholds : new int[] { 20, 40, 60, 80 };
            _loadedHoleThresholds = levelData.holeThresholds != null ? levelData.holeThresholds : new int[] { 20, 40, 60, 80 };

            Debug.Log($"Level loaded from: {path}");
        }

        // Loaded level data (accessed by UI)
        private List<int> _loadedLevelColorIndices = new List<int>();
        private bool _loadedAutoColorMode = false;
        private int[] _loadedSnakeThresholds = new int[] { 20, 40, 60, 80 };
        private int[] _loadedHoleThresholds = new int[] { 20, 40, 60, 80 };
        private int _loadedBackgroundImageIndex = -1;

        public List<int> LoadedLevelColorIndices => _loadedLevelColorIndices;
        public int LoadedBackgroundImageIndex => _loadedBackgroundImageIndex;
        [System.Obsolete("Use LoadedLevelColorIndices instead")]
        public List<int> LoadedLevelColorIds => _loadedLevelColorIndices;
        public bool LoadedAutoColorMode => _loadedAutoColorMode;
        public int[] LoadedSnakeThresholds => _loadedSnakeThresholds;
        public int[] LoadedHoleThresholds => _loadedHoleThresholds;

        /// <summary>
        /// Gets all snake runtime data for external use (e.g., hole generation)
        /// </summary>
        public List<SnakeRuntimeData> GetAllSnakes()
        {
            return new List<SnakeRuntimeData>(_snakes.Values);
        }

        /// <summary>
        /// Sets the color index for a snake in runtime data (single source of truth)
        /// Also updates SnakeGroup if it exists.
        /// Note: SnakeGridCell placements don't need direct updates - they reference SnakeSegment,
        /// which references SnakeGroup, so color flows through SnakeGroup.ApplyColorTint() in RefreshSnakeVisuals().
        /// </summary>
        public void SetSnakeColorIndex(int snakeId, int colorIndex)
        {
            if (!_snakes.ContainsKey(snakeId))
            {
                Debug.LogWarning($"[SnakeGridManager] SetSnakeColorIndex: Snake {snakeId} not found in runtime data");
                return;
            }

            // Update runtime data (single source of truth)
            _snakes[snakeId].colorIndex = colorIndex;

            // Update SnakeGroup if it exists
            if (_snakesRoot != null)
            {
                string parentName = $"Snake_{snakeId}";
                Transform snakeParent = _snakesRoot.Find(parentName);
                if (snakeParent != null)
                {
                    SnakeGroup snakeGroup = snakeParent.GetComponent<SnakeGroup>();
                    if (snakeGroup != null)
                    {
                        // Update SnakeGroup colorIndex (but don't call Init here - that's done in RefreshSnakeVisuals)
                        snakeGroup.ColorIndex = colorIndex;
                    }
                }
            }

            // Note: SnakeGridCell placements are updated indirectly:
            // - Cells store SnakeSegment references
            // - Segments reference SnakeGroup
            // - Color is applied via SnakeGroup.ApplyColorTint() in RefreshSnakeVisuals()
            // So no direct cell updates needed here.
        }

        /// <summary>
        /// Refreshes snake visuals after color assignment (updates renderer colors)
        /// Safeguard: Does NOT overwrite valid SnakeGroup.ColorIndex with -1 from runtime data
        /// </summary>
        public void RefreshSnakeVisuals()
        {
            if (_snakesRoot == null || _colorLibrary == null)
                return;

            Debug.Log($"[SnakeGridManager] RefreshSnakeVisuals: Updating visuals for {_snakes.Count} snakes");

            foreach (var snake in _snakes.Values)
            {
                string parentName = $"Snake_{snake.snakeId}";
                Transform snakeParent = _snakesRoot.Find(parentName);
                if (snakeParent != null)
                {
                    SnakeGroup snakeGroup = snakeParent.GetComponent<SnakeGroup>();
                    if (snakeGroup != null)
                    {
                        // Compute head direction for this snake
                        SnakeDirection headDirection = GetSnakeHeadDirection(snake.snakeId);
                        
                        // Safeguard: If runtime data has -1 but SnakeGroup has a valid color, use SnakeGroup's color
                        int colorIndexToUse = snake.colorIndex;
                        if (colorIndexToUse < 0 && snakeGroup.ColorIndex >= 0)
                        {
                            // Runtime data is -1 but SnakeGroup has valid color - update runtime data to match
                            Debug.LogWarning($"[SnakeGridManager] Snake {snake.snakeId}: Runtime colorIndex is -1 but SnakeGroup has {snakeGroup.ColorIndex}. Updating runtime data.");
                            snake.colorIndex = snakeGroup.ColorIndex;
                            colorIndexToUse = snakeGroup.ColorIndex;
                        }
                        else if (colorIndexToUse >= 0 && snakeGroup.ColorIndex != colorIndexToUse)
                        {
                            // Runtime data has valid color but SnakeGroup doesn't match - update SnakeGroup
                            snakeGroup.ColorIndex = colorIndexToUse;
                        }

                        // Only proceed if we have a valid color
                        if (colorIndexToUse >= 0)
                        {
                            // Update colorIndex and direction in SnakeGroup
                            snakeGroup.Init(snake.snakeId, colorIndexToUse, headDirection);
                            
                            // Apply color tint using ColorType
                            ColorType colorType = _colorLibrary.GetColorTypeByIndex(colorIndexToUse);
                            Color color = _colorLibrary.GetUnityColor(colorType);
                            snakeGroup.ApplyColorTint(color);
                        }
                        else
                        {
                            Debug.LogWarning($"[SnakeGridManager] Snake {snake.snakeId}: Cannot refresh visuals - colorIndex is -1 (unassigned)");
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Validates all snakes
        /// </summary>
        public bool ValidateSnakes(out string errorMessage)
        {
            errorMessage = "";

            foreach (var snake in _snakes.Values)
            {
                // 2-cell snakes (head+tail) are valid, so check for at least 2 cells
                if (snake.cells.Count < 2)
                {
                    ColorType colorType = _colorLibrary != null ? _colorLibrary.GetColorTypeByIndex(snake.colorIndex) : (ColorType)snake.colorIndex;
                    errorMessage = $"Snake {snake.snakeId} (color {colorType}, index {snake.colorIndex}) has less than 2 cells";
                    return false;
                }

                // Check each color has exactly 1 snake (or adjust as needed)
                int snakeCount = _snakes.Values.Count(s => s.colorIndex == snake.colorIndex);
                if (snakeCount > 1)
                {
                    ColorType colorType = _colorLibrary != null ? _colorLibrary.GetColorTypeByIndex(snake.colorIndex) : (ColorType)snake.colorIndex;
                    errorMessage = $"Color {colorType} (index {snake.colorIndex}) has {snakeCount} snakes (expected 1)";
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Rebuilds the grid to new dimensions
        /// Clears all existing placements and creates new grid
        /// </summary>
        public bool RebuildGrid(int newRows, int newCols, bool confirmIfContentExists = true)
        {
            // Validate dimensions
            newRows = Mathf.Clamp(newRows, _minGridSize, _maxGridSize);
            newCols = Mathf.Clamp(newCols, _minGridSize, _maxGridSize);

            if (newRows == _rows && newCols == _cols)
            {
                Debug.Log("Grid size unchanged, no rebuild needed.");
                return false;
            }

            // Check if there's existing content
            bool hasContent = _snakes.Count > 0 || HasWalls();
            if (hasContent && confirmIfContentExists)
            {
                // Return false to indicate confirmation needed
                // UI should show confirmation dialog and call RebuildGrid with confirmIfContentExists = false
                return false;
            }

            // Cancel any ongoing snake drawing
            CancelSnakeDrawing();

            // Clear all placements
            ClearAll();

            // Update dimensions
            _rows = newRows;
            _cols = newCols;

            // Regenerate grid
            GenerateGrid();

            Debug.Log($"Grid rebuilt to {_rows}x{_cols}");
            return true;
        }

        /// <summary>
        /// Checks if grid has any walls placed
        /// </summary>
        private bool HasWalls()
        {
            for (int row = 0; row < _rows; row++)
            {
                for (int col = 0; col < _cols; col++)
                {
                    if (_cells != null && _cells[row, col] != null && _cells[row, col].IsWall)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        #endregion

        #region Private methods - Grid generation

        private void GenerateGrid()
        {
            // Clear existing grid
            if (_cells != null)
            {
                for (int row = 0; row < _cells.GetLength(0); row++)
                {
                    for (int col = 0; col < _cells.GetLength(1); col++)
                    {
                        if (_cells[row, col] != null)
                        {
                            Destroy(_cells[row, col].gameObject);
                        }
                    }
                }
            }

            _cells = new SnakeGridCell[_rows, _cols];

            float totalWidth = _cols * _cellSize + (_cols - 1) * _gap;
            float totalHeight = _rows * _cellSize + (_rows - 1) * _gap;
            Vector3 startPos = new Vector3(-totalWidth / 2f + _cellSize / 2f, 0, -totalHeight / 2f + _cellSize / 2f);

            for (int row = 0; row < _rows; row++)
            {
                for (int col = 0; col < _cols; col++)
                {
                    Vector3 cellPos = startPos + new Vector3(
                        col * (_cellSize + _gap),
                        0,
                        row * (_cellSize + _gap)
                    );

                    GameObject cellObj = Instantiate(_cellPrefab, _gridRoot);
                    cellObj.transform.position = cellPos;
                    cellObj.name = $"Cell_{row}_{col}";

                    SnakeGridCell cell = cellObj.GetComponent<SnakeGridCell>();
                    if (cell == null)
                    {
                        cell = cellObj.AddComponent<SnakeGridCell>();
                    }

                    cell.Initialize(row, col, this);
                    _cells[row, col] = cell;
                }
            }

            UpdateCamera();
        }

        #endregion

        #region Private methods - Input handling

        private void HandleInput()
        {
            // Ignore if clicking over UI
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            {
                if (Input.GetMouseButtonUp(0))
                {
                    // Cancel drawing if mouse released over UI
                    if (_isDrawingSnake)
                    {
                        CancelSnakeDrawing();
                    }
                }
                return;
            }

            if (_selectedTool == PlacementKind.Snake)
            {
                HandleSnakeToolInput();
            }
            else if (_selectedTool == PlacementKind.Wall)
            {
                HandleWallToolInput();
            }
            else if (_selectedTool == PlacementKind.Eraser)
            {
                HandleEraserToolInput();
            }
        }

        private void HandleSnakeToolInput()
        {
            Ray ray = _editorCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            SnakeGridCell hoveredCell = null;

            if (Physics.Raycast(ray, out hit, Mathf.Infinity, _cellLayerMask))
            {
                hoveredCell = hit.collider.GetComponent<SnakeGridCell>();
            }

            if (Input.GetMouseButtonDown(0))
            {
                if (hoveredCell != null)
                {
                    StartSnakeDrawing(hoveredCell);
                }
            }
            else if (Input.GetMouseButton(0) && _isDrawingSnake)
            {
                if (hoveredCell != null && hoveredCell != _lastHoveredCell)
                {
                    TryAddCellToSnakePath(hoveredCell);
                }
            }
            else if (Input.GetMouseButtonUp(0))
            {
                if (_isDrawingSnake)
                {
                    FinalizeSnakeDrawing();
                }
            }

            _lastHoveredCell = hoveredCell;
        }

        private void HandleWallToolInput()
        {
            if (Input.GetMouseButtonDown(0))
            {
                Ray ray = _editorCamera.ScreenPointToRay(Input.mousePosition);
                RaycastHit hit;

                if (Physics.Raycast(ray, out hit, Mathf.Infinity, _cellLayerMask))
                {
                    SnakeGridCell cell = hit.collider.GetComponent<SnakeGridCell>();
                    if (cell != null && !cell.IsWall)
                    {
                        PlaceWallAtCell(cell);
                    }
                }
            }
        }

        private void HandleEraserToolInput()
        {
            if (Input.GetMouseButtonDown(0))
            {
                Ray ray = _editorCamera.ScreenPointToRay(Input.mousePosition);
                RaycastHit hit;

                if (Physics.Raycast(ray, out hit, Mathf.Infinity, _cellLayerMask))
                {
                    SnakeGridCell cell = hit.collider.GetComponent<SnakeGridCell>();
                    if (cell != null)
                    {
                        EraseCell(cell);
                    }
                }
            }
        }

        #endregion

        #region Private methods - Snake drawing

        private void StartSnakeDrawing(SnakeGridCell startCell)
        {
            // Check if cell is valid to start
            if (startCell.IsWall)
            {
                ShowErrorMessage("Cannot start snake on a wall!");
                return;
            }

            if (startCell.HasSnake)
            {
                ShowErrorMessage("Cannot start snake on another snake!");
                return;
            }

            _isDrawingSnake = true;
            _currentSnakePath.Clear();
            _currentSnakePath.Add(startCell);
            _isGapFillMode = false;
            _gapCells.Clear();
            
            startCell.SetHighlight(true, _dragPreviewColor);
        }

        private void TryAddCellToSnakePath(SnakeGridCell newCell)
        {
            if (newCell == null) return;

            // Check if cell is valid
            if (newCell.IsWall)
            {
                ShowErrorMessage("Snake cannot pass through walls!");
                EnterGapFillMode();
                return;
            }

            if (newCell.HasSnake && !_currentSnakePath.Contains(newCell))
            {
                ShowErrorMessage("Snake cannot pass through another snake!");
                EnterGapFillMode();
                return;
            }

            // Check adjacency
            SnakeGridCell lastCell = _currentSnakePath[_currentSnakePath.Count - 1];
            if (!lastCell.IsAdjacentTo(newCell))
            {
                // Gap detected - enter gap fill mode
                ShowErrorMessage("Snake has a gap. Please fill missing cells.");
                EnterGapFillMode();
                return;
            }

            // If we're in gap fill mode, check if this fills a gap
            if (_isGapFillMode)
            {
                if (_gapCells.Contains(newCell))
                {
                    // Filling a gap
                    _gapCells.Remove(newCell);
                    if (_gapCells.Count == 0)
                    {
                        ExitGapFillMode();
                    }
                }
                else
                {
                    // Still a gap
                    return;
                }
            }

            // Add cell to path
            if (!_currentSnakePath.Contains(newCell))
            {
                _currentSnakePath.Add(newCell);
                newCell.SetHighlight(true, _dragPreviewColor);
            }
        }

        private void EnterGapFillMode()
        {
            if (_currentSnakePath.Count < 2) return;

            _isGapFillMode = true;
            _gapCells.Clear();

            // Find gaps between last cell and current hover
            SnakeGridCell lastCell = _currentSnakePath[_currentSnakePath.Count - 1];
            SnakeGridCell targetCell = _lastHoveredCell;

            if (targetCell != null && !lastCell.IsAdjacentTo(targetCell))
            {
                // Calculate cells between last and target
                List<SnakeGridCell> gap = CalculateGapCells(lastCell, targetCell);
                foreach (var gapCell in gap)
                {
                    if (!_currentSnakePath.Contains(gapCell) && !gapCell.IsWall && !gapCell.HasSnake)
                    {
                        _gapCells.Add(gapCell);
                        gapCell.SetHighlight(true, _gapHighlightColor);
                    }
                }
            }
        }

        private void ExitGapFillMode()
        {
            _isGapFillMode = false;
            foreach (var gapCell in _gapCells)
            {
                gapCell.SetHighlight(false);
            }
            _gapCells.Clear();
        }

        private List<SnakeGridCell> CalculateGapCells(SnakeGridCell from, SnakeGridCell to)
        {
            List<SnakeGridCell> gap = new List<SnakeGridCell>();
            
            int rowDiff = to.Row - from.Row;
            int colDiff = to.Col - from.Col;

            // Only handle orthogonal gaps
            if (rowDiff == 0)
            {
                // Horizontal gap
                int step = colDiff > 0 ? 1 : -1;
                for (int col = from.Col + step; col != to.Col; col += step)
                {
                    SnakeGridCell cell = GetCell(from.Row, col);
                    if (cell != null) gap.Add(cell);
                }
            }
            else if (colDiff == 0)
            {
                // Vertical gap
                int step = rowDiff > 0 ? 1 : -1;
                for (int row = from.Row + step; row != to.Row; row += step)
                {
                    SnakeGridCell cell = GetCell(row, from.Col);
                    if (cell != null) gap.Add(cell);
                }
            }

            return gap;
        }

        private void FinalizeSnakeDrawing()
        {
            if (_currentSnakePath.Count < 2)
            {
                // Too short - cancel
                CancelSnakeDrawing();
                ShowErrorMessage("Snake must have at least 2 cells (tail and head)!");
                return;
            }

            if (_isGapFillMode && _gapCells.Count > 0)
            {
                ShowErrorMessage("Please fill all gaps before finalizing!");
                return;
            }

            // Create snake entity
            int snakeId = _nextSnakeId++;
            // Always initialize with -1 (unassigned) for new snakes
            // Manual mode: color will be set after creation if needed
            // Auto mode: color will be assigned by auto assign algorithm
            int initialColorIndex = -1; // Unassigned sentinel
            SnakeRuntimeData snakeData = new SnakeRuntimeData(snakeId, initialColorIndex);

            foreach (var cell in _currentSnakePath)
            {
                snakeData.cells.Add(new GridPos(cell.Row, cell.Col));
            }

            _snakes[snakeId] = snakeData;

            // Compute head forward direction (from second-to-last to last cell)
            SnakeDirection headDirection = SnakeDirection.Right; // Default
            if (snakeData.cells.Count >= 2)
            {
                GridPos head = snakeData.cells[snakeData.cells.Count - 1];
                GridPos beforeHead = snakeData.cells[snakeData.cells.Count - 2];
                int deltaRow = head.row - beforeHead.row;
                int deltaCol = head.col - beforeHead.col;
                Vector2Int vectorDir = new Vector2Int(deltaCol, deltaRow); // Vector2Int uses (x,y) = (col,row)
                headDirection = Vector2IntToSnakeDirection(vectorDir);
            }

            // Build list of GridPos for rotation calculation
            List<GridPos> cells = new List<GridPos>();
            foreach (var c in _currentSnakePath)
            {
                cells.Add(new GridPos(c.Row, c.Col));
            }

            // Place visual prefabs with rotation
            // REVERSED: first cell = Tail, last cell = Head
            for (int i = 0; i < _currentSnakePath.Count; i++)
            {
                SnakeGridCell cell = _currentSnakePath[i];
                PlacementKind segmentKind;

                if (i == 0)
                    segmentKind = PlacementKind.Tail;  // First cell is Tail
                else if (i == _currentSnakePath.Count - 1)
                    segmentKind = PlacementKind.Head;  // Last cell is Head
                else
                    segmentKind = PlacementKind.Body;

                // Compute rotation based on path
                Quaternion rotation = GetSegmentRotation(cells, i, segmentKind);
                // Pass direction only when creating the first segment (to initialize SnakeGroup)
                PlaceSnakeSegmentAtCell(cell, snakeId, segmentKind, initialColorIndex, rotation, i == 0 ? headDirection : SnakeDirection.Right);
            }

            // Clear drawing state
            _currentSnakePath.Clear();
            _isDrawingSnake = false;
            ExitGapFillMode();

            Debug.Log($"Snake {snakeId} (colorIndex {initialColorIndex}, unassigned={initialColorIndex == -1}) created with {snakeData.cells.Count} cells");
        }

        private void CancelSnakeDrawing()
        {
            foreach (var cell in _currentSnakePath)
            {
                cell.SetHighlight(false);
            }
            _currentSnakePath.Clear();
            _isDrawingSnake = false;
            ExitGapFillMode();
        }

        #endregion
        

        /// <summary>
        /// Places a snake segment at a cell with rotation
        /// </summary>
        private void PlaceSnakeSegmentAtCell(SnakeGridCell cell, int snakeId, PlacementKind segmentKind, int colorIndex, Quaternion rotation, SnakeDirection direction = SnakeDirection.Right)
        {
            GameObject prefab = GetPrefabForKind(segmentKind);
            if (prefab == null) return;

            cell.Clear();

            // Get or create snake parent group (pass direction only when provided)
            GameObject snakeParent = GetOrCreateSnakeParent(snakeId, colorIndex, direction);

            // Instantiate segment as child of snake parent
            GameObject instance = Instantiate(prefab, snakeParent.transform);
            instance.transform.position = cell.transform.position;
            instance.transform.rotation = rotation; // Apply rotation

            // Get or add SnakeSegment component and store the relevant cell
            SnakeSegment snakeSegment = instance.GetComponent<SnakeSegment>();
            if (snakeSegment == null)
            {
                snakeSegment = instance.AddComponent<SnakeSegment>();
            }
            snakeSegment.relevantCell = cell;

            // Add segment to SnakeGroup's snakeSegments list
            SnakeGroup snakeGroup = snakeParent.GetComponent<SnakeGroup>();
            if (snakeGroup != null && snakeGroup.snakeSegments != null)
            {
                if (!snakeGroup.snakeSegments.Contains(snakeSegment))
                {
                    snakeGroup.snakeSegments.Add(snakeSegment);
                }
            }

            if (segmentKind == PlacementKind.Body) snakeSegment.segmentType = SegmentType.Body;
            if (segmentKind == PlacementKind.Head) snakeSegment.segmentType = SegmentType.Head;
            if (segmentKind == PlacementKind.Tail) snakeSegment.segmentType = SegmentType.Tail;
            
            snakeSegment.snakeGroup = snakeGroup; // Set snakeGroup reference on SnakeSegment
            
            // Apply color to all renderers in the snake group using ColorType
            // Skip if colorIndex is -1 (unassigned) - will be set by auto assign or RefreshSnakeVisuals
            if (_colorLibrary != null && colorIndex >= 0)
            {
                ColorType colorType = _colorLibrary.GetColorTypeByIndex(colorIndex);
                Color color = _colorLibrary.GetUnityColor(colorType);
                Material material = _colorLibrary.GetMaterial(colorType);
                
                // snakeGroup already retrieved above
                if (snakeGroup != null)
                {
                    snakeGroup.ApplyColorTint(color);
                }
                
                // Apply material if available
                if (material != null)
                {
                    Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
                    foreach (var renderer in renderers)
                    {
                        renderer.material = material;
                    }
                }
                else
                {
                    // Fallback: apply color to individual segment if SnakeGroup not found
                    SnakePlacementPrefab placement = instance.GetComponent<SnakePlacementPrefab>();
                    if (placement != null)
                    {
                        placement.ApplyColor(color);
                    }
                    else
                    {
                        // Direct renderer color application
                       // Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
                        foreach (var renderer in snakeSegment.renderers)
                        {
                            if (renderer.material != null)
                            {
                                renderer.material.color = color;
                            }
                        }
                    }
                }
            }

            cell.PlaceSnakeSegment(snakeId, segmentKind, colorIndex, snakeSegment);
        }

        /// <summary>
        /// Overload for backward compatibility (uses identity rotation)
        /// </summary>
        private void PlaceSnakeSegmentAtCell(SnakeGridCell cell, int snakeId, PlacementKind segmentKind, int colorIndex)
        {
            PlaceSnakeSegmentAtCell(cell, snakeId, segmentKind, colorIndex, Quaternion.identity);
        }

        #region Private methods - Snake rotation helpers

        /// <summary>
        /// Computes world direction vector from one grid position to another
        /// Grid uses row-> +Z, col-> +X
        /// </summary>
        private Vector3 WorldDirFromGrid(GridPos from, GridPos to)
        {
            int dRow = to.row - from.row;
            int dCol = to.col - from.col;

            // Must be adjacent (orthogonal)
            if (Mathf.Abs(dRow) + Mathf.Abs(dCol) != 1)
                return Vector3.forward;

            // Grid uses row-> +Z, col-> +X
            return new Vector3(dCol, 0f, dRow).normalized;
        }

        /// <summary>
        /// Computes rotation quaternion from world direction with optional yaw offset
        /// </summary>
        private Quaternion RotFromWorldDir(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.0001f)
                return Quaternion.identity;

            Quaternion q = Quaternion.LookRotation(dir, Vector3.up);
            if (Mathf.Abs(_snakeYawOffsetDegrees) > 0.001f)
                q = q * Quaternion.Euler(0f, _snakeYawOffsetDegrees, 0f);

            return q;
        }

        /// <summary>
        /// Gets the rotation for a snake segment based on its position in the path
        /// REVERSED: cells[0] = Tail, cells[last] = Head
        /// </summary>
        /*private Quaternion GetSegmentRotation(List<GridPos> cells, int index, PlacementKind kind)
        {
            int last = cells.Count - 1;

            if (cells.Count < 2)
                return Quaternion.identity;

            if (kind == PlacementKind.Head)
            {
                // Head is at cells[last], faces from cells[last-1] -> cells[last] (toward head)
                Vector3 dir = WorldDirFromGrid(cells[last - 1], cells[last]);
                Quaternion baseRot = RotFromWorldDir(dir);
                // Head prefab forward axis is flipped relative to Tail, so apply extra 180° yaw
                return baseRot * Quaternion.Euler(0f, 180f, 0f);
            }

            if (kind == PlacementKind.Tail)
            {
                // Tail is at cells[0], faces from cells[0] -> cells[1] (toward head)
                // No flip needed - tail prefab is already correct
                Vector3 dir = WorldDirFromGrid(cells[0], cells[1]);
                return RotFromWorldDir(dir);
            }

            // Body: Face towards next segment (index -> index+1, toward head)
            int nextIndex = Mathf.Min(index + 1, last);
            Vector3 bodyDir = WorldDirFromGrid(cells[index], cells[nextIndex]);
            Quaternion bodyRot = RotFromWorldDir(bodyDir);
            // Body prefab forward axis is flipped relative to Tail, so apply extra 180° yaw
            return bodyRot * Quaternion.Euler(0f, 180f, 0f);
        }*/
        private Quaternion GetSegmentRotation(List<GridPos> cells, int index, PlacementKind kind)
        {
            int last = cells.Count - 1;

            if (cells == null || cells.Count < 2)
                return Quaternion.identity;

            if (kind == PlacementKind.Head)
            {
                // Head is at cells[last], should face "forward" in the direction of the snake:
                // from previous cell -> head cell
                Vector3 dir = WorldDirFromGrid(cells[last - 1], cells[last]);
                return RotFromWorldDir(dir); // IMPORTANT: no 180 flip
            }

            if (kind == PlacementKind.Tail)
            {
                // Tail is at cells[0], should face towards head:
                // from tail cell -> next cell
                Vector3 dir = WorldDirFromGrid(cells[0], cells[1]);
                return RotFromWorldDir(dir); // tail already correct
            }

            // Body should face towards head (towards the next cell)
            int nextIndex = Mathf.Min(index + 1, last);
            Vector3 bodyDir = WorldDirFromGrid(cells[index], cells[nextIndex]);
            return RotFromWorldDir(bodyDir); // IMPORTANT: no 180 flip
        }

        #endregion

        #region Private methods - Snake parent management

        /// <summary>
        /// Gets or creates a parent GameObject for a snake
        /// </summary>
        private GameObject GetOrCreateSnakeParent(int snakeId, int colorIndex, SnakeDirection direction = SnakeDirection.Right)
        {
            // Check if parent already exists
            string parentName = $"Snake_{snakeId}";
            Transform existingParent = _snakesRoot.Find(parentName);
            if (existingParent != null)
            {
                // Update direction if provided
                SnakeGroup existingGroup = existingParent.GetComponent<SnakeGroup>();
                if (existingGroup != null)
                {
                    existingGroup.Init(snakeId, colorIndex, direction);
                }
                return existingParent.gameObject;
            }

            // Create new parent
            GameObject parent = new GameObject(parentName);
            parent.transform.SetParent(_snakesRoot);

            // Add SnakeGroup component
            SnakeGroup snakeGroup = parent.AddComponent<SnakeGroup>();
            snakeGroup.Init(snakeId, colorIndex, direction);

            return parent;
        }

        private void PlaceWallAtCell(SnakeGridCell cell)
        {
            if (cell.HasSnake)
            {
                // Remove entire snake if placing wall on it
                RemoveSnake(cell.SnakeId);
            }

            cell.Clear();

            GameObject instance = Instantiate(_wallPrefab, _placementsRoot);
            instance.transform.position = cell.transform.position;
            cell.PlaceWall(instance.GetComponent<SnakeSegment>());
        }

        private void EraseCell(SnakeGridCell cell)
        {
            if (cell.HasSnake)
            {
                // Remove entire snake
                RemoveSnake(cell.SnakeId);
            }
            else
            {
                cell.Clear();
            }
        }

        private void RemoveSnake(int snakeId)
        {
            if (!_snakes.ContainsKey(snakeId)) return;

            SnakeRuntimeData snake = _snakes[snakeId];
            foreach (var cellPos in snake.cells)
            {
                SnakeGridCell cell = GetCell(cellPos.row, cellPos.col);
                if (cell != null)
                {
                    cell.Clear();
                }
            }

            // Remove snake parent GameObject (this will destroy all segments and clear the list)
            if (_snakesRoot != null)
            {
                string parentName = $"Snake_{snakeId}";
                Transform snakeParent = _snakesRoot.Find(parentName);
                if (snakeParent != null)
                {
                    // Clear segments list before destroying (optional, but clean)
                    SnakeGroup snakeGroup = snakeParent.GetComponent<SnakeGroup>();
                    if (snakeGroup != null && snakeGroup.snakeSegments != null)
                    {
                        snakeGroup.snakeSegments.Clear();
                    }
                    Destroy(snakeParent.gameObject);
                }
            }

            _snakes.Remove(snakeId);
            Debug.Log($"Snake {snakeId} removed");
        }

        private GameObject GetPrefabForKind(PlacementKind kind)
        {
            switch (kind)
            {
                case PlacementKind.Head: return _headPrefab;
                case PlacementKind.Body: return _bodyPrefab;
                case PlacementKind.Tail: return _tailPrefab;
                case PlacementKind.Wall: return _wallPrefab;
                default: return null;
            }
        }

        #endregion

        #region Private methods - Visual feedback

        private void UpdateDragPreview()
        {
            if (!_isDrawingSnake || _currentSnakePath.Count < 1)
            {
                if (_dragLineRenderer != null)
                    _dragLineRenderer.enabled = false;
                return;
            }

            // Update line renderer to show path
            if (_dragLineRenderer != null)
            {
                _dragLineRenderer.enabled = true;
                _dragLineRenderer.positionCount = _currentSnakePath.Count;
                for (int i = 0; i < _currentSnakePath.Count; i++)
                {
                    Vector3 pos = _currentSnakePath[i].transform.position;
                    pos.y += 0.1f; // Slightly above grid
                    _dragLineRenderer.SetPosition(i, pos);
                }
            }
        }

        #endregion

        #region Private methods - Data management

        private SnakeHoleLevelData BuildLevelData()
        {
            SnakeHoleLevelData data = new SnakeHoleLevelData
            {
                rows = _rows,
                cols = _cols,
                cellSize = _cellSize,
                gap = _gap,
                snakes = new List<SnakeData>(),
                walls = new List<WallData>()
            };

            // Export snakes
            foreach (var snake in _snakes.Values)
            {
                SnakeData snakeData = new SnakeData
                {
                    snakeId = snake.snakeId,
                    colorIndex = snake.colorIndex,
                    cells = new List<GridPos>(snake.cells)
                };
                data.snakes.Add(snakeData);
            }

            // Export walls
            for (int row = 0; row < _rows; row++)
            {
                for (int col = 0; col < _cols; col++)
                {
                    var cell = _cells[row, col];
                    if (cell != null && cell.IsWall)
                    {
                        data.walls.Add(new WallData { row = row, col = col });
                    }
                }
            }

            return data;
        }

        private void CreateSnakeFromData(SnakeData snakeData)
        {
            if (snakeData.cells.Count < 2) return;

            int snakeId = snakeData.snakeId;
            if (snakeId >= _nextSnakeId)
                _nextSnakeId = snakeId + 1;

            // Handle backward compatibility: convert colorId to colorIndex if needed
            int colorIndex = snakeData.colorIndex;
            if (colorIndex == 0 && snakeData.colorId != 0)
            {
                // Legacy: use colorId if colorIndex is default
                colorIndex = snakeData.colorId;
            }
            // If both are 0, treat as unassigned (-1) for new snakes, but keep 0 for loaded snakes (backward compat)
            // Actually, if loaded from JSON with 0, it's a valid color (Red), so keep it

            SnakeRuntimeData runtimeData = new SnakeRuntimeData(snakeId, colorIndex);
            runtimeData.cells = new List<GridPos>(snakeData.cells);
            _snakes[snakeId] = runtimeData;

            // Compute head forward direction (from second-to-last to last cell)
            SnakeDirection headDirection = SnakeDirection.Right; // Default
            if (runtimeData.cells.Count >= 2)
            {
                GridPos head = runtimeData.cells[runtimeData.cells.Count - 1];
                GridPos beforeHead = runtimeData.cells[runtimeData.cells.Count - 2];
                int deltaRow = head.row - beforeHead.row;
                int deltaCol = head.col - beforeHead.col;
                Vector2Int vectorDir = new Vector2Int(deltaCol, deltaRow); // Vector2Int uses (x,y) = (col,row)
                headDirection = Vector2IntToSnakeDirection(vectorDir);
            }

            // Place visual prefabs with rotation
            // REVERSED: first cell = Tail, last cell = Head
            for (int i = 0; i < snakeData.cells.Count; i++)
            {
                GridPos cellPos = snakeData.cells[i];
                SnakeGridCell cell = GetCell(cellPos.row, cellPos.col);
                if (cell == null) continue;

                PlacementKind segmentKind;
                if (i == 0)
                    segmentKind = PlacementKind.Tail;  // First cell is Tail
                else if (i == snakeData.cells.Count - 1)
                    segmentKind = PlacementKind.Head;  // Last cell is Head
                else
                    segmentKind = PlacementKind.Body;

                // Compute rotation based on path
                Quaternion rotation = GetSegmentRotation(snakeData.cells, i, segmentKind);
                // Pass direction only when creating the first segment (to initialize SnakeGroup)
                PlaceSnakeSegmentAtCell(cell, snakeId, segmentKind, colorIndex, rotation, i == 0 ? headDirection : SnakeDirection.Right);
            }
        }

        #endregion

        #region Private methods - Utility

        private SnakeGridCell GetCell(int row, int col)
        {
            if (row >= 0 && row < _rows && col >= 0 && col < _cols)
            {
                return _cells[row, col];
            }
            return null;
        }

        /// <summary>
        /// Checks if a cell at (row, col) is a wall
        /// </summary>
        public bool IsWall(int row, int col)
        {
            SnakeGridCell cell = GetCell(row, col);
            return cell != null && cell.IsWall;
        }

        /// <summary>
        /// Gets the snake ID at a cell, or -1 if no snake
        /// </summary>
        public int GetSnakeIdAt(int row, int col)
        {
            SnakeGridCell cell = GetCell(row, col);
            if (cell != null && cell.HasSnake)
            {
                return cell.SnakeId;
            }
            return -1;
        }

        /// <summary>
        /// Gets the head forward direction for a snake (as Vector2Int: (deltaCol, deltaRow))
        /// Head is at cells[last], direction is from cells[last-1] to cells[last]
        /// Returns (deltaCol, deltaRow) for stepping forward
        /// </summary>
        public Vector2Int GetSnakeHeadForward(int snakeId)
        {
            if (!_snakes.ContainsKey(snakeId))
                return Vector2Int.zero;

            SnakeRuntimeData snake = _snakes[snakeId];
            if (snake.cells.Count < 2)
                return Vector2Int.zero;

            // Head is last cell, direction is from second-to-last to last
            GridPos head = snake.cells[snake.cells.Count - 1];
            GridPos beforeHead = snake.cells[snake.cells.Count - 2];
            
            int deltaRow = head.row - beforeHead.row;
            int deltaCol = head.col - beforeHead.col;
            
            return new Vector2Int(deltaCol, deltaRow); // Vector2Int uses (x,y) = (col,row)
        }

        /// <summary>
        /// Converts Vector2Int direction to SnakeDirection enum
        /// </summary>
        private SnakeDirection Vector2IntToSnakeDirection(Vector2Int direction)
        {
            // Vector2Int: (x, y) = (deltaCol, deltaRow)
            // Left: (-1, 0), Right: (1, 0), Top: (0, 1), Bottom: (0, -1)
            if (direction.x < 0)
                return SnakeDirection.Left;
            else if (direction.x > 0)
                return SnakeDirection.Right;
            else if (direction.y > 0)
                return SnakeDirection.Top;
            else if (direction.y < 0)
                return SnakeDirection.Bottom;
            else
                return SnakeDirection.Right; // Default to Right if zero
        }

        /// <summary>
        /// Gets the head forward direction for a snake as SnakeDirection enum
        /// </summary>
        public SnakeDirection GetSnakeHeadDirection(int snakeId)
        {
            Vector2Int vectorDir = GetSnakeHeadForward(snakeId);
            return Vector2IntToSnakeDirection(vectorDir);
        }

        /// <summary>
        /// Converts SnakeDirection enum to Vector2Int (deltaCol, deltaRow)
        /// </summary>
        private Vector2Int SnakeDirectionToVector2Int(SnakeDirection direction)
        {
            switch (direction)
            {
                case SnakeDirection.Left:
                    return new Vector2Int(-1, 0);
                case SnakeDirection.Right:
                    return new Vector2Int(1, 0);
                case SnakeDirection.Top:
                    return new Vector2Int(0, 1);
                case SnakeDirection.Bottom:
                    return new Vector2Int(0, -1);
                default:
                    return new Vector2Int(1, 0); // Default to Right
            }
        }

        /// <summary>
        /// Computes layers for all snakes using dependency closure size
        /// layerId = total number of unique snakes that must exit before this snake can exit
        /// </summary>
        public void ComputeSnakeLayers( Action callback)
        {
            if (_cells == null)
            {
                Debug.LogWarning("[SnakeGridManager] Cannot compute layers: _cells is null");
                return;
            }

            // Step 1: Collect all SnakeGroups by scanning _cells
            HashSet<SnakeGroup> allSnakeGroupsSet = new HashSet<SnakeGroup>();
            Dictionary<int, SnakeGroup> snakeIdToGroup = new Dictionary<int, SnakeGroup>();

            for (int row = 0; row < _rows; row++)
            {
                for (int col = 0; col < _cols; col++)
                {
                    SnakeGridCell cell = _cells[row, col];
                    if (cell == null) continue;

                    SnakeSegment segment = cell.PlacedSegment;
                    if (segment == null) continue;

                    // Only process snake segments (not walls)
                    if (segment.segmentType == SegmentType.Wall) continue;

                    SnakeGroup snakeGroup = segment.snakeGroup;
                    if (snakeGroup != null && !allSnakeGroupsSet.Contains(snakeGroup))
                    {
                        allSnakeGroupsSet.Add(snakeGroup);
                        snakeIdToGroup[snakeGroup.SnakeId] = snakeGroup;
                    }
                }
            }

            List<SnakeGroup> allSnakeGroups = allSnakeGroupsSet.ToList();

            if (allSnakeGroups.Count == 0)
            {
                _snakesSortedByLayer.Clear();
                return;
            }

            // Step 2: Build dependency graph with direct blockers
            Dictionary<int, HashSet<int>> directBlockers = new Dictionary<int, HashSet<int>>();
            HashSet<int> wallBlockedSnakes = new HashSet<int>();

            // Initialize all snakes
            foreach (var snakeGroup in allSnakeGroups)
            {
                directBlockers[snakeGroup.SnakeId] = new HashSet<int>();
                snakeGroup.layerId = -1; // Reset to unassigned
            }

            // For each snake, compute its direct blockers
            foreach (var snakeGroup in allSnakeGroups)
            {
                HashSet<int> blockers = ComputeDirectBlockers(snakeGroup, snakeIdToGroup);
                
                if (blockers == null)
                {
                    // Wall-blocked
                    wallBlockedSnakes.Add(snakeGroup.SnakeId);
                    snakeGroup.layerId = int.MaxValue;
                }
                else
                {
                    directBlockers[snakeGroup.SnakeId] = blockers;
                }
            }

            // Step 3: Compute closure for each snake (union of all dependencies)
            Dictionary<int, HashSet<int>> closureCache = new Dictionary<int, HashSet<int>>();
            HashSet<int> visited = new HashSet<int>();
            HashSet<int> inStack = new HashSet<int>();

            foreach (var snakeGroup in allSnakeGroups)
            {
                if (wallBlockedSnakes.Contains(snakeGroup.SnakeId))
                    continue; // Skip wall-blocked snakes

                if (!closureCache.ContainsKey(snakeGroup.SnakeId))
                {
                    ComputeClosure(snakeGroup.SnakeId, directBlockers, closureCache, visited, inStack);
                }
            }

            // Step 4: Assign layerId = closure size
            foreach (var snakeGroup in allSnakeGroups)
            {
                if (wallBlockedSnakes.Contains(snakeGroup.SnakeId))
                {
                    snakeGroup.layerId = int.MaxValue; // Already set above
                }
                else if (closureCache.ContainsKey(snakeGroup.SnakeId))
                {
                    snakeGroup.layerId = closureCache[snakeGroup.SnakeId].Count;
                }
                else
                {
                    snakeGroup.layerId = 0; // No blockers
                }
            }

            // Step 5: Sort snakes by layerId (ascending, with int.MaxValue at the end)
            _snakesSortedByLayer = allSnakeGroups.OrderBy(sg => 
            {
                if (sg.layerId == int.MaxValue) return int.MaxValue;
                return sg.layerId;
            }).ThenBy(sg => sg.SnakeId).ToList();

            // Step 6: Debug logging
            Debug.Log($"[SnakeGridManager] Computed layers for {allSnakeGroups.Count} snakes (closure-based):");
            foreach (var snakeGroup in _snakesSortedByLayer)
            {
                SnakeSegment headSeg = snakeGroup.snakeSegments != null && snakeGroup.snakeSegments.Count > 0 
                    ? snakeGroup.snakeSegments[snakeGroup.snakeSegments.Count - 1] 
                    : null;
                string headCellStr = headSeg != null && headSeg.relevantCell != null 
                    ? $"({headSeg.relevantCell.Row},{headSeg.relevantCell.Col})" 
                    : "N/A";
                string layerStr = snakeGroup.layerId == int.MaxValue ? "∞ (wall-blocked)" : snakeGroup.layerId.ToString();
                
                // Get direct blockers
                string directBlockersStr = "none";
                if (directBlockers.ContainsKey(snakeGroup.SnakeId) && directBlockers[snakeGroup.SnakeId].Count > 0)
                {
                    directBlockersStr = string.Join(",", directBlockers[snakeGroup.SnakeId]);
                }

                // Get closure (all dependencies)
                string closureStr = "none";
                if (closureCache.ContainsKey(snakeGroup.SnakeId) && closureCache[snakeGroup.SnakeId].Count > 0)
                {
                    closureStr = string.Join(",", closureCache[snakeGroup.SnakeId].OrderBy(id => id));
                }
                
                Debug.Log($"  Snake {snakeGroup.SnakeId}: LayerId={layerStr} (closure size), HeadCell={headCellStr}, DirectBlockers=[{directBlockersStr}], Closure=[{closureStr}]");
            }
            
            callback?.Invoke();
        }

        /// <summary>
        /// Computes direct blockers for a snake by tracing exit path from head
        /// Returns HashSet of blocking snake IDs, or null if wall-blocked
        /// </summary>
        private HashSet<int> ComputeDirectBlockers(SnakeGroup snakeGroup, Dictionary<int, SnakeGroup> snakeIdToGroup)
        {
            if (snakeGroup.snakeSegments == null || snakeGroup.snakeSegments.Count < 2)
            {
                return new HashSet<int>(); // Invalid snake (needs at least head + prev)
            }

            // Get HEAD segment (last in list)
            SnakeSegment headSegment = snakeGroup.snakeSegments[snakeGroup.snakeSegments.Count - 1];
            if (headSegment == null || headSegment.relevantCell == null)
            {
                return new HashSet<int>(); // Invalid head segment
            }

            // Get previous segment (second-to-last)
            SnakeSegment prevSegment = snakeGroup.snakeSegments[snakeGroup.snakeSegments.Count - 2];
            if (prevSegment == null || prevSegment.relevantCell == null)
            {
                return new HashSet<int>(); // Invalid prev segment
            }

            // Get head and prev cells
            SnakeGridCell headCell = headSegment.relevantCell;
            SnakeGridCell prevCell = prevSegment.relevantCell;

            int headRow = headCell.Row;
            int headCol = headCell.Col;
            int prevRow = prevCell.Row;
            int prevCol = prevCell.Col;

            // Compute forward direction: headCell - prevCell
            int deltaRow = headRow - prevRow;
            int deltaCol = headCol - prevCol;

            // Trace forward from head until leaving grid
            int currentRow = headRow;
            int currentCol = headCol;
            HashSet<int> blockers = new HashSet<int>();

            while (true)
            {
                // Step forward
                currentRow += deltaRow;
                currentCol += deltaCol;

                // Check if we've left the grid
                if (currentRow < 0 || currentRow >= _rows || 
                    currentCol < 0 || currentCol >= _cols)
                {
                    break; // Exited grid, no blockers
                }

                // Check for wall
                SnakeGridCell currentCell = GetCell(currentRow, currentCol);
                if (currentCell != null && currentCell.IsWall)
                {
                    return null; // Wall-blocked (return null to signal this)
                }

                // Check for other snake segment in this cell
                if (currentCell != null && currentCell.HasSnake)
                {
                    SnakeSegment blockingSegment = currentCell.PlacedSegment;
                    if (blockingSegment != null && blockingSegment.snakeGroup != null)
                    {
                        int blockingSnakeId = blockingSegment.snakeGroup.SnakeId;
                        if (blockingSnakeId != snakeGroup.SnakeId)
                        {
                            blockers.Add(blockingSnakeId);
                        }
                    }
                }
            }

            return blockers;
        }

        /// <summary>
        /// Computes closure (union of all dependencies) for a snake using DFS with memoization
        /// closure(s) = union of direct blockers + closure(blocker) for each blocker
        /// </summary>
        private HashSet<int> ComputeClosure(
            int snakeId,
            Dictionary<int, HashSet<int>> directBlockers,
            Dictionary<int, HashSet<int>> closureCache,
            HashSet<int> visited,
            HashSet<int> inStack)
        {
            // If already computed, return it
            if (closureCache.ContainsKey(snakeId))
                return closureCache[snakeId];

            // Cycle detection
            if (inStack.Contains(snakeId))
            {
                // Cycle detected - break deterministically by returning empty set and logging error
                Debug.LogError($"[SnakeGridManager] Cycle detected in snake dependencies! Snake {snakeId} is part of a cycle. Breaking cycle by returning empty closure.");
                closureCache[snakeId] = new HashSet<int>();
                return closureCache[snakeId];
            }

            visited.Add(snakeId);
            inStack.Add(snakeId);

            // Start with direct blockers
            HashSet<int> closure = new HashSet<int>();
            if (directBlockers.ContainsKey(snakeId))
            {
                closure.UnionWith(directBlockers[snakeId]);

                // Add closure of each blocker
                foreach (int blockerId in directBlockers[snakeId])
                {
                    HashSet<int> blockerClosure = ComputeClosure(blockerId, directBlockers, closureCache, visited, inStack);
                    closure.UnionWith(blockerClosure);
                }
            }

            inStack.Remove(snakeId);

            // Cache and return
            closureCache[snakeId] = closure;
            return closure;
        }

        private string GetSavePath(string levelName)
        {
            string directory = Path.Combine(Application.streamingAssetsPath, "Levels");
            return Path.Combine(directory, $"{levelName}.json");
        }

        private void UpdateCamera()
        {
            if (_editorCamera == null)
                return;

            float totalWidth = _cols * _cellSize + (_cols - 1) * _gap;
            float totalHeight = _rows * _cellSize + (_rows - 1) * _gap;
            float maxDimension = Mathf.Max(totalWidth, totalHeight);

            // Position camera to frame the grid
            float distance = maxDimension * 1.5f;
            _editorCamera.transform.position = new Vector3(0, distance, -distance * 0.5f);
            _editorCamera.transform.LookAt(new Vector3(0, 0, 0));
        }

        private void ShowErrorMessage(string message)
        {
            Debug.LogWarning($"[SnakeGridManager] {message}");
            // TODO: Show runtime popup UI if available
        }

        #endregion
    }

    /// <summary>
    /// Placement tool types
    /// </summary>
    public enum PlacementKind
    {
        None,
        Snake,      // New unified snake tool (drag-to-draw)
        Wall,
        Eraser,
        // Legacy (kept for compatibility, but not used in UI)
        Head,
        Body,
        Tail
    }
}
