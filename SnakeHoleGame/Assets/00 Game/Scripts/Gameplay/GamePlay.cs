using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace ArrowsPuzzle
{
    public class GamePlay : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField]
        private GameManager _gameManager;

        [SerializeField] 
        private float _holdArrowThreshold = 0.5f;

        #endregion

        #region Private properties

        private Camera _camera;

        private Arrow _currentArrow = null;
        private IMovableSnake _currentMovable = null;

        private SnakeHoleCoordinator _coordinator;

        private BorderWaypoints _borderWaypoints;

        private SnakeExitChecker _snakeExitChecker;
        private int _gridRows;
        private int _gridCols;

        #endregion

        #region Public properties

        public GameManager GameManager => _gameManager;

        #endregion

        #region Events

        public event Action<Arrow> OnArrowCleared;

        public event Action<Arrow> OnArrowHit;

        #endregion

        #region Unity messages

        private void Start()
        {
            _camera = Camera.main;
            _coordinator = FindObjectOfType<SnakeHoleCoordinator>();
            _borderWaypoints = FindObjectOfType<BorderWaypoints>();
            
            // Get grid dimensions from level builder or level data
            var levelBuilder = FindObjectOfType<SnakeHoleLevelBuilder>();
            if (levelBuilder != null)
            {
                // Try to get grid dimensions from level builder
                // For now, use default values - will be set when level loads
                _gridRows = 10;
                _gridCols = 10;
            }
            
            _snakeExitChecker = new SnakeExitChecker(_gridRows, _gridCols);
        }

        /// <summary>
        /// Initializes the exit checker with grid dimensions (called by level builder)
        /// </summary>
        public void InitializeExitChecker(int gridRows, int gridCols)
        {
            _gridRows = gridRows;
            _gridCols = gridCols;
            _snakeExitChecker = new SnakeExitChecker(_gridRows, _gridCols);
        }

        /// <summary>
        /// Registers a snake in the exit checker
        /// </summary>
        public void RegisterSnake(SnakeEntity snake, List<GridPosGameplay> cells)
        {
            if (_snakeExitChecker != null && snake != null)
            {
                _snakeExitChecker.RegisterSnake(snake, cells);
            }
        }

        /// <summary>
        /// Unregisters a snake from the exit checker
        /// </summary>
        public void UnregisterSnake(SnakeEntity snake, List<GridPosGameplay> cells)
        {
            if (_snakeExitChecker != null && snake != null)
            {
                _snakeExitChecker.UnregisterSnake(snake, cells);
            }
        }

        private float _holdTime = 0;

        private bool _isHolding = false;

        private void LateUpdate()
        {
            if (!_gameManager.IsPlaying)
            {
                return;
            }
            if (!_gameManager.EnableInteract)
            {
                return;
            }
            if (_gameManager.IsGameOver || _gameManager.IsGameCompleted)
            {
                return;
            }

            //first tap
            if (_currentMovable == null && Input.GetMouseButtonDown(0))
            {
                FirstTapHandler();
            }

            if (_currentMovable != null)
            {
                TapOrHoldHandler();
            }
        }

        private void FirstTapHandler()
        {
            // Check for UI blocking
            if (UnityEngine.EventSystems.EventSystem.current != null && 
                UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            var position = _camera.ScreenToWorldPoint(Input.mousePosition);
            position.z = 0;
            _holdTime = 0;
            
            // Check for snake/arrow click using raycast
            Ray ray = _camera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            
            if (Physics.Raycast(ray, out hit))
            {
                // Check for SnakeClickable (snakes)
                SnakeClickable snakeClickable = hit.collider.GetComponent<SnakeClickable>();
                if (snakeClickable != null)
                {
                    SnakeEntity snakeEntity = snakeClickable.GetSnakeEntity();
                    if (snakeEntity != null)
                    {
                        _currentMovable = snakeEntity;
                        _currentArrow = null;
                        return;
                    }
                }
                
                // Check for Arrow (legacy)
                Arrow arrow = hit.collider.GetComponent<Arrow>();
                if (arrow != null)
                {
                    _currentMovable = arrow;
                    _currentArrow = arrow;
                    return;
                }
            }
            
            // Fallback: check distance to all snakes/arrows
            CheckClickByDistance(position);
        }

        private void TapOrHoldHandler()
        {
            _holdTime += Time.deltaTime;
            if (_holdTime > _holdArrowThreshold)
            {
                _isHolding = true;
                Arrow arrow = _currentMovable as Arrow;
                if (arrow != null)
                {
                    arrow.Highlight();
                    EventManager.GamePlay.OnArrowHighlightEvent(arrow);
                }
                // TODO: Add snake highlight if needed
            }

            if (Input.GetMouseButtonUp(0))
            {
                //holding an arrow action
                if (_isHolding)
                {
                    _isHolding = false;
                    Arrow arrow = _currentMovable as Arrow;
                    if (arrow != null)
                    {
                        arrow.UnHighlight();
                        EventManager.GamePlay.OnArrowUnHighlightEvent(arrow);
                    }
                }
                else //quick tap and release action
                {
                    Arrow arrow = _currentMovable as Arrow;
                    if (arrow != null)
                    {
                        arrow.Normal();
                    }
                    Go(_currentMovable);
                }
                _holdTime = 0;
                _currentArrow = null;
                _currentMovable = null;
            }
        }

        #endregion

        private void Go(IMovableSnake movable)
        {
            SnakeEntity snake = movable as SnakeEntity;
            Arrow arrow = movable as Arrow;
            
            // For snakes, check exit blocking using new system
            if (snake != null)
            {
                HandleSnakeExit(snake);
                return;
            }
            
            // For arrows, use legacy system (keep for backward compatibility)
            if (arrow != null)
            {
                HandleArrowExit(arrow);
                return;
            }
        }

        /// <summary>
        /// Handles snake exit logic using new blocking system
        /// </summary>
        private void HandleSnakeExit(SnakeEntity snake)
        {
            if (snake == null || _snakeExitChecker == null)
            {
                return;
            }

            // Check if snake can exit
            SnakeEntity blockingSnake;
            bool canExit = _snakeExitChecker.CanSnakeExit(snake, out blockingSnake);

            if (canExit)
            {
                // Unblocked - snake can exit
                HandleSnakeExitUnblocked(snake);
            }
            else
            {
                // Blocked - show collision animation and return to start
                HandleSnakeExitBlocked(snake, blockingSnake);
            }
        }

        /// <summary>
        /// Handles unblocked snake exit using discrete stepping
        /// Builds exit path: forward until boundary, then border waypoints, then destination
        /// </summary>
        private void HandleSnakeExitUnblocked(SnakeEntity snake)
        {
            SnakeController controller = snake.GetComponent<SnakeController>();
            if (controller == null)
            {
                Debug.LogWarning("GamePlay.HandleSnakeExitUnblocked: SnakeController not found!");
                return;
            }

            // Unregister snake from exit checker
            if (snake.Nodes != null)
            {
                List<GridPosGameplay> cells = new List<GridPosGameplay>();
                foreach (var node in snake.Nodes)
                {
                    cells.Add(new GridPosGameplay { r = node.y, c = node.x }); // Convert (x,y) to (row,col)
                }
                UnregisterSnake(snake, cells);
            }

            // Get grid info from exit checker
            int gridRows = _snakeExitChecker != null ? _snakeExitChecker.GridRows : 10;
            int gridCols = _snakeExitChecker != null ? _snakeExitChecker.GridCols : 10;

            // Get grid parameters from level builder (or use defaults)
            SnakeHoleLevelBuilder builder = FindObjectOfType<SnakeHoleLevelBuilder>();
            float cellSize = 1f;
            float gap = 0.1f;
            Vector3 gridOrigin = Vector3.zero;

            if (builder != null)
            {
                // Try to get grid info from builder
                cellSize = builder.GetCellSize();
                gap = builder.GetGap();
                gridOrigin = builder.GetGridOrigin();
            }

            // Set grid parameters on controller
            controller.SetGridParameters(cellSize, gap);

            // Get destination (hole or storage)
            Transform holeEntry = null;
            Transform storageEntry = null;
            if (_coordinator != null)
            {
                Transform targetTransform = _coordinator.RegisterRemovedSnakeAndGetTarget(snake);
                if (targetTransform != null)
                {
                    // Check if it's a hole or storage
                    Hole hole = targetTransform.GetComponent<Hole>();
                    if (hole != null)
                    {
                        holeEntry = targetTransform;
                    }
                    else
                    {
                        storageEntry = targetTransform;
                    }
                }
            }

            // Build exit path using resolver
            List<Vector3> exitPath = SnakeExitPathResolver.BuildExitPath(
                snake,
                _borderWaypoints,
                gridOrigin,
                gridRows,
                gridCols,
                cellSize,
                gap,
                holeEntry != null ? holeEntry.position : (Vector3?)null,
                storageEntry != null ? storageEntry.position : (Vector3?)null
            );

            if (exitPath.Count == 0)
            {
                Debug.LogWarning("GamePlay.HandleSnakeExitUnblocked: Exit path is empty!");
                MovableGoForwardCallback(snake);
                return;
            }

            // Enable rope for visual smoothing
            controller.EnableRopePhysics();

            // Move snake along discrete path
            controller.MoveSnakeAlongPath(exitPath, () =>
            {
                MovableGoForwardCallback(snake);
            });
        }

        /// <summary>
        /// Handles blocked snake exit (collision animation)
        /// </summary>
        private void HandleSnakeExitBlocked(SnakeEntity snake, SnakeEntity blockingSnake)
        {
            // Get head position for animation
            Vector3 headOriginalPos = Vector3.zero;
            if (snake.HeadTransform != null)
            {
                headOriginalPos = snake.HeadTransform.position;
            }
            else if (snake.transform != null)
            {
                headOriginalPos = snake.transform.position;
            }

            // Enable rope temporarily for animation
            SnakeController controller = snake.GetComponent<SnakeController>();
            if (controller != null)
            {
                controller.EnableRopePhysics();
            }

            Vector3 forwardOffset = Vector3.forward * 0.2f; // Small forward movement
            if (snake.HeadTransform != null)
            {
                // Animate head forward slightly
                snake.HeadTransform.DOMove(headOriginalPos + forwardOffset, 0.1f)
                    .SetEase(DG.Tweening.Ease.OutQuad)
                    .OnComplete(() =>
                    {
                        // Restore to original grid positions and disable rope
                        if (controller != null)
                        {
                            controller.StopMovementAndRestore();
                        }

                        // Trigger haptic feedback (if available)
                        #if UNITY_ANDROID || UNITY_IOS
                        Handheld.Vibrate();
                        #endif

                        // Camera shake
                        if (_camera != null)
                        {
                            float shakingStrength = 0.04f;
                            _camera.transform.DOShakePosition(0.4f,
                                new Vector3(shakingStrength, shakingStrength));
                        }

                        // Reset state
                        _currentMovable = null;
                        _currentArrow = null;
                    });
            }
            else
            {
                // Fallback: just restore and disable rope
                if (controller != null)
                {
                    controller.StopMovementAndRestore();
                }
                _currentMovable = null;
                _currentArrow = null;
            }
        }

        /// <summary>
        /// Handles arrow exit (legacy system)
        /// </summary>
        private void HandleArrowExit(Arrow arrow)
        {
            // Keep legacy arrow logic for backward compatibility
            // This can be removed once all arrows are converted to snakes
            if (_gameManager != null && _gameManager.MapManager != null)
            {
                var can = _gameManager.MapManager.MovableCanGo(arrow, out var hitId, out var hitNode);
                if (can)
                {
                    _gameManager.MapManager.RemoveMovable(arrow);
                    _gameManager.MapManager.ShowMovableDots(arrow);
                    arrow.Normal();

                    Transform targetTransform = null;
                    if (_coordinator != null)
                    {
                        targetTransform = _coordinator.RegisterRemovedSnakeAndGetTarget(arrow);
                    }

                    if (targetTransform != null && _borderWaypoints != null)
                    {
                        // Arrow implements IMovableSnake explicitly, so cast to interface
                        IMovableSnake movableArrow = arrow;
                        movableArrow.RouteToHoleViaBorders(targetTransform, _borderWaypoints, MovableGoForwardCallback);
                    }
                    else if (arrow != null)
                    {
                        arrow.GoForward((a) => MovableGoForwardCallback(arrow));
                    }
                }
                else
                {
                    Arrow other = null;
                    if (_gameManager.MapManager.Arrows != null && _gameManager.MapManager.Arrows.ContainsKey(hitId))
                    {
                        other = _gameManager.MapManager.Arrows[hitId];
                    }
                    if (other != null)
                    {
                        ArrowHit(arrow, hitNode, other);
                    }
                }
            }
        }

        /// <summary>
        /// Fallback click detection by distance
        /// </summary>
        private void CheckClickByDistance(Vector3 position)
        {
            // Check all snakes
            var allSnakes = FindObjectsOfType<SnakeEntity>();
            foreach (var snake in allSnakes)
            {
                if (snake.CheckMouseClick(position))
                {
                    _currentMovable = snake;
                    _currentArrow = null;
                    return;
                }
            }

            // Check all arrows (legacy)
            var allArrows = FindObjectsOfType<Arrow>();
            foreach (var arr in allArrows)
            {
                if (arr.CheckMouseClick(position))
                {
                    _currentMovable = arr;
                    _currentArrow = arr;
                    return;
                }
            }
        }

        private void ArrowGoForwardCallback(Arrow arrow)
        {
            arrow.gameObject.SetActive(false);
            OnArrowCleared?.Invoke(arrow);
            _currentArrow = null;
            _currentMovable = null;
        }

        private void MovableGoForwardCallback(IMovableSnake movable)
        {
            movable.gameObject.SetActive(false);
            
            Arrow arrow = movable as Arrow;
            if (arrow != null)
            {
                OnArrowCleared?.Invoke(arrow);
            }
            
            _currentArrow = null;
            _currentMovable = null;
        }

        private void ArrowHit(Arrow arrow, Vector2Int hitNode, Arrow other)
        {
            arrow.Error();
            // Note: MapManager removed - arrow dots functionality removed
            // If needed, can be re-implemented without MapManager dependency
            arrow.GoForwardError(hitNode, other, () =>
            {
                float shakingStrength = 0.04f;
                _camera.transform.DOShakePosition(0.4f,
                    new Vector3(shakingStrength, shakingStrength));

                OnArrowHit?.Invoke(arrow);
                _currentArrow = null;
            });
        }

        public void Clear()
        {
            _currentArrow = null;
            _currentMovable = null;
            _holdTime = 0;
            _isHolding = false;
        }
    }
}
