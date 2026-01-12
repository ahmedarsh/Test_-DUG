/*
    ZDK_Manager.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using UnityEngine;
using ShadyInspector;
using UnityEngine.UI;
using UnityEngine.Events;

namespace ZPlaySDK
{
	public class ZDK_Manager : ZDK_ManagerBase
	{
		[SerializeField] Text   _versionText    = null;
		[SerializeField] Image  _loadingBarFill = null;
		[SerializeField] Slider _loadingSlider  = null;
		[SerializeField] Text   _loadingText    = null;
		[InfoBox("Your callback will be called before activating next scene!")]
		[DisableInPlayMode]
		[SerializeField] UnityEvent _loadCallback = null;

		protected override void Start()
		{
			base.Start();

			if(_versionText)
				_versionText.text = Version;
			
			SetLoadingProgress();
			SetLoadingPercentage();
		}//Start() end

		protected override void Update()
		{
			if(!SceneActivation)
			{
				base.Update();
				SetLoadingProgress();
				SetLoadingPercentage();
			}//if end
		}//Update() end

        protected override void LoadCallback() => _loadCallback?.Invoke();

		private void SetLoadingProgress()
		{
			if(_loadingBarFill)
				_loadingBarFill.fillAmount = LoadProgress;

			if(_loadingSlider)
				_loadingSlider.value = LoadProgress;
		}//SetLoadingProgress() end

		private void SetLoadingPercentage()
		{
			if(_loadingText)
				_loadingText.text = $"Loading   {Mathf.RoundToInt(_loadingBarFill.fillAmount * 100f)}%";
		}//SetLoadingPercentage() end

    }//class end

	
}//namespace end

