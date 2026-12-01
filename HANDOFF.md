# Handoff — Session 2026-12-01 (Session 15)

## What Varun asked for
Session 14: an independent reviewer graded REPORT.md 15/20. Varun: **"All the fixes"**, and every fix must reflect in **all** documents (report, README, team guide, deck, video script, presentation guide, abstract). Session 15 ("continue") finished that list.

## Done (NOT committed yet)
**REPORT.md** (+ PDF rebuilt, 25 pages, `python Docs/src/build_report_pdf.py`):
- Header/Route A pinned to **Unity 6000.5.8f1**; repo no longer "private".
- §1.1: one POLYGON Starter Pack row (Asset Store + Synty Store links, what it's used for); Quaternius via Poly Pizza link + exact 13 model names (folder has 19 FBX); licence note reworded (included so it opens directly; publishers' licences; don't redistribute).
- Route B rewritten: Step 1 (version, screenshots), Step 2 (import three packs; convert ONLY Simple Town Lite with `Edit → Rendering → Materials → Convert Selected Built-In Materials to Current SRP`; models' .meta already Generic), Step 3 (controller line removed), Step 4 (manual sub-steps a–f for XR Origin, XR Interaction Manager, managers, StreetBuilder/WaypointManager, UI host, PocketZone tag — tag is unused by code), Step 5 (layout table with sizes + source pack, NavMeshSurface/agent settings, bake by hand), Step 7 (singleton claim fixed), Step 8 (Build Profiles scene list moved here).
- §5.1 GameManager row, §6.1 text + diagram: GameManager.**Start** creates ReflectionUI/OllamaClient, re-creates 5 managers; NOT DetectionManager/NPCSpawner/WorldPocketUI/UI.
- §6.4 awareness formula corrected (code has ×3: `awareness += detectionAmount * 3f`), "warned → ≥0.6" strangeness rule added, `Strangeness()` excerpt + explanation, suspicion_warning.png. §6.5 `IsBehindNPC` excerpt and C/D excerpt (CurrentCDRatio + ApplyWithdrawResistance + GetVulnerabilityModifier). On desktop the C/D lengthens the auto-reach and needs more mouse travel on withdraw; in VR the hand lags. §6.6 eavesdrop.png.
- Appendix A: log excerpt from `session_20261201_090048.jsonl` (Reid steal, 14–15 units/s, no detection), notes "heard during reach ≠ listened first" and grip −1 on desktop.
- `Docs/src/build_report.py`: `pre` now wraps (long JSON lines were cut off).

**8 new screenshots** in `Docs/images/`: setup_packages, setup_input_handling, setup_always_included, setup_hierarchy (test scene "Rebuild", hierarchy + XR Origin inspector), setup_npcspawner, setup_navmesh (street-level NavMesh triangles drawn over a top-down render), setup_build_profiles, setup_console (75/75 + 3/3, 0 warnings/errors).
- **Method that works:** `GUIView.GrabPixels` via reflection renders any editor window into a texture even when Unity is in the background. Helper: `.ai-game-dev/snippets/Grab.cs` (git-ignored) → `DocGrab.Window(window, path)`, use with csharp-exec `include: ["Grab.cs"]`. Floating windows DO appear on Varun's screen (he closed some by accident) — warn him first, close each after capture. IMGUI pages scroll via SettingsWindow `m_PosRight`; UI Toolkit pages via `ScrollView "MainScrollView"` + `Foldout.value`. capwin.ps1/PrintWindow gives stale frames when Unity is in the background.
- Temp scene `Assets/_RebuildTest` deleted; SampleScene open and clean.

**Propagated:** README (version, public repo, one POLYGON row, Poly Pizza, licence text, build steps), Team Guide html + PDF re-rendered (cover edit "Member 1" copied in from Varun's PDF edit, version, public, singleton ×2, layout numbers + NavMesh settings, LoadPrefabs pack sources, awareness ×3, warned row, licence, Setup Scene sentence), deck v23 (speed 12→15, closing credit + version, notes: awareness ×3, GameManager claim, city layout/obstacles), video script (version, import scene rewritten, PolygonGeneric/controller copies removed, Build Profiles after Play, credits), presentation guide ("Can I run it myself?"), abstract (version), layout_schematic (version), STORYBOARD.

## Independent consistency audit (done, all fixed)
A reviewer agent cross-checked all docs against each other and the code. Fixed: Team Guide stall rate (8/s awareness, 4/s detection, not 15), Retired Teacher v = 0.9 (C/D 0.70, ≈44 units), SceneSetup 177 lines (Member 4 total 2,482), dialogue bank = 388 lines + 13 vulnerability cues, §5 reference; REPORT §8 delayed notice +5; REPORT §10 table aligned with the guide (all scripts assigned); abstract "AI-generated personalities" → hand-written personas; deck notes (gaze region method, Build Street takes seconds).
**NPCLod:** it only toggles the model's Animator (unused, no controller), never the walk. Varun: "I want them to always be walking" → no code change; report §6.3, Team Guide and the people slide now say the walk always runs and NPCLod has no effect on it.
**layout_schematic.md:** rewritten per Varun: built for VR, but KBM for now (current KBM table + target VR booth).
Committed and pushed with the 8 setup screenshots.
## Still open for Varun
- Team names DONE everywhere (report, PDF cover, README, Team Guide, deck, presentation guide, abstract authors): M1 Varun Ventrapragada (pickpocket, lead), M2 CJ Pranav (perception/police), M3 Parthiv Cheeti (dialogue), M4 Gowtham Killi (city/crowd), M5 Vineela (logging), M6 G Sai Siddharth (UI/reflection). No course name (Varun: not needed). YouTube link: Varun will send it; add to README line 7, REPORT header, VIDEO in build_report_pdf.py, then rebuild the PDF. Abstract still needs a contact e-mail + affiliation.
- Rotate the MCP bearer token (in old git history; repo is public). Urgent.
- OK to move the unused `Assets/Animations/Quaternius_Controller.controller` + `Assets/Shaders/NPCBodyParts.shader` to `../PickpoketVR_cleanup_backup`?
- The shipped SampleScene has an inactive `PersonaLineup` dev object and the URP `Global Volume` (not made by Setup Scene). Ask before deleting PersonaLineup.
- Ollama work only after the deliverables, and only after asking.
