using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Builds exit path for snakes: forward until grid boundary, then along border waypoints, then to destination
    /// Bus Mania style: discrete stepping along world positions
    /// </summary>
    public static class SnakeExitPathResolver
    {
        /// <summary>
        /// Builds the complete exit path for a snake
        /// Path: current head position → forward until grid boundary → border waypoints → destination (hole/storage)
        /// </summary>
        public static List<Vector3> BuildExitPath(
            SnakeEntity snake,
            BorderWaypoints borders,
            Vector3 gridOrigin,
            int gridRows,
            int gridCols,
            float cellSize,
            float gap,
            Vector3? holeEntry,
            Vector3? storageEntry)
        {
            List<Vector3> path = new List<Vector3>();

            if (snake == null || snake.HeadTransform == null)
            {
                Debug.LogWarning("SnakeExitPathResolver: Snake or head transform is null!");
                return path;
            }

            // Get current head position and forward direction
            Vector3 currentHeadPos = snake.HeadTransform.position;
            Vector3 headForward = snake.HeadTransform.forward;
            Vector3 headForwardXZ = new Vector3(headForward.x, 0, headForward.z).normalized;

            if (headForwardXZ.sqrMagnitude < 0.001f)
            {
                Debug.LogWarning("SnakeExitPathResolver: Head forward direction is invalid!");
                return path;
            }

            // Step 1: Move forward in head's direction until reaching grid boundary
            List<Vector3> forwardPath = BuildForwardPathUntilBoundary(
                currentHeadPos,
                headForwardXZ,
                gridOrigin,
                gridRows,
                gridCols,
                cellSize,
                gap);

            path.AddRange(forwardPath);

            // Step 2: Determine which border was hit and build border routing path
            Vector3 boundaryHitPos = forwardPath.Count > 0 ? forwardPath[forwardPath.Count - 1] : currentHeadPos;
            Transform hitBorder = DetermineHitBorder(boundaryHitPos, borders, gridOrigin, gridRows, gridCols, cellSize, gap);

            if (hitBorder != null)
            {
                // Step 3: Route along border to top area
                List<Vector3> borderPath = BuildBorderPathToTop(boundaryHitPos, hitBorder, borders);
                path.AddRange(borderPath);

                // Step 4: Route to final destination (hole or storage)
                Vector3 topAreaPos = borderPath.Count > 0 ? borderPath[borderPath.Count - 1] : boundaryHitPos;
                Vector3 destination = holeEntry ?? storageEntry ?? topAreaPos;

                if (destination != topAreaPos)
                {
                    path.Add(destination);
                }
            }
            else
            {
                // Fallback: direct to destination
                Vector3 destination = holeEntry ?? storageEntry ?? boundaryHitPos;
                if (destination != boundaryHitPos)
                {
                    path.Add(destination);
                }
            }

            return path;
        }

        /// <summary>
        /// Builds path forward from head position until reaching grid boundary
        /// Returns discrete step positions
        /// </summary>
        private static List<Vector3> BuildForwardPathUntilBoundary(
            Vector3 startPos,
            Vector3 forwardDir,
            Vector3 gridOrigin,
            int gridRows,
            int gridCols,
            float cellSize,
            float gap)
        {
            List<Vector3> path = new List<Vector3>();
            float stepDistance = cellSize + gap;
            Vector3 currentPos = startPos;
            int maxSteps = Mathf.Max(gridRows, gridCols) * 2; // Safety limit

            for (int step = 0; step < maxSteps; step++)
            {
                // Check if current position is outside grid bounds
                if (!IsInsideGridBounds(currentPos, gridOrigin, gridRows, gridCols, cellSize, gap))
                {
                    break; // Reached boundary
                }

                // Move forward one step
                currentPos += forwardDir * stepDistance;
                path.Add(currentPos);
            }

            return path;
        }

        /// <summary>
        /// Checks if a world position is inside grid bounds
        /// </summary>
        private static bool IsInsideGridBounds(
            Vector3 worldPos,
            Vector3 gridOrigin,
            int gridRows,
            int gridCols,
            float cellSize,
            float gap)
        {
            // Convert world position to grid coordinates
            float relativeX = worldPos.x - gridOrigin.x;
            float relativeZ = worldPos.z - gridOrigin.z;

            // Grid bounds
            float gridWidth = gridCols * (cellSize + gap) - gap;
            float gridHeight = gridRows * (cellSize + gap) - gap;

            return relativeX >= 0 && relativeX <= gridWidth &&
                   relativeZ >= 0 && relativeZ <= gridHeight;
        }

        /// <summary>
        /// Determines which border was hit based on position
        /// </summary>
        private static Transform DetermineHitBorder(
            Vector3 hitPos,
            BorderWaypoints borders,
            Vector3 gridOrigin,
            int gridRows,
            int gridCols,
            float cellSize,
            float gap)
        {
            if (borders == null)
                return null;

            // Calculate grid bounds
            float gridWidth = gridCols * (cellSize + gap) - gap;
            float gridHeight = gridRows * (cellSize + gap) - gap;

            float relativeX = hitPos.x - gridOrigin.x;
            float relativeZ = hitPos.z - gridOrigin.z;

            // Determine which boundary was hit (with tolerance)
            float tolerance = (cellSize + gap) * 0.5f;

            if (relativeX <= tolerance && borders.LeftBorder != null)
            {
                return borders.LeftBorder;
            }
            else if (relativeX >= gridWidth - tolerance && borders.RightBorder != null)
            {
                return borders.RightBorder;
            }
            else if (relativeZ <= tolerance && borders.BottomBorder != null)
            {
                return borders.BottomBorder;
            }
            else if (relativeZ >= gridHeight - tolerance && borders.TopBorder != null)
            {
                return borders.TopBorder;
            }

            // Default to top border if uncertain
            return borders.TopBorder;
        }

        /// <summary>
        /// Builds path along border to top area
        /// </summary>
        private static List<Vector3> BuildBorderPathToTop(Vector3 startPos, Transform hitBorder, BorderWaypoints borders)
        {
            List<Vector3> path = new List<Vector3>();

            if (borders == null || borders.TopBorder == null)
                return path;

            Vector3 topBorderPos = borders.TopBorder.position;

            // If we hit left or right border, move along that border to top
            if (hitBorder == borders.LeftBorder || hitBorder == borders.RightBorder)
            {
                // Move along border to top (keep X, move Z to top)
                Vector3 borderToTop = new Vector3(hitBorder.position.x, startPos.y, topBorderPos.z);
                path.Add(borderToTop);
            }
            else if (hitBorder == borders.BottomBorder)
            {
                // From bottom, choose left or right border, then to top
                float distToLeft = Vector3.Distance(startPos, borders.LeftBorder.position);
                float distToRight = Vector3.Distance(startPos, borders.RightBorder.position);

                Transform chosenBorder = distToLeft <= distToRight ? borders.LeftBorder : borders.RightBorder;
                Vector3 borderPos = new Vector3(chosenBorder.position.x, startPos.y, startPos.z);
                path.Add(borderPos);

                // Then to top
                Vector3 borderToTop = new Vector3(chosenBorder.position.x, startPos.y, topBorderPos.z);
                path.Add(borderToTop);
            }
            else if (hitBorder == borders.TopBorder)
            {
                // Already at top, just add current position
                path.Add(new Vector3(startPos.x, startPos.y, topBorderPos.z));
            }

            return path;
        }
    }
}

