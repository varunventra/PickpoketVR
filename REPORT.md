# PickpoketVR — Project Report

Unity 6 (6000.x) · Universal Render Pipeline 17.5 · Windows · keyboard + mouse (VR code path included, OpenXR off by default)

---

## 1. Project Goal

PickpoketVR is a first-person stealth game set in a crowded city block. You pick pockets: get behind someone, reach in, choose an item, pull it out slowly enough that they don't feel it, then walk away before they notice. Three police officers patrol the main streets.

We built it to study a question that ordinary stealth games ignore: **does it change how people steal if the victims are people rather than targets?** Four systems work together to answer it.

| Layer | What it does in the game | Why it matters for the research |
|---|---|---|
| **Pseudo-haptics** | The hand you see moves slower than your input (control/display ratio < 1), shrinks slightly inside a pocket, trembles as detection rises, dips under a heavy wallet and stutters when it pulls out a set of keys. | Makes "reaching into a stranger's pocket" feel physical without haptic gloves. |
| **NPCs with lives** | 75 pedestrians, each with a unique name, job, temperament, backstory and **vulnerability** (0 = wealthy, 1 = struggling). They talk to themselves and to each other. What they say hints at what they really carry ("Pocket's thick today…") and at who they are ("I had to choose between the heating bill and groceries"). | Information and empathy come from the same source. To learn who is worth robbing, you have to listen to them. |
| **Moral coupling** | Stealing from a vulnerable person is ~30% physically harder (lower C/D ratio, a faint tremor even when nobody is watching, a smaller hand). It is felt, never shown as a number. At the end, a reflection screen lists each person you robbed, what they were carrying, and what you heard them say. | Tests whether "felt" friction and overheard context change target choice. |
| **Behavioural logging** | Every relevant action is written to a timestamped JSONL log (25 event types) plus a per-session JSON summary. | Lets us analyse target selection, hesitation, gaze, listening-before-stealing and hand steadiness after the fact. |

Target venue: IEEE VR 2027 demo track (deadline 7 Dec 2026).

### How we divided the work into phases

| Phase | Scope | Status |
|---|---|---|
| 1 | Base game: city, NPC spawning, pickpocket state machine, detection, game over and retry | Done |
| 2 | Pseudo-haptic feedback | Done |
| 3 | NPC personalities, dialogue, eavesdropping, social reactions, cops | Done |
| 4 | Moral layer: vulnerability, haptic-moral coupling, reflection screen | Done |
| 5 | Research logging and session summaries | Done |
| 6 | Polish, standalone build, doc-conformance audit, deliverables | Done (live LLM dialogue optional, see §8) |

---

## 2. What the Player Experiences

1. **Spawn** beside the central fountain. The block is about 120 m × 120 m: four streets meet at a plaza, there are alleys between the buildings, and the edge is walled with two gates. Landmarks: church (north), clock tower (east), pizza place, book store, drug stores.
2. **Walk** with WASD and look with the mouse. **Shift** sprints (5.5 m/s against a 3 m/s walk; cops move at 4 m/s), but running is *heard*: pedestrians within 8 m get uneasy and patrolling cops within 12 m come to look.
3. **Listen.** Stand near someone (within 4.5 m, with their speech bubble on screen) and you "hear" their lines. Some lines hint at their pockets, some reveal hardship, some are cop gossip, and that gossip is generated from where a real officer actually is.
4. **Get behind a mark.** Within 3 m and roughly behind them (within ±50° of directly behind), a **POCKET CONTENTS** panel appears and time slows to half speed. You can read what they carry before committing. Values are visible, but a wallet shows "$???" until you take it.
5. **Reach in** with **G**. The hand travels to the pocket; its speed is set by the pseudo-haptic C/D ratio, which is lower for vulnerable people. Moving your body while reaching raises suspicion.
6. **Pick an item** by moving the mouse left/right, then press **G** to grab. Lingering in the pocket costs awareness every second.
7. **Pull it out** by dragging the mouse **down**. A speed gauge shows KEEP MOVING / STEADY / TOO FAST. Too slow: the victim notices the stall. Too fast: the jolt is charged when the jerk ends, scaled by (peak / limit)^1.5, so a slightly quick pull costs a little and a yank gets you caught. Heavier items need a longer, slower pull.
8. **Drift away.** 10–30 s later the victim notices something is gone (unless it was only a gum wrapper or receipt). If you are still within 8 m and in sight they point and shout, cops are sent to *your* position and detection jumps by 20. Otherwise they pat their pockets, confused, and detection rises by 5.
9. **Avoid looking strange.** Just walking through the crowd never builds suspicion past mild interest. Suspicion escalates for hovering close while standing still, standing within 1.4 m of someone for more than 2.5 s, staring at someone for more than 3 s, lingering in someone's pocket zone, and above all having your hand in a pocket in front of a witness. A fully suspicious pedestrian warns everyone within 6 m, tips off cops within 10 m and backs away.
10. **Cops** have wider vision than pedestrians (150° against 120°), patrol the main streets and say aloud where they are heading next, which you can overhear. They remember a lurker for 5 minutes. If you escape a chase they recognise your face for 5 minutes ("Hey — YOU again!"). Detection reaching 100 means game over.
11. **Reflection screen.** After you're caught you see total stolen, then one entry per person robbed: name, occupation, a short vulnerability description, what you took, everything they carried, and the lines you actually heard. Session stats show attempts, steals, average vulnerability, the share of victims you listened to first, and how many vulnerable people you robbed. Press **R** to try again.

