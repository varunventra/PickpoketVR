# PickpoketVR - Claude Code Instructions

## Project
- Unity 6 (URP 17.5) VR pickpocket stealth game
- Dev log: `C:\Users\varun\OneDrive\Desktop\PickpoketVR_DevLog.md`
- Use Unity MCP tools (rql-query, rql-mutate, csharp-exec, screenshot-isolated) to inspect and modify the scene
- After editing StreetBuilder.cs, call `AssetDatabase.Refresh()` then `FindObjectOfType<StreetBuilder>().Build()` via csharp-exec, then save the scene

## Continue Task (when user says "continue")

1. Read `STORYBOARD.md` in this directory — it has the full checklist, current phase, and what to do next
2. Find the first unchecked `- [ ]` task and start working on it
3. After completing a task, update the checkbox to `- [x]` in STORYBOARD.md
4. Update `Current Status` section at the top (phase, last updated, last action, blocker)
5. If a phase is fully complete, move to the next phase
6. Reference the project document when needed: https://claude.ai/artifact/DtsJ9vqWteEWnAJ6NyAZTM

### Important
- Use Unity MCP tools (rql-query, rql-mutate, csharp-exec, screenshot-isolated) to test in play mode
- Don't skip ahead — complete tasks in order within each phase
- If blocked, note the blocker in STORYBOARD.md and move to the next unblocked task
- Commit after each phase completes

## Auto-Update Deliverables (DO THIS AFTER EVERY TASK)

After completing any task from the storyboard, ALWAYS update these files automatically — do NOT wait to be asked:

### 1. REPORT.md (Project Report — 20% grade)
- Update the phase status table in Section 1
- After completing a phase, add a detailed step-by-step walkthrough under `<!-- PHASE_STEPS_START -->` explaining exactly what was built and how to recreate it
- If new scripts are created, add them to the Script-to-GameObject table in Section 4 under `<!-- SCRIPT_TABLE_UPDATE -->`
- If new packages/assets are added, update Section 2
- The report must let someone recreate the project from scratch — be specific with inspector values, menu paths, and click sequences

### 2. README.md (GitHub README — 20% grade)
- Keep the project structure tree current when new folders/scripts are added
- Update the "How It Works" section when new features land
- Keep third-party assets and packages tables current

### 3. STORYBOARD.md (Internal tracker)
- Check off completed tasks `- [x]`
- Update Current Status section (phase, last updated, last action)

### 4. VIDEO_SCRIPT.md (when created)
- Update section timings and content as features complete

### Submission Info
- **Team size:** 6 members (including Varun)
- **Deliverables:** Project report, explainer YouTube video, GitHub repo with README, presentation
- **Grading:** Report 20%, Video 20%, GitHub+README 20%, Presentation 40%
- **Deadline:** At least 1 day before presentation
- **Project doc:** https://claude.ai/artifact/DtsJ9vqWteEWnAJ6NyAZTM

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
