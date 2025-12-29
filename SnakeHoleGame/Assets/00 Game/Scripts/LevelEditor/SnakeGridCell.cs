using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Represents a single grid cell with placement capabilities
    /// Updated to support snake entities and walls
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SnakeGridCell : MonoBehaviour
    {
        #region Private properties

        private int _row;
        private int _col;
        private SnakeGridManager _manager;
        private SnakeSegment _placedObject;
        private int _snakeId = -1; // -1 = no snake, >= 0 = snake ID
        private bool _isWall = false;
        private bool _isHighlighted = false;
        private Material _originalMaterial;
        private Renderer _cellRenderer;

        #endregion

        #region Public properties

        public int Row => _row;
        public int Col => _col;
        public int SnakeId => _snakeId;
        public bool IsWall => _isWall;
        public bool IsEmpty => !_isWall && _snakeId < 0;
        public bool HasSnake => _snakeId >= 0;
        public SnakeSegment PlacedSegment => _placedObject;

        #endregion

        #region Unity messages

        private void Awake()
        {
            _cellRenderer = GetComponent<Renderer>();
            if (_cellRenderer != null)
            {
                _originalMaterial = _cellRenderer.material;
            }
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Initializes the cell with row/col indices
        /// </summary>
        public void Initialize(int row, int col, SnakeGridManager manager)
        {
            _row = row;
            _col = col;
            _manager = manager;
        }

        /// <summary>
        /// Places a snake segment in this cell
        /// </summary>
        public void PlaceSnakeSegment(int snakeId, PlacementKind segmentKind, int colorIndex, SnakeSegment instance)
        {
            Clear();

            _snakeId = snakeId;
            _isWall = false;
            _placedObject = instance;
        }

        [System.Obsolete("Use PlaceSnakeSegment with colorIndex instead")]
        public void PlaceSnakeSegment(int snakeId, PlacementKind segmentKind, int colorId, SnakeSegment instance, bool legacy)
        {
            PlaceSnakeSegment(snakeId, segmentKind, colorId, instance);
        }

        /// <summary>
        /// Places a wall in this cell
        /// </summary>
        public void PlaceWall(SnakeSegment instance)
        {
            Clear();

            _snakeId = -1;
            _isWall = true;
            _placedObject = instance;
        }

        /// <summary>
        /// Clears the cell placement
        /// </summary>
        public void Clear()
        {
            if (_placedObject != null)
            {
                Destroy(_placedObject);
                _placedObject = null;
            }
            _snakeId = -1;
            _isWall = false;
            SetHighlight(false);
        }

        /// <summary>
        /// Checks if cell has any placement
        /// </summary>
        public bool HasPlacement()
        {
            return _placedObject != null;
        }

        /// <summary>
        /// Sets highlight state for visual feedback
        /// </summary>
        public void SetHighlight(bool highlight, Color? highlightColor = null)
        {
            _isHighlighted = highlight;
            if (_cellRenderer != null && _originalMaterial != null)
            {
                if (highlight)
                {
                    Material highlightMat = new Material(_originalMaterial);
                    highlightMat.color = highlightColor ?? Color.yellow;
                    _cellRenderer.material = highlightMat;
                }
                else
                {
                    _cellRenderer.material = _originalMaterial;
                }
            }
        }

        /// <summary>
        /// Checks if this cell is adjacent to another cell (orthogonal only)
        /// </summary>
        public bool IsAdjacentTo(SnakeGridCell other)
        {
            if (other == null) return false;
            int rowDiff = Mathf.Abs(_row - other._row);
            int colDiff = Mathf.Abs(_col - other._col);
            return (rowDiff == 1 && colDiff == 0) || (rowDiff == 0 && colDiff == 1);
        }

        #endregion
    }
}

