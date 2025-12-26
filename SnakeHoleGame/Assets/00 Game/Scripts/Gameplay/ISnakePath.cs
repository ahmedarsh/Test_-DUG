using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Interface for path evaluation used by SnakeController
    /// </summary>
    public interface ISnakePath
    {
        /// <summary>
        /// Evaluates the world position at parameter t [0, 1]
        /// </summary>
        Vector3 Evaluate(float t);

        /// <summary>
        /// Total length of the path (optional, for speed calculations)
        /// </summary>
        float Length { get; }
    }
}

