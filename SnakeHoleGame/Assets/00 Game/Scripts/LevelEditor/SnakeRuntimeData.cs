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
        public int colorId;
        public List<GridPos> cells = new List<GridPos>(); // Ordered from head (index 0) to tail (last index)

        public GridPos Head => cells.Count > 0 ? cells[0] : default;
        public GridPos Tail => cells.Count > 0 ? cells[cells.Count - 1] : default;
        public int Length => cells.Count;
        public bool IsValid => cells.Count >= 2; // At least head and tail

        public SnakeRuntimeData(int snakeId, int colorId)
        {
            this.snakeId = snakeId;
            this.colorId = colorId;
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

