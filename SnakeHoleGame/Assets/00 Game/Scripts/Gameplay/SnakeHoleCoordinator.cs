using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace SnakeHole
{
    /// <summary>
    /// Orchestrates the upper part: manages snake entry into holes and storage
    /// Handles priority rules: stored snakes get priority over new snakes for matching holes
    /// </summary>
    public class SnakeHoleCoordinator : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private HolesManager _holesManager;

        [SerializeField] private StorageManager _storageManager;

        [SerializeField] private BorderWaypoints _borderWaypoints;

        [SerializeField] private GamePlay _gamePlay;

        [SerializeField] private UILevelFail _levelFailUI;

        #endregion

        #region Private properties

        private Queue<IMovableSnake> _removedSnakesQueue = new Queue<IMovableSnake>();

        private bool _isProcessing = false;

        // Deferred dispatch flag: if a dispatch is requested while _isProcessing is true,
        // we defer the ProcessQueue() call until processing completes
        private bool _pendingDispatch = false;

        [SerializeField] private bool _debugLogs = false; // Toggle debug logs for race condition debugging

        // Track which snake is going to which hole (for callback when path completes)
        private Dictionary<SnakeEntity, Hole> _snakeToHole = new Dictionary<SnakeEntity, Hole>();

        // Track reservations: SnakeEntity -> reserved Hole (stable mapping from click time)
        // This ensures we consume the exact hole that was reserved, never re-query
        private Dictionary<SnakeEntity, Hole> _reservedBySnake = new Dictionary<SnakeEntity, Hole>();

        // Track assigned storage slots: SnakeEntity -> StorageSlot
        // GamePlay moves the snake to the slot, then OnSnakePathCompleted stores it
        // This prevents double movement (callback overwriting bug)
        private Dictionary<SnakeEntity, StorageSlot> _assignedStorageSlot = new Dictionary<SnakeEntity, StorageSlot>();

        // Track snakes currently entering holes to prevent movement overwrites
        // If a snake is in this set, do NOT call MoveSnakeAlongPath on it (would overwrite entry animation callback)
        private HashSet<SnakeEntity> _snakesEnteringHole = new HashSet<SnakeEntity>();

        private int _totalSnakes = 0;
        private int _enteredSnakes = 0;
        #endregion

        #region Public properties

        /// <summary>
        /// Whether all removed snakes have been resolved (entered holes or stored)
        /// </summary>
        public bool IsAllResolved
        {
            get
            {
                return TotalSnakesCount == _enteredSnakes;
            }
        }

        public int TotalSnakesCount
        {
            get { return _totalSnakes; }
            set
            {
                _totalSnakes = value;

            }
        }

        /// <summary>
        /// Number of pending removed snakes waiting to be processed
        /// </summary>
        public int PendingSnakesCount => _removedSnakesQueue.Count;

        #endregion

        #region Unity messages

        private void Awake()
        {
            if (_holesManager == null)
            {
                _holesManager = FindObjectOfType<HolesManager>();
            }

            if (_storageManager == null)
            {
                _storageManager = FindObjectOfType<StorageManager>();
            }

            if (_borderWaypoints == null)
            {
                _borderWaypoints = FindObjectOfType<BorderWaypoints>();
            }

            if (_gamePlay == null)
            {
                _gamePlay = FindObjectOfType<GamePlay>();
            }

            // Subscribe to top hole ready events (fires AFTER slide animation completes)
            if (_holesManager != null)
            {
                _holesManager.OnTopHoleReady += OnTopHoleReady;
            }
        }

        private void OnDestroy()
        {
            if (_holesManager != null)
            {
                _holesManager.OnTopHoleReady -= OnTopHoleReady;
            }
        }

        /// <summary>
        /// Called when a top hole becomes ready (after slide animation completes)
        /// This is the correct event for dispatching stored snakes
        /// </summary>
        private void OnTopHoleReady(int colorIndex)
        {
            if (_debugLogs)
            {
                Debug.Log($"[Coordinator] OnTopHoleReady: Top hole for ColorIndex {colorIndex} is now ready. Requesting dispatch.");
            }
            RequestDispatch();
        }

        /// <summary>
        /// Requests a dispatch pass (checks stored snakes and processes queue)
        /// If currently processing, defers the dispatch until processing completes
        /// </summary>
        private void RequestDispatch()
        {
            if (_isProcessing)
            {
                // Defer the dispatch until processing completes
                _pendingDispatch = true;
                if (_debugLogs)
                {
                    Debug.Log($"[Coordinator] RequestDispatch: _isProcessing=true, deferring dispatch. Flag set to true.");
                }
                return;
            }

            // Clear flag and process immediately
            _pendingDispatch = false;
            if (_debugLogs)
            {
                Debug.Log($"[Coordinator] RequestDispatch: Processing immediately.");
            }
            ProcessQueue();
        }

        /// <summary>
        /// Flushes any pending dispatch that was deferred due to _isProcessing being true.
        /// Call this whenever _isProcessing becomes false to ensure deferred events are not lost.
        /// </summary>
        private void FlushPendingDispatch()
        {
            if (_pendingDispatch && !_isProcessing)
            {
                if (_debugLogs)
                {
                    Debug.Log($"[Coordinator] FlushPendingDispatch: Flushing deferred dispatch. Flag was true, now calling ProcessQueue().");
                }
                _pendingDispatch = false;
                ProcessQueue();
            }
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Releases storage reservation if snake movement is cancelled or fails
        /// Call this when snake movement is cancelled before reaching storage
        /// </summary>
        public void OnSnakeStorageMoveCancelled(SnakeEntity snake)
        {
            if (snake == null) return;
            
            // Only release if snake was assigned to storage (not a hole)
            if (_assignedStorageSlot.ContainsKey(snake))
            {
                // Remove from assignment mapping
                _assignedStorageSlot.Remove(snake);
                
                // Release reservation
                _storageManager.ReleaseReservation(snake);
                
                if (_debugLogs)
                {
                    Debug.Log($"[Coordinator] Released storage reservation for snake {snake.name} due to movement cancellation");
                }
            }
        }

        /// <summary>
        /// Registers a snake that has been removed from the map and determines its target (hole or storage)
        /// Returns the target transform for border movement, or null if going to storage
        /// 
        /// CRITICAL: Click-time decision is FINAL. If a snake reserves a hole on click, it MUST NEVER be routed to storage.
        /// - Hole-bound snakes are NOT enqueued; they are handled directly by OnSnakePathCompleted
        /// - Only storage-bound snakes are enqueued for processing
        /// </summary>
        public Transform RegisterRemovedSnakeAndGetTarget(IMovableSnake snake)
        {
            if (snake == null)
                return null;

            SnakeEntity snakeEntity = snake as SnakeEntity;
            if (snakeEntity == null)
            {
                Debug.LogWarning("[Coordinator] RegisterRemovedSnakeAndGetTarget: snake is not a SnakeEntity");
                return null;
            }

            // CONCURRENCY SAFETY: Prevent double-booking - if snake already has a reservation, return existing target
            if (_reservedBySnake.TryGetValue(snakeEntity, out Hole existingReservation))
            {
                if (_debugLogs)
                {
                    Debug.Log($"[Coordinator] Snake {snakeEntity.name} already has reservation to hole {existingReservation.name}. Returning existing target.");
                }
                return existingReservation.transform;
            }

            int colorIndex = snake.ColorId; // IMovableSnake interface uses ColorId (maps to ColorIndex)
            
            // CRITICAL: Reserve hole at click time (only settled row0 holes are available)
            // Click-time decision is FINAL - if a snake reserves a hole, it MUST enter that hole
            // Next hole becomes available ONLY after slide animation completes (OnTopHoleReady event)
            Hole reservedHole = null;
            bool hasMatchingHole = _holesManager.TryReserveTopHole(colorIndex, out reservedHole);
            
            // Check if storage is available (only if no matching hole)
            bool hasStorageSpace = !hasMatchingHole && _storageManager.FreeSlotsCount > 0;
            
            // If no matching hole AND no storage space, check for failure
            if (!hasMatchingHole && !hasStorageSpace)
            {
                // Check if locked slots remain (ad storage available)
                bool hasAdStorage = _storageManager.LockedSlotsRemaining > 0;
                
                // Show failure UI - it will handle showing guide or fail popup
                if (_levelFailUI != null)
                {
                    _levelFailUI.FailureOccured(canShowFail: !hasAdStorage);
                }
                else
                {
                    // Fallback: directly fail if no UI
                    if (!hasAdStorage)
                    {
                        GameFlowManager flowManager = FindObjectOfType<GameFlowManager>();
                        if (flowManager != null)
                        {
                            flowManager.FailLevel();
                        }
                    }
                }
                return null; // No target - failure
            }
            
            // CRITICAL: Only enqueue storage-bound snakes. Hole-bound snakes are handled directly by OnSnakePathCompleted
            // This guarantees simultaneous hole movement works and avoids race conditions
            if (hasMatchingHole && reservedHole != null)
            {
                // Store stable reservation mapping: SnakeEntity -> reserved Hole (source of truth)
                _reservedBySnake[snakeEntity] = reservedHole;
                _snakeToHole[snakeEntity] = reservedHole; // Also store for backward compatibility
                
                if (_debugLogs)
                {
                    Debug.Log($"[Coordinator] CLICK-TIME: Reserved hole {reservedHole.name} (ColorIndex: {reservedHole.ColorIndex}) for snake {snakeEntity.name}. NOT enqueued - will be handled by OnSnakePathCompleted.");
                }
                
                // Return hole transform immediately - snake will move to hole
                // OnSnakePathCompleted will handle entering the hole using _reservedBySnake mapping
                return reservedHole.transform;
            }
            else
            {
                // No matching hole - must go to storage
                // CRITICAL: Reserve storage slot immediately at click time to prevent race conditions
                if (_storageManager.TryReserveSlot(snakeEntity, out var reservedSlot))
                {
                    // Store assignment for later (when OnSnakePathCompleted is called)
                    _assignedStorageSlot[snakeEntity] = reservedSlot;
                    
                    if (_debugLogs)
                    {
                        Debug.Log($"[Coordinator] CLICK-TIME: Reserved storage slot {_storageManager.GetAllSlots().IndexOf(reservedSlot)} for snake {snakeEntity.name}. GamePlay will move snake to slot.transform.");
                    }
                    
                    // Enqueue for processing (handles failure cases, but NOT movement)
                    _removedSnakesQueue.Enqueue(snake);
                    
                    // Start processing if not already processing
                    if (!_isProcessing)
                    {
                        ProcessQueue();
                    }
                    
                    // Return slot.transform - GamePlay will build exit path to this transform
                    // IMPORTANT: Must return the SAME transform that corresponds to reservedSlot
                    return reservedSlot.transform;
                }
                else
                {
                    // No storage target available - failure
                    bool hasAdStorage = _storageManager.LockedSlotsRemaining > 0;
                    
                    // Show failure UI - it will handle showing guide or fail popup
                    if (_levelFailUI != null)
                    {
                        _levelFailUI.FailureOccured(canShowFail: !hasAdStorage);
                    }
                    else
                    {
                        // Fallback: directly fail if no UI
                        if (!hasAdStorage)
                        {
                            GameFlowManager flowManager = FindObjectOfType<GameFlowManager>();
                            if (flowManager != null)
                            {
                                flowManager.FailLevel();
                            }
                        }
                    }
                    return null; // No target - failure
                }
            }
        }


        /// <summary>
        /// Gets the target transform for storage (first available slot)
        /// </summary>
        private Transform GetStorageTargetTransform()
        {
            if (_storageManager == null)
                return null;

            var slots = _storageManager.GetAllSlots();
            foreach (var slot in slots)
            {
                if (slot.IsAvailable)
                {
                    return slot.transform;
                }
            }
            return null; // No available slot (will trigger failure)
        }

        /// <summary>
        /// Gets the StorageSlot component from a transform
        /// </summary>
        private StorageSlot GetStorageSlotFromTransform(Transform storageTransform)
        {
            if (storageTransform == null)
                return null;

            // The transform should be the StorageSlot's transform
            StorageSlot slot = storageTransform.GetComponent<StorageSlot>();
            if (slot == null)
            {
                // Try parent
                slot = storageTransform.GetComponentInParent<StorageSlot>();
            }
            return slot;
        }

        /// <summary>
        /// Processes the queue of removed snakes with priority rules
        /// </summary>
        private void ProcessQueue()
        {
            if (_isProcessing)
                return;

            if (_debugLogs)
            {
                Debug.Log($"[Coordinator] ProcessQueue: Starting dispatch pass. Stored snakes have priority.");
            }

            _isProcessing = true;

            // First, try to move stored snakes into matching holes (priority)
            // This is synchronous - we check and move immediately
            ProcessStoredSnakes();

            // Then process the next removed snake
            ProcessNextRemovedSnake();
        }

        /// <summary>
        /// Processes stored snakes: tries to move them into matching top-row holes
        /// Note: This processes one at a time to maintain determinism
        /// </summary>
        private void ProcessStoredSnakes()
        {
            // Check all stored snakes for matches
            var storedSnakes = new List<SnakeEntity>();
            foreach (var slot in GetStorageSlots())
            {
                if (slot.IsOccupied && slot.StoredSnake != null)
                {
                    storedSnakes.Add(slot.StoredSnake);
                }
            }

            // Find first match
            foreach (var storedSnake in storedSnakes)
            {
                if (storedSnake == null)
                    continue;

                int colorId = storedSnake.ColorId;
                Hole matchingHole = _holesManager.GetTopHoleByColor(colorId);
                
                if (matchingHole != null && !matchingHole.IsReserved)
                {
                    // Found a match! Move stored snake to hole (this will trigger ProcessQueue again when done)
                    if (_debugLogs)
                    {
                        Debug.Log($"[Coordinator] ProcessStoredSnakes: Selected stored snake {storedSnake.name} (ColorId: {colorId}) to move to matching hole {matchingHole.name} (ColorIndex: {matchingHole.ColorIndex}, Column: {matchingHole.ColumnIndex})");
                    }
                    MoveStoredSnakeToHole(storedSnake, matchingHole);
                    return; // Process one at a time, queue will continue after animation
                }
            }
        }

        /// <summary>
        /// Called when a snake finishes moving along the exit path
        /// 
        /// CRITICAL: Uses stable reservation mapping to get the exact hole that was reserved at click time.
        /// If snake has a reservation, it MUST enter that hole - never fallback to queue-based re-decision.
        /// 
        /// For storage-bound snakes: Store the snake in the assigned slot and trigger coil animation.
        /// This is where storage actually happens (not in ProcessStorageForSnake) to avoid double movement.
        /// </summary>
        public void OnSnakePathCompleted(SnakeEntity snake)
        {
            if (snake == null)
                return;

            if (_debugLogs)
            {
                Debug.Log($"[Coordinator] OnSnakePathCompleted: Snake {snake.name} finished moving along exit path");
            }

            // First priority: Check if snake has a reserved hole
            if (_reservedBySnake.TryGetValue(snake, out Hole reservedHole))
            {
                if (_debugLogs)
                {
                    Debug.Log($"[Coordinator] Snake {snake.name} has reserved hole {reservedHole.name}. Entering hole now.");
                }
                // Set processing flag to prevent other operations during hole entry
                _isProcessing = true;
                // Enter the hole (mapping will be cleared in OnHoleEntryComplete)
                // DO NOT fallback to queue - click-time decision is final
                EnterHole(snake as IMovableSnake, reservedHole);
                return;
            }

            // Second priority: Check if snake has an assigned storage slot
            if (_assignedStorageSlot.TryGetValue(snake, out StorageSlot assignedSlot))
            {
                if (_debugLogs)
                {
                    Debug.Log($"[Coordinator] Snake {snake.name} has assigned storage slot. Storing now.");
                }
                
                // Store the snake in the assigned slot
                bool stored = _storageManager.StoreInSlot(snake, assignedSlot);
                
                if (stored)
                {
                    // Play snake enter storage sound
                    if (SoundManager.Instance != null)
                    {
                        SoundManager.Instance.Play(SoundName.SnakeEnterStorage);
                    }

                    int slotIndex = _storageManager.GetSlotIndex(snake);
                    int colorId = snake.ColorId;
                    
                    // Storage event is now handled by UI/other systems subscribing to GameEvents if needed
                    
                    if (_debugLogs)
                    {
                        Debug.Log($"[Coordinator] Snake {snake.name} stored successfully in slot {slotIndex}. Slot StoredSnake={assignedSlot.StoredSnake?.name ?? "null"}, IsOccupied={assignedSlot.IsOccupied}");
                    }
                    
                    // CRITICAL: After storage, trigger coil animation
                    // The snake must coil into a neat circular coil and face toward holes
                    //StartCoilAnimation(snake, assignedSlot);
                    //SetSnakeHeadFacingHoles(snake, assignedSlot.StoragePath[assignedSlot.StoragePath.Count - 1].rotation);;
                    // Remove from assignment mapping (storage complete)
                   
                    // _assignedStorageSlot.Remove(snake);
                    // RequestDispatch();        // // Request dispatch to check if stored snakes can now enter holes
                    
                    
                    StartCoroutine(StartDispatchCor(snake));
                }
                else
                {
                    // Storage failed - release reservation and try to find another slot
                    Debug.LogWarning($"[Coordinator] Failed to store snake {snake.name} in assigned slot. Releasing reservation and attempting to find another slot.");
                    
                    // Release the failed reservation
                    _storageManager.ReleaseReservation(snake);
                    _assignedStorageSlot.Remove(snake);
                    
                    // Try to reserve another slot as fallback
                    if (_storageManager.TryReserveSlot(snake, out var fallbackSlot))
                    {
                        _assignedStorageSlot[snake] = fallbackSlot;
                        if (_debugLogs)
                        {
                            Debug.Log($"[Coordinator] Reserved fallback storage slot {_storageManager.GetAllSlots().IndexOf(fallbackSlot)} for snake {snake.name}");
                        }
                        // Re-queue to try again (but this shouldn't happen in normal flow)
                        _removedSnakesQueue.Enqueue(snake);
                        if (!_isProcessing)
                        {
                            ProcessQueue();
                        }
                    }
                    else
                    {
                        // No fallback available - failure
                        Debug.LogError($"[Coordinator] Failed to store snake {snake.name} and no fallback slot available. This is a critical error.");
                        _isProcessing = false;
                    }
                }
                return;
            }

            // No reservation and no storage assignment - this shouldn't happen
            Debug.LogWarning($"[Coordinator] OnSnakePathCompleted: Snake {snake.name} has no reservation and no storage assignment. This is unexpected.");
            _isProcessing = false;
        }

        IEnumerator StartDispatchCor(SnakeEntity snake)
        {
            yield return new WaitForSeconds(0.25f);
            _assignedStorageSlot.Remove(snake);
                    
            // Request dispatch to check if stored snakes can now enter holes
            RequestDispatch();
        }

        /// <summary>
        /// Processes the next removed snake in the queue
        /// 
        /// CRITICAL: This method ONLY processes storage-bound snakes.
        /// Hole-bound snakes are NOT in the queue - they are handled directly by OnSnakePathCompleted.
        /// If a snake is in _reservedBySnake, it should NEVER be in the queue.
        /// </summary>
        private void ProcessNextRemovedSnake()
        {
            if (_removedSnakesQueue.Count == 0)
            {
                _isProcessing = false;
                FlushPendingDispatch();
                return;
            }

            IMovableSnake nextSnake = _removedSnakesQueue.Dequeue();
            
            if (nextSnake == null)
            {
                // Skip null entries and continue
                ProcessNextRemovedSnake();
                return;
            }

            SnakeEntity snakeEntity = nextSnake as SnakeEntity;
            if (snakeEntity == null)
            {
                Debug.LogWarning("[Coordinator] ProcessNextRemovedSnake: nextSnake is not a SnakeEntity");
                _isProcessing = false;
                ProcessNextRemovedSnake();
                return;
            }

            // SAFETY CHECK: If snake has a reservation, it should NOT be in the queue
            // This is a programming error - log warning and skip
            if (_reservedBySnake.ContainsKey(snakeEntity))
            {
                Debug.LogWarning($"[Coordinator] ProcessNextRemovedSnake: Snake {snakeEntity.name} has reservation but was in queue. This should not happen. Skipping queue processing - will be handled by OnSnakePathCompleted.");
                _isProcessing = false;
                ProcessNextRemovedSnake();
                return;
            }

            // This snake has NO hole reservation - it must go to storage
            // Check if storage is available
            if (_storageManager.FreeSlotsCount > 0)
            {
                ProcessStorageForSnake(nextSnake);
            }
            else
            {
                // No storage available - failure
                bool hasAdStorage = _storageManager.LockedSlotsRemaining > 0;
                
                // Show failure UI - it will handle showing guide or fail popup
                if (_levelFailUI != null)
                {
                    _levelFailUI.FailureOccured(canShowFail: !hasAdStorage);
                }
                else
                {
                    // Fallback: directly fail if no UI
                    if (!hasAdStorage)
                    {
                        GameFlowManager flowManager = FindObjectOfType<GameFlowManager>();
                        if (flowManager != null)
                        {
                            flowManager.FailLevel();
                        }
                    }
                }
                _isProcessing = false;
            }
        }

        /// <summary>
        /// Processes storage for a snake
        /// 
        /// CRITICAL: This method NO LONGER calls RouteToStorage (which would cause double movement).
        /// Instead, storage slot assignment happens in RegisterRemovedSnakeAndGetTarget,
        /// and actual storage happens in OnSnakePathCompleted when GamePlay movement finishes.
        /// 
        /// This method now only handles:
        /// - Failure cases (no storage available)
        /// - Verification that assignment was made
        /// </summary>
        private void ProcessStorageForSnake(IMovableSnake nextSnake)
        {
            int colorId = nextSnake.ColorId;
            
            // Check if storage is available
            if (_storageManager.FreeSlotsCount == 0)
            {
                // Storage full - check if locked slots remain
                bool hasAdStorage = _storageManager.LockedSlotsRemaining > 0;
                
                // Show failure UI - it will handle showing guide or fail popup
                if (_levelFailUI != null)
                {
                    _levelFailUI.FailureOccured(canShowFail: !hasAdStorage);
                }
                else
                {
                    // Fallback: directly fail if no UI
                    if (!hasAdStorage)
                    {
                        GameFlowManager flowManager = FindObjectOfType<GameFlowManager>();
                        if (flowManager != null)
                        {
                            flowManager.FailLevel();
                        }
                    }
                }
                
                // Mark processing as done (failure handled)
                _isProcessing = false;
                return;
            }

            // Verify that storage slot was assigned in RegisterRemovedSnakeAndGetTarget
            SnakeEntity snakeEntity = nextSnake as SnakeEntity;
            if (snakeEntity != null)
            {
                if (_assignedStorageSlot.ContainsKey(snakeEntity))
                {
                    // Assignment already made - GamePlay is moving the snake
                    // Storage will happen in OnSnakePathCompleted
                    if (_debugLogs)
                    {
                        Debug.Log($"[Coordinator] ProcessStorageForSnake: Snake {snakeEntity.name} already has assigned storage slot. Waiting for OnSnakePathCompleted.");
                    }
                    _isProcessing = false; // Done here - OnSnakePathCompleted will handle storage
                }
                else
                {
                    // Assignment not made - this shouldn't happen, but handle gracefully
                    Debug.LogWarning($"[Coordinator] ProcessStorageForSnake: Snake {snakeEntity.name} has no assigned storage slot. This should have been set in RegisterRemovedSnakeAndGetTarget.");
                    
                    // Try to assign now as fallback
                    Transform storageTarget = GetStorageTargetTransform();
                    StorageSlot targetSlot = GetStorageSlotFromTransform(storageTarget);
                    
                    if (storageTarget != null && targetSlot != null)
                    {
                        _assignedStorageSlot[snakeEntity] = targetSlot;
                        if (_debugLogs)
                        {
                            Debug.Log($"[Coordinator] ProcessStorageForSnake: Assigned storage slot as fallback for snake {snakeEntity.name}");
                        }
                        _isProcessing = false;
                    }
                    else
                    {
                        // No storage target - failure
                        bool hasAdStorage = _storageManager.LockedSlotsRemaining > 0;
                        
                        // Show failure UI - it will handle showing guide or fail popup
                        if (_levelFailUI != null)
                        {
                            _levelFailUI.FailureOccured(canShowFail: !hasAdStorage);
                        }
                        else
                        {
                            // Fallback: directly fail if no UI
                            if (!hasAdStorage)
                            {
                                GameFlowManager flowManager = FindObjectOfType<GameFlowManager>();
                                if (flowManager != null)
                                {
                                    flowManager.FailLevel();
                                }
                            }
                        }
                        _isProcessing = false;
                    }
                }
                return;
            }

            // Unknown type - mark as done
            Debug.LogWarning($"SnakeHoleCoordinator.ProcessStorageForSnake: Unknown snake type: {nextSnake.GetType()}");
            _isProcessing = false;
        }

        /// <summary>
        /// Moves a stored snake into a matching hole via borders
        /// Uses reservation system to ensure stable mapping
        /// 
        /// CRITICAL: Stops any ongoing coil animation before moving to hole
        /// Because head faces holes after coiling, the path to hole should be short and direct
        /// </summary>
        private void MoveStoredSnakeToHole(SnakeEntity storedSnake, Hole hole)
        {
            if (_debugLogs)
            {
                Debug.Log("[Coordinator] MoveStoredSnakeToHole called");
            }
            if (storedSnake == null || hole == null)
            {
                _isProcessing = false;
                ProcessNextRemovedSnake();
                return;
            }

            // CRITICAL: Do not move snake to hole if it's already entering a hole
            // This prevents overwriting the entry animation callback
            if (_snakesEnteringHole.Contains(storedSnake))
            {
                Debug.LogWarning($"[Coordinator] MoveStoredSnakeToHole: Snake {storedSnake.name} is already entering a hole. Skipping to prevent callback overwrite.");
                _isProcessing = false;
                ProcessNextRemovedSnake();
                return;
            }

            // CRITICAL: Stop any ongoing coil animation cleanly before moving to hole
            // This ensures we can interrupt the coil and move to hole immediately
            SnakeController controller = storedSnake.GetComponent<SnakeController>();
            if (controller != null && controller.IsMoving)
            {
                if (_debugLogs)
                {
                    Debug.Log($"[Coordinator] Stopping coil animation for snake {storedSnake.name} before moving to hole");
                }
                controller.StopMovement();
            }

            // For stored snakes, reservation happens here (not at click time)
            // Use TryReserveTopHole to reserve the matching hole (only settled row0 holes are available)
            int colorIndex = storedSnake.ColorId;
            Hole reservedHole = null;
            bool reserved = _holesManager.TryReserveTopHole(colorIndex, out reservedHole);
            
            if (reserved && reservedHole == hole)
            {
                // Successfully reserved the expected hole
                if (_debugLogs)
                {
                    Debug.Log($"[Coordinator] Reserved hole {hole.name} for stored snake {storedSnake.name}");
                }
            }
            else if (reserved && reservedHole != hole)
            {
                // Different hole was reserved (shouldn't happen, but handle it)
                Debug.LogWarning($"[Coordinator] Stored snake {storedSnake.name} expected hole {hole.name} but got {reservedHole.name}");
                hole = reservedHole; // Use the actually reserved hole
            }
            else
            {
                // Reservation failed - hole might have been taken by another snake
                Debug.LogWarning($"[Coordinator] Failed to reserve hole for stored snake {storedSnake.name}. Hole may have been taken.");
                _isProcessing = false;
                ProcessNextRemovedSnake();
                return;
            }
            
            // Store reservation mapping for stored snake
            if (!_reservedBySnake.ContainsKey(storedSnake))
            {
                _reservedBySnake[storedSnake] = hole;
                _snakeToHole[storedSnake] = hole;
            }
            
            // Release from storage
            _storageManager.Release(storedSnake);
            
            // Move via borders to hole
            if (_borderWaypoints != null)
            {
                Transform holePos=  hole.HolePosInFirstRow();
                storedSnake.RouteToHoleViaBorders(hole, _borderWaypoints, (movedSnake) =>
                //storedSnake.RouteToHoleViaBorders(holePos, _borderWaypoints, (movedSnake) =>
                {
                    // Snake reached hole, now enter it
                    SnakeEntity snakeEntity = movedSnake as SnakeEntity;
                    if (snakeEntity != null)
                    {
                        EnterHole(snakeEntity as IMovableSnake, hole);
                    }
                });
            }
            else
            {
                // Fallback: direct movement
                Transform headTransform = storedSnake.HeadTransform;
                if (headTransform != null)
                {
                    headTransform.DOMove(hole.transform.position, 0.5f)
                        .OnComplete(() => EnterHole(storedSnake as IMovableSnake, hole));
                }
                else
                {
                    EnterHole(storedSnake as IMovableSnake, hole);
                }
            }
        }

        /// <summary>
        /// Makes a snake enter a hole with animation
        /// Snake should already be at hole position from border movement
        /// </summary>
        private void EnterHole(IMovableSnake snake, Hole hole)
        {
            if (_debugLogs)
            {
                Debug.Log($"[Coordinator] EnterHole called: snake={snake?.gameObject?.name ?? "null"}, hole={hole?.name ?? "null"}");
            }
            if (snake == null || hole == null)
            {
                Debug.LogWarning($"[Coordinator] EnterHole: snake or hole is null! snake={snake}, hole={hole}");
                // Don't call ProcessNextRemovedSnake for hole-bound snakes (they're not in queue)
                _isProcessing = false;
                return;
            }

            int colorIndex = snake.ColorId; // IMovableSnake interface uses ColorId (maps to ColorIndex)
            
            // Handle SnakeEntity
            SnakeEntity snakeEntity = snake as SnakeEntity;
            if (snakeEntity == null)
            {
                Debug.LogWarning($"[Coordinator] EnterHole: snake is not a SnakeEntity! Type: {snake.GetType()}");
                snake.gameObject.SetActive(false);
                OnHoleEntryComplete(hole, colorIndex, null);
                return;
            }

            // Snake should be at EntryPointBelow when EnterHole is called
            // The hole.EnterHole method will handle moving the snake the rest of the way into the hole
            // No need to move to hole position here - the entry animation handles it

            // CRITICAL: Add snake to entering set to prevent movement overwrites during entry
            // This protects against other systems (storage, coil, dispatch) calling MoveSnakeAlongPath
            // which would overwrite the entry animation callback
            if (!_snakesEnteringHole.Contains(snakeEntity))
            {
                _snakesEnteringHole.Add(snakeEntity);
                if (_debugLogs)
                {
                    Debug.Log($"[Coordinator] Added snake {snakeEntity.name} to entering set. Protected from movement overwrites.");
                }
            }

            _enteredSnakes++;
            
            if (_debugLogs)
            {
                Debug.Log($"[Coordinator] Sending snake {snakeEntity.name} (ID: {snakeEntity.ID}) to hole {hole.name} (ColorIndex: {hole.ColorIndex})");
            }

            // Play snake enters hole sound
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.Play(SoundName.SnakeEntersHole);
            }

            hole.EnterHole(snakeEntity, () =>
            {
                if (_debugLogs)
                {
                    Debug.Log($"[Coordinator] Hole.EnterHole callback completed for snake {snakeEntity.name} and hole {hole.name}");
                }
                // Remove from entering set when entry completes
                _snakesEnteringHole.Remove(snakeEntity);
                OnHoleEntryComplete(hole, colorIndex, snakeEntity);
            });
        }

        /// <summary>
        /// Called when hole entry animation completes
        /// Consumes the reserved hole for visual removal/shift (logical availability was already updated at click time)
        /// </summary>
        private void OnHoleEntryComplete(Hole hole, int colorIndex, SnakeEntity enteredSnake)
        {
            // Clear reservation mapping for the snake that entered this hole
            if (enteredSnake != null)
            {
                _reservedBySnake.Remove(enteredSnake);
                _snakeToHole.Remove(enteredSnake); // Also clear from old mapping
                if (_debugLogs)
                {
                    Debug.Log($"[Coordinator] Cleared reservation mapping for snake {enteredSnake.name} and hole {hole.name}");
                }
            }

            // Hole entry complete - consume the hole for VISUAL removal/shift
            // The next hole will become available AFTER the slide animation completes (OnTopHoleReady event)
            _holesManager.ConsumeReservedHole(hole);
            // Snake entered hole event is now handled by GameFlowManager/GameEvents if needed
            
            // Notify GamePlay that snake was cleared (for win condition check)
            if (enteredSnake != null && _gamePlay != null)
            {
                _gamePlay.NotifySnakeCleared(enteredSnake);
            }
            
            // Mark processing as done for this entry
            _isProcessing = false;
            
            // Flush any deferred dispatch before continuing
            // This will call ProcessQueue() if there was a deferred dispatch
            bool hadDeferredDispatch = _pendingDispatch;
            FlushPendingDispatch();
            
            // Continue processing queue only if there was no deferred dispatch
            // (If there was, FlushPendingDispatch already called ProcessQueue())
            if (!hadDeferredDispatch)
            {
                ProcessQueue();
            }
        }

        /// <summary>
        /// Builds a circular coil path for a snake in storage
        /// 
        /// WHY COIL USES CONTROLLER MOVEMENT (not head tween):
        /// - The whole snake must move through SnakeController.MoveSnakeAlongPath() so that:
        ///   1. controller.IsMoving remains correct (prevents clicks during animation)
        ///   2. Body segments follow the head properly (rope physics work correctly)
        ///   3. All segments animate smoothly together
        /// 
        /// HOW FINAL COIL POINT ENSURES HEAD FACES HOLES:
        /// - The last point of the circular path is chosen so the tangent direction aligns with toHoles
        /// - We compute: rDir = Cross(toHoles, Vector3.up) to get the radius direction
        /// - finalPoint = center + rDir * radius ensures the snake ends at a point where:
        ///   - The tangent (perpendicular to radius) points toward holes
        ///   - The head's forward naturally aligns with the holes direction
        /// </summary>
        private List<Vector3> BuildCoilPath(Vector3 center, Vector3 toHolesDir, float radius, float turns, int stepsPerTurn)
        {
            List<Vector3> path = new List<Vector3>();
            
            // Ensure toHolesDir is normalized and on XZ plane
            Vector3 toHoles = toHolesDir;
            toHoles.y = 0;
            toHoles.Normalize();
            
            // Calculate the radius direction (perpendicular to toHolesDir on XZ plane)
            // This ensures the final point's tangent aligns with toHolesDir
            Vector3 rDir = Vector3.Cross(toHoles, Vector3.up).normalized;
            
            // Calculate total steps
            int totalSteps = Mathf.RoundToInt(turns * stepsPerTurn);
            
            // Build circular path
            for (int i = 0; i <= totalSteps; i++)
            {
                float angle = (i / (float)totalSteps) * turns * 360f * Mathf.Deg2Rad;
                
                // Rotate radius direction around center
                Vector3 point = center + rDir * radius;
                point = Quaternion.AngleAxis(angle * Mathf.Rad2Deg, Vector3.up) * (point - center) + center;
                
                path.Add(point);
            }
            
            // Ensure the final point aligns with the desired tangent direction
            // The last point should have its tangent pointing toward holes
            if (path.Count > 0)
            {
                // Adjust final point to ensure proper tangent alignment
                Vector3 finalRDir = Vector3.Cross(toHoles, Vector3.up).normalized;
                float finalAngle = turns * 360f * Mathf.Deg2Rad;
                Vector3 finalPoint = center + Quaternion.AngleAxis(finalAngle * Mathf.Rad2Deg, Vector3.up) * (finalRDir * radius);
                path[path.Count - 1] = finalPoint;
            }
            
            return path;
        }
/*private List<Vector3> BuildCoilPathSpiral(
    Vector3 center,
    Vector3 toHolesDir,
    float startRadius,
    float ringSpacing,     // spacing between rings (1 full turn adds this much radius)
    float targetLength,    // how much head should travel to "pull" the body into a coil
    int stepsPerTurn,
    bool clockwise = true,
    float minStep = 0.05f  // clamp tiny steps to avoid duplicates
)
{
    var path = new List<Vector3>(256);

    // Flatten center to XZ plane if you want coil on floor level
    // (optional) center.y = desiredY;

    // 1) Normalize toHoles direction on XZ (fallback if zero)
    Vector3 toHoles = toHolesDir;
    toHoles.y = 0f;

    if (toHoles.sqrMagnitude < 1e-6f)
    {
        // Fallback: pick any stable direction (forward)
        toHoles = Vector3.forward;
    }
    else
    {
        toHoles.Normalize();
    }

    // 2) Spiral basis direction: start from a radial direction that is
    // perpendicular to the "toHoles" direction (so the tangent can be aligned later)
    // radial is 90 degrees from tangent.
    // If clockwise, tangent direction = rotate(radial, -90). If CCW, rotate(radial, +90).
    Vector3 tangentWanted = toHoles;
    Vector3 radialStart = clockwise
        ? Vector3.Cross(Vector3.up, tangentWanted).normalized  // gives radial so that tangent is toward toHoles (approx)
        : Vector3.Cross(tangentWanted, Vector3.up).normalized;

    if (radialStart.sqrMagnitude < 1e-6f)
        radialStart = Vector3.right;

    // 3) Spiral sampling
    // Archimedean spiral: r(θ) = startRadius + k*θ , where k = ringSpacing / (2π)
    float k = ringSpacing / (2f * Mathf.PI);

    float dTheta = (2f * Mathf.PI) / Mathf.Max(4, stepsPerTurn); // >=4 steps per turn
    dTheta = clockwise ? -dTheta : dTheta;

    // Start at θ=0
    float theta = 0f;
    float traveled = 0f;

    Vector3 last = center + radialStart * startRadius;
    path.Add(last);

    // Safety limits (avoid infinite loops)
    int maxIters = 10000;

    for (int iter = 0; iter < maxIters && traveled < targetLength; iter++)
    {
        theta += dTheta;

        float r = startRadius + k * Mathf.Abs(theta); // abs so radius always grows outward even if clockwise
        // Rotate radialStart around Y by theta
        Vector3 radial = Quaternion.AngleAxis(theta * Mathf.Rad2Deg, Vector3.up) * radialStart;

        Vector3 p = center + radial * r;

        // Avoid duplicates / super tiny moves
        float step = Vector3.Distance(last, p);
        if (step < minStep)
            continue;

        path.Add(p);
        traveled += step;
        last = p;
    }

    // 4) Make the final segment face toward holes (so head looks right)
    // We do this by adding a final tiny point in the toHoles direction.
    if (path.Count >= 2)
    {
        Vector3 end = path[path.Count - 1];
        float nudge = Mathf.Max(0.15f, minStep * 2f);
        path.Add(end + toHoles * nudge);
    }

    return path;
}*/



private List<Vector3> BuildCoilPath_SnakeCoil(
    Vector3 center,
    Vector3 toHolesDir,
    float snakeLengthWorld,     // IMPORTANT: pass real snake length in world units
    float stopDistance,         // your MoveSnakeAlongPath stop distance (0.5f)
    float minOuterRadius = 1.5f,// make coil visibly big ( > 0.5f )
    float ringSpacing = 0.35f,  // radius growth per FULL turn (keep small => more turns)
    float travelMultiplier = 2.5f, // head travel = snakeLength * multiplier (increase if still not coiling)
    int minTurns = 3,           // ensure multiple turns even for short snakes
    bool clockwise = true
)
{
    var path = new List<Vector3>(512);

    // ---- 1) Directions (robust) ----
    Vector3 toHoles = toHolesDir; toHoles.y = 0f;
    if (toHoles.sqrMagnitude < 1e-6f) toHoles = Vector3.forward;
    else toHoles.Normalize();

    // Start radial direction perpendicular to the desired final tangent
    Vector3 radialStart = clockwise
        ? Vector3.Cross(Vector3.up, toHoles).normalized
        : Vector3.Cross(toHoles, Vector3.up).normalized;

    if (radialStart.sqrMagnitude < 1e-6f) radialStart = Vector3.right;

    // ---- 2) Core parameters ----
    // point spacing MUST be > stopDistance so points aren't "instantly reached"
    float pointSpacing = Mathf.Max(stopDistance * 1.35f, 0.7f); // ~0.7 when stopDistance=0.5

    // Start radius should be big enough to not look tiny
    float startRadius = Mathf.Max(minOuterRadius * 0.35f, stopDistance * 2.0f); // ~1.0+ recommended

    // Total travel length: head must move a lot to pull body into coil
    float targetTravel = Mathf.Max(snakeLengthWorld * travelMultiplier, snakeLengthWorld + 4f);

    // Spiral: r(θ) = startRadius + k*|θ|, k = ringSpacing/(2π)
    float k = ringSpacing / (2f * Mathf.PI);

    // Make sure we do at least minTurns worth of angle
    float minThetaAbs = minTurns * 2f * Mathf.PI;

    // ---- 3) Generate by arc-length (adaptive theta) ----
    float theta = 0f;
    float traveled = 0f;

    Vector3 last = center + radialStart * startRadius;
    path.Add(last);

    int maxIters = 50000;
    for (int iter = 0; iter < maxIters; iter++)
    {
        // Estimate local radius for adaptive step size
        float r = startRadius + k * Mathf.Abs(theta);
        r = Mathf.Max(r, 0.01f);

        // Choose dTheta so that arc length approx equals pointSpacing
        // arc ≈ r * dTheta => dTheta ≈ pointSpacing / r
        float dTheta = pointSpacing / r;
        dTheta = Mathf.Clamp(dTheta, 0.05f, 0.35f); // keep stable
        if (clockwise) dTheta = -dTheta;

        theta += dTheta;

        float r2 = startRadius + k * Mathf.Abs(theta);
        Vector3 radial = Quaternion.AngleAxis(theta * Mathf.Rad2Deg, Vector3.up) * radialStart;
        Vector3 p = center + radial * r2;

        float step = Vector3.Distance(last, p);
        if (step < pointSpacing * 0.85f) // safety, usually not needed due to adaptive dTheta
            continue;

        path.Add(p);
        traveled += step;
        last = p;

        bool metTurns = Mathf.Abs(theta) >= minThetaAbs;
        bool metTravel = traveled >= targetTravel;

        if (metTurns && metTravel)
            break;
    }

    // ---- 4) Ensure final orientation faces holes ----
    // Add a last point forward so your head direction ends pointing at holes
    if (path.Count > 0)
    {
        Vector3 end = path[path.Count - 1];
        path.Add(end + toHoles * pointSpacing);
    }

    return path;
}


        /// <summary>
        /// Starts the coil animation for a snake that just entered storage
        /// The snake will coil into a neat circular coil and end facing toward holes
        /// </summary>
        private void StartCoilAnimation(SnakeEntity snake, StorageSlot slot)
        {
            
            if (_debugLogs)
            {
                Debug.Log("[Coordinator] Coil animation started");
            }   
            if (snake == null || slot == null)
            {
                Debug.LogWarning("[Coordinator] StartCoilAnimation: snake or slot is null");
                return;
            }

            // CRITICAL: Do not start coil animation if snake is entering a hole
            // This prevents overwriting the entry animation callback
            if (_snakesEnteringHole.Contains(snake))
            {
                Debug.LogWarning($"[Coordinator] StartCoilAnimation: Snake {snake.name} is entering a hole. Skipping coil animation to prevent callback overwrite.");
                return;
            }

            SnakeController controller = snake.GetComponent<SnakeController>();
            if (controller == null)
            {
                Debug.LogWarning($"[Coordinator] StartCoilAnimation: No SnakeController found for {snake.name}");
                return;
            }

            // Get coil configuration from slot
            

            // Build coil path
           // List<Vector3> coilPath = BuildCoilPath(coilCenter, toHolesDir, radius, turns, stepsPerTurn);
           
           // Example ideas (use whichever matches your codebase)
         //  float snakeLengthWorld = (controller.SegmentCount - 1) * controller.SegmentSpacing;
           //float targetLength = snakeLengthWorld;

           /*
           float targetLength = (controller.SegmentCount - 1) * 0.9f; // 0.8–1.2 depending on feel
           
           float spacing = 1.65f;          // > stopDistance
           float startRadius = 1.8f;        // bigger than 0.5 so it visibly coils
           float ringSpacing = 1.8f;        // each turn grows radius by 0.8

           var coilPath = BuildCoilPath_SnakeCoil(
               center: coilCenter,
               toHolesDir: toHolesDir,
               snakeLengthWorld: targetLength,
               stopDistance: 0.5f,
               minOuterRadius: 2.2f,       // BIG circle
               ringSpacing: 0.30f,         // small => more turns
               travelMultiplier: 3.0f,     // pull body into coil
               minTurns: 4,
               clockwise: true
           );
            if (coilPath.Count == 0)
            {
                Debug.LogWarning("[Coordinator] StartCoilAnimation: Coil path is empty");
                return;
            }

            Debug.Log($"[Coordinator] Starting coil animation for snake {snake.name} in slot. CoilCenter={coilCenter}, Radius={radius}, Turns={turns}");
            */

            // Enable rope physics for smooth movement
            controller.EnableRopePhysics();

            // Move snake along coil path using SnakeController
            // This ensures controller.IsMoving is correct and body segments follow properly
            List<Vector3> coilPath = new List<Vector3>();
            for (int i = 0; i < slot.StoragePath.Count; i++)
            {
                coilPath.Add(slot.StoragePath[i].position);;
               // print(coilPath[i]+".   "+i);
            }
            controller.MoveSnakeAlongPath(coilPath, () =>
            {
                // Coil animation complete - set head rotation to face holes
                SetSnakeHeadFacingHoles(snake, slot.StoragePath[slot.StoragePath.Count - 1].rotation);;
                
                if (_debugLogs)
                {
                    Debug.Log($"[Coordinator] Coil animation complete for snake {snake.name}. Head now faces holes.");
                }
            });
        }

        /// <summary>
        /// Sets the snake's head rotation to face toward holes
        /// This ensures when the snake leaves storage, it can go straight to the hole with a short direct path
        /// </summary>
        private void SetSnakeHeadFacingHoles(SnakeEntity snake, Quaternion toHolesDir)
        {
            if (_debugLogs)
            {
                Debug.Log("[Coordinator] Head facing to holes");
            }
            if (snake == null)
                return;

            Transform headTransform = snake.HeadTransform;
            if (headTransform != null)
            {
                // Set head rotation to face holes direction
              //  Quaternion targetRotation = Quaternion.LookRotation(toHolesDir, Vector3.up);
                headTransform.rotation = toHolesDir;
                
                // Also update snake's root rotation if it controls head direction
                // (adjust based on your snake's rotation hierarchy)
                if (snake.transform != headTransform)
                {
                    snake.transform.rotation = toHolesDir;
                }
            }
        }

        /// <summary>
        /// Gets all storage slots (helper method)
        /// </summary>
        private List<StorageSlot> GetStorageSlots()
        {
            List<StorageSlot> slots = new List<StorageSlot>();
            if (_storageManager != null)
            {
                // Access slots through reflection or add public property
                // For now, we'll use a workaround by checking occupied status
                // This requires adding a method to StorageManager
                return _storageManager.GetAllSlots();
            }
            return slots;
        }

        /// <summary>
        /// Gets the storage slot index for a snake (for event)
        /// </summary>
        private int GetSnakeStorageIndex(SnakeEntity snake)
        {
            return _storageManager.GetSlotIndex(snake);
        }

        /// <summary>
        /// Checks stored snakes after a new snake is stored (in case it or another stored snake can now enter)
        /// Now simplified to just request dispatch - ProcessQueue() handles all matching logic
        /// </summary>
        private void CheckStoredSnakesAfterStore()
        {
            if (_debugLogs)
            {
                Debug.Log($"[Coordinator] CheckStoredSnakesAfterStore: Requesting dispatch to check stored snakes.");
            }
            RequestDispatch();
        }

        /// <summary>
        /// Resets coordinator state: clears all queues, dictionaries, and counters
        /// </summary>
        public void ResetCoordinator()
        {
            // Clear all queues
            _removedSnakesQueue.Clear();

            // Clear all dictionaries
            _snakeToHole.Clear();
            _reservedBySnake.Clear();
            _assignedStorageSlot.Clear();
            _snakesEnteringHole.Clear();

            // Reset flags
            _isProcessing = false;
            _pendingDispatch = false;

            // Reset counters
            _totalSnakes = 0;
            _enteredSnakes = 0;

            if (_debugLogs)
            {
                Debug.Log("[Coordinator] ResetCoordinator: All state cleared.");
            }
        }

        #endregion
    }
}

