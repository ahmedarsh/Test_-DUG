using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Validates level data and shows counts per color
    /// </summary>
    public class LevelValidationPanel
    {
        private Dictionary<int, int> _snakesPerColor = new Dictionary<int, int>();
        private Dictionary<int, int> _holesPerColor = new Dictionary<int, int>();
        private bool _isValid = true;
        private string _validationMessage = "";

        public void DrawValidationPanel(SnakeLevelData levelData, ColorLibrary colorLibrary)
        {
            Validate(levelData, colorLibrary);

            // Show validation status
            if (_isValid)
            {
                EditorGUILayout.HelpBox("✓ Validation: OK", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox($"✗ Validation: {_validationMessage}", MessageType.Error);
            }

            EditorGUILayout.Space();

            // Show snake counts per color
            EditorGUILayout.LabelField("Snakes per Color:", EditorStyles.boldLabel);
            if (colorLibrary != null)
            {
                for (int i = 0; i < colorLibrary.Count; i++)
                {
                    int count = _snakesPerColor.ContainsKey(i) ? _snakesPerColor[i] : 0;
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.ColorField(colorLibrary.GetColor(i), GUILayout.Width(50));
                    EditorGUILayout.LabelField($"Color {i}: {count} snakes");
                    EditorGUILayout.EndHorizontal();
                }
            }

            EditorGUILayout.Space();

            // Show hole counts per color
            EditorGUILayout.LabelField("Holes per Color:", EditorStyles.boldLabel);
            if (colorLibrary != null)
            {
                for (int i = 0; i < colorLibrary.Count; i++)
                {
                    int count = _holesPerColor.ContainsKey(i) ? _holesPerColor[i] : 0;
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.ColorField(colorLibrary.GetColor(i), GUILayout.Width(50));
                    EditorGUILayout.LabelField($"Color {i}: {count} holes");
                    EditorGUILayout.EndHorizontal();
                }
            }
        }

        public bool Validate(SnakeLevelData levelData, ColorLibrary colorLibrary)
        {
            _snakesPerColor.Clear();
            _holesPerColor.Clear();
            _isValid = true;
            _validationMessage = "";

            if (levelData.width <= 0 || levelData.height <= 0)
            {
                _isValid = false;
                _validationMessage = "Grid dimensions must be greater than 0";
                return false;
            }

            if (levelData.snakes.Count == 0)
            {
                _isValid = false;
                _validationMessage = "No snakes in level";
                return false;
            }

            // Count snakes per color
            foreach (var snake in levelData.snakes)
            {
                if (snake.points.Count < 2)
                {
                    _isValid = false;
                    _validationMessage = $"Snake {snake.id} has less than 2 points";
                    return false;
                }

                if (!_snakesPerColor.ContainsKey(snake.colorId))
                    _snakesPerColor[snake.colorId] = 0;
                _snakesPerColor[snake.colorId]++;
            }

            // Count holes per color
            foreach (var hole in levelData.holes)
            {
                if (!_holesPerColor.ContainsKey(hole.colorId))
                    _holesPerColor[hole.colorId] = 0;
                _holesPerColor[hole.colorId]++;
            }

            // Check if counts match
            if (colorLibrary != null)
            {
                List<string> mismatches = new List<string>();
                foreach (var kvp in _snakesPerColor)
                {
                    int colorId = kvp.Key;
                    int snakeCount = kvp.Value;
                    int holeCount = _holesPerColor.ContainsKey(colorId) ? _holesPerColor[colorId] : 0;

                    if (snakeCount != holeCount)
                    {
                        mismatches.Add($"Color {colorId}: {snakeCount} snakes but {holeCount} holes");
                    }
                }

                if (mismatches.Count > 0)
                {
                    _isValid = false;
                    _validationMessage = string.Join(", ", mismatches);
                    return false;
                }
            }

            return true;
        }
    }
}

