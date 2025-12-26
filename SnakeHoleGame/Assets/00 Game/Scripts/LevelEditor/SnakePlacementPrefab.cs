using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Component attached to placed prefabs to manage color and type
    /// Based on GridPlacement reference
    /// </summary>
    public class SnakePlacementPrefab : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private PlacementKind _kind;
        [SerializeField] private int _colorId = -1;

        #endregion

        #region Private properties

        private Renderer[] _renderers;

        #endregion

        #region Unity messages

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>();
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Applies color to all renderers
        /// </summary>
        public void ApplyColor(Color color)
        {
            _colorId = -1; // Will be set by manager
            foreach (var renderer in _renderers)
            {
                if (renderer != null)
                {
                    Material mat = renderer.material;
                    if (mat != null)
                    {
                        mat.color = color;
                    }
                }
            }
        }

        /// <summary>
        /// Gets the placement kind
        /// </summary>
        public PlacementKind GetKind()
        {
            return _kind;
        }

        /// <summary>
        /// Sets the placement kind
        /// </summary>
        public void SetKind(PlacementKind kind)
        {
            _kind = kind;
        }

        /// <summary>
        /// Gets the color ID
        /// </summary>
        public int GetColorId()
        {
            return _colorId;
        }

        /// <summary>
        /// Sets the color ID
        /// </summary>
        public void SetColorId(int colorId)
        {
            _colorId = colorId;
        }

        #endregion
    }
}

