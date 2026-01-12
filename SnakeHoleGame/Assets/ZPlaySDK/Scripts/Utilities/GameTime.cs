/*
    GameTime.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using System;
using UnityEngine;
using ShadyInspector;
using ZPlaySDK.Core;

namespace ZPlaySDK.Utilites
{
    [HideMonoScript]
    public sealed class GameTime : MonoBehaviour
    {
        //===================================================
        // FIELDS
        //===================================================
        [DisplayAsString]
        [LabelText("Total Play Time")]
        [SerializeField] string _timeDisplay = "0h 0m 0s";

        //===================================================
        // PRIVATE FIELDS
        //===================================================
        private TimeSpan _gameTime   = new TimeSpan();
        private double   _lastRecord = 0d;

        //===================================================
        // PROPERTIES
        //===================================================
        internal string GetPlayTime => _gameTime.ToString();

        internal double GetPlayTimeSeconds
        {
            get
            {
                if(Application.isPlaying is false)
                    return 0;

                OnApplicationFocus(false);
                return _gameTime.TotalSeconds;
            }//get end
        }//GetPlayTimeSeconds end

        //===================================================
        // METHODS
        //===================================================
        internal void Init()
        {
            if(string.IsNullOrEmpty(SDKPrefsHandler.SDKGameTime))
            {
                _lastRecord = 0d;
                _gameTime   = TimeSpan.FromSeconds(Math.Round(Time.timeAsDouble, 0));
            }//if end
            else
            {
                _gameTime   = TimeSpan.Parse(SDKPrefsHandler.SDKGameTime);
                _gameTime  += TimeSpan.FromSeconds(Math.Round(Time.timeAsDouble, 0)) - TimeSpan.FromSeconds(_lastRecord);
                _lastRecord = Math.Round(Time.timeAsDouble, 0);
            }//else end

            _timeDisplay = $"{_gameTime.Hours}h {_gameTime.Minutes}m {_gameTime.Seconds}s";
            SDKPrefsHandler.SDKGameTime = _gameTime.ToString();
        }//Init() end

        private void OnApplicationFocus(bool hasFocus)
        {
            if(hasFocus is false)
            {
                _gameTime   += TimeSpan.FromSeconds(Math.Round(Time.timeAsDouble, 0)) - TimeSpan.FromSeconds(_lastRecord);
                _lastRecord  = Math.Round(Time.timeAsDouble, 0);
                _timeDisplay = $"{_gameTime.Hours}h {_gameTime.Minutes}m {_gameTime.Seconds}s";
                SDKPrefsHandler.SDKGameTime = _gameTime.ToString();
            }//if end
        }//OnApplicationQuit() end

        [Button]
        private void PrintSeconds() => SDKLogs.ShowMessage(GetPlayTimeSeconds.ToString());

    }//class end

}//namespace end