using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ArrowsPuzzle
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

        [Header("References")]
        [SerializeField] private MapManager _mapManager;
        [SerializeField] private SnakeHoleCoordinator _coordinator;
        [SerializeField] private HolesManager _holesManager;
        [SerializeField] private StorageManager _storageManager;
        [SerializeField] private Transform _levelParent;
        [SerializeField] private Transform _wallsParent;
        [SerializeField] private Vector3 _gridOrigin = Vector3.zero;
        [SerializeField] private float _gridY = 0f;

        [Header("Color Library")]
        [SerializeField] private SnakeColorLibrary _colorLibrary;

        [Header("Settings")]
        [SerializeField] private bool _autoGenerateHoles = true;

        #endregion

        #region Private properties

        private List<SnakeEntity> _spawnedSnakes = new List<SnakeEntity>();
        private List<GameObject> _spawnedWalls = new List<GameObject>();
        private int[,] _occupancyMap;

        #endregion

        #region Public methods

        /// <summary>
        /// Builds the level from level data
        /// </summary>
        public void BuildLevel(SnakeHoleLevelData levelData, System.Action onComplete)
        {
            if (levelData == null)
            {
                Debug.LogError("SnakeHoleLevelBuilder: levelData is null!");
                onComplete?.Invoke();
                return;
            }

            StartCoroutine(_BuildLevelCoroutine(levelData, onComplete));
        }

        /// <summary>
        /// Clears all spawned objects and resets state
        /// </summary>
        public void ClearLevel()
        {
            // Destroy spawned snakes
            foreach (var snake in _spawnedSnakes)
            {
                if (snake != null)
                    Destroy(snake.gameObject);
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

            // Reset managers
            if (_mapManager != null)
            {
                _mapManager.ClearSnakes();
            }
        }

        #endregion

        #region Private methods

        private IEnumerator _BuildLevelCoroutine(SnakeHoleLevelData levelData, System.Action onComplete)
        {
            // Clear previous level
            ClearLevel();

            // Validate data
            if (!ValidateLevelData(levelData))
            {
                Debug.LogError("SnakeHoleLevelBuilder: Level data validation failed!");
                onComplete?.Invoke();
                yield break;
            }

            // Initialize occupancy map
            _occupancyMap = new int[levelData.rows, levelData.cols];

            // Calculate grid origin (center the grid)
            Vector3 gridOrigin = CalculateGridOrigin(levelData);

            // Spawn walls first (they block cells)
            yield return StartCoroutine(SpawnWalls(levelData, gridOrigin));

            // Validate no snake overlaps with walls
            if (!ValidateSnakePlacements(levelData))
            {
                Debug.LogError("SnakeHoleLevelBuilder: Snake/wall overlap detected!");
                onComplete?.Invoke();
                yield break;
            }

            // Spawn snakes
            yield return StartCoroutine(SpawnSnakes(levelData, gridOrigin));

            // Initialize holes based on snake colors
            if (_autoGenerateHoles && _holesManager != null)
            {
                InitializeHolesFromSnakes(levelData);
            }

            // Reset storage
            if (_storageManager != null)
            {
                // Storage is already initialized, just ensure it's reset
            }

            // Update MapManager
            if (_mapManager != null)
            {
                _mapManager.SetOccupancyMap(_occupancyMap, levelData.rows, levelData.cols);
            }

            onComplete?.Invoke();
        }

        /// <summary>
        /// Validates level data
        /// </summary>
        private bool ValidateLevelData(SnakeHoleLevelData levelData)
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
                    Debug.LogError($"SnakeHoleLevelBuilder: Snake {snake.snakeId} has invalid cells (need at least 2)!");
                    return false;
                }

                // Validate cells are within bounds
                foreach (var cell in snake.cells)
                {
                    if (cell.row < 0 || cell.row >= levelData.rows ||
                        cell.col < 0 || cell.col >= levelData.cols)
                    {
                        Debug.LogError($"SnakeHoleLevelBuilder: Snake {snake.snakeId} has cell out of bounds: ({cell.row}, {cell.col})");
                        return false;
                    }
                }

                // Validate cells are adjacent (optional but recommended)
                for (int i = 1; i < snake.cells.Count; i++)
                {
                    var prev = snake.cells[i - 1];
                    var curr = snake.cells[i];
                    int rowDiff = Mathf.Abs(curr.row - prev.row);
                    int colDiff = Mathf.Abs(curr.col - prev.col);
                    
                    if (rowDiff + colDiff != 1)
                    {
                        Debug.LogWarning($"SnakeHoleLevelBuilder: Snake {snake.snakeId} has non-adjacent cells at index {i}. This may cause issues.");
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Validates that no snake cells overlap with walls
        /// </summary>
        private bool ValidateSnakePlacements(SnakeHoleLevelData levelData)
        {
            // Convert WallData to GridPos for comparison
            HashSet<GridPos> wallPositions = new HashSet<GridPos>();
            foreach (var wall in levelData.walls)
            {
                wallPositions.Add(new GridPos(wall.row, wall.col));
            }

            foreach (var snake in levelData.snakes)
            {
                foreach (var cell in snake.cells)
                {
                    if (wallPositions.Contains(cell))
                    {
                        Debug.LogError($"SnakeHoleLevelBuilder: Snake {snake.snakeId} overlaps with wall at ({cell.row}, {cell.col})!");
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Calculates grid origin to center the grid
        /// </summary>
        private Vector3 CalculateGridOrigin(SnakeHoleLevelData levelData)
        {
            float totalWidth = levelData.cols * (levelData.cellSize + levelData.gap) - levelData.gap;
            float totalHeight = levelData.rows * (levelData.cellSize + levelData.gap) - levelData.gap;

            Vector3 origin = _gridOrigin;
            origin.x -= totalWidth * 0.5f;
            origin.z -= totalHeight * 0.5f; // Z is forward in 3D (XZ plane)
            origin.y = _gridY;

            return origin;
        }

        /// <summary>
        /// Converts grid position (row, col) to world position
        /// </summary>
        private Vector3 GridToWorld(GridPos gridPos, SnakeHoleLevelData levelData, Vector3 gridOrigin)
        {
            float x = gridOrigin.x + gridPos.col * (levelData.cellSize + levelData.gap) + levelData.cellSize * 0.5f;
            float z = gridOrigin.z + gridPos.row * (levelData.cellSize + levelData.gap) + levelData.cellSize * 0.5f;
            float y = gridOrigin.y;

            return new Vector3(x, y, z);
        }

        /// <summary>
        /// Spawns walls at wall positions
        /// </summary>
        private IEnumerator SpawnWalls(SnakeHoleLevelData levelData, Vector3 gridOrigin)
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
                if (wallData.row >= 0 && wallData.row < levelData.rows &&
                    wallData.col >= 0 && wallData.col < levelData.cols)
                {
                    _occupancyMap[wallData.row, wallData.col] = -1; // -1 = wall
                }

                // Spawn wall at cell center
                Vector3 worldPos = GridToWorld(new GridPos(wallData.row, wallData.col), levelData, gridOrigin);
                GameObject wall = Instantiate(_wallPrefab, parent);
                wall.transform.position = worldPos;
                _spawnedWalls.Add(wall);

                yield return null; // Yield every wall for performance
            }
        }

        /// <summary>
        /// Spawns all snakes using segment-based model (head/body/tail per cell)
        /// </summary>
        private IEnumerator SpawnSnakes(SnakeHoleLevelData levelData, Vector3 gridOrigin)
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
                GameObject snakeParentObj;
               // if (_snakeEntityPrefab != null)
               // {
                  //  snakeParentObj = Instantiate(_snakeEntityPrefab, parent);
                // }
               // else
                {
                    snakeParentObj = new GameObject($"Snake_{snakeData.snakeId}");
                    snakeParentObj.transform.SetParent(parent);
                }

                snakeParentObj.name = $"Snake_{snakeData.snakeId}";

                // Get or add SnakeEntity component
                SnakeEntity snakeEntity = snakeParentObj.GetComponent<SnakeEntity>();
                if (snakeEntity == null)
                {
                    snakeEntity = snakeParentObj.AddComponent<SnakeEntity>();
                }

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
                InitializeSnakeEntity(snakeEntity, snakeData.snakeId, colorIndexForEntity, snakeData.cells, 
                    headTransform, tailTransform, bodyTransforms);

                _spawnedSnakes.Add(snakeEntity);

                // Register in MapManager
                if (_mapManager != null)
                {
                    _mapManager.RegisterSnake(snakeEntity);
                }

                count++;
                if (count % 5 == 0)
                {
                    yield return null; // Yield every 5 snakes
                }
            }
        }

        /// <summary>
        /// Applies color to a segment renderer using MaterialPropertyBlock (avoids material instancing)
        /// </summary>
        private void ApplyColorToRenderer(GameObject segment, Color color)
        {
            Renderer[] renderers = segment.GetComponentsInChildren<Renderer>();
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();

            foreach (var renderer in renderers)
            {
                if (renderer != null)
                {
                    renderer.GetPropertyBlock(mpb);
                    mpb.SetColor("_Color", color);
                    mpb.SetColor("_BaseColor", color); // For URP/HDRP
                    renderer.SetPropertyBlock(mpb);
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
        /// Initializes SnakeEntity with cells and segment references
        /// </summary>
        private void InitializeSnakeEntity(SnakeEntity snakeEntity, int snakeId, int colorIndex, 
            List<GridPos> cells, Transform head, Transform tail, List<Transform> bodies)
        {
            // Convert GridPos cells to Vector2Int nodes for compatibility
            Vector2Int[] nodes = new Vector2Int[cells.Count];
            for (int i = 0; i < cells.Count; i++)
            {
                nodes[i] = new Vector2Int(cells[i].col, cells[i].row);
            }

            // Use SetData for basic initialization (colorIndex maps to ColorType)
            snakeEntity.SetData(snakeId, nodes, 0, colorIndex);

            // TODO: If SnakeEntity has InitializeFromCells method, call it here
            // For now, SetData should be sufficient as it sets _id, _colorIndex, _nodes, and _facingDirection
        }

        /// <summary>
        /// Initializes holes based on snake color counts
        /// </summary>
        private void InitializeHolesFromSnakes(SnakeHoleLevelData levelData)
        {
            if (_holesManager == null)
                return;

            // Count snakes per color index
            Dictionary<int, int> colorCounts = new Dictionary<int, int>();
            foreach (var snake in levelData.snakes)
            {
                // Handle backward compatibility
                int colorIndex = snake.colorIndex;
                if (colorIndex == 0 && snake.colorId != 0)
                {
                    colorIndex = snake.colorId;
                }
                
                if (colorCounts.ContainsKey(colorIndex))
                {
                    colorCounts[colorIndex]++;
                }
                else
                {
                    colorCounts[colorIndex] = 1;
                }
            }

            // Initialize holes (this would need a method in HolesManager)
            // For now, holes are manually configured in inspector
            // TODO: Add HolesManager.InitializeFromCounts(colorCounts) if needed
        }

        #endregion
    }
}

