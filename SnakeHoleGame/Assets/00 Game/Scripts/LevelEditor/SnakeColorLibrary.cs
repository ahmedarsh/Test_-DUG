using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ShadyInspector;
using VInspector; // Only use Shady for inspector attributes

namespace SnakeHole
{
    public enum ConfigurationType
    {
        OldConfiguration,
        NewConfiguration
    }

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

        [Title("Auto Color Assignment")]
        public ConfigurationType configurationType = ConfigurationType.OldConfiguration;

        // --- OLD CONFIGURATION ---
        [ShadyInspector.ShowIf("configurationType", ConfigurationType.OldConfiguration)]
        [Foldout("Color And Layer Sorting")]
        [Title("Snake Color Sorting Configs Old")]
        public float[] snakeProportionBoundariesOld = { 0.2f, 0.4f, 0.6f, 0.8f };

        // --- NEW CONFIGURATION ---
        [ShadyInspector.ShowIf("configurationType", ConfigurationType.NewConfiguration)]
        [Foldout("Color And Layer Sorting")]
        [MinMaxSlider(0, 1)] 
        public Vector2[] snakeProportionBoundariesBasic;

        [ShadyInspector.ShowIf("configurationType", ConfigurationType.NewConfiguration)]
        [Foldout("Color And Layer Sorting")]
        [MinMaxSlider(0, 1)] 
        public Vector2[] snakeProportionBoundariesSpecial;

        [ShadyInspector.ShowIf("configurationType", ConfigurationType.NewConfiguration)]
        [Foldout("Color And Layer Sorting")] 
        [Title("Snake Split Percentage")]
        [Range(0, 1)] public float baseColorSplit = 0.7f;

        [ShadyInspector.ShowIf("configurationType", ConfigurationType.NewConfiguration)]
        [Foldout("Color And Layer Sorting")]
        [Range(0, 1)] public float specialColorSplit = 0.3f;

        // --- SHARED CONFIGS ---
        [Foldout("Color And Layer Sorting")] 
        [Title("Snake Colors To Select In Start")]
        [Range(1, 10)] public int baseColorCount = 2;

        [Foldout("Color And Layer Sorting")] 
        [Title("Hole Color Sorting Configs")]
        public float[] holeProportionBoundaries = { 0.2f, 0.4f, 0.6f, 0.8f };


        [Space] [Space]
        [Title("Level Looping Config")]
        [Tooltip("Maximum level ID in the pool (e.g., if you have Level_0.json to Level_49.json, this is 50)")]
        [Foldout("LevelPoolConfig")]  public int maxLevelId = 50;

        
        [Tooltip("Level IDs to exclude from infinite mode (e.g., easy levels 1-5)")]
        [Foldout("LevelPoolConfig")]  public List<int> excludedFromInfinite = new List<int> { 1, 2, 3, 4, 5 };
        
        
        [Space] [Space]
        [Header("Background Images")]
        [Title("Level Editor Grid Background Images")]
        [SerializeField] private List<GameObject> backgroundImages = new List<GameObject>();

        public IReadOnlyList<GameObject> BackgroundImages => backgroundImages;

        // -----------------------------
        // Existing library API
        // -----------------------------

        public int Count => (_colors == null || _colors.Count == 0) ? System.Enum.GetValues(typeof(ColorType)).Length : _colors.Count;

        public Color GetUnityColor(ColorType colorType)
        {
            if (_colors != null && _colors.Count > 0)
            {
                var entry = _colors.FirstOrDefault(c => c.colorType == colorType);
                if (entry != null) return entry.color;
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

        public Color GetUnityColor(int colorIndex) => GetUnityColor(GetColorTypeByIndex(colorIndex));

        public Color GetBoxColor(ColorType colorType)
        {
            if (_colors != null && _colors.Count > 0)
            {
                var entry = _colors.FirstOrDefault(c => c.colorType == colorType);
                if (entry != null && entry.holeColor != Color.gray) return entry.holeColor;
            }
            return GetUnityColor(colorType);
        }

        public Material GetMaterial(ColorType colorType) => _colors?.FirstOrDefault(c => c.colorType == colorType)?.material;

        public ColorType GetColorTypeByIndex(int index)
        {
            if (_colors != null && _colors.Count > 0 && index >= 0 && index < _colors.Count)
                return _colors[index].colorType;

            var enumValues = System.Enum.GetValues(typeof(ColorType)).Cast<ColorType>().ToList();
            return (index >= 0 && index < enumValues.Count) ? enumValues[index] : ColorType.Red;
        }

        public int GetIndex(ColorType colorType)
        {
            if (_colors != null && _colors.Count > 0)
            {
                int index = _colors.FindIndex(c => c.colorType == colorType);
                if (index >= 0) return index;
            }
            return (int)colorType;
        }

        public List<ColorType> GetAllColorTypes()
        {
            if (_colors != null && _colors.Count > 0) return _colors.Select(c => c.colorType).ToList();
            return System.Enum.GetValues(typeof(ColorType)).Cast<ColorType>().ToList();
        }

        [System.Obsolete("Use GetUnityColor(ColorType) or GetUnityColor(int) instead")]
        public Color GetUnityColor(int colorId, bool useLegacyId) => useLegacyId ? GetUnityColor(colorId) : GetUnityColor((ColorType)colorId);
    }
}