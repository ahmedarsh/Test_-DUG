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
        public int ColorId { get; private set; }

        #endregion

        #region Public methods

        /// <summary>
        /// Initializes the snake group with ID and color
        /// </summary>
        public void Init(int snakeId, int colorId)
        {
            SnakeId = snakeId;
            ColorId = colorId;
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

