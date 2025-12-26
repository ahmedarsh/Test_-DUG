using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using DG.Tweening.Core.Easing;
using Dreamteck.Splines;
using Shapes;
using UnityEngine;

namespace ArrowsPuzzle
{
    public class Arrow : MonoBehaviour, IMovableSnake
    {
        public enum Direction
        {
            Up,
            Right,
            Down,
            Left,
        }

        #region Serialize properties

        [SerializeField] private Polyline _body;

        [SerializeField] private LineRenderer _lineRenderer;

        [SerializeField] private SplineComputer _splineComputer;

        [SerializeField] private Transform _head;

        [SerializeField] private float _moveSpeed = 0.01f;

        [SerializeField] private Ease _moveEase;

        [SerializeField] private Color _normalColor = Color.white;

        [SerializeField] private float _normalColorFadeDuration = 0.4f;

        [SerializeField] private Color _errorColor = Color.red;

        [SerializeField] private Color _highlightColor = Color.blue;

        [SerializeField] private Color _hintColor = Color.green;

        [SerializeField] private float _errorColorFadeDuration = 0.5f;

        #endregion

        #region Private properties

        private double _percentHead = 0;

        private double _percentTail = 0;

        private double _length = 0;

        private float _segmentLength = 1;

        private int _segments = 1;

        private float _pathLength = 1;

        private readonly List<Vector3> _points = new();

        private SpriteRenderer _headRenderer;

        private Vector2Int[] _nodes;

        #endregion

        #region Public properties

        public int ID { get; private set; }

        public int ColorId { get; private set; }
        public Direction FacingDirection { get; }

        public Vector2Int[] Nodes => _nodes;

        public Vector2Int Head => _nodes[^1];

        public Direction GoDirection { get; private set; }

        public bool IsMoving { get; private set; }

        public int Length => _nodes.Length;

        public int OutNodeLength = 20;

        #endregion

        #region Unity messages

        private void Start()
        {
            _headRenderer = _head.GetComponent<SpriteRenderer>();
            Normal();
        }

        #endregion


        public Vector2Int GetNode(int index)
        {
            return _nodes[index];
        }

        public void SetSpeed(float speed)
        {
            _moveSpeed = speed;
        }

        /// <summary>
        /// Sets the color ID for this arrow/snake
        /// </summary>
        public void SetColorId(int colorId)
        {
            ColorId = colorId;
        }

        public void SetData(int id, Vector2Int[] nodes, int outNodeLength)
        {
            SetData(id, nodes, outNodeLength, 0);
        }

        public void SetData(int id, Vector2Int[] nodes, int outNodeLength, int colorId)
        {
            ID = id;
            ColorId = colorId;
            OutNodeLength = outNodeLength;
            _nodes = nodes;

            var head = Head;
            var firstBody = GetNode(Length - 2);

            var dir = head - firstBody;
            if (dir.y == 0)
            {
                GoDirection = dir.x > 0 ? Direction.Right : Direction.Left;
            }
            else
            {
                GoDirection = dir.y > 0 ? Direction.Up : Direction.Down;
            }

            Vector3 p1 = new Vector3(_nodes[^1].x, _nodes[^1].y);
            Vector3 p2 = new Vector3(_nodes[^2].x, _nodes[^2].y);

            var direction = (p1 - p2).normalized*outNodeLength;

            Vector2Int outNode = _nodes[^1] + new Vector2Int((int)direction.x,(int)direction.y);
            
            Vector3 outPoint = new Vector3(outNode.x,outNode.y,0);

            StartCoroutine(_Create());
            IEnumerator _Create()
            {
                yield return null;
                
                List<SplinePoint> ps = new();

                for (int i = 0; i < nodes.Length-1; i++)
                {
                    var node = nodes[i];
                    ps.Add(new SplinePoint(new Vector3(node.x,node.y)));
                }

                var fNode = nodes[^1];
                Vector3 fPoint = new Vector3(fNode.x, fNode.y);
                var fDir = outPoint - fPoint;
                var fLength = Mathf.FloorToInt(fDir.magnitude);
                fDir.Normalize();
                for (int j = 0; j < fLength; j++)
                {
                    ps.Add(new SplinePoint(fPoint + j * fDir));
                }

                ps.Add(new SplinePoint(outPoint));

                _segments = ps.Count - 1;
                _pathLength = _segments;
                _segmentLength = 1.0f / _segments;

                _splineComputer.SetPoints(ps.ToArray());

                yield return null;
                _percentTail = 0;
                _percentHead = _splineComputer.GetPointPercent(nodes.Length - 1);
                _length = _percentHead - _percentTail;
                UpdatePath(_percentHead, _percentTail);
            }
        }

