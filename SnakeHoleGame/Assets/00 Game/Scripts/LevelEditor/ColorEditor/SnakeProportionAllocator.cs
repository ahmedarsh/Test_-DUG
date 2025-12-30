using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Bus-Mania style vehicle proportion allocator but for snakes.
    /// Uses SnakeGridManager.SnakesSortedByLayer.
    /// </summary>
    public static class SnakeProportionAllocator
    {
        public struct Result
        {
            public List<ColorType> usedColorOrder; // shuffled designer-selected colors
            public Dictionary<ColorType, int> counts; // debug
        }

        public static Result AssignSnakeColorsBusManiaStyle(
            List<SnakeGroup> snakesSortedByLayer,
            List<ColorType> selectedColors,
            SnakeColorLibrary library,
            SnakeGridManager gridManager = null,
            int seed = -1)
        {
            if (snakesSortedByLayer == null) throw new ArgumentNullException(nameof(snakesSortedByLayer));
            if (library == null) throw new ArgumentNullException(nameof(library));

            var result = new Result
            {
                usedColorOrder = new List<ColorType>(),
                counts = new Dictionary<ColorType, int>()
            };

            if (snakesSortedByLayer.Count == 0 || selectedColors == null || selectedColors.Count == 0)
                return result;

            // Shuffle designer colors (Bus Mania step 2)
            var rng = (seed < 0) ? new System.Random() : new System.Random(seed);
            var shuffled = selectedColors.Distinct().ToList();
            Shuffle(shuffled, rng);

            result.usedColorOrder = new List<ColorType>(shuffled);

            // Ensure baseColorCount is valid
            int baseColorCount = Mathf.Clamp(library.baseColorCount, 1, shuffled.Count);

            // New vs Old configuration
            if (library.configurationType == ConfigurationType.NewConfiguration &&
                library.snakeProportionBoundariesBasic != null && library.snakeProportionBoundariesBasic.Length > 0 &&
                library.snakeProportionBoundariesSpecial != null && library.snakeProportionBoundariesSpecial.Length > 0)
            {
                // Split list deterministically: first baseColorSplit are "basic"
                int total = snakesSortedByLayer.Count;
                int basicCount = Mathf.Clamp(Mathf.RoundToInt(total * library.baseColorSplit), 0, total);
                int specialCount = total - basicCount;

                var basicSnakes = snakesSortedByLayer.Take(basicCount).ToList();
                var specialSnakes = snakesSortedByLayer.Skip(basicCount).Take(specialCount).ToList();

                AssignBucket(basicSnakes, shuffled, baseColorCount, library.snakeProportionBoundariesBasic, rng, result.counts, gridManager, library);
                AssignBucket(specialSnakes, shuffled, baseColorCount, library.snakeProportionBoundariesSpecial, rng, result.counts, gridManager, library);
            }
            else
            {
                // Old config boundaries (0.2/0.4/0.6/0.8)
                var boundaries = (library.snakeProportionBoundariesOld != null && library.snakeProportionBoundariesOld.Length > 0)
                    ? library.snakeProportionBoundariesOld
                    : new[] { 0.2f, 0.4f, 0.6f, 0.8f };

                AssignOld(snakesSortedByLayer, shuffled, baseColorCount, boundaries, rng, result.counts, gridManager, library);
            }

            
            return result;
        }

        // -------------------------
        // Old configuration behavior
        // -------------------------
        private static void AssignOld(
            List<SnakeGroup> snakes,
            List<ColorType> shuffledColors,
            int baseColorCount,
            float[] boundaries,
            System.Random rng,
            Dictionary<ColorType, int> counts,
            SnakeGridManager gridManager,
            SnakeColorLibrary library)
        {
            int total = snakes.Count;

            // Convert boundary percentages to index ranges
            // Example: 0-20%, 20-40%, 40-60%, 60-80%, 80-100%
            var cut = new List<int>();
            for (int i = 0; i < boundaries.Length; i++)
            {
                cut.Add(Mathf.Clamp(Mathf.RoundToInt(total * boundaries[i]), 0, total));
            }
            cut = cut.Distinct().OrderBy(x => x).ToList();
            if (cut.Count == 0 || cut[cut.Count - 1] != total) cut.Add(total);

            int start = 0;
            int colorPoolSize = baseColorCount;

            // Bucket 0 uses first baseColorCount (or first 4 in your design; but baseColorCount is Bus Mania style)
            for (int b = 0; b < cut.Count; b++)
            {
                int end = cut[b];
                if (end <= start) continue;

                // At bucket boundaries we "add one new color" (Bus Mania add at 20/40/60/80)
                // Bucket 0: keep base pool
                if (b > 0 && colorPoolSize < shuffledColors.Count)
                    colorPoolSize++;

                var available = shuffledColors.Take(colorPoolSize).ToList();
                AssignRangeEvenRandom(snakes, start, end, available, mustIncludeNewColor: (b > 0), rng, counts, gridManager, library);

                start = end;
            }
        }

        // -------------------------
        // New configuration behavior
        // boundaries as Vector2 ranges
        // -------------------------
        private static void AssignBucket(
            List<SnakeGroup> snakes,
            List<ColorType> shuffledColors,
            int baseColorCount,
            Vector2[] ranges01,
            System.Random rng,
            Dictionary<ColorType, int> counts,
            SnakeGridManager gridManager,
            SnakeColorLibrary library)
        {
            if (snakes == null || snakes.Count == 0) return;

            int total = snakes.Count;
            int colorPoolSize = baseColorCount;

            // Interpret each Vector2 as [min,max] normalized, like Bus Mania new config
            for (int i = 0; i < ranges01.Length; i++)
            {
                int start = Mathf.Clamp(Mathf.RoundToInt(ranges01[i].x * total), 0, total);
                int end = Mathf.Clamp(Mathf.RoundToInt(ranges01[i].y * total), 0, total);

                if (end <= start) continue;

                // After first range, add new color if available
                if (i > 0 && colorPoolSize < shuffledColors.Count)
                    colorPoolSize++;

                var available = shuffledColors.Take(colorPoolSize).ToList();
                AssignRangeEvenRandom(snakes, start, end, available, mustIncludeNewColor: (i > 0), rng, counts, gridManager, library);
            }

            // Safety: If ranges don't cover full list, fill remaining
            int maxCovered = 0;
            foreach (var r in ranges01)
            {
                int end = Mathf.Clamp(Mathf.RoundToInt(r.y * total), 0, total);
                maxCovered = Mathf.Max(maxCovered, end);
            }

            if (maxCovered < total)
            {
                var available = shuffledColors.Take(colorPoolSize).ToList();
                AssignRangeEvenRandom(snakes, maxCovered, total, available, mustIncludeNewColor: false, rng, counts, gridManager, library);
            }
        }

        // Core distribution: random + balanced + must include newly introduced color at least once (if range has size)
        private static void AssignRangeEvenRandom(
            List<SnakeGroup> snakes,
            int start,
            int end,
            List<ColorType> availableColors,
            bool mustIncludeNewColor,
            System.Random rng,
            Dictionary<ColorType, int> counts,
            SnakeGridManager gridManager,
            SnakeColorLibrary library)
        {
            int rangeCount = end - start;
            if (rangeCount <= 0 || availableColors == null || availableColors.Count == 0)
                return;

            // Build assignment list of size rangeCount, balanced distribution across availableColors
            var assignment = BuildBalancedList(rangeCount, availableColors, rng);

            // If must include new color: ensure last color in availableColors appears at least once
            if (mustIncludeNewColor && rangeCount > 0)
            {
                var newColor = availableColors[availableColors.Count - 1];
                if (!assignment.Contains(newColor))
                {
                    // force replace a random element
                    int replaceIndex = rng.Next(0, assignment.Count);
                    assignment[replaceIndex] = newColor;
                }
            }

            // Apply to snakes
            for (int i = 0; i < rangeCount; i++)
            {
                var snake = snakes[start + i];
                var colorType = assignment[i];
                
                // Convert ColorType to colorIndex using library
                int colorIndex = library != null ? library.GetIndex(colorType) : (int)colorType;
                
                // Assign to SnakeGroup
                snake.ColorIndex = colorIndex;

                // Update runtime data (single source of truth) via gridManager
                if (gridManager != null)
                {
                    gridManager.SetSnakeColorIndex(snake.SnakeId, colorIndex);
                }

                if (!counts.ContainsKey(colorType)) counts[colorType] = 0;
                counts[colorType]++;
            }
        }

        private static List<ColorType> BuildBalancedList(int count, List<ColorType> colors, System.Random rng)
        {
            // Start with even distribution: repeat colors
            var list = new List<ColorType>(count);
            int c = colors.Count;
            for (int i = 0; i < count; i++)
                list.Add(colors[i % c]);

            // Shuffle
            Shuffle(list, rng);
            return list;
        }

        private static void Shuffle<T>(IList<T> list, System.Random rng)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        /// <summary>
        /// Bus Mania-style hole color index list generation (PassengerColorAssigner logic)
        /// Takes snake colors and generates hole colors using boundary-based bucket distribution
        /// </summary>
        public static List<int> GenerateHoleColorIndexListBusManiaStyle(
            List<SnakeGroup> snakesSortedByLayer,
            float[] passengerBoundaries,
            int baseColorCount,
            SnakeColorLibrary library,
            List<ColorType> usedColorOrder,
            System.Random rng)
        {
            if (snakesSortedByLayer == null || snakesSortedByLayer.Count == 0)
                return new List<int>();

            if (library == null)
                throw new ArgumentNullException(nameof(library));

            if (usedColorOrder == null || usedColorOrder.Count == 0)
                throw new ArgumentException("usedColorOrder must not be empty", nameof(usedColorOrder));

            // A) Build raw "passengerColors" list: one color per snake (from snake.ColorIndex -> ColorType)
            List<ColorType> passengerColors = new List<ColorType>();
            foreach (var snake in snakesSortedByLayer)
            {
                if (snake.ColorIndex >= 0)
                {
                    ColorType colorType = library.GetColorTypeByIndex(snake.ColorIndex);
                    passengerColors.Add(colorType);
                }
            }

            int totalColors = passengerColors.Count;
            if (totalColors == 0)
                return new List<int>();

            // B) Split passengerColors into buckets using boundaries (like Bus Mania GeneratePassengerColorsList)
            List<List<ColorType>> buckets = new List<List<ColorType>>();
            
            if (passengerBoundaries == null || passengerBoundaries.Length == 0)
                passengerBoundaries = new[] { 0.2f, 0.4f, 0.6f, 0.8f };

            int sortingIndex = 0;
            float prevBoundary = 0f;

            for (int i = 0; i < passengerBoundaries.Length; i++)
            {
                float newBoundary = prevBoundary > 0
                    ? passengerBoundaries[i] - prevBoundary
                    : passengerBoundaries[i];

                int vInProportionBoundary = Mathf.RoundToInt(totalColors * newBoundary);

                List<ColorType> bucket = new List<ColorType>();
                for (int j = 0; j < vInProportionBoundary; j++)
                {
                    if (totalColors > sortingIndex)
                    {
                        bucket.Add(passengerColors[sortingIndex]);
                        sortingIndex++;
                    }
                }
                
                // Shuffle bucket colors
                Shuffle(bucket, rng);
                if (bucket.Count > 0)
                    buckets.Add(bucket);

                prevBoundary = passengerBoundaries[i];
            }

            // Add remaining colors as final bucket
            int remainingVS = totalColors - sortingIndex;
            if (remainingVS > 0)
            {
                List<ColorType> finalBucket = new List<ColorType>();
                for (int j = 0; j < remainingVS; j++)
                {
                    finalBucket.Add(passengerColors[sortingIndex]);
                    sortingIndex++;
                }
                Shuffle(finalBucket, rng);
                buckets.Add(finalBucket);
            }

            // C) Bus Mania step: Sort passengers by color, then distribute per bucket
            // Group passengerColors by color type (like SortPassengersByColor)
            // Build uniqueColors from all colors that appear in passengerColors
            Dictionary<ColorType, List<ColorType>> uniqueColors = new Dictionary<ColorType, List<ColorType>>();
            foreach (var color in passengerColors.Distinct())
            {
                uniqueColors[color] = passengerColors.Where(c => c == color).ToList();
            }

            // For each bucket i, use first (baseColorCount + i) colors from usedColorOrder
            List<List<ColorType>> finalBuckets = new List<List<ColorType>>();
            for (int i = 0; i < buckets.Count; i++)
            {
                int colorIndex = Mathf.Min(baseColorCount + i, usedColorOrder.Count);
                List<ColorType> colorsToUse = usedColorOrder.Take(colorIndex).ToList();
                Shuffle(colorsToUse, rng);

                // Distribute bucket colors using AddColorsToListNew logic
                List<ColorType> finalBucket = AddColorsToListNew(buckets[i], colorsToUse, uniqueColors, rng);
                finalBuckets.Add(finalBucket);
            }

            // Add remaining colors to last bucket (like AddRemainingColorsToLastSorting)
            foreach (var kvp in uniqueColors)
            {
                while (kvp.Value.Count > 0)
                {
                    if (finalBuckets.Count == 0)
                    {
                        finalBuckets.Add(new List<ColorType>());
                    }
                    finalBuckets[finalBuckets.Count - 1].Add(kvp.Value[0]);
                    kvp.Value.RemoveAt(0);
                }
            }

            // D) Flatten all buckets into final list of color indices
            List<int> holeColorIndices = new List<int>();
            foreach (var bucket in finalBuckets)
            {
                foreach (var colorType in bucket)
                {
                    int colorIndex = library.GetIndex(colorType);
                    holeColorIndices.Add(colorIndex);
                }
            }

            return holeColorIndices;
        }

        // Helper: Bus Mania AddColorsToListNew logic
        private static List<ColorType> AddColorsToListNew(
            List<ColorType> targetColors,
            List<ColorType> colorsToUse,
            Dictionary<ColorType, List<ColorType>> uniqueColors,
            System.Random rng)
        {
            int totalVeh = targetColors.Count;
            List<ColorType> colorsOnVehList = new List<ColorType>();
            
            if (colorsToUse == null || colorsToUse.Count == 0)
            {
                Debug.LogWarning("[SnakeVehicleProportionAllocatorBM] AddColorsToListNew: colorsToUse is empty, returning targetColors as-is");
                return new List<ColorType>(targetColors);
            }
            
            int colorPerVeh = Mathf.RoundToInt((float)totalVeh / colorsToUse.Count);
            int remaining = totalVeh;

            // Assign colors from uniqueColors to vehicles
            for (int i = 0; i < colorsToUse.Count; i++)
            {
                ColorType colorType = colorsToUse[i];
                if (!uniqueColors.ContainsKey(colorType))
                {
                    // Color not in uniqueColors - skip (shouldn't happen if passengerColors matches usedColorOrder)
                    continue;
                }

                int availableCount = uniqueColors[colorType].Count;
                int count = Mathf.Min(colorPerVeh, availableCount);

                for (int j = 0; j < count; j++)
                {
                    if (uniqueColors[colorType].Count > 0)
                    {
                        colorsOnVehList.Add(uniqueColors[colorType][0]);
                        uniqueColors[colorType].RemoveAt(0);
                    }
                }

                remaining -= count;
            }

            // Refill remaining slots strictly using available colors
            if (remaining > 0)
            {
                RefillRemainingColors(remaining, colorsToUse, colorsOnVehList, uniqueColors, rng);
            }

            Shuffle(colorsOnVehList, rng);
            return colorsOnVehList;
        }

        // Helper: Bus Mania RefillRemainingColors logic
        private static void RefillRemainingColors(
            int remaining,
            List<ColorType> colorsToUse,
            List<ColorType> colorsOnVehList,
            Dictionary<ColorType, List<ColorType>> uniqueColors,
            System.Random rng)
        {
            int addedCount = 0;

            for (int i = 0; i < remaining; i++)
            {
                bool colorAdded = false;

                foreach (var colorType in colorsToUse)
                {
                    if (uniqueColors.ContainsKey(colorType) && uniqueColors[colorType].Count > 0)
                    {
                        colorsOnVehList.Add(uniqueColors[colorType][0]);
                        uniqueColors[colorType].RemoveAt(0);
                        addedCount++;
                        colorAdded = true;
                        break;
                    }
                }

                if (!colorAdded)
                {
                    Debug.LogWarning("Unable to fill remaining slots. Insufficient colors available in uniqueColors.");
                    break;
                }

                if (addedCount >= remaining) break;
            }

            if (addedCount < remaining)
            {
                Debug.LogWarning($"{remaining - addedCount} slots could not be filled due to insufficient colors in uniqueColors.");
            }
        }
    }
}
