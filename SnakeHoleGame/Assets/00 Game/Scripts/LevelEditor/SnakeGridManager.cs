using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

namespace ArrowsPuzzle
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
        private int _selectedColorId = 0;
        
        // Snake drawing state
        private bool _isDrawingSnake = false;
        private List<SnakeGridCell> _currentSnakePath = new List<SnakeGridCell>();
        private int _nextSnakeId = 0;
        private Dictionary<int, SnakeRuntimeData> _snakes = new Dictionary<int, SnakeRuntimeData>();
        
        // Gap fill mode
        private bool _isGapFillMode = false;
        private List<SnakeGridCell> _gapCells = new List<SnakeGridCell>();
        private SnakeGridCell _lastHoveredCell;

        #endregion

        #region Public properties

        public int Rows => _rows;
        public int Cols => _cols;
        public float CellSize => _cellSize;
        public float Gap => _gap;
        public Transform GridRoot => _gridRoot;
        public SnakeColorLibrary ColorLibrary => _colorLibrary;
        public bool IsGapFillMode => _isGapFillMode;
        public int SelectedColorId => _selectedColorId;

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
        public void SelectTool(PlacementKind kind, int colorId = -1)
        {
            // Cancel any ongoing snake drawing
            CancelSnakeDrawing();

            _selectedTool = kind;
            if (colorId >= 0)
            {
                _selectedColorId = colorId;
            }
        }

        /// <summary>
        /// Selects color for placement
        /// </summary>
        public void SelectColor(int colorId)
        {
            _selectedColorId = colorId;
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
        /// </summary>
        public void SaveLevel(string levelName, List<int> levelColorIds = null, bool autoColorMode = false, int[] snakeThresholds = null, int[] holeThresholds = null)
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
            if (levelColorIds != null)
            {
                levelData.levelColorIds = new List<int>(levelColorIds);
            }
            levelData.autoColorMode = autoColorMode;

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
        /// Loads level from JSON with new snake entity format
        /// </summary>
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

            // Load auto color mode settings (will be accessed by UI)
            _loadedLevelColorIds = levelData.levelColorIds != null ? new List<int>(levelData.levelColorIds) : new List<int>();
            _loadedAutoColorMode = levelData.autoColorMode;
            _loadedSnakeThresholds = levelData.snakeThresholds != null ? levelData.snakeThresholds : new int[] { 20, 40, 60, 80 };
            _loadedHoleThresholds = levelData.holeThresholds != null ? levelData.holeThresholds : new int[] { 20, 40, 60, 80 };

            Debug.Log($"Level loaded from: {path}");
        }

        // Loaded level data (accessed by UI)
        private List<int> _loadedLevelColorIds = new List<int>();
        private bool _loadedAutoColorMode = false;
        private int[] _loadedSnakeThresholds = new int[] { 20, 40, 60, 80 };
        private int[] _loadedHoleThresholds = new int[] { 20, 40, 60, 80 };

        public List<int> LoadedLevelColorIds => _loadedLevelColorIds;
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
        /// Refreshes snake visuals after color assignment (updates renderer colors)
        /// </summary>
        public void RefreshSnakeVisuals()
        {
            if (_snakesRoot == null || _colorLibrary == null)
                return;

            foreach (var snake in _snakes.Values)
            {
                string parentName = $"Snake_{snake.snakeId}";
                Transform snakeParent = _snakesRoot.Find(parentName);
                if (snakeParent != null)
                {
                    SnakeGroup snakeGroup = snakeParent.GetComponent<SnakeGroup>();
                    if (snakeGroup != null)
                    {
                        // Update colorId in SnakeGroup
                        snakeGroup.Init(snake.snakeId, snake.colorId);
                        
                        // Apply color tint
                        Color color = _colorLibrary.GetUnityColor(snake.colorId);
                        snakeGroup.ApplyColorTint(color);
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
                    errorMessage = $"Snake {snake.snakeId} (color {snake.colorId}) has less than 2 cells";
                    return false;
                }

                // Check each color has exactly 1 snake (or adjust as needed)
                int snakeCount = _snakes.Values.Count(s => s.colorId == snake.colorId);
                if (snakeCount > 1)
                {
                    errorMessage = $"Color {snake.colorId} has {snakeCount} snakes (expected 1)";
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
            // In auto color mode, use colorId 0 temporarily (will be assigned by auto assign)
            // In manual mode, use selected color
            int initialColorId = _selectedColorId;
            SnakeRuntimeData snakeData = new SnakeRuntimeData(snakeId, initialColorId);

            foreach (var cell in _currentSnakePath)
            {
                snakeData.cells.Add(new GridPos(cell.Row, cell.Col));
            }

            _snakes[snakeId] = snakeData;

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
                PlaceSnakeSegmentAtCell(cell, snakeId, segmentKind, initialColorId, rotation);
            }

            // Clear drawing state
            _currentSnakePath.Clear();
            _isDrawingSnake = false;
            ExitGapFillMode();

            Debug.Log($"Snake {snakeId} (color {_selectedColorId}) created with {snakeData.cells.Count} cells");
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
        private void PlaceSnakeSegmentAtCell(SnakeGridCell cell, int snakeId, PlacementKind segmentKind, int colorId, Quaternion rotation)
        {
            GameObject prefab = GetPrefabForKind(segmentKind);
            if (prefab == null) return;

            cell.Clear();

            // Get or create snake parent group
            GameObject snakeParent = GetOrCreateSnakeParent(snakeId, colorId);

            // Instantiate segment as child of snake parent
            GameObject instance = Instantiate(prefab, snakeParent.transform);
            instance.transform.position = cell.transform.position;
            instance.transform.rotation = rotation; // Apply rotation

            // Apply color to all renderers in the snake group
            if (_colorLibrary != null)
            {
                Color color = _colorLibrary.GetUnityColor(colorId);
                SnakeGroup snakeGroup = snakeParent.GetComponent<SnakeGroup>();
                if (snakeGroup != null)
                {
                    snakeGroup.ApplyColorTint(color);
                }
                else
                {
                    // Fallback: apply to individual segment if SnakeGroup not found
                    SnakePlacementPrefab placement = instance.GetComponent<SnakePlacementPrefab>();
                    if (placement != null)
                    {
                        placement.ApplyColor(color);
                    }
                }
            }

            cell.PlaceSnakeSegment(snakeId, segmentKind, colorId, instance);
        }

        /// <summary>
        /// Overload for backward compatibility (uses identity rotation)
        /// </summary>
        private void PlaceSnakeSegmentAtCell(SnakeGridCell cell, int snakeId, PlacementKind segmentKind, int colorId)
        {
            PlaceSnakeSegmentAtCell(cell, snakeId, segmentKind, colorId, Quaternion.identity);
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
        private GameObject GetOrCreateSnakeParent(int snakeId, int colorId)
        {
            // Check if parent already exists
            string parentName = $"Snake_{snakeId}";
            Transform existingParent = _snakesRoot.Find(parentName);
            if (existingParent != null)
            {
                return existingParent.gameObject;
            }

            // Create new parent
            GameObject parent = new GameObject(parentName);
            parent.transform.SetParent(_snakesRoot);

            // Add SnakeGroup component
            SnakeGroup snakeGroup = parent.AddComponent<SnakeGroup>();
            snakeGroup.Init(snakeId, colorId);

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
            cell.PlaceWall(instance);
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
                    colorId = snake.colorId,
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

            SnakeRuntimeData runtimeData = new SnakeRuntimeData(snakeId, snakeData.colorId);
            runtimeData.cells = new List<GridPos>(snakeData.cells);
            _snakes[snakeId] = runtimeData;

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
                PlaceSnakeSegmentAtCell(cell, snakeId, segmentKind, snakeData.colorId, rotation);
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
