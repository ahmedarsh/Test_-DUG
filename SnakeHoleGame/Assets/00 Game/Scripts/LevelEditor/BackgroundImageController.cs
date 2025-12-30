using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Manages background image spawning and lifecycle
    /// Ensures only one background image exists at a time
    /// </summary>
    public class BackgroundImageController : MonoBehaviour
    {
        [SerializeField] private Transform _backgroundRoot;

        private GameObject _currentBackground;
        private int _currentBackgroundIndex = -1;

        /// <summary>
        /// Current background image index (-1 if none)
        /// </summary>
        public int CurrentBackgroundIndex => _currentBackgroundIndex;

        private void Awake()
        {
            // Create background root if not assigned
            if (_backgroundRoot == null)
            {
                GameObject root = new GameObject("BackgroundRoot");
                _backgroundRoot = root.transform;
            }
        }

        /// <summary>
        /// Sets the background image from a prefab
        /// </summary>
        public void SetBackground(GameObject prefab, int index)
        {
            if (prefab == null)
            {
                Debug.LogWarning("[BackgroundImageController] SetBackground: prefab is null");
                return;
            }

            ClearBackground();

            _currentBackground = Instantiate(prefab, _backgroundRoot);
            _currentBackgroundIndex = index;

            Debug.Log($"[BackgroundImageController] Set background image {index}");
        }

        /// <summary>
        /// Clears the current background image
        /// </summary>
        public void ClearBackground()
        {
            if (_currentBackground != null)
            {
                Destroy(_currentBackground);
            }

            _currentBackground = null;
            _currentBackgroundIndex = -1;
        }

        /// <summary>
        /// Loads a background image (alias for SetBackground for clarity)
        /// </summary>
        public void LoadBackground(GameObject prefab, int index)
        {
            SetBackground(prefab, index);
        }
    }
}