---

## 3. Third-Party Assets and Packages

### Art assets

| Asset | Publisher / licence | Link | Used for |
|---|---|---|---|
| Low Poly Street Pack | Dynamic Art, Unity Asset Store (free) | https://assetstore.unity.com/packages/3d/environments/urban/low-poly-street-pack-67475 | Trees, bushes, benches, lamps, hydrants, mailboxes, signs, planters, road blocks |
| POLYGON – Starter Pack | Synty Studios, Unity Asset Store (free) | https://assetstore.unity.com/packages/3d/props/polygon-starter-pack-156819 | Base environment pieces |
| Simple Town Lite – Cartoon Assets | Synty Studios, Unity Asset Store (free) | https://assetstore.unity.com/packages/slug/43480 | Town buildings and vehicles (pizza vans) |
| POLYGON Generic | Synty Studios (Synty Store) | https://syntystore.com | Building shells, street props (`Assets/Synty/PolygonGeneric`) |
| Quaternius character models (13 FBX: Suit, Formal, Beach, Farmer, Worker, Punk, Adventurer, PoliceOfficer, Smooth_* variants) | Quaternius, CC0 | https://quaternius.com | All NPC bodies (`Assets/Models/Quaternius`) |

> Licence note: the Synty and Asset Store packs are committed to this **private** repository so team members and the instructor can open the project directly. They must not be redistributed publicly. If the repository is ever made public, remove `Assets/Synty`, `Assets/LowpolyStreetPack` and `Assets/SimpleTownLite` and have readers import them from the links above.

### Unity packages (Window → Package Manager)

| Package | Version | Purpose |
|---|---|---|
| Universal RP | 17.5.0 | Rendering |
| AI Navigation | 2.0.14 | NavMesh baking (`NavMeshSurface`) and NPC pathfinding |
| Input System | 1.20.0 | Input (Active Input Handling = Both; gameplay reads the legacy `Input` API) |
| XR Interaction Toolkit | 3.5.1 | XR Origin, tracked controllers (VR path) |
| OpenXR | 1.17.1 | Headset runtime (disabled until a headset is available) |
| XR Hands | 1.8.1 | Hand-tracking support (VR path) |
| TextMeshPro / uGUI | 2.5.0 | UI text |
| Unity MCP (`com.ivanmurzak.unity.mcp`) | 1.17.0 | Development only: lets the AI assistant inspect and play-test the editor. Not needed to run the game. |

### External tools

| Tool | Purpose | Link |
|---|---|---|
| Ollama (optional) | Local LLM for live NPC dialogue. Without it the game uses the built-in dialogue bank. | https://ollama.com |

---

## 4. Step-by-Step Build Guide

There are two routes. **Route A** (clone and run) is how the instructor should evaluate the project. **Route B** recreates the project from an empty Unity project and documents exactly how everything was assembled.

### Route A — Open the finished project