        private void UpdatePath(double headPercent, double tailPercent)
        {
#if UNITY_EDITOR
            bool debugUpdatePath = false; // Set to true to debug UpdatePath
            int pointsCountBefore = _points.Count;
            int lineRendererCountBefore = _lineRenderer.positionCount;
#endif

            int headIndex = Mathf.FloorToInt((float)headPercent * _pathLength);
            int tailIndex = Mathf.CeilToInt((float)tailPercent * _pathLength);

            var hP = headIndex * _segmentLength;
            var tP = tailIndex * _segmentLength;

#if UNITY_EDITOR
            if (debugUpdatePath)
            {
                Debug.Log($"[UpdatePath] headPercent: {headPercent}, tailPercent: {tailPercent}");
                Debug.Log($"[UpdatePath] headIndex: {headIndex}, tailIndex: {tailIndex}, _pathLength: {_pathLength}");
                Debug.Log($"[UpdatePath] _points.Count before Clear: {pointsCountBefore}, lineRenderer.positionCount: {lineRendererCountBefore}");
            }
#endif

            _points.Clear();

            SampleCollection sampleCollection = new SampleCollection();

            _splineComputer.GetSamples(sampleCollection);

            if (tailPercent < tP)
            {
                var tail = _splineComputer.EvaluatePosition(tailPercent);
                _points.Add(tail);
            }

            for (int i = tailIndex; i <= headIndex; i++)
            {
                var p = _splineComputer.EvaluatePosition(i);
                _points.Add(p);
            }

            if (headPercent > hP)
            {
                var p = _splineComputer.EvaluatePosition(headPercent);
                if (Vector3.SqrMagnitude(p- _points[^1]) > 0.00001f)
                {
                    _points.Add(p);
                }

            }

            //_body.SetPoints(_points.ToArray());
            
            // Safety check: ensure we have at least one point
            if (_points.Count == 0)
            {
                return;
            }
            
            _head.localPosition = _points[^1];
            
            // Safety check: ensure we have at least 2 points for direction calculation
            if (_points.Count >= 2)
            {
                var direction = _points[^1] - _points[^2];
                _head.up = direction;
            }
            else if (_points.Count == 1)
            {
                // Only one point, use forward direction or keep current rotation
                // Try to get direction from spline if possible
                if (_splineComputer.pointCount > 1)
                {
                    var nextPoint = _splineComputer.GetPoint(1).position;
                    var direction = nextPoint - _points[^1];
                    if (direction.sqrMagnitude > 0.0001f)
                    {
                        _head.up = direction;
                    }
                }
            }

            _lineRenderer.positionCount = _points.Count;
            _lineRenderer.SetPositions(_points.ToArray());

#if UNITY_EDITOR
            if (debugUpdatePath)
            {
                Debug.Log($"[UpdatePath] After rebuild - _points.Count: {_points.Count}, lineRenderer.positionCount: {_lineRenderer.positionCount}");
                if (_points.Count <= 1)
                {
                    Debug.LogWarning($"[UpdatePath] WARNING: Only {_points.Count} point(s) generated! This will collapse the line!");
                }
            }
#endif
        }

        private void MoveForward(double value)
        {
            _percentHead = value;
            _percentTail = _percentHead - _length;
            UpdatePath(_percentHead, _percentTail);
        }

        private void MoveBackward(double value)
        {
            _percentTail = value;
            _percentHead = _percentTail + _length;
            UpdatePath(_percentHead, _percentTail);
        }

