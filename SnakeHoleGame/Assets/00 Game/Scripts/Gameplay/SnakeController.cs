using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Controls snake movement using a Master Trail system.
    /// This version fixes the initial "teleport" by populating the trail with the 
    /// snake's current physical shape before movement begins.
    /// </summary>
    public class SnakeController : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private SnakeRope _snakeRope;
        [SerializeField] private float _moveSpeed = 10f;
        [SerializeField] private bool _useFixedUpdate = false;

        [Header("Segment Spacing")]
        [Tooltip("Distance between each snake segment. Body segments maintain this spacing.")]
        [SerializeField] private float _segmentDistance = 0.5f;

        [Header("Body Following")]
        [Tooltip("How quickly body segments follow the path. Set to 100+ for rigid Bus Mania style.")]
        [SerializeField] private float _bodyFollowSpeed = 100f;

        #endregion

        #region Private properties

        // Authoritative positions (Index 0 = Tail, Index Count-1 = Head)
        private List<Vector3> _segmentWorldPositions = new List<Vector3>();
        private bool _positionsInitialized = false;

        // Master Trail System
        private Queue<Vector3> _masterTrail = new Queue<Vector3>();
        private Vector3 _lastTrailPosition;
        private float _trailSpacing = 0.02f;
        private float _accumulatedTrailDistance = 0f;

        // Movement state
        private List<Vector3> _headPath = new List<Vector3>();
        private bool _isMoving = false;
        private Action _onCompleteCallback;
        private Coroutine _moveCoroutine;

        // Grid info
        private float _gridCellSize = 1f;
        private float _gridGap = 0.1f;

        #endregion

        #region Public properties

        public bool IsMoving => _isMoving;
        public float PathProgress => _headPath.Count > 0 && _isMoving ? 0.5f : 0f;

        #endregion

        #region Unity messages

        private void Start()
        {
            if (_snakeRope == null) _snakeRope = GetComponent<SnakeRope>();
            InitializeSegmentPositions();
        }

        private void LateUpdate()
        {
            if (_positionsInitialized && _snakeRope != null && _snakeRope.IsInitialized && _snakeRope.enabled)
            {
                UpdateVisualSmoothing();
            }
        }

        #endregion

        #region Initialization

        public void SetGridParameters(float cellSize, float gap)
        {
            _gridCellSize = cellSize;
            _gridGap = gap;
            _segmentDistance = cellSize + gap;
        }

        public void InitializeSegmentPositions()
        {
            if (_positionsInitialized) return;

            SnakeEntity snakeEntity = GetComponent<SnakeEntity>();
            if (snakeEntity == null) return;

            _segmentWorldPositions.Clear();

            // Collect: Tail -> Body -> Head
            if (snakeEntity.TailTransform != null) _segmentWorldPositions.Add(snakeEntity.TailTransform.position);
            foreach (var b in snakeEntity.BodyTransforms) if (b != null) _segmentWorldPositions.Add(b.position);
            if (snakeEntity.HeadTransform != null) _segmentWorldPositions.Add(snakeEntity.HeadTransform.position);

            _positionsInitialized = _segmentWorldPositions.Count > 0;

            InitializeTrails();

            // Init visual rope (Head -> Tail order)
            if (_snakeRope != null && _positionsInitialized)
            {
                List<Vector3> ropePositions = new List<Vector3>();
                for (int i = _segmentWorldPositions.Count - 1; i >= 0; i--) ropePositions.Add(_segmentWorldPositions[i]);

                if (!_snakeRope.IsInitialized && ropePositions.Count >= 2)
                {
                    _snakeRope.InitializeFromPositions(ropePositions, _segmentDistance);
                }
            }
        }

        private void InitializeTrails()
        {
            _masterTrail.Clear();
            _trailSpacing = Mathf.Max(0.01f, _segmentDistance * 0.05f);

            if (_segmentWorldPositions.Count < 2) return;

            // FIX: Instead of just the head, we fill the trail with the current body layout.
            // We iterate from Tail (0) to Head (Last) and interpolate points between them.
            for (int i = 0; i < _segmentWorldPositions.Count - 1; i++)
            {
                Vector3 start = _segmentWorldPositions[i];
                Vector3 end = _segmentWorldPositions[i + 1];
                float distance = Vector3.Distance(start, end);
                int steps = Mathf.CeilToInt(distance / _trailSpacing);

                for (int s = 0; s < steps; s++)
                {
                    _masterTrail.Enqueue(Vector3.Lerp(start, end, (float)s / steps));
                }
            }

            // Ensure the very last point is the current head position
            Vector3 headPos = _segmentWorldPositions[_segmentWorldPositions.Count - 1];
            _masterTrail.Enqueue(headPos);
            _lastTrailPosition = headPos;
            _accumulatedTrailDistance = 0f;
        }

        #endregion

        #region Public Movement API

        public void MoveSnakeAlongPath(List<Vector3> headPathWorldPoints, Action onComplete)
        {
            if (headPathWorldPoints == null || headPathWorldPoints.Count == 0)
            {
                onComplete?.Invoke();
                return;
            }

            if (!_positionsInitialized) InitializeSegmentPositions();

            StopMovement();
            EnableRopePhysics();

            _headPath = new List<Vector3>(headPathWorldPoints);
            _onCompleteCallback = onComplete;
            _isMoving = true;
            _moveCoroutine = StartCoroutine(MoveSnakeDiscreteStepsCoroutine());
        }

        public void EnableRopePhysics()
        {
            if (_snakeRope == null) return;
            _snakeRope.SetSegmentLength(_segmentDistance);

            if (_positionsInitialized && _segmentWorldPositions.Count > 0)
            {
                List<Vector3> ropePositions = new List<Vector3>();
                for (int i = _segmentWorldPositions.Count - 1; i >= 0; i--) ropePositions.Add(_segmentWorldPositions[i]);
                if (_snakeRope.IsInitialized) _snakeRope.ResetToPositions(ropePositions);
            }

            _snakeRope.enabled = true;
            var driver = GetComponent<SnakeRopeSegmentsDriver>();
            if (driver != null) driver.enabled = true;
        }

        public void DisableRopePhysics()
        {
            if (_snakeRope != null) _snakeRope.enabled = false;
            var driver = GetComponent<SnakeRopeSegmentsDriver>();
            if (driver != null) driver.enabled = false;

            SnakeEntity snakeEntity = GetComponent<SnakeEntity>();
            if (snakeEntity != null) snakeEntity.RestoreToOriginalPositions();

            _positionsInitialized = false;
            InitializeSegmentPositions();
        }

        public void StopMovement()
        {
            if (_moveCoroutine != null) StopCoroutine(_moveCoroutine);
            _isMoving = false;
            _headPath.Clear();
        }

        public void StopMovementAndRestore()
        {
            StopMovement();
            DisableRopePhysics();
        }

        public float GetSegmentDistance() => _segmentDistance;

        public void SetSegmentDistance(float distance)
        {
            _segmentDistance = distance;
            if (_snakeRope != null && _snakeRope.IsInitialized) _snakeRope.SetSegmentLength(distance);
        }

        public void SetHeadTarget(Vector3 worldPos)
        {
            if (_snakeRope != null) _snakeRope.SetHeadTarget(worldPos);
        }

        public void SetTailLock(bool locked)
        {
            if (_snakeRope != null) _snakeRope.SetTailLock(locked);
        }

        #endregion

        #region Internal Movement Logic

        private IEnumerator MoveSnakeDiscreteStepsCoroutine()
        {
            int pathIndex = 0;
            Vector3 currentTarget = _headPath[0];

            while (_isMoving && pathIndex < _headPath.Count)
            {
                float deltaTime = _useFixedUpdate ? Time.fixedDeltaTime : Time.deltaTime;
                int headIdx = _segmentWorldPositions.Count - 1;
                Vector3 currentHeadPos = _segmentWorldPositions[headIdx];

                Vector3 toTarget = currentTarget - currentHeadPos;
                float distToTarget = toTarget.magnitude;

                if (distToTarget < 0.01f)
                {
                    pathIndex++;
                    if (pathIndex < _headPath.Count) currentTarget = _headPath[pathIndex];
                    else break;
                }
                else
                {
                    float moveStep = Mathf.Min(_moveSpeed * deltaTime, distToTarget);
                    Vector3 newHeadPos = currentHeadPos + (toTarget.normalized * moveStep);

                    _segmentWorldPositions[headIdx] = newHeadPos;

                    UpdateMasterTrail(newHeadPos);
                    UpdateBodySegmentsFollowing(deltaTime);
                    ApplySegmentPositionsToTransforms();
                }

                yield return _useFixedUpdate ? new WaitForFixedUpdate() : null;
            }

            _isMoving = false;
            _onCompleteCallback?.Invoke();
        }

        private void UpdateMasterTrail(Vector3 headPos)
        {
            float distSinceLast = Vector3.Distance(headPos, _lastTrailPosition);
            _accumulatedTrailDistance += distSinceLast;

            if (_accumulatedTrailDistance >= _trailSpacing)
            {
                _masterTrail.Enqueue(headPos);
                _lastTrailPosition = headPos;
                _accumulatedTrailDistance = 0f;

                // Keep trail length sufficient for snake length + buffer
                int maxPoints = Mathf.CeilToInt((_segmentWorldPositions.Count * _segmentDistance) / _trailSpacing) + 20;
                while (_masterTrail.Count > maxPoints) _masterTrail.Dequeue();
            }
        }

        private void UpdateBodySegmentsFollowing(float deltaTime)
        {
            if (_segmentWorldPositions.Count < 2) return;

            for (int i = _segmentWorldPositions.Count - 2; i >= 0; i--)
            {
                float targetDistFromHead = (_segmentWorldPositions.Count - 1 - i) * _segmentDistance;
                Vector3 targetPathPos = GetPositionFromTrail(targetDistFromHead);

                // Tight follow logic
                _segmentWorldPositions[i] = Vector3.Lerp(_segmentWorldPositions[i], targetPathPos, deltaTime * _bodyFollowSpeed);
            }
        }

        private Vector3 GetPositionFromTrail(float distanceBack)
        {
            if (_masterTrail.Count == 0) return transform.position;

            Vector3[] trailArray = _masterTrail.ToArray();
            float accumulated = 0f;

            for (int i = trailArray.Length - 1; i > 0; i--)
            {
                float step = Vector3.Distance(trailArray[i], trailArray[i - 1]);
                accumulated += step;

                if (accumulated >= distanceBack)
                {
                    float over = accumulated - distanceBack;
                    float t = (step > 0.0001f) ? (over / step) : 0f;
                    return Vector3.Lerp(trailArray[i - 1], trailArray[i], t);
                }
            }
            return trailArray[0];
        }

        private void ApplySegmentPositionsToTransforms()
        {
            SnakeEntity entity = GetComponent<SnakeEntity>();
            if (entity == null || !_positionsInitialized) return;

            int idx = 0;
            if (entity.TailTransform != null) entity.TailTransform.position = _segmentWorldPositions[idx++];
            foreach (var b in entity.BodyTransforms) if (b != null) b.position = _segmentWorldPositions[idx++];
            if (entity.HeadTransform != null) entity.HeadTransform.position = _segmentWorldPositions[idx];
        }

        private void UpdateVisualSmoothing()
        {
            int ropeCount = _snakeRope.NodeCount;
            if (ropeCount != _segmentWorldPositions.Count) return;

            float smoothing = Mathf.Clamp01(_bodyFollowSpeed * 1.5f * Time.deltaTime);

            for (int r = 0; r < ropeCount; r++)
            {
                int sIdx = _segmentWorldPositions.Count - 1 - r;
                Vector3 target = _segmentWorldPositions[sIdx];
                Vector3 current = _snakeRope.GetNodePosition(r);
                _snakeRope.SetNodePosition(r, Vector3.Lerp(current, target, smoothing));
            }
        }

        #endregion
    }
}