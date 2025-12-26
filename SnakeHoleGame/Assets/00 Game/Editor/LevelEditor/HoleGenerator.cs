using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Generates holes based on snake colors and arranges them in 3 columns
    /// </summary>
    public static class HoleGenerator
    {
        public static void GenerateHoles(SnakeLevelData levelData, ColorLibrary colorLibrary)
        {
            if (levelData.snakes.Count == 0 || colorLibrary.Count == 0)
                return;

            levelData.holes.Clear();

            // Count snakes per color
            Dictionary<int, int> snakesPerColor = new Dictionary<int, int>();
            foreach (var snake in levelData.snakes)
            {
                if (!snakesPerColor.ContainsKey(snake.colorId))
                    snakesPerColor[snake.colorId] = 0;
                snakesPerColor[snake.colorId]++;
            }

            // Determine color thresholds
            float[] thresholds = new float[]
            {
                levelData.holeColorThresholds.t1,
                levelData.holeColorThresholds.t2,
                levelData.holeColorThresholds.t3,
                levelData.holeColorThresholds.t4
            };

            // Calculate total holes needed
            int totalSnakes = levelData.snakes.Count;
            int maxColors = Mathf.Min(8, colorLibrary.Count);

            // Determine how many colors to use
            int numColors = 4;
            if (totalSnakes >= thresholds[3] * totalSnakes / 100f) numColors = 8;
            else if (totalSnakes >= thresholds[2] * totalSnakes / 100f) numColors = 7;
            else if (totalSnakes >= thresholds[1] * totalSnakes / 100f) numColors = 6;
            else if (totalSnakes >= thresholds[0] * totalSnakes / 100f) numColors = 5;

            numColors = Mathf.Min(numColors, maxColors);

            // Generate holes for each color
            List<HoleData> holes = new List<HoleData>();
            int columnIndex = 0;
            int rowIndex = 0;

            for (int colorId = 0; colorId < numColors; colorId++)
            {
                int holeCount = snakesPerColor.ContainsKey(colorId) ? snakesPerColor[colorId] : 0;

                // Ensure at least 1 hole per color if color is in use
                if (holeCount == 0 && colorId < numColors && snakesPerColor.ContainsKey(colorId))
                {
                    holeCount = 1;
                }

                for (int i = 0; i < holeCount; i++)
                {
                    holes.Add(new HoleData
                    {
                        colorId = colorId,
                        columnIndex = columnIndex % 3, // 3 columns: 0, 1, 2
                        rowIndex = rowIndex
                    });

                    columnIndex++;
                    if (columnIndex % 3 == 0)
                    {
                        rowIndex++;
                    }
                }
            }

            levelData.holes = holes;
        }
    }
}

