using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Full editor data model
    /// Contains all gameplay data plus editor-only fields
    /// </summary>
    [Serializable]
    public class SnakeHoleLevelDataEditor
    {
        // Gameplay data (same as SnakeHoleLevelDataGameplay)
        public int rows;
        public int cols;
        public float cellSize = 1f;
        public float gap = 0.1f;
        public List<SnakeDataEditor> snakes = new List<SnakeDataEditor>();
        public List<WallData> walls = new List<WallData>();
        public List<HoleDataEditor> holes = new List<HoleDataEditor>();

        // Editor-only fields
        public int[] holeThresholds = new int[] { 20, 40, 60, 80 };
        public int[] snakeThresholds = new int[] { 20, 40, 60, 80 };
        public List<int> levelColorIndices = new List<int>(); // Allowed color indices for this level (maps to ColorType)
        public bool autoColorMode = false; // Manual (false) or Auto (true) color mode
        public int backgroundImageIndex = -1; // Index of background image prefab in SnakeColorLibrary (-1 = none)

        // Legacy fields for backward compatibility (only in editor JSON)
        [System.Obsolete("Use levelColorIndices instead")]
        public List<int> levelColorIds = new List<int>(); // Legacy field for backward compatibility
    }

    [Serializable]
    public class SnakeDataEditor
    {
        public int snakeId;
        public int colorIndex; // Index in ColorLibrary (maps to ColorType)
        [System.Obsolete("Use colorIndex instead")]
        public int colorId; // Legacy field for backward compatibility
        public List<GridPos> cells = new List<GridPos>(); // Ordered from tail (index 0) to head (last index)
    }

    [Serializable]
    public class HoleDataEditor
    {
        public int column; // 0..2
        public int row;    // 0..N (0 = top row)
        public int colorIndex; // Index in ColorLibrary (maps to ColorType)
        [System.Obsolete("Use colorIndex instead")]
        public int colorId; // Legacy field for backward compatibility
    }
}

