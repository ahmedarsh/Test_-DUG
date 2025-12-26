using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Main editor window for grid-based snake level editing
    /// </summary>
    public class GridLevelEditorWindow : EditorWindow
    {
        #region Private properties

        private SnakeLevelData _levelData = new SnakeLevelData();
        private ColorLibrary _colorLibrary;
        private GridGenerator _gridGenerator;
        private SnakePathEditor _pathEditor;
        private LevelValidationPanel _validationPanel;

        private Vector2 _scrollPosition;
        private int _selectedSnakeId = -1;
        private int _nextSnakeId = 1;

        private bool _showGridSettings = true;
        private bool _showSnakeList = true;
        private bool _showColorSettings = true;
        private bool _showHoleSettings = true;
        private bool _showValidation = true;
        private bool _showExport = true;

        #endregion

        #region Unity messages

        [MenuItem("Tools/Snake Level Editor")]
        public static void ShowWindow()
        {
            GetWindow<GridLevelEditorWindow>("Snake Level Editor");
        }

        private void OnEnable()
        {
            SceneView.duringSceneGui += OnSceneGUI;
            _gridGenerator = new GridGenerator();
            _pathEditor = new SnakePathEditor();
            _validationPanel = new LevelValidationPanel();
        }

        private void OnDisable()
        {
            SceneView.duringSceneGui -= OnSceneGUI;
        }

        private void OnGUI()
        {
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);

            // Grid Settings
            _showGridSettings = EditorGUILayout.Foldout(_showGridSettings, "Grid Settings", true);
            if (_showGridSettings)
            {
                EditorGUILayout.BeginVertical("box");
                _levelData.width = EditorGUILayout.IntField("Width", _levelData.width);
                _levelData.height = EditorGUILayout.IntField("Height", _levelData.height);

                if (GUILayout.Button("Generate Grid"))
                {
                    GenerateGrid();
                }
                EditorGUILayout.EndVertical();
            }

            // Color Library
            _showColorSettings = EditorGUILayout.Foldout(_showColorSettings, "Color Library", true);
            if (_showColorSettings)
            {
                EditorGUILayout.BeginVertical("box");
                _colorLibrary = (ColorLibrary)EditorGUILayout.ObjectField("Color Library", _colorLibrary, typeof(ColorLibrary), false);
                
                if (_colorLibrary == null)
                {
                    if (GUILayout.Button("Create New Color Library"))
                    {
                        CreateColorLibrary();
                    }
                }
                else
                {
                    EditorGUILayout.LabelField($"Colors: {_colorLibrary.Count}");
                    if (GUILayout.Button("Auto Assign Snake Colors"))
                    {
                        AutoAssignSnakeColors();
                    }
                }
                EditorGUILayout.EndVertical();
            }

            // Snake List
            _showSnakeList = EditorGUILayout.Foldout(_showSnakeList, $"Snakes ({_levelData.snakes.Count})", true);
            if (_showSnakeList)
            {
                EditorGUILayout.BeginVertical("box");
                
                for (int i = 0; i < _levelData.snakes.Count; i++)
                {
                    var snake = _levelData.snakes[i];
                    EditorGUILayout.BeginHorizontal();
                    
                    bool isSelected = _selectedSnakeId == snake.id;
                    if (EditorGUILayout.Toggle(isSelected, GUILayout.Width(20)))
                    {
                        _selectedSnakeId = snake.id;
                    }
                    else if (isSelected)
                    {
                        _selectedSnakeId = -1;
                    }

                    EditorGUILayout.LabelField($"Snake {snake.id}", GUILayout.Width(80));
                    EditorGUILayout.LabelField($"Points: {snake.points.Count}", GUILayout.Width(80));
                    
                    if (_colorLibrary != null)
                    {
                        int colorIndex = EditorGUILayout.IntField("Color", snake.colorId, GUILayout.Width(60));
                        snake.colorId = Mathf.Clamp(colorIndex, 0, _colorLibrary.Count - 1);
                        EditorGUILayout.ColorField(_colorLibrary.GetColor(snake.colorId), GUILayout.Width(50));
                    }

                    if (GUILayout.Button("Delete", GUILayout.Width(60)))
                    {
                        _levelData.snakes.RemoveAt(i);
                        if (_selectedSnakeId == snake.id)
                            _selectedSnakeId = -1;
                        i--;
                    }
                    EditorGUILayout.EndHorizontal();
                }

                if (GUILayout.Button("Add New Snake"))
                {
                    AddNewSnake();
                }

                EditorGUILayout.EndVertical();
            }

            // Hole Settings
            _showHoleSettings = EditorGUILayout.Foldout(_showHoleSettings, $"Holes ({_levelData.holes.Count})", true);
            if (_showHoleSettings)
            {
                EditorGUILayout.BeginVertical("box");
                
                if (GUILayout.Button("Auto Generate Holes"))
                {
                    AutoGenerateHoles();
                }

                EditorGUILayout.LabelField("Hole Color Thresholds:");
                _levelData.holeColorThresholds.t1 = EditorGUILayout.FloatField("T1 (0-20%)", _levelData.holeColorThresholds.t1);
                _levelData.holeColorThresholds.t2 = EditorGUILayout.FloatField("T2 (20-40%)", _levelData.holeColorThresholds.t2);
                _levelData.holeColorThresholds.t3 = EditorGUILayout.FloatField("T3 (40-60%)", _levelData.holeColorThresholds.t3);
                _levelData.holeColorThresholds.t4 = EditorGUILayout.FloatField("T4 (60-80%)", _levelData.holeColorThresholds.t4);

                for (int i = 0; i < _levelData.holes.Count; i++)
                {
                    var hole = _levelData.holes[i];
                    EditorGUILayout.BeginHorizontal();
                    EditorGUILayout.LabelField($"Hole {i}", GUILayout.Width(60));
                    EditorGUILayout.LabelField($"Col: {hole.columnIndex}, Row: {hole.rowIndex}", GUILayout.Width(100));
                    
                    if (_colorLibrary != null)
                    {
                        int colorIndex = EditorGUILayout.IntField("Color", hole.colorId, GUILayout.Width(60));
                        hole.colorId = Mathf.Clamp(colorIndex, 0, _colorLibrary.Count - 1);
                        EditorGUILayout.ColorField(_colorLibrary.GetColor(hole.colorId), GUILayout.Width(50));
                    }

                    if (GUILayout.Button("Delete", GUILayout.Width(60)))
                    {
                        _levelData.holes.RemoveAt(i);
                        i--;
                    }
                    EditorGUILayout.EndHorizontal();
                }

                EditorGUILayout.EndVertical();
            }

            // Validation
            _showValidation = EditorGUILayout.Foldout(_showValidation, "Validation", true);
            if (_showValidation)
            {
                EditorGUILayout.BeginVertical("box");
                _validationPanel.DrawValidationPanel(_levelData, _colorLibrary);
                EditorGUILayout.EndVertical();
            }

            // Export
            _showExport = EditorGUILayout.Foldout(_showExport, "Export/Import", true);
            if (_showExport)
            {
                EditorGUILayout.BeginVertical("box");
                
                if (GUILayout.Button("Export to JSON"))
                {
                    ExportToJSON();
                }

                if (GUILayout.Button("Import from JSON"))
                {
                    ImportFromJSON();
                }

                _levelData.excludedFromInfinite = EditorGUILayout.Toggle("Excluded from Infinite", _levelData.excludedFromInfinite);

                EditorGUILayout.EndVertical();
            }

            EditorGUILayout.EndScrollView();

            // Scene view instructions
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Scene View: Click dots to build snake paths. Backspace to undo last point. Enter to finish snake.", MessageType.Info);
        }

        private void OnSceneGUI(SceneView sceneView)
        {
            if (_levelData.width <= 0 || _levelData.height <= 0)
                return;

            _gridGenerator.DrawGrid(_levelData.width, _levelData.height);
            _pathEditor.HandleSceneInput(_levelData, _selectedSnakeId, ref _nextSnakeId);
        }

        #endregion

        #region Private methods

        private void GenerateGrid()
        {
            if (_levelData.width <= 0 || _levelData.height <= 0)
            {
                EditorUtility.DisplayDialog("Error", "Width and Height must be greater than 0", "OK");
                return;
            }

            SceneView.RepaintAll();
        }

        private void AddNewSnake()
        {
            var newSnake = new SnakeData
            {
                id = _nextSnakeId++,
                colorId = 0,
                direction = "Up",
                points = new List<GridPoint>()
            };
            _levelData.snakes.Add(newSnake);
            _selectedSnakeId = newSnake.id;
        }

        private void CreateColorLibrary()
        {
            var library = CreateInstance<ColorLibrary>();
            string path = EditorUtility.SaveFilePanelInProject("Create Color Library", "ColorLibrary", "asset", "Save color library");
            if (!string.IsNullOrEmpty(path))
            {
                AssetDatabase.CreateAsset(library, path);
                AssetDatabase.SaveAssets();
                _colorLibrary = library;
            }
        }

        private void AutoAssignSnakeColors()
        {
            if (_colorLibrary == null || _colorLibrary.Count == 0)
            {
                EditorUtility.DisplayDialog("Error", "Color Library is empty!", "OK");
                return;
            }

            SnakeColorAssigner.AssignColors(_levelData, _colorLibrary);
            EditorUtility.DisplayDialog("Success", "Snake colors assigned!", "OK");
        }

        private void AutoGenerateHoles()
        {
            if (_colorLibrary == null || _colorLibrary.Count == 0)
            {
                EditorUtility.DisplayDialog("Error", "Color Library is required!", "OK");
                return;
            }

            HoleGenerator.GenerateHoles(_levelData, _colorLibrary);
            EditorUtility.DisplayDialog("Success", $"Generated {_levelData.holes.Count} holes!", "OK");
        }

        private void ExportToJSON()
        {
            if (!_validationPanel.Validate(_levelData, _colorLibrary))
            {
                EditorUtility.DisplayDialog("Validation Failed", "Please fix validation errors before exporting.", "OK");
                return;
            }

            string path = EditorUtility.SaveFilePanel("Export Level JSON", "Assets/Resources/Levels", "level", "json");
            if (!string.IsNullOrEmpty(path))
            {
                SnakeLevelExporter.ExportToJSON(_levelData, path);
                AssetDatabase.Refresh();
                EditorUtility.DisplayDialog("Success", "Level exported successfully!", "OK");
            }
        }

        private void ImportFromJSON()
        {
            string path = EditorUtility.OpenFilePanel("Import Level JSON", "Assets/Resources/Levels", "json");
            if (!string.IsNullOrEmpty(path))
            {
                _levelData = SnakeLevelExporter.ImportFromJSON(path);
                _nextSnakeId = _levelData.snakes.Count > 0 ? _levelData.snakes.Max(s => s.id) + 1 : 1;
                EditorUtility.DisplayDialog("Success", "Level imported successfully!", "OK");
            }
        }

        #endregion
    }
}

