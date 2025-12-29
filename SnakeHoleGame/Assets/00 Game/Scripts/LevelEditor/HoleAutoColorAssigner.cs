using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Automatically assigns colors to holes based on snake colors and threshold algorithm
    /// </summary>
    public static class HoleAutoColorAssigner
    {
        /// <summary>
        /// Builds holes list with auto-assigned colors matching snake distribution
        /// </summary>
        /// <param name="totalHoles">Total number of holes (should equal total snakes)</param>
        /// <param name="snakesPerColor">Dictionary mapping colorIndex to count of snakes with that color</param>
        /// <param name="usedColorOrder">Color order from snake assignment (must match)</param>
        /// <param name="thresholds">Percentage thresholds [20, 40, 60, 80]</param>
        /// <param name="seed">Random seed (-1 for random)</param>
        /// <returns>List of HoleData with assigned colors and positions</returns>
        public static List<HoleData> BuildHoles(
            int totalHoles,
            Dictionary<int, int> snakesPerColor,
            List<int> usedColorOrder,
            int[] thresholds,
            int seed = -1)
        {
            List<HoleData> holes = new List<HoleData>();

            if (totalHoles <= 0)
                return holes;

            if (usedColorOrder == null || usedColorOrder.Count == 0)
            {
                Debug.LogError("usedColorOrder is empty!");
                return holes;
            }

            System.Random rng = seed >= 0 ? new System.Random(seed) : new System.Random();

            // Step 1: Build hole color queue by thresholds
            List<int> holeColorQueue = new List<int>();

            int threshold20 = Mathf.RoundToInt(totalHoles * thresholds[0] / 100f);
            int threshold40 = Mathf.RoundToInt(totalHoles * thresholds[1] / 100f);
            int threshold60 = Mathf.RoundToInt(totalHoles * thresholds[2] / 100f);
            int threshold80 = Mathf.RoundToInt(totalHoles * thresholds[3] / 100f);

            int queueIndex = 0;
            int maxColors = Mathf.Min(8, usedColorOrder.Count);
            int colorsUsed = 0;

            // Bucket 0-20%: first 4 colors
            int colorsInBucket0 = Mathf.Min(4, maxColors);
            FillHoleBucket(holeColorQueue, queueIndex, threshold20, usedColorOrder, colorsInBucket0, snakesPerColor, rng);
            queueIndex = threshold20;
            colorsUsed = colorsInBucket0;

            // Bucket 20-40%: add 5th color
            if (colorsUsed < maxColors && threshold20 < threshold40)
            {
                int colorsInBucket1 = Mathf.Min(5, maxColors);
                FillHoleBucket(holeColorQueue, queueIndex, threshold40, usedColorOrder, colorsInBucket1, snakesPerColor, rng);
                queueIndex = threshold40;
                colorsUsed = colorsInBucket1;
            }

            // Bucket 40-60%: add 6th color
            if (colorsUsed < maxColors && threshold40 < threshold60)
            {
                int colorsInBucket2 = Mathf.Min(6, maxColors);
                FillHoleBucket(holeColorQueue, queueIndex, threshold60, usedColorOrder, colorsInBucket2, snakesPerColor, rng);
                queueIndex = threshold60;
                colorsUsed = colorsInBucket2;
            }

            // Bucket 60-80%: add 7th color
            if (colorsUsed < maxColors && threshold60 < threshold80)
            {
                int colorsInBucket3 = Mathf.Min(7, maxColors);
                FillHoleBucket(holeColorQueue, queueIndex, threshold80, usedColorOrder, colorsInBucket3, snakesPerColor, rng);
                queueIndex = threshold80;
                colorsUsed = colorsInBucket3;
            }

            // Bucket 80-100%: add 8th color and fill remaining
            if (threshold80 < totalHoles)
            {
                int colorsInBucket4 = Mathf.Min(8, maxColors);
                FillHoleBucket(holeColorQueue, queueIndex, totalHoles, usedColorOrder, colorsInBucket4, snakesPerColor, rng);
            }

            // Step 2: Early-add rule - ensure holes per color matches snakes per color exactly
            Dictionary<int, int> holesPerColor = new Dictionary<int, int>();
            foreach (var colorIndex in holeColorQueue)
            {
                if (!holesPerColor.ContainsKey(colorIndex))
                    holesPerColor[colorIndex] = 0;
                holesPerColor[colorIndex]++;
            }

            // Adjust if needed
            foreach (var kvp in snakesPerColor)
            {
                int colorIndex = kvp.Key;
                int requiredHoles = kvp.Value;
                int currentHoles = holesPerColor.ContainsKey(colorIndex) ? holesPerColor[colorIndex] : 0;

                if (currentHoles < requiredHoles)
                {
                    // Need more holes of this color
                    int needed = requiredHoles - currentHoles;
                    for (int i = 0; i < needed && holeColorQueue.Count < totalHoles; i++)
                    {
                        // Find a hole to replace (prefer colors that have too many)
                        for (int j = 0; j < holeColorQueue.Count; j++)
                        {
                            int existingColor = holeColorQueue[j];
                            int existingCount = holesPerColor[existingColor];
                            int requiredForExisting = snakesPerColor.ContainsKey(existingColor) ? snakesPerColor[existingColor] : 0;

                            if (existingCount > requiredForExisting)
                            {
                                holeColorQueue[j] = colorIndex;
                                holesPerColor[existingColor]--;
                                holesPerColor[colorIndex] = holesPerColor.ContainsKey(colorIndex) ? holesPerColor[colorIndex] + 1 : 1;
                                break;
                            }
                        }
                    }
                }
            }

            // Ensure we have exactly totalHoles
            while (holeColorQueue.Count < totalHoles)
            {
                // Fill with last color or first available
                int fillColor = usedColorOrder.Count > 0 ? usedColorOrder[0] : 0;
                holeColorQueue.Add(fillColor);
            }

            // Step 3: Assign positions by index (column = index % 3, row = index / 3)
            for (int index = 0; index < holeColorQueue.Count; index++)
            {
                int row = index / 3;
                int column = index % 3;
                holes.Add(new HoleData
                {
                    row = row,
                    column = column,
                    colorIndex = holeColorQueue[index]
                });
            }

            return holes;
        }

        /// <summary>
        /// Fills a bucket of holes with colors, ensuring new color appears at least once
        /// </summary>
        private static void FillHoleBucket(
            List<int> holeColorQueue,
            int startIndex,
            int endIndex,
            List<int> usedColorOrder,
            int numColors,
            Dictionary<int, int> snakesPerColor,
            System.Random rng)
        {
            int bucketSize = endIndex - startIndex;
            if (bucketSize <= 0)
                return;

            // Ensure new color appears at least once
            if (numColors > 0 && numColors <= usedColorOrder.Count)
            {
                int newColorIndex = numColors - 1;
                int newColor = usedColorOrder[newColorIndex];
                int availableForNewColor = snakesPerColor.ContainsKey(newColor) ? snakesPerColor[newColor] : 0;

                if (availableForNewColor > 0)
                {
                    holeColorQueue.Add(newColor);
                    bucketSize--;
                }
            }

            // Distribute remaining holes evenly among allowed colors
            int[] colorCounts = new int[numColors];
            int[] colorTargets = new int[numColors];

            // Calculate targets based on snake counts
            int totalSnakesInBucket = 0;
            for (int i = 0; i < numColors && i < usedColorOrder.Count; i++)
            {
                int colorIndex = usedColorOrder[i];
                colorTargets[i] = snakesPerColor.ContainsKey(colorIndex) ? snakesPerColor[colorIndex] : 0;
                totalSnakesInBucket += colorTargets[i];
            }

            // Fill remaining holes
            for (int i = 0; i < bucketSize; i++)
            {
                // Find color with minimum ratio (current/target)
                float minRatio = float.MaxValue;
                int selectedColorIdx = 0;

                for (int c = 0; c < numColors && c < usedColorOrder.Count; c++)
                {
                    int colorIndex = usedColorOrder[c];
                    int target = colorTargets[c];
                    if (target > 0)
                    {
                        float ratio = (float)colorCounts[c] / target;
                        if (ratio < minRatio)
                        {
                            minRatio = ratio;
                            selectedColorIdx = c;
                        }
                    }
                }

                int selectedColorIndex = usedColorOrder[selectedColorIdx];
                holeColorQueue.Add(selectedColorIndex);
                colorCounts[selectedColorIdx]++;
            }
        }
    }
}


