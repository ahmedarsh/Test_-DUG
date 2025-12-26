using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// ScriptableObject for managing color library used in level editor
    /// </summary>
    [CreateAssetMenu(fileName = "ColorLibrary", menuName = "Snake Level Editor/Color Library")]
    public class ColorLibrary : ScriptableObject
    {
        [SerializeField] private List<Color> _colors = new List<Color>();

        public List<Color> Colors => _colors;

        public int Count => _colors.Count;

        public Color GetColor(int index)
        {
            if (index >= 0 && index < _colors.Count)
                return _colors[index];
            return Color.white;
        }

        public void AddColor(Color color)
        {
            if (!_colors.Contains(color))
            {
                _colors.Add(color);
            }
        }

        public void RemoveColor(int index)
        {
            if (index >= 0 && index < _colors.Count)
            {
                _colors.RemoveAt(index);
            }
        }

        public void Clear()
        {
            _colors.Clear();
        }
    }
}

