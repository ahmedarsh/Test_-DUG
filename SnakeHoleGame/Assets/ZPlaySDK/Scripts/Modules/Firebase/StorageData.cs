/*
    PrivacyPolicy.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using System;
using System.IO;
using UnityEngine;
using ShadyInspector;
using ZPlaySDK.Core;
using Firebase.Storage;
using ZPlaySDK.Utilites;
using System.Collections;
using UnityEngine.Networking;
using System.Threading.Tasks;
using ZPlaySDK.Modules.Settings;

namespace ZPlaySDK.Modules.FirebaseUtils
{
    [HideMonoScript]
    [Icon(SDKBase.SDKIcon)]
    public class StorageData: MonoBehaviour
    {
        //===================================================
        // FIELDS
        //===================================================
        [DisplayAsString]
        [SerializeField] string _dataSet = "temp";

        //===================================================
        // PRIVATE FIELDS
        //===================================================
        private FirebaseStorage  _storageRef       = null;
        private StorageReference _storageReference = null;

        //===================================================
        // PROPERTIES
        //===================================================
        private int    LevelsToLoad     => ZDK_Settings.Instance.LevelsToLoad;
        private string StorageURL       => ZDK_Settings.Instance.StorageURL;

        //===================================================
        // METHODS
        //===================================================
        [Button]
        private async void temp() => _dataSet = await ZDK_Manager.Instance?.FirebaseManager.GetValue("dataSet", "Default");
        
        internal async void Initialize()
        {
            if (!ZDK_Settings.Instance.FirebaseStorageEnabled)
            {
                Destroy(gameObject);
                return;
            }//if end

            _dataSet = await ZDK_Manager.Instance?.FirebaseManager.GetValue("dataSet", "Default");

            try
            {
                _storageRef = FirebaseStorage.DefaultInstance;
                _storageReference = _storageRef.GetReferenceFromUrl(StorageURL);

                if (!SDKBase.IsLevelExistInCache(1))
                    DownloadLevelFiles(1);
            }//trye end
            catch (Exception e)
            {
                Debug.Log(e);
            }//catch end
        }//Initialize() end

        public async void DownloadLevelFiles(int startLevel)
        {
            if(await NetworkUtility.IsInternetAvailableAsync(3) is false)
                return;
            if(!ZDK_Settings.Instance.FirebaseStorageEnabled)
                return;
            // Begin batch download of levels
            StartCoroutine(DownloadLevelBatch(startLevel, LevelsToLoad));
        }//DownloadLevelFiles() end

        private IEnumerator DownloadLevelBatch(int startLevel, int levelsToDownload)
        {
            for (int i = 0; i < levelsToDownload; i++)
            {
                int currentLevel = startLevel + i;
                string fileName = $"Level {currentLevel}.json";
                string levelPath = SDKBase.LevelPath(currentLevel);

                if(SDKBase.IsLevelExistInCache(currentLevel))
                {
                    SDKLogs.ShowMessage($"Level {currentLevel} is already cached.");
                    continue; // Move to the next level
                }//if end

                StorageReference levelRef = _storageReference.Child($"{_dataSet}/{fileName}");
                SDKLogs.ShowMessage($"Downloading Level {currentLevel}");

                // Get the download URL
                Task<Uri> urlTask = levelRef.GetDownloadUrlAsync();
                yield return new WaitUntil(() => urlTask.IsCompleted); // Wait for the task to finish

                if (urlTask.IsFaulted || urlTask.IsCanceled)
                {
                    SDKLogs.ShowMessage($"Failed to get download URL for Level {currentLevel}: " + urlTask.Exception);
                    yield break; // Stop execution if an error occurs
                }//if end

                string downloadUrl = urlTask.Result.ToString();
                StartCoroutine(DownloadAndCacheLevelData(downloadUrl, levelPath, $"{_dataSet}/{fileName}"));
            }//loop end
        }//DownloadLevelBatch() end

        private IEnumerator DownloadAndCacheLevelData(string url, string levelPath, string fileDataSet)
        {
            string formattedUrl = url.Replace(" ", "%20");

            using UnityWebRequest request = UnityWebRequest.Get(formattedUrl);
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                SDKLogs.ShowError("Failed to download level data: " + request.error);
            }//if end
            else
            {
                string jsonData = request.downloadHandler.text;
                File.WriteAllText(levelPath, jsonData);
            }//else end
        }//DownloadAndCacheLevelData() end
        
    }// class end

}//namespace end