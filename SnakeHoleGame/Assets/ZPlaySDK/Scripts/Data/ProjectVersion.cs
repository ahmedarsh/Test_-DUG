/*
    ProjectVersion.cs

    ZPlay SDK Unity Plugin 

    Copyright © 2026 ZPlay. All rights reserved.
*/

using System;
using ShadyInspector;

namespace ZPlaySDK.Data
{

    [Serializable]
    // [DeclareBoxGroup("box", HideTitle = true)]
    public class ProjectVersion
    {
        // [Group("box")]
        [SdfIcon(SdfIconType.SortNumericUpAlt)]
        public string Version = "1.0";

        // [Group("box")]
        [LabelText("Build Code")]
        [SdfIcon(SdfIconType.SortNumericUpAlt)]
        public int BuildNumber = 1;

        public ProjectVersion()
        {

        }//Constructor end

    }//class end

}
