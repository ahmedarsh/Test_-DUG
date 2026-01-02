using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Controls snake movement using discrete stepping (Bus Mania style)
    /// Head moves forward one step, then each segment shifts into the previous segment's position
    /// Rope physics is used only for visual smoothing/interpolation
    /// </summary>
    public class SnakeController : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private SnakeRope _snakeRope;
        [SerializeField] private float _moveSpeed = 10f; // Units per second for continuous movement
        [SerializeField] private bool _useFixedUpdate = false;
        [Header("Segment Spacing")]
        [Tooltip("Distance between each snake segment/node. Body segments maintain this spacing.")]
        [SerializeField] private float _segmentDistance = 0.5f;
        [Header("Body Following")]
        [Tooltip("How quickly body segments follow the head. Higher = tighter following.")]
        [SerializeField] private float _bodyFollowSpeed = 20f;

        #endregion

        #region Private properties

        // Discrete stepping: authoritative segment positions (tail→head order, index 0 = tail, last = head)
        private List<Vector3> _segmentWorldPositions = new List<Vector3>();
        private bool _positionsInitialized = false;

        // Movement state
        private List<Vector3> _headPath = new List<Vector3>(); // Path for head to follow
        private bool _isMoving = false;
        private Action _onCompleteCallback;
        private Coroutine _moveCoroutine;

        // Grid info for step distance calculation
        private float _gridCellSize = 1f;
        private float _gridGap = 0.1f;

        #endregion

        #region Public properties

        /// <summary>
        /// Whether the snake is currently moving along a path
        /// </summary>
        public bool IsMoving => _isMoving;

        /// <summary>
        /// Current progress along path [0, 1] (approximate)
        /// </summary>
        public float PathProgress => _headPath.Count > 0 && _isMoving ? 0.5f : 0f; // Simplified for discrete stepping

        #endregion

        #region Unity messages

        private void Start()
        {
            if (_snakeRope == null)
            {
                _snakeRope = GetComponent<SnakeRope>();
            }

            if (_snakeRope == null)
            {
                Debug.LogError("SnakeController: SnakeRope component not found!");
            }

            // Initialize segment positions from spawned segments
            InitializeSegmentPositions();
        }

        private void LateUpdate()
        {
            // Visual smoothing: interpolate rope nodes toward target positions
            if (_positionsInitialized && _snakeRope != null && _snakeRope.IsInitialized && _snakeRope.enabled)
            {
                UpdateVisualSmoothing();
            }
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Initializes segment positions from spawned segment transforms
        /// Called at Start and after restoring to original positions
        /// </summary>
        public void InitializeSegmentPositions()
        {
            if (_positionsInitialized)
                return;

            SnakeEntity snakeEntity = GetComponent<SnakeEntity>();
            if (snakeEntity == null)
            {
                Debug.LogWarning("SnakeController.InitializeSegmentPositions: SnakeEntity not found!");
                return;
            }

            _segmentWorldPositions.Clear();

            // Collect positions in tail→head order (index 0 = tail, last = head)
            if (snakeEntity.TailTransform != null)
            {
                _segmentWorldPositions.Add(snakeEntity.TailTransform.position);
            }

            foreach (var bodyTransform in snakeEntity.BodyTransforms)
            {
                if (bodyTransform != null)
                {
                    _segmentWorldPositions.Add(bodyTransform.position);
                }
            }

            if (snakeEntity.HeadTransform != null)
            {
                _segmentWorldPositions.Add(snakeEntity.HeadTransform.position);
            }

            _positionsInitialized = _segmentWorldPositions.Count > 0;

            // Initialize rope for visual smoothing (head→tail order)
            if (_snakeRope != null && _positionsInitialized)
            {
                List<Vector3> ropePositions = new List<Vector3>();
                for (int i = _segmentWorldPositions.Count - 1; i >= 0; i--)
                {
                    ropePositions.Add(_segmentWorldPositions[i]);
                }

                if (!_snakeRope.IsInitialized && ropePositions.Count >= 2)
                {
                    float segmentLength = _segmentDistance > 0 ? _segmentDistance : 0.5f;
                    _snakeRope.InitializeFromPositions(ropePositions, segmentLength);
                }
            }
        }

        /// <summary>
        /// Sets grid parameters for step distance calculation
        /// </summary>
        public void SetGridParameters(float cellSize, float gap)
        {
            _gridCellSize = cellSize;
            _gridGap = gap;
            _segmentDistance = cellSize + gap; // Default step distance
        }

        /// <summary>
        /// Moves snake along a discrete path using Bus Mania style stepping
        /// </summary>
        public void MoveSnakeAlongPath(List<Vector3> headPathWorldPoints, Action onComplete)
        {
            if (headPathWorldPoints == null || headPathWorldPoints.Count == 0)
            {
                Debug.LogWarning("SnakeController.MoveSnakeAlongPath: Invalid path!");
                onComplete?.Invoke();
                return;
            }

            if (!_positionsInitialized)
            {
                InitializeSegmentPositions();
            }

            if (!_positionsInitialized || _segmentWorldPositions.Count == 0)
            {
                Debug.LogWarning("SnakeController.MoveSnakeAlongPath: Segment positions not initialized!");
                onComplete?.Invoke();
                return;
            }

            // Stop any existing movement
            StopMovement();

            // Enable rope for visual smoothing
            EnableRopePhysics();

            _headPath = new List<Vector3>(headPathWorldPoints);
            _onCompleteCallback = onComplete;
            _isMoving = true;

            // Start discrete stepping coroutine
            _moveCoroutine = StartCoroutine(MoveSnakeDiscreteStepsCoroutine());
        }

        /// <summary>
        /// Enables rope for visual smoothing only (not authoritative movement)
        /// </summary>
        public void EnableRopePhysics()
        {
            if (_snakeRope == null)
                return;

            // Apply segment distance to rope if specified
            if (_segmentDistance > 0)
            {
                _snakeRope.SetSegmentLength(_segmentDistance);
            }

            // Sync rope to current segment positions (head→tail order for rope)
            if (_positionsInitialized && _segmentWorldPositions.Count > 0)
            {
                List<Vector3> ropePositions = new List<Vector3>();
                for (int i = _segmentWorldPositions.Count - 1; i >= 0; i--)
                {
                    ropePositions.Add(_segmentWorldPositions[i]);
                }

                if (_snakeRope.IsInitialized && ropePositions.Count == _snakeRope.NodeCount)
                {
                    _snakeRope.ResetToPositions(ropePositions);
                }
            }

            // Enable rope for visual smoothing
            _snakeRope.enabled = true;
            
            SnakeRopeSegmentsDriver driver = GetComponent<SnakeRopeSegmentsDriver>();
            if (driver != null)
            {
                driver.enabled = true;
            }
        }

        /// <summary>
        /// Gets the current segment distance
        /// </summary>
        public float GetSegmentDistance()
        {
            return _snakeRope != null ? _snakeRope.SegmentLength : _segmentDistance;
        }

        /// <summary>
        /// Sets the segment distance (distance between nodes)
        /// </summary>
        public void SetSegmentDistance(float distance)
        {
            _segmentDistance = distance;
            if (_snakeRope != null && _snakeRope.IsInitialized)
            {
                _snakeRope.SetSegmentLength(distance);
            }
        }

        /// <summary>
        /// Disables rope physics and restores snake to grid positions
        /// </summary>
        public void DisableRopePhysics()
        {
            // Disable rope and driver
            if (_snakeRope != null)
            {
                _snakeRope.enabled = false;
            }
            
            SnakeRopeSegmentsDriver driver = GetComponent<SnakeRopeSegmentsDriver>();
            if (driver != null)
            {
                driver.enabled = false;
            }

            // Restore snake to original grid positions
            SnakeEntity snakeEntity = GetComponent<SnakeEntity>();
            if (snakeEntity != null)
            {
                snakeEntity.RestoreToOriginalPositions();
            }

            // Re-initialize segment positions from restored transforms
            _positionsInitialized = false;
            InitializeSegmentPositions();
        }

        /// <summary>
        /// Stops current movement
        /// </summary>
        public void StopMovement()
        {
            if (_moveCoroutine != null)
            {
                StopCoroutine(_moveCoroutine);
                _moveCoroutine = null;
            }

            _isMoving = false;
            _headPath.Clear();
        }

        /// <summary>
        /// Stops movement and disables rope physics (for collision/revert)
        /// </summary>
        public void StopMovementAndRestore()
        {
            StopMovement();
            DisableRopePhysics();
        }

        /// <summary>
        /// Sets the head target position directly (for immediate positioning)
        /// </summary>
        public void SetHeadTarget(Vector3 worldPos)
        {
            if (_snakeRope != null)
            {
                _snakeRope.SetHeadTarget(worldPos);
            }
        }

        /// <summary>
        /// Moves snake forward one discrete step (Bus Mania style)
        /// Head moves forward, each segment shifts into previous segment's position
        /// </summary>
        private void MoveForwardOneStep(Vector3 newHeadPosition)
        {
            if (!_positionsInitialized || _segmentWorldPositions.Count == 0)
                return;

            // Store previous positions snapshot
            Vector3[] prevPositions = _segmentWorldPositions.ToArray();

            // Move head to new position (last index)
            int headIndex = _segmentWorldPositions.Count - 1;
            _segmentWorldPositions[headIndex] = newHeadPosition;

            // Shift all segments: segment[i] takes position of segment[i+1]
            // This creates the cascading effect: tail takes next segment's old position, etc.
            for (int i = 0; i < headIndex; i++)
            {
                _segmentWorldPositions[i] = prevPositions[i + 1];
            }
        }

        /// <summary>
        /// Applies segment positions directly to transforms (authoritative)
        /// </summary>
        private void ApplySegmentPositionsToTransforms()
        {
            SnakeEntity snakeEntity = GetComponent<SnakeEntity>();
            if (snakeEntity == null || !_positionsInitialized)
                return;

            int posIndex = 0;

            // Apply to tail (index 0)
            if (snakeEntity.TailTransform != null && posIndex < _segmentWorldPositions.Count)
            {
                snakeEntity.TailTransform.position = _segmentWorldPositions[posIndex];
                posIndex++;
            }

            // Apply to body segments
            foreach (var bodyTransform in snakeEntity.BodyTransforms)
            {
                if (bodyTransform != null && posIndex < _segmentWorldPositions.Count)
                {
                    bodyTransform.position = _segmentWorldPositions[posIndex];
                    posIndex++;
                }
            }

            // Apply to head (last index)
            if (snakeEntity.HeadTransform != null && posIndex < _segmentWorldPositions.Count)
            {
                snakeEntity.HeadTransform.position = _segmentWorldPositions[posIndex];
            }
        }

        /// <summary>
        /// Updates visual smoothing: rope interpolates toward target positions
        /// This provides smooth visual interpolation while authoritative positions update continuously
        /// </summary>
        private void UpdateVisualSmoothing()
        {
            if (_snakeRope == null || !_snakeRope.IsInitialized || !_positionsInitialized)
                return;

            int ropeNodeCount = _snakeRope.NodeCount;
            if (ropeNodeCount != _segmentWorldPositions.Count)
                return;

            // Update rope node positions to interpolate toward target positions
            // Rope nodes are in head→tail order, segment positions are tail→head
            float smoothing = Mathf.Clamp01(_bodyFollowSpeed * Time.deltaTime);

            for (int ropeNode = 0; ropeNode < ropeNodeCount; ropeNode++)
            {
                int segmentIndex = _segmentWorldPositions.Count - 1 - ropeNode; // Reverse mapping
                if (segmentIndex >= 0 && segmentIndex < _segmentWorldPositions.Count)
                {
                    Vector3 targetPos = _segmentWorldPositions[segmentIndex];
                    Vector3 currentPos = _snakeRope.GetNodePosition(ropeNode);
                    Vector3 smoothedPos = Vector3.Lerp(currentPos, targetPos, smoothing);
                    _snakeRope.SetNodePosition(ropeNode, smoothedPos);
                }
            }
        }

        /// <summary>
        /// Coroutine for continuous smooth movement along path
        /// Head moves continuously, body segments follow smoothly with Bus Mania style shifting
        /// </summary>
        private IEnumerator MoveSnakeDiscreteStepsCoroutine()
        {
            if (_headPath == null || _headPath.Count == 0)
            {
                _isMoving = false;
                _onCompleteCallback?.Invoke();
                yield break;
            }

            int pathSegmentIndex = 0;
            Vector3 currentTarget = _headPath[0];
            float distanceTraveledOnSegment = 0f;

            while (_isMoving && pathSegmentIndex < _headPath.Count)
            {
                float deltaTime = _useFixedUpdate ? Time.fixedDeltaTime : Time.deltaTime;
                Vector3 currentHeadPos = _segmentWorldPositions[_segmentWorldPositions.Count - 1];
                
                // Calculate direction to current target
                Vector3 directionToTarget = (currentTarget - currentHeadPos);
                float distanceToTarget = directionToTarget.magnitude;

                if (distanceToTarget < 0.01f) // Reached current target
                {
                    // Move to next path segment
                    pathSegmentIndex++;
                    if (pathSegmentIndex < _headPath.Count)
                    {
                        currentTarget = _headPath[pathSegmentIndex];
                        distanceTraveledOnSegment = 0f;
                    }
                    else
                    {
                        // Reached end of path
                        break;
                    }
                }
                else
                {
                    // Move head continuously toward target
                    Vector3 direction = directionToTarget.normalized;
                    float moveDistance = _moveSpeed * deltaTime;
                    float actualMove = Mathf.Min(moveDistance, distanceToTarget);
                    
                    Vector3 newHeadPos = currentHeadPos + direction * actualMove;
                    
                    // Update head position
                    int headIndex = _segmentWorldPositions.Count - 1;
                    _segmentWorldPositions[headIndex] = newHeadPos;
                    
                    // Update body segments to follow smoothly
                    UpdateBodySegmentsFollowing(deltaTime);
                    
                    distanceTraveledOnSegment += actualMove;
                }

                // Apply positions to transforms (authoritative movement)
                ApplySegmentPositionsToTransforms();

                yield return _useFixedUpdate ? new WaitForFixedUpdate() : null;
            }

            // Ensure we reach the final target exactly
            if (pathSegmentIndex < _headPath.Count)
            {
                Vector3 finalTarget = _headPath[_headPath.Count - 1];
                int headIndex = _segmentWorldPositions.Count - 1;
                _segmentWorldPositions[headIndex] = finalTarget;
                UpdateBodySegmentsFollowing(Time.deltaTime);
                ApplySegmentPositionsToTransforms();
            }

            _isMoving = false;
            _onCompleteCallback?.Invoke();
        }

        /// <summary>
        /// Updates body segments to follow the head smoothly
        /// Each segment tries to maintain _segmentDistance from the segment ahead
        /// </summary>
        private void UpdateBodySegmentsFollowing(float deltaTime)
        {
            if (!_positionsInitialized || _segmentWorldPositions.Count < 2)
                return;

            // Process from head backward to tail
            // Each segment follows the one ahead of it
            for (int i = _segmentWorldPositions.Count - 2; i >= 0; i--)
            {
                Vector3 segmentAhead = _segmentWorldPositions[i + 1];
                Vector3 currentSegment = _segmentWorldPositions[i];
                
                Vector3 direction = (segmentAhead - currentSegment);
                float distance = direction.magnitude;
                
                if (distance > 0.001f)
                {
                    direction.Normalize();
                    
                    // Target position: maintain _segmentDistance from segment ahead
                    Vector3 targetPos = segmentAhead - direction * _segmentDistance;
                    
                    // Smoothly move toward target position
                    float followSpeed = _bodyFollowSpeed * deltaTime;
                    _segmentWorldPositions[i] = Vector3.Lerp(currentSegment, targetPos, followSpeed);
                }
            }
        }

        /// <summary>
        /// Sets whether the tail should be locked
        /// </summary>
        public void SetTailLock(bool locked)
        {
            if (_snakeRope != null)
            {
                _snakeRope.SetTailLock(locked);
            }
        }

        #endregion

        #region Private methods


        #endregion
    }
}


