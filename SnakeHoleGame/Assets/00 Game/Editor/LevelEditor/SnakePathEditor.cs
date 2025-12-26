using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Handles scene view input for building snake paths by clicking dots
    /// </summary>
    public class SnakePathEditor
    {
        private GridGenerator _gridGenerator = new GridGenerator();
        private SnakeData _currentSnake;
        private List<GridPoint> _currentPath = new List<GridPoint>();

        public void HandleSceneInput(SnakeLevelData levelData, int selectedSnakeId, ref int nextSnakeId)
        {
            Event e = Event.current;

            // Handle keyboard input
            if (e.type == EventType.KeyDown)
            {
                if (e.keyCode == KeyCode.Backspace)
                {
                    UndoLastPoint();
                    e.Use();
                }
                else if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
                {
                    FinishCurrentSnake(levelData, ref nextSnakeId);
                    e.Use();
                }
            }

            // Handle mouse clicks
            if (e.type == EventType.MouseDown && e.button == 0)
            {
                Vector3 worldPos = HandleUtility.GUIPointToWorldRay(e.mousePosition).origin;
                worldPos.z = 0;

                Vector2Int gridPos = _gridGenerator.WorldToGrid(worldPos);

                // Check if click is within grid bounds
                if (gridPos.x >= 0 && gridPos.x < levelData.width &&
                    gridPos.y >= 0 && gridPos.y < levelData.height)
                {
                    HandleGridClick(levelData, gridPos, selectedSnakeId, ref nextSnakeId);
                    e.Use();
                }
            }

            // Draw current path being built
            if (_currentPath.Count > 0)
            {
                DrawCurrentPath();
            }

            // Draw existing snakes
            DrawExistingSnakes(levelData);
        }

        private void HandleGridClick(SnakeLevelData levelData, Vector2Int gridPos, int selectedSnakeId, ref int nextSnakeId)
        {
            // Check if clicking on existing snake point
            foreach (var snake in levelData.snakes)
            {
                foreach (var point in snake.points)
                {
                    if (point.x == gridPos.x && point.y == gridPos.y)
                    {
                        // Clicked on existing snake - select it or start editing
                        if (selectedSnakeId == snake.id)
                        {
                            // Continue building this snake
                            _currentSnake = snake;
                            _currentPath = new List<GridPoint>(snake.points);
                        }
                        return;
                    }
                }
            }

            // Start new snake or continue current
            if (_currentSnake == null)
            {
                if (selectedSnakeId >= 0)
                {
                    _currentSnake = levelData.snakes.FirstOrDefault(s => s.id == selectedSnakeId);
                    if (_currentSnake != null)
                    {
                        _currentPath = new List<GridPoint>(_currentSnake.points);
                    }
                }

                if (_currentSnake == null)
                {
                    // Create new snake
                    _currentSnake = new SnakeData
                    {
                        id = nextSnakeId++,
                        colorId = 0,
                        direction = "Up",
                        points = new List<GridPoint>()
                    };
                    _currentPath = new List<GridPoint>();
                    levelData.snakes.Add(_currentSnake);
                }
            }

            // Add point to current path
            GridPoint newPoint = new GridPoint(gridPos.x, gridPos.y);

            // Don't add duplicate consecutive points
            if (_currentPath.Count == 0 || 
                _currentPath[_currentPath.Count - 1].x != newPoint.x || 
                _currentPath[_currentPath.Count - 1].y != newPoint.y)
            {
                // Check if point is adjacent to last point (only allow adjacent connections)
                if (_currentPath.Count == 0 || IsAdjacent(_currentPath[_currentPath.Count - 1], newPoint))
                {
                    _currentPath.Add(newPoint);
                    _currentSnake.points = new List<GridPoint>(_currentPath);
                }
            }
        }

        private bool IsAdjacent(GridPoint a, GridPoint b)
        {
            int dx = Mathf.Abs(a.x - b.x);
            int dy = Mathf.Abs(a.y - b.y);
            return (dx == 1 && dy == 0) || (dx == 0 && dy == 1);
        }

        private void UndoLastPoint()
        {
            if (_currentPath.Count > 0)
            {
                _currentPath.RemoveAt(_currentPath.Count - 1);
                if (_currentSnake != null)
                {
                    _currentSnake.points = new List<GridPoint>(_currentPath);
                }
            }
        }

        private void FinishCurrentSnake(SnakeLevelData levelData, ref int nextSnakeId)
        {
            if (_currentSnake != null && _currentPath.Count >= 2)
            {
                // Determine direction from last two points
                if (_currentPath.Count >= 2)
                {
                    var tail = _currentPath[0];
                    var head = _currentPath[_currentPath.Count - 1];
                    var secondToLast = _currentPath[_currentPath.Count - 2];

                    int dx = head.x - secondToLast.x;
                    int dy = head.y - secondToLast.y;

                    if (dx > 0) _currentSnake.direction = "Right";
                    else if (dx < 0) _currentSnake.direction = "Left";
                    else if (dy > 0) _currentSnake.direction = "Up";
                    else if (dy < 0) _currentSnake.direction = "Down";
                }

                _currentSnake.points = new List<GridPoint>(_currentPath);
                _currentSnake = null;
                _currentPath.Clear();
            }
        }

        private void DrawCurrentPath()
        {
            if (_currentPath.Count < 2) return;

            Handles.color = Color.yellow;
            for (int i = 0; i < _currentPath.Count - 1; i++)
            {
                Vector3 start = _gridGenerator.GridToWorld(_currentPath[i].ToVector2Int());
                Vector3 end = _gridGenerator.GridToWorld(_currentPath[i + 1].ToVector2Int());
                Handles.DrawLine(start, end, 3f);
            }

            // Draw head
            if (_currentPath.Count > 0)
            {
                Vector3 headPos = _gridGenerator.GridToWorld(_currentPath[_currentPath.Count - 1].ToVector2Int());
                Handles.color = Color.green;
                Handles.DrawSolidDisc(headPos, Vector3.forward, 0.2f);
            }

            // Draw tail
            if (_currentPath.Count > 0)
            {
                Vector3 tailPos = _gridGenerator.GridToWorld(_currentPath[0].ToVector2Int());
                Handles.color = Color.red;
                Handles.DrawSolidDisc(tailPos, Vector3.forward, 0.15f);
            }
        }

        private void DrawExistingSnakes(SnakeLevelData levelData)
        {
            foreach (var snake in levelData.snakes)
            {
                if (snake.points.Count < 2) continue;

                Handles.color = Color.cyan;
                for (int i = 0; i < snake.points.Count - 1; i++)
                {
                    Vector3 start = _gridGenerator.GridToWorld(snake.points[i].ToVector2Int());
                    Vector3 end = _gridGenerator.GridToWorld(snake.points[i + 1].ToVector2Int());
                    Handles.DrawLine(start, end, 2f);
                }

                // Draw head
                if (snake.points.Count > 0)
                {
                    Vector3 headPos = _gridGenerator.GridToWorld(snake.points[snake.points.Count - 1].ToVector2Int());
                    Handles.color = Color.green;
                    Handles.DrawSolidDisc(headPos, Vector3.forward, 0.2f);
                }

                // Draw tail
                if (snake.points.Count > 0)
                {
                    Vector3 tailPos = _gridGenerator.GridToWorld(snake.points[0].ToVector2Int());
                    Handles.color = Color.red;
                    Handles.DrawSolidDisc(tailPos, Vector3.forward, 0.15f);
                }
            }
        }
    }
}

