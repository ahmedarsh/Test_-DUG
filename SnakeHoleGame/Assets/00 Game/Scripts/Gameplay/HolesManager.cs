using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;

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


        [Tooltip("Reference transforms for row 0 (top row) - one per column (size 3)")]
       [FoldoutGroup("Hole Positioning Reference Transforms")] [SerializeField] private List<Transform> _holesRefPosRow1 = new List<Transform>();
        [Tooltip("Reference transforms for row 1 (second row) - one per column (size 3)")]
        [FoldoutGroup("Hole Positioning Reference Transforms")][SerializeField] private List<Transform> _holesRefPosRow2 = new List<Transform>();

        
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
        /// </summary>
        private void InitializeUsableHoles()
        {
            _usableHoles.Clear();
            for (int col = 0; col < ColumnCount; col++)
            {
                Hole topHole = GetTopHoleInColumn(col);
                if (topHole != null && topHole.gameObject.activeSelf)
                {
                    _usableHoles.Add(topHole);
                    Debug.Log($"[HolesManager] Added hole {topHole.name} (ColorIndex: {topHole.ColorIndex}, Column: {col}) to usable holes list");
                }
            }
            Debug.Log($"[HolesManager] Initialized usable holes list with {_usableHoles.Count} holes");
        }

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
        /// Attempts to reserve a top hole of matching color index
        /// Removes the hole from usable holes list IMMEDIATELY when reserved (before snake starts moving)
        /// </summary>
        public bool TryReserveTopHole(int colorIndex, out Hole reservedHole)
        {
            reservedHole = null;
            
            // Clean up reserved holes from usable list first
            _usableHoles.RemoveAll(h => h == null || !h.gameObject.activeSelf || h.IsReserved);
            
            Hole topHole = GetTopHoleByColor(colorIndex);
            
            if (topHole != null && !topHole.IsReserved)
            {
                topHole.Reserve();
                _reservedHoles[topHole] = true;
                
                // IMMEDIATELY remove from usable holes list when reserved (before snake starts moving)
                // This ensures the next snake can immediately match with a different hole
                _usableHoles.Remove(topHole);
                
                Debug.Log($"[HolesManager] IMMEDIATELY reserved hole {topHole.name} (ColorIndex: {colorIndex}), removed from usable list. Remaining usable: {_usableHoles.Count} (colors: {string.Join(", ", _usableHoles.Select(h => h.ColorIndex))})");
                
                reservedHole = topHole;
                return true;
            }
            
            Debug.Log($"[HolesManager] No available hole for ColorIndex: {colorIndex}. Usable holes: {_usableHoles.Count} (colors: {string.Join(", ", _usableHoles.Select(h => h.ColorIndex))})");
            return false;
        }

        /// <summary>
        /// CRITICAL: Reserves a top hole AND immediately exposes the next hole in the same column.
        /// This happens at CLICK TIME (before snake starts moving) to prevent race conditions.
        /// 
        /// Why reservation at click time prevents Issue 1:
        /// - When Snake 1 is clicked, its hole is immediately reserved and removed from usable list
        /// - When Snake 2 is clicked (even milliseconds later), it sees the updated usable list
        /// - Both snakes can match if both colors are available, preventing the second from going to storage
        /// 
        /// Why immediate next-hole exposure achieves Issue 2:
        /// - The next hole (RowIndex==1) is immediately set to RowIndex==0 and added to usable list
        /// - This happens BEFORE the snake starts moving, so another snake can click immediately
        /// - Visual animations (slide down) happen later in ConsumeReservedHole, but logical availability is instant
        /// </summary>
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
                
                // IMMEDIATELY remove from usable holes list (before snake starts moving)
                _usableHoles.Remove(topHole);
                
                Debug.Log($"[HolesManager] CLICK-TIME: Reserved hole {topHole.name} (ColorIndex: {colorIndex}, Column: {columnIndex}, Row: {rowIndex}), removed from usable list.");
                
                // IMMEDIATELY expose the next hole in the same column (if exists)
                // This is the "fast replacement" - logical availability updates instantly
                if (columnIndex >= 0 && columnIndex < ColumnCount)
                {
                    var column = _columns[columnIndex];
                    if (rowIndex + 1 < column.Count)
                    {
                        Hole nextHole = column[rowIndex + 1];
                        if (nextHole != null && nextHole.gameObject.activeSelf && !nextHole.IsReserved)
                        {
                            // Immediately update logical row index (visual position updates later in ConsumeReservedHole)
                            nextHole.RowIndex = 0;
                            
                            // Add to usable holes list IMMEDIATELY (if not already there)
                            if (!_usableHoles.Contains(nextHole))
                            {
                                _usableHoles.Add(nextHole);
                                Debug.Log($"[HolesManager] CLICK-TIME: Exposed next hole {nextHole.name} (ColorIndex: {nextHole.ColorIndex}, Column: {columnIndex}) to usable list. Total usable: {_usableHoles.Count} (colors: {string.Join(", ", _usableHoles.Select(h => h.ColorIndex))})");
                            }
                            else
                            {
                                Debug.Log($"[HolesManager] Next hole {nextHole.name} already in usable list (idempotent check).");
                            }
                        }
                    }
                }
                
                reservedHole = topHole;
                return true;
            }
            
            Debug.Log($"[HolesManager] No available hole for ColorIndex: {colorIndex}. Usable holes: {_usableHoles.Count} (colors: {string.Join(", ", _usableHoles.Select(h => h.ColorIndex))})");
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
        /// Immediately adds the new first-row hole to usable list (before animation)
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
                // IDEMPOTENCY: Check if next hole was already exposed at click time (via TryReserveTopHoleAndExposeNext)
                // If the next hole is already in usable list with RowIndex==0, skip re-adding it
                // This prevents double-exposure when ConsumeReservedHole is called after reservation
                if (rowIndex == 0 && rowIndex + 1 < column.Count)
                {
                    Hole newTopHole = column[rowIndex + 1];
                    if (newTopHole != null && newTopHole.gameObject.activeSelf)
                    {
                        // Only update if not already exposed (idempotent check)
                        if (!_usableHoles.Contains(newTopHole))
                        {
                            // This should rarely happen (only if TryReserveTopHoleAndExposeNext wasn't called)
                            // But we handle it for safety
                            newTopHole.RowIndex = 0;
                            _usableHoles.Add(newTopHole);
                            Debug.Log($"[HolesManager] ConsumeReservedHole: Added next hole {newTopHole.name} (fallback - should have been exposed at click time).");
                        }
                        else
                        {
                            // Already exposed at click time - just ensure RowIndex is correct
                            if (newTopHole.RowIndex != 0)
                            {
                                newTopHole.RowIndex = 0;
                            }
                            Debug.Log($"[HolesManager] ConsumeReservedHole: Next hole {newTopHole.name} already in usable list (idempotent - exposed at click time).");
                        }
                    }
                }
                
                // Remove hole from list
                column[rowIndex] = null;
                
                // Shift column: move all holes above down by one row with smooth animation
                StartCoroutine(ShiftColumnDown(column, columnIndex, rowIndex));

                // Clean up null entries at the end
                while (column.Count > 0 && column[column.Count - 1] == null)
                {
                    column.RemoveAt(column.Count - 1);
                }
            }

            _reservedHoles.Remove(hole);

            // Notify that a hole was consumed (for checking stored snakes)
            OnHoleConsumed?.Invoke(consumedColorIndex);
        }

        /// <summary>
        /// Event fired when a hole is consumed (for checking if stored snakes can now enter)
        /// </summary>
        public System.Action<int> OnHoleConsumed;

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

            // Note: New hole was already added to usable list in ConsumeReservedHole (before animation)
            // This ensures the hole is available immediately for the next snake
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

        #endregion
    }
}



