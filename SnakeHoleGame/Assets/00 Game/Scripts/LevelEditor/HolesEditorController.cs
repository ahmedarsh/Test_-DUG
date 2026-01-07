using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace SnakeHole
{
    /// <summary>
    /// Manages hole editing in the runtime level editor
    /// Handles hole generation, placement, and validation
    /// </summary>
    public class HolesEditorController : MonoBehaviour
    {
        #region Serialize properties

        [Header("References")]
        [SerializeField] private SnakeGridManager _gridManager;
        [SerializeField] private SnakeColorLibrary _colorLibrary;

        [Header("Hole Preview")]
        [SerializeField] private GameObject _holePreviewPrefab;
        [SerializeField] private Transform _holesPreviewRoot;

        [Header("Hole Layout")]
        [SerializeField] private float _holesYOffset = 1.5f; // Offset above grid in Y direction (fallback only)
        [SerializeField] private float _holeRowSpacing = 1f; // Spacing between rows in Z direction (fallback only)

        [Header("Thresholds")]
        [SerializeField] private int[] _defaultHoleThresholds = new int[] { 20, 40, 60, 80 };
        [SerializeField] private int[] _defaultSnakeThresholds = new int[] { 20, 40, 60, 80 };
        
        [SerializeField] private List<Transform> holesRefPosRow1=new List<Transform>();
        [SerializeField] private List<Transform> holesRefPosRow2=new List<Transform>();

        #endregion

        #region Private properties

        private List<HoleData> _holes = new List<HoleData>();
        private List<GameObject> _holePreviewInstances = new List<GameObject>();
        private int _selectedHoleIndex = -1;
        private const int ColumnCount = 3;

        #endregion

        #region Public properties

        public List<HoleData> Holes => _holes;
        public int SelectedHoleIndex => _selectedHoleIndex;
        public int[] HoleThresholds => _defaultHoleThresholds;
        public int[] SnakeThresholds => _defaultSnakeThresholds;
        public SnakeColorLibrary ColorLibrary => _colorLibrary;

        #endregion

        #region Events

        /// <summary>
        /// Invoked whenever holes list changes or selection changes
        /// </summary>
        public event Action OnHolesChanged;

        #endregion

        #region Unity messages

        private void Awake()
        {
            if (_gridManager == null)
                _gridManager = FindObjectOfType<SnakeGridManager>();

            if (_colorLibrary == null && _gridManager != null)
                _colorLibrary = _gridManager.ColorLibrary;

            if (_holesPreviewRoot == null)
            {
                GameObject root = new GameObject("HolesPreviewRoot");
                _holesPreviewRoot = root.transform;
            }
        }

        #endregion

        #region Public methods - Hole generation

        /// <summary>
        /// Generates hole positions only (without colors) - used for Bus Mania pipeline
        /// Creates holes with default colorIndex=0, which will be overwritten by ApplyColorIndicesInOrder
        /// </summary>
        public void GenerateHolePositionsOnly(int totalHoles)
        {
            // CLEAR existing holes first
            _holes.Clear();
            _selectedHoleIndex = -1;

            if (totalHoles <= 0)
            {
                RebuildHolePreview();
                OnHolesChanged?.Invoke();
                return;
            }

            // Assign positions purely by index (row = index / 3, column = index % 3)
            for (int index = 0; index < totalHoles; index++)
            {
                int row = index / ColumnCount;
                int column = index % ColumnCount;
                _holes.Add(new HoleData
                {
                    row = row,
                    column = column,
                    colorIndex = 0, // Temporary - will be overwritten
                    colorId = 0 // Temporary - will be overwritten
                });
            }

            RebuildHolePreview();
            OnHolesChanged?.Invoke();
        }

        /// <summary>
        /// Auto-generates holes from snakes using color assignment algorithm
        /// </summary>
        public void GenerateHolesFromSnakes()
        {
            if (_gridManager == null)
            {
                Debug.LogError("GridManager not assigned!");
                return;
            }

            // CLEAR existing holes first
            _holes.Clear();
            _selectedHoleIndex = -1;

            // Get all snakes from grid manager
            var snakes = _gridManager.GetAllSnakes();
            if (snakes == null || snakes.Count == 0)
            {
                Debug.LogWarning("No snakes found to generate holes from!");
                RebuildHolePreview();
                OnHolesChanged?.Invoke();
                return;
            }

            // Count snakes per color index
            Dictionary<int, int> snakesPerColor = new Dictionary<int, int>();
            foreach (var snake in snakes)
            {
                int colorIndex = snake.colorIndex;
                if (!snakesPerColor.ContainsKey(colorIndex))
                    snakesPerColor[colorIndex] = 0;
                snakesPerColor[colorIndex]++;
            }

            int totalSnakes = snakes.Count;

            // Get color order (sorted by colorIndex or use color library order)
            List<int> colorOrder = GetColorOrder(snakesPerColor.Keys.ToList());

            // STEP 1: Build holeColorQueue - a list of colorIndices in the required order
            // This decouples color assignment from position assignment
            List<int> holeColorQueue = new List<int>();

            // Calculate thresholds
            int threshold20 = Mathf.RoundToInt(totalSnakes * _defaultHoleThresholds[0] / 100f);
            int threshold40 = Mathf.RoundToInt(totalSnakes * _defaultHoleThresholds[1] / 100f);
            int threshold60 = Mathf.RoundToInt(totalSnakes * _defaultHoleThresholds[2] / 100f);
            int threshold80 = Mathf.RoundToInt(totalSnakes * _defaultHoleThresholds[3] / 100f);

            int queueIndex = 0;
            int colorsUsed = 0;

            // First 20%: first 4 colors
            int first20Count = Mathf.Min(threshold20, totalSnakes);
            for (int i = 0; i < first20Count && colorsUsed < 4 && colorsUsed < colorOrder.Count; i++)
            {
                int colorIndex = colorOrder[colorsUsed];
                int holesForColor = snakesPerColor.ContainsKey(colorIndex) ? snakesPerColor[colorIndex] : 0;
                
                for (int j = 0; j < holesForColor && queueIndex < first20Count; j++)
                {
                    holeColorQueue.Add(colorIndex);
                    queueIndex++;
                }
                
                if (holesForColor > 0)
                    colorsUsed++;
            }

            // 20-40%: add 5th color
            if (colorsUsed < colorOrder.Count && queueIndex < threshold40)
            {
                int colorIndex = colorOrder[Mathf.Min(colorsUsed, colorOrder.Count - 1)];
                int holesForColor = snakesPerColor.ContainsKey(colorIndex) ? snakesPerColor[colorIndex] : 0;
                int remaining = threshold40 - queueIndex;
                
                for (int j = 0; j < Mathf.Min(holesForColor, remaining) && queueIndex < threshold40; j++)
                {
                    holeColorQueue.Add(colorIndex);
                    queueIndex++;
                }
                
                if (holesForColor > 0 && colorsUsed < 4)
                    colorsUsed++;
            }

            // 40-60%: add 6th color
            if (colorsUsed < colorOrder.Count && queueIndex < threshold60)
            {
                int colorIndex = colorOrder[Mathf.Min(colorsUsed, colorOrder.Count - 1)];
                int holesForColor = snakesPerColor.ContainsKey(colorIndex) ? snakesPerColor[colorIndex] : 0;
                int remaining = threshold60 - queueIndex;
                
                for (int j = 0; j < Mathf.Min(holesForColor, remaining) && queueIndex < threshold60; j++)
                {
                    holeColorQueue.Add(colorIndex);
                    queueIndex++;
                }
                
                if (holesForColor > 0 && colorsUsed < 5)
                    colorsUsed++;
            }

            // 60-80%: add 7th color
            if (colorsUsed < colorOrder.Count && queueIndex < threshold80)
            {
                int colorIndex = colorOrder[Mathf.Min(colorsUsed, colorOrder.Count - 1)];
                int holesForColor = snakesPerColor.ContainsKey(colorIndex) ? snakesPerColor[colorIndex] : 0;
                int remaining = threshold80 - queueIndex;
                
                for (int j = 0; j < Mathf.Min(holesForColor, remaining) && queueIndex < threshold80; j++)
                {
                    holeColorQueue.Add(colorIndex);
                    queueIndex++;
                }
                
                if (holesForColor > 0 && colorsUsed < 6)
                    colorsUsed++;
            }

            // 80-100%: add 8th color and fill remaining
            while (queueIndex < totalSnakes && colorsUsed < colorOrder.Count)
            {
                int colorIndex = colorOrder[Mathf.Min(colorsUsed, colorOrder.Count - 1)];
                int holesForColor = snakesPerColor.ContainsKey(colorIndex) ? snakesPerColor[colorIndex] : 0;
                
                for (int j = 0; j < holesForColor && queueIndex < totalSnakes; j++)
                {
                    holeColorQueue.Add(colorIndex);
                    queueIndex++;
                }
                
                colorsUsed++;
            }

            // Ensure we have exactly totalSnakes colorIndices in queue
            while (holeColorQueue.Count < totalSnakes)
            {
                int colorIndex = colorOrder[Mathf.Min(colorsUsed - 1, colorOrder.Count - 1)];
                holeColorQueue.Add(colorIndex);
            }

            // STEP 2: Assign positions purely by index (row = index / 3, column = index % 3)
            // This ensures holes fill columns first within each row, then move to next row
            List<HoleData> generatedHoles = new List<HoleData>();
            for (int index = 0; index < holeColorQueue.Count; index++)
            {
                int row = index / ColumnCount;
                int column = index % ColumnCount;
                int colorIndex = holeColorQueue[index];
                generatedHoles.Add(new HoleData
                {
                    row = row,
                    column = column,
                    colorIndex = colorIndex,
                    colorId = colorIndex // Sync colorId for backward compatibility
                });
            }

            // NO SORTING - positions are already in correct order
            _holes = generatedHoles;
            RebuildHolePreview();
            OnHolesChanged?.Invoke();

            // Debug log first 10 holes
            int logCount = Mathf.Min(10, _holes.Count);
            for (int i = 0; i < logCount; i++)
            {
                Debug.Log($"Hole {i}: row={_holes[i].row} col={_holes[i].column} colorIndex={_holes[i].colorIndex}");
            }

            Debug.Log($"Generated {_holes.Count} holes from {totalSnakes} snakes (totalSnakes={totalSnakes}, holes.Count={_holes.Count})");
        }

        private List<int> GetColorOrder(List<int> usedColorIndices)
        {
            // Sort by colorIndex for consistent ordering
            usedColorIndices.Sort();
            return usedColorIndices;
        }

        #endregion

        #region Public methods - Manual editing

        /// <summary>
        /// Updates the color index of a hole at the given index
        /// </summary>
        public void UpdateHoleColor(int holeIndex, int colorIndex)
        {
            if (holeIndex < 0 || holeIndex >= _holes.Count)
            {
                Debug.LogWarning($"Invalid hole index: {holeIndex}");
                return;
            }

            _holes[holeIndex].colorIndex = colorIndex;
            _holes[holeIndex].colorId = colorIndex; // Sync colorId for backward compatibility
            RebuildHolePreview();
            OnHolesChanged?.Invoke();
        }

        [System.Obsolete("Use UpdateHoleColor with colorIndex instead")]
        public void UpdateHoleColor(int holeIndex, int colorId, bool legacy)
        {
            UpdateHoleColor(holeIndex, colorId);
        }

        /// <summary>
        /// Updates the color index of the currently selected hole
        /// </summary>
        public void UpdateSelectedHoleColor(int colorIndex)
        {
            if (_selectedHoleIndex >= 0 && _selectedHoleIndex < _holes.Count)
            {
                UpdateHoleColor(_selectedHoleIndex, colorIndex);
            }
        }

        [System.Obsolete("Use UpdateSelectedHoleColor with colorIndex instead")]
        public void UpdateSelectedHoleColor(int colorId, bool legacy)
        {
            UpdateSelectedHoleColor(colorId);
        }

        /// <summary>
        /// Adds a new hole at the end
        /// </summary>
        public void AddHole(int colorIndex = 0)
        {
            // Next hole index in the queue
            int index = _holes.Count;

            int row = index / ColumnCount;      // 0..N
            int column = index % ColumnCount;   // 0..2

            _holes.Add(new HoleData
            {
                row = row,
                column = column,
                colorIndex = colorIndex,
                colorId = colorIndex // Sync colorId for backward compatibility
            });

            // Optional: auto-select the newly added hole
            _selectedHoleIndex = _holes.Count - 1;

            RebuildHolePreview();
            OnHolesChanged?.Invoke();

            Debug.Log($"AddHole: index={index} => row={row} col={column} colorIndex={colorIndex} holesCount={_holes.Count}");
        }
        /// <summary>
        /// Removes a hole at the given index, or removes the last hole if index is -1
        /// </summary>
        public void RemoveHole(int holeIndex = -1)
        {
            if (_holes.Count == 0)
                return;

            if (holeIndex < 0)
                holeIndex = _holes.Count - 1;

            if (holeIndex >= 0 && holeIndex < _holes.Count)
            {
                _holes.RemoveAt(holeIndex);
                if (_selectedHoleIndex == holeIndex)
                    _selectedHoleIndex = -1;
                else if (_selectedHoleIndex > holeIndex)
                    _selectedHoleIndex--;
                RebuildHolePreview();
                OnHolesChanged?.Invoke();
            }
        }

        /// <summary>
        /// Selects a hole for editing
        /// </summary>
        public void SelectHole(int holeIndex)
        {
            if (holeIndex >= 0 && holeIndex < _holes.Count)
            {
                _selectedHoleIndex = holeIndex;
            }
            else
            {
                _selectedHoleIndex = -1;
            }
            OnHolesChanged?.Invoke();
        }

        /// <summary>
        /// Clears all holes
        /// </summary>
        public void ClearAllHoles()
        {
            _holes.Clear();
            _selectedHoleIndex = -1;
            RebuildHolePreview();
            OnHolesChanged?.Invoke();
        }

        #endregion

        #region Public methods - Validation

        /// <summary>
        /// Validates that hole counts match snake counts per color
        /// </summary>
        public bool ValidateHolesMatchSnakes(out Dictionary<int, string> validationErrors)
        {
            validationErrors = new Dictionary<int, string>();

            if (_gridManager == null)
            {
                validationErrors[-1] = "GridManager not assigned";
                return false;
            }

            var snakes = _gridManager.GetAllSnakes();
            if (snakes == null)
            {
                validationErrors[-1] = "Could not retrieve snakes";
                return false;
            }

            // Count snakes per color index
            Dictionary<int, int> snakesPerColor = new Dictionary<int, int>();
            foreach (var snake in snakes)
            {
                int colorIndex = snake.colorIndex;
                if (!snakesPerColor.ContainsKey(colorIndex))
                    snakesPerColor[colorIndex] = 0;
                snakesPerColor[colorIndex]++;
            }

            // Count holes per color index
            Dictionary<int, int> holesPerColor = new Dictionary<int, int>();
            foreach (var hole in _holes)
            {
                if (hole.column < 0 || hole.column >= ColumnCount)
                {
                    validationErrors[-1] = $"Invalid hole column: {hole.column} (must be 0-2)";
                    return false;
                }

                if (hole.row < 0)
                {
                    validationErrors[-1] = $"Invalid hole row: {hole.row} (must be >= 0)";
                    return false;
                }

                if (!holesPerColor.ContainsKey(hole.colorIndex))
                    holesPerColor[hole.colorIndex] = 0;
                holesPerColor[hole.colorIndex]++;
            }

            // Check for mismatches
            bool isValid = true;

            // Check all colors that have snakes
            foreach (var kvp in snakesPerColor)
            {
                int colorIndex = kvp.Key;
                int snakeCount = kvp.Value;
                int holeCount = holesPerColor.ContainsKey(colorIndex) ? holesPerColor[colorIndex] : 0;

                // Get color type name for better error message
                string colorName = colorIndex.ToString();
                if (_colorLibrary != null)
                {
                    try
                    {
                        ColorType colorType = _colorLibrary.GetColorTypeByIndex(colorIndex);
                        colorName = colorType.ToString();
                    }
                    catch { }
                }

                if (snakeCount != holeCount)
                {
                    validationErrors[colorIndex] = $"Color {colorName} (index {colorIndex}): {snakeCount} snakes but {holeCount} holes";
                    isValid = false;
                }
            }

            // Check if holes exist but no snakes
            if (_holes.Count > 0 && snakes.Count == 0)
            {
                validationErrors[-1] = "Holes exist but no snakes found";
                isValid = false;
            }

            // Check if snakes exist but no holes
            if (snakes.Count > 0 && _holes.Count == 0)
            {
                validationErrors[-1] = "Snakes exist but no holes found";
                isValid = false;
            }

            return isValid;
        }

        #endregion

        #region Public methods - Data management

        /// <summary>
        /// Applies color indices to holes in order (Bus Mania pipeline)
        /// Validates count and updates all HoleData.colorIndex and colorId
        /// </summary>
        public void ApplyColorIndicesInOrder(List<int> colorIndices)
        {
            if (colorIndices == null || colorIndices.Count == 0)
            {
                Debug.LogWarning("[HolesEditorController] ApplyColorIndicesInOrder: colorIndices is empty");
                return;
            }

            int holesCount = _holes.Count;
            int colorsCount = colorIndices.Count;

            if (holesCount != colorsCount)
            {
                Debug.LogWarning($"[HolesEditorController] ApplyColorIndicesInOrder: Mismatch - holes={holesCount}, colors={colorsCount}. Using min.");
            }

            int count = Mathf.Min(holesCount, colorsCount);
            for (int i = 0; i < count; i++)
            {
                _holes[i].colorIndex = colorIndices[i];
                _holes[i].colorId = colorIndices[i]; // Sync for backward compatibility
            }

            RebuildHolePreview();
            OnHolesChanged?.Invoke();

            Debug.Log($"[HolesEditorController] Applied {count} color indices to holes");
        }

        /// <summary>
        /// Sets holes from loaded data
        /// Ensures each HoleData has valid colorIndex and syncs colorId for backward compatibility
        /// </summary>
        public void SetHoles(List<HoleData> holes)
        {
            _holes = new List<HoleData>(holes);
            
            // Ensure all holes have valid colorIndex and sync colorId for backward compatibility
            foreach (var hole in _holes)
            {
                // If colorIndex is invalid but colorId exists (legacy data), use colorId
                if (hole.colorIndex < 0 && hole.colorId >= 0)
                {
                    hole.colorIndex = hole.colorId;
                }
                
                // Sync colorId with colorIndex for backward compatibility
                hole.colorId = hole.colorIndex;
            }
            
            // Sort by row then column
            _holes.Sort((a, b) =>
            {
                if (a.row != b.row)
                    return a.row.CompareTo(b.row);
                return a.column.CompareTo(b.column);
            });
            _selectedHoleIndex = -1;
            RebuildHolePreview();
            OnHolesChanged?.Invoke();
        }

        /// <summary>
        /// Gets all holes for saving
        /// </summary>
        public List<HoleData> GetHoles()
        {
            return new List<HoleData>(_holes);
        }

        #endregion

        #region Private methods - Visual

        /// <summary>
        /// Rebuilds the visual preview of holes in the scene
        /// </summary>
        private void RebuildHolePreview()
        {
            // Clear existing previews
            foreach (var instance in _holePreviewInstances)
            {
                if (instance != null)
                    Destroy(instance);
            }
            _holePreviewInstances.Clear();

            if (_holePreviewPrefab == null)
            {
                Debug.LogWarning("Hole preview prefab not assigned!");
                return;
            }

            // Create preview instances using for loop to get correct index
            for (int i = 0; i < _holes.Count; i++)
            {
                var holeData = _holes[i];
                Vector3 position = CalculateHolePosition(holeData.column, holeData.row);
                GameObject instance = Instantiate(_holePreviewPrefab, _holesPreviewRoot);
                instance.transform.position = position;

                // Initialize Hole component if it exists (for gameplay compatibility)
                Hole holeComponent = instance.GetComponent<Hole>();
                if (holeComponent != null)
                {
                    holeComponent.Initialize(holeData.colorIndex, holeData.column, holeData.row,_colorLibrary);
                }

                // Apply color visuals using SnakeColorLibrary
                if (_colorLibrary != null && holeData.colorIndex >= 0)
                {
                    ColorType colorType = _colorLibrary.GetColorTypeByIndex(holeData.colorIndex);
                    Color color = _colorLibrary.GetUnityColor(colorType);
                    Material material = _colorLibrary.GetMaterial(colorType);
                    
                    var renderers = instance.GetComponentsInChildren<Renderer>();
                    foreach (var renderer in renderers)
                    {
                        if (renderer == null) continue;

                        if (material != null)
                        {
                            // Use MaterialPropertyBlock to avoid shared material issues
                            MaterialPropertyBlock propBlock = new MaterialPropertyBlock();
                            renderer.GetPropertyBlock(propBlock);
                            propBlock.SetColor("_Color", color);
                            renderer.SetPropertyBlock(propBlock);
                            
                            // Also set material instance if needed
                            if (renderer.sharedMaterial == material)
                            {
                                renderer.material = material; // Creates instance
                            }
                        }
                        else if (renderer.material != null)
                        {
                            // Create material instance to avoid shared material issues
                            if (renderer.sharedMaterial == renderer.material)
                            {
                                renderer.material = new Material(renderer.material);
                            }
                            renderer.material.color = color;
                        }
                    }
                }
                else if (holeData.colorIndex < 0)
                {
                    Debug.LogWarning($"[HolesEditorController] Hole {i} has invalid colorIndex: {holeData.colorIndex}");
                }

                // Add hole slot component for selection
                HoleSlotPreview slot = instance.GetComponent<HoleSlotPreview>();
                if (slot == null)
                    slot = instance.AddComponent<HoleSlotPreview>();
                slot.Initialize(i, holeData.colorIndex, this);

                _holePreviewInstances.Add(instance);
            }
        }

        /// <summary>
        /// Calculates world position for a hole using reference transforms
        /// Holes are placed using reference positions for row 0 and row 1, then extrapolated in Z direction
        /// </summary>
        private Vector3 CalculateHolePosition(int column, int row)
        {
            // Validate reference transforms
            if (holesRefPosRow1 == null || holesRefPosRow1.Count != 3 ||
                holesRefPosRow2 == null || holesRefPosRow2.Count != 3)
            {
                Debug.LogWarning("Hole reference transforms not properly set! Using fallback calculation.");
                return CalculateHolePositionFallback(column, row);
            }

            // Validate column index
            if (column < 0 || column >= 3)
            {
                Debug.LogWarning($"Invalid column index: {column}, using column 0");
                column = 0;
            }

            // Validate reference transforms for this column
            if (holesRefPosRow1[column] == null || holesRefPosRow2[column] == null)
            {
                Debug.LogWarning($"Reference transform missing for column {column}, using fallback");
                return CalculateHolePositionFallback(column, row);
            }

            // Get base position from row 0 reference (holesRefPosRow1)
            Vector3 basePos = holesRefPosRow1[column].position;

            // Calculate row delta from row 1 reference (holesRefPosRow2)
            Vector3 rowDelta = holesRefPosRow2[column].position - holesRefPosRow1[column].position;

            // Calculate position: base + (rowDelta * row)
            // Row 0 uses row1 ref, row 1 uses row2 ref, row 2+ extrapolates forward in Z
            return basePos + rowDelta * row;
        }

        /// <summary>
        /// Fallback calculation if reference transforms are not available
        /// Uses grid-based positioning
        /// </summary>
        private Vector3 CalculateHolePositionFallback(int column, int row)
        {
            if (_gridManager == null)
            {
                Debug.LogWarning("GridManager not assigned, using default position");
                return Vector3.zero;
            }

            // Get grid dimensions
            int cols = _gridManager.Cols;
            int rows = _gridManager.Rows;
            float cellSize = _gridManager.CellSize;
            float gap = _gridManager.Gap;

            // Get grid root transform position (if grid is offset from origin)
            Vector3 gridOrigin = Vector3.zero;
            if (_gridManager.GridRoot != null)
            {
                gridOrigin = _gridManager.GridRoot.position;
            }
            else if (_gridManager.transform != null)
            {
                gridOrigin = _gridManager.transform.position;
            }

            // Calculate grid width
            float gridWidth = cols * (cellSize + gap) - gap;
            float gridCenterX = gridOrigin.x + gridWidth * 0.5f;

            // Calculate column X positions (left third, center, right third)
            float columnX;
            if (column == 0)
                columnX = gridCenterX - gridWidth * 0.25f;
            else if (column == 1)
                columnX = gridCenterX;
            else // column == 2
                columnX = gridCenterX + gridWidth * 0.25f;

            // Calculate base Z position (top of grid + offset)
            // Assuming grid is on XZ plane, with rows increasing in Z direction
            float gridTopZ = gridOrigin.z + rows * (cellSize + gap) - gap;
            float holeZ = gridTopZ + _holesYOffset;

            // Keep Y constant (no stacking in Y)
            float holeY = gridOrigin.y;

            // Rows extend in Z direction
            holeZ += row * _holeRowSpacing;

            return new Vector3(columnX, holeY, holeZ);
        }

        #endregion
    }

    /// <summary>
    /// Component attached to hole preview instances for selection
    /// </summary>
    public class HoleSlotPreview : MonoBehaviour
    {
        private int _holeIndex;
        private int _colorIndex; // Index in ColorLibrary (maps to ColorType)
        private HolesEditorController _controller;

        public void Initialize(int holeIndex, int colorIndex, HolesEditorController controller)
        {
            _holeIndex = holeIndex;
            _colorIndex = colorIndex;
            _controller = controller;
        }

        [System.Obsolete("Use Initialize with colorIndex instead")]
        public void Initialize(int holeIndex, int colorId, HolesEditorController controller, bool legacy)
        {
            Initialize(holeIndex, colorId, controller);
        }

        private void OnMouseDown()
        {
            if (_controller != null)
            {
                _controller.SelectHole(_holeIndex);
            }
        }
    }
}

