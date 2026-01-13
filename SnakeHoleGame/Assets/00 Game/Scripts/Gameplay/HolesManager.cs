using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using VInspector;

namespace SnakeHole
{
    /// <summary>
    /// Manages 3 columns of holes, handles top-row availability and column shifting
    /// </summary>
    public class HolesManager : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private Hole _holePrefab;

        [SerializeField] private Transform _holesParent;

        [SerializeField] private List<HoleConfig> _holeConfigs = new List<HoleConfig>();

        [Header("Color Library")]
        [SerializeField] private SnakeColorLibrary _colorLibrary;
        [SerializeField] private float slideDuration = 0.15f;
        
        [SerializeField] private bool _debugLogs = false; // Toggle debug logs 


        [Tooltip("Reference transforms for row 0 (top row) - one per column (size 3)")]
       [Foldout("Hole Positioning Reference Transforms")] [SerializeField] private List<Transform> _holesRefPosRow1 = new List<Transform>();
        [Tooltip("Reference transforms for row 1 (second row) - one per column (size 3)")]
        [Foldout("Hole Positioning Reference Transforms")][SerializeField] private List<Transform> _holesRefPosRow2 = new List<Transform>();

        
        #endregion

        #region Private properties

        private const int ColumnCount = 3;

        private List<List<Hole>> _columns = new List<List<Hole>>();

        private Dictionary<Hole, bool> _reservedHoles = new Dictionary<Hole, bool>();

        /// <summary>
        /// List of usable holes (only first-row holes, one per column)
        /// This is the source of truth for hole matching - snakes only match from this list
        /// </summary>
        private List<Hole> _usableHoles = new List<Hole>();

        #endregion

        #region Public properties
        public List<Transform> HolesRefPosRow1 => _holesRefPosRow1;
        public List<Transform> HolesRefPosRow2 => _holesRefPosRow2;

        /// <summary>
        /// Total number of holes remaining (all rows)
        /// </summary>
        public int TotalHolesRemaining
        {
            get
            {
                int count = 0;
                foreach (var column in _columns)
                {
                    count += column.Count;
                }
                return count;
            }
        }

        #endregion

        #region Unity messages

        private void Awake()
        {
            InitializeColumns();
        }

        #endregion

        #region Private methods

        private void InitializeColumns()
        {
         index = 0;
            _columns.Clear();
            _usableHoles.Clear();
            for (int i = 0; i < ColumnCount; i++)
            {
                _columns.Add(new List<Hole>());
            }

            // Create holes from config
            if (_holeConfigs != null && _holeConfigs.Count > 0)
            {
                foreach (var config in _holeConfigs)
                {
                    if (config.ColumnIndex >= 0 && config.ColumnIndex < ColumnCount)
                    {
                        CreateHole(config.ColorIndex, config.ColumnIndex, config.RowIndex, config.Position);
                    }
                }
            }

            // Initialize usable holes list with all first-row holes
            InitializeUsableHoles();
        }

        /// <summary>
        /// Initializes the usable holes list with all first-row holes (one per column)
        /// Only adds holes that are actually at row 0
        /// </summary>
        private void InitializeUsableHoles()
        {
            _usableHoles.Clear();
            for (int col = 0; col < ColumnCount; col++)
            {
                Hole topHole = GetTopHoleInColumn(col);
                if (topHole != null && topHole.gameObject.activeSelf && topHole.RowIndex == 0)
                {
                    _usableHoles.Add(topHole);
                    if (_debugLogs)
                    {
                        Debug.Log($"[HolesManager] Added hole {topHole.name} (ColorIndex: {topHole.ColorIndex}, Column: {col}) to usable holes list");
                    }
                }
            }
            if (_debugLogs)
            {
                Debug.Log($"[HolesManager] Initialized usable holes list with {_usableHoles.Count} holes");
            }
        }

