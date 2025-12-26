using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Automatically assigns colors to snakes based on layer and threshold algorithm
    /// </summary>
    public static class SnakeAutoColorAssigner
    {
        /// <summary>
        /// Assigns colors to snakes using progressive bucket algorithm
        /// </summary>
        /// <param name="snakes">List of snake runtime data (will be modified)</param>
        /// <param name="levelColors">Allowed color IDs for this level</param>
        /// <param name="thresholds">Percentage thresholds [20, 40, 60, 80]</param>
        /// <param name="usedColorOrder">Output: The color order used (for hole assignment)</param>
        /// <param name="seed">Random seed (-1 for random)</param>
        public static void AssignSnakeColors(
            List<SnakeRuntimeData> snakes,
            List<int> levelColors,
            int[] thresholds,
            out List<int> usedColorOrder,
            int seed = -1)
        {
            usedColorOrder = new List<int>();

            if (snakes == null || snakes.Count == 0)
                return;

            if (levelColors == null || levelColors.Count < 2)
            {
                Debug.LogError("LevelColorIds must have at least 2 colors!");
                return;
            }

            int totalSnakes = snakes.Count;

            // Step 1: Compute layers for each snake
            Dictionary<int, int> snakeLayers = ComputeSnakeLayers(snakes);

            // Step 2: Shuffle levelColors into colorOrder
            System.Random rng = seed >= 0 ? new System.Random(seed) : new System.Random();
            List<int> colorOrder = new List<int>(levelColors);
            ShuffleList(colorOrder, rng);
            usedColorOrder = new List<int>(colorOrder);

            // Step 3: Sort snakes by layer ascending
            List<SnakeRuntimeData> sortedSnakes = new List<SnakeRuntimeData>(snakes);
            sortedSnakes.Sort((a, b) =>
            {
                int layerA = snakeLayers.ContainsKey(a.snakeId) ? snakeLayers[a.snakeId] : 0;
                int layerB = snakeLayers.ContainsKey(b.snakeId) ? snakeLayers[b.snakeId] : 0;
                if (layerA != layerB)
                    return layerA.CompareTo(layerB);
                // If same layer, sort by snakeId for determinism
                return a.snakeId.CompareTo(b.snakeId);
            });

            // Step 4: Calculate bucket boundaries
            int threshold20 = Mathf.RoundToInt(totalSnakes * thresholds[0] / 100f);
            int threshold40 = Mathf.RoundToInt(totalSnakes * thresholds[1] / 100f);
            int threshold60 = Mathf.RoundToInt(totalSnakes * thresholds[2] / 100f);
            int threshold80 = Mathf.RoundToInt(totalSnakes * thresholds[3] / 100f);

            // Step 5: Assign colors by progressive buckets
            int currentColorIndex = 0;
            int maxColors = Mathf.Min(8, colorOrder.Count);
            int colorsUsed = 0;

            // Bucket 0-20%: first 4 colors (or fewer if available)
            int bucket0End = threshold20;
            int colorsInBucket0 = Mathf.Min(4, maxColors);
            AssignColorsToBucket(sortedSnakes, 0, bucket0End, colorOrder, colorsInBucket0, rng);
            colorsUsed = colorsInBucket0;

            // Bucket 20-40%: add 5th color
            if (colorsUsed < maxColors && threshold20 < threshold40)
            {
                int bucket1End = threshold40;
                int colorsInBucket1 = Mathf.Min(5, maxColors);
                AssignColorsToBucket(sortedSnakes, threshold20, bucket1End, colorOrder, colorsInBucket1, rng);
                colorsUsed = colorsInBucket1;
            }

            // Bucket 40-60%: add 6th color
            if (colorsUsed < maxColors && threshold40 < threshold60)
            {
                int bucket2End = threshold60;
                int colorsInBucket2 = Mathf.Min(6, maxColors);
                AssignColorsToBucket(sortedSnakes, threshold40, bucket2End, colorOrder, colorsInBucket2, rng);
                colorsUsed = colorsInBucket2;
            }

            // Bucket 60-80%: add 7th color
            if (colorsUsed < maxColors && threshold60 < threshold80)
            {
                int bucket3End = threshold80;
                int colorsInBucket3 = Mathf.Min(7, maxColors);
                AssignColorsToBucket(sortedSnakes, threshold60, bucket3End, colorOrder, colorsInBucket3, rng);
                colorsUsed = colorsInBucket3;
            }

            // Bucket 80-100%: add 8th color and fill remaining
            if (threshold80 < totalSnakes)
            {
                int colorsInBucket4 = Mathf.Min(8, maxColors);
                AssignColorsToBucket(sortedSnakes, threshold80, totalSnakes, colorOrder, colorsInBucket4, rng);
            }
        }

        /// <summary>
        /// Computes layer for each snake based on draw order (deterministic)
        /// TODO: Refine to use intersection/adjacency conflicts for better layering
        /// </summary>
        private static Dictionary<int, int> ComputeSnakeLayers(List<SnakeRuntimeData> snakes)
        {
            Dictionary<int, int> layers = new Dictionary<int, int>();

            // For now, use snakeId as layer (older snakes = lower ID = lower layer)
            // This is deterministic and can be refined later
            foreach (var snake in snakes)
            {
                layers[snake.snakeId] = snake.snakeId;
            }

            return layers;
        }

        /// <summary>
        /// Assigns colors to snakes in a bucket, ensuring even distribution
        /// </summary>
        private static void AssignColorsToBucket(
            List<SnakeRuntimeData> snakes,
            int startIndex,
            int endIndex,
            List<int> colorOrder,
            int numColors,
            System.Random rng)
        {
            if (startIndex >= endIndex || numColors <= 0)
                return;

            int bucketSize = endIndex - startIndex;
            if (bucketSize <= 0)
                return;

            // Shuffle snakes within bucket for randomness
            List<SnakeRuntimeData> bucketSnakes = new List<SnakeRuntimeData>();
            for (int i = startIndex; i < endIndex && i < snakes.Count; i++)
            {
                bucketSnakes.Add(snakes[i]);
            }
            ShuffleList(bucketSnakes, rng);

            // Initialize color counts array
            int[] colorCounts = new int[numColors];
            for (int i = 0; i < numColors; i++)
            {
                colorCounts[i] = 0;
            }

            // Ensure new color appears at least once if this is a new bucket
            if (numColors > 0 && bucketSize > 0)
            {
                int newColorIndex = numColors - 1;
                if (newColorIndex < colorOrder.Count && bucketSize > 0 && bucketSnakes.Count > 0)
                {
                    // Assign new color to first snake in bucket
                    int newColor = colorOrder[newColorIndex];
                    bucketSnakes[0].colorId = newColor;
                    // Update count
                    int colorIdx = colorOrder.IndexOf(newColor);
                    if (colorIdx >= 0 && colorIdx < numColors)
                    {
                        colorCounts[colorIdx]++;
                    }
                }
            }

            // Count already assigned (from new color rule) - skip, already counted above

            // Assign remaining snakes to balance counts
            for (int i = 0; i < bucketSnakes.Count; i++)
            {
                if (bucketSnakes[i].colorId < 0)
                {
                    // Find color with minimum count
                    int minCount = int.MaxValue;
                    int selectedColorIdx = 0;
                    for (int c = 0; c < numColors; c++)
                    {
                        if (colorCounts[c] < minCount)
                        {
                            minCount = colorCounts[c];
                            selectedColorIdx = c;
                        }
                    }

                    bucketSnakes[i].colorId = colorOrder[selectedColorIdx];
                    colorCounts[selectedColorIdx]++;
                }
            }
        }

        /// <summary>
        /// Shuffles a list using Fisher-Yates algorithm
        /// </summary>
        private static void ShuffleList<T>(List<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }
    }
}

