/*
    ManifestMod.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

#if UNITY_EDITOR

namespace ZPlaySDK.Miscellaneous
{
    using System.IO;
    using System.Xml;
    using UnityEngine;
    using UnityEditor;
    using System.Globalization;
    // using Facebook.Unity.Settings;
    using System.Collections.Generic;
    using ZPlaySDK.Utilites;

    public static class ManifestMod
    {
        // private const string AppLinkActivityName = "com.facebook.unity.FBUnityAppLinkActivity";
        // private const string DeepLinkingActivityName = "com.facebook.unity.FBUnityDeepLinkingActivity";
        // private const string UnityLoginActivityName = "com.facebook.unity.FBUnityLoginActivity";
        // private const string UnityDialogsActivityName = "com.facebook.unity.FBUnityDialogsActivity";
        // private const string UnityGameRequestActivityName = "com.facebook.unity.FBUnityGameRequestActivity";
        // private const string UnityGamingServicesFriendFinderActivityName = "com.facebook.unity.FBUnityGamingServicesFriendFinderActivity";
        // private const string UnityGameGroupCreateActivityName = "com.facebook.unity.FBUnityCreateGameGroupActivity";
        // private const string UnityGameGroupJoinActivityName = "com.facebook.unity.FBUnityJoinGameGroupActivity";
        // private const string ApplicationIdMetaDataName = "com.facebook.sdk.ApplicationId";
        // private const string AutoLogAppEventsEnabled = "com.facebook.sdk.AutoLogAppEventsEnabled";
        // private const string AdvertiserIDCollectionEnabled = "com.facebook.sdk.AdvertiserIDCollectionEnabled";
        // private const string FacebookContentProviderName = "com.facebook.FacebookContentProvider";
        // private const string FacebookContentProviderAuthFormat = "com.facebook.app.FacebookContentProvider{0}";
        // private const string FacebookActivityName = "com.facebook.FacebookActivity";
        private const string AndroidManifestPath = "Plugins/Android/AndroidManifest.xml";

        public static void GenerateManifest()
        {
            var outputFile = Path.Combine(Application.dataPath, AndroidManifestPath);

            // Create containing directory if it does not exist
            Directory.CreateDirectory(Path.GetDirectoryName(outputFile));

            // only copy over a fresh copy of the Default AndroidManifest if one does not exist
            if (!File.Exists(outputFile))
                CreateDefaultAndroidManifest(outputFile);

            UpdateManifest(outputFile);

            // AssetDatabase.Refresh();
        }//GenerateManifest() end

        private static void UpdateManifest(string fullPath)
        {
            // string appId = FacebookSettings.AppId;

            // if (!FacebookSettings.IsValidAppId)
            // {
            //     Debug.LogError("You didn't specify a Facebook app ID.  Please add one using the Facebook menu in the main Unity editor.");
            //     return;
            // }

            XmlDocument doc = new XmlDocument();
            doc.Load(fullPath);

            if (doc == null)
            {
                Debug.LogError("Couldn't load " + fullPath);
                return;
            }

            XmlNode manNode = FindChildNode(doc, "manifest");
            XmlNode dict = FindChildNode(manNode, "application");

            if (dict == null)
            {
                Debug.LogError("Error parsing " + fullPath);
                return;
            }

            // string ns = dict.GetNamespaceOfPrefix("android");

            // // add the unity login activity
            // XmlElement unityLoginElement = CreateUnityOverlayElement(doc, ns, UnityLoginActivityName);
            // SetOrReplaceXmlElement(dict, unityLoginElement);

            // // add the unity dialogs activity
            // XmlElement unityDialogsElement = CreateUnityOverlayElement(doc, ns, UnityDialogsActivityName);
            // SetOrReplaceXmlElement(dict, unityDialogsElement);

            // XmlElement unityGamingFriendFinderElement = CreateUnityOverlayElement(doc, ns, UnityGamingServicesFriendFinderActivityName);
            // SetOrReplaceXmlElement(dict, unityGamingFriendFinderElement);


            // AddAppLinkingActivity(doc, dict, ns, FacebookSettings.AppLinkSchemes[FacebookSettings.SelectedAppIndex].Schemes);

            // AddSimpleActivity(doc, dict, ns, DeepLinkingActivityName, true);
            // AddSimpleActivity(doc, dict, ns, UnityGameRequestActivityName);
            // AddSimpleActivity(doc, dict, ns, UnityGameGroupCreateActivityName);
            // AddSimpleActivity(doc, dict, ns, UnityGameGroupJoinActivityName);

            // // add the app id
            // // <meta-data android:name="com.facebook.sdk.ApplicationId" android:value="\ fb<APPID>" />
            // XmlElement appIdElement = doc.CreateElement("meta-data");
            // appIdElement.SetAttribute("name", ns, ApplicationIdMetaDataName);
            // appIdElement.SetAttribute("value", ns, "fb" + appId);
            // SetOrReplaceXmlElement(dict, appIdElement);

            // enable AutoLogAppEventsEnabled by default
            // <meta-data android:name="com.facebook.sdk.AutoLogAppEventsEnabled" android:value="true"/>
            // string autoLogAppEventsEnabled = FacebookSettings.AutoLogAppEventsEnabled.ToString().ToLower();
            // XmlElement autoLogAppEventsEnabledElement = doc.CreateElement("meta-data");
            // autoLogAppEventsEnabledElement.SetAttribute("name", ns, AutoLogAppEventsEnabled);
            // autoLogAppEventsEnabledElement.SetAttribute("value", ns, autoLogAppEventsEnabled);
            // SetOrReplaceXmlElement(dict, autoLogAppEventsEnabledElement);

            // // enable AdvertiserIDCollectionEnabled by default
            // // <meta-data android:name="com.facebook.sdk.AdvertiserIDCollectionEnabled" android:value="true"/>
            // string advertiserIDCollectionEnabled = FacebookSettings.AdvertiserIDCollectionEnabled.ToString().ToLower();
            // XmlElement advertiserIDCollectionEnabledElement = doc.CreateElement("meta-data");
            // advertiserIDCollectionEnabledElement.SetAttribute("name", ns, AdvertiserIDCollectionEnabled);
            // advertiserIDCollectionEnabledElement.SetAttribute("value", ns, advertiserIDCollectionEnabled);
            // SetOrReplaceXmlElement(dict, advertiserIDCollectionEnabledElement);

            // Add the facebook content provider
            // <provider
            //   android:name="com.facebook.FacebookContentProvider"
            //   android:authorities="com.facebook.app.FacebookContentProvider<APPID>"
            //   android:exported="true" />
            // XmlElement contentProviderElement = CreateContentProviderElement(doc, ns, appId);
            // SetOrReplaceXmlElement(dict, contentProviderElement);

            // // Remove the FacebookActivity since we can rely on it in the androidsdk aar as of v4.12
            // // (otherwise unity manifest merge likes fail if there's any difference at all)
            // XmlElement facebookElement;
            // if (TryFindElementWithAndroidName(dict, FacebookActivityName, out facebookElement))
            // {
            //     dict.RemoveChild(facebookElement);
            // }

            // // Save the document formatted
            // XmlWriterSettings settings = new XmlWriterSettings
            // {
            //     Indent = true,
            //     IndentChars = "  ",
            //     NewLineChars = "\r\n",
            //     NewLineHandling = NewLineHandling.Replace
            // };

            // // Permission added for push notifications in ByteBrew
            // //<uses-permission android:name="android.permission.POST_NOTIFICATIONS"/>
            // AddPermission(doc, "android.permission.POST_NOTIFICATIONS");

            // using (XmlWriter xmlWriter = XmlWriter.Create(fullPath, settings))
            // {
            //     doc.Save(xmlWriter);
            // }

        }

        private static XmlNode FindChildNode(XmlNode parent, string name)
        {
            XmlNode curr = parent.FirstChild;
            while (curr != null)
            {
                if (curr.Name.Equals(name))
                {
                    return curr;
                }

                curr = curr.NextSibling;
            }

            return null;
        }

        private static void SetOrReplaceXmlElement(XmlNode parent, XmlElement newElement)
        {
            string attrNameValue = newElement.GetAttribute("name");
            string elementType = newElement.Name;

            XmlElement existingElment;
            if (TryFindElementWithAndroidName(parent, attrNameValue, out existingElment, elementType))
            {
                parent.ReplaceChild(newElement, existingElment);
            }
            else
            {
                parent.AppendChild(newElement);
            }
        }

        private static bool TryFindElementWithAndroidName(XmlNode parent, string attrNameValue, out XmlElement element, string elementType = "activity")
        {
            string ns = parent.GetNamespaceOfPrefix("android");
            var curr = parent.FirstChild;
            while (curr != null)
            {
                var currXmlElement = curr as XmlElement;
                if (currXmlElement != null &&
                    currXmlElement.Name == elementType &&
                    currXmlElement.GetAttribute("name", ns) == attrNameValue)
                {
                    element = currXmlElement;
                    return true;
                }

                curr = curr.NextSibling;
            }

            element = null;
            return false;
        }

        private static void AddSimpleActivity(XmlDocument doc, XmlNode xmlNode, string ns, string className, bool export = false)
        {
            XmlElement element = CreateActivityElement(doc, ns, className, export);
            SetOrReplaceXmlElement(xmlNode, element);
        }

        private static XmlElement CreateUnityOverlayElement(XmlDocument doc, string ns, string activityName)
        {
            // <activity android:name="activityName" android:configChanges="all|of|them" android:theme="@android:style/Theme.Translucent.NoTitleBar.Fullscreen">
            // </activity>
            XmlElement activityElement = ManifestMod.CreateActivityElement(doc, ns, activityName);
            activityElement.SetAttribute("configChanges", ns, "fontScale|keyboard|keyboardHidden|locale|mnc|mcc|navigation|orientation|screenLayout|screenSize|smallestScreenSize|uiMode|touchscreen");
            activityElement.SetAttribute("theme", ns, "@android:style/Theme.Translucent.NoTitleBar.Fullscreen");
            return activityElement;
        }

        // private static XmlElement CreateContentProviderElement(XmlDocument doc, string ns, string appId)
        // {
        //     XmlElement provierElement = doc.CreateElement("provider");
        //     provierElement.SetAttribute("name", ns, FacebookContentProviderName);
        //     string authorities = string.Format(CultureInfo.InvariantCulture, FacebookContentProviderAuthFormat, appId);
        //     provierElement.SetAttribute("authorities", ns, authorities);
        //     provierElement.SetAttribute("exported", ns, "true");
        //     return provierElement;
        // }

        private static XmlElement CreateActivityElement(XmlDocument doc, string ns, string activityName, bool exported = false)
        {
            // <activity android:name="activityName" android:exported="true">
            // </activity>
            XmlElement activityElement = doc.CreateElement("activity");
            activityElement.SetAttribute("name", ns, activityName);
            if (exported)
            {
                activityElement.SetAttribute("exported", ns, "true");
            }

            return activityElement;
        }

        // private static void AddAppLinkingActivity(XmlDocument doc, XmlNode xmlNode, string ns, List<string> schemes)
        // {
        //     XmlElement element = ManifestMod.CreateActivityElement(doc, ns, AppLinkActivityName, true);
        //     foreach (var scheme in schemes)
        //     {
        //         // We have to create an intent filter for each scheme since an intent filter
        //         // can have only one data element.
        //         XmlElement intentFilter = doc.CreateElement("intent-filter");

        //         var action = doc.CreateElement("action");
        //         action.SetAttribute("name", ns, "android.intent.action.VIEW");
        //         intentFilter.AppendChild(action);

        //         var category = doc.CreateElement("category");
        //         category.SetAttribute("name", ns, "android.intent.category.DEFAULT");
        //         intentFilter.AppendChild(category);

        //         XmlElement dataElement = doc.CreateElement("data");
        //         dataElement.SetAttribute("scheme", ns, scheme);
        //         intentFilter.AppendChild(dataElement);
        //         element.AppendChild(intentFilter);
        //     }

        //     ManifestMod.SetOrReplaceXmlElement(xmlNode, element);
        // }

        private static void CreateDefaultAndroidManifest(string outputFile)
        {
            var inputFile = Path.Combine(
                EditorApplication.applicationContentsPath,
                "PlaybackEngines/androidplayer/AndroidManifest.xml");

            if (File.Exists(inputFile) is false)
            {
                // Unity moved this file. Try to get it at its new location
                inputFile = Path.Combine(
                    EditorApplication.applicationContentsPath,
                    "PlaybackEngines/AndroidPlayer/Apk/AndroidManifest.xml");
                
                // Unity changed name of file so getting with new name
                if (File.Exists(inputFile) is false)
                {
                    inputFile = Path.Combine(
                    EditorApplication.applicationContentsPath,
                    "PlaybackEngines/AndroidPlayer/Apk/UnityManifest.xml");

                    if(SystemInfo.operatingSystemFamily == OperatingSystemFamily.MacOSX)
                        inputFile = inputFile.Replace("/Unity.app/Contents", "");
                }//if end

            }//if end

            if (File.Exists(inputFile))
            {
                File.Copy(inputFile, outputFile);
                return;
            }//if end

        }//CreateDefaultAndroidManifest() end



        private static bool AddPermission(XmlDocument manifest, string permissionValue)
        {
            if (DoesPermissionExist(manifest, permissionValue))
            {
                SDKLogs.ShowMessage(string.Format("Manifest Mod: Your app's AndroidManifest.xml file already contains {0} permission.", permissionValue));
                return false;
            }

            var element = manifest.CreateElement("uses-permission");
            AddAndroidNamespaceAttribute(manifest, "name", permissionValue, element);
            manifest.DocumentElement.AppendChild(element);
            SDKLogs.ShowMessage(string.Format("Manifest Mod: {0} permission successfully added to your app's AndroidManifest.xml file.", permissionValue));

            return true;
        }

        private static bool DoesPermissionExist(XmlDocument manifest, string permissionValue)
        {
            var xpath = string.Format("/manifest/uses-permission[@android:name='{0}']", permissionValue);
            return manifest.DocumentElement.SelectSingleNode(xpath, GetNamespaceManager(manifest)) != null;
        }

        private static void AddAndroidNamespaceAttribute(XmlDocument manifest, string key, string value, XmlElement node)
        {
            var androidSchemeAttribute = manifest.CreateAttribute("android", key, "http://schemas.android.com/apk/res/android");
            androidSchemeAttribute.InnerText = value;
            node.SetAttributeNode(androidSchemeAttribute);
        }

        private static XmlNamespaceManager GetNamespaceManager(XmlDocument manifest)
        {
            var namespaceManager = new XmlNamespaceManager(manifest.NameTable);
            namespaceManager.AddNamespace("android", "http://schemas.android.com/apk/res/android");
            return namespaceManager;
        }

    }//class end

}//namespace end

#endif