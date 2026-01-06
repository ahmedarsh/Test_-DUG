using System;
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

        #endregion

        #region Private properties

        private Queue<IMovableSnake> _removedSnakesQueue = new Queue<IMovableSnake>();

        private bool _isProcessing = false;

        // Track which snake is going to which hole (for callback when path completes)
        private Dictionary<SnakeEntity, Hole> _snakeToHole = new Dictionary<SnakeEntity, Hole>();

        // Track reservations: SnakeEntity -> reserved Hole (stable mapping from click time)
        // This ensures we consume the exact hole that was reserved, never re-query
        private Dictionary<SnakeEntity, Hole> _reservedBySnake = new Dictionary<SnakeEntity, Hole>();

        #endregion

        #region Public properties

        /// <summary>
        /// Whether all removed snakes have been resolved (entered holes or stored)
        /// </summary>
        public bool IsAllResolved
        {
            get
            {
                return _removedSnakesQueue.Count == 0 && 
                       _storageManager.OccupiedSlotsCount == 0 &&
                       !_isProcessing;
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

            // Subscribe to hole consumption events to check stored snakes
            if (_holesManager != null)
            {
                _holesManager.OnHoleConsumed += OnHoleConsumed;
            }
        }

        private void OnDestroy()
        {
            if (_holesManager != null)
            {
                _holesManager.OnHoleConsumed -= OnHoleConsumed;
            }
        }

        /// <summary>
        /// Called when a hole is consumed - checks if stored snakes can now enter
        /// </summary>
        private void OnHoleConsumed(int consumedColorIndex)
        {
            // When a hole is consumed, a new hole may have slid to the first row
            // Check if any stored snake matches the newly available first-row holes
            if (!_isProcessing)
            {
                ProcessQueue();
            }
        }

        #endregion

        #region Public methods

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
                Debug.Log($"[Coordinator] Snake {snakeEntity.name} already has reservation to hole {existingReservation.name}. Returning existing target.");
                return existingReservation.transform;
            }

            int colorIndex = snake.ColorId; // IMovableSnake interface uses ColorId (maps to ColorIndex)
            
            // CRITICAL: Reserve hole AND expose next hole IMMEDIATELY at click time (before snake starts moving)
            // This prevents Issue 1: both snakes can match if both colors are available
            // This achieves Issue 2: next hole is immediately available for the next click
            Hole reservedHole = null;
            bool hasMatchingHole = _holesManager.TryReserveTopHoleAndExposeNext(colorIndex, out reservedHole);
            
            // Check if storage is available (only if no matching hole)
            bool hasStorageSpace = !hasMatchingHole && _storageManager.FreeSlotsCount > 0;
            
            // If no matching hole AND no storage space, check for failure
            if (!hasMatchingHole && !hasStorageSpace)
            {
                // Check if locked slots remain
                if (_storageManager.LockedSlotsRemaining > 0)
                {
                    // Show failure guide with finger animation on ad slot
                    EventManager.GamePlay.OnStorageUnlockSuggestedEvent();
                }
                else
                {
                    // All slots full - game over
                    EventManager.GamePlay.OnUpperFailNoSpaceEvent();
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
                
                Debug.Log($"[Coordinator] CLICK-TIME: Reserved hole {reservedHole.name} (ColorIndex: {reservedHole.ColorIndex}) for snake {snakeEntity.name}. Next hole exposed immediately. NOT enqueued - will be handled by OnSnakePathCompleted.");
                
                // Return hole transform immediately - snake will move to hole
                // OnSnakePathCompleted will handle entering the hole using _reservedBySnake mapping
                return reservedHole.transform;
            }
            else
            {
                // No matching hole - must go to storage
                // Enqueue for storage processing
                _removedSnakesQueue.Enqueue(snake);
                
                // Start processing if not already processing
                if (!_isProcessing)
                {
                    ProcessQueue();
                }
                
                // Return storage position
                return GetStorageTargetTransform();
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
        /// </summary>
        public void OnSnakePathCompleted(SnakeEntity snake)
        {
            if (snake == null)
                return;

            Debug.Log($"[Coordinator] OnSnakePathCompleted: Snake {snake.name} finished moving along exit path");

            // Use stable reservation mapping to get the exact hole reserved at click time
            if (_reservedBySnake.TryGetValue(snake, out Hole reservedHole))
            {
                Debug.Log($"[Coordinator] Snake {snake.name} has reserved hole {reservedHole.name}. Entering hole now.");
                // Enter the hole (mapping will be cleared in OnHoleEntryComplete)
                // DO NOT fallback to queue - click-time decision is final
                EnterHole(snake as IMovableSnake, reservedHole);
            }
            else
            {
                // No reservation found - this snake should have been in the queue for storage
                // But since it reached here, it means it was moving to storage (path completed)
                // Storage handling should have been done when the snake was enqueued
                // This is a fallback - log warning and process queue
                Debug.LogWarning($"[Coordinator] OnSnakePathCompleted: Snake {snake.name} has no reservation. Should have been handled by storage queue. Processing queue as fallback.");
                if (!_isProcessing)
                {
                    ProcessQueue();
                }
            }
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
                // Check if locked slots remain for failure guide
                if (_storageManager.LockedSlotsRemaining > 0)
                {
                    // Show failure guide with finger animation on ad slot
                    EventManager.GamePlay.OnStorageUnlockSuggestedEvent();
                }
                else
                {
                    // All slots full and no more to unlock - show failure popup
                    EventManager.GamePlay.OnUpperFailNoSpaceEvent();
                }
                _isProcessing = false;
            }
        }

        /// <summary>
        /// Processes storage for a snake
        /// </summary>
        private void ProcessStorageForSnake(IMovableSnake nextSnake)
        {
            int colorId = nextSnake.ColorId;
            
            // Check if storage is available
            if (_storageManager.FreeSlotsCount == 0)
            {
                // Storage full - check if locked slots remain
                if (_storageManager.LockedSlotsRemaining > 0)
                {
                    // Show failure guide with finger animation on ad slot
                    EventManager.GamePlay.OnStorageUnlockSuggestedEvent();
                }
                else
                {
                    // All slots full and no more to unlock - game over
                    EventManager.GamePlay.OnUpperFailNoSpaceEvent();
                }
                
                // Mark processing as done (failure handled)
                _isProcessing = false;
                return;
            }

            // Try to store SnakeEntity
            SnakeEntity snakeEntity = nextSnake as SnakeEntity;
            if (snakeEntity != null)
            {
                // Get storage target position AND the specific slot
                Transform storageTarget = GetStorageTargetTransform();
                StorageSlot targetSlot = GetStorageSlotFromTransform(storageTarget);
                
                if (storageTarget != null && targetSlot != null && _borderWaypoints != null)
                {
                    Debug.Log($"[Coordinator] Routing snake {snakeEntity.name} to storage slot {_storageManager.GetAllSlots().IndexOf(targetSlot)}. Slot IsAvailable={targetSlot.IsAvailable}");
                    
                    // Route snake to storage via borders
                    snakeEntity.RouteToStorage(_borderWaypoints, storageTarget, (storedMovable) =>
                    {
                        // Cast to SnakeEntity (callback returns IMovableSnake)
                        SnakeEntity storedSnake = storedMovable as SnakeEntity;
                        if (storedSnake == null)
                        {
                            Debug.LogWarning("[Coordinator] Stored movable is not a SnakeEntity");
                            _isProcessing = false;
                            return;
                        }

                        Debug.Log($"[Coordinator] Snake {storedSnake.name} reached storage. Storing in specific slot {_storageManager.GetAllSlots().IndexOf(targetSlot)}. Slot IsAvailable={targetSlot.IsAvailable}, StoredSnake={targetSlot.StoredSnake?.name ?? "null"}");

                        // CRITICAL: Store in the SPECIFIC slot it routed to, not search for available slots
                        if (_storageManager.StoreInSlot(storedSnake, targetSlot))
                        {
                            int slotIndex = _storageManager.GetSlotIndex(storedSnake);
                            EventManager.GamePlay.OnSnakeStoredEvent(colorId, slotIndex);
                            
                            // Verify storage
                            Debug.Log($"[Coordinator] Snake {storedSnake.name} stored successfully. Slot StoredSnake={targetSlot.StoredSnake?.name ?? "null"}, IsOccupied={targetSlot.IsOccupied}");
                            
                            // Check if stored snakes can now enter holes
                            CheckStoredSnakesAfterStore();
                        }
                        else
                        {
                            // Storage failed - slot might have been taken by another snake
                            Debug.LogWarning($"[Coordinator] Failed to store snake {storedSnake.name} in slot {_storageManager.GetAllSlots().IndexOf(targetSlot)}. Slot IsAvailable={targetSlot.IsAvailable}, StoredSnake={targetSlot.StoredSnake?.name ?? "null"}");
                            _isProcessing = false;
                        }
                    });
                }
                else
                {
                    // No storage target - failure
                    if (_storageManager.LockedSlotsRemaining > 0)
                    {
                        EventManager.GamePlay.OnStorageUnlockSuggestedEvent();
                    }
                    else
                    {
                        EventManager.GamePlay.OnUpperFailNoSpaceEvent();
                    }
                    _isProcessing = false;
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
        /// </summary>
        private void MoveStoredSnakeToHole(SnakeEntity storedSnake, Hole hole)
        {
            if (storedSnake == null || hole == null)
            {
                _isProcessing = false;
                ProcessNextRemovedSnake();
                return;
            }

            // For stored snakes, reservation happens here (not at click time)
            // Use TryReserveTopHoleAndExposeNext to properly reserve and expose next hole
            int colorIndex = storedSnake.ColorId;
            Hole reservedHole = null;
            bool reserved = _holesManager.TryReserveTopHoleAndExposeNext(colorIndex, out reservedHole);
            
            if (reserved && reservedHole == hole)
            {
                // Successfully reserved the expected hole
                Debug.Log($"[Coordinator] Reserved hole {hole.name} for stored snake {storedSnake.name}");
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
                storedSnake.RouteToHoleViaBorders(hole.transform, _borderWaypoints, (movedSnake) =>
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
            Debug.Log($"[Coordinator] EnterHole called: snake={snake?.gameObject?.name ?? "null"}, hole={hole?.name ?? "null"}");
            if (snake == null || hole == null)
            {
                Debug.LogWarning($"[Coordinator] EnterHole: snake or hole is null! snake={snake}, hole={hole}");
                _isProcessing = false;
                ProcessNextRemovedSnake();
                return;
            }

            int colorIndex = snake.ColorId; // IMovableSnake interface uses ColorId (maps to ColorIndex)
            
            // Handle SnakeEntity
            SnakeEntity snakeEntity = snake as SnakeEntity;
            if (snakeEntity == null)
            {
                Debug.LogWarning($"[Coordinator] EnterHole: snake is not a SnakeEntity! Type: {snake.GetType()}");
                snake.gameObject.SetActive(false);
                OnHoleEntryComplete(hole, colorIndex);
                return;
            }

            Debug.Log($"[Coordinator] Sending snake {snakeEntity.name} (ID: {snakeEntity.ID}) to hole {hole.name} (ColorIndex: {hole.ColorIndex})");
            hole.EnterHole(snakeEntity, () =>
            {
                Debug.Log($"[Coordinator] Hole.EnterHole callback completed for snake {snakeEntity.name} and hole {hole.name}");
                OnHoleEntryComplete(hole, colorIndex);
            });
        }

        /// <summary>
        /// Called when hole entry animation completes
        /// Consumes the reserved hole for visual removal/shift (logical availability was already updated at click time)
        /// </summary>
        private void OnHoleEntryComplete(Hole hole, int colorIndex)
        {
            // Find the snake that entered this hole and clear reservation mapping
            SnakeEntity enteredSnake = null;
            foreach (var kvp in _reservedBySnake)
            {
                if (kvp.Value == hole)
                {
                    enteredSnake = kvp.Key;
                    break;
                }
            }
            if (enteredSnake != null)
            {
                _reservedBySnake.Remove(enteredSnake);
                _snakeToHole.Remove(enteredSnake); // Also clear from old mapping
                Debug.Log($"[Coordinator] Cleared reservation mapping for snake {enteredSnake.name} and hole {hole.name}");
            }

            // Hole entry complete - consume the hole for VISUAL removal/shift
            // Note: Logical availability (usable list) was already updated at click time via TryReserveTopHoleAndExposeNext
            // ConsumeReservedHole is now idempotent - it won't re-expose the next hole if already exposed
            _holesManager.ConsumeReservedHole(hole);
            EventManager.GamePlay.OnSnakeEnteredHoleEvent(colorIndex);
            
            // Mark processing as done for this entry
            _isProcessing = false;
            
            // Continue processing queue (will check stored snakes first, then next removed snake)
            ProcessQueue();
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
        /// </summary>
        private void CheckStoredSnakesAfterStore()
        {
            // Check if any stored snake can enter a hole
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
                    // Found a match! Move stored snake to hole
                    MoveStoredSnakeToHole(storedSnake, matchingHole);
                    return; // Process one at a time
                }
            }

            // No matches found - mark processing as done and continue with next removed snake
            _isProcessing = false;
            ProcessNextRemovedSnake();
        }

        #endregion
    }
}