1. Install **Unity Hub** and **Unity 6** (6000.x) with *Windows Build Support (IL2CPP or Mono)*.
2. `git clone https://github.com/varunventra/PickpoketVR.git` (private; ask the team for access).
3. Unity Hub → **Add** → select the `PickpoketVR` folder → open. The first import takes several minutes (it rebuilds the Library folder).
4. Open `Assets/Scenes/SampleScene.unity`.
5. Press **Play**. Click into the Game view so it captures the mouse. Controls are in the README.
6. To build: **File → Build Profiles → Windows**, keep `SampleScene` as the only scene, then **Build**.

### Route B — Rebuild from scratch

**B1. Project and packages**
1. Unity Hub → New project → **Universal 3D** template (Unity 6).
2. Package Manager: install AI Navigation 2.0.14, Input System 1.20.0, XR Interaction Toolkit 3.5.1, OpenXR 1.17.1, XR Hands 1.8.1.
3. Project Settings → Player → *Active Input Handling* = **Both** (accept the restart).
4. Project Settings → XR Plug-in Management → leave **OpenXR unticked** for desktop builds (tick it only when testing on a headset).
5. Project Settings → Graphics → *Always Included Shaders* → add **Universal Render Pipeline/Particles/Unlit** (used by the steal particle burst in builds).

**B2. Art**
1. Import from the Asset Store (Window → Package Manager → My Assets): Low Poly Street Pack, POLYGON Starter Pack, Simple Town Lite. Import POLYGON Generic from the Synty Store into `Assets/Synty/PolygonGeneric`.
2. Synty packs ship with built-in-pipeline materials. Run *Edit → Rendering → Materials → Convert Selected Built-in Materials to URP* on their `Materials` folders.
3. Download the Quaternius character FBX files listed in §3 into `Assets/Models/Quaternius/`, keeping the file names (`NPCPersonality.GetModelPath` refers to them by path). Import settings: Rig = **Generic**, scale 1.

**B3. Code and data**
1. Copy `Assets/Scripts/` (all folders), `Assets/Resources/DialogueBank.json` and `Assets/Animations/Quaternius_Controller.controller` from this repository into the new project. Wait for compilation to finish.

**B4. Scene**
1. Create a new scene, save it as `Assets/Scenes/SampleScene.unity` and add it to the build list.
2. Menu **PickpoketVR → Setup Scene**. This creates the `XR Origin` (camera, two hand controllers with `PickpocketHand`), `--- Managers ---` (GameManager, DetectionManager, NPCSpawner, MoralTracker), the `StreetBuilder` object and a `--- UI ---` canvas with the detection bar, score, steal notification, game-over and reflection UI.
3. Add the components Setup Scene does not create:
   - on `XR Origin`: **CharacterController** (height 1.8, radius 0.3), **SimpleVRSimulator**, **PlayerBody**
   - new empty `WaypointManager` at the origin with **WaypointManager**
   - under `--- Managers ---`: empty objects with **PseudoHaptics**, **WorldPocketUI**, **VisualEffects**, **EventLogger**, **SessionSummary**. GameManager also creates any of these that are missing at runtime, but having them in the scene lets you tune them in the Inspector.
   - under `--- UI ---`: an empty object with **PickpocketTimingUI**
4. Select `StreetBuilder` and add a **NavMeshSurface** (AI Navigation). Then menu **PickpoketVR → Build Street**. This generates the ground, roads, dashed lines, buildings packed along every street, alleys, fountain plaza, church façade, clock tower, the perimeter wall with two gates and street props, and bakes the NavMesh. Save the scene.
5. Select `NPCSpawner`. Set *Pedestrian Count* = **75** and *Cop Count* = **3**. The *Model Registry* list fills itself in the editor (from `NPCPersonality.GetModelPath`). Check that it has 13 entries, because builds can only spawn models that are in this list.
6. Place the `XR Origin` at **(6, 0, 6)**, beside the fountain.
7. Press **Play**: 75 pedestrians and 3 cops spawn on the NavMesh. Confirm the Console shows `[NPCSpawner] Spawned 75/75 pedestrians + 3/3 cops`.

**B5. Tuned values used in the shipped scene**

