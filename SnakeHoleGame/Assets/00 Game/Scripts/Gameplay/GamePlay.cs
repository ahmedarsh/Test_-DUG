using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace SnakeHole
{
    public class GamePlay : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField]
        private GameManager _gameManager;

        [SerializeField] 
        private float _holdSnakeThreshold = 0.5f;

        [Header("Blocked Exit Settings")]
        [SerializeField] 
        private LayerMask _blockedProbeMask = -1; // Layers that count as blockers (snakes/walls)

        [Header("Exit Block Check (Physics)")]
        [SerializeField] private LayerMask _exitBlockMask; // include Snake + Wall layers
        [SerializeField] private float _exitBlockRayDistance = 50f;
        [SerializeField] private float _exitBlockRayStartOffset = 0.15f; // forward offset to avoid immediate self overlap
        [SerializeField] private float _exitBlockRayHeightOffset = 0.05f; // lift ray slightly above floor
        [SerializeField] private float _exitBlockClearance = 0.05f; // optional

        #endregion

        #region Private properties

        private Camera _camera;

        private IMovableSnake _currentMovable = null;

        private SnakeHoleCoordinator _coordinator;
        private SnakeHoleLevelBuilder _levelBuilder;

        private BorderWaypoints _borderWaypoints;

        private SnakeExitChecker _snakeExitChecker;
        private int _gridRows;
        private int _gridCols;

        #endregion

        #region Public properties

        public GameManager GameManager => _gameManager;

        #endregion

        #region Events

        public event Action<SnakeEntity> OnSnakeCleared;

        /// <summary>
        /// Notifies that a snake has been cleared (entered a hole).
        /// This method can be called from outside GamePlay to trigger the event.
        /// </summary>
        public void NotifySnakeCleared(SnakeEntity snake)
        {
            OnSnakeCleared?.Invoke(snake);
        }

        #endregion

        #region Unity messages

        private void Start()
        {
            _camera = Camera.main;
            _coordinator = FindObjectOfType<SnakeHoleCoordinator>();
            _borderWaypoints = FindObjectOfType<BorderWaypoints>();
            
            // Get grid dimensions from level builder or level data
             _levelBuilder = FindObjectOfType<SnakeHoleLevelBuilder>();
            if (_levelBuilder != null)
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
                // Check for StorageSlot (locked storage slots)
                StorageSlot storageSlot = hit.collider.GetComponent<StorageSlot>();
                if (storageSlot != null && storageSlot.IsLocked)
                {
                    StorageSlotClicked(storageSlot);
                    return;
                }

                // Check for SnakeClickable (snakes)
                SnakeClickable snakeClickable = hit.collider.GetComponent<SnakeClickable>();
                if (snakeClickable != null)
                {
                    SnakeEntity snakeEntity = snakeClickable.GetSnakeEntity();
                    if (snakeEntity != null && !snakeEntity.IsMoving)
                    {
                        _currentMovable = snakeEntity;
                        return;
                    }
                }
            }
            
            // Fallback: check distance to all snakes
            CheckClickByDistance(position);
        }

        private void TapOrHoldHandler()
        {
            _holdTime += Time.deltaTime;
            if (_holdTime > _holdSnakeThreshold)
            {
                _isHolding = true;
                // TODO: Add snake highlight if needed
            }

            if (Input.GetMouseButtonUp(0))
            {
                //holding a snake action
                if (_isHolding)
                {
                    _isHolding = false;
                    // TODO: Add snake unhighlight if needed
                }
                else //quick tap and release action
                {
                    Go(_currentMovable);
                }
                _holdTime = 0;
                _currentMovable = null;
            }
        }

        #endregion

        private void Go(IMovableSnake movable)
        {
            SnakeEntity snake = movable as SnakeEntity;
            
            // Handle snake exit using blocking system
            if (snake != null)
            {
                // Play snake exit sound
                if (SoundManager.Instance != null)
                {
                    SoundManager.Instance.Play(SoundName.SnakeExit);
                }
                HandleSnakeExit(snake);
                return;
            }
        }

        /// <summary>
        /// Handles snake exit logic using new blocking system
        /// CRITICAL: Checks blocking BEFORE building any path
        /// If blocked, plays bump animation and snake stays in place
        /// </summary>
        private void HandleSnakeExit(SnakeEntity snake)
        {
            if (snake == null || _snakeExitChecker == null)
            {
                return;
            }

            // Prevent clicking a snake that's already moving
            if (snake.IsMoving)
            {
                return;
            }

            // CRITICAL: Check if forward path is clear BEFORE building any path
            // This matches the logic in LevelEditor's ComputeSnakeLayers
            SnakeEntity blockingSnake;
            bool canExit = _snakeExitChecker.CanSnakeExit(snake, out blockingSnake);

            print(canExit+" "+(blockingSnake!=null?"true":"false")+" "+snake.name+" "+(blockingSnake!=null?blockingSnake.name:"null"));
            /*if (canExit)
            {
                // Path is clear: Build path and Move
                HandleSnakeExitUnblocked(snake);
            }
            else
            {
                // Path is blocked: Play Bump animation and stay in place
                // NO PATH IS BUILT - snake remains at its current position
                HandleSnakeExitBlocked(snake, blockingSnake);
            }*/
            if (IsExitBlockedByRaycast(snake, out Vector3 bumpDir, out RaycastHit hit))
            {
                HandleSnakeExitBlocked(snake);
            }
            else
            {
                HandleSnakeExitUnblocked(snake);
            }

        }

        private static readonly HashSet<string> BlockTags = new() { "Tail","Head","body","Wall" };

        private bool IsExitBlockedByRaycast(SnakeEntity snake, out Vector3 bumpDir, out RaycastHit hit)
        {
            bumpDir = Vector3.zero;
            hit = default;
            if (snake == null || snake.HeadTransform == null) return false;

            // Use head forward snapped to cardinal XZ (same logic as in SnakeExitPathResolver)
            Vector3 fwd = snake.HeadTransform.forward;
            Vector3 fwdXZRaw = new Vector3(fwd.x, 0, fwd.z);
            float absX = Mathf.Abs(fwdXZRaw.x);
            float absZ = Mathf.Abs(fwdXZRaw.z);
            Vector3 dir = (absX > absZ)
                ? new Vector3(Mathf.Sign(fwdXZRaw.x), 0, 0)
                : new Vector3(0, 0, Mathf.Sign(fwdXZRaw.z));
            bumpDir = dir;

            Vector3 origin = snake.HeadTransform.position
                             + Vector3.up * _exitBlockRayHeightOffset
                             + dir * _exitBlockRayStartOffset;

            // RaycastAll so we can ignore self and find the nearest valid hit
            var hits = Physics.RaycastAll(origin, dir, _exitBlockRayDistance, _exitBlockMask, QueryTriggerInteraction.Ignore);
            if (hits == null || hits.Length == 0) return false;

            System.Array.Sort(hits, (a,b) => a.distance.CompareTo(b.distance));

            Transform snakeRoot = snake.transform;
            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h.collider == null) continue;

                // Ignore self colliders (head/body/tail of the same snake)
                if (h.collider.transform.IsChildOf(snakeRoot))
                    continue;

                // Tag check for blockers
                string tag = h.collider.tag;
                if (BlockTags.Contains(tag))
                {
                    hit = h;
                    return true;
                }
            }

            return false;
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

            // CRITICAL: Unregister the snake from the grid NOW so it doesn't block others
            List<GridPosGameplay> cells = snake.GetGameplayCells();
            UnregisterSnake(snake, cells);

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
            Hole holeComponent = null;
            StorageSlot storageComponent = null;
            if (_coordinator != null)
            {
                Transform targetTransform = _coordinator.RegisterRemovedSnakeAndGetTarget(snake);
                if (targetTransform != null)
                {
                    // Check if it's a hole or storage
                    Hole hole = targetTransform.GetComponent<Hole>();
                    if (hole != null)
                    {
                       // holeEntry = targetTransform;
                       holeEntry = hole.HolePosInFirstRow();
                        holeComponent = hole; // Store hole component for entry points
                    }
                    else
                    {
                        StorageSlot slot= targetTransform.GetComponent<StorageSlot>();
                        if(slot!=null) storageComponent = slot;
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
                storageEntry != null ? storageEntry.position : (Vector3?)null,
                holeComponent,// Pass hole component for entry points
                storageComponent
            );

            if (exitPath.Count == 0)
            {
                Debug.LogWarning("GamePlay.HandleSnakeExitUnblocked: Exit path is empty!");
                MovableGoForwardCallback(snake);
                return;
            }

            // Enable rope for visual smoothing
            controller.EnableRopePhysics();

            // For holes: Move snake to hole position first (without entry points)
            // Entry points (EntryPointAbove and EntryPointBelow) will be handled DURING entry animation in Hole.EnterHole
            // This ensures the snake reaches the hole, then jumps and dives during the entry animation
            /*if (holeComponent != null)
            {
                // Remove entry points from path if they exist (we'll add them during entry animation)
                // The path should end at the hole position
                List<Vector3> pathToHole = new List<Vector3>(exitPath);
                
                // Remove EntryPointAbove and EntryPointBelow if they're in the path
                Vector3 entryPointAbove = holeComponent.EntryPointAbove;
                Vector3 entryPointBelow = holeComponent.EntryPointBelow;
                pathToHole.RemoveAll(p => Vector3.Distance(p, entryPointAbove) < 0.1f || Vector3.Distance(p, entryPointBelow) < 0.1f);
                
                // Ensure path ends at hole position
                Vector3 holePosition = holeComponent.transform.position;
                if (pathToHole.Count == 0 || Vector3.Distance(pathToHole[pathToHole.Count - 1], holePosition) > 0.1f)
                {
                    pathToHole.Add(holePosition);
                }
                
                // Move snake to hole position (entry animation will handle EntryPointAbove and EntryPointBelow)
                Debug.Log($"[GamePlay] Moving snake to hole position. Entry points will be handled during entry animation.");
                controller.MoveSnakeAlongPath(pathToHole, () =>
                {
                    Debug.Log($"[GamePlay] Snake reached hole position. Calling OnSnakePathCompleted.");
                    MovableGoForwardCallback(snake);
                });
            }
            else*/
            {
                // Not going to a hole - use direct path
                // for (int i = 0; i < exitPath.Count; i++)
                // {
                //     print(exitPath[i] +"  "+i);
                //     
                // }
                controller.MoveSnakeAlongPath(exitPath, () =>
                {
                    MovableGoForwardCallback(snake);
                });
            }
        }

        /// <summary>
        /// Handles blocked snake exit (realistic hit-and-return animation)
        /// </summary>
        private void HandleSnakeExitBlocked(SnakeEntity snake)
        {
            // Play snake collide sound
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.Play(SoundName.SnakeCollide);
            }

            SnakeController controller = snake.GetComponent<SnakeController>();
            if (controller == null)
            {
                Debug.LogWarning("GamePlay.HandleSnakeExitBlocked: SnakeController not found!");
                _currentMovable = null;
                return;
            }

            // Get bump direction from head's forward
            Vector3 bumpDir = Vector3.forward;
            if (snake.HeadTransform != null)
            {
                bumpDir = snake.HeadTransform.forward;
            }

            // Play realistic blocked exit animation (forward until hit, then return)
            controller.PlayBlockedExitLikeHitAndReturn(
                bumpDir,
                maxProbeDistance: 10f,
                blockMask: _blockedProbeMask,
                clearance: 0.15f
            );

            // Optional: Shake camera like in ArrowHit
            if (_camera != null)
            {
                _camera.transform.DOShakePosition(0.2f, 0.05f);
            }

            // Trigger haptic feedback (if available)
            #if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
            #endif

            // Reset state (controller will set _isMoving = false when animation completes)
            // Note: We don't clear _currentMovable here because the animation sets _isMoving
            // which prevents clicks. The state will be cleared when animation completes.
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
                if (snake.CheckMouseClick(position) && !snake.IsMoving)
                {
                    _currentMovable = snake;
                    return;
                }
            }
        }

        private void MovableGoForwardCallback(IMovableSnake movable)
        {
            print("Move Snake to Hole From GP");
            SnakeEntity snake = movable as SnakeEntity;
            if (snake != null)
            {
                // Notify coordinator that snake finished moving along exit path
                // Coordinator will handle hole entry or storage
                if (_coordinator != null)
                {
                    _coordinator.OnSnakePathCompleted(snake);
                }
                else
                {
                    // Fallback: just deactivate if no coordinator
                    movable.gameObject.SetActive(false);
                    OnSnakeCleared?.Invoke(snake);
                }
            }
            else
            {
                movable.gameObject.SetActive(false);
            }
            
            _currentMovable = null;
        }

        public void Clear()
        {
            _currentMovable = null;
            _holdTime = 0;
            _isHolding = false;
        }

        /// <summary>
        /// Handles click on a storage slot (for unlocking with ad)
        /// </summary>
        private void StorageSlotClicked(StorageSlot slot)
        {
            if (slot == null || !slot.IsLocked)
                return;

            // Get GameFlowManager to handle ad unlock
            GameFlowManager flowManager = FindObjectOfType<GameFlowManager>();
            if (flowManager != null)
            {
                flowManager.UnlockStorageSlotWithRewardedAd(slot, 
                    () => 
                    {
                        // On reward success - slot is unlocked
                        Debug.Log($"[GamePlay] Storage slot unlocked successfully!");
                    },
                    () => 
                    {
                        // On reward failed/cancelled - show message
                        if (MessageUI.Instance != null)
                        {
                            MessageUI.Instance.ShowMessage("Ad Not Available!");
                        }
                    });
            }
            else
            {
                Debug.LogWarning("[GamePlay] GameFlowManager not found! Cannot unlock storage slot.");
            }
        }
    }
}
