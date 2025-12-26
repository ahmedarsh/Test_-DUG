using System.Collections.Generic;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// ScriptableObject for managing color library
    /// </summary>
    [CreateAssetMenu(fileName = "SnakeColorLibrary", menuName = "Snake Level Editor/Color Library new")]
    public class SnakeColorLibrary : ScriptableObject
    {
        [System.Serializable]
        public class ColorEntry
        {
            public int colorId;
            public string displayName;
            public Color color;
        }

        [SerializeField] private List<ColorEntry> _colors = new List<ColorEntry>();

        public int Count => _colors.Count;

        public Color GetUnityColor(int colorId)
        {
            var entry = _colors.Find(c => c.colorId == colorId);
            if (entry != null)
                return entry.color;
            return Color.white;
        }

        public string GetDisplayName(int colorId)
        {
            var entry = _colors.Find(c => c.colorId == colorId);
            if (entry != null)
                return entry.displayName;
            return $"Color {colorId}";
        }

        public List<ColorEntry> GetAllColors()
        {
            return new List<ColorEntry>(_colors);
        }

        public void AddColor(int colorId, string displayName, Color color)
        {
            var existing = _colors.Find(c => c.colorId == colorId);
            if (existing != null)
            {
                existing.displayName = displayName;
                existing.color = color;
            }
            else
            {
                _colors.Add(new ColorEntry { colorId = colorId, displayName = displayName, color = color });
            }
        }
    }
}