| Component | Field | Value |
|---|---|---|
| PickpocketHand (both) | detectRange / behindAngle | 3 m / 100° (pocket zone = within ±50° of directly behind) |
| PickpocketHand (both) | lingerDetectionRate | 15 |
| PseudoHaptics | reach / withdraw C/D | 0.6 / 0.7 |
| PseudoHaptics | vulnerabilityResistance / BaseTremor / ExtraShrink | 0.3 / 0.35 / 0.07 |
| CopAI (runtime) | viewAngle / viewDistance / memoryDuration | 150° / 8 m / 300 s |
| Pedestrian (runtime) | viewAngle / viewDistance / presenceAwarenessCap | 120° / 5 m / 30 |
| DetectionManager | decay / yellow / red / game over | 5 per s / 40 / 75 / 100 |

**B6. Optional live dialogue**
1. Install Ollama, run `ollama pull llama3.1:8b`, and leave it running on `localhost:11434`.
2. `OllamaClient` checks availability at start. If the server is not found it logs `[OllamaClient] Not available — using DialogueBank fallback` and the game uses the 401-line bank. Either way, every line is checked against what the NPC really carries (`LootHints.IsConsistent`).

---

## 5. System Design

### 5.1 Architecture at a glance

```
            ┌──────────────┐  score, game over   ┌───────────────┐
 input ───► │ PickpocketHand│ ───────────────────►│  GameManager  │──► GameOverUI / ReflectionUI
 (KBM/VR)   │ state machine │◄── C/D, tremor ──── │ (creates the  │
            └──────┬───────┘     PseudoHaptics    │  singletons)  │
                   │ AddDetection                 └───────────────┘
                   ▼
            ┌──────────────┐◄── AddDetection ── Pedestrian (awareness, warnings, theft reaction)
            │DetectionMgr  │◄── AddDetection ── CopAI (suspicion, chase, memory)
            └──────────────┘
 Pedestrian ◄─► NPCDialogue ◄─► DialogueBank / OllamaClient / ConversationBank / LootHints
                    │ heard lines
                    ▼
               MoralTracker ──► ReflectionUI           EventLogger / SessionSummary ◄── everything
```

All global systems are singletons (`X.Instance`). `GameManager.Awake` creates any that are missing, so a minimal scene still runs.

### 5.2 City (`StreetBuilder`, `WaypointManager`, `Landmarks`)
`StreetBuilder.Build()` is an editor-time generator (1,176 lines). It lays out a flat ground plane, a cross of 10 m roads from the plaza to the wall at ±60 m, alleys, rows of buildings packed edge to edge from the Synty and Simple Town prefabs, a fountain plaza, a church façade, a clock tower and a wall with gates at (0, −60) and (−60, 0). It then bakes the NavMesh. Building and prop colliders become `NavMeshObstacle`s so NPCs route around them. The result is saved in the scene, so `Build()` never runs at play time.

`WaypointManager` defines 41 *attraction points* (fountain, church, clock tower, shop fronts, bench areas), each with a density weight, a linger time and a radius. NPCs choose destinations by personality affinity, which makes the plaza and shop fronts busy and the alleys quiet. `Landmarks.Describe(position)` turns a position into speech ("on North Street", "by the clock tower", "in the northeast alleys") for cop announcements and gossip.

### 5.3 NPCs (`NPCSpawner`, `NPCPersonality`, `Pedestrian`, `NPCWalkAnimation`, `NPCLod`)
- **Spawning.** `NPCSpawner` instantiates Quaternius models from a serialized model registry (needed because builds cannot use `AssetDatabase`). It staggers spawns over several frames and adds CapsuleCollider, NavMeshAgent, Pedestrian, NPCWalkAnimation and NPCLod at runtime. Cops also get CopAI. Every NPC receives an `npcId` (`NPC_00…NPC_74`, `COP_0…COP_2`) and a unique first name from a per-type pool.
- **Personas.** There are 12 templates plus the cop: Banker, Lawyer, Freelancer, Barista, Foreman, Site Engineer, Street Musician, Travel Blogger, Unemployed, Single Mother, Retired Veteran, Retired Teacher. Each sets vulnerability (0.1 to 0.9), temperament, backstory, walk speed and body model.
- **Loot.** `LootItem.GetRandomForVulnerability` gives each pedestrian 1–4 distinct items. The junk chance rises from 25% to 60% with vulnerability, and vulnerable people carry essentials (cash, wallet, phone) rather than luxuries. A wallet's value is rolled when it is stolen: 20% empty, 30% $5–25, 30% $25–80, 20% $80–200. Its weight scales with the cash inside, 0.45 → 0.95.
- **Animation.** The Quaternius rigs are Generic, and retargeting them to Humanoid clips broke (their bones use world-space orientations), so walking is procedural. `NPCWalkAnimation` swings the upper legs and arms with world-space rotations around the NPC's right axis, scaled by the NavMeshAgent's speed, which works whatever the bones' local orientation. `NPCLod` lets the Animator cull off-screen updates beyond 15 m and disables it beyond 30 m to keep 78 agents affordable.

