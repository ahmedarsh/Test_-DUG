using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SnakeHole
{
    /// <summary>
    /// Slider that animates reward multiplier (2x, 3x, 5x, 3x, 2x) using sine wave
    /// Player can stop it to get the multiplier at that moment
    /// </summary>
    public class RewardMultiplierSlider : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private Slider _slider = null;
        [SerializeField] private TMP_Text _rewardText = null;
        [Range(1f, 10f)]
        [SerializeField] private float _speed = 5f;
        [SerializeField] private int _baseReward = 100;

        #endregion

        #region Private properties

        private bool _canMove = false;
        private int _index = 0;
        private int[] _multipliers = { 2, 3, 5, 3, 2 };
        private float _sinValue = 0f;
        private float _normalizedValue = 0f;

        #endregion

        #region Public methods

        /// <summary>
        /// Initializes the slider with base reward
        /// </summary>
        public void Init(int baseReward)
        {
            _baseReward = baseReward;
            _canMove = true;
        }

        /// <summary>
        /// Stops the slider and returns the final reward amount
        /// </summary>
        public int GetFinalReward()
        {
            _canMove = false;
            return _baseReward * _multipliers[_index];
        }

        /// <summary>
        /// Sets the slider active state
        /// </summary>
        public void SetActive(bool value)
        {
            gameObject.SetActive(value);
        }

        #endregion

        #region Unity messages

        private void Update()
        {
            if (_canMove)
            {
                _sinValue = Mathf.Sin(Time.time * _speed);
                _normalizedValue = (_sinValue + 1f) / 2f;
                _slider.value = _normalizedValue;
                _index = Mathf.RoundToInt(_normalizedValue * (_multipliers.Length - 1));
                _rewardText.text = $"{_baseReward * _multipliers[_index]}";
            }
        }

        #endregion
    }
}
