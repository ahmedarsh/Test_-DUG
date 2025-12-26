using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Controls snake head movement along a path while rope physics handles body following
    /// Only moves the head target; rope nodes follow naturally
    /// </summary>
    public class SnakeController : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private SnakeRope _snakeRope;
        [SerializeField] private float _moveSpeed = 1f;
        [SerializeField] private bool _useFixedUpdate = false;

        #endregion

        #region Private properties

        private ISnakePath _currentPath;
        private float _pathProgress = 0f;
        private bool _isMoving = false;
        private Action _onCompleteCallback;
        private Coroutine _moveCoroutine;

        #endregion

        #region Public properties

        /// <summary>
        /// Whether the snake is currently moving along a path
        /// </summary>
        public bool IsMoving => _isMoving;

        /// <summary>
        /// Current progress along path [0, 1]
        /// </summary>
        public float PathProgress => _pathProgress;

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
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Plays movement along a list of world waypoints
        /// </summary>
        public void PlayPath(List<Vector3> worldWaypoints, float speed, Action onComplete)
        {
            if (worldWaypoints == null || worldWaypoints.Count < 2)
            {
                Debug.LogWarning("SnakeController.PlayPath: Invalid waypoints!");
                onComplete?.Invoke();
                return;
            }

            WaypointPath path = new WaypointPath(worldWaypoints);
            PlaySpline(path, speed, onComplete);
        }

        /// <summary>
        /// Plays movement along a path provider
        /// </summary>
        public void PlaySpline(ISnakePath pathProvider, float speed, Action onComplete)
        {
            if (pathProvider == null)
            {
                Debug.LogWarning("SnakeController.PlaySpline: Path provider is null!");
                onComplete?.Invoke();
                return;
            }

            if (_snakeRope == null || !_snakeRope.IsInitialized)
            {
                Debug.LogWarning("SnakeController.PlaySpline: SnakeRope not initialized!");
                onComplete?.Invoke();
                return;
            }

            // Stop any existing movement
            StopMovement();

            _currentPath = pathProvider;
            _moveSpeed = speed;
            _onCompleteCallback = onComplete;
            _pathProgress = 0f;
            _isMoving = true;

            // Start movement coroutine
            _moveCoroutine = StartCoroutine(MoveAlongPathCoroutine());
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
            _currentPath = null;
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

        private IEnumerator MoveAlongPathCoroutine()
        {
            if (_currentPath == null || _snakeRope == null)
            {
                _isMoving = false;
                _onCompleteCallback?.Invoke();
                yield break;
            }

            // Initialize head position to start of path
            Vector3 startPos = _currentPath.Evaluate(0f);
            _snakeRope.SetHeadTarget(startPos);

            float pathLength = _currentPath.Length;
            float distanceTraveled = 0f;

            while (_pathProgress < 1f && _isMoving)
            {
                float deltaTime = _useFixedUpdate ? Time.fixedDeltaTime : Time.deltaTime;

                // Calculate distance to move this frame
                float moveDistance = _moveSpeed * deltaTime;
                distanceTraveled += moveDistance;

                // Update progress based on distance
                if (pathLength > 0.0001f)
                {
                    _pathProgress = Mathf.Clamp01(distanceTraveled / pathLength);
                }
                else
                {
                    // Fallback: use time-based progress if length is invalid
                    _pathProgress = Mathf.Clamp01(_pathProgress + moveDistance);
                }

                // Update head target position
                Vector3 targetPos = _currentPath.Evaluate(_pathProgress);
                _snakeRope.SetHeadTarget(targetPos);

                yield return _useFixedUpdate ? new WaitForFixedUpdate() : null;
            }

            // Ensure we reach the end
            if (_pathProgress < 1f)
            {
                Vector3 endPos = _currentPath.Evaluate(1f);
                _snakeRope.SetHeadTarget(endPos);
                _pathProgress = 1f;
            }

            _isMoving = false;
            _onCompleteCallback?.Invoke();
        }

        #endregion
    }
}

