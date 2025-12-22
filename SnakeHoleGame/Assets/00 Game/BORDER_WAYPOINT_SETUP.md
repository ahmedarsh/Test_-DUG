# Border Waypoint System - Setup Guide

## Overview

The Border Waypoint System routes arrows/snakes along screen borders when they are removed, preventing them from disrupting other game objects. The path depends on the arrow's facing direction.

---

## New Scripts Created

1. **BorderWaypoints.cs** - Manages 4 border transform references
2. **BorderPathBuilder.cs** - Static utility that builds paths based on direction
3. **Arrow.cs** - Added `MoveToHoleViaBorders()` method

---

## Setup Steps

### 1. Create Border Waypoint Transforms

**In your scene:**

1. Create an empty GameObject: `BorderWaypoints` (or any name)
2. Add the `BorderWaypoints.cs` component
3. Create 4 child empty GameObjects:
   - `LeftBorder`
   - `RightBorder`
   - `TopBorder`
   - `BottomBorder`

4. Position these transforms at your desired border positions:
   - **LeftBorder**: Left edge of screen/play area
   - **RightBorder**: Right edge of screen/play area
   - **TopBorder**: Top edge (where holes are located)
   - **BottomBorder**: Bottom edge of screen/play area

**Example positions:**
```
LeftBorder:   (-10, 0, 0)
RightBorder:  (10, 0, 0)
TopBorder:    (0, 8, 0)
BottomBorder: (0, -8, 0)
```

5. In `BorderWaypoints` Inspector:
   - Assign `LeftBorder` transform
   - Assign `RightBorder` transform
   - Assign `TopBorder` transform
   - Assign `BottomBorder` transform

---

### 2. Assign BorderWaypoints to Coordinator

1. Select `SnakeHoleCoordinator` GameObject
2. In Inspector, find **Border Waypoints** field
3. Assign the `BorderWaypoints` GameObject

**Note**: If not assigned, the system will try to find it using `FindObjectOfType`, but explicit assignment is recommended.

---

### 3. Assign BorderWaypoints to GamePlay

1. Select `GamePlay` GameObject (or the GameObject with `GamePlay.cs`)
2. The system will auto-find `BorderWaypoints` in `Start()`
3. For explicit assignment, you can add a serialized field (optional)

---

## Path Rules by Direction

### Facing Right →
1. Move to **LeftBorder** (keep Y constant, only X changes)
2. Move to **TopBorder** (keep X constant, only Y changes)
3. Move to **target hole/storage**

### Facing Left ←
1. Move to **LeftBorder** (keep Y constant, only X changes)
2. Move to **TopBorder** (keep X constant, only Y changes)
3. Move to **target hole/storage**

### Facing Down ↓
1. Move to **BottomBorder** (keep X constant, only Y changes)
2. Move to **LeftBorder OR RightBorder** (choose closest to target, keep Y constant)
3. Move to **TopBorder** (keep X constant, only Y changes)
4. Move to **target hole/storage**

### Facing Up ↑
1. Move to **TopBorder** (keep X constant, only Y changes)
2. Move to **target hole/storage**

---

## How It Works

### Flow:

1. **Player taps arrow** → `GamePlay.Go()` is called
2. **Arrow is removed** → `MapManager.RemoveArrow()`
3. **Coordinator determines target** → `RegisterRemovedSnakeAndGetTarget()`
   - Checks for matching hole (reserves it if found)
   - Returns hole transform OR storage slot transform
4. **Border movement** → `Arrow.MoveToHoleViaBorders()`
   - Builds path via `BorderPathBuilder.BuildPath()`
   - Moves sequentially through waypoints using DOTween
   - Maintains same speed/easing as original movement
5. **Arrival callback** → `ArrowGoForwardCallback()`
   - Coordinator processes arrow (enters hole or stores)

### Key Features:

- **Preserves existing logic**: Tapping, selection, collisions unchanged
- **Same movement style**: Uses existing speed and easing
- **Sequential movement**: Moves through waypoints one at a time
- **Null-safe**: Handles missing borders gracefully
- **Fallback**: Uses old movement if borders not set up

---

## Integration with Existing System

### Modified Files:

1. **Arrow.cs**
   - Added `MoveToHoleViaBorders()` method
   - Uses DOTween Sequence for sequential movement
   - Maintains `IsMoving` flag

2. **GamePlay.cs**
   - Modified `Go()` to use border movement
   - Gets target from coordinator
   - Falls back to old movement if borders not available

3. **SnakeHoleCoordinator.cs**
   - Added `RegisterRemovedSnakeAndGetTarget()` method
   - Returns target transform immediately (hole or storage)
   - Updated `MoveStoredSnakeToHole()` to use borders

### Unchanged:

- ✅ Tapping/selection logic
- ✅ Collision detection
- ✅ Removal decisions
- ✅ Error handling (GoForwardError)
- ✅ Arrow state management

---

## Testing Checklist

- [ ] Border waypoints created and positioned
- [ ] BorderWaypoints component assigned in scene
- [ ] Coordinator has BorderWaypoints reference
- [ ] Arrows facing Right move via borders correctly
- [ ] Arrows facing Left move via borders correctly
- [ ] Arrows facing Down move via borders correctly
- [ ] Arrows facing Up move via borders correctly
- [ ] Movement speed matches original
- [ ] Arrows reach holes correctly
- [ ] Arrows reach storage correctly
- [ ] Stored snakes use borders when moving to holes
- [ ] Fallback works if borders not set up

---

## Troubleshooting

### Issue: "BorderWaypoints is null!"
**Solution**: 
- Create BorderWaypoints GameObject
- Add BorderWaypoints.cs component
- Assign border transforms in Inspector
- Assign to Coordinator's Border Waypoints field

### Issue: Arrows not using borders
**Solution**:
- Check BorderWaypoints is assigned to Coordinator
- Verify border transforms are positioned correctly
- Check Console for warnings

### Issue: Arrows moving incorrectly
**Solution**:
- Verify arrow's `GoDirection` is set correctly
- Check border positions are logical (Left < Right, Bottom < Top)
- Ensure target position (hole/storage) is accessible

### Issue: Movement too fast/slow
**Solution**:
- Border movement uses same speed as original (`_moveSpeed`)
- Adjust speed in Arrow prefab or MapManager
- Border movement calculates duration based on distance

---

## Customization

### Adjust Border Positions:
- Move border transforms in scene
- System uses world positions
- No code changes needed

### Change Path Logic:
- Modify `BorderPathBuilder.cs` methods
- Each direction has its own path builder method
- Add/remove waypoints as needed

### Animation Timing:
- Border movement uses DOTween with existing easing
- Speed is distance-based (same as original)
- Modify `_moveSpeed` in Arrow to change overall speed

---

## Example Scene Hierarchy

```
Game Scene
├── BorderWaypoints (BorderWaypoints.cs)
│   ├── LeftBorder (Transform)
│   ├── RightBorder (Transform)
│   ├── TopBorder (Transform)
│   └── BottomBorder (Transform)
├── SnakeHoleCoordinator (SnakeHoleCoordinator.cs)
│   └── Border Waypoints: BorderWaypoints
└── GamePlay (GamePlay.cs)
    └── (auto-finds BorderWaypoints)
```

---

## Notes

- Border waypoints should be positioned outside the main play area
- TopBorder should be near where holes are located
- The system automatically chooses LeftBorder or RightBorder for Down-facing arrows based on target proximity
- All movement maintains the arrow's rotation (unchanged)
- The system is resilient: if borders are missing, it falls back to old movement

---

**Last Updated**: Border waypoint system implementation complete.