        private void GoForward(double to, float speed, Action<Arrow> callback)
        {
            IsMoving = true;
            DOTween.To(
                () => _percentHead,
                MoveForward,
                to,
                speed
            ).SetEase(_moveEase)
                .OnComplete(() =>
                {
                    IsMoving = false;
                    callback?.Invoke(this);
                })
                .SetSpeedBased(true);
        }
        public void GoForward(Action<Arrow> callback)
        {
            GoForward(1,_moveSpeed,callback);
        }

        private void GoBackward(double to, Action<Arrow> callback)
        {
            IsMoving = true;
            DOTween.To(
                    () => _percentTail,
                    MoveBackward,
                    to,
                    _moveSpeed
                ).SetEase(Ease.OutQuad)
                .OnComplete(() =>
                {
                    IsMoving = false;
                    callback?.Invoke(this);
                })
                .SetSpeedBased(true);
        }
        public void GoBackward(Action<Arrow> callback)
        {
            GoBackward(0,callback);
        }

        public void Normal()
        {
            _lastColor = _normalColor;
            ChangeColor(_normalColor, _normalColorFadeDuration);
        }

        public void Error()
        {
            _lastColor = _errorColor;
            ChangeColor(_errorColor,_errorColorFadeDuration);
        }

        public void Highlight()
        {
            ChangeColor(_highlightColor, _normalColorFadeDuration);
        }

        public void Hint()
        {
            _lastColor = _hintColor;
            ChangeColor(_hintColor, _normalColorFadeDuration);
        }

        private Color _lastColor;
        public void UnHighlight()
        {
            ChangeColor(_lastColor, _normalColorFadeDuration);
        }

        private void ChangeColor(Color toColor, float duration)
        {

            _headRenderer.DOColor(toColor, duration)
                .OnUpdate(() =>
                {
                    //_body.Color = _headRenderer.color;
                    _lineRenderer.startColor = _headRenderer.color;
                    _lineRenderer.endColor = _headRenderer.color;
                });
        }

        public void GoForwardError(Vector2Int node, Arrow other, Action callback)
        {
            var hitPoint = new Vector3(node.x, node.y);
            SplineSample result = new SplineSample();
            _splineComputer.Project(hitPoint,ref result);
            //Debug.Log(result.percent);
            double _tail = _percentTail;
            GoForward(result.percent,_moveSpeed*0.75f,(arrow =>
            {
                GoBackward(_tail,(arrow1 =>
                {
                    callback?.Invoke();
                }));
            }));
        }

        public bool CheckMouseClick(Vector3 position)
        {
            SplineSample result = new SplineSample();
            _splineComputer.Project(position, ref result);
            var dis = Vector3.Distance(position, result.position);
            //Debug.Log(dis);
            if (dis < 0.5f)
            {
                return true;
            }
            return false;
        }

        /// <summary>
        /// Moves the arrow to a target position via border waypoints using the same spline system as GoForward
        /// </summary>
        public void MoveToHoleViaBorders(Transform holeEntryPoint, BorderWaypoints borders, Action<Arrow> onComplete)
        {
            ((IMovableSnake)this).RouteToHoleViaBorders(holeEntryPoint, borders, (snake) => onComplete?.Invoke(this));
        }

