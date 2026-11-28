# PickpoketVR — Storyboard & Checklist

> **Self-updating project tracker.** Claude reads this on every `continue` and updates checkboxes as work completes.
>
> **Project Doc:** https://claude.ai/artifact/DtsJ9vqWteEWnAJ6NyAZTM
> **GitHub:** https://github.com/varunventra/PickpoketVR
> **IEEE VR 2027 Demo Deadline:** December 7, 2026

---

## Current Status

**Phase:** 4 — Moral Dimension
**Last Updated:** 2026-11-28
**Last Action:** Phase 3 complete — NPC personalities (18 templates), dialogue bank (~200 lines), world-space dialogue UI, eavesdrop mechanic
**Blocker:** None

---

## Phase 1: Base Game (Get It Playable End-to-End)

> Everything that already has code but needs to be tested/fixed.

- [x] **1.1 Enable NPC Spawning**
  - Uncomment `SpawnNPCs()` in `NPCSpawner.cs:27`
  - Enter play mode, verify 45 pedestrians + 3 cops spawn on NavMesh
  - Verify NPCs walk around (NavMeshAgent pathfinding working)
  - Fix any spawn issues (Y position, NavMesh sampling failures)

- [x] **1.2 Fix ScoreUI Bug**
  - ScoreUI.cs was rewritten to avoid TMP/Image conflict — needs play mode verification
  - If NullRef still occurs, debug in play mode and fix
  - Verify score displays "$0" at start and updates on steal

- [x] **1.3 Test Pickpocket Flow**
  - Walk behind NPC with WASD + mouse (SimpleVRSimulator)
  - Verify proximity detection triggers (3m range, behind NPC)
  - Test full state machine: Idle → Prompted → Reaching → InPocket → Withdrawing → Cooldown
  - G key to attempt, G again to grab, slow withdrawal = success
  - Verify PocketPeekUI shows items, PickpocketTimingUI shows progress

- [x] **1.4 Test Detection & Game Over**
  - Verify detection bar (DetectionBarUI) shows and changes color
  - Test cop suspicion ramp-up (3x multiplier near pedestrians)
  - Get caught intentionally — verify GameOverUI appears
  - Press R to retry — verify scene reloads

- [x] **1.5 Test Player Body**
  - Look down — verify PlayerBody renders (olive hoodie, jeans, hands)
  - Verify camera near clip 0.2 prevents torso clipping
  - Verify hands visible at screen edges

- [x] **1.6 Bug Sweep & Polish**
  - Fix any remaining NullRefs or missing references
  - Ensure clean play → steal → game over → retry loop
  - Commit: "Phase 1 complete — base game playable"

---

## Phase 2: Pseudo-Haptic Feedback System

> See project doc sections "The Feel" and "The Gameplay" for design intent.

- [x] **2.1 C/D Ratio Controller** — `Assets/Scripts/Player/PseudoHaptics.cs`
  - Create component that sits between VR input and virtual hand position
  - During `PickpocketState.Reaching`: virtual hand moves slower than real hand (C/D < 1)
  - During `PickpocketState.Withdrawing`: gradual resistance based on item weight
  - Configurable `resistanceFactor` per state
  - For keyboard sim: apply to hand lerp speed in PickpocketHand.cs

- [x] **2.2 Hand Scale Distortion**
  - During `InPocket` state: subtly shrink hand scale (0.85x) to simulate compression
  - During `Withdrawing`: lerp back to 1.0x as hand exits
  - Smooth transitions, not jarring

- [x] **2.3 Anxiety Tremor**
  - Add procedural noise to hand position based on `DetectionManager.detectionLevel`
  - Low detection = no tremor, high detection = visible shake
  - Use Perlin noise for organic feel, not random jitter
  - Scale: 0 at 0% detection → 0.02 units amplitude at 80%+

- [x] **2.4 Weight Illusion Per Item**
  - Each `LootItem` gets a `weight` property (0.0-1.0)
  - Heavy items (wallet, phone): hand dips slightly during withdrawal
  - Light items (receipt, gum wrapper): minimal resistance
  - Apply as Y-offset during withdrawal lerp

- [x] **2.5 Integration & Tuning**
  - Hook PseudoHaptics into PickpocketHand state machine
  - Playtest: does it feel like resistance? Tune C/D ratios
  - Commit: "Phase 2 complete — pseudo-haptic feedback"

---

## Phase 3: NPC Personalities & Dialogue (Free / Local LLM)