### 5.4 Perception and suspicion (`Pedestrian`, `CopAI`, `DetectionManager`)
Pedestrians keep **awareness** (0–100) and **playerSuspicion**:

- **Sight:** 120° cone, 5 m, with a raycast for line of sight. Gain = rate × distance factor × angle factor (peripheral × 0.5) × **strangeness**.
- **Strangeness** (`Pedestrian.Strangeness`): just being present = 0.25, and awareness from presence alone is capped at 30. The multiplier rises to 0.6 for hovering within 2.5 m while nearly still, 0.7 for watching someone for more than 3 s, 1.0 when the player is lurking in *someone else's* pocket zone (prompt held ≥ 1.5 s), and 1.5 when the player's hand is in a pocket in front of them. A distracted NPC (on the phone, or zoned out in conversation) multiplies everything by 0.4.
- **Personal space:** within 1.4 m for more than 2.5 s while the player is nearly still adds +10 awareness per second in any direction, with no decay while it lasts.
- **Hearing:** sprinting within 8 m raises awareness from any direction.
- **At 100:** the NPC says a warning line, raises the awareness of everyone within 6 m, reports to cops within 10 m (`CopAI.ReportSuspiciousPerson`) and backs away about 7 m. There is a 30 s cooldown per NPC.
- **Theft reaction** (`ReactToTheft`): either immediate (a fumble) or delayed (10–30 s, the "steal and drift" design). A delayed notice points at the thief only if they are within 8 m with line of sight. Items nobody would miss never trigger it.

**Cops** keep **suspicion** (0–100; Suspicious at 50, Chasing at 90):

- 150° cone and 8 m range.
- An innocent-looking player in view never pushes suspicion past 30.
- Suspicion builds only from *lurking* (×2: a pickpocket prompt held ≥ 1.5 s, a hand in a pocket, or standing still within 1.8 m behind someone while facing their back), sprinting (×1.75), a theft report, or recognition of a remembered face (×4). A pedestrian's "someone's acting shifty" tip sends a cop to look, but only a theft report gives the cop a head start when they find you.
- Lurker memory decays slowly enough to stay above the "connect the dots" threshold for 5 minutes. A cop who later receives a theft report says "That person was lurking earlier… it's them!" and suspicion builds ×3.
- Losing a chase (breaking line of sight) starts a 5-minute face memory.
- Patrol points are drawn from the main roads and plaza. In about 40% of cases the cop announces the next point aloud (overhearable).

`DetectionManager` is the global meter. Every system above calls `AddDetection(amount)`. It decays at 5 per second, its states are Safe < 40 ≤ Suspicious < 75 ≤ Danger, and 100 calls `GameManager.TriggerGameOver()`.

### 5.5 Pickpocketing and pseudo-haptics (`PickpocketHand`, `PseudoHaptics`)
`PickpocketHand` (1,047 lines) is a six-state machine: **Idle → Prompted → Reaching → InPocket → Withdrawing → Cooldown**. Only one hand can be active at a time (`s_owner`). On desktop only the right hand scans.

