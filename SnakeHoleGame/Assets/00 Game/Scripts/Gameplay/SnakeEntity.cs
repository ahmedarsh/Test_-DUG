using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Lightweight entity wrapper for 3D snake that implements IMovableSnake
    /// Provides compatibility with existing Arrow-based systems
    /// </summary>
    public class SnakeEntity : MonoBehaviour, IMovableSnake
    {
        #region Serialize properties

        [SerializeField] private SnakeController _snakeController;
        [SerializeField] private SnakeRope _snakeRope;
        [SerializeField] private int _colorIndex; // Index in ColorLibrary (maps to ColorType)
        [SerializeField] private Arrow.Direction _facingDirection;
        [SerializeField] private float _moveSpeed = 1f;

        #endregion

        #region Private properties

        private Vector2Int[] _nodes;
        private int _id;

        #endregion

        #region Public properties (IMovableSnake)

        public int ColorId => _colorIndex; // Legacy property for IMovableSnake interface
        public int ColorIndex => _colorIndex;
        public Arrow.Direction FacingDirection => _facingDirection;
        public bool IsMoving => _snakeController != null && _snakeController.IsMoving;

        #endregion

        #region Unity messages

        private void Start()
        {
            if (_snakeController == null)
                _snakeController = GetComponent<SnakeController>();

            if (_snakeRope == null)
                _snakeRope = GetComponent<SnakeRope>();
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Sets the data for this snake entity (similar to Arrow.SetData)
        /// </summary>
        public void SetData(int id, Vector2Int[] nodes, int outNodeLength, int colorIndex)
        {
            _id = id;
            _colorIndex = colorIndex;
            _nodes = nodes;

            // Determine facing direction from head and first body node
            if (nodes != null && nodes.Length >= 2)
            {
                var head = nodes[^1];
                var firstBody = nodes[^2];
                var dir = head - firstBody;

                if (dir.y == 0)
                {
                    _facingDirection = dir.x > 0 ? Arrow.Direction.Right : Arrow.Direction.Left;
                }
                else
                {
                    _facingDirection = dir.y > 0 ? Arrow.Direction.Up : Arrow.Direction.Down;
                }
            }

            // Initialize rope if needed
            if (_snakeRope != null && !_snakeRope.IsInitialized)
            {
                int nodeCount = Mathf.Max(10, nodes.Length * 2); // More nodes for smoother rope
                float segmentLength = 0.3f; // Adjust based on your scale
                _snakeRope.Initialize(nodeCount, segmentLength);

                // Set initial positions based on nodes
                if (nodes != null && nodes.Length > 0)
                {
                    Vector3 startPos = new Vector3(nodes[0].x, nodes[0].y, 0);
                    Vector3 endPos = new Vector3(nodes[^1].x, nodes[^1].y, 0);
                    _snakeRope.ResetToLine(startPos, endPos);
                }
            }
        }

        /// <summary>
        /// Sets the color index (maps to ColorType)
        /// </summary>
        public void SetColorIndex(int colorIndex)
        {
            _colorIndex = colorIndex;
        }

        [System.Obsolete("Use SetColorIndex instead")]
        public void SetColorId(int colorId)
        {
            SetColorIndex(colorId);
        }

        /// <summary>
        /// Gets the head node position
        /// </summary>
        public Vector2Int Head => _nodes != null && _nodes.Length > 0 ? _nodes[^1] : Vector2Int.zero;

        /// <summary>
        /// Gets all nodes
        /// </summary>
        public Vector2Int[] Nodes => _nodes;

        /// <summary>
        /// Gets the ID
        /// </summary>
        public int ID => _id;

        #endregion

        #region IMovableSnake implementation

        public void RouteToHoleViaBorders(Transform holeEntry, BorderWaypoints borders, Action<IMovableSnake> onComplete)
        {
            if (holeEntry == null || borders == null || _snakeController == null)
            {
                Debug.LogWarning("SnakeEntity.RouteToHoleViaBorders: Invalid parameters!");
                onComplete?.Invoke(this);
                return;
            }

            // Get current head position (world space)
            Vector3 currentHeadPos = transform.position;
            if (_snakeRope != null && _snakeRope.IsInitialized)
            {
                currentHeadPos = _snakeRope.GetNodePosition(0);
                // Convert to world space if rope positions are local
                currentHeadPos = transform.TransformPoint(currentHeadPos);
            }

            Vector3 targetPos = holeEntry.position;

            // Build path via borders
            List<Vector3> waypoints = BorderPathBuilder3D.BuildPath(
                _facingDirection,
                currentHeadPos,
                targetPos,
                borders
            );

            // Move along path
            _snakeController.PlayPath(waypoints, _moveSpeed, () =>
            {
                onComplete?.Invoke(this);
            });
        }

        public void RouteToStorage(BorderWaypoints borders, Transform storageSlot, Action<IMovableSnake> onComplete)
        {
            if (storageSlot == null || borders == null || _snakeController == null)
            {
                Debug.LogWarning("SnakeEntity.RouteToStorage: Invalid parameters!");
                onComplete?.Invoke(this);
                return;
            }

            // Get current head position (world space)
            Vector3 currentHeadPos = transform.position;
            if (_snakeRope != null && _snakeRope.IsInitialized)
            {
                currentHeadPos = _snakeRope.GetNodePosition(0);
                // Convert to world space if rope positions are local
                currentHeadPos = transform.TransformPoint(currentHeadPos);
            }

            Vector3 targetPos = storageSlot.position;

            // Build path via borders
            List<Vector3> waypoints = BorderPathBuilder3D.BuildPath(
                _facingDirection,
                currentHeadPos,
                targetPos,
                borders
            );

            // Move along path
            _snakeController.PlayPath(waypoints, _moveSpeed, () =>
            {
                onComplete?.Invoke(this);
            });
        }

        #endregion

        #region Public methods (for compatibility with Arrow interface)

        /// <summary>
        /// Moves the snake along waypoints (for compatibility)
        /// </summary>
        public void MoveAlongWaypoints(List<Vector3> waypoints, float speed, Action onComplete)
        {
            if (_snakeController == null)
            {
                onComplete?.Invoke();
                return;
            }

            _moveSpeed = speed;
            _snakeController.PlayPath(waypoints, speed, onComplete);
        }

        /// <summary>
        /// Enters a hole with animation (shrinks body as head enters)
        /// </summary>
        public void EnterHole(Transform holeEntry, Action onComplete)
        {
            if (holeEntry == null || _snakeController == null)
            {
                onComplete?.Invoke();
                return;
            }

            // Move head to hole entry
            Vector3 holePos = holeEntry.position;
            _snakeController.SetHeadTarget(holePos);

            // Lock tail and shrink body (optional: could add scale animation here)
            _snakeController.SetTailLock(true);

            // Wait a moment then complete
            StartCoroutine(EnterHoleCoroutine(onComplete));
        }

        private System.Collections.IEnumerator EnterHoleCoroutine(Action onComplete)
        {
            yield return new WaitForSeconds(0.3f); // Entry animation duration
            onComplete?.Invoke();
        }

        /// <summary>
        /// Checks if mouse click hits this snake (for tap detection)
        /// Uses collider-based detection if available, otherwise distance check
        /// </summary>
        public bool CheckMouseClick(Vector3 worldPosition)
        {
            // First try SnakeClickable component (more robust)
            SnakeClickable clickable = GetComponent<SnakeClickable>();
            if (clickable != null)
            {
                Camera cam = Camera.main;
                if (cam != null)
                {
                    return clickable.CheckClick(worldPosition, cam);
                }
            }

            // Fallback: distance check to head
            if (_snakeRope == null || !_snakeRope.IsInitialized)
                return false;

            Vector3 headPos = _snakeRope.GetNodePosition(0);
            headPos = transform.TransformPoint(headPos);
            float distance = Vector3.Distance(worldPosition, headPos);

            return distance < 0.5f; // Same threshold as Arrow
        }

        #endregion
    }
}

