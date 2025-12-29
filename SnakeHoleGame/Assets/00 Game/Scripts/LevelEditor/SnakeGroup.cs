using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Component attached to snake parent GameObject
    /// Stores snake metadata and manages color tinting
    /// </summary>
    public class SnakeGroup : MonoBehaviour
    {
        #region Public properties

        public int SnakeId { get; private set; }
        public int ColorIndex { get; private set; } // Index in ColorLibrary (maps to ColorType)
        [System.Obsolete("Use ColorIndex instead")]
        public int ColorId => ColorIndex; // Legacy property
        public SnakeDirection Direction { get; private set; } // Direction the snake is facing (head forward direction)
        public int layerId = -1; // How many snakes must exit before this snake can exit. -1 = unassigned, int.MaxValue = blocked by wall
        
        public List<SnakeSegment> snakeSegments { get; private set; } = new List<SnakeSegment>();
        
        #endregion

        #region Public methods

        /// <summary>
        /// Initializes the snake group with ID, color index, and direction
        /// </summary>
        public void Init(int snakeId, int colorIndex, SnakeDirection direction = SnakeDirection.Right)
        {
            SnakeId = snakeId;
            ColorIndex = colorIndex;
            Direction = direction;
        }

        [System.Obsolete("Use Init(int, int, Vector2Int) with colorIndex instead")]
        public void Init(int snakeId, int colorId, bool legacy)
        {
            Init(snakeId, colorId);
        }

        /// <summary>
        /// Applies color tint to all renderers in children
        /// </summary>
        public void ApplyColorTint(Color color)
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            foreach (var renderer in renderers)
            {
                if (renderer.material != null)
                {
                    renderer.material.color = color;
                }
            }
        }

        #endregion
    }
}

