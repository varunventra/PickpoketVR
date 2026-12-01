# Handoff — Session 2026-12-01 (Session 13)

## State right now
Deliverables pass against the course brief is done and **pushed (0ae6286)**. Only `Docs/PickpoketVR_Team_Guide.pdf` is left modified: someone edited it outside this session (Varun's name removed from the cover). Ask Varun if it should be committed; if yes, update `Docs/src/team_guide.html` to match. Ollama work comes next, after asking.

## Done this session
- **GitHub cleanup** (609d0ef): 155 junk files removed from the repo, kept locally in `../PickpoketVR_cleanup_backup`. Play-tested afterwards: no effect on the game.
- **REPORT.md restructured to the brief**: §1 third-party assets first (links); §2 goal → four layers → six phases; §3 build diary; §4 Route A (open) / Route B (rebuild from an empty project, Steps 1–9 with "You should see"); §5 script → GameObject (editor / runtime / static); §6–10. PDF: `Submission/PickpoketVR_Project_Report.pdf` (cover, clickable contents, page numbers), built by `python Docs/src/build_report_pdf.py`. Team names, course and video link are set at the top of that script.
- **SceneSetup fixed** so Route B really works. Before, it threw on stale TMP code and had no GameOverUI/retry. It now builds the same scene as SampleScene: CharacterController, SimpleVRSimulator, PlayerBody, TrackedPoseDrivers, XR Interaction Manager, all managers, WaypointManager, self-building UI hosts, filled NPC model registry. The blocking dialog was replaced by a Console line. **Verified:** new empty scene → Setup Scene → Build Street (seconds) → Play gives 75 + 3 NPCs, steal ($120), game over, reflection, retry, 0 exceptions. Test scene deleted.
- **Video script** rewritten as a scene-by-scene SCREEN / DO / SAY shooting script: half 1 rebuilds the project (0:00–7:00), half 2 is the demo (7:00–11:45).
- **Presentation**: Slides artifact https://claude.ai/artifact/HyGvWrNnwRDgKwMBQ7Axg2 (21 slides, speaker notes, private). `Submission/presentation_guide.md`: slides + live demo, not the report; order, timing for 15/20-min slots, rehearsal, demo plan, Q&A, checklist.

## Open items
- Fill the `[Member N]` / `[Course name]` placeholders in the deck, report §10 and Team Guide. Add the YouTube link to the top of REPORT.md and README.md once uploaded.
- `Assets/Shaders/NPCBodyParts.shader` is unused (not in any scene, material or script): offer to move it to the backup.
- Rotate the MCP bearer token (still in old git history). Repo must stay private.
- Ask the instructor for the presentation slot length.

---

# Previous: Session 12


## State right now
Varun's task chain: (1) doc audit + play-test → (2) clean up the project folder → (3) deliverables + git push. **All three done; pushed as d304d6a.** The moved junk files were deliberately left in the repo (their deletions are unstaged locally, by Varun's choice). `.mcp.json`, `.claude/settings.local.json` and `.claude/projects/` are now git-ignored. Ollama work is next.

