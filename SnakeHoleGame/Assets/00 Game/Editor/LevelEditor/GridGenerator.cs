using UnityEditor;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Handles grid visualization using Handles (for SceneView)
    /// </summary>
    public class GridGenerator
    {
        private const float DOT_SIZE = 0.1f;
        private const float GRID_SPACING = 1f;

        public void DrawGrid(int width, int height)
        {
            // Use Handles instead of Gizmos for SceneView drawing
            Handles.color = Color.gray;
            
            // Draw grid dots
            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    Vector3 pos = new Vector3(x * GRID_SPACING, y * GRID_SPACING, 0);
                    Handles.DrawSolidDisc(pos, Vector3.forward, DOT_SIZE);
                }
            }

            // Draw grid lines (optional, for better visibility)
            Handles.color = new Color(0.5f, 0.5f, 0.5f, 0.3f);
            for (int x = 0; x <= width; x++)
            {
                Vector3 start = new Vector3(x * GRID_SPACING, 0, 0);
                Vector3 end = new Vector3(x * GRID_SPACING, height * GRID_SPACING, 0);
                Handles.DrawLine(start, end);
            }

            for (int y = 0; y <= height; y++)
            {
                Vector3 start = new Vector3(0, y * GRID_SPACING, 0);
                Vector3 end = new Vector3(width * GRID_SPACING, y * GRID_SPACING, 0);
                Handles.DrawLine(start, end);
            }
        }

        public Vector2Int WorldToGrid(Vector3 worldPos)
        {
            int x = Mathf.RoundToInt(worldPos.x / GRID_SPACING);
            int y = Mathf.RoundToInt(worldPos.y / GRID_SPACING);
            return new Vector2Int(x, y);
        }

        public Vector3 GridToWorld(Vector2Int gridPos)
        {
            return new Vector3(gridPos.x * GRID_SPACING, gridPos.y * GRID_SPACING, 0);
        }
    }
}

