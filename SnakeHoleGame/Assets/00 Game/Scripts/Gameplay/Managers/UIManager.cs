using System;
using System.Collections;
using UnityEngine;


namespace SnakeHole
{
    public class UIManager : MonoBehaviour
    {
        #region Assets

       // [SerializeField] private AssetReference _uiLevelCompleteAsset;

       // [SerializeField] private AssetReference _uiGameOverAsset;

        #endregion

        #region UI

        private UILevelComplete _uiLevelComplete = null;

        private UIGameOver _uiGameOver = null;


        #endregion

        #region Unity messages
        private void OnEnable()
        {
            // Subscribe to new GameEvents
            GameEvents.OnLevelComplete += OnLevelComplete;
            GameEvents.OnLevelFail += OnLevelFail;
        }

        private void OnDisable()
        {
            GameEvents.OnLevelComplete -= OnLevelComplete;
            GameEvents.OnLevelFail -= OnLevelFail;
        }

        #endregion

        #region Event handlers

        private void OnLevelComplete(int displayLevel, int levelFileId, bool isInfinite)
        {
            ShowLevelComplete(0, false);
        }

        private void OnLevelFail(int displayLevel, int levelFileId, bool isInfinite)
        {
            ShowGameOver(0.5f, false);
        }

        private void ShowGameOver(float delay, bool withAnim)
        {
            if (_uiGameOver != null)
            {
                StartCoroutine(_Show(delay));
            }
            else
            {
                // CreatePanel(_uiGameOverAsset, (panel) =>
                // {
                //     _uiGameOver = panel.GetComponent<UIGameOver>();
                //     _uiGameOver.OnReplay += EventManager.GamePlay.OnGameReplayEvent;
                //     _uiGameOver.gameObject.SetActive(false);
                //     StartCoroutine(_Show(delay));
                // });
            }

            IEnumerator _Show(float delay)
            {
                yield return new WaitForSeconds(delay);
                _uiGameOver.Show();
            }
        }

        private void ShowLevelComplete(float delay, bool withAnim)
        {
            if (_uiLevelComplete != null)
            {
                StartCoroutine(_ShowComplete(delay));
            }
            // UI popup creation can be handled here if needed

            IEnumerator _ShowComplete(float delay)
            {
                yield return new WaitForSeconds(delay);
                _uiLevelComplete.Show();
            }
        }
        #endregion

        // void CreatePanel(AssetReference asset, Action<GameObject> callback)
        // {
        //     var handle = Addressables.InstantiateAsync(asset);
        //     handle.Completed += operationHandle =>
        //     {
        //         if (operationHandle.Status == AsyncOperationStatus.Succeeded)
        //         {
        //             handle.Result.transform.SetParent(transform);
        //             callback?.Invoke(handle.Result);
        //         }
        //     };
        // }
    }
}
