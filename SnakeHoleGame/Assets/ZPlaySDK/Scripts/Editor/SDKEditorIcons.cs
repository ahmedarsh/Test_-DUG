/*
    SDKEditorIcons.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

#if UNITY_EDITOR

using UnityEngine;
using UnityEditor;
using ZPlaySDK.Resources;

namespace ZPlaySDK.Editor
{
	[InitializeOnLoad]
	internal class SDKEditorIcons
	{
        //===================================================
        // METHODS
        //===================================================
		static SDKEditorIcons() =>
			EditorApplication.hierarchyWindowItemOnGUI += ZDK_ManagerIcon;

		static void ZDK_ManagerIcon(int instanceId, Rect selectionRect) =>
			CheckInstance<ZDK_ManagerBase>(instanceId, selectionRect);

		private static void CheckInstance<T>(int instanceId, Rect selectionRect) where T : UnityEngine.Object
		{
			//GameObject entity = EditorUtility.EntityIdToObject(instanceId) as GameObject;

			// if (entity == null) 
   //              return;
   //              
			// if (entity.GetComponent<T> () != null) 
   //              DrawIcon(selectionRect);
		}//CheckInstance() end

		private static void DrawIcon(Rect rect)
		{
			Rect texRect = new Rect(rect.x + rect.width - 15f, rect.y, 16f, 16f);
			Texture2D tex = ZDKResources.GetIcon();
			
			if (tex != null)
				GUI.DrawTexture (texRect, tex, ScaleMode.ScaleToFit, true);
		}//DrawIcon() end

	}//class end

}//namespace end

#endif