        private int index = 0;
        private void CreateHole(int colorIndex, int columnIndex, int rowIndex, Vector3 position)
        {
            if (_holePrefab == null)
            {
                Debug.LogError("Hole prefab is not assigned!");
                return;
            }

            Transform parent = _holesParent != null ? _holesParent : transform;
            Hole hole = Instantiate(_holePrefab, parent);
            
            // Position is in world space (from CalculateHolePosition using reference transforms)
            // Unity automatically converts world position to local when parent exists
            hole.transform.position = position;
            hole.name = "Hole_" + index;
            index++;
            hole.Initialize(colorIndex, columnIndex, rowIndex,_colorLibrary);
            
            // Apply color to hole materials after initialization
            ApplyColorToHole(hole, colorIndex);
            
            // Ensure column list is large enough
            while (_columns[columnIndex].Count <= rowIndex)
            {
                _columns[columnIndex].Add(null);
            }
            
            _columns[columnIndex][rowIndex] = hole;
        }

        /// <summary>
        /// Applies color to all renderers in the hole prefab using SnakeColorLibrary
        /// </summary>
        private void ApplyColorToHole(Hole hole, int colorIndex)
        {
            if (hole == null || colorIndex < 0)
            {
                return;
            }

            // Get color library (use assigned one or try to find it)
            SnakeColorLibrary colorLibrary = _colorLibrary;
            if (colorLibrary == null)
            {
                colorLibrary = FindObjectOfType<SnakeColorLibrary>();
                if (colorLibrary == null)
                {
                    Debug.LogWarning("HolesManager: SnakeColorLibrary not assigned and not found in scene. Cannot apply hole colors.");
                    return;
                }
            }

            try
            {
                ColorType colorType = colorLibrary.GetColorTypeByIndex(colorIndex);
                Color color = colorLibrary.GetUnityColor(colorType);
                Material material = colorLibrary.GetMaterial(colorType);

                var renderers = hole.GetComponentsInChildren<Renderer>();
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
                        Material instanceMaterial = renderer.material;
                        instanceMaterial.color = color;
                        renderer.material = instanceMaterial;
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"HolesManager: Failed to apply color {colorIndex} to hole: {e.Message}");
            }
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Gets the top hole of a specific color index, if available
        /// Only checks from usable holes list (first-row holes)
        /// </summary>
        public Hole GetTopHoleByColor(int colorIndex)
        {
            // Clean up any inactive, null, or reserved holes from usable list first
            _usableHoles.RemoveAll(h => h == null || !h.gameObject.activeSelf || h.IsReserved);
            
            // Only check from usable holes list (first-row holes)
            foreach (var hole in _usableHoles)
            {
                if (hole != null && hole.gameObject.activeSelf && 
                    hole.ColorIndex == colorIndex && !hole.IsReserved)
                {
                    return hole;
                }
            }
            return null;
        }

        [System.Obsolete("Use GetTopHoleByColor with colorIndex instead")]
        public Hole GetTopHoleByColor(int colorId, bool legacy)
        {
            return GetTopHoleByColor(colorId);
        }

        /// <summary>
        /// Gets the top hole in a specific column
        /// </summary>
        private Hole GetTopHoleInColumn(int columnIndex)
        {
            if (columnIndex < 0 || columnIndex >= ColumnCount)
                return null;

            var column = _columns[columnIndex];
            for (int i = 0; i < column.Count; i++)
            {
                if (column[i] != null && column[i].gameObject.activeSelf)
                {
                    return column[i];
                }
            }
            return null;
        }

