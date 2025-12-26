using System;
using DG.Tweening;
using UnityEngine;

namespace ArrowsPuzzle
{
    public class GamePlay : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField]
        private GameManager _gameManager;

        [SerializeField] 
        private float _holdArrowThreshold = 0.5f;

        #endregion

        #region Private properties

        private MapManager _mapManager;

        private Camera _camera;

        private Arrow _currentArrow = null;
        private IMovableSnake _currentMovable = null;

        private SnakeHoleCoordinator _coordinator;

        private BorderWaypoints _borderWaypoints;

        #endregion

        #region Public properties

        public GameManager GameManager => _gameManager;

        #endregion

        #region Events

        public event Action<Arrow> OnArrowCleared;

        public event Action<Arrow> OnArrowHit;

        #endregion

        #region Unity messages

        private void Start()
        {
            _mapManager = _gameManager.MapManager;
            _camera = Camera.main;
            _coordinator = FindObjectOfType<SnakeHoleCoordinator>();
            _borderWaypoints = FindObjectOfType<BorderWaypoints>();
        }

        private float _holdTime = 0;

        private bool _isHolding = false;

        private void LateUpdate()
        {
            if (!_gameManager.IsPlaying)
            {
                return;
            }
            if (!_gameManager.EnableInteract)
            {
                return;
            }
            if (_gameManager.IsGameOver || _gameManager.IsGameCompleted)
            {
                return;
            }

            //first tap
            if (_currentMovable == null && Input.GetMouseButtonDown(0))
            {
                FirstTapHandler();
            }

            if (_currentMovable != null)
            {
                TapOrHoldHandler();
            }
        }

        private void FirstTapHandler()
        {
            // Check for UI blocking
            if (UnityEngine.EventSystems.EventSystem.current != null && 
                UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                return;
            }

            var position = _camera.ScreenToWorldPoint(Input.mousePosition);
            position.z = 0;
            _holdTime = 0;
            
            // Try unified click check first
            IMovableSnake movable;
            if (_mapManager.CheckClickMovable(position, out movable))
            {
                _currentMovable = movable;
                _currentArrow = movable as Arrow; // For backward compatibility
            }
            else
            {
                // Fallback to old system
            _mapManager.CheckClickArrow(position, out _currentArrow);
                _currentMovable = _currentArrow;
            }
        }

        private void TapOrHoldHandler()
        {
            _holdTime += Time.deltaTime;
            if (_holdTime > _holdArrowThreshold)
            {
                _isHolding = true;
                Arrow arrow = _currentMovable as Arrow;
                if (arrow != null)
                {
                    arrow.Highlight();
                    EventManager.GamePlay.OnArrowHighlightEvent(arrow);
                }
                // TODO: Add snake highlight if needed
            }

            if (Input.GetMouseButtonUp(0))
            {
                //holding an arrow action
                if (_isHolding)
                {
                    _isHolding = false;
                    Arrow arrow = _currentMovable as Arrow;
                    if (arrow != null)
                    {
                        arrow.UnHighlight();
                        EventManager.GamePlay.OnArrowUnHighlightEvent(arrow);
                    }
                }
                else //quick tap and release action
                {
                    Arrow arrow = _currentMovable as Arrow;
                    if (arrow != null)
                    {
                        arrow.Normal();
                    }
                    Go(_currentMovable);
                }
                _holdTime = 0;
                _currentArrow = null;
                _currentMovable = null;
            }
        }

        #endregion

        private void Go(IMovableSnake movable)
        {
            var can = _mapManager.MovableCanGo(movable, out var hitId, out var hitNode);
            if (can)
            {
                _mapManager.RemoveMovable(movable);
                
                _mapManager.ShowMovableDots(movable);
                
                Arrow arrow = movable as Arrow;
                if (arrow != null)
                {
                arrow.Normal();
                }
                
                // Get target from coordinator (hole or storage)
                Transform targetTransform = null;
                if (_coordinator != null)
                {
                    targetTransform = _coordinator.RegisterRemovedSnakeAndGetTarget(movable);
                }
                
                // Move via borders to target
                if (targetTransform != null && _borderWaypoints != null)
                {
                    movable.RouteToHoleViaBorders(targetTransform, _borderWaypoints, MovableGoForwardCallback);
                }
                else if (_borderWaypoints == null)
                {
                    // Fallback: use old movement if borders not set up
                    Debug.LogWarning("BorderWaypoints not found! Using old movement system.");
                    if (arrow != null)
                    {
                        arrow.GoForward((a) => MovableGoForwardCallback(movable));
                    }
                    else
                    {
                        // For SnakeEntity, use direct movement
                        MovableGoForwardCallback(movable);
                    }
                }
                else
                {
                    // No target (storage full, will fail)
                    if (arrow != null)
                    {
                        arrow.GoForward((a) => MovableGoForwardCallback(movable));
                    }
                    else
                    {
                        MovableGoForwardCallback(movable);
                    }
                }
            }
            else
            {
                // Handle hit
                Arrow arrow = movable as Arrow;
                if (arrow != null)
                {
                    Arrow other = null;
                    if (_mapManager.Arrows != null && _mapManager.Arrows.ContainsKey(hitId))
                    {
                        other = _mapManager.Arrows[hitId];
                    }
                    if (other != null)
                    {
                ArrowHit(arrow, hitNode, other);
                    }
                }
                else
                {
                    // Snake hit - for now just show error
                    SnakeEntity snake = movable as SnakeEntity;
                    if (snake != null)
                    {
                        // TODO: Add snake error feedback
                        Debug.LogWarning($"Snake {snake.ID} cannot move - blocked at {hitNode}");
                    }
                }
            }
        }

        private void ArrowGoForwardCallback(Arrow arrow)
        {
            arrow.gameObject.SetActive(false);
            OnArrowCleared?.Invoke(arrow);
            _currentArrow = null;
            _currentMovable = null;
        }

        private void MovableGoForwardCallback(IMovableSnake movable)
        {
            movable.gameObject.SetActive(false);
            
            Arrow arrow = movable as Arrow;
            if (arrow != null)
            {
                OnArrowCleared?.Invoke(arrow);
            }
            
            _currentArrow = null;
            _currentMovable = null;
        }

        private void ArrowHit(Arrow arrow, Vector2Int hitNode, Arrow other)
        {
            arrow.Error();
            _mapManager.ShowArrowDots(arrow);
            arrow.GoForwardError(hitNode,other, () =>
            {
                _mapManager.HideArrowDots(arrow);
                float shakingStrength = 0.04f;
                _camera.transform.DOShakePosition(0.4f,
                    new Vector3(shakingStrength, shakingStrength));

                OnArrowHit?.Invoke(arrow);
                _currentArrow = null;
            });

        }

        public void Clear()
        {
            _currentArrow = null;
            _currentMovable = null;
            _holdTime = 0;
            _isHolding = false;
        }
    }
}
