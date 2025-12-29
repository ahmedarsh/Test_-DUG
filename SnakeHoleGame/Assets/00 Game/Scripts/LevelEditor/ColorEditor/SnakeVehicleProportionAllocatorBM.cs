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
    public static class SnakeVehicleProportionAllocatorBM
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

                AssignBucket(basicSnakes, shuffled, baseColorCount, library.snakeProportionBoundariesBasic, rng, result.counts);
                AssignBucket(specialSnakes, shuffled, baseColorCount, library.snakeProportionBoundariesSpecial, rng, result.counts);
            }
            else
            {
                // Old config boundaries (0.2/0.4/0.6/0.8)
                var boundaries = (library.snakeProportionBoundariesOld != null && library.snakeProportionBoundariesOld.Length > 0)
                    ? library.snakeProportionBoundariesOld
                    : new[] { 0.2f, 0.4f, 0.6f, 0.8f };

                AssignOld(snakesSortedByLayer, shuffled, baseColorCount, boundaries, rng, result.counts);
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
            Dictionary<ColorType, int> counts)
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
                AssignRangeEvenRandom(snakes, start, end, available, mustIncludeNewColor: (b > 0), rng, counts);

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
            Dictionary<ColorType, int> counts)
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
                AssignRangeEvenRandom(snakes, start, end, available, mustIncludeNewColor: (i > 0), rng, counts);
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
                AssignRangeEvenRandom(snakes, maxCovered, total, available, mustIncludeNewColor: false, rng, counts);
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
            Dictionary<ColorType, int> counts)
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
                var color = assignment[i];
                snake.ColorIndex = (int)color;

                if (!counts.ContainsKey(color)) counts[color] = 0;
                counts[color]++;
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
    }
}
