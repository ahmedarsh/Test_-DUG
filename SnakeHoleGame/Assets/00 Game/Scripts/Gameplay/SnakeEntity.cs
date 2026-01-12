using System;
using System.Collections.Generic;
using UnityEngine;

namespace SnakeHole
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
        [SerializeField] private Direction _facingDirection;
        [SerializeField] private float _moveSpeed = 10f;

        #endregion

        #region Private properties

        private Vector2Int[] _nodes;
        private int _id;
        private List<GridPosGameplay> _originalGameplayCells;
        private SnakeHoleLevelDataGameplay _originalLevelData;
        private Vector3 _originalGridOrigin;
        private Transform _headTransform;
        private SnakeClickable _headClickable;
        private Transform _tailTransform;
        private List<Transform> _bodyTransforms = new List<Transform>();
        private float _segmentSpacing = 0.5f; // Default spacing, will be set from level builder

        #endregion

        #region Public properties (IMovableSnake)

        public int ColorId => _colorIndex; // Legacy property for IMovableSnake interface
        public int ColorIndex => _colorIndex;
        public Direction FacingDirection => _facingDirection;
        public bool IsMoving => _snakeController != null && _snakeController.IsMoving;
        public float SegmentSpacing => _segmentSpacing;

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
                    _facingDirection = dir.x > 0 ? Direction.Right : Direction.Left;
                }
                else
                {
                    _facingDirection = dir.y > 0 ? Direction.Up : Direction.Down;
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

        /// <summary>
        /// Gets head transform reference
        /// </summary>
        public Transform HeadTransform => _headTransform;

        public SnakeClickable HeadClickable => _headClickable;
        /// <summary>
        /// Gets tail transform reference
        /// </summary>
        public Transform TailTransform => _tailTransform;

        /// <summary>
        /// Gets body transforms list
        /// </summary>
        public List<Transform> BodyTransforms => _bodyTransforms;

        /// <summary>
        /// Gets all gameplay cells for this snake (tail→head order)
        /// </summary>
        public List<GridPosGameplay> GetGameplayCells()
        {
            if (_originalGameplayCells != null)
            {
                return new List<GridPosGameplay>(_originalGameplayCells);
            }
            
            // Fallback: convert from Nodes if original cells not available
            List<GridPosGameplay> cells = new List<GridPosGameplay>();
            if (_nodes != null)
            {
                foreach (var node in _nodes)
                {
                    cells.Add(new GridPosGameplay { r = node.y, c = node.x }); // Convert (x,y) to (row,col)
                }
            }
            return cells;
        }

        #endregion

        #region Original position storage

        /// <summary>
        /// Stores original gameplay cells and level data for position restoration
        /// </summary>
        public void SetOriginalGameplayData(List<GridPosGameplay> gameplayCells, 
            SnakeHoleLevelDataGameplay levelData, Vector3 gridOrigin)
        {
            _originalGameplayCells = gameplayCells != null ? new List<GridPosGameplay>(gameplayCells) : null;
            _originalLevelData = levelData;
            _originalGridOrigin = gridOrigin;
        }

        /// <summary>
        /// Stores segment transform references
        /// </summary>
        public void SetSegmentReferences(Transform head, List<Transform> bodies, Transform tail)
        {
            _headTransform = head;
            _tailTransform = tail;
            _bodyTransforms = bodies != null ? new List<Transform>(bodies) : new List<Transform>();
            
            _headClickable= head.GetComponent<SnakeClickable>();
        }

        /// <summary>
        /// Initializes the segment spacing for this snake (set from level builder)
        /// </summary>
        public void InitSegmentSpacing(float spacing)
        {
            _segmentSpacing = Mathf.Max(0.01f, spacing);
        }

        /// <summary>
        /// Gets original world positions for all segments (head→tail order)
        /// </summary>
        public List<Vector3> GetOriginalWorldPositions()
        {
            List<Vector3> positions = new List<Vector3>();
            
            if (_originalGameplayCells == null || _originalLevelData == null)
                return positions;

            // Convert cells to world positions (cells are tail→head, but we need head→tail for rope)
            for (int i = _originalGameplayCells.Count - 1; i >= 0; i--)
            {
                GridPosGameplay cell = _originalGameplayCells[i];
                float x = _originalGridOrigin.x + cell.c * (_originalLevelData.cellSize + _originalLevelData.gap) + _originalLevelData.cellSize * 0.5f;
                float z = _originalGridOrigin.z + cell.r * (_originalLevelData.cellSize + _originalLevelData.gap) + _originalLevelData.cellSize * 0.5f;
                float y = _originalGridOrigin.y;
                positions.Add(new Vector3(x, y, z));
            }

            return positions;
        }

        /// <summary>
        /// Restores snake segments to original grid positions and rotations
        /// </summary>
        public void RestoreToOriginalPositions()
        {
            if (_originalGameplayCells == null || _originalLevelData == null)
                return;

            // Get SnakeHoleLevelBuilder to use its rotation calculation method
            SnakeHoleLevelBuilder builder = FindObjectOfType<SnakeHoleLevelBuilder>();
            if (builder == null)
            {
                Debug.LogWarning("SnakeEntity.RestoreToOriginalPositions: SnakeHoleLevelBuilder not found, cannot restore rotations!");
                // Fallback: just restore positions
                RestorePositionsOnly();
                return;
            }

            // Restore each segment to its original grid position and rotation
            for (int i = 0; i < _originalGameplayCells.Count; i++)
            {
                GridPosGameplay cell = _originalGameplayCells[i];
                float x = _originalGridOrigin.x + cell.c * (_originalLevelData.cellSize + _originalLevelData.gap) + _originalLevelData.cellSize * 0.5f;
                float z = _originalGridOrigin.z + cell.r * (_originalLevelData.cellSize + _originalLevelData.gap) + _originalLevelData.cellSize * 0.5f;
                float y = _originalGridOrigin.y;
                Vector3 originalPos = new Vector3(x, y, z);

                Transform segmentTransform = null;
                if (i == 0)
                {
                    segmentTransform = _tailTransform;
                }
                else if (i == _originalGameplayCells.Count - 1)
                {
                    segmentTransform = _headTransform;
                }
                else
                {
                    int bodyIndex = i - 1;
                    if (bodyIndex >= 0 && bodyIndex < _bodyTransforms.Count)
                    {
                        segmentTransform = _bodyTransforms[bodyIndex];
                    }
                }

                if (segmentTransform != null)
                {
                    segmentTransform.position = originalPos;
                    
                    // Calculate rotation using builder's method (via reflection or public method)
                    // For now, we'll use a simpler approach: get rotation from neighbors
                    Quaternion rotation = CalculateRotationFromNeighbors(i);
                    segmentTransform.rotation = rotation;
                }
            }
        }

        /// <summary>
        /// Calculates rotation for a segment based on its neighbors (same logic as builder)
        /// Matches GetGameplayRotationFromNeighbors exactly
        /// </summary>
        private Quaternion CalculateRotationFromNeighbors(int index)
        {
            if (_originalGameplayCells == null || index < 0 || index >= _originalGameplayCells.Count)
                return Quaternion.identity;

            GridPosGameplay current = _originalGameplayCells[index];
            GridPosGameplay next = null;
            GridPosGameplay prev = null;

            // Determine direction based on neighbors (same as builder)
            if (index == 0) // Tail
            {
                // Tail: faces toward next cell (cell[1])
                if (_originalGameplayCells.Count > 1)
                {
                    next = _originalGameplayCells[1];
                }
            }
            else if (index == _originalGameplayCells.Count - 1) // Head
            {
                // Head: faces forward direction = headCell - previousCell
                if (_originalGameplayCells.Count > 1)
                {
                    prev = _originalGameplayCells[index - 1];
                    // Direction: current - prev (head faces forward from previous to head)
                    int headDeltaRow = current.r - prev.r;
                    int headDeltaCol = current.c - prev.c;
                    float headYaw = GetYawFromDelta(headDeltaRow, headDeltaCol);
                    return Quaternion.Euler(0, headYaw, 0);
                }
            }
            else // Body
            {
                // Body: faces along tangent
                prev = _originalGameplayCells[index - 1];
                next = _originalGameplayCells[index + 1];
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

            float yaw = GetYawFromDelta(deltaRow, deltaCol);
            return Quaternion.Euler(0, yaw, 0);
        }

        /// <summary>
        /// Maps grid delta (row, col) to yaw rotation in degrees
        /// Matches SnakeHoleLevelBuilder.GetYawFromDelta logic exactly
        /// </summary>
        private float GetYawFromDelta(int deltaRow, int deltaCol)
        {
            // Grid coordinate system: row increases downward, col increases rightward
            // Rotation mapping matches builder exactly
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
            return 0f;
        }

        /// <summary>
        /// Restores positions only (fallback)
        /// </summary>
        private void RestorePositionsOnly()
        {
            if (_originalGameplayCells == null || _originalLevelData == null)
                return;

            for (int i = 0; i < _originalGameplayCells.Count; i++)
            {
                GridPosGameplay cell = _originalGameplayCells[i];
                float x = _originalGridOrigin.x + cell.c * (_originalLevelData.cellSize + _originalLevelData.gap) + _originalLevelData.cellSize * 0.5f;
                float z = _originalGridOrigin.z + cell.r * (_originalLevelData.cellSize + _originalLevelData.gap) + _originalLevelData.cellSize * 0.5f;
                float y = _originalGridOrigin.y;
                Vector3 originalPos = new Vector3(x, y, z);

                Transform segmentTransform = null;
                if (i == 0)
                {
                    segmentTransform = _tailTransform;
                }
                else if (i == _originalGameplayCells.Count - 1)
                {
                    segmentTransform = _headTransform;
                }
                else
                {
                    int bodyIndex = i - 1;
                    if (bodyIndex >= 0 && bodyIndex < _bodyTransforms.Count)
                    {
                        segmentTransform = _bodyTransforms[bodyIndex];
                    }
                }

                if (segmentTransform != null)
                {
                    segmentTransform.position = originalPos;
                }
            }
        }

        #endregion

        #region IMovableSnake implementation

        public void RouteToHoleViaBorders(Hole holeEntry, BorderWaypoints borders, Action<IMovableSnake> onComplete)
        {
            if (holeEntry == null || borders == null || _snakeController == null)
            {
                Debug.LogWarning("SnakeEntity.RouteToHoleViaBorders: Invalid parameters!");
                onComplete?.Invoke(this);
                return;
            }
            
            print(holeEntry.name);
            print(holeEntry.ColorType);
            // Get current head position (world space)
            // Vector3 currentHeadPos = transform.position;
            // if (_snakeRope != null && _snakeRope.IsInitialized)
            // {
            //     currentHeadPos = _snakeRope.GetNodePosition(0);
            //     // Convert to world space if rope positions are local
            //     currentHeadPos = transform.TransformPoint(currentHeadPos);
            // }

           // Vector3 targetPos = holeEntry.position;

            // Build path via borders
            // List<Vector3> waypoints = BorderPathBuilder3D.BuildPath(
            //     _facingDirection,
            //     currentHeadPos,
            //     targetPos,
            //     borders
            // );

            // Add entry points for jump and dive effect (if hole component exists)
           // Hole holeComponent = holeEntry.GetComponent<Hole>();
           // if (holeComponent != null && waypoints.Count > 0)
            //{
                // Remove the last point (direct hole position) and add entry points instead
               // waypoints.RemoveAt(waypoints.Count - 1);
                
                Vector3 entryPointAbove = holeEntry.EntryPointAbove;
                Vector3 entryPointBelow = holeEntry.EntryPointBelow;
                
                // Split path into two segments:
                // 1. Path to EntryPointAbove (jump up)
                // 2. Path from EntryPointAbove to EntryPointBelow (dive down)
                
                List<Vector3> pathToAbove = new List<Vector3>();
                //pathToAbove.Add(waypoints[0]);
                pathToAbove.Add(entryPointAbove);
                pathToAbove.Add(entryPointBelow);
                
                List<Vector3> pathToBelow = new List<Vector3> { entryPointAbove, entryPointBelow };
                
                // Move to EntryPointAbove first
                _snakeController.MoveSnakeAlongPath(pathToAbove, () =>
                {
                    // When snake reaches EntryPointAbove, trigger hole entry effects
                    Debug.Log($"[SnakeEntity] Snake reached EntryPointAbove, starting hole entry effects");
                    //holeComponent.StartEntryEffects(this);
                    
                    // Then continue to EntryPointBelow
                   // _snakeController.MoveSnakeAlongPath(pathToBelow, () =>
                   // {
                        onComplete?.Invoke(this);
                   // });
                });
           // }
            /*else
            {
                // No hole component - use direct path
                _snakeController.MoveSnakeAlongPath(waypoints, () =>
                {
                    onComplete?.Invoke(this);
                });
            }*/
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
            targetPos.y = currentHeadPos.y;

            // Build path via borders
            List<Vector3> waypoints = BorderPathBuilder3D.BuildPath(
                _facingDirection,
                currentHeadPos,
                targetPos,
                borders
            );

            print("Move Snake On Path");
            // Move along path using discrete stepping
            _snakeController.MoveSnakeAlongPath(waypoints, () =>
            {
                print("On Complete path in entity");
                onComplete?.Invoke(this);
            });
            /* _snakeController.MoveSnakeAlongPath(waypoints, () =>
            {
                print("On Complete path");
                onComplete?.Invoke(this);
            });*/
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

            _moveSpeed = speed; // Store for reference, but discrete stepping uses stepSpeed instead
            _snakeController.MoveSnakeAlongPath(waypoints, onComplete);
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

