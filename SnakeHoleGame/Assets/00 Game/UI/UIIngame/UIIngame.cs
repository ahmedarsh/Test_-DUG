using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeHole
{
    public class UIIngame : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _textLevel;

        [SerializeField] private Button _buttonRestart;

        [SerializeField] private Button _settingButton;

      //  [SerializeField] private Button _buttonHint;

        //[SerializeField] private GameObject _heartIconPrefab;

        //[SerializeField] private Transform _heartContainer;


        [SerializeField] private GameFlowManager _flowManager;

        private int _maxLives = 3;
        
        void Start()
        {
            // Auto-find GameFlowManager if not assigned
            if (_flowManager == null)
                _flowManager = FindObjectOfType<GameFlowManager>();

            // Subscribe to level start event
            GameEvents.OnLevelStart += OnLevelStart;

            // Wire retry button to GameFlowManager
            _buttonRestart.onClick.AddListener(() =>
            {
                // Play button sound
                if (SoundManager.Instance != null)
                {
                    SoundManager.Instance.Play(SoundName.Button);
                }

                if (_flowManager != null)
                {
                    _flowManager.RetryLevel();
                }
            });

            _settingButton.onClick.AddListener(() =>
            {
                // Play button sound
                if (SoundManager.Instance != null)
                {
                    SoundManager.Instance.Play(SoundName.Button);
                }

                // Home button - can open settings or exit
                if (_flowManager != null)
                {
                    _flowManager.OpenSettings();
                }
            });
        }

        private void OnDisable()
        {
            GameEvents.OnLevelStart -= OnLevelStart;
        }

        private void OnLevelStart(int displayLevel, int levelFileId, bool isInfinite)
        {
            _textLevel.text = $"Level {displayLevel}";
          
        }
    }
}
