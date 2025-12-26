using System.IO;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Handles JSON export and import of level data
    /// </summary>
    public static class SnakeLevelExporter
    {
        public static void ExportToJSON(SnakeLevelData levelData, string filePath)
        {
            string json = JsonUtility.ToJson(levelData, true);
            File.WriteAllText(filePath, json);
        }

        public static SnakeLevelData ImportFromJSON(string filePath)
        {
            if (!File.Exists(filePath))
            {
                Debug.LogError($"File not found: {filePath}");
                return new SnakeLevelData();
            }

            string json = File.ReadAllText(filePath);
            SnakeLevelData data = JsonUtility.FromJson<SnakeLevelData>(json);
            return data;
        }
    }
}

