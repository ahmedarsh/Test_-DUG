using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Checks if a snake can exit the grid without being blocked by other snakes
    /// Uses SnakeGroup/SnakeSegment to determine head position and direction
    /// </summary>
    public class SnakeExitChecker
    {
        private int _gridRows;
        private int _gridCols;
        private Dictionary<int, SnakeEntity> _snakesByCell; // Maps (row * cols + col) -> SnakeEntity

        public int GridRows => _gridRows;
        public int GridCols => _gridCols;

        public SnakeExitChecker(int gridRows, int gridCols)
        {
            _gridRows = gridRows;
            _gridCols = gridCols;
            _snakesByCell = new Dictionary<int, SnakeEntity>();
        }

        /// <summary>
        /// Registers a snake's grid positions
        /// All cells (head, body, tail) are registered so blocking detection works correctly
        /// </summary>
        public void RegisterSnake(SnakeEntity snake, List<GridPosGameplay> cells)
        {
            if (snake == null || cells == null)
                return;

            int registeredCount = 0;
            foreach (var cell in cells)
            {
                int key = GetCellKey(cell.r, cell.c);
                if (!_snakesByCell.ContainsKey(key))
                {
                    _snakesByCell[key] = snake;
                    registeredCount++;
                }
            }
            
            // Debug log for registration
            Debug.Log($"[SnakeExitChecker] Registered snake {snake.ID} with {registeredCount} cells (total cells in checker: {_snakesByCell.Count})");
        }

        /// <summary>
        /// Unregisters a snake's grid positions
        /// </summary>
        public void UnregisterSnake(SnakeEntity snake, List<GridPosGameplay> cells)
        {
            if (snake == null || cells == null)
                return;

            foreach (var cell in cells)
            {
                int key = GetCellKey(cell.r, cell.c);
                if (_snakesByCell.ContainsKey(key) && _snakesByCell[key] == snake)
                {
                    _snakesByCell.Remove(key);
                }
            }
        }

        /// <summary>
        /// Checks if a snake can exit (not blocked by other snakes)
        /// Matches LevelEditor's ComputeSnakeLayers logic: traces forward from head
        /// Returns true if unblocked, false if blocked
        /// </summary>
        public bool CanSnakeExit(SnakeEntity snake, out SnakeEntity blockingSnake)
        {
            blockingSnake = null;

            if (snake == null)
                return false;

            // Get head position and direction
            GridPosGameplay headPos = GetSnakeHeadPosition(snake);
            Vector2Int exitDirection = GetSnakeExitDirection(snake);

            if (headPos.r < 0 || headPos.c < 0)
            {
                Debug.LogWarning($"SnakeExitChecker: Invalid head position for snake {snake.ID}");
                return false;
            }

            // Trace forward from head until we exit grid or hit another snake
            // This matches LevelEditor's ComputeDirectBlockers logic
            int currentRow = headPos.r;
            int currentCol = headPos.c;

            while (IsInsideGrid(currentRow, currentCol))
            {
                // Move forward one step (check the next cell in forward direction)
                currentRow += exitDirection.y;
                currentCol += exitDirection.x;

                // Check if we've left the grid
                if (!IsInsideGrid(currentRow, currentCol))
                {
                    // Exited grid - path is clear
                    // Debug log (optional, can be removed in production)
                    // Debug.Log($"[SnakeExitChecker] Snake {snake.ID} path clear: head=({headPos.r},{headPos.c}), direction=({exitDirection.x},{exitDirection.y})");
                    return true;
                }

                // Check if this cell contains another snake (head or any body part)
                int cellKey = GetCellKey(currentRow, currentCol);
                if (_snakesByCell.TryGetValue(cellKey, out SnakeEntity otherSnake))
                {
                    if (otherSnake != snake) // Don't count self
                    {
                        // Blocked by another snake (could be head or body part)
                        blockingSnake = otherSnake;
                        return false;
                    }
                }
            }

            // Exited grid without hitting another snake
            return true;
        }

        /// <summary>
        /// Gets the head position of a snake from its cells
        /// </summary>
        private GridPosGameplay GetSnakeHeadPosition(SnakeEntity snake)
        {
            if (snake.Nodes == null || snake.Nodes.Length == 0)
            {
                return new GridPosGameplay { r = -1, c = -1 };
            }

            // Head is the last node (cells[last] = head)
            Vector2Int headNode = snake.Nodes[snake.Nodes.Length - 1];
            return new GridPosGameplay { r = headNode.y, c = headNode.x }; // Convert from (x,y) to (row,col)
        }

        /// <summary>
        /// Gets the exit direction from the head's local forward direction
        /// Uses the head transform's forward direction (local forward)
        /// </summary>
        private Vector2Int GetSnakeExitDirection(SnakeEntity snake)
        {
            // Get head transform to use its local forward direction
            Transform headTransform = snake.HeadTransform;
            if (headTransform == null)
            {
                // Fallback: calculate from nodes if head transform not available
                if (snake.Nodes == null || snake.Nodes.Length < 2)
                {
                    // Default to right if we can't determine
                    return new Vector2Int(1, 0);
                }

                // Head is last node, previous is second-to-last
                Vector2Int head = snake.Nodes[snake.Nodes.Length - 1];
                Vector2Int prev = snake.Nodes[snake.Nodes.Length - 2];
                Vector2Int direction = head - prev;

                // Normalize to unit direction
                if (direction.x != 0)
                {
                    direction.x = direction.x > 0 ? 1 : -1;
                }
                if (direction.y != 0)
                {
                    direction.y = direction.y > 0 ? 1 : -1;
                }

                return direction;
            }

            // Use head's local forward direction (transform.forward in world space, but we need grid direction)
            // Project forward onto XZ plane and convert to grid direction
            Vector3 forward = headTransform.forward;
            Vector3 forwardXZ = new Vector3(forward.x, 0, forward.z).normalized;

            // Convert world forward direction to grid direction (row, col)
            // Assuming: X = col (right = +1), Z = row (forward = +1)
            // But we need to check which axis maps to which
            // Based on typical Unity setup: X = right (col+), Z = forward (row+)
            
            // Find dominant axis
            float absX = Mathf.Abs(forwardXZ.x);
            float absZ = Mathf.Abs(forwardXZ.z);

            Vector2Int gridDirection = new Vector2Int(0, 0);

            if (absX > absZ)
            {
                // Moving primarily in X direction (col)
                gridDirection.x = forwardXZ.x > 0 ? 1 : -1;
            }
            else
            {
                // Moving primarily in Z direction (row)
                gridDirection.y = forwardXZ.z > 0 ? 1 : -1;
            }

            return gridDirection;
        }

        /// <summary>
        /// Checks if a grid position is inside the grid bounds
        /// </summary>
        private bool IsInsideGrid(int row, int col)
        {
            return row >= 0 && row < _gridRows && col >= 0 && col < _gridCols;
        }

        /// <summary>
        /// Gets a unique key for a cell position
        /// </summary>
        private int GetCellKey(int row, int col)
        {
            return row * _gridCols + col;
        }
    }
}

