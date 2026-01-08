using System.Collections.Generic;
using UnityEngine;

namespace SnakeHole
{
    /// <summary>
    /// Verlet integration-based rope physics for smooth snake movement
    /// Uses position-based dynamics with segment length constraints
    /// </summary>
    public class SnakeRope : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private int _nodeCount = 20;
        [Header("Segment Spacing")]
        [Tooltip("Distance between each node/segment. Controls how tightly the body follows the head.")]
        [SerializeField] private float _segmentLength = 0.5f;
        [Header("Physics Settings")]
        [SerializeField] private int _constraintIterations = 10;
        [SerializeField] private float _damping = 0.95f;
        [SerializeField] private bool _lockTail = false;

        #endregion

        #region Private properties

        private Vector3[] _positions;
        private Vector3[] _prevPositions;
        private Vector3[] _velocities;
        private bool _initialized = false;
        private Vector3 _headTarget;
        private bool _hasHeadTarget = false;

        #endregion

        #region Public properties

        /// <summary>
        /// Current node positions (read-only)
        /// </summary>
        public Vector3[] Positions => _positions;

        /// <summary>
        /// Number of nodes
        /// </summary>
        public int NodeCount => _nodeCount;

        /// <summary>
        /// Length of each segment (distance between nodes)
        /// </summary>
        public float SegmentLength => _segmentLength;

        /// <summary>
        /// Sets the segment length (distance between nodes)
        /// This controls how tightly the body follows the head
        /// </summary>
        public void SetSegmentLength(float length)
        {
            if (length > 0)
            {
                _segmentLength = length;
            }
        }

        /// <summary>
        /// Whether the rope is initialized
        /// </summary>
        public bool IsInitialized => _initialized;

        #endregion

        #region Unity messages

