using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Algorithm for auto-assigning colors to snakes based on layer/complexity
    /// </summary>
    public static class SnakeColorAssigner
    {
        public static void AssignColors(SnakeLevelData levelData, ColorLibrary colorLibrary)
        {
            if (levelData.snakes.Count == 0 || colorLibrary.Count == 0)
                return;

            // Calculate snake layers (simplified: based on overlap/intersection)
            List<SnakeLayerInfo> snakeLayers = CalculateSnakeLayers(levelData);

            // Sort by layer
            snakeLayers = snakeLayers.OrderBy(s => s.layer).ThenBy(s => s.snakeId).ToList();

            // Determine color thresholds
            float[] thresholds = new float[]
            {
                levelData.snakeColorThresholds.t1,
                levelData.snakeColorThresholds.t2,
                levelData.snakeColorThresholds.t3,
                levelData.snakeColorThresholds.t4
            };

            // Assign colors
            int totalSnakes = levelData.snakes.Count;
            int colorIndex = 0;
            int maxColors = Mathf.Min(8, colorLibrary.Count);

            for (int i = 0; i < snakeLayers.Count; i++)
            {
                float percent = (float)i / totalSnakes * 100f;
                int snakeId = snakeLayers[i].snakeId;

                // Determine how many colors to use based on percentage
                int numColors = 4; // Base: first 4 colors
                if (percent >= thresholds[3]) numColors = 8; // 80-100%
                else if (percent >= thresholds[2]) numColors = 7; // 60-80%
                else if (percent >= thresholds[1]) numColors = 6; // 40-60%
                else if (percent >= thresholds[0]) numColors = 5; // 20-40%

                numColors = Mathf.Min(numColors, maxColors);

                // Assign color from available pool
                var snake = levelData.snakes.FirstOrDefault(s => s.id == snakeId);
                if (snake != null)
                {
                    snake.colorId = colorIndex % numColors;
                    colorIndex++;
                }
            }
        }

        private static List<SnakeLayerInfo> CalculateSnakeLayers(SnakeLevelData levelData)
        {
            List<SnakeLayerInfo> layers = new List<SnakeLayerInfo>();

            foreach (var snake in levelData.snakes)
            {
                int layer = 0;

                // Simple heuristic: count how many other snakes this snake overlaps with
                HashSet<Vector2Int> snakeCells = new HashSet<Vector2Int>();
                foreach (var point in snake.points)
                {
                    snakeCells.Add(new Vector2Int(point.x, point.y));
                }

                foreach (var otherSnake in levelData.snakes)
                {
                    if (otherSnake.id == snake.id) continue;

                    foreach (var point in otherSnake.points)
                    {
                        if (snakeCells.Contains(new Vector2Int(point.x, point.y)))
                        {
                            layer++;
                            break; // Count each overlapping snake once
                        }
                    }
                }

                layers.Add(new SnakeLayerInfo { snakeId = snake.id, layer = layer });
            }

            return layers;
        }

        private class SnakeLayerInfo
        {
            public int snakeId;
            public int layer;
        }
    }
}

