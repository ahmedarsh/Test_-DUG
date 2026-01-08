using System.Collections.Generic;
using UnityEngine;

namespace SnakeHole
{
    public static class SnakeExitPathResolver
    {
        public static List<Vector3> BuildExitPath(
            SnakeEntity snake,
            BorderWaypoints borders,
            Vector3 gridOrigin,
            int gridRows,
            int gridCols,
            float cellSize,
            float gap,
            Vector3? holeEntry,
            Vector3? storageEntry,
            Hole holeComponent = null,
            StorageSlot storageComponent = null)
        {
            List<Vector3> path = new List<Vector3>();

            if (snake == null || snake.HeadTransform == null) return path;

            Vector3 currentHeadPos = snake.HeadTransform.position;
            Vector3 headForward = snake.HeadTransform.forward;
            
            // Project forward onto XZ plane
            Vector3 headForwardXZRaw = new Vector3(headForward.x, 0, headForward.z);
            
            // BUS MANIA FIX: Always snap to exact cardinal directions (0, 90, 180, 270 degrees)
            // This ensures the exit path is perfectly straight forward, not slightly tilted
            // Simply choose the dominant axis and snap to pure cardinal direction
            float absX = Mathf.Abs(headForwardXZRaw.x);
            float absZ = Mathf.Abs(headForwardXZRaw.z);
            
            Vector3 headForwardXZ;
            if (absX > absZ)
            {
                // Moving primarily in X direction - snap to pure X (left or right)
                headForwardXZ = new Vector3(Mathf.Sign(headForwardXZRaw.x), 0, 0);
            }
            else
            {
                // Moving primarily in Z direction - snap to pure Z (forward or back)
                headForwardXZ = new Vector3(0, 0, Mathf.Sign(headForwardXZRaw.z));
            }

            //float distanceToBoundary = CalculateDistanceToBoundary(currentHeadPos, headForwardXZ, gridOrigin, gridRows, gridCols, cellSize, gap);
            
            float distanceToBoundary = CalculateDistanceToBoundary(currentHeadPos, headForwardXZ, borders);

            Vector3 boundaryHit = currentHeadPos + headForwardXZ * distanceToBoundary;
            path.Add(boundaryHit);

            Transform hitBorder = GetHitBorder(boundaryHit, borders);
            path.AddRange(GetPathAlongBorders(boundaryHit, hitBorder, borders));

            // Determine final destination
            Vector3? destination = holeEntry ?? storageEntry;

            // BUS MANIA FIX: L-SHAPED ENTRY
            // Instead of going Corner -> Destination (Diagonal), we go Corner -> Pivot -> Destination
            if (destination.HasValue && path.Count > 0)
            {
                Vector3 lastPoint = path[path.Count - 1];
                Vector3 dest = destination.Value;

                // 1. Move horizontally along the top border until X matches destination
                Vector3 pivot = new Vector3(dest.x, lastPoint.y, lastPoint.z);
                
                if (Vector3.Distance(lastPoint, pivot) > 0.01f)
                {
                    path.Add(pivot);
                }

                // 2. If going to a hole, add entry points (above then below) for jump and dive effect
                // If going to storage, just go directly to destination
                if (storageComponent != null && storageEntry.HasValue)
                {
                    for (int i = 0; i < storageComponent.StoragePath.Count; i++)
                    {
                        path.Add(storageComponent.StoragePath[i].position);;
                        // print(coilPath[i]+".   "+i);
                    }
                }
                if (holeEntry.HasValue && holeComponent != null)
                {
                    Debug.Log("Hole Entry Provided");
                    // Use the hole's entry points for smooth jump and dive effect
                    //Vector3 entryAbove = holeComponent.EntryPointAbove;
                    Vector3 entryBelow = holeComponent.EntryPointBelow;
                    
                    // Add above point (jump effect) - snake jumps up
                    path.Add(holeComponent.EntryPointAbove);
                    // Add below point (dive into hole) - snake dives down into hole
                    path.Add(holeComponent.EntryPointBelow);
                   // path.Add(holeComponent.EntryPointBelow);
                    //path.Add(holeComponent.EntryPointBelow);
                   
                }
                else if (holeEntry.HasValue && holeComponent==null)
                {   Debug.Log("No Hole Entry Provided");
                    // Fallback: calculate entry points if hole component not provided
                    Vector3 entryAbove = new Vector3(dest.x, dest.y + 0.5f, dest.z);
                    Vector3 entryBelow = new Vector3(dest.x, dest.y - 0.5f, dest.z);
                    
                    path.Add(entryAbove);
                    path.Add(entryBelow);
                }
                else
                {
                    // Storage: just go directly to destination
                    path.Add(dest);
                }
            }

            return path;
        }