- **Idle / Prompted:** scans for the nearest pedestrian with items within `detectRange` whose back faces the player (`IsBehindNPC`: angle > 180° − behindAngle/2). The world-space pocket panel opens and time slows to 0.5. A prompt held ≥ 0.5 s that the player abandons is logged as a skipped target (with `already_robbed`).
- **Reaching:** desktop reach time = `reachDuration / (reachCD × vulnerability modifier)`. Walking during the reach adds suspicion. In VR the visible hand lags the real one inside a 0.3 m resistance zone around the pocket.
- **InPocket:** mouse X moves the hand across the item slots. Lingering beyond 1.5 s costs 15 awareness per second. The victim's awareness does not decay while a hand is in their pocket (`Pedestrian.beingPickpocketed`).
- **Withdrawing (desktop):** progress += mouse-down travel × sensitivity × C/D, where C/D = lerp(1, 0.7, item weight) × vulnerability modifier. Hand speed is measured in raw mouse units per second and smoothed. The safe band is 4–40 units/s, with the upper limit × 0.75 for the heaviest items. Stalling more than 0.6 s builds awareness at 15/s. A too-fast episode is charged when it ends: 12 × (peak/limit)^1.5 detection, also applied ×1.5 to the victim's awareness, so a yank at about 3× the limit gets you caught outright.
- **Visual hand** = real hand position + C/D lag + `GetTremorOffset` (Perlin noise; amplitude grows above 30% detection, and vulnerable targets lower that threshold and add a baseline) + `GetWeightDip` (heavy items drag the hand down, fading quadratically) + `GetItemFeel` (keys: ~6 mm bursts of hitches every 0.55 s). Scale is `GetHandScale`: 0.85 in the pocket, 0.07 smaller still for the most vulnerable.

Verified tuning: withdrawing at 15 or 30 units/s is clean, 45 costs +22 detection, 60 costs +37, and 120 gets you caught.

### 5.6 Dialogue (`NPCDialogue`, `DialogueBank`, `ConversationBank`, `LootHints`, `OllamaClient`)
- **Solo lines** fire when the player has been within 6 m for 1 s and the NPC's cooldown has passed. Sources, in order of preference: a live Ollama completion if available (prompted with persona, temperament, situation and real possessions, then rejected if it contradicts them); otherwise the bank (401 lines across 25 temperaments × situations, plus vulnerability cues). In 35% of cases a solo line is an **indirect loot hint** about one real item.
- **Conversations** between two nearby NPCs come from five pools: wealth, vulnerable, cop intel, generic, distracted. Both speakers' items filter the pools for consistency. Cop intel is generated live from the nearest cop's real position and destination, so overheard intel is true.
- **Hearing** a line requires the player within 4.5 m and the bubble on screen (view dot ≥ 0.35). Each heard line goes to `MoralTracker`, and seconds spent hearing go to `SessionSummary`.

### 5.7 Moral layer (`MoralTracker`, `ReflectionUI`, `GameOverUI`)
`MoralTracker` stores up to 6 heard lines per NPC, every theft record (victim id, occupation, backstory, vulnerability, item, value, timestamp) and whether the player heard the victim *before* the hand went in. Lines heard during the reach don't count. `ReflectionUI` turns this into the end screen. `GameOverUI` occupies the top half so **[R] TRY AGAIN** is never covered.

