using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace ArrowsPuzzle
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
        /// </summary>
        public Transform RegisterRemovedSnakeAndGetTarget(IMovableSnake snake)
        {
            if (snake == null)
                return null;

            int colorIndex = snake.ColorId; // IMovableSnake interface uses ColorId (maps to ColorIndex)
            
            // Check if there's a matching hole available
            if (_holesManager.TryReserveTopHole(colorIndex, out Hole reservedHole))
            {
                // Found matching hole - return hole transform for border movement
                _removedSnakesQueue.Enqueue(snake);
                
                // Start processing if not already processing
                if (!_isProcessing)
                {
                    ProcessQueue();
                }
                
                return reservedHole.transform;
            }
            else
            {
                // No matching hole - will go to storage
                _removedSnakesQueue.Enqueue(snake);
                
                // Start processing if not already processing
                if (!_isProcessing)
                {
                    ProcessQueue();
                }
                
                // Return storage position (first available slot or null for direct storage)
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
            
            // Try to find matching top-row hole
            // Note: Hole should already be reserved from RegisterRemovedSnakeAndGetTarget
            // But we check again in case something changed
            Hole reservedHole = _holesManager.GetTopHoleByColor(colorId);
            if (reservedHole != null && reservedHole.IsReserved)
            {
                // Found reserved hole - enter it (arrow should already be at hole position from border movement)
                EnterHole(nextSnake, reservedHole);
            }
            else
            {
                // No hole available - go to storage
                ProcessStorageForSnake(nextSnake);
            }
        }

        /// <summary>
        /// Processes storage for a snake
        /// </summary>
        private void ProcessStorageForSnake(IMovableSnake nextSnake)
        {
            int colorId = nextSnake.ColorId;
            
            // Try to store (convert to Arrow if needed)
            Arrow arrowSnake = nextSnake as Arrow;
            if (arrowSnake != null && _storageManager.TryStore(arrowSnake))
            {
                // Successfully stored
                EventManager.GamePlay.OnSnakeStoredEvent(colorId, GetSnakeStorageIndex(arrowSnake));
                
                // After storing, check if any stored snake (including this one) can now enter a hole
                // This handles the case where a newly stored snake matches a hole
                CheckStoredSnakesAfterStore();
            }
            else
            {
                // Storage failed - check if locked slots remain
                if (_storageManager.LockedSlotsRemaining > 0)
                {
                    // Suggest unlocking storage slot
                    EventManager.GamePlay.OnStorageUnlockSuggestedEvent();
                }
                else
                {
                    // All slots full - game over
                    EventManager.GamePlay.OnUpperFailNoSpaceEvent();
                }
                
                // Mark processing as done (failure handled)
                _isProcessing = false;
            }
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
            
            // Convert to Arrow if needed (Hole.EnterHole currently expects Arrow)
            Arrow arrow = snake as Arrow;
            if (arrow != null)
            {
            // Arrow should already be at hole position from border movement
            // Just trigger the hole entry animation
            hole.EnterHole(arrow, () =>
            {
                // Hole entry complete - consume the hole (this shifts the column)
                _holesManager.ConsumeReservedHole(hole);
                EventManager.GamePlay.OnSnakeEnteredHoleEvent(colorIndex);
                
                // Mark processing as done for this entry
                _isProcessing = false;
                
                // Continue processing queue (will check stored snakes first, then next removed snake)
                ProcessQueue();
            });
            }
            else
            {
                // For SnakeEntity, we need to handle entry differently
                // For now, deactivate and complete (can be enhanced later)
                snake.gameObject.SetActive(false);
                _holesManager.ConsumeReservedHole(hole);
                EventManager.GamePlay.OnSnakeEnteredHoleEvent(colorIndex);
                
                _isProcessing = false;
                ProcessQueue();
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

