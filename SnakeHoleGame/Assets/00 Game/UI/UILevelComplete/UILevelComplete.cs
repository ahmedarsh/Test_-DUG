using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Utilities;

namespace SnakeHole
{
    /// <summary>
    /// Level complete popup with reward multiplier slider and currency animation
    /// Based on FitSort LevelCompleteUI reference
    /// </summary>
    public class UILevelComplete : UIBasePanel
    {
        #region Serialize properties

        [Header("Level Info")]
        [SerializeField] private TextMeshProUGUI _textLevel = null;

        [Header("Reward UI")]
        [SerializeField] private RectTransform _coinBar = null;
        [SerializeField] private TMP_Text _coinsText = null;
        [SerializeField] private RectTransform _coinIcon = null;
        [SerializeField] private RewardMultiplierSlider _rewardSlider = null;
        [SerializeField] private TMP_Text _baseRewardText = null;

        [Header("Buttons")]
        [SerializeField] private Button _continueButton = null;
        [SerializeField] private Button _rewardVideoButton = null;

        [Header("Animation")]
        [SerializeField] private RectTransform _wellDone = null;
        [SerializeField] private RectTransform _trophy = null;
      
        [SerializeField] private RectTransform _bottom = null;

        [Header("References")]
        [SerializeField] private GameFlowManager _flowManager = null;
        [SerializeField] private AdsFlowController _adsController = null;
        [SerializeField] private CurrencyAnimator _currencyAnimator = null;

        #endregion

        #region Private properties

        private int _baseReward = 100; // Base reward per level
        private bool _buttonsInteractable = true;

        #endregion

        #region Unity messages

        private void Awake()
        {
            // Auto-find references if not assigned
            if (_flowManager == null)
                _flowManager = FindObjectOfType<GameFlowManager>();

            if (_adsController == null)
                _adsController = FindObjectOfType<AdsFlowController>();

            if (_currencyAnimator == null)
                _currencyAnimator = FindObjectOfType<CurrencyAnimator>();

            // Initialize currency animator
            if (_currencyAnimator != null)
            {
                _currencyAnimator.Init();
            }
        }

        private void OnEnable()
        {
            // Subscribe to level complete event
            GameEvents.OnLevelComplete += OnLevelComplete;
        }

        private void OnDisable()
        {
            GameEvents.OnLevelComplete -= OnLevelComplete;
        }

        private void Start()
        {
            Init();
        }

        #endregion

        #region Public methods

        public void Init()
        {
            //gameObject.SetActive(false);

            // Wire buttons
            _continueButton.onClick.RemoveAllListeners();
            _continueButton.onClick.AddListener(() => Continue(_baseReward));

            _rewardVideoButton.onClick.RemoveAllListeners();
            _rewardVideoButton.onClick.AddListener(WatchRewardedVideo);

            // Set initial state
            _continueButton.interactable = true;
            _rewardVideoButton.interactable = true;

            // Show slider and reward button only after level 1
            if (_rewardSlider != null)
            {
                _rewardSlider.SetActive(SaveData.Instance.DisplayLevelNumber > 1);
            }
            if (_rewardVideoButton != null)
            {
                _rewardVideoButton.gameObject.SetActive(SaveData.Instance.DisplayLevelNumber > 1);
            }
        }

        #endregion

        #region Event handlers

        private void OnLevelComplete(int displayLevel, int levelFileId, bool isInfinite)
        {
            LevelComplete();
        }

        #endregion

        #region Private methods

        private void LevelComplete()
        {
            // Play level complete sound
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.Play(SoundName.LevelComplete);
            }

            ButtonInteractable(true);
            _coinsText.text = SaveData.Instance.Coins.ConvertToString();
            _baseRewardText.text = _baseReward.ToString();

            // Reset animation positions
            // if (_wellDone != null)
            // {
            //     _wellDone.anchoredPosition = new Vector2(0f, Mathf.Abs(_wellDone.anchoredPosition.y));
            // }
           
            if (_trophy != null)
            {
                _trophy.localScale = Vector3.zero;
            }
            if (_bottom != null)
            {
               // _bottom.anchoredPosition = new Vector2(0f, -Mathf.Abs(_bottom.anchoredPosition.y));
                _bottom.gameObject.SetActive(false);
            }

            // Initialize reward slider
            if (_rewardSlider != null)
            {
                _rewardSlider.Init(_baseReward);
            }

            // Use UIBasePanel Show method
            Show(true, null);

