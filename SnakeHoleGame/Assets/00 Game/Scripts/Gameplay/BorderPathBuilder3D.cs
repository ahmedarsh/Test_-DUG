using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Builds world-space waypoint paths for border routing based on direction
    /// Returns List<Vector3> of WORLD waypoints
    /// </summary>
    public static class BorderPathBuilder3D
    {
        /// <summary>
        /// Builds a world-space path from current position to target via borders based on direction
        /// </summary>
        public static List<Vector3> BuildPath(
            Arrow.Direction facingDir,
            Vector3 currentPos,
            Vector3 targetPos,
            BorderWaypoints borders)
        {
            if (borders == null ||
                borders.LeftBorder == null || borders.RightBorder == null ||
                borders.TopBorder == null || borders.BottomBorder == null)
            {
                Debug.LogWarning("BorderPathBuilder3D: Invalid borders! Returning direct path.");
                return new List<Vector3> { currentPos, targetPos };
            }

            Vector3 leftBorderPos = borders.LeftBorder.position;
            Vector3 rightBorderPos = borders.RightBorder.position;
            Vector3 topBorderPos = borders.TopBorder.position;
            Vector3 bottomBorderPos = borders.BottomBorder.position;

            List<Vector3> path = new List<Vector3>(8);

            // Always start from current position (no teleport)
            path.Add(currentPos);

            switch (facingDir)
            {
                case Arrow.Direction.Right:
                    // Step 1: go to Left border (keep Y), then to Top border (keep X), then hole
                    path.Add(new Vector3(leftBorderPos.x, currentPos.y, currentPos.z));
                    path.Add(new Vector3(leftBorderPos.x, topBorderPos.y, currentPos.z));
                    break;

                case Arrow.Direction.Left:
                    // Step 1: go to Left border (keep Y), then to Top border (keep X), then hole
                    path.Add(new Vector3(leftBorderPos.x, currentPos.y, currentPos.z));
                    path.Add(new Vector3(leftBorderPos.x, topBorderPos.y, currentPos.z));
                    break;

                case Arrow.Direction.Down:
                    {
                        // Step 1: go to Bottom border (keep X)
                        Vector3 step1 = new Vector3(currentPos.x, bottomBorderPos.y, currentPos.z);
                        path.Add(step1);

                        // Step 2: choose left or right border based on which is closer to target
                        Vector3 toLeft = new Vector3(leftBorderPos.x, bottomBorderPos.y, currentPos.z);
                        Vector3 toRight = new Vector3(rightBorderPos.x, bottomBorderPos.y, currentPos.z);

                        float distLeft = Vector3.Distance(toLeft, targetPos);
                        float distRight = Vector3.Distance(toRight, targetPos);

                        Vector3 step2 = (distLeft <= distRight) ? toLeft : toRight;
                        path.Add(step2);

                        // Step 3: go to Top border (keep X from step2)
                        path.Add(new Vector3(step2.x, topBorderPos.y, currentPos.z));
                        break;
                    }

                case Arrow.Direction.Up:
                    // Step 1: go to Top border (keep X), then hole
                    path.Add(new Vector3(currentPos.x, topBorderPos.y, currentPos.z));
                    break;
            }

            // Always end at target
            path.Add(targetPos);

            return path;
        }
    }
}

