using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Wrapper around GameData color library for snake/hole colors
    /// Uses ColorType enum instead of raw Color values
    /// </summary>
    [CreateAssetMenu(fileName = "SnakeColorLibrary", menuName = "Snake Level Editor/Color Library")]
    public class SnakeColorLibrary : ScriptableObject
    {
        [Header("Color Entries")]
        [SerializeField] private List<ColorEntry> _colors = new List<ColorEntry>();

        [System.Serializable]
        public class ColorEntry
        {
            public ColorType colorType;
            public Color color;
            public Color boxColor;
            public Material material;
        }

        /// <summary>
        /// Gets the count of available colors
        /// </summary>
        public int Count
        {
            get
            {
                // Use enum count if colors list is empty
                if (_colors == null || _colors.Count == 0)
                {
                    return System.Enum.GetValues(typeof(ColorType)).Length;
                }
                return _colors.Count;
            }
        }

        /// <summary>
        /// Gets Unity Color for a ColorType
        /// </summary>
        public Color GetUnityColor(ColorType colorType)
        {
            // Check local colors list
            if (_colors != null && _colors.Count > 0)
            {
                var entry = _colors.FirstOrDefault(c => c.colorType == colorType);
                if (entry != null)
                    return entry.color;
            }

            // Fallback: return default colors based on ColorType
            return GetDefaultColor(colorType);
        }

        /// <summary>
        /// Gets default color for a ColorType (fallback)
        /// </summary>
        private Color GetDefaultColor(ColorType colorType)
        {
            switch (colorType)
            {
                case ColorType.Red: return Color.red;
                case ColorType.Green: return Color.green;
                case ColorType.Blue: return Color.blue;
                case ColorType.Yellow: return Color.yellow;
                case ColorType.Orange: return new Color(1f, 0.5f, 0f);
                case ColorType.Purple: return new Color(0.5f, 0f, 0.5f);
                case ColorType.Pink: return new Color(1f, 0.75f, 0.8f);
                case ColorType.Cyan: return Color.cyan;
                default: return Color.white;
            }
        }

        /// <summary>
        /// Gets Unity Color by index (maps to ColorType)
        /// </summary>
        public Color GetUnityColor(int colorIndex)
        {
            ColorType colorType = GetColorTypeByIndex(colorIndex);
            return GetUnityColor(colorType);
        }

        /// <summary>
        /// Gets Box Color for a ColorType
        /// </summary>
        public Color GetBoxColor(ColorType colorType)
        {
            // Check local colors list
            if (_colors != null && _colors.Count > 0)
            {
                var entry = _colors.FirstOrDefault(c => c.colorType == colorType);
                if (entry != null && entry.boxColor != Color.gray)
                    return entry.boxColor;
            }

            return GetUnityColor(colorType); // Fallback to regular color
        }

        /// <summary>
        /// Gets Material for a ColorType
        /// </summary>
        public Material GetMaterial(ColorType colorType)
        {
            // Check local colors list
            if (_colors != null && _colors.Count > 0)
            {
                var entry = _colors.FirstOrDefault(c => c.colorType == colorType);
                if (entry != null)
                    return entry.material;
            }

            return null;
        }

        /// <summary>
        /// Gets ColorType by index
        /// </summary>
        public ColorType GetColorTypeByIndex(int index)
        {
            // Check local colors list first
            if (_colors != null && _colors.Count > 0 && index >= 0 && index < _colors.Count)
            {
                return _colors[index].colorType;
            }

            // Fallback: use enum values
            var enumValues = System.Enum.GetValues(typeof(ColorType)).Cast<ColorType>().ToList();
            if (index >= 0 && index < enumValues.Count)
                return enumValues[index];

            return ColorType.Red; // Default
        }

        /// <summary>
        /// Gets index for a ColorType
        /// </summary>
        public int GetIndex(ColorType colorType)
        {
            // Check local colors list first
            if (_colors != null && _colors.Count > 0)
            {
                int index = _colors.FindIndex(c => c.colorType == colorType);
                if (index >= 0)
                    return index;
            }

            // Fallback: use enum value as index
            return (int)colorType;
        }

        /// <summary>
        /// Gets all available ColorTypes
        /// </summary>
        public List<ColorType> GetAllColorTypes()
        {
            // Use local colors list if available
            if (_colors != null && _colors.Count > 0)
            {
                return _colors.Select(c => c.colorType).ToList();
            }

            // Fallback: use enum values
            return System.Enum.GetValues(typeof(ColorType)).Cast<ColorType>().ToList();
        }

        /// <summary>
        /// Legacy method for backward compatibility
        /// </summary>
        [System.Obsolete("Use GetUnityColor(ColorType) or GetUnityColor(int) instead")]
        public Color GetUnityColor(int colorId, bool useLegacyId)
        {
            if (useLegacyId)
            {
                // Treat colorId as index
                return GetUnityColor(colorId);
            }
            return GetUnityColor((ColorType)colorId);
        }
    }
}

