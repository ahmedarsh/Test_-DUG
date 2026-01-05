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
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Registers a snake that has been removed from the map and determines its target (hole or storage)
        /// Returns the target transform for border movement, or null if going to storage
        /// Implements FIFO queue: snakes are processed in order of arrival
        /// </summary>
        public Transform RegisterRemovedSnakeAndGetTarget(IMovableSnake snake)
        {
            if (snake == null)
                return null;

            int colorIndex = snake.ColorId; // IMovableSnake interface uses ColorId (maps to ColorIndex)
            
            // CRITICAL: Check for matching hole in FIRST ROW only (GetTopHoleByColor returns first row hole)
            Hole reservedHole = null;
            bool hasMatchingHole = _holesManager.TryReserveTopHole(colorIndex, out reservedHole);
            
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
            
            // Add to queue (FIFO - first come, first served)
            _removedSnakesQueue.Enqueue(snake);
            
            // Start processing if not already processing
            if (!_isProcessing)
            {
                ProcessQueue();
            }
            
            // Return target transform
            if (hasMatchingHole && reservedHole != null)
            {
                // Found matching first-row hole - return hole transform for border movement
                return reservedHole.transform;
            }
            else
            {
                // Will go to storage - return storage position
                return GetStorageTargetTransform();
            }
        }

        /// <summary>
        /// Legacy method for backward compatibility (Arrow)
        /// </summary>
        public Transform RegisterRemovedSnakeAndGetTarget(Arrow arrow)
        {
            return RegisterRemovedSnakeAndGetTarget((IMovableSnake)arrow);
        }

        /// <summary>
        /// Legacy method for backward compatibility
        /// </summary>
        public void RegisterRemovedSnake(Arrow arrow)
        {
            RegisterRemovedSnakeAndGetTarget((IMovableSnake)arrow);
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
            // Check all stored arrows for matches
            var storedArrows = new List<Arrow>();
            foreach (var slot in GetStorageSlots())
            {
                if (slot.IsOccupied && slot.StoredArrow != null)
                {
                    storedArrows.Add(slot.StoredArrow);
                }
            }

            // Find first match
            foreach (var storedArrow in storedArrows)
            {
                if (storedArrow == null)
                    continue;

                int colorId = storedArrow.ColorId;
                Hole matchingHole = _holesManager.GetTopHoleByColor(colorId);
                
                if (matchingHole != null && !matchingHole.IsReserved)
                {
                    // Found a match! Move stored snake to hole (this will trigger ProcessQueue again when done)
                    MoveStoredSnakeToHole(storedArrow, matchingHole);
                    return; // Process one at a time, queue will continue after animation
                }
            }
        }

        /// <summary>
        /// Processes the next removed snake in the queue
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

            int colorId = nextSnake.ColorId;
            
            // CRITICAL: Check for matching hole in FIRST ROW only
            // GetTopHoleByColor returns the top hole (first row, row 0) in any column
            Hole reservedHole = _holesManager.GetTopHoleByColor(colorId);
            
            // Check if hole is available and reserved (should be reserved from RegisterRemovedSnakeAndGetTarget)
            // GetTopHoleByColor already returns first-row holes, so RowIndex should be 0
            if (reservedHole != null && reservedHole.IsReserved)
            {
                // Found matching first-row hole - enter it
                // Snake should already be at hole position from border movement
                EnterHole(nextSnake, reservedHole);
            }
            else
            {
                // No matching hole in first row - go to storage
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
        }

        /// <summary>
        /// Processes storage for a snake
        /// Handles both Arrow and SnakeEntity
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

            // Try to store Arrow
            Arrow arrowSnake = nextSnake as Arrow;
            if (arrowSnake != null && _storageManager.TryStore(arrowSnake))
            {
                // Successfully stored
                EventManager.GamePlay.OnSnakeStoredEvent(colorId, GetSnakeStorageIndex(arrowSnake));
                
                // After storing, check if any stored snake (including this one) can now enter a hole
                CheckStoredSnakesAfterStore();
                return;
            }

            // Try to store SnakeEntity
            SnakeEntity snakeEntity = nextSnake as SnakeEntity;
            if (snakeEntity != null)
            {
                // Get storage target position
                Transform storageTarget = GetStorageTargetTransform();
                if (storageTarget != null && _borderWaypoints != null)
                {
                    // Route snake to storage via borders
                    snakeEntity.RouteToStorage(_borderWaypoints, storageTarget, (storedSnake) =>
                    {
                        // Snake reached storage - mark as stored (for now, just deactivate)
                        // TODO: Add proper storage slot management for SnakeEntity
                        // For now, we'll use a simplified approach
                        storedSnake.gameObject.SetActive(false);
                        EventManager.GamePlay.OnSnakeStoredEvent(colorId, -1);
                        
                        // Check if stored snakes can now enter holes
                        CheckStoredSnakesAfterStore();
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
            _isProcessing = false;
        }

        /// <summary>
        /// Moves a stored snake into a matching hole via borders
        /// </summary>
        private void MoveStoredSnakeToHole(Arrow storedArrow, Hole hole)
        {
            if (storedArrow == null || hole == null)
            {
                _isProcessing = false;
                ProcessNextRemovedSnake();
                return;
            }

            // Reserve the hole
            if (!hole.IsReserved)
            {
                hole.Reserve();
            }
            
            // Release from storage
            _storageManager.Release(storedArrow);
            
            // Move via borders to hole using IMovableSnake interface
            IMovableSnake snake = storedArrow;
            if (_borderWaypoints != null)
            {
                snake.RouteToHoleViaBorders(hole.transform, _borderWaypoints, (movedSnake) =>
                {
                    // Snake reached hole, now enter it
                    Arrow arrowSnake = movedSnake as Arrow;
                    if (arrowSnake != null)
                    {
                        EnterHole(arrowSnake, hole);
                    }
                });
            }
            else
            {
                // Fallback: direct movement
                storedArrow.transform.DOMove(hole.transform.position, 0.5f)
                    .OnComplete(() => EnterHole(storedArrow, hole));
            }
        }

        /// <summary>
        /// Makes a snake enter a hole with animation
        /// Snake should already be at hole position from border movement
        /// Supports both Arrow and SnakeEntity with full visual effects
        /// </summary>
        private void EnterHole(IMovableSnake snake, Hole hole)
        {
            if (snake == null || hole == null)
            {
                _isProcessing = false;
                ProcessNextRemovedSnake();
                return;
            }

            int colorIndex = snake.ColorId; // IMovableSnake interface uses ColorId (maps to ColorIndex)
            
            // Handle Arrow
            Arrow arrow = snake as Arrow;
            if (arrow != null)
            {
                // Arrow should already be at hole position from border movement
                hole.EnterHole(arrow, () =>
                {
                    OnHoleEntryComplete(hole, colorIndex);
                });
                return;
            }

            // Handle SnakeEntity
            SnakeEntity snakeEntity = snake as SnakeEntity;
            if (snakeEntity != null)
            {
                hole.EnterHole(snakeEntity, () =>
                {
                    OnHoleEntryComplete(hole, colorIndex);
                });
                return;
            }

            // Fallback for unknown types
            Debug.LogWarning($"SnakeHoleCoordinator.EnterHole: Unknown snake type: {snake.GetType()}");
            snake.gameObject.SetActive(false);
            OnHoleEntryComplete(hole, colorIndex);
        }

        /// <summary>
        /// Called when hole entry animation completes
        /// </summary>
        private void OnHoleEntryComplete(Hole hole, int colorIndex)
        {
            // Hole entry complete - consume the hole (this shifts the column)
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
        private int GetSnakeStorageIndex(Arrow arrow)
        {
            return _storageManager.GetSlotIndex(arrow);
        }

        /// <summary>
        /// Checks stored snakes after a new snake is stored (in case it or another stored snake can now enter)
        /// </summary>
        private void CheckStoredSnakesAfterStore()
        {
            // Check if any stored snake can enter a hole
            var storedArrows = new List<Arrow>();
            foreach (var slot in GetStorageSlots())
            {
                if (slot.IsOccupied && slot.StoredArrow != null)
                {
                    storedArrows.Add(slot.StoredArrow);
                }
            }

            // Find first match
            foreach (var storedArrow in storedArrows)
            {
                if (storedArrow == null)
                    continue;

                int colorId = storedArrow.ColorId;
                Hole matchingHole = _holesManager.GetTopHoleByColor(colorId);
                
                if (matchingHole != null && !matchingHole.IsReserved)
                {
                    // Found a match! Move stored snake to hole
                    MoveStoredSnakeToHole(storedArrow, matchingHole);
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