> See project doc sections "The Characters" and "The Moral Layer" for design intent.
> **Cost constraint:** No paid API credits. Use Ollama (local) for live inference, with pre-generated dialogue bank as fallback.

- [x] **3.1 NPC Personality Data** — `Assets/Scripts/NPC/NPCPersonality.cs`
  - ScriptableObject or runtime class: name, occupation, temperament, backstory snippet, vulnerability score (0-1)
  - Pool of ~15-20 personality templates
  - Assigned randomly at spawn, stored on Pedestrian component

- [x] **3.2 Pre-Generated Dialogue Bank** — `Assets/Resources/DialogueBank.json`
  - Use free ChatGPT/Claude tier to generate ~200 dialogue lines offline
  - Organized by personality type × situation (idle chatter, phone call, arguing, worried, bragging)
  - Each line tagged with vulnerability cues it reveals
  - Fallback: game runs entirely on this bank if no local LLM available

- [x] **3.3 Ollama Integration (Optional Live Mode)** — `Assets/Scripts/LLM/OllamaClient.cs`
  - HTTP client hitting `localhost:11434` (Ollama REST API)
  - Uses small model: Llama 3.1 8B or Mistral 7B
  - System prompt with NPC personality context
  - Graceful fallback: if Ollama not running, use dialogue bank
  - Toggle in settings: Live LLM / Pre-generated

- [x] **3.4 Dialogue System** — `Assets/Scripts/LLM/NPCDialogue.cs`
  - Trigger: player lingers within earshot (~5m) for 2+ seconds
  - NPC "thinks aloud" or talks to nearby NPC — world-space UI text above head
  - Pulls from dialogue bank OR live Ollama depending on mode
  - Content reflects personality: businessman brags, student worries, elderly reminisces

- [x] **3.5 Eavesdrop Mechanic**
  - Player can hear nearby NPC dialogue when within range
  - Dialogue fades in/out based on distance
  - Overheard info reveals vulnerability cues (see Moral Layer)

- [x] **3.6 Integration & Testing**
  - Test dialogue bank mode (no Ollama needed)
  - Test Ollama mode if available on dev machine
  - Verify fallback works seamlessly
  - Commit: "Phase 3 complete — NPC dialogue system"

---

## Phase 4: Moral Dimension

> See project doc section "The Moral Layer" for design intent.

- [ ] **4.1 Vulnerability Profiles**
  - `NPCPersonality.vulnerability` float (0 = wealthy businessman, 1 = struggling elderly)
  - Visual cues: clothing quality, posture, carried items reflect vulnerability
  - Loot table weighted by vulnerability (vulnerable NPCs carry less, mostly essentials)

- [ ] **4.2 Haptic-Moral Coupling**
  - PseudoHaptics reads target's `vulnerability` score
  - Higher vulnerability = more resistance, more tremor, slower C/D ratio
  - Makes it physically harder to steal from vulnerable people
  - Subtle enough player may not consciously notice the mechanic

- [ ] **4.3 End-of-Session Reflection** — `Assets/Scripts/UI/ReflectionUI.cs`
  - Shown after game over (before retry prompt)
  - Lists: who you stole from, what they carried, their vulnerability level
  - If eavesdropping was active: snippets of what you overheard about them
  - No judgment text — just the facts. Let the player draw conclusions

- [ ] **4.4 Moral Scoring (Internal)**
  - Track: targets chosen, vulnerability of targets, items stolen, eavesdrop-before-steal rate
  - Not shown to player during gameplay — research data only
  - Logged to behavioral data system (Phase 5)

---

## Phase 5: Behavioral Data Logging

> See project doc section "The Research Layer" for design intent.

- [ ] **5.1 Event Logger** — `Assets/Scripts/Research/EventLogger.cs`
  - Singleton, writes timestamped JSON lines to `Logs/session_<timestamp>.jsonl`
  - Events: position sample (every 0.5s), gaze direction, steal attempt, steal success/fail, eavesdrop start/stop, game over
  - Lightweight — must not impact framerate

- [ ] **5.2 Session Summary**
  - Written at end of session (game over or quit)
  - Aggregates: total steals, total value, avg vulnerability of targets, time played, detection events
  - JSON file alongside event log

- [ ] **5.3 Data Export**
  - Logs saved to persistent data path
  - Simple viewer or CSV export script (editor tool)

---

## Phase 6: Polish & Submission

> IEEE VR 2027 demo track deadline: **December 7, 2026**