            // Animate entrance (additional animations)
            if (_wellDone != null)
            {
                if (_trophy != null)
                {
                    _trophy.DOScale(Vector3.one, 0.5f).SetEase(Ease.OutBack);
                }
                if (_bottom != null)
                {
                    _bottom.gameObject.SetActive(true);
                    // _bottom.DOAnchorPosY(Mathf.Abs(_bottom.anchoredPosition.y), 0.5f)
                    //     .SetEase(Ease.OutBack)
                    //     .OnComplete(() =>
                    //     {
                    //         print("Level Complete: Reward multiplier slider and buttons are now visible.");
                    //     });
                }
                
            }
        }

        private void Continue(int reward)
        {
            // Play button sound
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.Play(SoundName.Button);
            }

            // Show interstitial ad
            _adsController?.ShowInterstitialContinue(() =>
            {
                ButtonInteractable(false);
                int finalReward = _rewardSlider != null ? _rewardSlider.GetFinalReward() : reward;
                GiveReward(finalReward, _coinIcon.position, () =>
                {
                    _flowManager?.ContinueNextLevel();
                });
            });
        }

        private void WatchRewardedVideo()
        {
            // Play button sound
            if (SoundManager.Instance != null)
            {
                SoundManager.Instance.Play(SoundName.Button);
            }

            ButtonInteractable(false);
            int reward = _rewardSlider != null ? _rewardSlider.GetFinalReward() : _baseReward;

            // Show rewarded ad for multiplier reward (different placement than storage unlock)
            // TODO: Create a separate method in AdsFlowController for multiplier reward
            // For now, using storage unlock method but with different placement logic
            _adsController?.ShowRewardedStorageUnlock(
                onReward: () =>
                {
                    // Reward received - give multiplied reward
                    GiveReward(reward, _rewardVideoButton.transform.position, () =>
                    {
                        _flowManager?.ContinueNextLevel();
                    });
                },
                onClosedOrFail: () =>
                {
                    // Ad failed or closed - give base reward
                    ButtonInteractable(true);
                    GiveReward(_baseReward, _coinIcon.position, () =>
                    {
                        _flowManager?.ContinueNextLevel();
                    });
                }
            );
        }

        private void GiveReward(int amount, Vector3 startPos, Action callback)
        {
            // Play coin collect sound
            // AudioManager.Instance?.PlaySFX(SFX.CoinCollect);

            if (_currencyAnimator != null && _coinBar != null)
            {
                _currencyAnimator.Animate(amount, startPos, _coinBar, _coinsText, () =>
                {
                    // Update SaveData
                    SaveData.Instance.Coins += new Money(amount);
                    SaveSystem.SaveProgress();
                    GameEvents.InvokeCoinsChanged();

                    // Animate exit
                    if (_trophy != null)
                    {
                        _trophy.DOScale(Vector3.zero, 0.5f).SetEase(Ease.OutBack);
                    }
                    // if (_wellDone != null)
                    // {
                    //     _wellDone.DOAnchorPosY(-_wellDone.anchoredPosition.y, 0.5f).SetEase(Ease.OutBack);
                    // }
                    /*if (_bottom != null)
                    {
                        gameObject.SetActive(false);
                        callback?.Invoke();
                        // _bottom.DOAnchorPosY(-_bottom.anchoredPosition.y, 0.5f)
                        //     .SetEase(Ease.OutBack)
                        //     .OnComplete(() =>
                        //     {
                        //         
                        //     });
                    }
                    else
                    {*/
                        gameObject.SetActive(false);
                        callback?.Invoke();
                    /*}*/
                });
            }
            else
            {
                // Fallback: just add coins without animation
                SaveData.Instance.Coins += new Money(amount);
                SaveSystem.SaveProgress();
                GameEvents.InvokeCoinsChanged();
                gameObject.SetActive(false);
                callback?.Invoke();
            }
        }

        private void ButtonInteractable(bool toggle)
        {
            _buttonsInteractable = toggle;
            if (_continueButton != null)
            {
                _continueButton.interactable = toggle;
            }
            if (_rewardVideoButton != null)
            {
                _rewardVideoButton.interactable = toggle;
            }
        }

        private string FormatCurrency(int amount)
        {
            if (amount >= 1000000)
                return $"{amount / 1000000f:F1}M";
            if (amount >= 1000)
                return $"{amount / 1000f:F1}K";
            return amount.ToString();
        }

        #endregion
    }
}
