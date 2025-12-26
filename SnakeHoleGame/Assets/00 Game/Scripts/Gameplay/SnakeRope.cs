using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Verlet integration-based rope physics for smooth snake movement
    /// Uses position-based dynamics with segment length constraints
    /// </summary>
    public class SnakeRope : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private int _nodeCount = 20;
        [SerializeField] private float _segmentLength = 0.5f;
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
        /// Length of each segment
        /// </summary>
        public float SegmentLength => _segmentLength;

        /// <summary>
        /// Whether the rope is initialized
        /// </summary>
        public bool IsInitialized => _initialized;

        #endregion

        #region Unity messages

        private void FixedUpdate()
        {
            if (!_initialized)
                return;

            Simulate(Time.fixedDeltaTime);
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
            for (int iteration = 0; iteration < _constraintIterations; iteration++)
            {
                // Constrain each segment to maintain length
                for (int i = 0; i < _nodeCount - 1; i++)
                {
                    Vector3 delta = _positions[i + 1] - _positions[i];
                    float distance = delta.magnitude;

                    if (distance > 0.0001f)
                    {
                        float diff = (distance - _segmentLength) / distance;
                        Vector3 correction = delta * diff * 0.5f;

                        // Apply correction (distribute between both nodes)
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

        #endregion
    }
}

