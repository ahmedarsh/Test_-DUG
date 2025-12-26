using System;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Interface for objects that can be moved to holes/storage (Arrow or SnakeEntity)
    /// Allows coordinator and gameplay systems to work with both types
    /// </summary>
    public interface IMovableSnake
    {
        /// <summary>
        /// Color ID of the snake
        /// </summary>
        int ColorId { get; }

        /// <summary>
        /// Facing direction of the snake
        /// </summary>
        Arrow.Direction FacingDirection { get; }

        /// <summary>
        /// Whether the snake is currently moving
        /// </summary>
        bool IsMoving { get; }

        /// <summary>
        /// Routes the snake to a hole via borders
        /// </summary>
        void RouteToHoleViaBorders(Transform holeEntry, BorderWaypoints borders, Action<IMovableSnake> onComplete);

        /// <summary>
        /// Routes the snake to storage via borders
        /// </summary>
        void RouteToStorage(BorderWaypoints borders, Transform storageSlot, Action<IMovableSnake> onComplete);

        /// <summary>
        /// Gets the GameObject for this snake (for deactivation, etc.)
        /// </summary>
        GameObject gameObject { get; }
    }
}

