using System.Collections.Generic;
using System.Linq;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Serialization;

namespace ArrowsPuzzle
{
    public enum ConfigurationType
    {
        OldConfiguration,
        NewConfiguration
    }

    /// <summary>
    /// Wrapper around GameData color library for snake/hole colors
    /// Uses ColorType enum instead of raw Color values
    /// ALSO stores Bus-Mania style proportion configuration for auto assignment.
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
            public Color holeColor;
            public Material material;
        }

        // -----------------------------
        // Bus-Mania style configuration
        // -----------------------------

        [Header("Auto Color Assignment - Config (Bus Mania Style)")]
        public ConfigurationType configurationType = ConfigurationType.OldConfiguration;

        [Tooltip("Old style boundaries used by SnakeProportionAllocator (0..1). Example: 0.2,0.4,0.6,0.8")]
       
        [ShowIf("configurationType",ConfigurationType.OldConfiguration)]
        [Space][Space][Space][Space][Space][Space]
        [FoldoutGroup("Color And Layer Sorting")] [Title("Color Sorting", subtitle: " Snake Color Sorting Configs Old", titleAlignment: TitleAlignments.Centered)]
        public float[] snakeProportionBoundariesOld = { 0.2f, 0.4f, 0.6f, 0.8f };

        [Tooltip("New style: basic boundaries ranges per stage (0..1). Each Vector2 is [min,max] range in normalized index.")]
        [Space][Space]
        [ShowIf("configurationType",ConfigurationType.NewConfiguration)]
        [FoldoutGroup("Color And Layer Sorting")]
        [MinMaxSlider(0, 1, showFields: true)] public Vector2[] snakeProportionBoundariesBasic;

        [Tooltip("New style: special boundaries ranges per stage (0..1). Each Vector2 is [min,max] range in normalized index.")]
        [Space][Space]
        [ShowIf("configurationType",ConfigurationType.NewConfiguration)]
        [FoldoutGroup("Color And Layer Sorting")]
        [MinMaxSlider(0, 1, showFields: true)] public Vector2[] snakeProportionBoundariesSpecial;

        [ShowIf("configurationType",ConfigurationType.NewConfiguration)]
        [Space] 
        [FoldoutGroup("Color And Layer Sorting")] [Title("Snake Split Percentage",titleAlignment: TitleAlignments.Left)]
        //[HorizontalGroup("position"), LabelWidth(30)]
        [Range(0,1)]public float baseColorSplit = 0.7f;

        [ShowIf("configurationType",ConfigurationType.NewConfiguration)]
        [Space] 
        [FoldoutGroup("Color And Layer Sorting")]
        //[HorizontalGroup("position"), LabelWidth(30)]
        [Range(0,1)] public float specialColorSplit = 0.3f;

        [Space] 
        [FoldoutGroup("Color And Layer Sorting")] [Title("Snake Colors To Select In Start",titleAlignment: TitleAlignments.Left)]
        //[HorizontalGroup("position"), LabelWidth(30)]
        [Range(1,10)]public int baseColorCount = 2;

        [Tooltip("Holes boundaries like PassengerColorAssigner (0..1). Example: 0.2,0.4,0.6,0.8")]
       
        [Space][Space]
        [FoldoutGroup("Color And Layer Sorting")] [Title("Color Sorting", subtitle: " Hole Color Sorting Configs", titleAlignment: TitleAlignments.Centered)]
        public float[] holeProportionBoundaries = { 0.2f, 0.4f, 0.6f, 0.8f };


        [Space]
        [Space]
        [Header("Background Images")]
        [SerializeField] private List<GameObject> backgroundImages = new List<GameObject>();

        /// <summary>
        /// Read-only access to background image prefabs
        /// </summary>
        public IReadOnlyList<GameObject> BackgroundImages => backgroundImages;

        // -----------------------------
        // Existing library API
        // -----------------------------

        public int Count
        {
            get
            {
                if (_colors == null || _colors.Count == 0)
                    return System.Enum.GetValues(typeof(ColorType)).Length;
                return _colors.Count;
            }
        }

        public Color GetUnityColor(ColorType colorType)
        {
            if (_colors != null && _colors.Count > 0)
            {
                var entry = _colors.FirstOrDefault(c => c.colorType == colorType);
                if (entry != null)
                    return entry.color;
            }
            return GetDefaultColor(colorType);
        }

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

        public Color GetUnityColor(int colorIndex)
        {
            ColorType colorType = GetColorTypeByIndex(colorIndex);
            return GetUnityColor(colorType);
        }

        public Color GetBoxColor(ColorType colorType)
        {
            if (_colors != null && _colors.Count > 0)
            {
                var entry = _colors.FirstOrDefault(c => c.colorType == colorType);
                if (entry != null && entry.holeColor != Color.gray)
                    return entry.holeColor;
            }
            return GetUnityColor(colorType);
        }

        public Material GetMaterial(ColorType colorType)
        {
            if (_colors != null && _colors.Count > 0)
            {
                var entry = _colors.FirstOrDefault(c => c.colorType == colorType);
                if (entry != null)
                    return entry.material;
            }
            return null;
        }

        public ColorType GetColorTypeByIndex(int index)
        {
            if (_colors != null && _colors.Count > 0 && index >= 0 && index < _colors.Count)
                return _colors[index].colorType;

            var enumValues = System.Enum.GetValues(typeof(ColorType)).Cast<ColorType>().ToList();
            if (index >= 0 && index < enumValues.Count)
                return enumValues[index];

            return ColorType.Red;
        }

        public int GetIndex(ColorType colorType)
        {
            if (_colors != null && _colors.Count > 0)
            {
                int index = _colors.FindIndex(c => c.colorType == colorType);
                if (index >= 0)
                    return index;
            }
            return (int)colorType;
        }

        public List<ColorType> GetAllColorTypes()
        {
            if (_colors != null && _colors.Count > 0)
                return _colors.Select(c => c.colorType).ToList();

            return System.Enum.GetValues(typeof(ColorType)).Cast<ColorType>().ToList();
        }

        [System.Obsolete("Use GetUnityColor(ColorType) or GetUnityColor(int) instead")]
        public Color GetUnityColor(int colorId, bool useLegacyId)
        {
            if (useLegacyId) return GetUnityColor(colorId);
            return GetUnityColor((ColorType)colorId);
        }
    }
}
