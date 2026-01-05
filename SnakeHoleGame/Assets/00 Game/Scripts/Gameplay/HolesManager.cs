using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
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

        #endregion

        #region Private properties

        private const int ColumnCount = 3;

        private List<List<Hole>> _columns = new List<List<Hole>>();

        private Dictionary<Hole, bool> _reservedHoles = new Dictionary<Hole, bool>();

        #endregion

        #region Public properties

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
            
            hole.Initialize(colorIndex, columnIndex, rowIndex);
            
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
        /// </summary>
        public Hole GetTopHoleByColor(int colorIndex)
        {
            for (int col = 0; col < ColumnCount; col++)
            {
                var topHole = GetTopHoleInColumn(col);
                if (topHole != null && topHole.ColorIndex == colorIndex && !topHole.IsReserved)
                {
                    return topHole;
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
        /// </summary>
        public bool TryReserveTopHole(int colorIndex, out Hole reservedHole)
        {
            reservedHole = null;
            Hole topHole = GetTopHoleByColor(colorIndex);
            
            if (topHole != null && !topHole.IsReserved)
            {
                topHole.Reserve();
                _reservedHoles[topHole] = true;
                reservedHole = topHole;
                return true;
            }
            
            return false;
        }

        /// <summary>
        /// Consumes a reserved hole (removes it and shifts the column)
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
                // Remove hole from list
                column[rowIndex] = null;
                
                // Shift column: move all holes above down by one row with smooth animation
                StartCoroutine(ShiftColumnDown(column, rowIndex));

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
        private IEnumerator ShiftColumnDown(List<Hole> column, int removedRowIndex)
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
                float slideDuration = 0.3f; // Animation duration
                List<Tween> tweens = new List<Tween>();
                
                for (int i = 0; i < holesToSlide.Count; i++)
                {
                    Hole hole = holesToSlide[i];
                    Vector3 targetPos = targetPositions[i];
                    
                    // Update row index immediately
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
        }

        /// <summary>
        /// Checks if there are any top-row holes available
        /// </summary>
        public bool HasAvailableTopHoles()
        {
            for (int col = 0; col < ColumnCount; col++)
            {
                var topHole = GetTopHoleInColumn(col);
                if (topHole != null && topHole.gameObject.activeSelf)
                {
                    return true;
                }
            }
            return false;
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



