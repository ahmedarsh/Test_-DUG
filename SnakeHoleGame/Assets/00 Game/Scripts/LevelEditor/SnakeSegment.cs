using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SnakeHole
{
    [Serializable]
    public enum SegmentType { None, Head, Body, Tail, Wall }
    public class SnakeSegment : MonoBehaviour
    {
        public SegmentType segmentType;
        public SnakeGroup snakeGroup;
        public SnakeGridCell relevantCell;
        public List<Renderer> renderers = new List<Renderer>();
       
    }
}
