using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SnakeHole
{
    /// <summary>
    /// Builds the level scene from SnakeHoleLevelData
    /// Spawns snakes, walls, and initializes upper-part systems
    /// </summary>
    public class SnakeHoleLevelBuilder : MonoBehaviour
    {
        #region Serialize properties

        [Header("Prefabs")]
        [SerializeField] private SnakeEntity _snakeEntityPrefab; // Logical controller (optional, can create empty GameObject if null)
        [SerializeField] private GameObject _snakeHeadPrefab;
        [SerializeField] private GameObject _snakeBodyPrefab;
        [SerializeField] private GameObject _snakeTailPrefab;
        [SerializeField] private GameObject _wallPrefab;
        [SerializeField] private GameObject _gridMeshPrefab; // Grid cell prefab for floor grid (double-sized cells)

        [Header("References")]
        [SerializeField] private SnakeHoleCoordinator _coordinator;
        [SerializeField] private HolesManager _holesManager;
        [SerializeField] private StorageManager _storageManager;
        [SerializeField] private Transform _levelParent;
        [SerializeField] private Transform _wallsParent;
        [SerializeField] private Transform _gridRoot; // Parent for grid mesh cells
        [SerializeField] private Vector3 _gridOrigin = Vector3.zero;
        [SerializeField] private float _gridY = 0f;
        
        [Header("Color Library")]
        [SerializeField] private SnakeColorLibrary _colorLibrary;

        [Header("Settings")]
        [SerializeField] private bool _autoGenerateHoles = true;
        
        [Header("Gameplay Spacing")]
        [SerializeField, Range(-1f, 1f)]
        private float _cellsGapMultiplier = 1f; // 1 = original spacing (editor gap) // 0 = no gap (cells touch) // 0.3 = 70% squeezed
        [SerializeField, Range(0f, 1f)]  private float _gridGapMultiplier = 1f; // 1 = original spacing (editor gap) // 0 = no gap (cells touch) // 0.3 = 70% squeezed
        
        [SerializeField, Range(0.2f, 1.0f)]
        private float _snakeSegmentSpacingMultiplier = 0.7f;


        #endregion

        #region Private properties

        private List<SnakeEntity> _spawnedSnakes = new List<SnakeEntity>();
        private List<GameObject> _spawnedWalls = new List<GameObject>();
        private List<GameObject> _spawnedGridCells = new List<GameObject>();
        private int[,] _occupancyMap;

        #endregion

        #region Public methods
        public SnakeColorLibrary GetColorLibrary() { return _colorLibrary; }

        private SnakeHoleLevelDataGameplay _currentLevelData;
        private Vector3 _currentGridOrigin;

        public float GetCellSize() => _currentLevelData != null ? _currentLevelData.cellSize : 1f;
        public float GetGap() => _currentLevelData != null ? _currentLevelData.gap : 0.1f;
        public Vector3 GetGridOrigin() => _currentGridOrigin;

        /// <summary>
        /// Builds the level from gameplay level data (V2 format)
        /// </summary>
        public void BuildGameplayLevel(SnakeHoleLevelDataGameplay levelData, System.Action onComplete)
        {
            if (levelData == null)
            {
                Debug.LogError("SnakeHoleLevelBuilder: gameplay levelData is null!");
                onComplete?.Invoke();
                return;
            }

            StartCoroutine(_BuildGameplayLevelCoroutine(levelData, onComplete));
        }

        /// <summary>
        /// [DEPRECATED] Builds the level from old level data format
        /// Use BuildGameplayLevel instead
        /// </summary>
        [System.Obsolete("Use BuildGameplayLevel instead")]
        public void BuildLevel(SnakeHoleLevelData levelData, System.Action onComplete)
        {
            Debug.LogWarning("SnakeHoleLevelBuilder: BuildLevel is deprecated. Use BuildGameplayLevel instead.");
            onComplete?.Invoke();
        }

        /// <summary>
        /// Clears all spawned objects and resets state
        /// </summary>
        public void ClearLevel()
        {
            // Clear grid cells
            foreach (var cell in _spawnedGridCells)
            {
                if (cell != null)
                {
                    Destroy(cell);
                }
            }
            _spawnedGridCells.Clear();

            // Unregister snakes from exit checker before destroying
            var gamePlay = FindObjectOfType<GamePlay>();
            foreach (var snake in _spawnedSnakes)
            {
                if (snake != null)
                {
                    // Unregister from exit checker
                    if (gamePlay != null && snake.Nodes != null)
                    {
                        List<GridPosGameplay> cells = new List<GridPosGameplay>();
                        foreach (var node in snake.Nodes)
                        {
                            cells.Add(new GridPosGameplay { r = node.y, c = node.x });
                        }
                        gamePlay.UnregisterSnake(snake, cells);
                    }
                    Destroy(snake.gameObject);
                }
            }
            _spawnedSnakes.Clear();

            // Destroy spawned walls
            foreach (var wall in _spawnedWalls)
            {
                if (wall != null)
                    Destroy(wall);
            }
            _spawnedWalls.Clear();

            // Reset occupancy map
            _occupancyMap = null;
        }

        #endregion

        #region Private methods

        private IEnumerator _BuildGameplayLevelCoroutine(SnakeHoleLevelDataGameplay levelData, System.Action onComplete)
        {
            // Clear previous level
            ClearLevel();

            // Validate data
            if (!ValidateGameplayLevelData(levelData))
            {
                Debug.LogError("SnakeHoleLevelBuilder: Gameplay level data validation failed!");
                onComplete?.Invoke();
                yield break;
            }

            // CRITICAL: Initialize exit checker EARLY (before spawning) so registrations persist
            var gamePlay = FindObjectOfType<GamePlay>();
            if (gamePlay != null)
            {
                gamePlay.InitializeExitChecker(levelData.rows, levelData.cols);
            }

            // Initialize occupancy map
            _occupancyMap = new int[levelData.rows, levelData.cols];

            // Calculate grid origin (center the grid)
            Vector3 gridOrigin = CalculateGameplayGridOrigin(levelData);
            _currentGridOrigin = gridOrigin;
            _currentLevelData = levelData;

            // Set spawn phase flag to true (no sound during spawn)
            SnakeClickable.IsSpawnPhase = true;

            // Generate floor grid (double-sized cells, half the rows/cols)
            GenerateFloorGrid(levelData, gridOrigin);

            // Validate no snake overlaps with walls
            if (!ValidateGameplaySnakePlacements(levelData))
            {
                Debug.LogError("SnakeHoleLevelBuilder: Snake/wall overlap detected!");
                onComplete?.Invoke();
                yield break;
            }

            // Spawn snakes (pass gamePlay so snakes can be registered)
            yield return StartCoroutine(SpawnGameplaySnakes(levelData, gridOrigin, gamePlay));

            // After snakes are spawned, trigger scale down for cells under snake parts
            TriggerGridCellsUnderSnakes(levelData, gridOrigin);

            // Set spawn phase flag to false (enable sound during movement)
            SnakeClickable.IsSpawnPhase = false;

            // Initialize holes from JSON data (not auto-generate)
            if (_holesManager != null && levelData.holes != null && levelData.holes.Count > 0)
            {
                InitializeGameplayHoles(levelData);
            }

            // Reset storage
            if (_storageManager != null)
            {
                // Storage is already initialized, just ensure it's reset
            }

            // Debug: Log registration summary
            if (gamePlay != null && _spawnedSnakes != null)
            {
                int totalRegisteredCells = 0;
                foreach (var snake in _spawnedSnakes)
                {
                    if (snake != null)
                    {
                        var cells = snake.GetGameplayCells();
                        if (cells != null)
                        {
                            totalRegisteredCells += cells.Count;
                        }
                    }
                }
                Debug.Log($"[SnakeHoleLevelBuilder] Level build complete: {_spawnedSnakes.Count} snakes registered with {totalRegisteredCells} total cells");
            }

            onComplete?.Invoke();
        }

        /// <summary>
        /// Validates gameplay level data (V2 format)
        /// </summary>
        private bool ValidateGameplayLevelData(SnakeHoleLevelDataGameplay levelData)
        {
            if (levelData.rows <= 0 || levelData.cols <= 0)
            {
                Debug.LogError("SnakeHoleLevelBuilder: Invalid grid size!");
                return false;
            }

            if (levelData.snakes == null)
            {
                Debug.LogError("SnakeHoleLevelBuilder: Snakes list is null!");
                return false;
            }

            if (levelData.walls == null)
            {
                Debug.LogError("SnakeHoleLevelBuilder: Walls list is null!");
                return false;
            }

            // Validate each snake
            foreach (var snake in levelData.snakes)
            {
                if (snake.cells == null || snake.cells.Count < 2)
                {
                    Debug.LogError($"SnakeHoleLevelBuilder: Snake {snake.si} has invalid cells (need at least 2)!");
                    return false;
                }

                // Validate cells are within bounds
                foreach (var cell in snake.cells)
                {
                    if (cell.r < 0 || cell.r >= levelData.rows ||
                        cell.c < 0 || cell.c >= levelData.cols)
                    {
                        Debug.LogError($"SnakeHoleLevelBuilder: Snake {snake.si} has cell out of bounds: ({cell.r}, {cell.c})");
                        return false;
                    }
                }

                // Validate cells are adjacent (optional but recommended)
                for (int i = 1; i < snake.cells.Count; i++)
                {
                    var prev = snake.cells[i - 1];
                    var curr = snake.cells[i];
                    int rowDiff = Mathf.Abs(curr.r - prev.r);
                    int colDiff = Mathf.Abs(curr.c - prev.c);
                    
                    if (rowDiff + colDiff != 1)
                    {
                        Debug.LogWarning($"SnakeHoleLevelBuilder: Snake {snake.si} has non-adjacent cells at index {i}. This may cause issues.");
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// [DEPRECATED] Validates level data
        /// Use ValidateGameplayLevelData instead
        /// </summary>
        [System.Obsolete("Use ValidateGameplayLevelData instead")]
        private bool ValidateLevelData(SnakeHoleLevelData levelData)
        {
            return false;
        }

        /// <summary>
        /// Validates that no snake cells overlap with walls (gameplay V2 format)
        /// </summary>
        private bool ValidateGameplaySnakePlacements(SnakeHoleLevelDataGameplay levelData)
        {
            // Convert WallDataGameplay to positions for comparison
            HashSet<(int r, int c)> wallPositions = new HashSet<(int r, int c)>();
            foreach (var wall in levelData.walls)
            {
                wallPositions.Add((wall.r, wall.c));
            }

            foreach (var snake in levelData.snakes)
            {
                foreach (var cell in snake.cells)
                {
                    if (wallPositions.Contains((cell.r, cell.c)))
                    {
                        Debug.LogError($"SnakeHoleLevelBuilder: Snake {snake.si} overlaps with wall at ({cell.r}, {cell.c})!");
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// [DEPRECATED] Validates that no snake cells overlap with walls
        /// Use ValidateGameplaySnakePlacements instead
        /// </summary>
        [System.Obsolete("Use ValidateGameplaySnakePlacements instead")]
        private bool ValidateSnakePlacements(SnakeHoleLevelData levelData)
        {
            return false;
        }

        /// <summary>
        /// Calculates grid origin to center the grid (gameplay V2 format)
        /// </summary>
        /*private Vector3 CalculateGameplayGridOrigin(SnakeHoleLevelDataGameplay levelData)
        {
            float totalWidth = levelData.cols * (levelData.cellSize + levelData.gap) - levelData.gap;
            float totalHeight = levelData.rows * (levelData.cellSize + levelData.gap) - levelData.gap;

            Vector3 origin = _gridOrigin;
            origin.x -= totalWidth * 0.5f;
            origin.z -= totalHeight * 0.5f; // Z is forward in 3D (XZ plane)
            origin.y = _gridY;

            return origin;
        }*/
        
        private static Vector3 PointOnPolyline(List<Vector3> pts, float dist)
        {
            if (pts == null || pts.Count == 0) return Vector3.zero;
            if (pts.Count == 1) return pts[0];

            float remaining = dist;
            for (int i = 0; i < pts.Count - 1; i++)
            {
                Vector3 a = pts[i];
                Vector3 b = pts[i + 1];
                float segLen = Vector3.Distance(a, b);

                if (segLen <= 0.0001f) continue;

                if (remaining <= segLen)
                    return Vector3.Lerp(a, b, remaining / segLen);

                remaining -= segLen;
            }
            return pts[pts.Count - 1];
        }

        private Vector3 CalculateGameplayGridOrigin(SnakeHoleLevelDataGameplay levelData)
        {
            float effectiveGap = levelData.gap * _cellsGapMultiplier;

            float totalWidth = levelData.cols * (levelData.cellSize + effectiveGap) - effectiveGap;
            float totalHeight = levelData.rows * (levelData.cellSize + effectiveGap) - effectiveGap;

            Vector3 origin = _gridOrigin;
            origin.x -= totalWidth * 0.5f;
            origin.z -= totalHeight * 0.5f;
            origin.y = _gridY;

            return origin;
        }


        /// <summary>
        /// Converts gameplay grid position (r, c) to world position
        /// </summary>
        /*private Vector3 GridToWorldGameplay(GridPosGameplay gridPos, SnakeHoleLevelDataGameplay levelData, Vector3 gridOrigin)
        {
            float x = gridOrigin.x + gridPos.c * (levelData.cellSize + levelData.gap) + levelData.cellSize * 0.5f;
            float z = gridOrigin.z + gridPos.r * (levelData.cellSize + levelData.gap) + levelData.cellSize * 0.5f;
            float y = gridOrigin.y;

            return new Vector3(x, y, z);
        }*/
        private Vector3 GridToWorldGameplay(GridPosGameplay gridPos, SnakeHoleLevelDataGameplay levelData, Vector3 gridOrigin)
        {
            float effectiveGap = levelData.gap * _cellsGapMultiplier;
            float step = levelData.cellSize + effectiveGap;

            float x = gridOrigin.x + gridPos.c * step + levelData.cellSize * 0.5f;
            float z = gridOrigin.z + gridPos.r * step + levelData.cellSize * 0.5f;
            float y = gridOrigin.y;

            return new Vector3(x, y, z);
        }

        /// <summary>
        /// [DEPRECATED] Calculates grid origin to center the grid
        /// Use CalculateGameplayGridOrigin instead
        /// </summary>
        [System.Obsolete("Use CalculateGameplayGridOrigin instead")]
        private Vector3 CalculateGridOrigin(SnakeHoleLevelData levelData)
        {
            return Vector3.zero;
        }

        /// <summary>
        /// [DEPRECATED] Converts grid position (row, col) to world position
        /// Use GridToWorldGameplay instead
        /// </summary>
        [System.Obsolete("Use GridToWorldGameplay instead")]
        private Vector3 GridToWorld(GridPos gridPos, SnakeHoleLevelData levelData, Vector3 gridOrigin)
        {
            return Vector3.zero;
        }

        /// <summary>
        /// Generates floor grid with double-sized cells (half the rows/cols from JSON)
        /// Uses the same format as level editor GridManager
        /// </summary>
        private void GenerateFloorGrid(SnakeHoleLevelDataGameplay levelData, Vector3 gridOrigin)
        {
            if (_gridMeshPrefab == null)
            {
                Debug.LogWarning("SnakeHoleLevelBuilder: GridMeshPrefab not assigned, skipping floor grid generation.");
                return;
            }

            // Create grid root if not assigned
            if (_gridRoot == null)
            {
                GameObject gridRootObj = new GameObject("GridRoot");
                gridRootObj.transform.SetParent(_levelParent != null ? _levelParent : transform);
                _gridRoot = gridRootObj.transform;
            }

            // Clear existing grid cells
            foreach (var cell in _spawnedGridCells)
            {
                if (cell != null)
                {
                    Destroy(cell);
                }
            }
            _spawnedGridCells.Clear();

            // Calculate grid dimensions: half rows/cols (since cells are double size)
            int gridRows = Mathf.CeilToInt(levelData.rows / 2f);
            int gridCols = Mathf.CeilToInt(levelData.cols / 2f);

            // Double the cell size and gap for the floor grid
            float gridCellSize = levelData.cellSize * 2f;
            //float gridGap = levelData.gap * 2f;
            
            float gridGap = levelData.gap * _gridGapMultiplier * 2f;
            
            // Calculate total grid dimensions
            float totalWidth = gridCols * gridCellSize + (gridCols - 1) * gridGap;
            float totalHeight = gridRows * gridCellSize + (gridRows - 1) * gridGap;

            // Calculate start position using the same formula as level editor GridManager
            // This ensures the grid starts at the same position as in the level editor
            Vector3 startPos = new Vector3(
                -totalWidth / 2f + gridCellSize / 2f,
                _gridY, // Place on floor
                -totalHeight / 2f + gridCellSize / 2f
            );

            // Generate grid cells
            for (int row = 0; row < gridRows; row++)
            {
                for (int col = 0; col < gridCols; col++)
                {
                    Vector3 cellPos = startPos + new Vector3(
                        col * (gridCellSize + gridGap),
                        0,
                        row * (gridCellSize + gridGap)
                    );

                    GameObject cellObj = Instantiate(_gridMeshPrefab, _gridRoot);
                    cellObj.transform.position = cellPos;
                    cellObj.name = $"GridCell_{row}_{col}";

                    // Ensure grid cell has a trigger collider for interaction
                    Collider cellCollider = cellObj.GetComponent<Collider>();
                    if (cellCollider == null)
                    {
                        cellCollider = cellObj.AddComponent<BoxCollider>();
                    }
                    cellCollider.isTrigger = true;

                    _spawnedGridCells.Add(cellObj);
                }
            }

            Debug.Log($"SnakeHoleLevelBuilder: Generated floor grid with {gridRows}x{gridCols} cells (cellSize: {gridCellSize}, gap: {gridGap})");
        }

        /// <summary>
        /// Triggers scale down animation for grid cells that are under snake parts during spawn
        /// </summary>
        private void TriggerGridCellsUnderSnakes(SnakeHoleLevelDataGameplay levelData, Vector3 gridOrigin)
        {
            // Calculate grid cell size and gap (double-sized)
            float gridCellSize = levelData.cellSize * 2f;
            float gridGap = levelData.gap * 2f;
            int gridRows = Mathf.CeilToInt(levelData.rows / 2f);
            int gridCols = Mathf.CeilToInt(levelData.cols / 2f);

            // Calculate grid start position (same as GenerateFloorGrid)
            float totalWidth = gridCols * gridCellSize + (gridCols - 1) * gridGap;
            float totalHeight = gridRows * gridCellSize + (gridRows - 1) * gridGap;
            Vector3 startPos = new Vector3(
                -totalWidth / 2f + gridCellSize / 2f,
                _gridY,
                -totalHeight / 2f + gridCellSize / 2f
            );

            // Create a set of grid cell positions that have snakes
            HashSet<(int gridRow, int gridCol)> occupiedCells = new HashSet<(int, int)>();

            // For each snake, mark which grid cells it occupies
            foreach (var snake in _spawnedSnakes)
            {
                if (snake == null) continue;

                // Get snake segments
                if (snake.HeadTransform != null)
                {
                    Vector3 headPos = snake.HeadTransform.position;
                    int gridRow = Mathf.FloorToInt((headPos.z - startPos.z) / (gridCellSize + gridGap));
                    int gridCol = Mathf.FloorToInt((headPos.x - startPos.x) / (gridCellSize + gridGap));
                    if (gridRow >= 0 && gridRow < gridRows && gridCol >= 0 && gridCol < gridCols)
                    {
                        occupiedCells.Add((gridRow, gridCol));
                    }
                }

                if (snake.TailTransform != null)
                {
                    Vector3 tailPos = snake.TailTransform.position;
                    int gridRow = Mathf.FloorToInt((tailPos.z - startPos.z) / (gridCellSize + gridGap));
                    int gridCol = Mathf.FloorToInt((tailPos.x - startPos.x) / (gridCellSize + gridGap));
                    if (gridRow >= 0 && gridRow < gridRows && gridCol >= 0 && gridCol < gridCols)
                    {
                        occupiedCells.Add((gridRow, gridCol));
                    }
                }

                if (snake.BodyTransforms != null)
                {
                    foreach (var bodyTransform in snake.BodyTransforms)
                    {
                        if (bodyTransform == null) continue;
                        Vector3 bodyPos = bodyTransform.position;
                        int gridRow = Mathf.FloorToInt((bodyPos.z - startPos.z) / (gridCellSize + gridGap));
                        int gridCol = Mathf.FloorToInt((bodyPos.x - startPos.x) / (gridCellSize + gridGap));
                        if (gridRow >= 0 && gridRow < gridRows && gridCol >= 0 && gridCol < gridCols)
                        {
                            occupiedCells.Add((gridRow, gridCol));
                        }
                    }
                }
            }

            // Trigger scale down for occupied cells by finding snake segments on those cells
            foreach (var snake in _spawnedSnakes)
            {
                if (snake == null) continue;

                // Find grid cells under this snake's segments and trigger scale down
                List<GameObject> segmentsToCheck = new List<GameObject>();
                
                if (snake.HeadTransform != null)
                    segmentsToCheck.Add(snake.HeadTransform.gameObject);
                if (snake.TailTransform != null)
                    segmentsToCheck.Add(snake.TailTransform.gameObject);
                if (snake.BodyTransforms != null)
                {
                    foreach (var body in snake.BodyTransforms)
                    {
                        if (body != null) segmentsToCheck.Add(body.gameObject);
                    }
                }

                foreach (var segment in segmentsToCheck)
                {
                    if (segment == null) continue;

                    // Find which grid cell this segment is on
                    Vector3 segmentPos = segment.transform.position;
                    int gridRow = Mathf.FloorToInt((segmentPos.z - startPos.z) / (gridCellSize + gridGap));
                    int gridCol = Mathf.FloorToInt((segmentPos.x - startPos.x) / (gridCellSize + gridGap));
                    
                    if (gridRow >= 0 && gridRow < gridRows && gridCol >= 0 && gridCol < gridCols)
                    {
                        // Find the grid cell GameObject
                        string cellName = $"GridCell_{gridRow}_{gridCol}";
                        GameObject gridCell = _spawnedGridCells.Find(c => c != null && c.name == cellName);
                        
                        if (gridCell != null)
                        {
                            // Get SnakeClickable from segment and trigger scale down
                            SnakeClickable clickable = segment.GetComponent<SnakeClickable>();
                            if (clickable != null)
                            {
                                clickable.TriggerGridCellScaleDown(gridCell);
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Spawns walls at wall positions (gameplay V2 format)
        /// </summary>
        private IEnumerator SpawnGameplayWalls(SnakeHoleLevelDataGameplay levelData, Vector3 gridOrigin)
        {
            if (_wallPrefab == null)
            {
                Debug.LogWarning("SnakeHoleLevelBuilder: Wall prefab not assigned, skipping walls.");
                yield break;
            }

            Transform parent = _wallsParent != null ? _wallsParent : transform;

            foreach (var wallData in levelData.walls)
            {
                // Mark cell as occupied by wall
                if (wallData.r >= 0 && wallData.r < levelData.rows &&
                    wallData.c >= 0 && wallData.c < levelData.cols)
                {
                    _occupancyMap[wallData.r, wallData.c] = -1; // -1 = wall
                }

                // Spawn wall at cell center
                Vector3 worldPos = GridToWorldGameplay(new GridPosGameplay { r = wallData.r, c = wallData.c }, levelData, gridOrigin);
                GameObject wall = Instantiate(_wallPrefab, parent);
                wall.transform.position = worldPos;
                _spawnedWalls.Add(wall);

                yield return null; // Yield every wall for performance
            }
        }

        /// <summary>
        /// [DEPRECATED] Spawns walls at wall positions
        /// Use SpawnGameplayWalls instead
        /// </summary>
        [System.Obsolete("Use SpawnGameplayWalls instead")]
        private IEnumerator SpawnWalls(SnakeHoleLevelData levelData, Vector3 gridOrigin)
        {
            yield break;
        }

        /// <summary>
        /// Spawns all snakes using segment-based model (gameplay V2 format)
        /// CRITICAL: cells[0] = tail, cells[last] = head
        /// Head direction = headCell - previousCell
        /// </summary>
        /*
        private IEnumerator SpawnGameplaySnakes(SnakeHoleLevelDataGameplay levelData, Vector3 gridOrigin, GamePlay gamePlay)
        {
            if (_snakeHeadPrefab == null || _snakeTailPrefab == null)
            {
                Debug.LogError("SnakeHoleLevelBuilder: Snake head or tail prefab not assigned!");
                yield break;
            }
            

            Transform parent = _levelParent != null ? _levelParent : transform;

            int count = 0;
            foreach (var snakeData in levelData.snakes)
            {
                // Validate snake has at least 2 cells
                if (snakeData.cells == null || snakeData.cells.Count < 2)
                {
                    Debug.LogWarning($"SnakeHoleLevelBuilder: Snake {snakeData.si} has invalid cell count, skipping.");
                    continue;
                }

                // Mark cells as occupied by snake
                foreach (var cell in snakeData.cells)
                {
                    if (cell.r >= 0 && cell.r < levelData.rows &&
                        cell.c >= 0 && cell.c < levelData.cols)
                    {
                        _occupancyMap[cell.r, cell.c] = snakeData.si;
                    }
                }

                // Create SnakeEntity (use prefab if available, otherwise create empty GameObject)
                SnakeEntity snakeEntity = null;
                if (_snakeEntityPrefab != null)
                {
                    snakeEntity = Instantiate(_snakeEntityPrefab, parent);
                    snakeEntity.name = $"Snake_{snakeData.si}";
                }
                else
                {
                    GameObject snakeObj = new GameObject($"Snake_{snakeData.si}");
                    snakeObj.transform.SetParent(parent);
                    snakeEntity = snakeObj.AddComponent<SnakeEntity>();
                }

                // Get color using ColorType from colorIndex
                int colorIndex = snakeData.ci;
                Color snakeColor = Color.white;
                if (_colorLibrary != null && colorIndex >= 0)
                {
                    ColorType colorType = _colorLibrary.GetColorTypeByIndex(colorIndex);
                    snakeColor = _colorLibrary.GetUnityColor(colorType);
                }

                // Spawn segments per cell (OLD WORKING SYSTEM)
                Transform headTransform = null;
                Transform tailTransform = null;
                List<Transform> bodyTransforms = new List<Transform>();

                // IMPORTANT: cells[0] = tail, cells[last] = head (editor format)
                for (int i = 0; i < snakeData.cells.Count; i++)
                {
                    GridPosGameplay cell = snakeData.cells[i];
                    Vector3 worldPos = GridToWorldGameplay(cell, levelData, gridOrigin);

                    GameObject segmentPrefab = null;
                    string segmentName = "";

                    if (i == 0)
                    {
                        // Tail (first cell)
                        segmentPrefab = _snakeTailPrefab;
                        segmentName = "Tail";
                    }
                    else if (i == snakeData.cells.Count - 1)
                    {
                        // Head (last cell)
                        segmentPrefab = _snakeHeadPrefab;
                        segmentName = "Head";
                    }
                    else
                    {
                        // Body (middle cells)
                        segmentPrefab = _snakeBodyPrefab;
                        segmentName = $"Body_{i:D2}";
                    }

                    if (segmentPrefab == null)
                    {
                        Debug.LogWarning($"SnakeHoleLevelBuilder: {segmentName} prefab not assigned for snake {snakeData.si}, skipping segment.");
                        continue;
                    }

                    // Instantiate segment
                    GameObject segment = Instantiate(segmentPrefab, snakeEntity.transform);
                    segment.name = segmentName;
                    segment.transform.position = worldPos;

                    // Tag head segment for grid interaction sound
                    if (i == snakeData.cells.Count - 1)
                    {
                        segment.tag = "Head";
                    }

                    // Calculate rotation based on segment type and neighbors
                    Quaternion rotation = GetGameplayRotationFromNeighbors(snakeData.cells, i);
                    segment.transform.rotation = rotation;
                    // Apply color to segment using MaterialPropertyBlock (stable, no material instancing)

                    // Store references
                    if (i == 0)
                    {
                        tailTransform = segment.transform;
                    }
                    else if (i == snakeData.cells.Count - 1)
                    {
                        headTransform = segment.transform;
                    }
                    else
                    {
                        bodyTransforms.Add(segment.transform);
                    }

                    // Add SnakeClickable component to forward clicks to parent SnakeEntity
                    SnakeClickable clickable = segment.GetComponent<SnakeClickable>();
                    if (clickable == null)
                    {
                        clickable = segment.AddComponent<SnakeClickable>();
                        
                       
                    }
                    ApplyColorToRenderer(clickable.Renderers, snakeColor);
                }

                // Initialize Verlet rope from EXACT JSON cell positions (tail→head order in cells, but rope needs head→tail)
                // Build rope positions from JSON cells directly (not from transforms) to ensure exact match
                List<Vector3> ropePositions = new List<Vector3>();
                // cells[0] = tail, cells[last] = head, but rope needs head→tail order
                for (int i = snakeData.cells.Count - 1; i >= 0; i--) // Reverse: head first
                {
                    GridPosGameplay cell = snakeData.cells[i];
                    Vector3 worldPos = GridToWorldGameplay(cell, levelData, gridOrigin);
                    ropePositions.Add(worldPos);
                }

                // Get or add SnakeRope component
                SnakeRope snakeRope = snakeEntity.GetComponent<SnakeRope>();
                if (snakeRope == null)
                {
                    snakeRope = snakeEntity.gameObject.AddComponent<SnakeRope>();
                }

                // Initialize rope from EXACT JSON cell positions (head→tail order)
               // float segmentLength = levelData.cellSize + levelData.gap;
               float segmentLength = levelData.cellSize + (levelData.gap * _gapMultiplier);

                if (ropePositions.Count >= 2)
                {
                    snakeRope.InitializeFromPositions(ropePositions, segmentLength);
                }

                // DISABLE rope at rest - snake must stay exactly on grid until tapped
                snakeRope.enabled = false;

                // Add SnakeRopeSegmentsDriver to sync segments to rope nodes
                SnakeRopeSegmentsDriver driver = snakeEntity.GetComponent<SnakeRopeSegmentsDriver>();
                if (driver == null)
                {
                    driver = snakeEntity.gameObject.AddComponent<SnakeRopeSegmentsDriver>();
                }
                driver.Init(headTransform, bodyTransforms, tailTransform, snakeRope);
                
                // DISABLE driver at rest - segments stay at exact grid positions
                driver.enabled = false;

                // Initialize SnakeEntity with gameplay cells directly (no conversion needed)
                // SnakeEntity.Nodes will be created from GridPosGameplay cells
                InitializeSnakeEntity(snakeEntity, snakeData.si, colorIndex, snakeData.cells, 
                    headTransform, tailTransform, bodyTransforms, levelData, gridOrigin);

                _spawnedSnakes.Add(snakeEntity);

                // CRITICAL: Register snake with GamePlay exit checker immediately after spawning
                // Use GridPosGameplay directly from snakeData.cells (already in correct format)
                if (gamePlay != null && snakeData.cells != null)
                {
                    // snakeData.cells is already List<GridPosGameplay>, use it directly
                    gamePlay.RegisterSnake(snakeEntity, snakeData.cells);
                }

                count++;
                if (count % 5 == 0)
                {
                    yield return null; // Yield every 5 snakes
                }
            }
        }
        */
        
        private IEnumerator SpawnGameplaySnakes(SnakeHoleLevelDataGameplay levelData, Vector3 gridOrigin, GamePlay gamePlay)
        {
            if (_snakeHeadPrefab == null || _snakeTailPrefab == null)
            {
                Debug.LogError("SnakeHoleLevelBuilder: Snake head or tail prefab not assigned!");
                yield break;
            }

            Transform parent = _levelParent != null ? _levelParent : transform;

            // Helper: get a point at distance 'dist' along a polyline (list of points)
            Vector3 PointOnPolyline(List<Vector3> pts, float dist)
            {
                if (pts == null || pts.Count == 0) return Vector3.zero;
                if (pts.Count == 1) return pts[0];

                float remaining = dist;

                for (int i = 0; i < pts.Count - 1; i++)
                {
                    Vector3 a = pts[i];
                    Vector3 b = pts[i + 1];
                    float segLen = Vector3.Distance(a, b);

                    if (segLen <= 0.0001f) continue;

                    if (remaining <= segLen)
                        return Vector3.Lerp(a, b, remaining / segLen);

                    remaining -= segLen;
                }

                return pts[pts.Count - 1];
            }

            // Helper: compute total polyline length
            float PolylineLength(List<Vector3> pts)
            {
                if (pts == null || pts.Count < 2) return 0f;
                float len = 0f;
                for (int i = 0; i < pts.Count - 1; i++)
                    len += Vector3.Distance(pts[i], pts[i + 1]);
                return len;
            }

            int count = 0;
            foreach (var snakeData in levelData.snakes)
            {
                // Validate snake has at least 2 cells
                if (snakeData.cells == null || snakeData.cells.Count < 2)
                {
                    Debug.LogWarning($"SnakeHoleLevelBuilder: Snake {snakeData.si} has invalid cell count, skipping.");
                    continue;
                }

                // Mark cells as occupied by snake (LOGIC stays grid-based, unchanged)
                foreach (var cell in snakeData.cells)
                {
                    if (cell.r >= 0 && cell.r < levelData.rows &&
                        cell.c >= 0 && cell.c < levelData.cols)
                    {
                        _occupancyMap[cell.r, cell.c] = snakeData.si;
                    }
                }

                // Create SnakeEntity
                SnakeEntity snakeEntity = null;
                if (_snakeEntityPrefab != null)
                {
                    snakeEntity = Instantiate(_snakeEntityPrefab, parent);
                    snakeEntity.name = $"Snake_{snakeData.si}";
                }
                else
                {
                    GameObject snakeObj = new GameObject($"Snake_{snakeData.si}");
                    snakeObj.transform.SetParent(parent);
                    snakeEntity = snakeObj.AddComponent<SnakeEntity>();
                }

                // Get color using ColorType from colorIndex
                int colorIndex = snakeData.ci;
                Color snakeColor = Color.white;
                if (_colorLibrary != null && colorIndex >= 0)
                {
                    ColorType colorType = _colorLibrary.GetColorTypeByIndex(colorIndex);
                    snakeColor = _colorLibrary.GetUnityColor(colorType);
                }

                // -------------------------------
                // NEW: Build polyline from cells (HEAD -> TAIL) using ORIGINAL grid spacing
                // Editor format: cells[0]=tail ... cells[last]=head
                // So polylineHeadToTail uses reverse order
                // -------------------------------
                List<Vector3> polylineHeadToTail = new List<Vector3>();
                for (int i = snakeData.cells.Count - 1; i >= 0; i--)
                {
                    GridPosGameplay cell = snakeData.cells[i];
                    polylineHeadToTail.Add(GridToWorldGameplay(cell, levelData, gridOrigin));
                }

                // Original cell-to-cell step (do NOT change, keeps snakes separated from neighbors)
                float cellStep = levelData.cellSize + levelData.gap;
                
                float squeezedSpacing = cellStep * _snakeSegmentSpacingMultiplier;

                // Snake internal spacing (THIS is what compresses segments of the same snake)
                float segmentSpacing = cellStep * Mathf.Clamp(_snakeSegmentSpacingMultiplier, 0.25f, 1f);

                // If someone sets multiplier too small, clamp so we don't create crazy overlaps
                segmentSpacing = Mathf.Max(0.01f, segmentSpacing);

                // We want to place segments starting from HEAD and moving toward TAIL along the polyline
                // segmentIndex 0 = head, last = tail
                // Note: This compresses the snake length, so the tail may move closer to the head (intended).
                float maxDistOnPath = PolylineLength(polylineHeadToTail);

                // Spawn segments (same count as cells, but positions are compressed along snake direction)
                Transform headTransform = null;
                Transform tailTransform = null;
                List<Transform> bodyTransforms = new List<Transform>();

                int segCount = snakeData.cells.Count; // keep same number of segments
                for (int segIndexHeadToTail = 0; segIndexHeadToTail < segCount; segIndexHeadToTail++)
                {
                    // distance from head along snake path
                    float d = segIndexHeadToTail * segmentSpacing;

                    // Clamp to path length so we don't go beyond the tail direction
                    d = Mathf.Min(d, maxDistOnPath);

                    Vector3 worldPos = PointOnPolyline(polylineHeadToTail, d);

                    // Map this back to your original “i” indexing (tail->head format)
                    // Original loop had i=0 tail ... i=last head
                    int i = (segCount - 1) - segIndexHeadToTail; // convert: head->tail index -> tail->head index

                    GameObject segmentPrefab = null;
                    string segmentName = "";

                    if (i == 0)
                    {
                        segmentPrefab = _snakeTailPrefab;
                        segmentName = "Tail";
                    }
                    else if (i == segCount - 1)
                    {
                        segmentPrefab = _snakeHeadPrefab;
                        segmentName = "Head";
                    }
                    else
                    {
                        segmentPrefab = _snakeBodyPrefab;
                        segmentName = $"Body_{i:D2}";
                    }

                    if (segmentPrefab == null)
                    {
                        Debug.LogWarning($"SnakeHoleLevelBuilder: {segmentName} prefab not assigned for snake {snakeData.si}, skipping segment.");
                        continue;
                    }

                    GameObject segment = Instantiate(segmentPrefab, snakeEntity.transform);
                    segment.name = segmentName;
                    segment.transform.position = worldPos;

                    // Tag head segment for grid interaction sound
                    if (i == segCount - 1)
                    {
                        segment.tag = "Head";
                    }

                    // Rotation still based on neighbors in GRID (keeps correct turning shape)
                    Quaternion rotation = GetGameplayRotationFromNeighbors(snakeData.cells, i);
                    segment.transform.rotation = rotation;

                    // Store references
                    if (i == 0)
                    {
                        tailTransform = segment.transform;
                    }
                    else if (i == segCount - 1)
                    {
                        headTransform = segment.transform;
                    }
                    else
                    {
                       // bodyTransforms.Add(segment.transform);
                       bodyTransforms.Insert(0, segment.transform);
                    }

                    // Add SnakeClickable component
                    SnakeClickable clickable = segment.GetComponent<SnakeClickable>();
                    if (clickable == null)
                    {
                        clickable = segment.AddComponent<SnakeClickable>();
                    }
                    ApplyColorToRenderer(clickable.Renderers, snakeColor);
                }

                // -------------------------------
                // NEW: Initialize rope from COMPRESSED positions to match visuals
                // Rope needs head->tail order
                // -------------------------------
                // OLD WORKING: Rope positions from exact grid cells (head->tail)
                List<Vector3> ropePositions = new List<Vector3>();
                for (int i = snakeData.cells.Count - 1; i >= 0; i--)
                {
                    Vector3 wp = GridToWorldGameplay(snakeData.cells[i], levelData, gridOrigin);
                    ropePositions.Add(wp);
                }

                float segmentLength = levelData.cellSize + (levelData.gap * _cellsGapMultiplier); // or your original
               // snakeRope.InitializeFromPositions(ropePositions, segmentLength);


                SnakeRope snakeRope = snakeEntity.GetComponent<SnakeRope>();
                if (snakeRope == null)
                {
                    snakeRope = snakeEntity.gameObject.AddComponent<SnakeRope>();
                    snakeRope.SetSegmentLength(squeezedSpacing);
                }
                
                // Store squeezed spacing on SnakeEntity
                snakeEntity.InitSegmentSpacing(squeezedSpacing);
                
                var controller = snakeEntity.GetComponent<SnakeController>();
                if (controller != null)
                {
                    controller.SetSegmentSpacing(squeezedSpacing);
                }
                
#if UNITY_EDITOR
                Debug.Log($"[SnakeHoleLevelBuilder] Snake {snakeData.si}: squeezedSpacing={squeezedSpacing:F3}, cellStep={cellStep:F3}, multiplier={_snakeSegmentSpacingMultiplier:F3}");
#endif

                // Initialize rope with squeezed spacing using RebuildNodesFromPositions
                // This ensures exact spacing even if input positions have different spacing
                if (ropePositions.Count >= 2)
                {
                    snakeRope.RebuildNodesFromPositions(ropePositions, squeezedSpacing);
                }

               
                
                snakeRope.enabled = false;

                SnakeRopeSegmentsDriver driver = snakeEntity.GetComponent<SnakeRopeSegmentsDriver>();
                if (driver == null)
                {
                    driver = snakeEntity.gameObject.AddComponent<SnakeRopeSegmentsDriver>();
                }
                driver.Init(headTransform, bodyTransforms, tailTransform, snakeRope);
                driver.enabled = false;

                // IMPORTANT: keep gameplay logic based on original grid cells (unchanged)
                InitializeSnakeEntity(
                    snakeEntity, snakeData.si, colorIndex, snakeData.cells,
                    headTransform, tailTransform, bodyTransforms,
                    levelData, gridOrigin
                );

                _spawnedSnakes.Add(snakeEntity);

                // Register snake with GamePlay using original cells
                if (gamePlay != null && snakeData.cells != null)
                {
                    gamePlay.RegisterSnake(snakeEntity, snakeData.cells);
                }

                count++;
                if (count % 5 == 0)
                {
                    yield return null;
                }
            }
        }


        /// <summary>
        /// Calculates rotation for a segment based on its neighbors (gameplay V2 format)
        /// CRITICAL: Head direction = headCell - previousCell (forward direction)
        /// </summary>
        private Quaternion GetGameplayRotationFromNeighbors(List<GridPosGameplay> cells, int index)
        {
            GridPosGameplay current = cells[index];
            GridPosGameplay next = null;
            GridPosGameplay prev = null;

            // Determine direction based on neighbors
            if (index == 0)
            {
                // Tail: faces toward next cell (cell[1])
                if (cells.Count > 1)
                {
                    next = cells[1];
                }
            }
            else if (index == cells.Count - 1)
            {
                // Head: faces forward direction = headCell - previousCell
                if (cells.Count > 1)
                {
                    prev = cells[cells.Count - 2];
                    // Direction: current - prev (head faces forward from previous to head)
                    int headDeltaRow = current.r - prev.r;
                    int headDeltaCol = current.c - prev.c;
                    float headYaw = GetYawFromDelta(headDeltaRow, headDeltaCol);
                    return Quaternion.Euler(0, headYaw, 0);
                }
            }
            else
            {
                // Body: faces along tangent (average of prev->current and current->next)
                prev = cells[index - 1];
                next = cells[index + 1];
            }

            // Calculate direction delta for tail/body
            int deltaRow = 0;
            int deltaCol = 0;

            if (next != null)
            {
                deltaRow = next.r - current.r;
                deltaCol = next.c - current.c;
            }
            else if (prev != null)
            {
                deltaRow = current.r - prev.r;
                deltaCol = current.c - prev.c;
            }

            // Map grid delta to yaw rotation
            float yaw = GetYawFromDelta(deltaRow, deltaCol);

            // Return rotation (assuming Y-up, Z-forward is default)
            return Quaternion.Euler(0, yaw, 0);
        }

        /// <summary>
        /// [DEPRECATED] Spawns all snakes using segment-based model
        /// Use SpawnGameplaySnakes instead
        /// </summary>
        [System.Obsolete("Use SpawnGameplaySnakes instead")]
        /*private IEnumerator SpawnSnakes(SnakeHoleLevelData levelData, Vector3 gridOrigin)
        {
            if (_snakeHeadPrefab == null || _snakeTailPrefab == null)
            {
                Debug.LogError("SnakeHoleLevelBuilder: Snake head or tail prefab not assigned!");
                yield break;
            }

            Transform parent = _levelParent != null ? _levelParent : transform;

            int count = 0;
            foreach (var snakeData in levelData.snakes)
            {
                // Validate snake has at least 2 cells
                if (snakeData.cells == null || snakeData.cells.Count < 2)
                {
                    Debug.LogWarning($"SnakeHoleLevelBuilder: Snake {snakeData.snakeId} has invalid cell count, skipping.");
                    continue;
                }

                // Mark cells as occupied by snake
                foreach (var cell in snakeData.cells)
                {
                    if (cell.row >= 0 && cell.row < levelData.rows &&
                        cell.col >= 0 && cell.col < levelData.cols)
                    {
                        _occupancyMap[cell.row, cell.col] = snakeData.snakeId;
                    }
                }

                // Create parent GameObject for snake
                SnakeEntity snakeParentObj=null;
                
                if (_snakeEntityPrefab != null)
                {
                    snakeParentObj = Instantiate(_snakeEntityPrefab, parent);
                    snakeParentObj.name = $"Snake_{snakeData.snakeId}";
                }
               

                

                // Get or add SnakeEntity component
                /*SnakeEntity snakeEntity = snakeParentObj.GetComponent<SnakeEntity>();
                if (snakeEntity == null)
                {
                    snakeEntity = snakeParentObj.AddComponent<SnakeEntity>();
                }#1#

                
                // Spawn segments per cell
                Transform headTransform = null;
                Transform tailTransform = null;
                List<Transform> bodyTransforms = new List<Transform>();

                // Get color using ColorType (handle backward compatibility)
                int colorIndex = snakeData.colorIndex;
                if (colorIndex == 0 && snakeData.colorId != 0)
                {
                    // Legacy: use colorId if colorIndex is default
                    colorIndex = snakeData.colorId;
                }
                
                Color snakeColor = Color.white;
                if (_colorLibrary != null)
                {
                    ColorType colorType = _colorLibrary.GetColorTypeByIndex(colorIndex);
                    snakeColor = _colorLibrary.GetUnityColor(colorType);
                }

                for (int i = 0; i < snakeData.cells.Count; i++)
                {
                    GridPos cell = snakeData.cells[i];
                    Vector3 worldPos = GridToWorld(cell, levelData, gridOrigin);

                    GameObject segmentPrefab = null;
                    string segmentName = "";

                    if (i == 0)
                    {
                        // Head
                        segmentPrefab = _snakeHeadPrefab;
                        segmentName = "Head";
                    }
                    else if (i == snakeData.cells.Count - 1)
                    {
                        // Tail
                        segmentPrefab = _snakeTailPrefab;
                        segmentName = "Tail";
                    }
                    else
                    {
                        // Body
                        segmentPrefab = _snakeBodyPrefab;
                        segmentName = $"Body_{i:D2}";
                    }

                    if (segmentPrefab == null)
                    {
                        Debug.LogWarning($"SnakeHoleLevelBuilder: {segmentName} prefab not assigned for snake {snakeData.snakeId}, skipping segment.");
                        continue;
                    }

                    // Instantiate segment
                    GameObject segment = Instantiate(segmentPrefab, snakeParentObj.transform);
                    segment.name = segmentName;
                    segment.transform.position = worldPos;

                    // Calculate rotation based on neighbor cells
                    Quaternion rotation = GetRotationFromNeighbors(snakeData.cells, i);
                    segment.transform.rotation = rotation;

                    // Apply color to segment
                    ApplyColorToRenderer(segment, snakeColor);

                    // Store references
                    if (i == 0)
                    {
                        headTransform = segment.transform;
                    }
                    else if (i == snakeData.cells.Count - 1)
                    {
                        tailTransform = segment.transform;
                    }
                    else
                    {
                        bodyTransforms.Add(segment.transform);
                    }

                    // Add SnakeClickable component to forward clicks to parent SnakeEntity
                    SnakeClickable clickable = segment.GetComponent<SnakeClickable>();
                    if (clickable == null)
                    {
                        clickable = segment.AddComponent<SnakeClickable>();
                    }
                }

                // Initialize SnakeEntity with cells and segment references
                // Handle backward compatibility: convert colorId to colorIndex if needed
                int colorIndexForEntity = snakeData.colorIndex;
                if (colorIndexForEntity == 0 && snakeData.colorId != 0)
                {
                    colorIndexForEntity = snakeData.colorId;
                }
                // Note: Old obsolete method - convert to GridPosGameplay for compatibility
                List<GridPosGameplay> gameplayCells = new List<GridPosGameplay>();
                foreach (var cell in snakeData.cells)
                {
                    gameplayCells.Add(new GridPosGameplay { r = cell.r, c = cell.c });
                }
                // For obsolete method, we don't have levelData/gridOrigin, so pass null/default
                // This is OK since obsolete methods are not used in gameplay
                InitializeSnakeEntity(snakeParentObj, snakeData.snakeId, colorIndexForEntity, gameplayCells, 
                    headTransform, tailTransform, bodyTransforms, null, default);

                _spawnedSnakes.Add(snakeParentObj);

                // Note: Old method - MapManager registration removed
                // New system uses GamePlay exit checker

                count++;
                if (count % 5 == 0)
                {
                    yield return null; // Yield every 5 snakes
                }
            }
        }*/

        /// <summary>
        /// Applies color to a segment renderer using MaterialPropertyBlock (avoids material instancing)
        /// </summary>
        private void ApplyColorToRenderer(List<Renderer> renderers, Color color)
        {
           // Renderer[] renderers = segment.GetComponentsInChildren<Renderer>();

            foreach (var renderer in renderers)
            {
                if (renderer != null)
                {
                    renderer.material.color=color;
                }
            }
        }

        /// <summary>
        /// Calculates rotation for a segment based on its neighbors in the cell list
        /// </summary>
        private Quaternion GetRotationFromNeighbors(List<GridPos> cells, int index)
        {
            GridPos current = cells[index];
            GridPos next = null;
            GridPos prev = null;

            // Determine direction based on neighbors
            if (index == 0)
            {
                // Head: faces toward next cell (cell[1])
                if (cells.Count > 1)
                {
                    next = cells[1];
                }
            }
            else if (index == cells.Count - 1)
            {
                // Tail: faces toward previous cell (cell[last-1])
                if (cells.Count > 1)
                {
                    prev = cells[cells.Count - 2];
                }
            }
            else
            {
                // Body: faces along tangent (average of prev->current and current->next)
                prev = cells[index - 1];
                next = cells[index + 1];
            }

            // Calculate direction delta
            int deltaRow = 0;
            int deltaCol = 0;

            if (next != null)
            {
                deltaRow = next.row - current.row;
                deltaCol = next.col - current.col;
            }
            else if (prev != null)
            {
                deltaRow = current.row - prev.row;
                deltaCol = current.col - prev.col;
            }

            // Map grid delta to yaw rotation
            float yaw = GetYawFromDelta(deltaRow, deltaCol);

            // Return rotation (assuming Y-up, Z-forward is default)
            return Quaternion.Euler(0, yaw, 0);
        }

        /// <summary>
        /// Maps grid delta (row, col) to yaw rotation in degrees
        /// </summary>
        private float GetYawFromDelta(int deltaRow, int deltaCol)
        {
            // Grid coordinate system: row increases downward, col increases rightward
            // Rotation mapping:
            // (col+1) = Right => yaw 90
            // (col-1) = Left => yaw -90 or 270
            // (row+1) = Down/Forward => yaw 0 (or 180 depending on your setup)
            // (row-1) = Up/Back => yaw 180 (or 0 depending on your setup)

            if (deltaCol > 0)
            {
                return 90f; // Right
            }
            else if (deltaCol < 0)
            {
                return -90f; // Left (or 270)
            }
            else if (deltaRow > 0)
            {
                return 0f; // Down/Forward
            }
            else if (deltaRow < 0)
            {
                return 180f; // Up/Back
            }

            return 0f; // Default
        }

        /// <summary>
        /// Initializes SnakeEntity with gameplay cells and segment references
        /// </summary>
        private void InitializeSnakeEntity(SnakeEntity snakeEntity, int snakeId, int colorIndex, 
            List<GridPosGameplay> gameplayCells, Transform head, Transform tail, List<Transform> bodies,
            SnakeHoleLevelDataGameplay levelData, Vector3 gridOrigin)
        {
            if (gameplayCells == null || gameplayCells.Count == 0)
            {
                Debug.LogWarning($"SnakeHoleLevelBuilder: Snake {snakeId} has no cells!");
                return;
            }

            // Convert GridPosGameplay cells to Vector2Int nodes for compatibility
            // IMPORTANT: node.x = col, node.y = row (matches exit checker logic: headPos.r = node.y, headPos.c = node.x)
            Vector2Int[] nodes = new Vector2Int[gameplayCells.Count];
            for (int i = 0; i < gameplayCells.Count; i++)
            {
                GridPosGameplay cell = gameplayCells[i];
                nodes[i] = new Vector2Int(cell.c, cell.r); // x = col, y = row
            }

            // Use SetData for basic initialization (colorIndex maps to ColorType)
            snakeEntity.SetData(snakeId, nodes, 0, colorIndex);

            // Store original gameplay data for position restoration
            snakeEntity.SetOriginalGameplayData(gameplayCells, levelData, gridOrigin);
            
            // Store segment references for rope initialization
            snakeEntity.SetSegmentReferences(head, bodies, tail);
        }

        /// <summary>
        /// Initializes holes from gameplay JSON data (V2 format)
        /// Holes are loaded from JSON, not auto-generated
        /// </summary>
        private void InitializeGameplayHoles(SnakeHoleLevelDataGameplay levelData)
        {
            if (_holesManager == null)
            {
                Debug.LogWarning("SnakeHoleLevelBuilder: HolesManager not assigned, cannot initialize holes!");
                return;
            }

            if (levelData.holes == null || levelData.holes.Count == 0)
            {
                Debug.LogWarning("SnakeHoleLevelBuilder: No holes in gameplay level data!");
                return;
            }

            // Convert HoleDataGameplay to HolesManager.HoleConfig
            List<HolesManager.HoleConfig> holeConfigs = new List<HolesManager.HoleConfig>();

            foreach (var holeData in levelData.holes)
            {
                // Validate hole data
                if (holeData.c < 0 || holeData.c >= 3)
                {
                    Debug.LogWarning($"SnakeHoleLevelBuilder: Invalid hole column {holeData.c}, skipping.");
                    continue;
                }

                if (holeData.r < 0)
                {
                    Debug.LogWarning($"SnakeHoleLevelBuilder: Invalid hole row {holeData.r}, skipping.");
                    continue;
                }

                // Calculate hole position based on column and row
                // Holes are arranged in 3 columns, with spacing between rows
                Vector3 holePosition = CalculateHolePosition(holeData.c, holeData.r);

                holeConfigs.Add(new HolesManager.HoleConfig
                {
                    ColorIndex = holeData.ci,
                    ColumnIndex = holeData.c,
                    RowIndex = holeData.r,
                    Position = holePosition
                });
            }

            // Set hole configs in HolesManager using reflection (since _holeConfigs is private)
            var holeConfigsField = typeof(HolesManager).GetField("_holeConfigs", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (holeConfigsField != null)
            {
                holeConfigsField.SetValue(_holesManager, holeConfigs);
                
                // Re-initialize columns to rebuild holes from new configs
                var initializeMethod = typeof(HolesManager).GetMethod("InitializeColumns", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (initializeMethod != null)
                {
                    initializeMethod.Invoke(_holesManager, null);
                    Debug.Log($"SnakeHoleLevelBuilder: Initialized {holeConfigs.Count} holes from gameplay JSON");
                }
                else
                {
                    Debug.LogWarning("SnakeHoleLevelBuilder: Could not find InitializeColumns method in HolesManager");
                }
            }
            else
            {
                Debug.LogWarning("SnakeHoleLevelBuilder: Could not set hole configs in HolesManager. Holes may not be initialized correctly.");
            }
        }

        /// <summary>
        /// Calculates hole position based on column (0-2) and row (0+)
        /// Holes are arranged in 3 columns with vertical spacing
        /// </summary>
        /// <summary>
        /// Calculates hole position using reference transforms (matches editor positioning)
        /// Uses the same logic as HolesEditorController.CalculateHolePosition()
        /// </summary>
        private Vector3 CalculateHolePosition(int column, int row)
        {
            // Validate reference transforms
            if (_holesManager.HolesRefPosRow1 == null || _holesManager.HolesRefPosRow1.Count != 3 ||
                _holesManager.HolesRefPosRow2 == null || _holesManager.HolesRefPosRow2.Count != 3)
            {
                Debug.LogWarning("SnakeHoleLevelBuilder: Hole reference transforms not properly set! Using fallback calculation.");
                return CalculateHolePositionFallback(column, row);
            }

            // Validate column index
            if (column < 0 || column >= 3)
            {
                Debug.LogWarning($"SnakeHoleLevelBuilder: Invalid column index: {column}, using column 0");
                column = 0;
            }

            // Validate reference transforms for this column
            if (_holesManager.HolesRefPosRow1[column] == null || _holesManager.HolesRefPosRow2[column] == null)
            {
                Debug.LogWarning($"SnakeHoleLevelBuilder: Reference transform missing for column {column}, using fallback");
                return CalculateHolePositionFallback(column, row);
            }

            // Get base position from row 0 reference (_holesRefPosRow1)
            Vector3 basePos = _holesManager.HolesRefPosRow1[column].position;

            // Calculate row delta from row 1 reference (_holesRefPosRow2)
            Vector3 rowDelta = _holesManager.HolesRefPosRow2[column].position - _holesManager.HolesRefPosRow1[column].position;

            // Calculate position: base + (rowDelta * row)
            // Row 0 uses row1 ref, row 1 uses row2 ref, row 2+ extrapolates forward
            Vector3 position = basePos + rowDelta * row;

            // Debug log for verification
            Debug.Log($"[GameplayHoles] Spawn hole col={column} row={row} worldPos={position}");

            return position;
        }

        public Vector3 SnakeOffsetPos()
        {
            Vector3 rowDelta = _holesManager.HolesRefPosRow2[0].position - _holesManager.HolesRefPosRow1[0].position;
            return rowDelta;
        }
        

        /// <summary>
        /// Fallback calculation if reference transforms are not available
        /// Uses default spacing (for backward compatibility)
        /// </summary>
        private Vector3 CalculateHolePositionFallback(int column, int row)
        {
            // Default spacing (can be made configurable)
            float columnSpacing = 2f; // Spacing between columns
            float rowSpacing = 1.5f; // Spacing between rows (vertical)
            float startX = -columnSpacing; // Left column
            float startY = 0f; // Top row
            float startZ = 0f; // Forward position

            float x = startX + column * columnSpacing;
            float y = startY - row * rowSpacing; // Rows go downward
            float z = startZ;

            Vector3 position = new Vector3(x, y, z);
            Debug.LogWarning($"[GameplayHoles] Using fallback position for col={column} row={row} worldPos={position}");
            return position;
        }

        /// <summary>
        /// [DEPRECATED] Initializes holes based on snake color counts
        /// Use InitializeGameplayHoles instead
        /// </summary>
        [System.Obsolete("Use InitializeGameplayHoles instead")]
        private void InitializeHolesFromSnakes(SnakeHoleLevelData levelData)
        {
            // Deprecated - holes now come from JSON
        }

        #endregion
    }
}

