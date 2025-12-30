using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Serializable data model for Snake Hole level
    /// Updated to group snakes as entities and include holes
    /// </summary>
    [Serializable]
    public class SnakeHoleLevelData
    {
        public int rows;
        public int cols;
        public float cellSize = 1f;
        public float gap = 0.1f;
        public List<SnakeData> snakes = new List<SnakeData>();
        public List<WallData> walls = new List<WallData>();
        public List<HoleData> holes = new List<HoleData>();
        public int[] holeThresholds = new int[] { 20, 40, 60, 80 };
        public int[] snakeThresholds = new int[] { 20, 40, 60, 80 };
        public List<int> levelColorIndices = new List<int>(); // Allowed color indices for this level (maps to ColorType)
        [System.Obsolete("Use levelColorIndices instead")]
        public List<int> levelColorIds = new List<int>(); // Legacy field for backward compatibility
        public bool autoColorMode = false; // Manual (false) or Auto (true) color mode
        public int backgroundImageIndex = -1; // Index of background image prefab in SnakeColorLibrary (-1 = none)
    }

    [Serializable]
    public class SnakeData
    {
        public int snakeId;
        public int colorIndex; // Index in ColorLibrary (maps to ColorType)
        [System.Obsolete("Use colorIndex instead")]
        public int colorId; // Legacy field for backward compatibility
        public List<GridPos> cells = new List<GridPos>(); // Ordered from tail (index 0) to head (last index)
    }

    [Serializable]
    public class WallData
    {
        public int row;
        public int col;
    }

    [Serializable]
    public class HoleData
    {
        public int column; // 0..2
        public int row;    // 0..N (0 = top row)
        public int colorIndex; // Index in ColorLibrary (maps to ColorType)
        [System.Obsolete("Use colorIndex instead")]
        public int colorId; // Legacy field for backward compatibility
    }
}

