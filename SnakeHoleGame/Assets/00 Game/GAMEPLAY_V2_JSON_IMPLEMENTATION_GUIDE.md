# Gameplay V2 JSON Implementation Guide

## Overview

This guide documents the implementation of the V2 gameplay JSON loading system for the Snake Hole game. The system loads minimal gameplay data from `StreamingAssets/gameplay/Level_{index}.json` and builds the level scene with snakes, walls, and holes.

## Architecture

### Data Flow

```
Editor Save → StreamingAssets/LevelEditor/Level_{name}.json (full editor data)
          ↓
          Converter → StreamingAssets/gameplay/Level_{name}.json (V2 minimal)
          ↓
Gameplay Load → StreamingAssets/gameplay/Level_{index}.json → Build Scene
```

### Key Components

1. **StreamingAssetsLevelLoader.cs** - Loads V2 gameplay JSON files
2. **LevelManager.cs** - Manages level loading requests
3. **GameManager.cs** - Orchestrates level loading flow
4. **SnakeHoleLevelBuilder.cs** - Builds scene from gameplay data
5. **HolesManager.cs** - Manages hole spawning and shifting
6. **SnakeHoleCoordinator.cs** - Handles snake-to-hole matching

## File Structure

### Gameplay JSON Location
```
StreamingAssets/
  └── gameplay/
      ├── Level_0.json
      ├── Level_1.json
      └── Level_2.json
      ...
```

### JSON Format (V2 Minimal)

```json
{
  "rows": 10,
  "cols": 10,
  "cellSize": 1.0,
  "gap": 0.1,
  "snakes": [
    {
      "si": 0,
      "ci": 1,
      "cells": [
        {"r": 2, "c": 3},
        {"r": 2, "c": 4},
        {"r": 2, "c": 5}
      ]
    }
  ],
  "walls": [
    {"r": 5, "c": 5}
  ],
  "holes": [
    {"c": 0, "r": 0, "ci": 1},
    {"c": 1, "r": 0, "ci": 2}
  ]
}
```

**Field Names (Shortened for JSON size):**
- `si` = snakeId
- `ci` = colorIndex
- `r` = row
- `c` = col/column

## Implementation Details

### 1. Level Loading Pipeline

#### StreamingAssetsLevelLoader
- **Path**: `StreamingAssets/gameplay/`
- **File Pattern**: `Level_{index}.json`
- **Method**: `LoadGameplayLevelIndex(int levelIndex)`
- **Returns**: `SnakeHoleLevelDataGameplay`

**Usage:**
```csharp
var loader = GetComponent<StreamingAssetsLevelLoader>();
var levelData = loader.LoadGameplayLevelIndex(0); // Loads Level_0.json
```

#### LevelManager
- **Method**: `GetCurrentGameplayLevelData(Action<SnakeHoleLevelDataGameplay> callback)`
- Gets current level from PlayerPrefs and loads via loader
- **Level Index Calculation**: `PlayerPrefs.GetInt("Level", 1) - 1`

**Usage:**
```csharp
_levelManager.GetCurrentGameplayLevelData((levelData) => {
    if (levelData != null) {
        // Build level
    }
});
```

#### GameManager
- Calls `LevelManager.GetCurrentGameplayLevelData()`
- Passes data to `SnakeHoleLevelBuilder.BuildGameplayLevel()`
- Triggers gameplay events on completion

### 2. Grid Building

#### Grid Parameters (from JSON)
- `rows` - Number of grid rows
- `cols` - Number of grid columns
- `cellSize` - Size of each cell (Unity units)
- `gap` - Gap between cells (Unity units)

#### Grid Coordinate System
- **Origin**: Centered at `_gridOrigin` (configurable in builder)
- **Plane**: XZ plane (Y is up)
- **Mapping**: `GridPosGameplay.r/c` → World position via `GridToWorldGameplay()`

**Grid to World Conversion:**
```csharp
float x = gridOrigin.x + gridPos.c * (cellSize + gap) + cellSize * 0.5f;
float z = gridOrigin.z + gridPos.r * (cellSize + gap) + cellSize * 0.5f;
float y = gridOrigin.y;
```

### 3. Snake Spawning

