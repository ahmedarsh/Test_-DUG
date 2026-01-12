/*
    SDKEditor.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/
using UnityEngine;
using ZPlaySDK.Core;
using ShadyInspector.Editors;
using UnityEngine.UIElements;
using ZPlaySDK.Resources;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ZPlaySDK.Modules.Drawer
{
	public class SDKEditor : ShadyEditor
	{
		private Texture2D _zdkHeader   = null;
	    private Texture2D _zdkFooter   = null;
	    private Font	  _sdkFont     = null;
	    private Color32   _sdkColor    = new();

	    private StyleColor _backgroundColor = new(new Color(0.1f, 0.1f, 0.1f, 0.25f));

	    private void Initialize()
	    {
	        _sdkColor   = ZDKResources.SDKColor;
	        _zdkHeader  = ZDKResources.GetHeader();
	        _zdkFooter  = ZDKResources.GetFooter();
	        _sdkFont    = ZDKResources.GetFont();
	    }//Initialize() end

		public VisualElement SetInspector(string Title, bool showVersion)
		{
			Initialize();
	        var root = new VisualElement();
	        root.Add(CreateHeaderTexture(showVersion));
	        root.Add(CreateHeaderSection(Title));
	        root.Add(CreateSpacer(5f));
	        root.Add(CreateInspectorBox(base.CreateInspectorGUI()));
	        root.Add(CreateSpacer(5f));
	        root.Add(CreateFooterTexture());
	        return root;
		}//SetInspector() end

		private VisualElement CreateInspectorBox(VisualElement inspector)
		{
			VisualElement container = new();
			container.style.backgroundColor = _backgroundColor;
			container.style.paddingTop = 8;
			container.style.paddingBottom = 8;
			container.style.paddingLeft = 8;
			container.style.paddingRight = 8;
			container.Add(inspector);
			return container;
		}//CreateInspectorBox() end

		private VisualElement CreateSpacer(float height)
		{
			VisualElement spacer = new();
			spacer.style.height = height;
			return spacer;
		}//CreateSpacer() end

		private VisualElement CreateHeaderSection(string name)
		{
			VisualElement container = new();
			container.style.backgroundColor = _backgroundColor;
			container.style.paddingTop = 5;
			container.style.paddingBottom = 5;
			container.style.paddingLeft = 5;
			container.style.paddingRight = 5;
			container.style.alignItems = Align.Center;
			var title = new Label(name.ToUpper());
			title.style.unityTextAlign = TextAnchor.MiddleCenter;
			title.style.unityFontDefinition = new StyleFontDefinition(
				new FontDefinition { font = _sdkFont }
			);
			title.style.fontSize = 20;
			title.style.color = new StyleColor(_sdkColor);
			title.style.unityFontStyleAndWeight = FontStyle.Normal;
			container.Add(title);
			return container;
		}//CreateHeaderSection() end

	    private VisualElement CreateHeaderTexture(bool showVersion)
	    {
	        var container = new VisualElement();
	        container.style.backgroundColor = _backgroundColor;
	        container.style.paddingTop = 5;
	        container.style.paddingBottom = 5;
	        container.style.paddingLeft = 5;
	        container.style.paddingRight = 5;
	        container.style.marginTop = 5;
	        container.style.marginBottom = 5;
	        container.style.alignItems = Align.Center;

	        Image image = new()
	        {
	            image = _zdkHeader
	        };
			
			image.style.width = new Length(100, LengthUnit.Percent); 
		    image.style.maxWidth = 300; 
		    image.style.height = 70;
	        image.tintColor = Color.white;
	        image.scaleMode = ScaleMode.ScaleToFit;
	        image.style.alignSelf = Align.Center;
	        container.Add(image);

	        if(showVersion)
	        {
	            Label title = new($"v{SDKBase.SDK_Version}");
	            title.style.unityTextAlign = TextAnchor.MiddleCenter;
	            title.style.unityFontDefinition = new StyleFontDefinition(
	                new FontDefinition { font = _sdkFont }
	            );
	            title.style.fontSize = 16;
	            title.style.color = Color.gray7;
	            title.style.unityFontStyleAndWeight = FontStyle.Normal;

	            container.Add(title);
	        }//if end

	        return container;
	    }//CreateHeaderTexture() end
		
		private VisualElement CreateFooterTexture()
		{
		    var container = new VisualElement();
		    container.style.backgroundColor = _backgroundColor;
		    container.style.paddingTop = 10;
		    container.style.paddingBottom = 10;
		    container.style.paddingLeft = 5;
		    container.style.paddingRight = 5;
		    container.style.alignItems = Align.Center;

		    Image image = new()
		    {
		        image = _zdkFooter
		    };

		    image.style.width = new Length(100, LengthUnit.Percent); 
		    image.style.maxWidth = 300; 
		    image.style.height = 70;

		    // image.tintColor = _sdkColor;
		    image.scaleMode = ScaleMode.ScaleToFit;
		    image.style.alignSelf = Align.Center;
		    
		    container.Add(image);

		    return container;
		}

	}//class end

	[CustomEditor(typeof(Settings.ZDK_Settings))]
    public class ZDK_SettingsEditor : SDKEditor
    {
    	public override VisualElement CreateInspectorGUI() => SetInspector("ZDK Settings".ToUpper(), true);
    }//class end

    [CustomEditor(typeof(ZDK_Manager))]
	public class ZDK_ManagerBase : SDKEditor
	{
		public override VisualElement CreateInspectorGUI() => SetInspector("ZDK Manager".ToUpper(), false);
	}//class end

	[CustomEditor(typeof(FirebaseUtils.FirebaseManager))]
	public class FirebaseManagerEditor : SDKEditor
	{
		public override VisualElement CreateInspectorGUI() => SetInspector("Firebase Manager".ToUpper(), false);
	}//class end

	[CustomEditor(typeof(FirebaseUtils.RemoteConfig))]
	public class RemoteConfigEditor : SDKEditor
	{
		public override VisualElement CreateInspectorGUI() => SetInspector("Remote Config".ToUpper(), false);
	}//class end

	[CustomEditor(typeof(FirebaseUtils.StorageData))]
	public class StorageDataEditor : SDKEditor
	{
		public override VisualElement CreateInspectorGUI() => SetInspector("Storage Data".ToUpper(), false);
	}//class end

	[CustomEditor(typeof(Analytics.AnalyticsHandler))]
	public class AnalyticsManagerEditor : SDKEditor
	{
		public override VisualElement CreateInspectorGUI() => SetInspector("Analytics Handler".ToUpper(), false);
	}//class end

	[CustomEditor(typeof(InApp.InAppHandler))]
	public class InAppManagerEditor : SDKEditor
	{
		public override VisualElement CreateInspectorGUI() => SetInspector("In App Handler".ToUpper(), false);
	}//class end

	[CustomEditor(typeof(Ads.BannerAd))]
	public class BannerAdManagerEditor : SDKEditor
	{
		public override VisualElement CreateInspectorGUI() => SetInspector("Banner Ad".ToUpper(), false);
	}//class end

	[CustomEditor(typeof(Ads.InterstitialAd))]
	public class InterstitialAdManagerEditor : SDKEditor
	{
		public override VisualElement CreateInspectorGUI() => SetInspector("Interstitial Ad".ToUpper(), false);
	}//class end

	[CustomEditor(typeof(Ads.RewardedAd))]
	public class RewardedAdManagerEditor : SDKEditor
	{
		public override VisualElement CreateInspectorGUI() => SetInspector("Rewarded Ad".ToUpper(), false);
	}//class end

	[CustomEditor(typeof(Dialogs.PrivacyPolicy))]
	public class PrivacyPolicyEditor : SDKEditor
	{
		public override VisualElement CreateInspectorGUI() => SetInspector("Privacy Policy".ToUpper(), false);
	}//class end

	[CustomEditor(typeof(Utilites.GameTime))]
	public class GameTimeEditor : SDKEditor
	{
		public override VisualElement CreateInspectorGUI() => SetInspector("Game Time".ToUpper(), false);
	}//class end

	[CustomEditor(typeof(Utilites.InternetChecker))]
	public class SDKInternetCheckerEditor : SDKEditor
	{
		public override VisualElement CreateInspectorGUI() => SetInspector("Internet Checker".ToUpper(), false);
	}//class end
	
}//namespace end