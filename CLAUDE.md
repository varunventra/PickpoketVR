# PickpoketVR - Claude Code Instructions

## Project
- Unity 6 (URP 17.5) VR pickpocket stealth game
- Dev log: `C:\Users\varun\OneDrive\Desktop\PickpoketVR_DevLog.md`
- Use Unity MCP tools (rql-query, rql-mutate, csharp-exec, screenshot-isolated) to inspect and modify the scene
- After editing StreetBuilder.cs, call `AssetDatabase.Refresh()` then `FindObjectOfType<StreetBuilder>().Build()` via csharp-exec, then save the scene

## Continue Task (when user says "continue")

Read the dev log at `C:\Users\varun\OneDrive\Desktop\PickpoketVR_DevLog.md` for full context, then do the following:

### 1. Enable NPC spawning
- NPCSpawner.SpawnNPCs() may be commented out — uncomment it
- Verify pedestrians (Pedestrian_0-7.prefab) and cops (Cop.prefab) spawn on NavMesh
- 25 pedestrians + 4 cops target density
- NPCs need NavMesh to walk on — StreetBuilder.BuildNavMesh() bakes it during Build()

### 2. Test pickpocket mechanic in play mode
- Walk behind NPC with WASD + mouse (SimpleVRSimulator)
- Verify proximity detection (3m range, behind NPC >80° from forward)
- Test full flow: Prompted → Reaching → InPocket → Withdrawing
- G key to confirm/grab, slow withdrawal = success

### 3. Test detection + game over
- Detection bar: white → yellow → red
- Cops detect player near pedestrians (3x suspicion)
- Red = game over screen, R to retry

### 4. Test player body
- PlayerBody.cs should show visible body when looking down
- Camera near clip 0.2 to prevent torso clipping

## Key Technical Notes
- LowpolyStreetPack props are Z-up: use `SpawnPropZUp()` with `Euler(-90, yRot, 0)`
- Synty/SimpleTownLite props are Y-up: use `SpawnProp()` with `Euler(0, yRot, 0)`
- Wall prefab mesh center offset: (-1.25, 0.75, 0) — pivot is NOT centered
- Barricade rotation: `isZWall ? 90f : 0f` (barrier face perpendicular to road)
- StreetBuilder.Build() is editor-only (menu: PickpoketVR > Build Street) — scene is pre-built and saved
- `BuildStreetMenu.cs` editor script provides the menu command
- XR Origin spawn: (6, 0, 6) — beside fountain
- City: 51 buildings (16 shops + 35 bg), row-packed, 0 overlaps
- PackRow() measures actual prefab bounds for tight side-by-side placement
- RemoveOverlappingBuildings() runs post-placement as safety net