        /// <summary>
        /// Attempts to reserve a top hole of matching color index.
        /// Only works with settled row0 holes (holes that are in _usableHoles after slide animation completes).
        /// Removes the hole from usable holes list when reserved (before snake starts moving).
        /// Does NOT expose any next hole - that happens after slide animation completes via OnTopHoleReady.
        /// </summary>
        public bool TryReserveTopHole(int colorIndex, out Hole reservedHole)
        {
            reservedHole = null;
            
            // Clean up reserved holes from usable list first
            _usableHoles.RemoveAll(h => h == null || !h.gameObject.activeSelf || h.IsReserved);
            
            // GetTopHoleByColor only returns holes from _usableHoles (settled row0 holes)
            Hole topHole = GetTopHoleByColor(colorIndex);
            
            if (topHole != null && !topHole.IsReserved)
            {
                topHole.Reserve();
                _reservedHoles[topHole] = true;
                
                // Remove from usable holes list when reserved (before snake starts moving)
                _usableHoles.Remove(topHole);
                
                if (_debugLogs)
                {
                    Debug.Log($"[HolesManager] TryReserveTopHole: Reserved hole {topHole.name} (ColorIndex: {colorIndex}, Column: {topHole.ColumnIndex}) for snake. Removed from usable list. Remaining usable: {_usableHoles.Count}");
                }
                
                reservedHole = topHole;
                return true;
            }
            
            if (_debugLogs)
            {
                Debug.Log($"[HolesManager] TryReserveTopHole: No available hole for ColorIndex: {colorIndex}. Usable holes: {_usableHoles.Count}");
            }
            return false;
        }

        /// <summary>
        /// [OBSOLETE] Use TryReserveTopHole instead.
        /// This method is kept for backward compatibility but should not be used.
        /// </summary>
        [System.Obsolete("Use TryReserveTopHole instead. Holes are only available after slide animation completes.")]
        public bool TryReserveTopHoleAndExposeNext(int colorIndex, out Hole reservedHole)
        {
            reservedHole = null;
            
            // Clean up reserved holes from usable list first
            _usableHoles.RemoveAll(h => h == null || !h.gameObject.activeSelf || h.IsReserved);
            
            Hole topHole = GetTopHoleByColor(colorIndex);
            
            if (topHole != null && !topHole.IsReserved)
            {
                int columnIndex = topHole.ColumnIndex;
                int rowIndex = topHole.RowIndex;
                
                // Reserve the hole
                topHole.Reserve();
                _reservedHoles[topHole] = true;
                
                // Remove from usable holes list (before snake starts moving)
                _usableHoles.Remove(topHole);
                
                if (_debugLogs)
                {
                    Debug.Log($"[HolesManager] Reserved hole {topHole.name} (ColorIndex: {colorIndex}, Column: {columnIndex}, Row: {rowIndex}), removed from usable list.");
                }
                
                // DO NOT expose next hole here - it will be exposed after slide animation completes
                // This prevents early dispatch of stored snakes before the hole visually reaches row0
                
                reservedHole = topHole;
                return true;
            }
            
            if (_debugLogs)
            {
                Debug.Log($"[HolesManager] No available hole for ColorIndex: {colorIndex}. Usable holes: {_usableHoles.Count} (colors: {string.Join(", ", _usableHoles.Select(h => h.ColorIndex))})");
            }
            return false;
        }

        /// <summary>
        /// Releases a reservation on a hole (for cancellation scenarios)
        /// Adds the hole back to usable list if it's still logically at row 0
        /// </summary>
        public void ReleaseReservation(Hole hole)
        {
            if (hole == null || !_reservedHoles.ContainsKey(hole))
                return;

            hole.UnReserve();
            _reservedHoles.Remove(hole);

            // Add back to usable list if still at row 0 and not consumed
            if (hole.RowIndex == 0 && hole.gameObject.activeSelf && !_usableHoles.Contains(hole))
            {
                _usableHoles.Add(hole);
                Debug.Log($"[HolesManager] Released reservation on hole {hole.name}, added back to usable list.");
            }
        }

