using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Minimal gameplay data model (V2 format)
    /// Contains ONLY data needed for gameplay runtime
    /// No editor-only fields, no thresholds, no legacy fields
    /// </summary>
    [Serializable]
    public class SnakeHoleLevelDataGameplay
    {
        public int rows;
        public int cols;
        public float cellSize = 1f;
        public float gap = 0.1f;
        public List<SnakeDataGameplay> snakes = new List<SnakeDataGameplay>();
        public List<WallDataGameplay> walls = new List<WallDataGameplay>();
        public List<HoleDataGameplay> holes = new List<HoleDataGameplay>();
    }

    [Serializable]
    public class SnakeDataGameplay
    {
        public int si;
        public int ci; // Index in ColorLibrary (maps to ColorType)
        public List<GridPosGameplay> cells = new List<GridPosGameplay>(); // Ordered from tail (index 0) to head (last index)
    }

    [Serializable]
    public class HoleDataGameplay
    {
        public int c; // 0..2
        public int r;    // 0..N (0 = top row)
        public int ci; // Index in ColorLibrary (maps to ColorType)
    }

    [Serializable]
    public class WallDataGameplay
    {
        public int r;
        public int c;
    }

    [Serializable]
    public class GridPosGameplay
    {
        public int r;
        public int c;
    }
}

