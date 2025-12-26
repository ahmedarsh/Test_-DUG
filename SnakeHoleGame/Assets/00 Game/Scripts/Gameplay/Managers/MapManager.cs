using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    public class MapManager : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private Arrow _arrowPrefab;

        [SerializeField] private Dot _dotPrefab;

        [SerializeField] private float _arrowMoveSpeed = 1;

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

        public Dictionary<int, Arrow> Arrows { get; private set; }
        public Dictionary<int, SnakeEntity> Snakes { get; private set; }

        #endregion

        #region Unity messages

        private void Start()
        {
            _cam = Camera.main;

            EventManager.GamePlay.OnArrowHighlight += GamePlay_OnArrowHighlight;
            EventManager.GamePlay.OnArrowUnHighlight += GamePlay_OnArrowUnHighlight;

            _lineRendererHighlight.gameObject.SetActive(false);
        }

        #endregion

        #region Event handlers


        private void GamePlay_OnArrowUnHighlight(Arrow arrow)
        {
            HideHighlightLine(arrow);
        }

        private void GamePlay_OnArrowHighlight(Arrow arrow)
        {
            ShowHighlightLine(arrow);
        }


        private void ShowHighlightLine(Arrow arrow)
        {
            _lineRendererHighlight.gameObject.SetActive(true);

            var head = _levelParent.TransformPoint(new Vector3(arrow.Head.x,arrow.Head.y));

            Vector3 startPoint = Vector3.zero;
            Vector3 endPoint = Vector3.zero;


            switch (arrow.GoDirection)
            {
                case Arrow.Direction.Up:
                case Arrow.Direction.Down:
                    //vertical
                    startPoint.x = head.x;
                    endPoint.x = head.x;


                    var topPoint = _cam.ScreenToWorldPoint(new Vector3(0,Screen.height));
                    var bottomPoint = _cam.ScreenToWorldPoint(Vector3.zero);

                    startPoint.y = topPoint.y;
                    endPoint.y = bottomPoint.y;
                    break;
                case Arrow.Direction.Right:
                case Arrow.Direction.Left:
                    //horizontal
                    var leftPoint = _cam.ScreenToWorldPoint(Vector3.zero);
                    var rightPoint = _cam.ScreenToWorldPoint(new Vector3(Screen.width, 0));

                    startPoint.x = leftPoint.x;
                    endPoint.x = rightPoint.x;

                    startPoint.y = head.y;
                    endPoint.y = head.y;
                    break;
                default:
                    break;
            }



            _lineRendererHighlight.positionCount = 2;


            _lineRendererHighlight.SetPosition(0,startPoint);
            _lineRendererHighlight.SetPosition(1,endPoint);
        }

        private void HideHighlightLine(Arrow arrow)
        {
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
            Arrows = new Dictionary<int,Arrow>();
            Snakes = new Dictionary<int, SnakeEntity>();
            int outLength = Mathf.Max(_level.Data.Width, _level.Data.Height);

            int count = 0;
            foreach (var pair in _level.Data.Arrows)
            {
                int id = pair.Key;
                var nodes = pair.Value;
                if (nodes.Length > 1)
                {
                    if(isNewSystem)
                    {
                        for (int i = 0; i < nodes.Length; i++)
                        {
                            var node = nodes[i];
                            _map[node.y, node.x] = id;
                        }

                        SnakeEntity snake = Instantiate(_snakePrefab, parentTransform);
                        snake.SetData(id, nodes, outNodeLength, colorId);
                        Snakes.Add(id, snake);
                    }
                    else
                    {
                       var arrow = Instantiate(_arrowPrefab);
                       arrow.transform.SetParent(_levelParent);
                       arrow.SetSpeed(_arrowMoveSpeed);

                       for (int i = 0; i < nodes.Length; i++)
                       {
                           var node = nodes[i];
                           _map[node.y, node.x] = id;
                       }

                       arrow.SetData(id, nodes, outLength + 5 + nodes.Length);
                       Arrows.Add(id, arrow);
                    }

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
            foreach (var pair in Arrows)
            {
                foreach (var node in pair.Value.Nodes)
                {
                    var dot = Instantiate(_dotPrefab, _levelParent);
                    dot.transform.localPosition = new Vector3(node.x, node.y);
                    dot.gameObject.SetActive(false);

                    _dots[node.y,node.x] = dot;

                    count++;
                }

                if (count % 20 == 0)
                {
                    yield return null;
                }
            }
        }

        /// <summary>
        /// Checks if a movable snake can move (works with both Arrow and SnakeEntity)
        /// </summary>
        public bool MovableCanGo(IMovableSnake movable, out int hitId, out Vector2Int hitNode)
        {
            Arrow arrow = movable as Arrow;
            if (arrow != null)
            {
                return ArrowCanGo(arrow, out hitId, out hitNode);
            }

            SnakeEntity snake = movable as SnakeEntity;
            if (snake != null)
            {
                return SnakeCanGo(snake, out hitId, out hitNode);
            }

            hitId = 0;
            hitNode = Vector2Int.zero;
            return false;
        }

        public bool ArrowCanGo(Arrow arrow,out int hitId,out Vector2Int hitNode)
        {
            var head = arrow.Head;
            switch (arrow.GoDirection)
            {
                case ArrowsPuzzle.Arrow.Direction.Up:
                    for (int y = head.y+1; y < _level.Data.Height; y++)
                    {
                        if (_map[y, head.x] != 0)
                        {
                            hitId = _map[y, head.x];
                            hitNode = new Vector2Int(head.x, y);
                            return false;
                        }
                    }
                    break;
                case ArrowsPuzzle.Arrow.Direction.Right:
                    for (int x = head.x+1; x <_level.Data.Width; x++)
                    {
                        if (_map[head.y, x] != 0)
                        {
                            hitId = _map[head.y,x];
                            hitNode = new Vector2Int(x, head.y);
                            return false;
                        }
                    }
                    break;
                case ArrowsPuzzle.Arrow.Direction.Down:
                    for (int y = head.y-1; y >=0; y--)
                    {
                        if (_map[y, head.x] != 0)
                        {
                            hitId = _map[y, head.x];
                            hitNode = new Vector2Int(head.x, y);
                            return false;
                        }
                    }
                    break;
                case ArrowsPuzzle.Arrow.Direction.Left:
                    for (int x = head.x-1; x >= 0; x--)
                    {
                        if (_map[head.y, x] != 0)
                        {
                            hitId = _map[head.y,x];
                            hitNode = new Vector2Int(x, head.y);
                            return false;
                        }
                    }
                    break;
                default:
                    break;
            }

            hitId = 0;
            hitNode = new Vector2Int(-1, -1);
            return true;
        }

        /// <summary>
        /// Checks if a snake can move (same logic as Arrow)
        /// </summary>
        public bool SnakeCanGo(SnakeEntity snake, out int hitId, out Vector2Int hitNode)
        {
            var head = snake.Head;
            switch (snake.FacingDirection)
            {
                case Arrow.Direction.Up:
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
                case Arrow.Direction.Right:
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
                case Arrow.Direction.Down:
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
                case Arrow.Direction.Left:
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

        public void RemoveArrow(Arrow arrow)
        {
            if (Arrows != null && Arrows.ContainsKey(arrow.ID))
            {
                foreach (var node in arrow.Nodes)
                {
                    _map[node.y, node.x] = 0;
                }
                Arrows.Remove(arrow.ID);
            }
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
            Arrow arrow = movable as Arrow;
            if (arrow != null)
            {
                RemoveArrow(arrow);
                return;
            }

            SnakeEntity snake = movable as SnakeEntity;
            if (snake != null)
            {
                RemoveSnake(snake);
            }
        }

        public bool CheckClickArrow(Vector3 position, out Arrow arrow)
        {
            arrow = null;
            var localPos = _levelParent.InverseTransformPoint(position);

            int x = Mathf.RoundToInt(localPos.x);
            int y = Mathf.RoundToInt(localPos.y);
            
            if (IsInsideNode(x, y))
            {
                int id = _map[y, x];
                if (id != 0)
                {
                    // Check Arrows first (old system)
                    if (Arrows != null && Arrows.ContainsKey(id))
                {
                    var tmpArrow = Arrows[id];
                    if (!tmpArrow.IsMoving && tmpArrow.CheckMouseClick(localPos))
                    {
                        arrow = tmpArrow;
                            return true;
                        }
                    }
                    // Check Snakes (new system)
                    else if (Snakes != null && Snakes.ContainsKey(id))
                    {
                        var snake = Snakes[id];
                        if (!snake.IsMoving && snake.CheckMouseClick(position))
                        {
                            // Convert SnakeEntity to Arrow for compatibility
                            // We'll need to update GamePlay to handle this better
                            // For now, return null and let CheckClickSnake handle it
                            return false;
                        }
                    }
                }
            }
            return false;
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
            
            // Try Arrow first
            Arrow arrow;
            if (CheckClickArrow(position, out arrow))
            {
                movable = arrow;
                return true;
            }
            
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
            int arrowCount = Arrows != null ? Arrows.Count : 0;
            int snakeCount = Snakes != null ? Snakes.Count : 0;
            return arrowCount == 0 && snakeCount == 0;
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

        public void ShowArrowDots(Arrow arrow)
        {
            foreach (var node in arrow.Nodes)
            {
                _dots[node.y,node.x].Show();
            }
        }

        public void HideArrowDots(Arrow arrow)
        {
            foreach (var node in arrow.Nodes)
            {
                _dots[node.y, node.x].Hide();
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
            Arrow arrow = movable as Arrow;
            if (arrow != null)
            {
                ShowArrowDots(arrow);
                return;
            }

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
            Arrow arrow = movable as Arrow;
            if (arrow != null)
            {
                HideArrowDots(arrow);
                return;
            }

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

        public void FindHint(Action<Arrow> callback)
        {
            Arrow hintArrow = null;
            foreach (var pair in Arrows)
            {
                var arrow = pair.Value;
                var head = arrow.Head;
                bool isValid = true;
                switch (arrow.GoDirection)
                {
                    case Arrow.Direction.Up:
                        for (int y = head.y+1; y < _level.Data.Height; y++)
                        {
                            if (_map[y, head.x] != 0)
                            {
                                isValid = false;
                                break;
                            }
                        }
                        break;
                    case Arrow.Direction.Right:
                        for (int x = head.x + 1; x < _level.Data.Width; x++)
                        {
                            if (_map[head.y, x] != 0)
                            {
                                isValid = false;
                                break;
                            }
                        }
                        break;
                    case Arrow.Direction.Down:
                        for (int y = head.y -1; y > -1; y--)
                        {
                            if (_map[y, head.x] != 0)
                            {
                                isValid = false;
                                break;
                            }
                        }
                        break;
                    case Arrow.Direction.Left:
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
                    hintArrow = arrow;
                    break;
                }
            }
            callback?.Invoke(hintArrow);
        }
    }
}