        /// <summary>
        /// IMovableSnake implementation: Routes to hole via borders
        /// </summary>
        void IMovableSnake.RouteToHoleViaBorders(Transform holeEntry, BorderWaypoints borders, Action<IMovableSnake> onComplete)
        {
#if UNITY_EDITOR
            bool debugMode = true; // Set to false to disable debug logs
#else
            bool debugMode = false;
#endif

            if (_splineComputer == null)
            {
                Debug.LogWarning("MoveToHoleViaBorders: _splineComputer is null.");
                onComplete?.Invoke(this);
                return;
            }

            if (holeEntry == null)
            {
                Debug.LogWarning("MoveToHoleViaBorders: holeEntry is null.");
                onComplete?.Invoke(this);
                return;
            }

            if (borders == null ||
                borders.LeftBorder == null || borders.RightBorder == null ||
                borders.TopBorder == null || borders.BottomBorder == null)
            {
                Debug.LogWarning("MoveToHoleViaBorders: borders (or one of its transforms) is null. Fallback to direct.");
                GoForward(1.0, _moveSpeed, onComplete);
                return;
            }

            // DEBUG: Log initial state
            if (debugMode)
            {
                Debug.Log($"[MoveToHoleViaBorders] START - Arrow transform.position: {transform.position}, localPosition: {transform.localPosition}");
                Debug.Log($"[MoveToHoleViaBorders] SplineComputer.space: {_splineComputer.space}");
                Debug.Log($"[MoveToHoleViaBorders] Current _percentHead: {_percentHead}, _percentTail: {_percentTail}, _length: {_length}");
            }

            // CRITICAL: Determine the correct coordinate space
            // The original spline from SetData() uses grid coordinates (node.x, node.y) which are
            // in the parent's (levelParent) local space. The spline computer's space setting
            // determines how EvaluatePosition() returns values.
            bool splineIsWorld = _splineComputer.space == SplineComputer.Space.World;

            // Get current head position in the space that UpdatePath() expects
            // UpdatePath() does: _head.localPosition = _points[^1]
            // So _points[^1] must be in Arrow's local space
            // But EvaluatePosition() returns in spline's space (world or local to spline parent)
            Vector3 currentHeadPos;
            if (_points != null && _points.Count > 0)
            {
                currentHeadPos = _points[^1];
                if (debugMode)
                {
                    Debug.Log($"[MoveToHoleViaBorders] Current head from _points[^1]: {currentHeadPos}");
                }
            }
            else
            {
                // Fallback: get from head local position
                currentHeadPos = _head.localPosition;
                if (debugMode)
                {
                    Debug.Log($"[MoveToHoleViaBorders] Current head from _head.localPosition: {currentHeadPos}");
                }
            }

            // Convert border and hole positions to the same space as currentHeadPos
            // If spline is world, we need world positions
            // If spline is local, we need positions in the same local space as the original spline
            Vector3 leftBorderPos, rightBorderPos, topBorderPos, bottomBorderPos, holePos;

            if (splineIsWorld)
            {
                // Spline is in world space - convert everything to world
                currentHeadPos = transform.TransformPoint(currentHeadPos);
                leftBorderPos = borders.LeftBorder.position;
                rightBorderPos = borders.RightBorder.position;
                topBorderPos = borders.TopBorder.position;
                bottomBorderPos = borders.BottomBorder.position;
                holePos = holeEntry.position;
            }
            else
            {
                // Spline is in local space - need to determine which local space
                // Original spline points are in levelParent local space (grid coordinates)
                // But UpdatePath() sets _head.localPosition, which is Arrow local space
                // This means EvaluatePosition() must return Arrow local space OR there's a conversion
                
                // Check: if Arrow's parent is levelParent, then Arrow local = levelParent local for position
                // But we need to be consistent with how the original spline works
                
                // The original spline points are: new Vector3(node.x, node.y) - these are grid coords
                // These are set as-is to the spline, so they're in whatever space the spline uses
                // Since UpdatePath() uses _head.localPosition, and _head is child of Arrow,
                // the spline must evaluate to Arrow local space
                
                // So convert borders to Arrow local space
                leftBorderPos = transform.InverseTransformPoint(borders.LeftBorder.position);
                rightBorderPos = transform.InverseTransformPoint(borders.RightBorder.position);
                topBorderPos = transform.InverseTransformPoint(borders.TopBorder.position);
                bottomBorderPos = transform.InverseTransformPoint(borders.BottomBorder.position);
                holePos = transform.InverseTransformPoint(holeEntry.position);
            }

            if (debugMode)
            {
                Debug.Log($"[MoveToHoleViaBorders] Coordinate space: {(splineIsWorld ? "WORLD" : "LOCAL")}");
                Debug.Log($"[MoveToHoleViaBorders] Current head pos: {currentHeadPos}");
                Debug.Log($"[MoveToHoleViaBorders] Border positions - Left: {leftBorderPos}, Right: {rightBorderPos}, Top: {topBorderPos}, Bottom: {bottomBorderPos}");
                Debug.Log($"[MoveToHoleViaBorders] Hole pos: {holePos}");
            }

            // Build route starting from current head position
            // CRITICAL: Ensure route[0] exactly matches where the head currently is
            // to prevent any teleport/jump
            List<Vector3> route = new List<Vector3>(8);
            
            // Verify current head position matches what UpdatePath will evaluate
            // If spline is local, currentHeadPos should already be in Arrow local space
            // If spline is world, we need to convert
            Vector3 routeStart = currentHeadPos;
            route.Add(routeStart); // Start from where we are now - NO JUMP

            switch (GoDirection)
            {
                case Direction.Right:
                {
                    // Go to Left border (keep Y), then to Top border (keep X), then hole
                    route.Add(new Vector3(leftBorderPos.x, currentHeadPos.y, currentHeadPos.z));
                    route.Add(new Vector3(leftBorderPos.x, topBorderPos.y, currentHeadPos.z));
                    break;
                }

                case Direction.Left:
                {
                    // Go to Left border (keep Y), then to Top border (keep X), then hole
                    route.Add(new Vector3(leftBorderPos.x, currentHeadPos.y, currentHeadPos.z));
                    route.Add(new Vector3(leftBorderPos.x, topBorderPos.y, currentHeadPos.z));
                    break;
                }

                case Direction.Down:
                {
                    // Bottom border first (keep X)
                    Vector3 step1 = new Vector3(currentHeadPos.x, bottomBorderPos.y, currentHeadPos.z);
                    route.Add(step1);

                    // Choose left/right border based on which is closer to hole
                    Vector3 toLeft = new Vector3(leftBorderPos.x, bottomBorderPos.y, currentHeadPos.z);
                    Vector3 toRight = new Vector3(rightBorderPos.x, bottomBorderPos.y, currentHeadPos.z);

                    float distLeft = Vector3.Distance(toLeft, holePos);
                    float distRight = Vector3.Distance(toRight, holePos);

                    Vector3 step2 = (distLeft <= distRight) ? toLeft : toRight;
                    route.Add(step2);

                    // Then go up to top border (keep X from step2)
                    route.Add(new Vector3(step2.x, topBorderPos.y, currentHeadPos.z));
                    break;
                }

                case Direction.Up:
                {
                    // Straight to top border (keep X), then hole
                    route.Add(new Vector3(currentHeadPos.x, topBorderPos.y, currentHeadPos.z));
                    break;
                }
            }

            // Always end at hole
            route.Add(holePos);

            if (debugMode)
            {
                Debug.Log($"[MoveToHoleViaBorders] Route has {route.Count} points:");
                for (int i = 0; i < route.Count && i < 3; i++)
                    Debug.Log($"  Route[{i}]: {route[i]}");
                if (route.Count > 3)
                    Debug.Log($"  ... ({route.Count - 3} more points)");
                Debug.Log($"  Route[{route.Count - 1}]: {route[route.Count - 1]}");
            }

            // Validate route
            if (route.Count < 2)
            {
                Debug.LogWarning("MoveToHoleViaBorders: route too short. Fallback to GoForward.");
                GoForward(1.0, _moveSpeed, onComplete);
                return;
            }

            // CRITICAL: Get existing spline points and modify their positions (don't remove them)
            // This preserves the point count and structure, just redirects the path
            SplinePoint[] existingPoints = _splineComputer.GetPoints();
            int existingPointCount = existingPoints.Length;

            if (debugMode)
            {
                Debug.Log($"[MoveToHoleViaBorders] Existing spline has {existingPointCount} points");
                Debug.Log($"[MoveToHoleViaBorders] Current _percentHead: {_percentHead}, _percentTail: {_percentTail}, _length: {_length}");
                Debug.Log($"[MoveToHoleViaBorders] Route has {route.Count} waypoints");
            }

            // Find where we are on the current spline (which point index corresponds to current head)
            // Current head is at _percentHead, so the point index is approximately:
            int currentHeadPointIndex = Mathf.FloorToInt((float)_percentHead * (existingPointCount - 1));
            currentHeadPointIndex = Mathf.Clamp(currentHeadPointIndex, 0, existingPointCount - 1);

            // Calculate how many points are ahead of current head (points that need to be redirected)
            int pointsAhead = existingPointCount - currentHeadPointIndex;

            if (debugMode)
            {
                Debug.Log($"[MoveToHoleViaBorders] Current head at point index: {currentHeadPointIndex}");
                Debug.Log($"[MoveToHoleViaBorders] Points ahead to redirect: {pointsAhead}");
            }

            // Redistribute the remaining points along the border route
            // Points before currentHeadPointIndex stay where they are (already traveled path)
            // Points from currentHeadPointIndex onwards get redistributed along the route
            
            // Create modified spline points array (same count, modified positions)
            SplinePoint[] modifiedPoints = new SplinePoint[existingPointCount];
            
            // Keep points before current head unchanged (preserve traveled path)
            for (int i = 0; i < currentHeadPointIndex; i++)
            {
                modifiedPoints[i] = existingPoints[i];
            }

            // Redistribute points from current head onwards along the border route
            if (pointsAhead > 0 && route.Count > 0)
            {
                // Calculate positions along the route for the remaining points
                // We want to distribute pointsAhead points along the route from route[0] to route[end]
                
                for (int i = 0; i < pointsAhead; i++)
                {
                    int pointIndex = currentHeadPointIndex + i;
                    
                    // Calculate position along route (0.0 = route[0], 1.0 = route[end])
                    float t = pointsAhead > 1 ? (float)i / (pointsAhead - 1) : 0f;
                    t = Mathf.Clamp01(t);
                    
                    // Interpolate along route segments
                    Vector3 newPosition = InterpolateAlongRoute(route, t);
                    
                    // Modify the existing point's position
                    SplinePoint modifiedPoint = existingPoints[pointIndex];
                    modifiedPoint.position = newPosition;
                    modifiedPoints[pointIndex] = modifiedPoint;
                }
            }
            else
            {
                // No points to redistribute, keep all as-is
                for (int i = currentHeadPointIndex; i < existingPointCount; i++)
                {
                    modifiedPoints[i] = existingPoints[i];
                }
            }

            // Update spline with modified points (same count, new positions)
            _splineComputer.SetPoints(modifiedPoints);

            // Path parameters stay the same (same number of points/segments)
            // _segments, _pathLength, _segmentLength remain unchanged
            // _percentHead, _percentTail, _length remain unchanged

            if (debugMode)
            {
                Debug.Log($"[MoveToHoleViaBorders] Modified {pointsAhead} points along border route");
                Debug.Log($"[MoveToHoleViaBorders] Spline point count unchanged: {existingPointCount}");
                Debug.Log($"[MoveToHoleViaBorders] Percents unchanged - Head: {_percentHead}, Tail: {_percentTail}, Length: {_length}");
            }

            // Update path to reflect new positions (percents unchanged, positions updated)
            UpdatePath(_percentHead, _percentTail);

            if (debugMode)
            {
                Debug.Log($"[MoveToHoleViaBorders] After UpdatePath - _points.Count: {_points.Count}");
                Debug.Log($"[MoveToHoleViaBorders] lineRenderer.positionCount: {_lineRenderer.positionCount}");
            }

            if (debugMode)
            {
                Vector3 headAfterUpdate = _head.localPosition;
                Vector3 routeStartPos = route[0];
                float distance = Vector3.Distance(headAfterUpdate, routeStartPos);
                Debug.Log($"[MoveToHoleViaBorders] After UpdatePath - Head position: {headAfterUpdate}");
                Debug.Log($"[MoveToHoleViaBorders] Route[0] position: {routeStartPos}");
                Debug.Log($"[MoveToHoleViaBorders] Distance between head and route[0]: {distance} (should be ~0)");
                Debug.Log($"[MoveToHoleViaBorders] _points.Count: {_points.Count}");
                if (_points.Count > 0)
                    Debug.Log($"[MoveToHoleViaBorders] _points[^1]: {_points[^1]}");
                Debug.Log($"[MoveToHoleViaBorders] Arrow transform.position: {transform.position}, localPosition: {transform.localPosition}");
            }

            // Move forward along the modified spline (same as GoForward)
            GoForward(1.0, _moveSpeed, onComplete);
        }