        private void FixedUpdate()
        {
            // Rope physics is disabled during discrete stepping
            // Only used for visual smoothing via SetNodePosition calls
            // Do not run physics simulation here
            // if (!_initialized || !enabled)
            //     return;
            // Simulate(Time.fixedDeltaTime);
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Initializes the rope with specified node count and segment length
        /// </summary>
        public void Initialize(int nodeCount, float segmentLength)
        {
            _nodeCount = nodeCount;
            _segmentLength = segmentLength;

            _positions = new Vector3[_nodeCount];
            _prevPositions = new Vector3[_nodeCount];
            _velocities = new Vector3[_nodeCount];

            // Initialize nodes in a straight line
            Vector3 startPos = transform.position;
            for (int i = 0; i < _nodeCount; i++)
            {
                _positions[i] = startPos + Vector3.left * i * _segmentLength;
                _prevPositions[i] = _positions[i];
                _velocities[i] = Vector3.zero;
            }

            _initialized = true;
            _hasHeadTarget = false;
        }

        /// <summary>
        /// Initializes the rope from existing world positions (bent snake from level data)
        /// positionsHeadToTail: ordered from head (index 0) to tail (last index)
        /// </summary>
        public void InitializeFromPositions(System.Collections.Generic.IList<Vector3> positionsHeadToTail, float segmentLength)
        {
            if (positionsHeadToTail == null || positionsHeadToTail.Count < 2)
            {
                Debug.LogError("SnakeRope.InitializeFromPositions: Need at least 2 positions!");
                return;
            }

            _nodeCount = positionsHeadToTail.Count;
            _segmentLength = segmentLength;

            _positions = new Vector3[_nodeCount];
            _prevPositions = new Vector3[_nodeCount];
            _velocities = new Vector3[_nodeCount];

            // Copy positions into rope arrays
            for (int i = 0; i < _nodeCount; i++)
            {
                _positions[i] = positionsHeadToTail[i];
                _prevPositions[i] = positionsHeadToTail[i]; // Start with no velocity
                _velocities[i] = Vector3.zero;
            }

            _initialized = true;
            _hasHeadTarget = false;
        }

        /// <summary>
        /// Sets the target position for the head (node 0)
        /// </summary>
        public void SetHeadTarget(Vector3 worldPos)
        {
            _headTarget = worldPos;
            _hasHeadTarget = true;
        }

        /// <summary>
        /// Sets the position of a specific node (for visual smoothing)
        /// </summary>
        public void SetNodePosition(int index, Vector3 position)
        {
            if (!_initialized || index < 0 || index >= _nodeCount)
                return;

            _positions[index] = position;
            // Keep previous position in sync for smooth interpolation
            _prevPositions[index] = position;
        }

        /// <summary>
        /// Sets the head position directly (teleports head, use sparingly)
        /// </summary>
        public void SetHeadPosition(Vector3 worldPos)
        {
            if (!_initialized)
                return;

            Vector3 offset = worldPos - _positions[0];
            for (int i = 0; i < _nodeCount; i++)
            {
                _positions[i] += offset;
                _prevPositions[i] += offset;
            }
        }

        /// <summary>
        /// Sets whether the tail should be locked in place
        /// </summary>
        public void SetTailLock(bool locked)
        {
            _lockTail = locked;
        }

        /// <summary>
        /// Simulates one physics step
        /// </summary>
        public void Simulate(float dt)
        {
            if (!_initialized || dt <= 0)
                return;

            // Verlet integration step
            for (int i = 0; i < _nodeCount; i++)
            {
                // Store current position
                Vector3 currentPos = _positions[i];

                // Calculate velocity from previous frame
                Vector3 velocity = (_positions[i] - _prevPositions[i]) * _damping;

                // Apply gravity (set to zero for controlled motion)
                Vector3 gravity = Vector3.zero;

                // Update position using Verlet
                _positions[i] += velocity + gravity * dt * dt;

                // Store previous position
                _prevPositions[i] = currentPos;
            }

            // Apply head target constraint
            if (_hasHeadTarget)
            {
                _positions[0] = _headTarget;
            }

            // Apply tail lock constraint
            if (_lockTail)
            {
                // Tail is last node - keep it in place
                int tailIndex = _nodeCount - 1;
                _positions[tailIndex] = _prevPositions[tailIndex];
            }

            // Apply segment length constraints (iterative solver)
            // This creates the cascading effect: head moves first, then each body node follows in order
            for (int iteration = 0; iteration < _constraintIterations; iteration++)
            {
                // Constrain each segment to maintain length
                // Process from head to tail (forward pass) to create natural following behavior
                for (int i = 0; i < _nodeCount - 1; i++)
                {
                    Vector3 delta = _positions[i + 1] - _positions[i];
                    float distance = delta.magnitude;

                    if (distance > 0.0001f)
                    {
                        float diff = (distance - _segmentLength) / distance;
                        Vector3 correction = delta * diff * 0.5f;

                        // Apply correction (distribute between both nodes)
                        // Head (node 0) is controlled by target, so don't move it
                        // Body nodes (1 to n-2) can move freely
                        // Tail (node n-1) can move unless locked
                        if (i > 0 || !_hasHeadTarget) // Don't move head if target is set
                        {
                            _positions[i] += correction;
                        }
                        if (i < _nodeCount - 2 || !_lockTail) // Don't move tail if locked
                        {
                            _positions[i + 1] -= correction;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Gets the position of a specific node
        /// </summary>
        public Vector3 GetNodePosition(int index)
        {
            if (!_initialized || index < 0 || index >= _nodeCount)
                return Vector3.zero;

            return _positions[index];
        }

        /// <summary>
        /// Gets the direction from one node to the next (for orientation)
        /// </summary>
        public Vector3 GetNodeDirection(int index)
        {
            if (!_initialized || index < 0 || index >= _nodeCount - 1)
                return Vector3.up;

            Vector3 delta = _positions[index + 1] - _positions[index];
            if (delta.sqrMagnitude > 0.0001f)
            {
                return delta.normalized;
            }
            return Vector3.up;
        }

        /// <summary>
        /// Resets the rope to a straight line from start to end
        /// </summary>
        public void ResetToLine(Vector3 startPos, Vector3 endPos)
        {
            if (!_initialized)
                return;

            Vector3 direction = (endPos - startPos).normalized;
            float totalLength = (_nodeCount - 1) * _segmentLength;
            Vector3 actualEnd = startPos + direction * totalLength;

            for (int i = 0; i < _nodeCount; i++)
            {
                float t = (float)i / (_nodeCount - 1);
                _positions[i] = Vector3.Lerp(startPos, actualEnd, t);
                _prevPositions[i] = _positions[i];
                _velocities[i] = Vector3.zero;
            }
        }

        /// <summary>
        /// Resets rope nodes to given positions (head→tail order)
        /// Useful for syncing rope to current segment transforms before movement
        /// </summary>
        public void ResetToPositions(System.Collections.Generic.IList<Vector3> positions)
        {
            if (!_initialized || positions == null || positions.Count != _nodeCount)
            {
                Debug.LogWarning($"SnakeRope.ResetToPositions: Invalid positions count. Expected {_nodeCount}, got {positions?.Count ?? 0}");
                return;
            }

            for (int i = 0; i < _nodeCount; i++)
            {
                _positions[i] = positions[i];
                _prevPositions[i] = positions[i]; // Reset previous to current (no velocity)
                _velocities[i] = Vector3.zero;
            }
        }

        /// <summary>
        /// Rebuilds rope nodes from positions, ensuring adjacent nodes are exactly _segmentLength apart
        /// This ensures rope spacing matches the squeezed spacing even if input positions have different spacing
        /// </summary>
        public void RebuildNodesFromPositions(System.Collections.Generic.IList<Vector3> positions, float segmentLength)
        {
            if (positions == null || positions.Count < 2)
            {
                Debug.LogError("SnakeRope.RebuildNodesFromPositions: Need at least 2 positions!");
                return;
            }

            _segmentLength = segmentLength;
            
            // If not initialized, initialize with the correct node count
            if (!_initialized)
            {
                _nodeCount = positions.Count;
                _positions = new Vector3[_nodeCount];
                _prevPositions = new Vector3[_nodeCount];
                _velocities = new Vector3[_nodeCount];
            }
            else if (_nodeCount != positions.Count)
            {
                // Resize arrays if node count changed
                _nodeCount = positions.Count;
                _positions = new Vector3[_nodeCount];
                _prevPositions = new Vector3[_nodeCount];
                _velocities = new Vector3[_nodeCount];
            }

            // Build a polyline from input positions
            List<Vector3> polyline = new List<Vector3>(positions);
            
            // Place nodes along the polyline with exact segmentLength spacing
            _positions[0] = polyline[0]; // Head at first position
            
            float remainingDistance = 0f;
            int polylineIndex = 0;
            
            for (int nodeIndex = 1; nodeIndex < _nodeCount; nodeIndex++)
            {
                float targetDistance = nodeIndex * _segmentLength;
                
                // Find position along polyline at targetDistance
                float accumulated = 0f;
                for (int p = 0; p < polyline.Count - 1; p++)
                {
                    Vector3 a = polyline[p];
                    Vector3 b = polyline[p + 1];
                    float segLen = Vector3.Distance(a, b);
                    
                    if (segLen <= 0.0001f) continue;
                    
                    if (accumulated + segLen >= targetDistance)
                    {
                        float t = (targetDistance - accumulated) / segLen;
                        _positions[nodeIndex] = Vector3.Lerp(a, b, t);
                        break;
                    }
                    
                    accumulated += segLen;
                }
                
                // If we couldn't place it (polyline too short), place at end
                if (nodeIndex < _nodeCount && _positions[nodeIndex] == Vector3.zero)
                {
                    _positions[nodeIndex] = polyline[polyline.Count - 1];
                }
            }
            
            // Ensure tail is at last polyline position
            _positions[_nodeCount - 1] = polyline[polyline.Count - 1];
            
            // Reset previous positions and velocities
            for (int i = 0; i < _nodeCount; i++)
            {
                _prevPositions[i] = _positions[i];
                _velocities[i] = Vector3.zero;
            }
            
            _initialized = true;
        }

        #endregion
    }
}

