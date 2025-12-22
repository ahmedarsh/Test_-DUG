using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    public static class BorderPathBuilder
    {
        /// <summary>
        /// Build a LOCAL-space route from current to target via borders based on direction.
        /// All inputs MUST be in the same space (recommended: Arrow local / spline local).
        /// </summary>
        public static List<Vector3> BuildLocalPath(
            Arrow.Direction facingDir,
            Vector3 currentPos,
            Vector3 targetPos,
            Vector3 leftBorderPos,
            Vector3 rightBorderPos,
            Vector3 topBorderPos,
            Vector3 bottomBorderPos)
        {
            var path = new List<Vector3>(8);

            switch (facingDir)
            {
                case Arrow.Direction.Right:
                    // Step 1: go to Left border, keep Y
                    path.Add(new Vector3(leftBorderPos.x, currentPos.y, currentPos.z));
                    // Step 2: go to Top border, keep X (use step1.x)
                    path.Add(new Vector3(leftBorderPos.x, topBorderPos.y, currentPos.z));
                    break;

                case Arrow.Direction.Left:
                    // Step 1: go to Left border, keep Y
                    path.Add(new Vector3(leftBorderPos.x, currentPos.y, currentPos.z));
                    // Step 2: go to Top border, keep X
                    path.Add(new Vector3(leftBorderPos.x, topBorderPos.y, currentPos.z));
                    break;

                case Arrow.Direction.Down:
                {
                    // Step 1: go to Bottom border, keep X
                    var step1 = new Vector3(currentPos.x, bottomBorderPos.y, currentPos.z);
                    path.Add(step1);

                    // Step 2: choose left or right border based on target (ALL LOCAL SPACE)
                    var toLeft  = new Vector3(leftBorderPos.x,  bottomBorderPos.y, currentPos.z);
                    var toRight = new Vector3(rightBorderPos.x, bottomBorderPos.y, currentPos.z);

                    float distToLeft  = Vector3.Distance(toLeft,  targetPos);
                    float distToRight = Vector3.Distance(toRight, targetPos);

                    var step2 = (distToLeft <= distToRight) ? toLeft : toRight;
                    path.Add(step2);

                    // Step 3: go to Top border, keep X (use step2.x)
                    path.Add(new Vector3(step2.x, topBorderPos.y, currentPos.z));
                    break;
                }

                case Arrow.Direction.Up:
                    // Step 1: go to Top border, keep X
                    path.Add(new Vector3(currentPos.x, topBorderPos.y, currentPos.z));
                    break;
            }

            // Always end at target (once)
            path.Add(new Vector3(targetPos.x, targetPos.y, currentPos.z)); // preserve Z if you want
            return path;
        }
    }
}
