using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Renders a 3D snake using instanced prefabs for head, body, and tail segments
    /// Positions and orients segments based on SnakeRope node positions
    /// </summary>
    public class SnakeMeshRenderer : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private SnakeRope _snakeRope;
        [SerializeField] private GameObject _headPrefab;
        [SerializeField] private GameObject _bodyPrefab;
        [SerializeField] private GameObject _tailPrefab;
        [SerializeField] private Material _snakeMaterial;
        [SerializeField] private Color _snakeColor = Color.white;
        
        [Header("Runtime Spawning (Optional)")]
        [Tooltip("If false, does not create segments and does not modify materials/colors. Use when segments are spawned by builder.")]
        [SerializeField] private bool _enableRuntimeSpawning = false;

        #endregion

        #region Private properties

        private List<GameObject> _bodySegments = new List<GameObject>();
        private GameObject _headInstance;
        private GameObject _tailInstance;
        private bool _initialized = false;

        #endregion

        #region Unity messages

        private void Start()
        {
            if (!_enableRuntimeSpawning)
            {
                // Disabled - segments are spawned by builder
                return;
            }

            if (_snakeRope == null)
            {
                _snakeRope = GetComponent<SnakeRope>();
            }

            if (_snakeRope == null)
            {
                Debug.LogError("SnakeMeshRenderer: SnakeRope component not found!");
                return;
            }

            InitializeRenderer();
        }

        private void LateUpdate()
        {
            if (!_enableRuntimeSpawning)
            {
                // Disabled - segments are spawned by builder
                return;
            }

            // Check if rope just initialized (after Start)
            if (!_initialized && _snakeRope != null && _snakeRope.IsInitialized)
            {
                InitializeRenderer();
            }

            if (!_initialized || _snakeRope == null || !_snakeRope.IsInitialized)
                return;

            UpdateSegments();
        }

        private void OnDestroy()
        {
            CleanupSegments();
        }

        #endregion

        #region Private methods

        private void InitializeRenderer()
        {
            if (_snakeRope == null || !_snakeRope.IsInitialized)
            {
                // Wait for rope to initialize
                return;
            }

            int nodeCount = _snakeRope.NodeCount;

            if (nodeCount < 2)
            {
                Debug.LogError("SnakeMeshRenderer: Need at least 2 nodes for head and tail!");
                return;
            }

            // Clean up any existing segments
            CleanupSegments();

            // Create head (at node 0)
            if (_headPrefab != null)
            {
                _headInstance = Instantiate(_headPrefab, transform);
                _headInstance.name = "SnakeHead";
                ApplyColor(_headInstance, _snakeColor);
            }

            // Create body segments (nodes 1 to nodeCount-2)
            int bodyNodeCount = nodeCount - 2;
            for (int i = 0; i < bodyNodeCount; i++)
            {
                if (_bodyPrefab != null)
                {
                    GameObject bodySegment = Instantiate(_bodyPrefab, transform);
                    bodySegment.name = $"SnakeBody_{i}";
                    _bodySegments.Add(bodySegment);
                    ApplyColor(bodySegment, _snakeColor);
                }
            }

            // Create tail (at last node)
            if (_tailPrefab != null)
            {
                _tailInstance = Instantiate(_tailPrefab, transform);
                _tailInstance.name = "SnakeTail";
                ApplyColor(_tailInstance, _snakeColor);
            }

            _initialized = true;
        }

        private void UpdateSegments()
        {
            if (!_initialized || _snakeRope == null)
                return;

            int nodeCount = _snakeRope.NodeCount;

            // Update head (node 0)
            if (_headInstance != null)
            {
                Vector3 headPos = _snakeRope.GetNodePosition(0);
                Vector3 headDir = _snakeRope.GetNodeDirection(0);
                _headInstance.transform.position = headPos;
                if (headDir.sqrMagnitude > 0.0001f)
                {
                    _headInstance.transform.rotation = Quaternion.LookRotation(Vector3.forward, headDir);
                }
            }

            // Update body segments (nodes 1 to nodeCount-2)
            for (int i = 0; i < _bodySegments.Count && i < nodeCount - 2; i++)
            {
                int nodeIndex = i + 1; // Body starts at node 1
                GameObject segment = _bodySegments[i];
                if (segment != null)
                {
                    Vector3 pos = _snakeRope.GetNodePosition(nodeIndex);
                    Vector3 dir = _snakeRope.GetNodeDirection(nodeIndex);
                    segment.transform.position = pos;
                    if (dir.sqrMagnitude > 0.0001f)
                    {
                        segment.transform.rotation = Quaternion.LookRotation(Vector3.forward, dir);
                    }
                }
            }

            // Update tail (last node)
            if (_tailInstance != null)
            {
                int tailIndex = nodeCount - 1;
                Vector3 tailPos = _snakeRope.GetNodePosition(tailIndex);
                Vector3 tailDir = _snakeRope.GetNodeDirection(tailIndex - 1); // Use direction from second-to-last node
                _tailInstance.transform.position = tailPos;
                if (tailDir.sqrMagnitude > 0.0001f)
                {
                    _tailInstance.transform.rotation = Quaternion.LookRotation(Vector3.forward, tailDir);
                }
            }
        }

        private void ApplyColor(GameObject obj, Color color)
        {
            if (obj == null)
                return;

            // Use MaterialPropertyBlock to avoid material instancing and color override issues
            Renderer[] renderers = obj.GetComponentsInChildren<Renderer>();
            MaterialPropertyBlock mpb = new MaterialPropertyBlock();

            foreach (Renderer renderer in renderers)
            {
                if (renderer != null)
                {
                    renderer.GetPropertyBlock(mpb);
                    mpb.SetColor("_Color", color);
                    mpb.SetColor("_BaseColor", color); // For URP/HDRP
                    renderer.SetPropertyBlock(mpb);
                }
            }
        }

        private void CleanupSegments()
        {
            if (_headInstance != null)
            {
                Destroy(_headInstance);
                _headInstance = null;
            }

            foreach (GameObject segment in _bodySegments)
            {
                if (segment != null)
                {
                    Destroy(segment);
                }
            }
            _bodySegments.Clear();

            if (_tailInstance != null)
            {
                Destroy(_tailInstance);
                _tailInstance = null;
            }
        }

        #endregion

        #region Public methods

        /// <summary>
        /// Sets the color of the snake
        /// </summary>
        public void SetColor(Color color)
        {
            _snakeColor = color;

            if (_headInstance != null)
                ApplyColor(_headInstance, color);

            foreach (GameObject segment in _bodySegments)
            {
                if (segment != null)
                    ApplyColor(segment, color);
            }

            if (_tailInstance != null)
                ApplyColor(_tailInstance, color);
        }

        /// <summary>
        /// Reinitializes the renderer (call after rope node count changes)
        /// </summary>
        public void Reinitialize()
        {
            _initialized = false;
            InitializeRenderer();
        }

        /// <summary>
        /// Forces a rebuild of the renderer (cleans up and reinitializes)
        /// Only works if rope is initialized
        /// </summary>
        public void ForceRebuild()
        {
            if (_snakeRope == null || !_snakeRope.IsInitialized)
            {
                Debug.LogWarning("SnakeMeshRenderer.ForceRebuild: Rope not initialized yet!");
                return;
            }

            CleanupSegments();
            InitializeRenderer();
        }

        #endregion
    }
}

