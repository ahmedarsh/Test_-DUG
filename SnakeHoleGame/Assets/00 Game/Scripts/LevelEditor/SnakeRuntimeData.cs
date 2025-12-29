using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Runtime data structure for a complete snake entity
    /// Stores ordered cells from head to tail
    /// </summary>
    [System.Serializable]
    public class SnakeRuntimeData
    {
        public int snakeId;
        public int colorIndex = -1; // Index in ColorLibrary (maps to ColorType). -1 = unassigned
        [System.Obsolete("Use colorIndex instead")]
        public int colorId // Legacy property for backward compatibility
        {
            get => colorIndex;
            set => colorIndex = value;
        }
        public List<GridPos> cells = new List<GridPos>(); // Ordered from tail (index 0) to head (last index)

        public GridPos Head => cells.Count > 0 ? cells[cells.Count - 1] : default; // Last cell is head
        public GridPos Tail => cells.Count > 0 ? cells[0] : default; // First cell is tail
        public int Length => cells.Count;
        public bool IsValid => cells.Count >= 2; // At least tail and head

        public SnakeRuntimeData(int snakeId, int colorIndex)
        {
            this.snakeId = snakeId;
            this.colorIndex = colorIndex;
            this.cells = new List<GridPos>();
        }

        [System.Obsolete("Use constructor with colorIndex instead")]
        public SnakeRuntimeData(int snakeId, int colorId, bool legacy)
        {
            this.snakeId = snakeId;
            this.colorIndex = colorId;
            this.cells = new List<GridPos>();
        }
    }

    [System.Serializable]
    public class GridPos
    {
        public int row;
        public int col;

        public GridPos(int row, int col)
        {
            this.row = row;
            this.col = col;
        }

        public Vector2Int ToVector2Int()
        {
            return new Vector2Int(col, row);
        }

        public static GridPos FromVector2Int(Vector2Int v)
        {
            return new GridPos(v.y, v.x);
        }

        public override bool Equals(object obj)
        {
            if (obj is GridPos other)
            {
                return row == other.row && col == other.col;
            }
            return false;
        }

        public override int GetHashCode()
        {
            return row * 1000 + col;
        }

        public static bool operator ==(GridPos a, GridPos b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (ReferenceEquals(a, null) || ReferenceEquals(b, null)) return false;
            return a.row == b.row && a.col == b.col;
        }

        public static bool operator !=(GridPos a, GridPos b)
        {
            return !(a == b);
        }
    }
}

