using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace SnakeHole
{
        /// <summary>
        /// Represents a single hole that can accept a snake of matching color
        /// </summary>
    public class Hole : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private float _enterAnimationDuration = 0.5f;

        [SerializeField] private float _enterScaleAmount = 1.2f;

        [SerializeField] private float _enterRotationAmount = 360f;

        [Header("Visual Effects")]
        [SerializeField] private GameObject _particlePrefab; // Juice splash particle effect
        [SerializeField] private Animator _animator; // Animation component for entry animation
        [SerializeField] private string _entryAnimationTrigger = "Enter"; // Animation trigger name

        [Header("Entry Path Points")]
        [SerializeField] private float _entryPointAboveOffset = 0.5f; // Y offset above hole for entry jump
        [SerializeField] private float _entryPointBelowOffset = -0.5f; // Y offset below hole for entry dive
        
        [SerializeField]  private List<ParticleSystem> _holeParticles=new List<ParticleSystem>();
     
        [SerializeField] private AudioSource snakeEnterSound;
        #endregion

        #region Private properties

        private Vector3 _originalScale; 
        private SnakeColorLibrary library;
        private Quaternion _originalRotation;

       

        #endregion

        #region Public properties

        /// <summary>
        /// The color index this hole accepts (maps to ColorType)
        /// This is the single source of truth for hole color
        /// </summary>
        public int ColorIndex { get; set; }
        
        [System.Obsolete("Use ColorIndex instead")]
        public int ColorId => ColorIndex;

        /// <summary>
        /// The ColorType derived from ColorIndex (for debugging/inspection)
        /// Uses SnakeColorLibrary if available, otherwise casts ColorIndex to ColorType
        /// </summary>
        public ColorType ColorType
        {
            get
            {
                // Try to get ColorType from library if available
              //  var library = FindObjectOfType<SnakeColorLibrary>();
                if (library != null && ColorIndex >= 0)
                {
                    try
                    {
                        return library.GetColorTypeByIndex(ColorIndex);
                    }
                    catch
                    {
                        // Fallback to direct cast
                    }
                }
                // Fallback: direct cast (assumes ColorIndex matches ColorType enum values)
                return (ColorType)ColorIndex;
            }
        }

        /// <summary>
        /// The column index this hole belongs to (0, 1, or 2)
        /// </summary>
        public int ColumnIndex { get; private set; }

        /// <summary>
        /// The row index within the column (0 is top row)
        /// </summary>
        public int RowIndex { get; set; }

        /// <summary>
        /// Whether this hole is currently reserved for entry
        /// </summary>
        public bool IsReserved { get; private set; }

        /// <summary>
        /// Gets the entry point above the hole (for jump effect)
        /// </summary>
       
        // public Vector3 EntryPointAbove => transform.position + Vector3.up * _entryPointAboveOffset;
        public Vector3 EntryPointAbove => HolePosInFirstRow().position + Vector3.up * _entryPointAboveOffset;
        /// <summary>
        /// Gets the entry point below the hole (for dive effect)
        /// </summary>
        public Vector3 EntryPointBelow => transform.position + Vector3.up * _entryPointBelowOffset;

        #endregion

        #region Unity messages

        private void Awake()
        {
            _originalScale = transform.localScale;
            _originalRotation = transform.rotation;
        }

        #endregion

        #region Public methods
        
        public Transform HolePosInFirstRow()
        {
            return GameManager.Instance.HolesManager.HolesRefPosRow1[ColumnIndex];
        }
        
        /// <summary>
        /// Initializes the hole with color index, column, and row indices
        /// </summary>
        public void Initialize(int colorIndex, int columnIndex, int rowIndex, SnakeColorLibrary library = null)
        {
            ColorIndex = colorIndex;
            ColumnIndex = columnIndex;
            RowIndex = rowIndex;
            IsReserved = false;
            this.library=library;

            foreach (var ps in _holeParticles)
            {
                var main = ps.main;
                main.startColor = library.GetUnityColor(colorIndex);
                
                ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
                if (psr != null && psr.material != null)
                {
                    // Try URP property first, then fallback to Built-in
                    if (psr.material.HasProperty("_BaseColor"))
                        psr.material.SetColor("_BaseColor", library.GetUnityColor(colorIndex));
                    else if (psr.material.HasProperty("_Color"))
                        psr.material.SetColor("_Color", library.GetUnityColor(colorIndex));
                }
            }
        }

        [System.Obsolete("Use Initialize with colorIndex instead")]
        public void Initialize(int colorId, int columnIndex, int rowIndex, bool legacy)
        {
            Initialize(colorId, columnIndex, rowIndex);
        }

        /// <summary>
        /// Reserves this hole to prevent double-entry
        /// </summary>
        public void Reserve()
        {
            IsReserved = true;
        }

        /// <summary>
        /// Releases reservation on this hole (for cancellation scenarios)
        /// </summary>
        public void UnReserve()
        {
            IsReserved = false;
        }

        /// <summary>
        /// Starts the entry effects (particles and animation) when snake reaches EntryPointAbove
        /// This is called before the snake fully enters the hole
        /// </summary>
        public void StartEntryEffects()
        {
          //  Debug.Log($"[Hole] StartEntryEffects: Starting entry effects for snake {snakeEntity?.name ?? "null"} on hole {gameObject.name}");
            
            /*if (snakeEntity == null)
            {
                Debug.LogWarning("[Hole] StartEntryEffects: snakeEntity is null!");
                return;
            }*/

            // Activate particle effect (juice splash)
         
            snakeEnterSound.Play();
            
            if (_particlePrefab != null)
            {
                Debug.Log($"[Hole] StartEntryEffects: Activating particle prefab {_particlePrefab.name}");
                _particlePrefab.SetActive(true);
                
                // Destroy after duration
                Destroy(_particlePrefab, 2f);
            }
            else
            {
                Debug.LogWarning($"[Hole] StartEntryEffects: Particle prefab is null on hole {gameObject.name}!");
            }

            // Play animation component if available
            if (_animator != null && !string.IsNullOrEmpty(_entryAnimationTrigger))
            {
                Debug.Log($"[Hole] StartEntryEffects: Triggering animation {_entryAnimationTrigger}");
                _animator.SetTrigger(_entryAnimationTrigger);
            }
            else
            {
                Debug.LogWarning($"[Hole] StartEntryEffects: Animator is null or trigger is empty on hole {gameObject.name}! animator={_animator}, trigger='{_entryAnimationTrigger}'");
            }
        }

        /// <summary>
        /// Makes a SnakeEntity enter this hole with animation, then calls onComplete
        /// Waits for all body parts to enter before completing
        /// </summary>
        public void EnterHole(SnakeEntity snakeEntity, Action onComplete)
        {
            Debug.Log($"[Hole] EnterHole: Called with snakeEntity={snakeEntity}, hole={gameObject.name}");
            
            if (snakeEntity == null)
            {
                Debug.LogWarning("[Hole] EnterHole: snakeEntity is null!");
                onComplete?.Invoke();
                return;
            }
            StartCoroutine(SpinAndShrinkHole(snakeEntity.gameObject, onComplete));

            // Start entry process - snake will burrow in
            // Note: Entry effects (particles/animation) should already be playing from StartEntryEffects
         //   StartCoroutine(EnterHoleSnakeCoroutine(snakeEntity, onComplete));
        }

        /// <summary>
        /// Coroutine to handle SnakeEntity entry - waits for all segments to enter
        /// 
        /// CRITICAL: During entry animation, snake moves through EntryPointAbove (jump up) and EntryPointBelow (dive down)
        /// This creates the satisfying jump-and-dive effect as the snake enters the hole
        /// 
        /// WHY WE DON'T USE controller.IsMoving FOR COMPLETION GATING:
        /// - controller.IsMoving can become false if movement is interrupted or callback is overwritten
        /// - If another system calls MoveSnakeAlongPath on the same snake, IsMoving may be true but the callback is lost
        /// - We use a callback flag (finishedEntry) to ensure the entry path actually completed
        /// - This makes the entry animation deterministic and robust against cancellation
        /// </summary>
        private System.Collections.IEnumerator EnterHoleSnakeCoroutine(SnakeEntity snakeEntity, Action onComplete)
        {
            Debug.Log($"[Hole] EnterHoleSnakeCoroutine: Starting entry for snake {snakeEntity.name}");
            
            SnakeController controller = snakeEntity.GetComponent<SnakeController>();
            if (controller == null)
            {
                Debug.LogWarning($"[Hole] EnterHoleSnakeCoroutine: No SnakeController found for {snakeEntity.name}");
                StartCoroutine(SpinAndShrinkHole(snakeEntity.gameObject, onComplete));
                yield break;
            }

            Transform headTransform = snakeEntity.HeadTransform;
            if (headTransform == null)
            {
                Debug.LogWarning($"[Hole] EnterHoleSnakeCoroutine: No HeadTransform found for {snakeEntity.name}");
                StartCoroutine(SpinAndShrinkHole(snakeEntity.gameObject, onComplete));
                yield break;
            }

            // Get current head position
            Vector3 currentHeadPos = headTransform.position;
            Vector3 entryPointAbove = EntryPointAbove;
            Vector3 entryPointBelow = EntryPointBelow;

            // CRITICAL: Build a single entry path: currentHeadPos -> EntryPointAbove -> EntryPointBelow
            // This ensures the snake always moves through both entry points during entry animation
            List<Vector3> entryPath = new List<Vector3> { currentHeadPos, entryPointAbove, entryPointBelow };
            
            Debug.Log($"[Hole] Moving snake through EntryPointAbove and EntryPointBelow during entry animation. Path: {entryPath.Count} points");

            // Callback flag to track completion - DO NOT use controller.IsMoving
            // WHY: controller.IsMoving can become false if movement is interrupted or callback is overwritten
            // If another system calls MoveSnakeAlongPath on the same snake, IsMoving may be true but the callback is lost
            // We use a callback flag (finishedEntry) to ensure the entry path actually completed
            // This makes the entry animation deterministic and robust against cancellation
            bool finishedEntry = false;
            
            // Trigger entry effects immediately when starting entry animation
           // StartEntryEffects(snakeEntity);
            
            // Move snake along entry path
            controller.MoveSnakeAlongPath(entryPath, () =>
            {
                finishedEntry = true;
                Debug.Log($"[Hole] Entry path completed for snake {snakeEntity.name}. Snake has moved through EntryPointAbove and EntryPointBelow.");
            });

            // CRITICAL: Wait ONLY for finishedEntry callback flag - do NOT use controller.IsMoving
            // This ensures we wait for the actual callback, not just movement state
            float timeout = 3.0f; // Maximum wait time (2-3 seconds as requested)
            float elapsed = 0f;
            
            while (!finishedEntry && elapsed < timeout)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            // Defensive check: If callback didn't fire, log error and handle safely
            if (!finishedEntry)
            {
                Debug.LogError($"[Hole] TIMEOUT: Entry path did not complete for snake {snakeEntity.name} (ColorIndex: {ColorIndex}) within {timeout} seconds. " +
                              $"This may indicate a movement overwrite or callback issue. Snake may be stuck at hole position.");
                // Do NOT proceed to shrink/deactivate - entry failed
                // Let the system handle this error case
                onComplete?.Invoke(); // Still invoke callback to unblock coordinator
                yield break;
            }

            // Additional wait to ensure all segments are visually at hole
            yield return new WaitForSeconds(0.2f);

            // Snake fully entered - now spin and shrink hole
            StartCoroutine(SpinAndShrinkHole(snakeEntity.gameObject, onComplete));
        }

        private void OnTriggerEnter(Collider other)
        {
            if(other.gameObject.tag=="Head")
                StartEntryEffects();
            if (other.gameObject.tag == "Tail")
                _animator.enabled = false;
            //StartCoroutine(SpinAndShrinkHole(other.gameObject.transform.parent.gameObject, onComplete));

        }

        /// <summary>
        /// Spins the hole while shrinking, then deactivates snake and hole
        /// </summary>
        private System.Collections.IEnumerator SpinAndShrinkHole(GameObject snakeObject, Action onComplete)
        {
            // Create spin and shrink sequence
            Sequence shrinkSequence = DOTween.Sequence();
            
            // Scale up slightly while rotating
            shrinkSequence.Append(transform.DOScale(_originalScale * _enterScaleAmount, _enterAnimationDuration * 0.4f)
                .SetEase(Ease.OutQuad));
            
            shrinkSequence.Join(transform.DORotate(
                _originalRotation.eulerAngles + Vector3.forward * _enterRotationAmount,
                _enterAnimationDuration * 0.4f,
                RotateMode.FastBeyond360)
                .SetEase(Ease.OutQuad));
            
            // Then shrink to zero
            shrinkSequence.Append(transform.DOScale(Vector3.zero, _enterAnimationDuration * 0.3f)
                .SetEase(Ease.InQuad));
            
            shrinkSequence.OnComplete(() =>
            {
                // Deactivate snake and hole
                if (snakeObject != null)
                {
                    snakeObject.SetActive(false);
                }
                gameObject.SetActive(false);
                onComplete?.Invoke();
            });

            yield return shrinkSequence.WaitForCompletion();
        }

        #endregion
    }
}

