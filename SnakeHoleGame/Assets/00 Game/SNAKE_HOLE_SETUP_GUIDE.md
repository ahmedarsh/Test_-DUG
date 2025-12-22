# Snake Hole System - Complete Setup Guide

## Overview

The Snake Hole system adds an upper gameplay layer where removed snakes/arrows attempt to enter matching colored holes. If no matching hole exists, snakes go into storage. The system includes priority rules, column shifting, and storage management.

---

## System Architecture

### Core Components

1. **Hole.cs** - Individual hole that accepts snakes
2. **HolesManager.cs** - Manages 3 columns of holes
3. **StorageSlot.cs** - Single storage slot UI/logic
4. **StorageManager.cs** - Manages 5 storage slots (3 open + 2 locked)
5. **SnakeHoleCoordinator.cs** - Main orchestrator that coordinates everything

---

## Step-by-Step Setup

### 1. Create Hole Prefab

**Purpose**: Visual representation of a hole that accepts snakes

**Steps**:
1. Create a new GameObject in your scene (e.g., "Hole")
2. Add the `Hole.cs` component
3. Add visual representation:
   - Add a SpriteRenderer, MeshRenderer, or 3D model
   - Position it where holes should appear
4. Configure in Inspector:
   - **Enter Animation Duration**: `0.5` (seconds)
   - **Enter Scale Amount**: `1.2` (scale multiplier during animation)
   - **Enter Rotation Amount**: `360` (degrees to rotate)
5. Save as Prefab: `Assets/00 Game/Prefabs/Hole.prefab`

**Note**: The hole's visual should represent its color (you'll set ColorId per instance)

---

### 2. Create Storage Slot Prefab

**Purpose**: Visual representation of a storage slot

**Steps**:
1. Create a new GameObject (e.g., "StorageSlot")
2. Add the `StorageSlot.cs` component
3. Create child GameObjects:
   - **Locked Indicator**: GameObject that shows when slot is locked (e.g., lock icon)
   - **Occupied Indicator**: GameObject that shows when slot has a snake (e.g., snake icon)
   - **Snake Container**: Empty Transform where stored snakes will be placed
4. Configure in Inspector:
   - Assign `_lockedIndicator` to the locked indicator GameObject
   - Assign `_occupiedIndicator` to the occupied indicator GameObject
   - Assign `_snakeContainer` to the snake container Transform
5. Save as Prefab: `Assets/00 Game/Prefabs/StorageSlot.prefab`

---

### 3. Setup HolesManager

**Purpose**: Manages 3 columns of holes, handles top-row availability and column shifting

**Steps**:
1. Create an empty GameObject in your scene: "HolesManager"
2. Add the `HolesManager.cs` component
3. Create a parent GameObject for holes: "HolesParent" (child of HolesManager)
4. Configure in Inspector:
   - **Hole Prefab**: Assign the `Hole.prefab` created in step 1
   - **Holes Parent**: Assign the "HolesParent" Transform
   - **Hole Configs**: Add entries for each hole you want to create

**Hole Config Setup**:
For each hole, add a config entry:
- **ColorId**: The color ID this hole accepts (must match Arrow.ColorId)
- **ColumnIndex**: `0`, `1`, or `2` (which column)
- **RowIndex**: `0` for top row, `1` for second row, etc.
- **Position**: Local position relative to HolesParent (e.g., `(0, 0, 0)` for column 0, row 0)

**Example Configuration**:
```
Column 0 (Left):
  - Row 0: ColorId=1, Position=(0, 2, 0)
  - Row 1: ColorId=2, Position=(0, 1, 0)
  - Row 2: ColorId=1, Position=(0, 0, 0)

Column 1 (Middle):
  - Row 0: ColorId=2, Position=(1, 2, 0)
  - Row 1: ColorId=3, Position=(1, 1, 0)

Column 2 (Right):
  - Row 0: ColorId=3, Position=(2, 2, 0)
```

**Important**: Only top-row holes (RowIndex=0) are available for entry initially. When a hole is consumed, the column shifts up.

---

### 4. Setup StorageManager

**Purpose**: Manages 5 storage slots (3 open by default, 2 locked)

**Steps**:
1. Create an empty GameObject: "StorageManager"
2. Add the `StorageManager.cs` component
3. Create a parent GameObject: "SlotsParent" (child of StorageManager)
4. Configure in Inspector:
   - **Slot Prefab**: Assign the `StorageSlot.prefab` created in step 2
   - **Slots Parent**: Assign the "SlotsParent" Transform
   - **Total Slots**: `5` (default)
   - **Open Slots By Default**: `3` (first 3 slots open, last 2 locked)