        /// <summary>
        /// Consumes a reserved hole (removes it and shifts the column)
        /// Does NOT add next hole to usable list here - that happens after slide animation completes
        /// </summary>
        public void ConsumeReservedHole(Hole hole)
        {
            if (hole == null)
                return;

            if (!_reservedHoles.ContainsKey(hole))
            {
                Debug.LogWarning($"Attempted to consume non-reserved hole: {hole.name}");
                return;
            }

            // Store the color index before removing the hole
            int consumedColorIndex = hole.ColorIndex;

            int columnIndex = hole.ColumnIndex;
            if (columnIndex < 0 || columnIndex >= ColumnCount)
                return;

            var column = _columns[columnIndex];
            
            // Find and remove the hole from the column
            int rowIndex = -1;
            for (int i = 0; i < column.Count; i++)
            {
                if (column[i] == hole)
                {
                    rowIndex = i;
                    break;
                }
            }

            if (rowIndex >= 0)
            {
                if (_debugLogs)
                {
                    Debug.Log($"[HolesManager] ConsumeReservedHole: Starting shift for column {columnIndex}, removed row {rowIndex}");
                }
                
                // Remove hole from list
                column[rowIndex] = null;
                
                // Shift column: move all holes above down by one row with smooth animation
                // The new top hole will be added to usable list AFTER animation completes
                StartCoroutine(ShiftColumnDown(column, columnIndex, rowIndex));

                // Clean up null entries at the end
                while (column.Count > 0 && column[column.Count - 1] == null)
                {
                    column.RemoveAt(column.Count - 1);
                }
            }

            _reservedHoles.Remove(hole);

            // Fire legacy event (for bookkeeping, not for dispatch)
            OnHoleConsumed?.Invoke(consumedColorIndex);
        }

        /// <summary>
        /// Event fired when a hole is consumed (legacy, for bookkeeping only)
        /// </summary>
        public System.Action<int> OnHoleConsumed;
        
        /// <summary>
        /// Event fired when a top hole becomes ready/usable AFTER slide animation completes
        /// This is the correct event to use for dispatching stored snakes
        /// </summary>
        public System.Action<int> OnTopHoleReady;

        /// <summary>
        /// Smoothly animates holes sliding down in a column after a hole is consumed
        /// </summary>
        private IEnumerator ShiftColumnDown(List<Hole> column, int columnIndex, int removedRowIndex)
        {
            // Calculate the distance to slide (one row height)
            // Assuming holes are spaced vertically - adjust based on your layout
            float slideDistance = 1f; // Adjust based on your hole spacing
            
           Vector3 offSetPos= GameManager.Instance.levelBuilder.SnakeOffsetPos();
           
           print(offSetPos);
           
            // Collect all holes that need to slide
            List<Hole> holesToSlide = new List<Hole>();
            List<Vector3> targetPositions = new List<Vector3>();
            
            for (int i = removedRowIndex + 1; i < column.Count; i++)
            {
                if (column[i] != null && column[i].gameObject.activeSelf)
                {
                    holesToSlide.Add(column[i]);
                    Vector3 currentPos = column[i].transform.localPosition;
                    targetPositions.Add(new Vector3(currentPos.x, currentPos.y , currentPos.z- offSetPos.z));
                }
            }

            // Animate all holes sliding down simultaneously
            if (holesToSlide.Count > 0)
            {
             // Animation duration
                List<Tween> tweens = new List<Tween>();
                
                for (int i = 0; i < holesToSlide.Count; i++)
                {
                    Hole hole = holesToSlide[i];
                    Vector3 targetPos = targetPositions[i];
                    
                    // Update row index: hole at removedRowIndex + 1 + i moves to removedRowIndex + i
                    hole.RowIndex = removedRowIndex + i;
                    
                    // Animate position
                    Tween tween = hole.transform.DOLocalMove(targetPos, slideDuration)
                        .SetEase(Ease.OutQuad);
                    tweens.Add(tween);
                }

                // Wait for all animations to complete
                yield return new WaitForSeconds(slideDuration);
            }

            // Update column structure after animation
            for (int i = removedRowIndex + 1; i < column.Count; i++)
            {
                if (column[i] != null)
                {
                    column[i - 1] = column[i];
                    column[i] = null;
                }
            }

            // Clean up null entries at the end
            while (column.Count > 0 && column[column.Count - 1] == null)
            {
                column.RemoveAt(column.Count - 1);
            }

            // AFTER slide animation completes, identify the new top hole and make it usable
            Hole newTopHole = GetTopHoleInColumn(columnIndex);
            if (newTopHole != null && newTopHole.gameObject.activeSelf && !newTopHole.IsReserved)
            {
                // Ensure it's marked as row 0
                if (newTopHole.RowIndex != 0)
                {
                    newTopHole.RowIndex = 0;
                }
                
                // Add to usable holes list (idempotent)
                if (!_usableHoles.Contains(newTopHole))
                {
                    _usableHoles.Add(newTopHole);
                    if (_debugLogs)
                    {
                        Debug.Log($"[HolesManager] ShiftColumnDown: New top hole {newTopHole.name} (ColorIndex: {newTopHole.ColorIndex}, Column: {columnIndex}) is now ready at row0. Added to usable list.");
                    }
                    
                    // Fire event that top hole is ready (for dispatching stored snakes)
                    OnTopHoleReady?.Invoke(newTopHole.ColorIndex);
                    if (_debugLogs)
                    {
                        Debug.Log($"[HolesManager] ShiftColumnDown: Fired OnTopHoleReady event for ColorIndex: {newTopHole.ColorIndex}");
                    }
                }
                else
                {
                    if (_debugLogs)
                    {
                        Debug.Log($"[HolesManager] ShiftColumnDown: New top hole {newTopHole.name} already in usable list (idempotent).");
                    }
                    // Still fire event even if already in list (in case it was added earlier)
                    OnTopHoleReady?.Invoke(newTopHole.ColorIndex);
                }
            }
            else
            {
                if (_debugLogs)
                {
                    Debug.Log($"[HolesManager] ShiftColumnDown: No new top hole found in column {columnIndex} after shift (column empty or hole reserved).");
                }
            }
        }

