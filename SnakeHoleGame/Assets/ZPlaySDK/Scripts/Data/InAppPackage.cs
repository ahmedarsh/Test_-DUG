/*
    InAppPackage.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using System;
using ShadyInspector;
using UnityEngine.Purchasing;

namespace ZPlaySDK.Data
{
    [Serializable]
    // [InlineProperty]
    // [DeclareHorizontalGroup("Split")]
    public class InAppPackage
    {
        //===================================================
        // FIELDS
        //===================================================
        // [Group("Split")]
        // [LabelText("$Title")]
        [LabelWidth(25f)]
        // [HideLabel]
        
        [DisplayAsString]
        public string ID = string.Empty;
        
        // [Group("Split")]
        // [HideLabel]
        [DisplayAsString]
        public ProductType Type = ProductType.Consumable;

        // [Group("Split")]
        // [HideLabel]
        [DisplayAsString]
        public string Price = "";

        //===================================================
        // PRIVATE FIELDS
        //===================================================
        private int    _index = 0;

        //===================================================
        // PROPERTIES
        //===================================================
        public int Index {get => _index; set => _index = value;}

        //===================================================
        // METHODS
        //===================================================
        public InAppPackage(){}

        private string Title => $"{_index} :";

    }//class end

}//namespace end