**Note**: The manager will automatically instantiate 5 slots at runtime. Slots 0-2 will be open, slots 3-4 will be locked.

---

### 5. Setup SnakeHoleCoordinator

**Purpose**: Main orchestrator that coordinates snake entry into holes and storage

**Steps**:
1. Create an empty GameObject: "SnakeHoleCoordinator"
2. Add the `SnakeHoleCoordinator.cs` component
3. Configure in Inspector:
   - **Holes Manager**: Assign the HolesManager GameObject
   - **Storage Manager**: Assign the StorageManager GameObject

**Note**: If references are not assigned, the coordinator will try to find them using `FindObjectOfType` in `Awake()`, but it's better to assign them explicitly.

---

### 6. Update GameManager

**Purpose**: Integrate coordinator into win condition

**Steps**:
1. Open `GameManager.cs` in the scene
2. In Inspector, find the **Coordinator** field (newly added)
3. Assign the `SnakeHoleCoordinator` GameObject

**Note**: The win condition now checks:
- All arrows removed from map (`Arrows.Count == 0`)
- Coordinator has no pending snakes (`IsAllResolved == true`)
- Storage is empty

---

### 7. Color ID System

**Purpose**: Match snakes to holes by color

**How It Works**:
- Each `Arrow` has a `ColorId` property (int)
- Each `Hole` has a `ColorId` property (int)
- Snakes can only enter holes with matching `ColorId`

**Setting ColorId on Arrows**:

Option 1: In Level Data (Recommended)
- Modify your level data structure to include ColorId per arrow
- Update `MapManager._CreateArrows()` to set ColorId when creating arrows:
  ```csharp
  arrow.SetData(id, nodes, outLength+5+nodes.Length, colorId);
  ```

Option 2: Runtime Assignment
- After creating arrows, call:
  ```csharp
  arrow.SetColorId(colorId);
  ```

**ColorId Values**:
- Use integers: `0`, `1`, `2`, `3`, etc.
- Each unique number represents a different color
- Ensure holes and arrows use the same ColorId values

**Example**:
- Red snakes: `ColorId = 1`
- Blue snakes: `ColorId = 2`
- Green snakes: `ColorId = 3`

---

## Scene Hierarchy Example

```
Game Scene
├── GameManager (GameManager.cs)
│   └── Coordinator: SnakeHoleCoordinator
├── MapManager (MapManager.cs)
├── GamePlay (GamePlay.cs)
├── HolesManager (HolesManager.cs)
│   ├── HolesParent (Transform)
│   │   ├── Hole_Col0_Row0 (Hole.cs, ColorId=1)
│   │   ├── Hole_Col0_Row1 (Hole.cs, ColorId=2)
│   │   ├── Hole_Col1_Row0 (Hole.cs, ColorId=2)
│   │   └── ...
│   └── Hole Prefab: [Hole.prefab]
├── StorageManager (StorageManager.cs)
│   ├── SlotsParent (Transform)
│   │   ├── Slot_0 (StorageSlot.cs, auto-created)
│   │   ├── Slot_1 (StorageSlot.cs, auto-created)
│   │   ├── Slot_2 (StorageSlot.cs, auto-created)
│   │   ├── Slot_3 (StorageSlot.cs, auto-created, locked)
│   │   └── Slot_4 (StorageSlot.cs, auto-created, locked)
│   └── Slot Prefab: [StorageSlot.prefab]
└── SnakeHoleCoordinator (SnakeHoleCoordinator.cs)
    ├── Holes Manager: HolesManager
    └── Storage Manager: StorageManager
```

---

## Event System Integration

The system uses `EventManager.GamePlay` events. Make sure your UI listens to these:

### Available Events:

1. **OnStorageChanged** `(int occupied, int openSlots, int totalSlots)`
   - Fired when storage state changes
   - Use to update UI showing storage status

2. **OnStorageUnlockSuggested** `()`
   - Fired when storage is full but locked slots remain
   - Use to show "Unlock Storage" button/popup

3. **OnSnakeEnteredHole** `(int colorId)`
   - Fired when a snake successfully enters a hole
   - Use for visual feedback/particles

4. **OnSnakeStored** `(int colorId, int slotIndex)`
   - Fired when a snake is stored
   - Use to update storage UI

5. **OnUpperFailNoSpace** `()`
   - Fired when storage is completely full (all open slots + no locked slots)
   - Use to trigger game over flow

### Example Event Subscription:

```csharp
private void OnEnable()
{
    EventManager.GamePlay.OnStorageChanged += HandleStorageChanged;
    EventManager.GamePlay.OnUpperFailNoSpace += HandleGameOver;
}

private void OnDisable()
{
    EventManager.GamePlay.OnStorageChanged -= HandleStorageChanged;
    EventManager.GamePlay.OnUpperFailNoSpace -= HandleGameOver;
}

private void HandleStorageChanged(int occupied, int openSlots, int totalSlots)
{
    // Update UI
    Debug.Log($"Storage: {occupied}/{openSlots} slots occupied");
}
```

---

## Storage Unlock System

**Purpose**: Unlock locked slots via rewarded ads

**Implementation**:

1. Listen to `OnStorageUnlockSuggested` event
2. Show UI button: "Unlock Storage Slot"
3. When user watches ad, call:
   ```csharp
   StorageManager storageManager = FindObjectOfType<StorageManager>();
   storageManager.UnlockNextLockedSlot();
   ```

**Note**: The unlock system is ready, but ad SDK integration is not included. You'll need to integrate your ad provider (e.g., Unity Ads, AdMob) separately.

---

## Testing Checklist

### Basic Functionality:
- [ ] Holes are created correctly in 3 columns
- [ ] Top-row holes are accessible
- [ ] Snakes with matching ColorId enter holes
- [ ] Column shifts when hole is consumed
- [ ] Storage slots are created (5 total, 3 open, 2 locked)

### Storage System:
- [ ] Snakes without matching holes go to storage
- [ ] Storage fills correctly (first 3 slots)
- [ ] Locked slots show locked indicator
- [ ] Occupied slots show occupied indicator
- [ ] Storage events fire correctly

### Priority System:
- [ ] Stored snakes enter matching holes before new snakes
- [ ] FIFO queue works correctly
- [ ] Multiple snakes of same color handled correctly

### Failure Cases:
- [ ] Game over triggers when storage is full
- [ ] Unlock suggestion shows when locked slots remain
- [ ] Win condition works (all snakes resolved)

### Visual/Animation:
- [ ] Hole entry animation plays
- [ ] Column shift animation works
- [ ] Storage indicators update correctly

---

## Common Issues & Solutions

### Issue: "Hole prefab is not assigned!"
**Solution**: Assign the Hole prefab in HolesManager Inspector

### Issue: "StorageSlot prefab is not assigned!"
**Solution**: Assign the StorageSlot prefab in StorageManager Inspector

### Issue: Snakes don't enter holes
**Solution**: 
- Check that Arrow.ColorId matches Hole.ColorId
- Verify HolesManager has holes configured
- Check that coordinator references are assigned

### Issue: Storage not working
**Solution**:
- Verify StorageManager has slot prefab assigned
- Check that slots are being created (check SlotsParent in hierarchy)
- Ensure Arrow has ColorId set

### Issue: Win condition not triggering
**Solution**:
- Check GameManager has coordinator assigned
- Verify `IsAllResolved` returns true
- Check that all arrows are removed and storage is empty

### Issue: Events not firing
**Solution**:
- Ensure EventManager auto-generation has run
- Check that temporary event methods exist in GamePlayEvents.cs
- Verify event subscriptions are set up correctly

---

## Performance Considerations

1. **Hole Creation**: Holes are created at runtime from config. For many holes, consider object pooling.

2. **Column Shifting**: Column shift uses simple position updates. For smoother animation, consider DOTween.

3. **Queue Processing**: Queue processes one snake at a time to maintain determinism. This is intentional.

4. **Storage Lookup**: Storage uses Dictionary for O(1) lookups. Should scale well.

---

## Customization

### Animation Timing:
- Adjust `_enterAnimationDuration` in Hole.cs
- Adjust `_enterScaleAmount` and `_enterRotationAmount` for different effects

### Storage Configuration:
- Change `_totalSlots` and `_openSlotsByDefault` in StorageManager
- Modify slot layout by positioning StorageSlot prefabs manually

### Column Count:
- Currently hardcoded to 3 columns in HolesManager
- To change, modify `ColumnCount` constant and update hole configs

---

## Next Steps

1. **Integrate ColorId into Level Data**: Update your level loading system to include ColorId per arrow
2. **Create Visual Assets**: Design hole and storage slot visuals
3. **Add UI**: Create UI panels for storage status and unlock prompts
4. **Integrate Ads**: Add rewarded ad SDK for storage unlock
5. **Polish Animations**: Enhance hole entry and column shift animations
6. **Add Sound Effects**: Add audio feedback for hole entry, storage, etc.

---

## Support

If you encounter issues:
1. Check the Console for error messages
2. Verify all prefabs and references are assigned
3. Ensure ColorId values match between arrows and holes
4. Test with a simple setup first (1 hole, 1 snake)

---

**Last Updated**: Implementation complete. Ready for integration and testing.



