using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    [CreateAssetMenu(menuName = "ArrowPuzzle/Snake Color Proportion Config", fileName = "SnakeColorProportionConfig")]
    public class SnakeColorProportionConfig : ScriptableObject
    {
       
        [Min(1)] public int baseColorCount = 4;

        [Tooltip("Percentage boundaries like 20,40,60,80 (ascending). Last bucket is boundary..100")]
        public List<int> percentBoundaries = new List<int> { 20, 40, 60, 80 };

        [Tooltip("If -1, use Unity Random state. Otherwise deterministic.")]
        public int seed = -1;
    }
}