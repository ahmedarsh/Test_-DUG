using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using TMPro;
using UnityEngine;
using Utilities;

namespace SnakeHole
{
    /// <summary>
    /// Animates coins flying from a start position to a target UI element
    /// Uses object pooling for performance
    /// </summary>
    public class CurrencyAnimator : MonoBehaviour
    {
        #region Serialize properties

        [SerializeField] private GameObject _coinPrefab = null;

        #endregion

        #region Private properties

        private readonly Queue<GameObject> _coinsQueue = new Queue<GameObject>();

        #endregion

        #region Public methods

        /// <summary>
        /// Initializes the coin pool
        /// </summary>
        public void Init()
        {
            MakePool();
        }

        /// <summary>
        /// Animates coins flying from start position to target
        /// </summary>
        /// <param name="amount">Total coin amount to animate</param>
        /// <param name="startPos">World position where coins start</param>
        /// <param name="target">Target RectTransform (coin bar)</param>
        /// <param name="amountText">Text to update with animated amount</param>
        /// <param name="onComplete">Callback when animation completes</param>
        public void Animate(int amount, Vector3 startPos, RectTransform target, TMP_Text amountText, Action onComplete)
        {
            StartCoroutine(AnimateCoinsCoroutine(amount, startPos, target, amountText, onComplete));
        }

        #endregion

        #region Private methods

        private void MakePool()
        {
            if (_coinsQueue.Count > 0)
                return;

            for (int i = 0; i < 30; i++)
            {
                GameObject coin = Instantiate(_coinPrefab, transform);
                coin.SetActive(false);
                _coinsQueue.Enqueue(coin);
            }
        }

        private IEnumerator AnimateCoinsCoroutine(int amount, Vector3 startPos, RectTransform target, TMP_Text amountText, Action onComplete)
        {
            var currentAmount = SaveData.Instance.Coins;
            int loopValue = 10;

            if (amount % 5 != 0)
                loopValue++;

            for (int i = 0; i < loopValue; i++)
            {
                int n = i;
                GameObject coin = _coinsQueue.Dequeue();

                coin.SetActive(true);
                coin.transform.position = startPos;
                coin.transform.localScale = Vector3.zero;
                coin.transform.DOScale(new Vector3(0.9f, 0.9f, 0.9f), 0.05f);

                float randomScale = UnityEngine.Random.Range(1f, 1.1f);
                coin.transform.DOScale(new Vector3(randomScale, randomScale, randomScale), 0.5f).SetDelay(0.1f);

                Vector3 midPoint = (startPos + target.position) * 0.5f;
                midPoint = new Vector3(midPoint.x + (-150) + UnityEngine.Random.Range(-10f, 10f), midPoint.y, midPoint.z);

                Vector3[] path = { startPos, midPoint, target.position + Vector3.left * 100f };

                coin.transform.DOPath(path, 0.5f, PathType.CatmullRom).OnComplete(() =>
                {
                    target.DOPunchPosition(new Vector3(0, 5, 0), 0.05f, 5);
                    currentAmount += new Money(amount / loopValue);
                    if (amountText != null)
                    {
                        amountText.text = currentAmount.ConvertToString();
                    }

                    if (n == loopValue - 1)
                    {
                        if (amountText != null)
                        {
                            amountText.text = (SaveData.Instance.Coins + new Money(amount)).ConvertToString();
                        }
                        onComplete?.Invoke();
                    }

                    _coinsQueue.Enqueue(coin);
                    coin.SetActive(false);
                });

                yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(0.1f, 0.15f));
            }
        }

      
        #endregion
    }
}