        /// <summary>
        /// Checks if there are any top-row holes available
        /// </summary>
        public bool HasAvailableTopHoles()
        {
            // Clean up any inactive or null holes from usable list first
            _usableHoles.RemoveAll(h => h == null || !h.gameObject.activeSelf);
            
            return _usableHoles.Count > 0;
        }

        /// <summary>
        /// Refreshes the usable holes list by scanning all columns for first-row holes
        /// Useful for debugging or recovery if the list gets out of sync
        /// </summary>
        public void RefreshUsableHoles()
        {
            InitializeUsableHoles();
        }

        #endregion

        #region Nested classes

        [System.Serializable]
        public class HoleConfig
        {
            public int ColorIndex; // Index in ColorLibrary (maps to ColorType)
            [System.Obsolete("Use ColorIndex instead")]
            public int ColorId // Legacy property
            {
                get => ColorIndex;
                set => ColorIndex = value;
            }
            public int ColumnIndex;
            public int RowIndex;
            public Vector3 Position;
        }

        /// <summary>
        /// Resets all holes: clears reservations and resets usable holes list
        /// </summary>
        public void ResetAllHoles()
        {
            // Clear all reservations
            foreach (var hole in _reservedHoles.Keys)
            {
                if (hole != null)
                {
                    hole.UnReserve();
                    Destroy(hole.gameObject);
                }
            }
            _reservedHoles.Clear();

            // Rebuild usable holes list (only row 0 holes)
            _usableHoles.Clear();
            foreach (var column in _columns)
            {
                for (int i = 0; i < column.Count; i++)
                {
                   if(column[i]) Destroy(column[i].gameObject);
                    // if (column[i] != null && column[i].gameObject.activeSelf && column[i].RowIndex == 0)
                    // {
                    //     _usableHoles.Add(column[i]);
                    // }
                }
            }
            _columns.Clear();
        }

        #endregion
    }
}