## Done this session
- **Cleanup** (moved, not deleted, to `C:\Users\varun\OneDrive\Desktop\PickpoketVR_cleanup_backup\`): Screenshots/ (131 dev shots), _Recovery, TutorialInfo, Readme.asset, _npcs.png, args.json, Assets/Prefabs, Assets/Materials, dead scripts (NPCPrefabBuilder, AddPeekUI, FixColliders, NPCAnimationBuilder, NPCAnimator, CopBob, NPCVisualSetup, NPCAnimatorDriver, NPCIdlePose), old Animations (NPC_Controller, NPC_Idle, NPC_Walk). Verified unreferenced; compiles; 0 missing scripts. `.gitignore` += `*.slnx`, `Screenshots/`.
- **Cop lurking fix** (found while taking screenshots): standing still to *listen* near someone counted as "lurking", and a suspicious-person tip gave the same +30 head start as a theft report. Now lurking-while-still = within 1.8 m behind someone **and facing their back** (`CopAI.lurkStillRange`); only theft reports give the found-at-scene +30. Verified: listening in front → not lurking; 1.2 m behind with a cop watching at 6 m → suspicious 1.4 s, chase 2.8 s.
- **Screenshots** in `Docs/images/`: plaza_crowd, city_topdown, city_pocket_prompt, withdraw_gauge, suspicion_warning, eavesdrop (Gladys: cash + landlord line), reflection (2 steals, fixed labels).
- **Deliverables written:** REPORT.md (full rewrite), README.md (rewrite), `Docs/PickpoketVR_Team_Guide.pdf` (25 pages: work split ordered by complexity, whole-project technical section incl. a one-steal trace, per-member deep dives with demo + Q&A, presentation plan; source `Docs/src/team_guide.html`, rendered with headless Edge), `Submission/demo_video_script.md` (10-min course cut + 90 s IEEE cut, shot list), abstract corrected (fabricated "6 participants" playtest removed, numbers fixed, TODO for author names), STORYBOARD, CLAUDE.md notes.

## Open items / decisions for Varun
- Repo must stay **private** (Synty/Asset Store packs are committed). The MCP bearer token is still in old git history: rotate it.
- **Botched pull-out keeps the item**: the item is taken and scored at the grab; a failed withdrawal leaves it with the player (victim reacts immediately). Documented as a design note; change only if Varun wants.
- POLYGON Generic isn't in the Asset Store account, so its source is unconfirmed (REPORT links the Synty Store).
- Team names: placeholders "Member 2–6" in the Team Guide and REPORT.
- Next after push: Ollama (install via winget after asking, llama3.2:3b, warm-up/keep_alive/num_predict, longer timeout, measure latency/FPS).

---

# Previous: Session 2026-12-01 (Session 11, continued)

## What Was Done This Session
Varun asked for: an audit against the project doc → fix the 5 broken items → then fix **every** remaining doc mismatch + research-logging gap "in one go, no mistakes, keep checking". **No headset: keyboard + mouse is the primary platform; OpenXR stays OFF in builds.** Full details per feature are in REPORT.md → Step 6.4.

### Broken items (fixed + verified earlier this session)
Standalone builds now spawn NPCs (model registry), particle shader no longer null in builds, UI fill bars work (`UISprites`), cops fixed, desktop/VR code paths unified (`VRMode`), both hands can't steal at once.

### Doc mismatches (all implemented + play-tested)
| Feature | Decision (Varun) | Verified result |
|---|---|---|
| Loot hints | Indirect | 0 mismatches over ~5k lines / 2k convos; live "Pocket's thick today…" from an NPC carrying cash |
| Reflection screen | Lines actually heard, everything carried, honest "listened first", don't cover retry | Screenshot `Screenshots/reflection.png`; heard = ≤4.5 m + bubble on screen (20 m control = not heard); lines heard during the reach don't count as "listened first" |
| Vulnerability resistance | Noticeable (~30%) | reach C/D 0.582 → 0.447, tremor at zero detection 0.07 cm → 0.62 cm, hand scale 0.85 → 0.80 |
| Desktop withdraw | Mouse pull-back + speed gauge | 15 & 30 units/s clean; 45 → +22 det; 60 → +37; 120 yank → caught. Stall → victim notices → caught after ~5.8 s. Screenshots `withdraw_gauge.png`, `withdraw_gauge2.png` |
| Outrun cops | Add sprint | walk 3.0 / sprint 5.5 m/s (cops 4); outran a chasing cop in 6.3 s; Shift while standing still = not sprinting |
| Cop memory | ~3 min | lost cop recognises you in 2.15 s ("YOU again!"); a stranger cop only reaches 12 suspicion in 1.5 s |
| Running draws attention | — | pedestrian 3 m away, *behind*: 1.1 s of running → awareness 9 (walking: 0); patrolling cop 10 m behind hears running → Investigating |
| Pedestrian reaction | warn 6 m, back away | warned 5 neighbours, backed off 3 m → 7.4 m, tipped off a cop 7 m away → Investigating. Screenshot `warn.png` |
| Names | unique + `npc_id` | 75/75 unique names, ids NPC_00…, cops Officer Reyes/Brooks/Novak (COP_0..2) |
| Personas | student + parent-with-child | **Ignored per Varun** |

### Research logging (verified in session logs)
`npc_id` on every NPC reference (0 lines missing it), `npc_roster`, real `gaze` events (SphereCast target + dwell), `target_skipped` (≥0.5 s prompt, `already_robbed`), `withdraw_complete` (avg + peak hand speed, same units), `grab_timing.item_weight` (old mislabelled `withdraw_speed` fixed), `cop_state`, `cop_alert.reason` (theft / suspicious_person).

### Bugs found & fixed while testing
- Lingering in a pocket was free (victim awareness decayed as fast as it built) → no decay while a hand is in the pocket; linger 15/s.
- A slightly-quick pull cost more than a hard yank → jolt now scales with the jerk's peak.
- NPCs could carry duplicates ("Car Keys, Car Keys").
- Steal notification covered the withdraw panel; withdraw-panel text was tiny at 1440p.
- Duplicate top-left "$0" ScoreText disabled in the scene.

### Second doc audit (Varun: "go through everything in the doc, make sure every feature is covered, then play the game")
Task order Varun set: **(1) audit + play-test → (2) clean up project folder → (3) deliverables + git push**, one at a time, report between each. Task 1 done (this section); Ollama work deferred until after.

| Doc item | Result |
|---|---|
| Suspicion from *strange* behaviour, not presence | Was broken: just walking through the crowd got you caught in ~40–70 s (cops treated passing behind anyone as lurking). Now presence caps awareness/cop suspicion at 30; lurking (prompt ≥ 1.5 s), hovering, watching, hand-in-pocket escalate. 70 s innocent walk → detection 0. Side witness: 9 → 15 → 29. |
| Personal space / distracted marks | 1.4 m for > 2.5 s (player still) → +10/s; phone / zoned-out NPCs ×0.4 (18 vs 4) |
| Steal and drift | Drifted 30 m: "Hold on — my wallet is gone. Did I drop it?" +3 det. Stayed 3 m behind: "Thief! Right there — that one took my watch!" +20, cop → Investigating. Receipt-only theft: never noticed. |
| Cops | 150° vision, memory 300 s, patrol main roads (200/200 points on navmesh), announce next patrol spot (verified matches real destination), pedestrian cop-talk uses real cop positions |
| Item feel | Wallet weight 0.48–0.93 by value, phone 0.25, keys stutter 6.4 mm |
| Logging | ms timestamps, gaze face/torso/pocket/legs (verified at 1.65/1.0/0.3 m aim), speed_sd, grip, summary: failedAttempts, caught, vulnerabilityWeightedValue, vulnerableTargetSteals, eavesdropSeconds, stealingSeconds |
| Bugs fixed | `IsAnyHandActive` reset every frame by idle 2nd hand (stealingSeconds was 0); reflection "Wallet ($149) ($149)" and "$0" junk labels |

Full play-through screenshots: `Screenshots/play_*.png` (listen → prompt → in pocket → withdraw gauge → stolen → reflection). Standalone build rebuilt (0 errors, 75 + 3 spawn, no exceptions).

**Intentionally different from the doc:** 75 NPCs (doc 50, Varun chose 75); student + parent-with-child personas ignored (Varun); no bookstore asset; Ollama streaming deferred (Ollama not installed). **Open question for Varun:** pocket zone — doc says > 80° from the NPC's line of sight; ours needs > 130° (within ±50° of directly behind).

## Current Technical State
- Compiles clean; no runtime errors in any play-test this session (the only console errors are from old test snippets / stale compile messages).
- Scene saved (`SampleScene`, not dirty). Standalone build: `scratchpad/Build/PickpoketVR.exe` (see final build line in the report back to Varun).
- `Player/TestHooks.cs` — static input overrides used by MCP play-tests (move, sprint, mouse-Y rate). Inert unless set; reset on scene load.
- Testing recipe (MCP): `Application.runInBackground = true`; freeze a target via NavMeshAgent `speed=0, angularSpeed=0`; restart via `GameOverUI.OnRetry` (reflection); call `PickpocketHand.BeginReaching/GrabItem` by reflection; drive the withdraw with `TestHooks.MouseYPerSecond`; screenshots via `ScreenCapture.CaptureScreenshot("Screenshots/x.png")`.

## Known Issues / Not Yet Done
1. **NPC idle animation** — still no breathing/sway when standing.
2. **"Drugs" item icon** is a blank white square (ItemIconGenerator has no case for it).
3. VR path untested on real hardware (no headset).
4. Demo video, slides, final commit/push.
5. Ollama: not installed — plan: install, `llama3.2:3b`, warm-up + keep_alive + num_predict, measure latency/FPS.

## Decisions Made
- KBM primary; OpenXR off until a headset is available.
- Sprint 5.5 m/s; pedestrians hear it within 8 m, cops within 12 m.
- Cop memory 300 s (doc: five minutes); recognition ×4 suspicion rate.
- Full-suspicion pedestrians warn within 6 m, tip cops within 10 m, 30 s cooldown.
- "Listened first" = heard (≤4.5 m, bubble on screen) before the hand went in.
- A hard yank (≈3× the safe speed) gets you caught outright.

## What's Next (wait for Varun's direction)
1. Varun answers the pocket-zone angle question; go-ahead for Task 2 (folder cleanup — list candidates, confirm before deleting).
2. Task 3: deliverables + commit/push (confirm). Flag: `Submission/pickpoketvr_abstract.tex` playtest claims (6 participants…) need confirming or removing; REPORT §5 team rows TBD; video not recorded.
3. Then Ollama.
