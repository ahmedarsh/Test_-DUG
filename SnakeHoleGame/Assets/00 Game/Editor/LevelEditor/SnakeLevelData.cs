using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Serializable data model for a snake level
    /// </summary>
    [Serializable]
    public class SnakeLevelData
    {
        public int width;
        public int height;
        public List<SnakeData> snakes = new List<SnakeData>();
        public List<HoleData> holes = new List<HoleData>();
        public ColorThresholds snakeColorThresholds = new ColorThresholds { t1 = 20, t2 = 40, t3 = 60, t4 = 80 };
        public ColorThresholds holeColorThresholds = new ColorThresholds { t1 = 20, t2 = 40, t3 = 60, t4 = 80 };
        public bool excludedFromInfinite = false;
    }

    [Serializable]
    public class SnakeData
    {
        public int id;
        public int colorId;
        public string direction; // "Up", "Right", "Down", "Left"
        public List<GridPoint> points = new List<GridPoint>(); // From head to tail
    }

    [Serializable]
    public class HoleData
    {
        public int colorId;
        public int columnIndex; // 0, 1, or 2
        public int rowIndex; // 0 is top row
    }

    [Serializable]
    public class GridPoint
    {
        public int x;
        public int y;

        public GridPoint(int x, int y)
        {
            this.x = x;
            this.y = y;
        }

        public Vector2Int ToVector2Int()
        {
            return new Vector2Int(x, y);
        }

        public static GridPoint FromVector2Int(Vector2Int v)
        {
            return new GridPoint(v.x, v.y);
        }
    }

    [Serializable]
    public class ColorThresholds
    {
        public float t1 = 20f; // 0-20% uses first 4 colors
        public float t2 = 40f; // 20-40% adds 5th color
        public float t3 = 60f; // 40-60% adds 6th color
        public float t4 = 80f; // 60-80% adds 7th color, 80-100% adds 8th color
    }
}

