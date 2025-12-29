using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Bus-Mania PassengerColorAssigner style but for holes.
    /// Builds hole color queue using the usedColorOrder from snake allocator.
    /// Supports "add new color early if not enough holes for current colors".
    /// </summary>
    public static class HolePassengerProportionAssignerBM
    {
        public static List<HoleData> BuildHolesBusManiaStyle(
            int totalHoles,
            Dictionary<ColorType, int> holesPerColorTarget, // usually snakes per color
            List<ColorType> usedColorOrder,
            float[] boundaries01,
            int seed = -1)
        {
            if (totalHoles <= 0) return new List<HoleData>();
            if (holesPerColorTarget == null) holesPerColorTarget = new Dictionary<ColorType, int>();
            if (usedColorOrder == null) usedColorOrder = new List<ColorType>();
            if (boundaries01 == null || boundaries01.Length == 0) boundaries01 = new[] { 0.2f, 0.4f, 0.6f, 0.8f };

            var rng = (seed < 0) ? new System.Random() : new System.Random(seed);

            // Copy remaining counts (how many holes we can still place for each color)
            var remaining = new Dictionary<ColorType, int>();
            foreach (var kv in holesPerColorTarget)
                remaining[kv.Key] = kv.Value;

            // Convert boundaries to cut indices
            var cuts = boundaries01.Select(b => Mathf.Clamp(Mathf.RoundToInt(totalHoles * b), 0, totalHoles))
                                   .Distinct().OrderBy(x => x).ToList();
            if (cuts.Count == 0 || cuts[cuts.Count - 1] != totalHoles) cuts.Add(totalHoles);

            var queue = new List<ColorType>(totalHoles);

            int start = 0;
            int poolSize = Mathf.Min(4, usedColorOrder.Count); // Bus Mania holes start from first 4 colors
            if (poolSize <= 0) poolSize = usedColorOrder.Count;

            for (int stage = 0; stage < cuts.Count; stage++)
            {
                int end = cuts[stage];
                int stageCount = end - start;
                if (stageCount <= 0) continue;

                // Add new color at each stage after first (20/40/60/80)
                if (stage > 0 && poolSize < usedColorOrder.Count)
                    poolSize++;

                // Now select stageCount colors from first poolSize colors,
                // BUT: if not enough remaining among current pool, add new color early.
                for (int i = 0; i < stageCount; i++)
                {
                    // Ensure pool has at least one available color
                    ExpandPoolEarlyIfNeeded(usedColorOrder, ref poolSize, remaining);

                    var pool = usedColorOrder.Take(poolSize).ToList();
                    var pick = PickFromPoolRespectingRemaining(pool, remaining, rng);

                    // If still none found (all zeros), fallback to any color order
                    if (pick == null)
                        pick = usedColorOrder.FirstOrDefault();

                    if (pick.HasValue)
                    {
                        queue.Add(pick.Value);
                        if (remaining.ContainsKey(pick.Value))
                            remaining[pick.Value] = Mathf.Max(0, remaining[pick.Value] - 1);
                    }
                }

                // Guarantee newly added color appears at least once in this stage if stageCount > 0
                if (stage > 0 && stageCount > 0 && poolSize <= usedColorOrder.Count)
                {
                    var newColor = usedColorOrder[poolSize - 1];
                    bool hasNewColor = queue.Skip(start).Take(stageCount).Contains(newColor);

                    // Only enforce if we actually have remaining or it existed originally
                    if (!hasNewColor && holesPerColorTarget.ContainsKey(newColor) && holesPerColorTarget[newColor] > 0)
                    {
                        // Replace a random element in this stage with newColor if possible
                        int replaceIndex = rng.Next(start, start + stageCount);
                        var old = queue[replaceIndex];

                        // Return old to remaining if it was a tracked color
                        if (holesPerColorTarget.ContainsKey(old))
                            remaining[old] = remaining.ContainsKey(old) ? remaining[old] + 1 : 1;

                        queue[replaceIndex] = newColor;
                        if (remaining.ContainsKey(newColor))
                            remaining[newColor] = Mathf.Max(0, remaining[newColor] - 1);
                    }
                }

                start = end;
            }

            // Build HoleData positions row/col by index (3 columns)
            const int ColumnCount = 3;
            var holes = new List<HoleData>(queue.Count);
            for (int index = 0; index < queue.Count; index++)
            {
                int row = index / ColumnCount;
                int col = index % ColumnCount;
                holes.Add(new HoleData { row = row, column = col, colorId = (int)queue[index] });
            }

            return holes;
        }

        private static void ExpandPoolEarlyIfNeeded(
            List<ColorType> usedColorOrder,
            ref int poolSize,
            Dictionary<ColorType, int> remaining)
        {
            // If none available in current pool, expand early until we find any available remaining.
            while (poolSize < usedColorOrder.Count)
            {
                bool anyAvailable = false;
                for (int i = 0; i < poolSize; i++)
                {
                    var c = usedColorOrder[i];
                    if (remaining.ContainsKey(c) && remaining[c] > 0) { anyAvailable = true; break; }
                }
                if (anyAvailable) return;
                poolSize++;
            }
        }

        private static ColorType? PickFromPoolRespectingRemaining(
            List<ColorType> pool,
            Dictionary<ColorType, int> remaining,
            System.Random rng)
        {
            var candidates = pool.Where(c => remaining.ContainsKey(c) && remaining[c] > 0).ToList();
            if (candidates.Count == 0) return null;
            return candidates[rng.Next(0, candidates.Count)];
        }
    }
}
