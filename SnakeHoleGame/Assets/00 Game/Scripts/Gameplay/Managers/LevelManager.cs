using System;
using UnityEngine;


namespace SnakeHole
{
    public class LevelManager : MonoBehaviour
    {
        #region Serialize properties
        
        [SerializeField] private StreamingAssetsLevelLoader _streamingAssetsLoader;
    
        #endregion

        #region Unity messages

        private void Awake()
        {
            // Auto-find loader if not assigned
            if (_streamingAssetsLoader == null)
            {
                _streamingAssetsLoader = FindObjectOfType<StreamingAssetsLevelLoader>();
                if (_streamingAssetsLoader == null)
                {
                    GameObject loaderObj = new GameObject("StreamingAssetsLevelLoader");
                    _streamingAssetsLoader = loaderObj.AddComponent<StreamingAssetsLevelLoader>();
                }
            }
        }

        #endregion
        
     
        
        /// Gets current gameplay level data in V2 format (for new system)
        /// Loads from StreamingAssets/gameplay/Level_{index}.json
        /// </summary>
        public void GetCurrentGameplayLevelData(Action<SnakeHoleLevelDataGameplay> callback)
        {
            if (_streamingAssetsLoader == null)
            {
                Debug.LogError("LevelManager: StreamingAssetsLevelLoader not assigned!");
                callback?.Invoke(null);
                return;
            }
            
            int levelIndex =SaveData.Instance.CurrentLevelFileId ;

            SnakeHoleLevelDataGameplay levelData = _streamingAssetsLoader.LoadGameplayLevelIndex(levelIndex);
            callback?.Invoke(levelData);
        }
        

       
    }
}
