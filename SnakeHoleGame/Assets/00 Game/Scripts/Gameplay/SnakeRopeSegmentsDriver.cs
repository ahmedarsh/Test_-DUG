using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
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