#### Snake Structure
- **Parent GameObject**: `Snake_{snakeId}`
- **Component**: `SnakeEntity` (implements `IMovableSnake`)
- **Children**: Head, Body, Tail segments

#### Cell Ordering (CRITICAL)
- **cells[0]** = **Tail** (first cell in list)
- **cells[last]** = **Head** (last cell in list)
- **cells[1..last-1]** = **Body** segments

#### Head Direction Calculation
**Rule**: Head direction = `headCell - previousCell`

```csharp
// Head is at cells[last]
GridPosGameplay headCell = cells[cells.Count - 1];
GridPosGameplay prevCell = cells[cells.Count - 2];

// Direction: head - prev (forward/exit direction)
int deltaRow = headCell.r - prevCell.r;
int deltaCol = headCell.c - prevCell.c;
float yaw = GetYawFromDelta(deltaRow, deltaCol);
```

**Important**: 
- Do NOT apply extra 180° rotation to head
- Do NOT invert the direction
- Head must face the exit direction (forward from previous to head)

#### Segment Rotation
- **Tail**: Faces toward `cells[1]` (next cell)
- **Head**: Faces forward direction (`headCell - prevCell`)
- **Body**: Faces along tangent (`prev -> current -> next`)

#### Color Application
```csharp
int colorIndex = snakeData.ci;
ColorType colorType = _colorLibrary.GetColorTypeByIndex(colorIndex);
Color snakeColor = _colorLibrary.GetUnityColor(colorType);
ApplyColorToRenderer(segment, snakeColor);
```

### 4. Wall Spawning

#### Wall Data
- **Field**: `WallDataGameplay` with `r` (row) and `c` (col)
- **Occupancy**: Marked as `-1` in occupancy map
- **Position**: Calculated via `GridToWorldGameplay()`

**Spawning:**
```csharp
foreach (var wallData in levelData.walls) {
    Vector3 worldPos = GridToWorldGameplay(
        new GridPosGameplay { r = wallData.r, c = wallData.c }, 
        levelData, 
        gridOrigin
    );
    GameObject wall = Instantiate(_wallPrefab, parent);
    wall.transform.position = worldPos;
}
```

### 5. Hole Spawning

#### Hole Data (from JSON)
- **Field**: `HoleDataGameplay` with:
  - `c` = column (0-2)
  - `r` = row (0+)
  - `ci` = colorIndex

#### Hole Positioning
- **3 Columns**: Left (0), Center (1), Right (2)
- **Rows**: Vertical stacking (0 = top)
- **Position Calculation**: `CalculateHolePosition(column, row)`

```csharp
float columnSpacing = 2f;
float rowSpacing = 1.5f;
float x = -columnSpacing + column * columnSpacing;
float y = 0f - row * rowSpacing; // Rows go downward
```

#### Hole Initialization
```csharp
Hole hole = Instantiate(_holePrefab, parent);
hole.Initialize(colorIndex, columnIndex, rowIndex);
// Color is applied via SnakeColorLibrary in Initialize()
```

#### Hole Storage in HolesManager
- Holes stored in `_columns[columnIndex][rowIndex]`
- Top row (row 0) is active/available
- When hole consumed, column shifts up

### 6. Color Matching

#### Color System
- **Source of Truth**: `colorIndex` (maps to `ColorType` enum)
- **Library**: `SnakeColorLibrary` provides color/material lookup
- **Matching**: Uses `colorIndex`, NOT raw `Color` values

#### Snake Color
- Stored in `SnakeEntity._colorIndex`
- Accessed via `SnakeEntity.ColorIndex` or `ColorId` (legacy)
- Applied to all segment renderers

#### Hole Color
- Stored in `Hole.ColorIndex`
- Set via `Hole.Initialize(colorIndex, column, row)`
- Material/color applied via `SnakeColorLibrary`

#### Matching Logic
```csharp
// In SnakeHoleCoordinator
int snakeColorIndex = snake.ColorId; // Maps to ColorIndex
Hole matchingHole = _holesManager.GetTopHoleByColor(snakeColorIndex);
```

### 7. Occupancy Map