        /*private static float CalculateDistanceToBoundary(Vector3 start, Vector3 dir, Vector3 origin, int rows, int cols, float size, float gap)
        {
            float gridW = cols * size + (cols - 1) * gap;
            float gridH = rows * size + (rows - 1) * gap;
            float minX = origin.x - size / 2f;
            float maxX = minX + gridW;
            float minZ = origin.z - size / 2f;
            float maxZ = minZ + gridH;

            if (dir.x > 0) return maxX - start.x;
            if (dir.x < 0) return start.x - minX;
            if (dir.z > 0) return maxZ - start.z;
            if (dir.z < 0) return start.z - minZ;
            return 0f;
        }*/
        private static float CalculateDistanceToBoundary(Vector3 start, Vector3 dir, BorderWaypoints borders)
        {
            if (borders == null) return 0f;

            float minX = borders.LeftBorder.position.x;
            float maxX = borders.RightBorder.position.x;
            float minZ = borders.BottomBorder.position.z;
            float maxZ = borders.TopBorder.position.z;

            // Dir is snapped to cardinal axes already, so only one component is non-zero.
            if (dir.x > 0) return maxX - start.x;   // towards right border
            if (dir.x < 0) return start.x - minX;   // towards left border
            if (dir.z > 0) return maxZ - start.z;   // towards top border
            if (dir.z < 0) return start.z - minZ;   // towards bottom border

            return 0f;
        }


        private static Transform GetHitBorder(Vector3 hitPos, BorderWaypoints borders)
        {
            if (borders == null) return null;
            float dL = Mathf.Abs(hitPos.x - borders.LeftBorder.position.x);
            float dR = Mathf.Abs(hitPos.x - borders.RightBorder.position.x);
            float dT = Mathf.Abs(hitPos.z - borders.TopBorder.position.z);
            float dB = Mathf.Abs(hitPos.z - borders.BottomBorder.position.z);

            float min = Mathf.Min(dL, dR, dT, dB);
            if (min == dT) return borders.TopBorder;
            if (min == dL) return borders.LeftBorder;
            if (min == dR) return borders.RightBorder;
            return borders.BottomBorder;
        }

        private static List<Vector3> GetPathAlongBorders(Vector3 startPos, Transform hitBorder, BorderWaypoints borders)
        {
            List<Vector3> path = new List<Vector3>();
            if (borders == null || hitBorder == borders.TopBorder) return path;

            Vector3 topBorderPos = borders.TopBorder.position;

            if (hitBorder == borders.LeftBorder || hitBorder == borders.RightBorder)
            {
                path.Add(new Vector3(hitBorder.position.x, startPos.y, topBorderPos.z));
            }
            else if (hitBorder == borders.BottomBorder)
            {
                float distToLeft = Mathf.Abs(startPos.x - borders.LeftBorder.position.x);
                float distToRight = Mathf.Abs(startPos.x - borders.RightBorder.position.x);
                Transform chosen = distToLeft <= distToRight ? borders.LeftBorder : borders.RightBorder;
                
                path.Add(new Vector3(chosen.position.x, startPos.y, startPos.z));
                path.Add(new Vector3(chosen.position.x, startPos.y, topBorderPos.z));
            }
            return path;
        }
    }
}