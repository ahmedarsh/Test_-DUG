using System.Collections.Generic;
using UnityEngine;

namespace SnakeHole
{
    /// <summary>
    /// Component that makes a snake clickable via raycast
    /// Attach to snake root GameObject with a Collider
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SnakeClickable : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private bool _debugClick = false;
        [SerializeField] private LayerMask _clickableLayer = -1; // All layers by default
        [SerializeField] private List<Renderer> _renderer=new List<Renderer>();

        #endregion

        #region Private properties

        private SnakeEntity _snakeEntity;
        private Collider _collider;

        #endregion
        #region Public properties

       public List<Renderer> Renderers => _renderer;

        #endregion

        #region Unity messages

        private void Awake()
        {
            _snakeEntity = GetComponent<SnakeEntity>();
            if (_snakeEntity == null)
            {
                _snakeEntity = GetComponentInParent<SnakeEntity>();
            }

            _collider = GetComponent<Collider>();
            if (_collider == null)
            {
                Debug.LogError($"SnakeClickable on {gameObject.name}: No Collider found! Add a Collider component.");
            }
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Checks if a world position hits this snake's collider
        /// </summary>
        public bool CheckClick(Vector3 worldPosition, Camera camera)
        {
            if (_collider == null || _snakeEntity == null)
                return false;

            if (_snakeEntity.IsMoving)
                return false;

            // Use raycast from camera to world position
            Ray ray = camera.ScreenPointToRay(camera.WorldToScreenPoint(worldPosition));
            
            // Alternative: direct distance check if using trigger collider
            if (_collider.bounds.Contains(worldPosition))
            {
                if (_debugClick)
                {
                    Debug.Log($"[SnakeClickable] Click detected on {gameObject.name} at {worldPosition}");
                }
                return true;
            }

            // Raycast check
            RaycastHit hit;
            if (Physics.Raycast(ray, out hit, Mathf.Infinity, _clickableLayer))
            {
                if (hit.collider == _collider)
                {
                    if (_debugClick)
                    {
                        Debug.Log($"[SnakeClickable] Raycast hit {gameObject.name} at {hit.point}");
                    }
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Gets the associated SnakeEntity
        /// </summary>
        public SnakeEntity GetSnakeEntity()
        {
            return _snakeEntity;
        }

        #endregion
    }
}