- [ ] **6.1 Visual Polish**
  - Particle effects on successful steal (subtle sparkle/cash)
  - Screen vignette when detection is high
  - Cop siren/flash when chasing
  - Ambient city sounds (footsteps, chatter, traffic)

- [ ] **6.2 VR Hardware Testing**
  - Test on actual headset (Quest, Index, etc.)
  - Verify XR Interaction Toolkit hand tracking
  - Tune pseudo-haptic parameters for real VR (not just keyboard sim)

- [ ] **6.3 IEEE VR Submission Materials**
  - [ ] 2-page extended abstract (LaTeX, IEEE VR format)
  - [ ] 1-2 minute demo video (screen capture of VR gameplay)
  - [ ] Layout schematic (play area, hardware requirements)
  - [ ] Submit via conference portal

- [ ] **6.4 Course Submission Deliverables**
  - [ ] REPORT.md finalized (auto-updated throughout — review and polish)
  - [ ] README.md finalized (auto-updated throughout — review and polish)
  - [ ] Explainer YouTube video recorded (see VIDEO_SCRIPT section in REPORT.md)
  - [ ] Team contributions filled in REPORT.md Section 5
  - [ ] Presentation slides (6 members, each presents their part)
  - [ ] Submit: report + video + GitHub link (1 day before presentation)

- [ ] **6.5 Final Commit & Push**
  - Clean up debug logs
  - Final commit: "PickpoketVR v1.0 — IEEE VR 2027 demo submission"
  - Push to GitHub

---

## Decisions Log

> Key decisions made during development. Provides context for future sessions.

| Date | Decision | Why |
|------|----------|-----|
| 2026-11-28 | Blend all 4 layers (LLM + haptics + moral + logging) | Prof expects IEEE VR quality; single-layer too simple |
| 2026-11-28 | Target IEEE VR 2027 demo track | Deadline Dec 7, 2026; demo format fits project strengths |
| 2026-11-28 | Use Claude API for NPC dialogue | Already integrated via MCP; consistent with project theme |
| 2026-11-28 | Pseudo-haptics via visual tricks only | No special hardware needed; more accessible for demo |
| 2026-11-28 | No paid API credits — use Ollama local + pre-generated dialogue bank | User constraint; Ollama (Llama 3.1 8B) is free; pre-gen bank as fallback |

---

## Architecture Quick Reference

```
Assets/Scripts/
  GameManagement/
    GameManager.cs          — Singleton: score, game state, events
    StreetBuilder.cs        — Procedural city (editor-only Build())
  NPC/
    NPCSpawner.cs           — Spawns pedestrians + cops on NavMesh
    Pedestrian.cs           — Wander, detection, loot inventory
    CopAI.cs                — Patrol/suspicious/chase states
    LootItem.cs             — Item definitions + random loot tables
    NPCAnimator.cs          — Walk/idle animation state
  Player/
    PickpocketHand.cs       — 6-state pickpocket state machine
    DetectionManager.cs     — Global suspicion meter → game over
    PlayerBody.cs           — Visible body in VR (look-down)
    SimpleVRSimulator.cs    — WASD+mouse for desktop testing
  UI/
    ScoreUI.cs              — Score display (self-building)
    GameOverUI.cs           — Game over screen + retry
    PocketPeekUI.cs         — Shows NPC pocket contents
    DetectionBarUI.cs       — Suspicion meter bar
    PickpocketTimingUI.cs   — Reach/withdraw progress
    StealNotification.cs    — "+$50 Watch!" popup
    ItemIconGenerator.cs    — Procedural item icons
  Editor/
    BuildStreetMenu.cs      — Menu: PickpoketVR > Build Street
    SceneSetup.cs           — One-click scene setup
    NPCPrefabBuilder.cs     — Builds NPC prefabs from Synty models
```

## Files To Create (New Scripts)

| Phase | File | Purpose |
|-------|------|---------|
| 2 | `Player/PseudoHaptics.cs` | C/D ratio, tremor, weight illusion |
| 3 | `NPC/NPCPersonality.cs` | Personality data + vulnerability |
| 3 | `LLM/OllamaClient.cs` | Local Ollama HTTP client (free) |
| 3 | `Resources/DialogueBank.json` | Pre-generated dialogue lines |
| 3 | `LLM/NPCDialogue.cs` | Dialogue trigger + world-space UI |
| 4 | `UI/ReflectionUI.cs` | End-of-session moral reflection |
| 5 | `Research/EventLogger.cs` | Behavioral data capture |
| 5 | `Research/SessionSummary.cs` | Aggregated session stats |