#### Purpose
- Tracks which cells are occupied by snakes or walls
- Used for collision detection
- Updated during spawning

#### Values
- `-1` = Wall
- `>= 0` = Snake ID
- `0` = Empty

#### Update Flow
1. Spawn walls → Mark as `-1`
2. Spawn snakes → Mark with `snakeId`
3. Pass to `MapManager.SetOccupancyMap()`

## Usage Example

### Complete Loading Flow

```csharp
// 1. GameManager requests level
_levelManager.GetCurrentGameplayLevelData((levelData) => {
    if (levelData == null) {
        Debug.LogError("Failed to load level!");
        return;
    }
    
    // 2. Builder creates scene
    _levelBuilder.BuildGameplayLevel(levelData, () => {
        // 3. Level ready - start gameplay
        EventManager.GamePlay.OnLevelCreatedEvent(this, null);
        EventManager.GamePlay.OnGamePlayEvent();
    });
});
```

### Manual Level Loading (for testing)

```csharp
var loader = GetComponent<StreamingAssetsLevelLoader>();
var levelData = loader.LoadGameplayLevelIndex(0); // Level_0.json

if (levelData != null) {
    var builder = GetComponent<SnakeHoleLevelBuilder>();
    builder.BuildGameplayLevel(levelData, () => {
        Debug.Log("Level built!");
    });
}
```

## Validation Checklist

After implementation, verify:

- ✅ **Snake Shapes**: Match editor exactly (same cell positions)
- ✅ **Head Direction**: Always correct (faces exit direction)
- ✅ **Snake Colors**: Match editor auto-color assignment
- ✅ **Hole Colors**: Match snake colors (1:1 per color)
- ✅ **Grid Coordinates**: Match editor grid (1:1 mapping)
- ✅ **Wall Positions**: Match editor exactly
- ✅ **Hole Positions**: Arranged in 3 columns correctly
- ✅ **Color Matching**: Snakes enter matching holes
- ✅ **Storage Logic**: Works as designed
- ✅ **No Editor Code**: Modified only gameplay scripts

## Troubleshooting

### Level Not Loading
- Check file exists: `StreamingAssets/gameplay/Level_{index}.json`
- Verify JSON format matches `SnakeHoleLevelDataGameplay`
- Check file permissions (especially on mobile)

### Snakes Facing Wrong Direction
- Verify head is at `cells[last]` (not `cells[0]`)
- Check `GetGameplayRotationFromNeighbors()` calculation
- Ensure no extra 180° rotation applied to head

### Holes Not Spawning
- Check `_holesManager` is assigned in builder
- Verify `_holeConfigs` field is set via reflection
- Check `InitializeColumns()` is called after setting configs

### Color Mismatch
- Verify `colorIndex` is set correctly in `SnakeEntity`
- Check `Hole.ColorIndex` matches snake color
- Ensure `SnakeColorLibrary` is assigned and has colors

### Grid Misalignment
- Check `_gridOrigin` and `_gridY` settings in builder
- Verify `cellSize` and `gap` match editor values
- Test with simple level (1 snake, 1 wall)

## File Reference

### Modified Files
- `Scripts/Gameplay/StreamingAssetsLevelLoader.cs`
- `Scripts/Gameplay/Managers/LevelManager.cs`
- `Scripts/Gameplay/Managers/GameManager.cs`
- `Scripts/Gameplay/SnakeHoleLevelBuilder.cs`

### New Data Classes
- `Scripts/LevelEditor/SnakeHoleLevelDataGameplay.cs`
- `Scripts/LevelEditor/SnakeLevelDataConverter.cs`

### Unchanged Files (Editor)
- All files in `Scripts/LevelEditor/` remain unchanged
- Editor saves to `StreamingAssets/LevelEditor/`
- Gameplay loads from `StreamingAssets/gameplay/`

## Notes

- **Editor and Gameplay are completely separate**: Editor code was NOT modified
- **V2 format is minimal**: No thresholds, no autoColorMode, no background index
- **Color matching uses colorIndex**: All color operations use index, not raw Color
- **Head direction is critical**: Must face exit direction for gameplay to work correctly
- **Holes come from JSON**: Not auto-generated in gameplay (loaded from editor save)

