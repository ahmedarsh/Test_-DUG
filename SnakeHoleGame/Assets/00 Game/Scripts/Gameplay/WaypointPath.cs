using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Simple waypoint-based path implementation
    /// Interpolates linearly between waypoints
    /// </summary>
    public class WaypointPath : ISnakePath
    {
        private readonly List<Vector3> _waypoints;
        private readonly float _length;

        public float Length => _length;

        public WaypointPath(List<Vector3> waypoints)
        {
            if (waypoints == null || waypoints.Count < 2)
            {
                Debug.LogError("WaypointPath: Need at least 2 waypoints!");
                _waypoints = new List<Vector3> { Vector3.zero, Vector3.one };
                _length = 1f;
                return;
            }

            _waypoints = new List<Vector3>(waypoints);

            // Calculate total length
            _length = 0f;
            for (int i = 0; i < _waypoints.Count - 1; i++)
            {
                _length += Vector3.Distance(_waypoints[i], _waypoints[i + 1]);
            }
        }

        public Vector3 Evaluate(float t)
        {
            if (_waypoints == null || _waypoints.Count == 0)
                return Vector3.zero;

            if (_waypoints.Count == 1)
                return _waypoints[0];

            t = Mathf.Clamp01(t);

            // Calculate which segment we're in
            int segmentCount = _waypoints.Count - 1;
            float segmentT = t * segmentCount;
            int segmentIndex = Mathf.FloorToInt(segmentT);
            segmentIndex = Mathf.Clamp(segmentIndex, 0, segmentCount - 1);

            // Calculate interpolation within segment
            float localT = segmentT - segmentIndex;
            localT = Mathf.Clamp01(localT);

            // Interpolate between waypoints
            Vector3 start = _waypoints[segmentIndex];
            Vector3 end = _waypoints[segmentIndex + 1];
            return Vector3.Lerp(start, end, localT);
        }
    }
}

