using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    [Serializable]
    public enum SegmentType { None, Head, Body, Tail, Wall }
    public class SnakeSegment : MonoBehaviour
    {
        public SegmentType segmentType;
        public SnakeGroup snakeGroup;
        public SnakeGridCell relevantCell;
       
    }
}
