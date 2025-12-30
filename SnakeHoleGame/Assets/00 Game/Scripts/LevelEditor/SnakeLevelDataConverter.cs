using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ArrowsPuzzle
{
    /// <summary>
    /// Utility for converting between editor and gameplay data models
    /// </summary>
    public static class SnakeLevelDataConverter
    {
        /// <summary>
        /// Converts editor data to minimal gameplay data (V2 format)
        /// Only copies gameplay-essential fields
        /// </summary>
        public static SnakeHoleLevelDataGameplay ToGameplay(SnakeHoleLevelDataEditor editor)
        {
            if (editor == null)
                return null;

            var gameplay = new SnakeHoleLevelDataGameplay
            {
                rows = editor.rows,
                cols = editor.cols,
                cellSize = editor.cellSize,
                gap = editor.gap,
                snakes = new List<SnakeDataGameplay>(),
                walls = new List<WallDataGameplay>(),
                holes = new List<HoleDataGameplay>()
            };

            // Convert snakes (only gameplay fields)
            foreach (var snake in editor.snakes)
            {
                var gameplaySnake = new SnakeDataGameplay
                {
                    si = snake.snakeId,
                    ci = snake.colorIndex,
                    cells = new List<GridPosGameplay>()
                };
                
                // Convert GridPos to GridPosGameplay
                foreach (var cell in snake.cells)
                {
                    gameplaySnake.cells.Add(new GridPosGameplay
                    {
                        r = cell.row,
                        c = cell.col
                    });
                }
                
                gameplay.snakes.Add(gameplaySnake);
            }

            // Convert walls (editor WallData to gameplay WallDataGameplay)
            foreach (var wall in editor.walls)
            {
                gameplay.walls.Add(new WallDataGameplay
                {
                    r = wall.row,
                    c = wall.col
                });
            }

            // Convert holes (only gameplay fields)
            foreach (var hole in editor.holes)
            {
                gameplay.holes.Add(new HoleDataGameplay
                {
                    c = hole.column,
                    r = hole.row,
                    ci = hole.colorIndex
                });
            }

            return gameplay;
        }

        /// <summary>
        /// Converts gameplay data to editor data with default editor fields
        /// Useful for importing gameplay JSON into editor
        /// </summary>
        public static SnakeHoleLevelDataEditor ToEditorDefaults(SnakeHoleLevelDataGameplay gameplay)
        {
            if (gameplay == null)
                return null;

            var editor = new SnakeHoleLevelDataEditor
            {
                rows = gameplay.rows,
                cols = gameplay.cols,
                cellSize = gameplay.cellSize,
                gap = gameplay.gap,
                snakes = new List<SnakeDataEditor>(),
                walls = new List<WallData>(),
                holes = new List<HoleDataEditor>(),
                // Default editor fields
                holeThresholds = new int[] { 20, 40, 60, 80 },
                snakeThresholds = new int[] { 20, 40, 60, 80 },
                levelColorIndices = new List<int>(),
                autoColorMode = false,
                backgroundImageIndex = -1
            };

            // Convert snakes (add legacy colorId for compatibility)
            foreach (var snake in gameplay.snakes)
            {
                var editorSnake = new SnakeDataEditor
                {
                    snakeId = snake.si,
                    colorIndex = snake.ci,
                    colorId = snake.ci, // Sync for backward compatibility
                    cells = new List<GridPos>()
                };
                
                // Convert GridPosGameplay to GridPos
                foreach (var cell in snake.cells)
                {
                    editorSnake.cells.Add(new GridPos(cell.r, cell.c));
                }
                
                editor.snakes.Add(editorSnake);
            }

            // Convert walls (gameplay WallDataGameplay to editor WallData)
            foreach (var wall in gameplay.walls)
            {
                editor.walls.Add(new WallData
                {
                    row = wall.r,
                    col = wall.c
                });
            }

            // Convert holes (add legacy colorId for compatibility)
            foreach (var hole in gameplay.holes)
            {
                editor.holes.Add(new HoleDataEditor
                {
                    column = hole.c,
                    row = hole.r,
                    colorIndex = hole.ci,
                    colorId = hole.ci // Sync for backward compatibility
                });
            }

            // Extract unique color indices from snakes and holes
            var colorIndices = new HashSet<int>();
            foreach (var snake in gameplay.snakes)
            {
                if (snake.ci >= 0)
                    colorIndices.Add(snake.ci);
            }
            foreach (var hole in gameplay.holes)
            {
                if (hole.ci >= 0)
                    colorIndices.Add(hole.ci);
            }
            editor.levelColorIndices = colorIndices.OrderBy(x => x).ToList();

            return editor;
        }
    }
}

