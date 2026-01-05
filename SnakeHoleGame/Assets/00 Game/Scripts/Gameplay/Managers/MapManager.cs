using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SnakeHole
{
    public class MapManager : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private Dot _dotPrefab;

        [SerializeField] private Transform _levelParent;

        [SerializeField] private Vector2 _levelParentOffset = Vector2.zero;

        [SerializeField] LineRenderer _lineRendererHighlight;

        [SerializeField] private SnakeEntity _snakePrefab;
        [SerializeField] private Transform parentTransform;
        [SerializeField] private int outNodeLength;
        [SerializeField] private int colorId;

        [SerializeField] private bool isNewSystem=true;
        
        #endregion

        #region Private properties

        private Level _level;

        private int[,] _map;

        private Dot[,] _dots;

        private Vector2Int _midNode;

        private Camera _cam;

        #endregion

        #region Public properties

        public Dictionary<int, SnakeEntity> Snakes { get; private set; }

        #endregion

        #region Unity messages

        private void Start()
        {
            _cam = Camera.main;
            _lineRendererHighlight.gameObject.SetActive(false);
        }

        #endregion

        public void Create(Level level,Action callback)
        {
            _level = level;
            _map = new int[_level.Data.Height, _level.Data.Width];
            _dots = new Dot[_level.Data.Height,_level.Data.Width];


            StartCoroutine(_Create());
            IEnumerator _Create()
            {
                yield return _CreateArrows();

                callback?.Invoke();

                yield return _CreateDots();
            }
        }

        private IEnumerator _CreateArrows()
        {
            yield return null;
            Snakes = new Dictionary<int, SnakeEntity>();

            int count = 0;
            foreach (var pair in _level.Data.Arrows)
            {
                int id = pair.Key;
                var nodes = pair.Value;
                if (nodes.Length > 1)
                {
                    for (int i = 0; i < nodes.Length; i++)
                    {
                        var node = nodes[i];
                        _map[node.y, node.x] = id;
                    }

                    SnakeEntity snake = Instantiate(_snakePrefab, parentTransform);
                    snake.SetData(id, nodes, outNodeLength, colorId);
                    Snakes.Add(id, snake);

                    count++;
                }

                if (count % 10 == 0)
                {
                    yield return null;
                }
            }

            //yield return null;
            float width = _level.Data.Width;
            float height = _level.Data.Height;
            _midNode = new Vector2Int(_level.Data.Width / 2, _level.Data.Height / 2);

            _levelParent.localPosition = new Vector2(-width / 2 + 0.5f + _levelParentOffset.x,
                -height / 2 + 0.5f + _levelParentOffset.y);
        }

        private IEnumerator _CreateDots()
        {
            yield return null;
            int count = 0;
            if (Snakes != null)
            {
                foreach (var pair in Snakes)
                {
                    if (pair.Value?.Nodes != null)
                    {
                        foreach (var node in pair.Value.Nodes)
                        {
                            var dot = Instantiate(_dotPrefab, _levelParent);
                            dot.transform.localPosition = new Vector3(node.x, node.y);
                            dot.gameObject.SetActive(false);

                            _dots[node.y, node.x] = dot;

                            count++;
                        }
                    }

                    if (count % 20 == 0)
                    {
                        yield return null;
                    }
                }
            }
        }

        /// <summary>
        /// Checks if a movable snake can move
        /// </summary>
        public bool MovableCanGo(IMovableSnake movable, out int hitId, out Vector2Int hitNode)
        {
            SnakeEntity snake = movable as SnakeEntity;
            if (snake != null)
            {
                return SnakeCanGo(snake, out hitId, out hitNode);
            }

            hitId = 0;
            hitNode = Vector2Int.zero;
            return false;
        }

        /// <summary>
        /// Checks if a snake can move (same logic as Arrow)
        /// </summary>
        public bool SnakeCanGo(SnakeEntity snake, out int hitId, out Vector2Int hitNode)
        {
            var head = snake.Head;
            switch (snake.FacingDirection)
            {
                case Direction.Up:
                    for (int y = head.y + 1; y < _level.Data.Height; y++)
                    {
                        if (_map[y, head.x] != 0)
                        {
                            hitId = _map[y, head.x];
                            hitNode = new Vector2Int(head.x, y);
                            return false;
                        }
                    }
                    break;
                case Direction.Right:
                    for (int x = head.x + 1; x < _level.Data.Width; x++)
                    {
                        if (_map[head.y, x] != 0)
                        {
                            hitId = _map[head.y, x];
                            hitNode = new Vector2Int(x, head.y);
                            return false;
                        }
                    }
                    break;
                case Direction.Down:
                    for (int y = head.y - 1; y >= 0; y--)
                    {
                        if (_map[y, head.x] != 0)
                        {
                            hitId = _map[y, head.x];
                            hitNode = new Vector2Int(head.x, y);
                            return false;
                        }
                    }
                    break;
                case Direction.Left:
                    for (int x = head.x - 1; x >= 0; x--)
                    {
                        if (_map[head.y, x] != 0)
                        {
                            hitId = _map[head.y, x];
                            hitNode = new Vector2Int(x, head.y);
                            return false;
                        }
                    }
                    break;
            }

            hitId = 0;
            hitNode = new Vector2Int(-1, -1);
            return true;
        }


        /// <summary>
        /// Removes a snake from the map (new system)
        /// </summary>
        /*public void RemoveSnake(SnakeEntity snake)
        {
            if (Snakes != null && Snakes.ContainsKey(snake.ID))
            {
                foreach (var node in snake.Nodes)
                {
                    _map[node.y, node.x] = 0;
                }
                Snakes.Remove(snake.ID);
            }
        }
        */

        /// <summary>
        /// Unified remove for IMovableSnake
        /// </summary>
        public void RemoveMovable(IMovableSnake movable)
        {
            SnakeEntity snake = movable as SnakeEntity;
            if (snake != null)
            {
                RemoveSnake(snake);
            }
        }


        /// <summary>
        /// Checks for snake clicks (new system)
        /// </summary>
        public bool CheckClickSnake(Vector3 position, out SnakeEntity snake)
        {
            snake = null;
            var localPos = _levelParent.InverseTransformPoint(position);

            int x = Mathf.RoundToInt(localPos.x);
            int y = Mathf.RoundToInt(localPos.y);
            
            if (IsInsideNode(x, y))
            {
                int id = _map[y, x];
                if (id != 0 && Snakes != null && Snakes.ContainsKey(id))
                {
                    var tmpSnake = Snakes[id];
                    if (!tmpSnake.IsMoving && tmpSnake.CheckMouseClick(position))
                    {
                        snake = tmpSnake;
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Unified click check that returns IMovableSnake
        /// </summary>
        public bool CheckClickMovable(Vector3 position, out IMovableSnake movable)
        {
            movable = null;
            
            // Try Snake
            SnakeEntity snake;
            if (CheckClickSnake(position, out snake))
            {
                movable = snake;
                return true;
            }
            
            return false;
        }

        public bool IsInsideNode(int x, int y)
        {
            if (x >= 0 &&
                x < _level.Data.Width &&
                y >= 0 &&
                y < _level.Data.Height)
            {
                return true;
            }

            return false;
        }

        public bool IsLevelCleared()
        {
            int snakeCount = Snakes != null ? Snakes.Count : 0;
            return snakeCount == 0;
        }

        /// <summary>
        /// Registers a snake in the map (new system)
        /// </summary>
        public void RegisterSnake(SnakeEntity snake)
        {
            if (snake == null)
                return;

            if (Snakes == null)
            {
                Snakes = new Dictionary<int, SnakeEntity>();
            }

            if (!Snakes.ContainsKey(snake.ID))
            {
                Snakes.Add(snake.ID, snake);
            }
        }

        /// <summary>
        /// Removes a snake from the map
        /// </summary>
        public void RemoveSnake(SnakeEntity snake)
        {
            if (snake == null || Snakes == null)
                return;

            if (Snakes.ContainsKey(snake.ID))
            {
                // Clear occupancy map for this snake's cells
                if (snake.Nodes != null && _map != null)
                {
                    foreach (var node in snake.Nodes)
                    {
                        if (node.y >= 0 && node.y < _map.GetLength(0) &&
                            node.x >= 0 && node.x < _map.GetLength(1))
                        {
                            if (_map[node.y, node.x] == snake.ID)
                            {
                                _map[node.y, node.x] = 0;
                            }
                        }
                    }
                }

                Snakes.Remove(snake.ID);
            }
        }

        /// <summary>
        /// Clears all snakes (for level reset)
        /// </summary>
        public void ClearSnakes()
        {
            if (Snakes != null)
            {
                Snakes.Clear();
            }
        }

        /// <summary>
        /// Sets the occupancy map from level builder (new system)
        /// </summary>
        public void SetOccupancyMap(int[,] occupancyMap, int rows, int cols)
        {
            if (occupancyMap == null)
                return;

            // Initialize map if needed
            if (_map == null || _map.GetLength(0) != rows || _map.GetLength(1) != cols)
            {
                _map = new int[rows, cols];
            }

            // Copy occupancy map
            for (int r = 0; r < rows && r < occupancyMap.GetLength(0); r++)
            {
                for (int c = 0; c < cols && c < occupancyMap.GetLength(1); c++)
                {
                    _map[r, c] = occupancyMap[r, c];
                }
            }
        }


        /// <summary>
        /// Shows dots for a snake (new system)
        /// </summary>
        public void ShowSnakeDots(SnakeEntity snake)
        {
            if (snake?.Nodes == null || _dots == null)
                return;

            foreach (var node in snake.Nodes)
            {
                if (node.y >= 0 && node.y < _dots.GetLength(0) && 
                    node.x >= 0 && node.x < _dots.GetLength(1))
                {
                    _dots[node.y, node.x]?.Show();
                }
            }
        }

        /// <summary>
        /// Hides dots for a snake (new system)
        /// </summary>
        public void HideSnakeDots(SnakeEntity snake)
        {
            if (snake?.Nodes == null || _dots == null)
                return;

            foreach (var node in snake.Nodes)
            {
                if (node.y >= 0 && node.y < _dots.GetLength(0) && 
                    node.x >= 0 && node.x < _dots.GetLength(1))
                {
                    _dots[node.y, node.x]?.Hide();
                }
            }
        }

        /// <summary>
        /// Unified show dots for IMovableSnake
        /// </summary>
        public void ShowMovableDots(IMovableSnake movable)
        {
            SnakeEntity snake = movable as SnakeEntity;
            if (snake != null)
            {
                ShowSnakeDots(snake);
            }
        }

        /// <summary>
        /// Unified hide dots for IMovableSnake
        /// </summary>
        public void HideMovableDots(IMovableSnake movable)
        {
            SnakeEntity snake = movable as SnakeEntity;
            if (snake != null)
            {
                HideSnakeDots(snake);
            }
        }

        public void ShowWinDots(float delay, Action callback)
        {
            StartCoroutine(_Show());

            IEnumerator _Show()
            {
                yield return new WaitForSeconds(delay);

                float radius = 0;
                int value = Mathf.Max(_level.Data.Width, _level.Data.Height);
                var wait = new WaitForSeconds(0.05f);
                while (radius<value)
                {
                    for (int r = 0; r <= Mathf.FloorToInt(radius * Mathf.Sqrt(0.5f)); r++)
                    {
                        int d = Mathf.FloorToInt(Mathf.Sqrt(radius * radius - r * r));

                        ShowDot(_midNode.x - d, _midNode.y + r);
                        ShowDot(_midNode.x + d, _midNode.y + r);
                        ShowDot(_midNode.x - d, _midNode.y - r);
                        ShowDot(_midNode.x + d, _midNode.y - r);
                        ShowDot(_midNode.x + r, _midNode.y - d);
                        ShowDot(_midNode.x + r, _midNode.y + d);
                        ShowDot(_midNode.x - r, _midNode.y - d);
                        ShowDot(_midNode.x - r, _midNode.y + d);
                    }

                    radius += 0.5f;
                    yield return wait;
                }
                callback?.Invoke();
            }
        }

        void ShowDot(int x, int y)
        {
            if (IsInsideNode(x, y))
            {
                _dots[y,x]?.Win();
            }
        }

        public void FindHint(Action<SnakeEntity> callback)
        {
            SnakeEntity hintSnake = null;
            if (Snakes != null)
            {
                foreach (var pair in Snakes)
                {
                    var snake = pair.Value;
                    if (snake == null || snake.Nodes == null || snake.Nodes.Length == 0)
                        continue;

                    var head = snake.Head;
                    bool isValid = true;
                    switch (snake.FacingDirection)
                    {
                        case Direction.Up:
                            for (int y = head.y + 1; y < _level.Data.Height; y++)
                            {
                                if (_map[y, head.x] != 0)
                                {
                                    isValid = false;
                                    break;
                                }
                            }
                            break;
                        case Direction.Right:
                            for (int x = head.x + 1; x < _level.Data.Width; x++)
                            {
                                if (_map[head.y, x] != 0)
                                {
                                    isValid = false;
                                    break;
                                }
                            }
                            break;
                        case Direction.Down:
                            for (int y = head.y - 1; y > -1; y--)
                            {
                                if (_map[y, head.x] != 0)
                                {
                                    isValid = false;
                                    break;
                                }
                            }
                            break;
                        case Direction.Left:
                            for (int x = head.x - 1; x > -1; x--)
                            {
                                if (_map[head.y, x] != 0)
                                {
                                    isValid = false;
                                    break;
                                }
                            }
                            break;
                        default:
                            break;
                    }

                    if (isValid)
                    {
                        hintSnake = snake;
                        break;
                    }
                }
            }
            callback?.Invoke(hintSnake);
        }
    }
}
