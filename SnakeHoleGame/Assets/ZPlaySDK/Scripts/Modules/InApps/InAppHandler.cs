/*
    InAppHandler.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using System;
using UnityEngine;
using ShadyInspector;
using ZPlaySDK.Data;
using ZPlaySDK.Core;
using ZPlaySDK.Utilites;
using UnityEngine.Purchasing;
using ZPlaySDK.Modules.Settings;
using System.Collections.Generic;
using UnityEngine.Purchasing.MiniJSON;

namespace ZPlaySDK.Modules.InApp
{
    [HideMonoScript]
    [Icon(SDKBase.SDKIcon)]
    public sealed class InAppHandler : MonoBehaviour, IDetailedStoreListener
    {
        //===================================================
        // FIELDS
        //===================================================
        private IStoreController   _storeController;
        private IExtensionProvider _storeExtensionProvider;

#if UNITY_ANDROID
        private IGooglePlayStoreExtensions m_GooglePlayStoreExtensions = null;
#elif UNITY_IOS
        private IAppleExtensions m_AppleExtensions = null;
#endif

        [ShowInInspector]
        [DisplayAsString]
        public bool IsInitialized => _storeController != null && _storeExtensionProvider != null;

        private Callback _initCallback    = null;
        private Callback _successCallback = null;
        private Callback _failureCallback = null;

        //===================================================
        // METHODS
        //===================================================
        internal void Init(Callback callBack)
        {
            if (IsInitialized)
                return;

            SDKLogs.ShowMessage("Initializing InApps");
            _initCallback = callBack;
            var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());

            foreach (InAppPackage package in ZDK_Settings.Instance.GetInApps)
            {
                builder.AddProduct(package.ID, package.Type);
            }//loop end

            UnityPurchasing.Initialize(this, builder);
        }//Init() end

        public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        {
            _storeController        = controller;
            _storeExtensionProvider = extensions;

#if UNITY_ANDROID
            m_GooglePlayStoreExtensions = extensions.GetExtension<IGooglePlayStoreExtensions>();

#elif UNITY_IOS
            m_AppleExtensions = extensions.GetExtension<IAppleExtensions>();
#endif

            _initCallback?.Invoke();
            _initCallback = null;
        }//OnInitialized() end

        public string GetLocalizedPrice(int id)
        {
            if (_storeController == null)
            {
                Debug.LogError("StoreController is null. Initializing purchasing...");
                return ZDK_Settings.Instance.GetInApps[id].Price;
            }//if end

            var product = _storeController.products.WithID(ZDK_Settings.Instance.GetInAppID(id));
            if (product == null)
            {
                Debug.LogError($"Product with ID not found in the store.");
                return ZDK_Settings.Instance.GetInApps[id].Price;
            }

            string val = product.metadata.localizedPriceString;
            return val ?? ZDK_Settings.Instance.GetInApps[id].Price;;
        }//GetLocalizedPrice() end

        public void BuyInApp(int id, Callback success, Callback failure = null) => BuyProductID(ZDK_Settings.Instance.GetInAppID(id), success, failure);

        private void BuyProductID(string productId, Callback success, Callback failure = null)
        {
            _failureCallback = failure;
            if (IsInitialized)
            {
                // GameStore.Instance?.ToggleLoadingPanel(true);

                var product = _storeController.products.WithID(productId);
                if (product is { availableToPurchase: true })
                {
                    SDKLogs.ShowMessage($"Purchasing product asynchronously: '{product.definition.id}'");
                    _successCallback = success;
                    _storeController.InitiatePurchase(product);
                }//if end
                else
                {
                    // GameStore.Instance?.ToggleLoadingPanel(false);
                    SDKLogs.ShowMessage("BuyProductID: FAIL. Not purchasing product, either is not found or is not available for purchase " + productId);
                    _failureCallback?.Invoke();
                }//else end
            }//if end
            else
            {
                // GameStore.Instance?.ToggleLoadingPanel(false);
                // MessageUI.Instance?.ShowMessage("No Internet!");
                SDKLogs.ShowMessage("BuyProductID FAIL. Not initialized.");
                _failureCallback?.Invoke();
            }//else end
        }//BuyProductID() end

        public void RestorePurchases()
        {
            if (!IsInitialized)
            {
                Debug.Log("RestorePurchases FAIL. Not initialized.");
                return;
            }//if end

#if UNITY_ANDROID
            m_GooglePlayStoreExtensions.RestoreTransactions(OnRestore);

#elif UNITY_IOS
            m_AppleExtensions.RestoreTransactions(OnRestore);
#endif
            
        }//RestorePurchases() end

        private void OnRestore(bool success, string error)
        {
            if (success)
            {
                Product noAdsProduct = _storeController.products.WithID(ZDK_Settings.Instance.GetInAppID(0));

                if(noAdsProduct != null && noAdsProduct.hasReceipt)
                    ZDK_Manager.Instance.RemoveAllAds();
            }//if end
            else
                SDKLogs.ShowError($"Restore Failed with error: {error}");

        }//OnRestore() end

        public void OnPurchaseFailed(Product product, PurchaseFailureDescription failureDescription)
        {
            SDKLogs.ShowMessage($"OnPurchaseFailed: FAIL. Product: '{product.definition.storeSpecificId}', PurchaseFailureReason: {failureDescription}");
            // GameStore.Instance?.ToggleLoadingPanel(false);
            _failureCallback?.Invoke();
        }

        public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
        {
            SDKLogs.ShowMessage($"OnPurchaseFailed: FAIL. Product: '{product.definition.storeSpecificId}', PurchaseFailureReason: {failureReason}");
            // GameStore.Instance?.ToggleLoadingPanel(false);
            _failureCallback?.Invoke();
        }

        public void OnInitializeFailed(InitializationFailureReason error)
        {
            SDKLogs.ShowMessage("OnInitializeFailed InitializationFailureReason:" + error);
            // GameStore.Instance?.ToggleLoadingPanel(false);
        }

        public void OnInitializeFailed(InitializationFailureReason error, string message)
        {
            SDKLogs.ShowMessage("OnInitializeFailed InitializationFailureReason:" + error + " " + message);
            // GameStore.Instance?.ToggleLoadingPanel(false);
        }

        public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        {
            _successCallback?.Invoke();
            _successCallback = null;

            ZDK_Manager.Instance?.AnalyticsHandler.SendTenjinEvent(args.purchasedProduct.definition.id);
            SDKLogs.ShowMessage("Item Purchased");
            // GameStore.Instance?.ToggleLoadingPanel(false);

            string currency = args.purchasedProduct.metadata.isoCurrencyCode;
            double amount = (double)args.purchasedProduct.metadata.localizedPrice;
            // AnalyticsHandler.IAPAnalytics(args.purchasedProduct.definition.id, amount, currency);

            try
            {
                OnProcessPurchase(args);
            }
            catch (Exception e)
            {
                SDKLogs.ShowError("error "+e.Message);
            }

            return PurchaseProcessingResult.Complete;
        }//ProcessPurchase() end
        public void OnProcessPurchase (PurchaseEventArgs purchaseEventArgs)
        {
            var price = purchaseEventArgs.purchasedProduct.metadata.localizedPrice;
            double lPrice = decimal.ToDouble(price);
            var currencyCode = purchaseEventArgs.purchasedProduct.metadata.isoCurrencyCode;

            var wrapper = Json.Deserialize(purchaseEventArgs.purchasedProduct.receipt) as Dictionary<string, object>;  // https://gist.github.com/darktable/1411710
            if (null == wrapper) {
                return;
            }

            var store     = (string)wrapper["Store"]; // GooglePlay, AmazonAppStore, AppleAppStore, etc.
            var payload   = (string)wrapper["Payload"]; // For Apple this will be the base64 encoded ASN.1 receipt. For Android, it is the raw JSON receipt.
            var productId = purchaseEventArgs.purchasedProduct.definition.id;

#if UNITY_ANDROID

            if (store.Equals("GooglePlay"))
            {
                var googleDetails = Json.Deserialize(payload) as Dictionary<string, object>;
                var googleJson    = (string)googleDetails["json"];
                var googleSig     = (string)googleDetails["signature"];

                ZDK_Manager.Instance?.AnalyticsHandler.Transaction(productId, currencyCode, 1, lPrice, googleJson, googleSig);
            }

            if (store.Equals("AmazonApps"))
            {
                var amazonDetails   = Json.Deserialize(payload) as Dictionary<string, object>;
                var amazonReceiptId = (string)amazonDetails["receiptId"];
                var amazonUserId    = (string)amazonDetails["userId"];

                ZDK_Manager.Instance?.AnalyticsHandler.Transaction(productId, currencyCode, 1, lPrice, amazonReceiptId, amazonUserId);
            }

#elif UNITY_IOS
            var transactionId = purchaseEventArgs.purchasedProduct.transactionID;
            ZDK_Manager.Instance?.AnalyticsHandler.Transaction(productId, currencyCode, 1, lPrice, transactionId, payload);
#endif
        }//OnProcessPurchase() end

    }//class end
    
}//namespace end