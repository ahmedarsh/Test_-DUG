using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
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

            Hole hole = Instantiate(_holePrefab, _holesParent != null ? _holesParent : transform);
            hole.transform.localPosition = position;
            hole.Initialize(colorIndex, columnIndex, rowIndex);
            
            // Ensure column list is large enough
            while (_columns[columnIndex].Count <= rowIndex)
            {
                _columns[columnIndex].Add(null);
            }
            
            _columns[columnIndex][rowIndex] = hole;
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
                
                // Shift column: move all holes above down by one row
                for (int i = rowIndex + 1; i < column.Count; i++)
                {
                    if (column[i] != null)
                    {
                        column[i - 1] = column[i];
                        column[i] = null;
                        // Update row index
                        column[i - 1].RowIndex = i - 1;
                        
                        // Animate shift down (optional - simple move)
                        if (column[i - 1].gameObject.activeSelf)
                        {
                            Vector3 currentPos = column[i - 1].transform.localPosition;
                            column[i - 1].transform.localPosition = new Vector3(currentPos.x, currentPos.y - 1, currentPos.z);
                        }
                    }
                }

                // Clean up null entries at the end
                while (column.Count > 0 && column[column.Count - 1] == null)
                {
                    column.RemoveAt(column.Count - 1);
                }
            }

            _reservedHoles.Remove(hole);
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