### 5.8 Research logging (`EventLogger`, `SessionSummary`, `DataExporter`)
Logs go to `%USERPROFILE%\AppData\LocalLow\DefaultCompany\PickpoketVR\Logs\`:

- `session_YYYYMMDD_HHMMSS.jsonl`: one JSON object per line, `{"t": seconds (ms resolution), "event": …}`. Every NPC reference carries `npc` and `npc_id`. Main events:
  - session_start, npc_roster
  - position (every 0.5 s: position, speed, gaze direction, gaze target, `gaze_region`)
  - gaze (per fixation: dwell, distance, seconds on face/torso/pocket/legs, the target's vulnerability)
  - peek_start, target_skipped, pickpocket_state (every state transition), steal_attempt, grab_timing, pickpocket_abort
  - steal_success / steal_fail, withdraw_complete (duration, average and peak hand speed, `speed_sd` steadiness, item weight, `grip` in VR)
  - speed_violation, haptic_snapshot, dialogue, eavesdrop_start / eavesdrop_stop
  - npc_reaction, alert_spread, detection_change, detection_source, cop_state, cop_alert
  - game_over
- `summary_YYYYMMDD_HHMMSS.json`:
  - totals: attempts, steals, failedAttempts, value, `caught`
  - averages: avgVulnerabilityOfTargets, vulnerabilityWeightedValue (Σ value × vulnerability), vulnerableTargetSteals
  - listening: eavesdropCount, eavesdropBeforeStealRate, eavesdropSeconds
  - also: stealingSeconds, detectionEvents, finalScore
- Editor tool **PickpoketVR → Data Export** browses sessions and exports CSV.

---

## 6. Script-to-GameObject Mapping

### Placed in `SampleScene`

| Script | GameObject | Notes |
|---|---|---|
| `SimpleVRSimulator.cs` | `XR Origin` | KBM movement/look/sprint; VR locomotion when a headset is active |
| `PlayerBody.cs` | `XR Origin` | Visible hands/torso (own layer, culled from the main camera when too close) |
| `PickpocketHand.cs` | `XR Origin/Camera Offset/Left Hand Controller`, `…/Right Hand Controller` | Pickpocket state machine (desktop uses the right hand) |
| `GameManager.cs` | `--- Managers ---/GameManager` | Game state, score, game over; creates missing singletons |
| `DetectionManager.cs` | `--- Managers ---/DetectionManager` | Global detection meter |
| `NPCSpawner.cs` | `--- Managers ---/NPCSpawner` | 75 pedestrians + 3 cops, model registry |
| `PseudoHaptics.cs` | `--- Managers ---/PseudoHaptics` | C/D, tremor, scale, weight dip, item feel |
| `MoralTracker.cs` | `--- Managers ---/MoralTracker` | Heard lines and theft records |
| `VisualEffects.cs` | `--- Managers ---/VisualEffects` | Detection vignette, steal particles, siren flash |
| `WorldPocketUI.cs` | `--- Managers ---/WorldPocketUI` | World-space POCKET CONTENTS panel |
| `EventLogger.cs` | `--- Managers ---/EventLogger` | JSONL research log |
| `SessionSummary.cs` | `--- Managers ---/SessionSummary` | Per-session JSON summary |
| `StreetBuilder.cs` (+ `NavMeshSurface`) | `StreetBuilder` | Editor-time city generator; the city is saved as its children |
| `WaypointManager.cs` | `WaypointManager` | Attraction points for NPC destinations |
| `DetectionBarUI.cs` | `--- UI ---/DetectionBar` | Detection bar (white/yellow/red) |
| `ScoreUI.cs` | `--- UI ---/ScoreText` | Score counter |
| `StealNotification.cs` | `--- UI ---/StealNotification` | "+$149" pop-up |
| `GameOverUI.cs` | `--- UI ---/GameOverUI_Host` | Caught screen + retry |
| `PocketPeekUI.cs` | `--- UI ---/PocketPeekUI` | Screen-space pocket panel (fallback) |
| `PickpocketTimingUI.cs` | `--- UI ---/PickpocketTimingUI` | Reach/withdraw progress bar and speed gauge |

### Added at runtime

| Script | Added by | Added to |
|---|---|---|
| `Pedestrian.cs`, `NPCWalkAnimation.cs`, `NPCLod.cs` | `NPCSpawner` | Every spawned NPC |
| `CopAI.cs` | `NPCSpawner` | Cops |
| `NPCDialogue.cs` | `Pedestrian` | Every NPC |
| `ReflectionUI.cs`, `OllamaClient.cs` | `GameManager` | New root objects |

### No GameObject (static/utility or editor)

| Script | Role |
|---|---|
| `NPCPersonality.cs` | Persona templates, unique names, model paths |
| `LootItem.cs` | Loot tables, wallet roll, item weights |
| `Landmarks.cs` | Place names and main-road patrol points |
| `DialogueBank.cs` | Loads `Resources/DialogueBank.json` |
| `ConversationBank.cs` | NPC-to-NPC conversation pools and live cop intel |
| `LootHints.cs` | Keeps dialogue consistent with real pockets; indirect hints |
| `ItemIconGenerator.cs`, `UISprites.cs` | Procedural item icons and UI sprites (no texture assets needed) |
| `VRMode.cs` | Single "are we on a headset?" switch |
| `TestHooks.cs` | Input overrides for automated play-tests (null by default, reset each scene load) |
| `Editor/SceneSetup.cs` | Menu *PickpoketVR → Setup Scene* |
| `Editor/BuildStreetMenu.cs` | Menu *PickpoketVR → Build Street* |
| `Editor/DataExporter.cs` | Menu *PickpoketVR → Data Export* |

---

## 7. Testing and Verification

All tests were run in the editor via the Unity MCP tools, driving real input through `TestHooks`, and checked against the session logs. A standalone Windows build was smoke-tested separately.

| What | Result |
|---|---|
| Innocent walk, ~70 s through the plaza and streets | Detection 0, max NPC awareness 21, max cop suspicion 2 |
| Cop 6 m away watching the player stand still behind someone | Suspicious after 1.4 s, chasing after 2.8 s. Standing still to *listen* in front of someone: not lurking |
| Witness standing 3.2 m to the side | Brief prompt → 9; lurking 3 s → 15; hand in pocket → 29 within 1.2 s |
| Three full steals (listen → circle → reach → pull out at 14 units/s → walk away) | All clean; both victims missing a real item did a confused delayed notice after the drift (the third took an empty wallet) |
| Withdraw speed bands | 15/30 clean; 45 → +22; 60 → +37; 120 → caught; stall → victim notices |
| Delayed notice, player 30 m away vs 3 m behind | "Hold on — my wallet is gone…" +3 vs "Thief! Right there — that one took my watch!" +20, cop → Investigating |
| Distracted NPC | Same 1 s in plain view: awareness 18 (normal) against 4 (on the phone) |
| Personal space | Standing 1 m behind: 0 at 2 s, 31 at 5.5 s |
| Cop patrol announcement | "Gonna swing by the south gate next." — cop's real destination: south gate |
| Gaze regions | Aim at 1.65 / 1.0 / 0.3 m → face / torso / legs |
| Session summary | All new fields present, `stealingSeconds` 4.8 for one 4.8 s steal |
| Standalone build | 0 errors; `Spawned 75/75 pedestrians + 3/3 cops`; no runtime exceptions |

---

## 8. Known Limitations and Deliberate Deviations

- **No headset available**: keyboard + mouse is the primary platform. The VR code path (tracked hands, physical reach and withdraw, grip logging) is implemented but has not been tested on hardware, and OpenXR is off in builds.
- **Pocket zone** is stricter than the design doc (within ±50° of behind instead of anything beyond 80° of the NPC's line of sight). Chosen deliberately because it makes approaching a mark a real decision.
- **75 pedestrians** instead of the doc's 50; 50 felt sparse in testing.
- **Student and parent-with-child personas** from the doc were not built.
- **Live LLM dialogue** works but is optional. The default experience uses the 401-line bank so it runs on any machine. Streaming responses are not implemented.
- **NPCs have no idle breathing/sway** when standing still, and the "Drugs" item icon is a plain white square.

---

## 9. Team Contributions

The detailed work split, ordered by technical complexity with the technical explanation for each role, is in **`Docs/PickpoketVR_Team_Guide.pdf`**.

| Role | Area |
|---|---|
| Member 1 — Team lead | Pickpocket interaction and pseudo-haptics (`PickpocketHand`, `PseudoHaptics`, `SimpleVRSimulator`, `VRMode`) |
| Member 2 | NPC perception, suspicion and police AI (`Pedestrian`, `CopAI`, `DetectionManager`, `Landmarks`) |
| Member 3 | Dialogue and eavesdropping (`NPCDialogue`, `DialogueBank`, `ConversationBank`, `LootHints`, `OllamaClient`) |
| Member 4 | City generation and crowd simulation (`StreetBuilder`, `WaypointManager`, `NPCSpawner`, `NPCPersonality`, animation and LOD) |
| Member 5 | Research logging and data pipeline (`EventLogger`, `SessionSummary`, `DataExporter`, `MoralTracker`) |
| Member 6 | UI, feedback and reflection screen (`ReflectionUI`, `GameOverUI`, `WorldPocketUI`, timing/score/detection UI, `VisualEffects`, `ItemIconGenerator`) |

---

## 10. Video

The demo video script is in `Submission/demo_video_script.md`.