        /// <summary>
        /// Interpolates a position along a route based on parameter t [0, 1]
        /// </summary>
        private Vector3 InterpolateAlongRoute(List<Vector3> route, float t)
        {
            if (route == null || route.Count == 0)
                return Vector3.zero;

            if (route.Count == 1)
                return route[0];

            // Clamp t to [0, 1]
            t = Mathf.Clamp01(t);

            // Calculate which segment we're in
            int segmentCount = route.Count - 1;
            float segmentT = t * segmentCount;
            int segmentIndex = Mathf.FloorToInt(segmentT);
            segmentIndex = Mathf.Clamp(segmentIndex, 0, segmentCount - 1);

            // Calculate interpolation within segment
            float localT = segmentT - segmentIndex;
            localT = Mathf.Clamp01(localT);

            // Interpolate between route[segmentIndex] and route[segmentIndex + 1]
            Vector3 start = route[segmentIndex];
            Vector3 end = route[segmentIndex + 1];
            return Vector3.Lerp(start, end, localT);
        }
    

        private IEnumerator _CreateBorderPathWorld(List<Vector3> worldWaypoints, Action<Arrow> onComplete)
        {
            yield return null;

            // Decide spline space (Dreamteck supports World or Local space)
            bool splineIsWorld =
                _splineComputer != null &&
                _splineComputer.space == SplineComputer.Space.World;

            // Current head in LOCAL (because UpdatePath writes localPosition)
            Vector3 currentHeadLocal = (_points.Count > 0) ? _points[^1] : _head.localPosition;

            // Build spline points in the correct space
            List<SplinePoint> splinePoints = new List<SplinePoint>();

            if (splineIsWorld)
            {
                // Spline in WORLD: convert current head to world and use world waypoints as-is
                Vector3 currentHeadWorld = transform.TransformPoint(currentHeadLocal);
                splinePoints.Add(new SplinePoint(currentHeadWorld));

                foreach (var wp in worldWaypoints)
                    splinePoints.Add(new SplinePoint(wp));
            }
            else
            {
                // Spline in LOCAL: convert all world waypoints to local space
                splinePoints.Add(new SplinePoint(currentHeadLocal));

                foreach (var wpWorld in worldWaypoints)
                {
                    Vector3 wpLocal = transform.InverseTransformPoint(wpWorld);
                    splinePoints.Add(new SplinePoint(wpLocal));
                }
            }

            // Safety
            if (splinePoints.Count < 2)
            {
                Debug.LogWarning("Arrow._CreateBorderPathWorld: Not enough spline points.");
                onComplete?.Invoke(this);
                yield break;
            }

            // Apply spline
            _splineComputer.SetPoints(splinePoints.ToArray());

            // Recalculate path parameters (same pattern as SetData)
            _segments = splinePoints.Count - 1;
            _pathLength = _segments;
            _segmentLength = 1.0f / _segments;

            yield return null;

            // Preserve snake body length along spline percent
            double preservedLength = _length;

            // Start at the beginning of the new spline WITHOUT teleport:
            // head at 0, tail behind (clamped to 0)
            _percentHead = 0;
            _percentTail = 0;
            _length = preservedLength;

            // IMPORTANT: do NOT artificially jump the head forward (your previous _segmentLength hack).
            // That hack changes the visible head position immediately and causes a "snap".
            UpdatePath(_percentHead, _percentTail);

            // Now move forward exactly like GoForward does (same updater, same visuals)
            GoForward(1.0, _moveSpeed, onComplete);
        }

        /// <summary>
        /// IMovableSnake implementation: Routes to storage via borders
        /// </summary>
        void IMovableSnake.RouteToStorage(BorderWaypoints borders, Transform storageSlot, Action<IMovableSnake> onComplete)
        {
            if (storageSlot == null || borders == null)
            {
                Debug.LogWarning("Arrow.RouteToStorage: Invalid parameters!");
                onComplete?.Invoke(this);
                return;
            }

            // Use the same MoveToHoleViaBorders logic but with storage slot as target
            MoveToHoleViaBorders(storageSlot, borders, (arrow) => onComplete?.Invoke(this));
        }
    }
}
