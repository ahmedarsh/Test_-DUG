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
        /// Sentinel value indicating a snake has not been assigned a color yet
        /// </summary>
        public const int UNASSIGNED_COLOR_INDEX = -1;
        /// <summary>
        /// Assigns colors to snakes using progressive bucket algorithm
        /// </summary>
        /// <param name="snakes">List of snake runtime data (will be modified)</param>
        /// <param name="levelColors">Allowed color indices for this level (maps to ColorType)</param>
        /// <param name="thresholds">Percentage thresholds [20, 40, 60, 80]</param>
        /// <param name="usedColorOrder">Output: The color order used (for hole assignment)</param>
        /// <param name="gridManager">Grid manager for querying cells, walls, and snake positions</param>
        /// <param name="seed">Random seed (-1 for random)</param>
        public static void AssignSnakeColors(
            List<SnakeRuntimeData> snakes,
            List<int> levelColors,
            int[] thresholds,
            out List<int> usedColorOrder,
            SnakeGridManager gridManager = null,
            int seed = -1)
        {
            usedColorOrder = new List<int>();

            if (snakes == null || snakes.Count == 0)
                return;

            if (levelColors == null || levelColors.Count < 2)
            {
                Debug.LogError("LevelColorIndices must have at least 2 colors!");
                return;
            }

            int totalSnakes = snakes.Count;

            // Step 1: Compute layers using SnakeGroup-based system
            if (gridManager != null)
            {
                gridManager.ComputeSnakeLayers(null);
            }

            // Step 1b: Build layer dictionary from SnakeGroups for sorting
            Dictionary<int, int> snakeLayers = new Dictionary<int, int>();
            if (gridManager != null && gridManager.SnakesSortedByLayer != null)
            {
                foreach (var snakeGroup in gridManager.SnakesSortedByLayer)
                {
                    snakeLayers[snakeGroup.SnakeId] = snakeGroup.layerId;
                }
            }
            else
            {
                // Fallback: use old method if gridManager not available
                snakeLayers = ComputeSnakeLayers(snakes, gridManager);
            }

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

            // Debug: Log color distribution and layer info
            Dictionary<int, int> colorCounts = new Dictionary<int, int>();
            foreach (var snake in snakes)
            {
                if (!colorCounts.ContainsKey(snake.colorIndex))
                    colorCounts[snake.colorIndex] = 0;
                colorCounts[snake.colorIndex]++;
            }

            Debug.Log($"[SnakeAutoColorAssigner] Assigned colors to {snakes.Count} snakes:");
            foreach (var kvp in colorCounts.OrderBy(k => k.Key))
            {
                Debug.Log($"  ColorIndex {kvp.Key}: {kvp.Value} snakes");
            }

            // Log detailed assignment per snake
            Debug.Log($"[SnakeAutoColorAssigner] Detailed assignment:");
            foreach (var snake in snakes.OrderBy(s => snakeLayers.ContainsKey(s.snakeId) ? snakeLayers[s.snakeId] : int.MaxValue))
            {
                int layer = snakeLayers.ContainsKey(snake.snakeId) ? snakeLayers[snake.snakeId] : int.MaxValue;
                string layerStr = layer == int.MaxValue ? "∞" : layer.ToString();
                GridPos head = snake.Head;
                
                // Try to get additional info from SnakeGroup if available
                string directionStr = "N/A";
                if (gridManager != null && gridManager.SnakesSortedByLayer != null)
                {
                    var snakeGroup = gridManager.SnakesSortedByLayer.FirstOrDefault(sg => sg.SnakeId == snake.snakeId);
                    if (snakeGroup != null)
                    {
                        directionStr = snakeGroup.Direction.ToString();
                    }
                }
                
                Debug.Log($"  Snake {snake.snakeId}: LayerId={layerStr}, ColorIndex={snake.colorIndex}, Head=({head.row},{head.col}), Direction={directionStr}");
            }
        }

        /// <summary>
        /// Computes layer for each snake based on exit-path blocking
        /// Snakes with clear exit paths get layer 0, blocked snakes get higher layers
        /// </summary>
        private static Dictionary<int, int> ComputeSnakeLayers(List<SnakeRuntimeData> snakes, SnakeGridManager gridManager)
        {
            Dictionary<int, int> layers = new Dictionary<int, int>();
            
            if (snakes == null || snakes.Count == 0)
                return layers;

            // If no grid manager, fall back to snakeId-based layering
            if (gridManager == null)
            {
                Debug.LogWarning("[SnakeAutoColorAssigner] No grid manager provided, using snakeId-based layering");
                foreach (var snake in snakes)
                {
                    layers[snake.snakeId] = snake.snakeId;
                }
                return layers;
            }

            // Build dependency graph: snakeId -> set of blocking snake IDs
            Dictionary<int, HashSet<int>> blockingGraph = new Dictionary<int, HashSet<int>>();
            
            // Initialize all snakes with empty blocking sets
            foreach (var snake in snakes)
            {
                blockingGraph[snake.snakeId] = new HashSet<int>();
            }

            // For each snake, trace exit path and find blockers
            foreach (var snake in snakes)
            {
                if (snake.cells.Count < 2)
                {
                    // Invalid snake, assign high layer
                    layers[snake.snakeId] = int.MaxValue;
                    continue;
                }

                // Get head cell (last cell in list)
                GridPos headCell = snake.cells[snake.cells.Count - 1];
                
                // Compute head forward direction (from second-to-last to last cell)
                GridPos beforeHead = snake.cells[snake.cells.Count - 2];
                int deltaRow = headCell.row - beforeHead.row;
                int deltaCol = headCell.col - beforeHead.col;

                // Trace forward from head until grid boundary
                int currentRow = headCell.row;
                int currentCol = headCell.col;
                bool blockedByWall = false;
                HashSet<int> blockers = new HashSet<int>();

                while (true)
                {
                    // Step forward
                    currentRow += deltaRow;
                    currentCol += deltaCol;

                    // Check if we've left the grid
                    if (currentRow < 0 || currentRow >= gridManager.Rows || 
                        currentCol < 0 || currentCol >= gridManager.Cols)
                    {
                        break; // Exited grid, no blockers
                    }

                    // Check for wall
                    if (gridManager.IsWall(currentRow, currentCol))
                    {
                        blockedByWall = true;
                        break;
                    }

                    // Check for other snake
                    int blockingSnakeId = gridManager.GetSnakeIdAt(currentRow, currentCol);
                    if (blockingSnakeId >= 0 && blockingSnakeId != snake.snakeId)
                    {
                        blockers.Add(blockingSnakeId);
                    }
                }

                // Store blockers in dependency graph
                if (blockedByWall)
                {
                    // Blocked by wall = infinite layer (or very high)
                    layers[snake.snakeId] = int.MaxValue;
                }
                else
                {
                    blockingGraph[snake.snakeId] = blockers;
                }
            }

            // Compute layers using DFS with memoization (topological sort)
            Dictionary<int, int> computedLayers = new Dictionary<int, int>();
            HashSet<int> visited = new HashSet<int>();
            HashSet<int> inStack = new HashSet<int>(); // For cycle detection

            foreach (var snake in snakes)
            {
                if (!computedLayers.ContainsKey(snake.snakeId))
                {
                    ComputeLayerDFS(snake.snakeId, blockingGraph, computedLayers, visited, inStack);
                }
            }

            // Debug: Log layer assignments
            Debug.Log($"[SnakeAutoColorAssigner] Computed layers for {snakes.Count} snakes:");
            foreach (var snake in snakes.OrderBy(s => computedLayers.ContainsKey(s.snakeId) ? computedLayers[s.snakeId] : int.MaxValue))
            {
                int layer = computedLayers.ContainsKey(snake.snakeId) ? computedLayers[snake.snakeId] : int.MaxValue;
                GridPos head = snake.Head;
                Vector2Int headForward = gridManager.GetSnakeHeadForward(snake.snakeId);
                string layerStr = layer == int.MaxValue ? "∞ (wall-blocked)" : layer.ToString();
                Debug.Log($"  Snake {snake.snakeId}: Layer {layerStr}, Head=({head.row},{head.col}), Forward=({headForward.x},{headForward.y})");
            }

            return computedLayers;
        }

        /// <summary>
        /// DFS helper to compute layer for a snake, handling cycles
        /// </summary>
        private static int ComputeLayerDFS(
            int snakeId,
            Dictionary<int, HashSet<int>> blockingGraph,
            Dictionary<int, int> computedLayers,
            HashSet<int> visited,
            HashSet<int> inStack)
        {
            // If already computed, return it
            if (computedLayers.ContainsKey(snakeId))
                return computedLayers[snakeId];

            // Cycle detection
            if (inStack.Contains(snakeId))
            {
                // Cycle detected - break deterministically by assigning layer 0 and logging error
                Debug.LogError($"[SnakeAutoColorAssigner] Cycle detected in snake dependencies! Snake {snakeId} is part of a cycle. Assigning layer 0.");
                computedLayers[snakeId] = 0;
                return 0;
            }

            visited.Add(snakeId);
            inStack.Add(snakeId);

            int maxBlockerLayer = -1;
            if (blockingGraph.ContainsKey(snakeId))
            {
                foreach (int blockerId in blockingGraph[snakeId])
                {
                    int blockerLayer = ComputeLayerDFS(blockerId, blockingGraph, computedLayers, visited, inStack);
                    maxBlockerLayer = Mathf.Max(maxBlockerLayer, blockerLayer);
                }
            }

            inStack.Remove(snakeId);

            // Layer = max(blocker layers) + 1, or 0 if no blockers
            int layer = maxBlockerLayer + 1;
            computedLayers[snakeId] = layer;
            return layer;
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
            // Only assign to unassigned snakes
            if (numColors > 0 && bucketSize > 0)
            {
                int newColorIndex = numColors - 1;
                if (newColorIndex < colorOrder.Count && bucketSize > 0 && bucketSnakes.Count > 0)
                {
                    // Find first unassigned snake in bucket
                    for (int i = 0; i < bucketSnakes.Count; i++)
                    {
                        if (bucketSnakes[i].colorIndex == UNASSIGNED_COLOR_INDEX)
                        {
                            // Assign new color to first unassigned snake
                            int newColorIndexValue = colorOrder[newColorIndex];
                            bucketSnakes[i].colorIndex = newColorIndexValue;
                            // Also set colorId for backward compatibility
                            bucketSnakes[i].colorId = newColorIndexValue;
                            // Update count
                            int colorIdx = colorOrder.IndexOf(newColorIndexValue);
                            if (colorIdx >= 0 && colorIdx < numColors)
                            {
                                colorCounts[colorIdx]++;
                            }
                            break; // Only assign to one snake
                        }
                    }
                }
            }

            // Assign remaining snakes to balance counts
            for (int i = 0; i < bucketSnakes.Count; i++)
            {
                // Only assign if snake is unassigned (colorIndex == -1)
                if (bucketSnakes[i].colorIndex == UNASSIGNED_COLOR_INDEX)
                {
                    // Find color with minimum count
                    int minCount = int.MaxValue;
                    int selectedColorIdx = 0;
                    for (int c = 0; c < numColors && c < colorOrder.Count; c++)
                    {
                        if (colorCounts[c] < minCount)
                        {
                            minCount = colorCounts[c];
                            selectedColorIdx = c;
                        }
                    }

                    int assignedColor = colorOrder[selectedColorIdx];
                    bucketSnakes[i].colorIndex = assignedColor;
                    // Also set colorId for backward compatibility (they share the same field via property)
                    bucketSnakes[i].colorId = assignedColor;
                    colorCounts[selectedColorIdx]++;
                }
                else
                {
                    // Already assigned (from new color rule or manual assignment), count it
                    int colorIdx = colorOrder.IndexOf(bucketSnakes[i].colorIndex);
                    if (colorIdx >= 0 && colorIdx < numColors)
                    {
                        // Always increment count for assigned colors (removed the == 0 check)
                        colorCounts[colorIdx]++;
                    }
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

