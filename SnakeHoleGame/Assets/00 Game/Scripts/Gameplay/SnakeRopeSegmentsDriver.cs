using System.Collections.Generic;
using UnityEngine;

namespace SnakeHole
{
    /// <summary>
    /// Syncs spawned snake segment transforms to SnakeRope node positions
    /// Does NOT spawn segments - only syncs existing segments to rope physics
    /// </summary>
    public class SnakeRopeSegmentsDriver : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private SnakeRope _rope;
        [SerializeField] private Transform _head;
        [SerializeField] private Transform _tail;
        [SerializeField] private List<Transform> _bodies = new List<Transform>();

        #endregion

        #region Private properties

        private bool _initialized = false;

        #endregion

        #region Unity messages

        private void LateUpdate()
        {
            if (!_initialized || _rope == null || !_rope.IsInitialized)
                return;

            SyncSegmentsToRope();
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Initializes the driver with segment references
        /// </summary>
        public void Init(Transform head, List<Transform> bodies, Transform tail, SnakeRope rope)
        {
            _head = head;
            _bodies = bodies != null ? new List<Transform>(bodies) : new List<Transform>();
            _tail = tail;
            _rope = rope;

            _initialized = _rope != null && _head != null && _tail != null;
        }

        /// <summary>
        /// Syncs rope nodes to current segment transform positions BEFORE enabling the driver
        /// This prevents pop when rope physics starts
        /// Builds positions in head→tail order (rope expects this)
        /// </summary>
        public void SyncRopeToSegmentsNow()
        {
            if (!_initialized || _rope == null)
            {
                Debug.LogWarning("SnakeRopeSegmentsDriver.SyncRopeToSegmentsNow: Not initialized!");
                return;
            }

            // Build list of positions in head→tail order (rope expects this)
            List<Vector3> positions = new List<Vector3>();
            
            // Head first
            if (_head != null)
            {
                positions.Add(_head.position);
            }
            
            // Body segments in order
            if (_bodies != null)
            {
                foreach (var body in _bodies)
                {
                    if (body != null)
                    {
                        positions.Add(body.position);
                    }
                }
            }
            
            // Tail last
            if (_tail != null)
            {
                positions.Add(_tail.position);
            }

            if (positions.Count < 2)
            {
                Debug.LogWarning("SnakeRopeSegmentsDriver.SyncRopeToSegmentsNow: Need at least 2 segments!");
                return;
            }

            // Get segment spacing from SnakeEntity
            SnakeEntity entity = GetComponent<SnakeEntity>();
            float segmentSpacing = entity != null ? entity.SegmentSpacing : _rope.SegmentLength;

            // Rebuild rope nodes with correct spacing
            _rope.RebuildNodesFromPositions(positions, segmentSpacing);
            
#if UNITY_EDITOR
            // Debug: verify spacing
            if (_rope.NodeCount >= 2)
            {
                float actualSpacing = Vector3.Distance(_rope.GetNodePosition(0), _rope.GetNodePosition(1));
                float tolerance = 0.01f;
                if (Mathf.Abs(actualSpacing - segmentSpacing) > tolerance)
                {
                    Debug.LogWarning($"[SnakeRopeSegmentsDriver] Spacing mismatch after sync: expected {segmentSpacing:F3}, got {actualSpacing:F3}");
                }
                else
                {
                    Debug.Log($"[SnakeRopeSegmentsDriver] Rope synced successfully: spacing={actualSpacing:F3}");
                }
            }
#endif
        }

        #endregion

        #region Private methods

        /// <summary>
        /// Syncs segment transforms to rope node positions and rotations
        /// </summary>
        private void SyncSegmentsToRope()
        {
            int nodeCount = _rope.NodeCount;
            int segmentIndex = 0;

            // Head at node 0
            if (_head != null && segmentIndex < nodeCount)
            {
                Vector3 headPos = _rope.GetNodePosition(0);
                Vector3 headDir = _rope.GetNodeDirection(0);
                _head.position = headPos;
                
                // Set rotation so forward axis matches movement direction on XZ plane
                if (headDir.sqrMagnitude > 0.0001f)
                {
                    // Project direction to XZ plane and create rotation
                    Vector3 xzDir = new Vector3(headDir.x, 0, headDir.z).normalized;
                    if (xzDir.sqrMagnitude > 0.0001f)
                    {
                        _head.rotation = Quaternion.LookRotation(xzDir, Vector3.up);
                    }
                }
                segmentIndex++;
            }

            // Body segments at nodes 1 to (nodeCount - 2)
            for (int i = 0; i < _bodies.Count && segmentIndex < nodeCount - 1; i++)
            {
                Transform body = _bodies[i];
                if (body != null)
                {
                    Vector3 bodyPos = _rope.GetNodePosition(segmentIndex);
                    Vector3 bodyDir = _rope.GetNodeDirection(segmentIndex);
                    body.position = bodyPos;
                    
                    // Set rotation so forward axis matches movement direction on XZ plane
                    if (bodyDir.sqrMagnitude > 0.0001f)
                    {
                        Vector3 xzDir = new Vector3(bodyDir.x, 0, bodyDir.z).normalized;
                        if (xzDir.sqrMagnitude > 0.0001f)
                        {
                            body.rotation = Quaternion.LookRotation(xzDir, Vector3.up);
                        }
                    }
                    segmentIndex++;
                }
            }

            // Tail at last node
            if (_tail != null && segmentIndex < nodeCount)
            {
                int tailNodeIndex = nodeCount - 1;
                Vector3 tailPos = _rope.GetNodePosition(tailNodeIndex);
                
                // Tail rotation: match previous segment direction (backward from tail to second-to-last)
                if (tailNodeIndex > 0)
                {
                    Vector3 tailDir = _rope.GetNodeDirection(tailNodeIndex - 1);
                    // Reverse direction for tail (it faces backward)
                    tailDir = -tailDir;
                    
                    if (tailDir.sqrMagnitude > 0.0001f)
                    {
                        Vector3 xzDir = new Vector3(tailDir.x, 0, tailDir.z).normalized;
                        if (xzDir.sqrMagnitude > 0.0001f)
                        {
                            _tail.rotation = Quaternion.LookRotation(xzDir, Vector3.up);
                        }
                    }
                }
                
                _tail.position = tailPos;
            }
        }

        #endregion
    }
}

