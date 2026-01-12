using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace SnakeHole
{
    public class SnakeController : MonoBehaviour
    {
        #region Serialize properties
        [SerializeField] private SnakeRope _snakeRope;
        [SerializeField] private float _moveSpeed = 10f;
        [SerializeField] private bool _useFixedUpdate = false;
        [SerializeField] private float _segmentDistance = 0.5f;
        [SerializeField] private float _bodyFollowSpeed = 100f;
        
        [Header("Rotation Settings")]
        [SerializeField] private bool _snapRotation = true;
        [SerializeField] private float _rotationSpeed = 20f;
        
        [Header("Blocked Exit Settings")]
        [SerializeField] private LayerMask _blockedProbeMask = -1; // Default: all layers
       
        [SerializeField] private AudioSource snakeExitSound;
        #endregion

        #region Private properties
        private List<Vector3> _segmentWorldPositions = new List<Vector3>();
        private bool _positionsInitialized = false;
        private Queue<Vector3> _masterTrail = new Queue<Vector3>();
        private Vector3 _lastTrailPosition;
        private float _trailSpacing = 0.02f;
        private float _accumulatedTrailDistance = 0f;
        private List<Vector3> _headPath = new List<Vector3>();
        private bool _isMoving = false;
        private Action _onCompleteCallback;
        private Coroutine _moveCoroutine;
        private Tween _bumpTween;
        #endregion

        public bool IsMoving => _isMoving;
        public int SegmentCount => _segmentWorldPositions.Count;

        private void Start()
        {
            if (_snakeRope == null) _snakeRope = GetComponent<SnakeRope>();
            InitializeSegmentPositions();
        }

        private void LateUpdate()
        {
            if (_positionsInitialized && _snakeRope != null && _snakeRope.enabled)
                UpdateVisualSmoothing();
        }
        public void SetSegmentSpacing(float spacing, bool rebuildTrail = true)
        {
            _segmentDistance = Mathf.Max(0.01f, spacing);

            // Rebuild trail so following distance is correct immediately
            if (rebuildTrail && _positionsInitialized)
                InitializeTrails();
        }


        /*public void MoveSnakeAlongPath(List<Vector3> headPathWorldPoints, Action onComplete)
        {
            if (headPathWorldPoints == null || headPathWorldPoints.Count == 0) { onComplete?.Invoke(); return; }
            if (!_positionsInitialized) InitializeSegmentPositions();
            
            print("Path Added in controller");
            
            StopMovement();
            _snakeRope.enabled = true;
            GetComponent<SnakeRopeSegmentsDriver>().enabled = true;

            _headPath = headPathWorldPoints;
            _onCompleteCallback = onComplete;
            _isMoving = true;
            _moveCoroutine = StartCoroutine(MoveSnakeCoroutine());
        }*/
        public void MoveSnakeAlongPath(List<Vector3> headPathWorldPoints, Action onComplete)
        {
            snakeExitSound.Play();
            print("Move Snake");
            if (headPathWorldPoints == null || headPathWorldPoints.Count == 0) { onComplete?.Invoke(); return; }
            if (!_positionsInitialized) InitializeSegmentPositions();

            // SAFETY CHECK: Warn if MoveSnakeAlongPath is called while already moving
            // This catches callback overwriting bugs (e.g., double movement for storage)
            if (IsMoving)
            {
                Debug.LogWarning($"[SnakeController] MoveSnakeAlongPath called while moving for {gameObject.name}. This overwrites the previous callback. This indicates a double-movement bug.");
            }

            // cancel previous movement
            StopMovement(invokeCancelCallback: true);

            // CRITICAL: Sync spacing and rope BEFORE enabling rope/driver to prevent pop
            SnakeEntity entity = GetComponent<SnakeEntity>();
            if (entity != null)
            {
                float spacing = entity.SegmentSpacing;
                
                // Set spacing on controller and rope
                SetSegmentSpacing(spacing, rebuildTrail: true);
                if (_snakeRope != null)
                {
                    _snakeRope.SetSegmentLength(spacing);
                }
                
                // Sync rope to current segment positions with correct spacing
                SnakeRopeSegmentsDriver driver = GetComponent<SnakeRopeSegmentsDriver>();
                if (driver != null)
                {
                    driver.SyncRopeToSegmentsNow();
                }
                
#if UNITY_EDITOR
                Debug.Log($"[SnakeController] MoveSnakeAlongPath: Set spacing={spacing:F3}, _segmentDistance={_segmentDistance:F3}, rope._segmentLength={(_snakeRope != null ? _snakeRope.SegmentLength : 0):F3}");
#endif
            }

            _snakeRope.enabled = true;
            GetComponent<SnakeRopeSegmentsDriver>().enabled = true;

            _headPath = headPathWorldPoints;
            _onCompleteCallback = onComplete;
            _wasCancelled = false;

            _isMoving = true;
            _moveCoroutine = StartCoroutine(MoveSnakeCoroutine());
        }

        private bool _wasCancelled;

        private IEnumerator MoveSnakeCoroutine()
        {
            print(_headPath[0]+"   path 0  "+_isMoving+"    _isMoving   "+   _headPath.Count+"   _headPath.Count");
            int pathIndex = 0;
            while (_isMoving && pathIndex < _headPath.Count)
            {
                Vector3 target = _headPath[pathIndex];
                int headIdx = _segmentWorldPositions.Count - 1;
                Vector3 headPos = _segmentWorldPositions[headIdx];

                float dist = Vector3.Distance(headPos, target);
                //float dist = Vector2.Distance(new Vector2(headPos.x, headPos.z), new Vector2(target.x, target.z));
//                print(dist+"  disttt");
                if (dist < 0.03f)
                {
                  //  print("Distance reduced ");
                    // Snap head to target in XZ to avoid micro-stall
                    _segmentWorldPositions[headIdx] = new Vector3(target.x, headPos.y, target.z);
                    pathIndex++;
                    continue;
                }
                /*float dist = Vector3.Distance(headPos, target);
                if (dist < 0.05f)
                {
                    pathIndex++;
                    continue;
                }*/

                float step = Mathf.Min(_moveSpeed * (_useFixedUpdate ? Time.fixedDeltaTime : Time.deltaTime), dist);
                Vector3 newHeadPos = Vector3.MoveTowards(headPos, target, step);
                
                _segmentWorldPositions[headIdx] = newHeadPos;
                UpdateMasterTrail(newHeadPos);
                UpdateBodySegmentsFollowing();
                ApplyPositionsToTransforms();
                //print(pathIndex+"   path Index  "+_isMoving+"   ismoving   "+_headPath.Count);

                yield return _useFixedUpdate ? new WaitForFixedUpdate() : null;
            }

            _isMoving = false;

            // Only call completion if not cancelled
            print(_wasCancelled);
            if (!_wasCancelled)
            {
                print("call back called");
                _onCompleteCallback?.Invoke();
            }

            _onCompleteCallback = null;
            
            print("OnComplete Called");
           
            //_onCompleteCallback?.Invoke();
            _isMoving = false;
            print(_onCompleteCallback);
            print(_onCompleteCallback==null);
            print("OnComplete Called2 in invoke   ");
        }

        private void UpdateBodySegmentsFollowing()
        {
            float dt = _useFixedUpdate ? Time.fixedDeltaTime : Time.deltaTime;
            for (int i = _segmentWorldPositions.Count - 2; i >= 0; i--)
            {
                float targetDist = (_segmentWorldPositions.Count - 1 - i) * _segmentDistance;
                Vector3 pathPos = GetPositionFromTrail(targetDist);
                _segmentWorldPositions[i] = Vector3.Lerp(_segmentWorldPositions[i], pathPos, dt * _bodyFollowSpeed);
            }
        }

        private void ApplyPositionsToTransforms()
        {
            SnakeEntity entity = GetComponent<SnakeEntity>();
            for (int i = 0; i < _segmentWorldPositions.Count; i++)
            {
                Transform t = GetTransformForIndex(entity, i);
                if (t == null) continue;

                t.position = _segmentWorldPositions[i];

                // ROTATION SNAP LOGIC
                Vector3 dir = Vector3.zero;
                if (i < _segmentWorldPositions.Count - 1) // Look at segment in front
                    dir = (_segmentWorldPositions[i + 1] - _segmentWorldPositions[i]).normalized;
                else if (i > 0) // Head looks forward based on movement
                    dir = (_segmentWorldPositions[i] - _segmentWorldPositions[i - 1]).normalized;

                if (dir.sqrMagnitude > 0.001f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                    if (_snapRotation)
                    {
                        Vector3 euler = targetRot.eulerAngles;
                        euler.y = Mathf.Round(euler.y / 90f) * 90f;
                        targetRot = Quaternion.Euler(euler);
                    }
                    t.rotation = Quaternion.Slerp(t.rotation, targetRot, Time.deltaTime * _rotationSpeed);
                }
            }
        }

        private Vector3 GetPositionFromTrail(float distanceBack)
        {
            Vector3[] trail = _masterTrail.ToArray();
            float acc = 0;
            for (int i = trail.Length - 1; i > 0; i--)
            {
                float d = Vector3.Distance(trail[i], trail[i - 1]);
                acc += d;
                if (acc >= distanceBack) return Vector3.Lerp(trail[i - 1], trail[i], (acc - distanceBack) / d);
            }
            return trail.Length > 0 ? trail[0] : transform.position;
        }

        private void UpdateMasterTrail(Vector3 headPos)
        {
            float d = Vector3.Distance(headPos, _lastTrailPosition);
            _accumulatedTrailDistance += d;
            if (_accumulatedTrailDistance >= _trailSpacing)
            {
                _masterTrail.Enqueue(headPos);
                _lastTrailPosition = headPos;
                _accumulatedTrailDistance = 0f;
                int max = Mathf.CeilToInt((_segmentWorldPositions.Count * _segmentDistance) / _trailSpacing) + 10;
                while (_masterTrail.Count > max) _masterTrail.Dequeue();
            }
        }

        private Transform GetTransformForIndex(SnakeEntity e, int i)
        {
            if (i == 0) return e.TailTransform;
            if (i == _segmentWorldPositions.Count - 1) return e.HeadTransform;
            return (i - 1 < e.BodyTransforms.Count) ? e.BodyTransforms[i - 1] : null;
        }

        private void UpdateVisualSmoothing()
        {
            int count = _snakeRope.NodeCount;
            if (count != _segmentWorldPositions.Count) return;
            for (int r = 0; r < count; r++)
            {
                int sIdx = _segmentWorldPositions.Count - 1 - r;
                _snakeRope.SetNodePosition(r, Vector3.Lerp(_snakeRope.GetNodePosition(r), _segmentWorldPositions[sIdx], Time.deltaTime * _bodyFollowSpeed));
            }
        }

        public void InitializeSegmentPositions()
        {
            if (_positionsInitialized) return;
            SnakeEntity e = GetComponent<SnakeEntity>();
            _segmentWorldPositions.Clear();
            if (e.TailTransform != null) _segmentWorldPositions.Add(e.TailTransform.position);
            foreach (var b in e.BodyTransforms) _segmentWorldPositions.Add(b.position);
            if (e.HeadTransform != null) _segmentWorldPositions.Add(e.HeadTransform.position);
            _positionsInitialized = true;
            InitializeTrails();
        }

        private void InitializeTrails()
        {
            _masterTrail.Clear();
            _trailSpacing = 0.02f;
            for (int i = 0; i < _segmentWorldPositions.Count - 1; i++)
            {
                Vector3 s = _segmentWorldPositions[i], end = _segmentWorldPositions[i + 1];
                int steps = Mathf.CeilToInt(Vector3.Distance(s, end) / _trailSpacing);
                for (int j = 0; j < steps; j++) _masterTrail.Enqueue(Vector3.Lerp(s, end, (float)j / steps));
            }
            _lastTrailPosition = _segmentWorldPositions[_segmentWorldPositions.Count - 1];
            _masterTrail.Enqueue(_lastTrailPosition);
        }
        public void StopMovementAndRestore()
        {
            StopMovement();
            DisableRopePhysics();
        }

        /// <summary>
        /// Plays a "bump" animation when the snake is blocked from exiting
        /// Moves forward 0.3f units for 0.1s, then returns to start position for 0.1s
        /// Restores original positions AND rotations after animation
        /// </summary>
        public void PlayBlockedAnimation(Vector3 worldDirection)
        {
            // Stop any existing movement or animation
            StopMovement();
            if (_bumpTween != null && _bumpTween.IsActive())
            {
                _bumpTween.Kill();
            }

            SnakeEntity entity = GetComponent<SnakeEntity>();
            
            if (entity == null || entity.HeadTransform == null)
            {
                Debug.LogWarning("SnakeController.PlayBlockedAnimation: SnakeEntity or HeadTransform not found!");
                return;
            }

            SnakeClickable clickable = entity.HeadClickable;
            if(clickable) clickable.PlayHitEffect();

            // Store original positions AND rotations for all segments
            if (!_positionsInitialized)
            {
                InitializeSegmentPositions();
            }

            // Store original rotations
            List<Quaternion> originalRotations = new List<Quaternion>();
            for (int i = 0; i < _segmentWorldPositions.Count; i++)
            {
                Transform t = GetTransformForIndex(entity, i);
                if (t != null)
                {
                    originalRotations.Add(t.rotation);
                }
                else
                {
                    originalRotations.Add(Quaternion.identity);
                }
            }

            Vector3 bumpOffset = worldDirection.normalized * 0.3f;
            List<Vector3> originalPositions = new List<Vector3>(_segmentWorldPositions);
            List<Vector3> targetPositions = new List<Vector3>();
            foreach (var pos in originalPositions)
            {
                targetPositions.Add(pos + bumpOffset);
            }

            // Set moving flag to prevent clicks during animation
            _isMoving = true;

            // Enable rope temporarily for visual smoothing during bump
            if (_snakeRope != null)
            {
                _snakeRope.enabled = true;
                var driver = GetComponent<SnakeRopeSegmentsDriver>();
                if (driver != null) driver.enabled = true;
            }

            // Move all segments forward
            float duration = 0.1f;
            _bumpTween = DOTween.To(() => 0f, t =>
            {
                // Interpolate all segment positions
                for (int i = 0; i < _segmentWorldPositions.Count; i++)
                {
                    _segmentWorldPositions[i] = Vector3.Lerp(originalPositions[i], targetPositions[i], t);
                }
                ApplyPositionsToTransforms();
            }, 1f, duration)
            .SetEase(Ease.OutQuad)
            .OnComplete(() =>
            {
                // Return to original positions
                _bumpTween = DOTween.To(() => 0f, t =>
                {
                    // Interpolate all segment positions back
                    for (int i = 0; i < _segmentWorldPositions.Count; i++)
                    {
                        _segmentWorldPositions[i] = Vector3.Lerp(targetPositions[i], originalPositions[i], t);
                    }
                    ApplyPositionsToTransforms();
                }, 1f, duration)
                .SetEase(Ease.InQuad)
                .OnComplete(() =>
                {
                    // CRITICAL: Restore original rotations after animation
                    for (int i = 0; i < _segmentWorldPositions.Count; i++)
                    {
                        Transform t = GetTransformForIndex(entity, i);
                        if (t != null && i < originalRotations.Count)
                        {
                            t.rotation = originalRotations[i];
                        }
                    }

                    // Animation complete - restore state
                    _isMoving = false;
                    if (_snakeRope != null)
                    {
                        _snakeRope.enabled = false;
                        var driver = GetComponent<SnakeRopeSegmentsDriver>();
                        if (driver != null) driver.enabled = false;
                    }
                });
            });
        }

        public void EnableRopePhysics() 
        { 
            // Sync spacing and rope before enabling
            SnakeEntity entity = GetComponent<SnakeEntity>();
            if (entity != null)
            {
                float spacing = entity.SegmentSpacing;
                SetSegmentSpacing(spacing, rebuildTrail: true);
                if (_snakeRope != null)
                {
                    _snakeRope.SetSegmentLength(spacing);
                }
                
                SnakeRopeSegmentsDriver driver = GetComponent<SnakeRopeSegmentsDriver>();
                if (driver != null)
                {
                    driver.SyncRopeToSegmentsNow();
                }
            }
            
            _snakeRope.enabled = true; 
            GetComponent<SnakeRopeSegmentsDriver>().enabled = true; 
        }
        /*public void StopMovement() 
        { 
            print("Movement Stopped");
            if (_moveCoroutine != null) StopCoroutine(_moveCoroutine); 
            _isMoving = false;
            if (_bumpTween != null && _bumpTween.IsActive())
            {
                _bumpTween.Kill();
            }
        }*/
        public void StopMovement(bool invokeCancelCallback=false)
        {
            print("Movement Stopped");
            if (_moveCoroutine != null) StopCoroutine(_moveCoroutine);

            if (_isMoving && invokeCancelCallback)
            {
                _wasCancelled = true;
                // OPTIONAL: log so you can see interruptions
                Debug.LogWarning("[SnakeController] Movement cancelled before reaching destination.");
                // Optional: invoke a cancellation callback if you add one later
            }

            _isMoving = false;

            if (_bumpTween != null && _bumpTween.IsActive())
                _bumpTween.Kill();
        }

        public void SetGridParameters(float s, float g) 
        { 
            // Don't override _segmentDistance if it's already set from SnakeEntity.SegmentSpacing
            // Only set if it hasn't been initialized yet
            if (_segmentDistance <= 0.01f)
            {
                _segmentDistance = s + g;
            }
        }
        public void SetTailLock(bool l) => _snakeRope.SetTailLock(l);
        public void SetHeadTarget(Vector3 p) => _snakeRope.SetHeadTarget(p);
        public void DisableRopePhysics() { _snakeRope.enabled = false; GetComponent<SnakeRopeSegmentsDriver>().enabled = false; GetComponent<SnakeEntity>().RestoreToOriginalPositions(); _positionsInitialized = false; InitializeSegmentPositions(); }

        /// <summary>
        /// Plays a realistic blocked-exit animation: moves forward until hitting blocker, then returns
        /// Uses the same rope-enabled movement as normal exit (not a simple offset)
        /// </summary>
        public void PlayBlockedExitLikeHitAndReturn(
            Vector3 worldDirection,
            float maxProbeDistance,
            LayerMask blockMask,
            float clearance = 0.15f,
            float forwardEaseTime = 0f,
            float backwardEaseTime = 0f,
            Action onDone = null)
        {
            // Cancel any current movement/tween cleanly
            StopMovement(invokeCancelCallback: true);
            if (_bumpTween != null && _bumpTween.IsActive())
            {
                _bumpTween.Kill();
            }

            // Ensure positions are initialized
            if (!_positionsInitialized)
            {
                InitializeSegmentPositions();
            }

            SnakeEntity entity = GetComponent<SnakeEntity>();
            if (entity == null || entity.HeadTransform == null)
            {
                Debug.LogWarning("SnakeController.PlayBlockedExitLikeHitAndReturn: SnakeEntity or HeadTransform not found!");
                onDone?.Invoke();
                return;
            }

            // Play hit effect on head
            SnakeClickable clickable = entity.HeadClickable;
            if (clickable != null)
            {
                clickable.PlayHitEffect();
            }

            // Capture original positions and rotations
            List<Vector3> originalPositions = new List<Vector3>(_segmentWorldPositions);
            List<Quaternion> originalRotations = new List<Quaternion>();
            for (int i = 0; i < _segmentWorldPositions.Count; i++)
            {
                Transform t = GetTransformForIndex(entity, i);
                if (t != null)
                {
                    originalRotations.Add(t.rotation);
                }
                else
                {
                    originalRotations.Add(Quaternion.identity);
                }
            }

            // Enable rope + driver with spacing sync (same as MoveSnakeAlongPath)
            if (entity != null)
            {
                float spacing = entity.SegmentSpacing;
                SetSegmentSpacing(spacing, rebuildTrail: true);
                if (_snakeRope != null)
                {
                    _snakeRope.SetSegmentLength(spacing);
                }
                
                SnakeRopeSegmentsDriver driver = GetComponent<SnakeRopeSegmentsDriver>();
                if (driver != null)
                {
                    driver.SyncRopeToSegmentsNow();
                }
            }

            _snakeRope.enabled = true;
            GetComponent<SnakeRopeSegmentsDriver>().enabled = true;

            // Compute hit stop position
            int headIdx = _segmentWorldPositions.Count - 1;
            Vector3 headPos = _segmentWorldPositions[headIdx];
            Vector3 dir = worldDirection.normalized;
            
            // Probe forward
            RaycastHit[] hits = Physics.RaycastAll(
                headPos + dir * 0.05f, 
                dir, 
                maxProbeDistance, 
                blockMask, 
                QueryTriggerInteraction.Ignore
            );

            Vector3 stopPos;
            bool hitFound = false;
            float nearestDistance = float.MaxValue;
            Collider nearestHitCollider = null;

            // Find nearest valid hit (not from this snake)
            foreach (var hit in hits)
            {
                // Ignore hits from this snake's colliders
                if (hit.collider.transform.IsChildOf(transform) || hit.collider.transform == transform)
                {
                    continue;
                }

                if (hit.distance < nearestDistance)
                {
                    nearestDistance = hit.distance;
                    nearestHitCollider = hit.collider;
                    hitFound = true;
                }
            }

            if (hitFound)
            {
                stopPos = headPos + dir * Mathf.Max(0f, nearestDistance - clearance);
#if UNITY_EDITOR
                Debug.Log($"[SnakeController] Blocked exit: Hit {nearestHitCollider.name} at distance {nearestDistance:F3}, stopPos at {Vector3.Distance(headPos, stopPos):F3}");
#endif
            }
            else
            {
                float fallbackDistance = Mathf.Min(0.4f, maxProbeDistance);
                stopPos = headPos + dir * fallbackDistance;
#if UNITY_EDITOR
                Debug.Log($"[SnakeController] Blocked exit: No hit found, using fallback distance {fallbackDistance:F3}");
#endif
            }

            // Build paths: forward to stopPos, then return to original head position
            Vector3 originalHeadPos = originalPositions[headIdx];
            List<Vector3> forwardPath = new List<Vector3> { stopPos };
            List<Vector3> returnPath = new List<Vector3> { originalHeadPos };

            // Set moving flag to prevent clicks
            _isMoving = true;

            // Start the blocked movement coroutine
            StartCoroutine(BlockedHitAndReturnCoroutine(forwardPath, returnPath, originalPositions, originalRotations, entity, onDone));
        }

        /// <summary>
        /// Coroutine that handles forward and return movement for blocked exit
        /// Uses the same stepping logic as MoveSnakeCoroutine
        /// </summary>
        private IEnumerator BlockedHitAndReturnCoroutine(
            List<Vector3> forwardPath,
            List<Vector3> returnPath,
            List<Vector3> originalPositions,
            List<Quaternion> originalRotations,
            SnakeEntity entity,
            Action onDone)
        {
            // Phase 1: Move forward
            int pathIndex = 0;
            while (pathIndex < forwardPath.Count)
            {
                Vector3 target = forwardPath[pathIndex];
                int headIdx = _segmentWorldPositions.Count - 1;
                Vector3 headPos = _segmentWorldPositions[headIdx];

                float dist = Vector3.Distance(headPos, target);
                if (dist < 0.03f)
                {
                    _segmentWorldPositions[headIdx] = new Vector3(target.x, headPos.y, target.z);
                    pathIndex++;
                    continue;
                }

                float step = Mathf.Min(_moveSpeed * (_useFixedUpdate ? Time.fixedDeltaTime : Time.deltaTime), dist);
                Vector3 newHeadPos = Vector3.MoveTowards(headPos, target, step);
                
                _segmentWorldPositions[headIdx] = newHeadPos;
                UpdateMasterTrail(newHeadPos);
                UpdateBodySegmentsFollowing();
                ApplyPositionsToTransforms();

                yield return _useFixedUpdate ? new WaitForFixedUpdate() : null;
            }

            // Phase 2: Move back (immediately, rope stays enabled)
            pathIndex = 0;
            while (pathIndex < returnPath.Count)
            {
                Vector3 target = returnPath[pathIndex];
                int headIdx = _segmentWorldPositions.Count - 1;
                Vector3 headPos = _segmentWorldPositions[headIdx];

                float dist = Vector3.Distance(headPos, target);
                if (dist < 0.03f)
                {
                    _segmentWorldPositions[headIdx] = new Vector3(target.x, headPos.y, target.z);
                    pathIndex++;
                    continue;
                }

                float step = Mathf.Min(_moveSpeed * (_useFixedUpdate ? Time.fixedDeltaTime : Time.deltaTime), dist);
                Vector3 newHeadPos = Vector3.MoveTowards(headPos, target, step);
                
                _segmentWorldPositions[headIdx] = newHeadPos;
                UpdateMasterTrail(newHeadPos);
                UpdateBodySegmentsFollowing();
                ApplyPositionsToTransforms();

                yield return _useFixedUpdate ? new WaitForFixedUpdate() : null;
            }

            // Finish: Disable rope, restore exact positions and rotations
            _isMoving = false;

            // Disable rope + driver
            if (_snakeRope != null)
            {
                _snakeRope.enabled = false;
            }
            SnakeRopeSegmentsDriver driver = GetComponent<SnakeRopeSegmentsDriver>();
            if (driver != null)
            {
                driver.enabled = false;
            }

            // Restore exact original positions
            for (int i = 0; i < _segmentWorldPositions.Count && i < originalPositions.Count; i++)
            {
                _segmentWorldPositions[i] = originalPositions[i];
            }
            ApplyPositionsToTransforms();

            // Restore original rotations
            for (int i = 0; i < _segmentWorldPositions.Count && i < originalRotations.Count; i++)
            {
                Transform t = GetTransformForIndex(entity, i);
                if (t != null)
                {
                    t.rotation = originalRotations[i];
                }
            }

            // Rebuild trails for future movement stability
            InitializeTrails();

            // Invoke callback
            onDone?.Invoke();
        }
    }
}