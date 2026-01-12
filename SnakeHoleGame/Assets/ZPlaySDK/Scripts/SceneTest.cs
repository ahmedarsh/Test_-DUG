/*
    SceneTest.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using ZPlaySDK;
using UnityEngine;
using ZPlaySDK.Data;
using UnityEngine.UI;
using ZPlaySDK.Utilites;

public class SceneTest : MonoBehaviour
{
    [SerializeField] Text _coinText       = null;
    [SerializeField] Text _removeAdsPrice = null;
    [SerializeField] Text _buyCoinsPrice  = null;

    private async void Start()
    {
        PlayerPrefs.SetInt("coins", PlayerPrefs.GetInt("coins"));
        _coinText.text = PlayerPrefs.GetInt("coins").ToString();

        _removeAdsPrice.text = ZDK_Manager.Instance.GetLocalizedPrice(0);
        _buyCoinsPrice.text  = ZDK_Manager.Instance.GetLocalizedPrice(1);

        // if(ZDK_Settings.Instance.RemoteConfigEnabled)
        //     Debug.Log(await ZDK_Manager.Instance.GetRemoteConfigValue<string>("test", "My Default Value"));
    }//Start() end

    // Banner Ad
    public void ShowBannerAd() => ZDK_Manager.Instance.ShowBannerAd();
    
    public void HideBannerAd() => ZDK_Manager.Instance.HideBannerAd();
    
    // Interstitial Ad
    public void ShowInterstitial() =>
        ZDK_Manager.Instance.ShowInterstitialAd(InterstitialSuccess, null);

    private void InterstitialSuccess() => SDKLogs.ShowMessage("CallBack received after Interstitial Ad");

    //Rewarded Ad
    public void ShowRewarded() =>
        ZDK_Manager.Instance.ShowRewardedVideoAd(RewardedAdPlacement.None, OnRewardedSuccess, NoRewardedVideoAvailable);
    
    private void OnRewardedSuccess() => SDKLogs.ShowMessage("callBack received after Rewarded Earned");

    private void NoRewardedVideoAvailable() => SDKLogs.ShowMessage("CallBack received no ad available");

    // In Apps
    public void BuyRemoveAds() =>
        ZDK_Manager.Instance.BuyInApp(0, RemoveAdCallback);

    private void RemoveAdCallback() =>
        ZDK_Manager.Instance.RemoveAllAds();

    public void BuyCoinsPack() =>
        ZDK_Manager.Instance.BuyInApp(1, CoinPackCallback);

    private void CoinPackCallback()
    {
        PlayerPrefs.SetInt("coins", PlayerPrefs.GetInt("coins") + 50);
        _coinText.text = PlayerPrefs.GetInt("coins").ToString();
    }//CoinPackCallback() end

    public void RestoreIAP() => ZDK_Manager.Instance.RestoreInApp();

}//class end