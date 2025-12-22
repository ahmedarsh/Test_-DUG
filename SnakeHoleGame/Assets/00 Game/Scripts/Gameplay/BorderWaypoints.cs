using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Manages border waypoint positions for arrow routing
    /// </summary>
    public class BorderWaypoints : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private Transform _leftBorder;
        [SerializeField] private Transform _rightBorder;
        [SerializeField] private Transform _topBorder;
        [SerializeField] private Transform _bottomBorder;

        #endregion

        #region Public properties

        public Transform LeftBorder => _leftBorder;
        public Transform RightBorder => _rightBorder;
        public Transform TopBorder => _topBorder;
        public Transform BottomBorder => _bottomBorder;

        #endregion

        #region Unity messages

        private void Awake()
        {
            ValidateBorders();
        }

        #endregion

        #region Private methods

        private void ValidateBorders()
        {
            if (_leftBorder == null)
                Debug.LogWarning("BorderWaypoints: LeftBorder is not assigned!");
            if (_rightBorder == null)
                Debug.LogWarning("BorderWaypoints: RightBorder is not assigned!");
            if (_topBorder == null)
                Debug.LogWarning("BorderWaypoints: TopBorder is not assigned!");
            if (_bottomBorder == null)
                Debug.LogWarning("BorderWaypoints: BottomBorder is not assigned!");
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Gets the world position of a border, or returns a default position if not assigned
        /// </summary>
        public Vector3 GetBorderPosition(Transform border)
        {
            if (border != null)
                return border.position;
            return Vector3.zero;
        }

        #endregion
    }
}
