# PickpoketVR — Project Report

**A pickpocketing game about who you steal from.**
Unity 6 (6000.x) · Universal Render Pipeline 17.5 · Windows · keyboard + mouse (VR code path included, OpenXR off)

| | |
|---|---|
| GitHub repository | https://github.com/varunventra/PickpoketVR (private: ask the team for access) |
| Explainer video | *add the YouTube link here* |
| Team | 6 members. The work split is in §10 and in `Docs/PickpoketVR_Team_Guide.pdf` |

![The fountain plaza at street level](Docs/images/plaza_crowd.png)

**How to read this report**
- §1 lists every third-party asset and package, with links. Install these first.
- §2 explains what we set out to achieve and how we broke it into smaller steps.
- §3 is a short account of how we actually built it.
- §4 is the tutorial: it rebuilds the project from an empty Unity project, one numbered step at a time. Each step says which scripts to attach to which GameObjects, and when.
- §5 is the full script → GameObject table.
- §6–§10 cover how the systems work, how to play, testing, limitations and the team.

---

## 1. Third-Party Assets and Packages (install these first)

### 1.1 Art assets

| Asset | Publisher / licence | Link | What we use it for |
|---|---|---|---|
| Low Poly Street Pack | Dynamic Art · Unity Asset Store · free | https://assetstore.unity.com/packages/3d/environments/urban/low-poly-street-pack-67475 | Trees, bushes, benches, lamps, hydrants, mailboxes, signs, planters, road blocks |
| POLYGON – Starter Pack | Synty Studios · Unity Asset Store · free | https://assetstore.unity.com/packages/3d/props/polygon-starter-pack-156819 | Base environment pieces |
| Simple Town Lite – Cartoon Assets | Synty Studios · Unity Asset Store · free | https://assetstore.unity.com/packages/slug/43480 | Town buildings and vehicles (pizza vans) |
| POLYGON Generic | Synty Studios · Synty Store | https://syntystore.com | Building shells and street props (`Assets/Synty/PolygonGeneric`) |
| 13 character models (Suit, Formal, Beach, Farmer, Worker, Punk, Adventurer, PoliceOfficer and five Smooth_* variants) | Quaternius · CC0 (public domain) | https://quaternius.com | Every NPC body (`Assets/Models/Quaternius`). Because they are CC0, the FBX files are included in the repository |

> **Licence note.** The Synty and Asset Store packs are committed to this **private** repository so the instructor can open the project directly. They must not be redistributed. If the repository is ever made public, remove `Assets/Synty`, `Assets/LowpolyStreetPack` and `Assets/SimpleTownLite`, and import them from the links above instead.

### 1.2 Unity packages (Window → Package Manager → Unity Registry)

| Package | Version | Why |
|---|---|---|
| Universal RP | 17.5.0 | Rendering (comes with the Universal 3D template) |
| AI Navigation | 2.0.14 | NavMesh baking (`NavMeshSurface`) and NPC pathfinding |
| Input System | 1.20.0 | Input backend (Active Input Handling = Both; gameplay reads the legacy `Input` API) |
| XR Interaction Toolkit | 3.5.1 | `XR Origin` and tracked controllers (VR path) |
| OpenXR | 1.17.1 | Headset runtime (installed, but switched off: we have no headset) |
| XR Hands | 1.8.1 | Hand tracking (VR path) |
| TextMeshPro / uGUI | 2.5.0 | UI text (comes with the template) |
| Unity MCP (`com.ivanmurzak.unity.mcp`) | 1.17.0 | **Development only.** It let our AI assistant inspect and play-test the editor. Not needed to run or rebuild the game |

### 1.3 External tools

| Tool | Why | Link |
|---|---|---|
| Ollama (optional) | Runs a local language model for live NPC dialogue. Without it, the game uses its built-in 401-line dialogue bank and works the same way | https://ollama.com |

---

## 2. Goal, and How We Broke It Down

### 2.1 What we wanted to achieve

Most stealth games treat people as obstacles with a vision cone. We wanted a game where **the people you steal from are people**, and where you can *feel* the difference between robbing a banker and robbing a pensioner, without the game ever telling you what to do.

The research question behind it: **does it change who players steal from if stealing from vulnerable people physically feels harder, and if players hear those people talk first?** It is a prototype for the IEEE VR 2027 demo track (deadline 7 December 2026).

In the game you are a pickpocket on a crowded 120 m × 120 m city block with 75 pedestrians and 3 police officers. You:
1. listen to people talk;
2. slip behind someone;
3. reach into their pocket and pick an item;
4. ease it out slowly enough that they don't feel it;
5. walk away before they notice.

When you are caught, a reflection screen shows everyone you robbed, what they were carrying, and what you heard them say.

### 2.2 How we achieve it: four layers

| Layer | What it does in the game | Why it matters |
|---|---|---|
| **Pseudo-haptics** | The hand you see moves slower than your input (a control/display ratio below 1). It shrinks slightly inside a pocket, trembles as detection rises, dips under a heavy wallet and stutters when it pulls out keys. | Makes reaching into a pocket feel physical without haptic gloves. |
| **NPCs with lives** | Every pedestrian has a unique name, job, temperament, backstory and a **vulnerability** score (0 = wealthy, 1 = struggling). They talk to themselves and to each other. What they say hints at what they carry ("Pocket's thick today…") *and* at who they are ("Landlord won't take anything else"). | To find out who is worth robbing, you have to listen to them. |
| **Moral coupling** | Stealing from a vulnerable person is about 30% physically harder: a lower C/D ratio, a faint tremor and a smaller hand. You feel it but never see a number. The reflection screen comes at the end. | Tests whether felt friction and overheard context change who players choose. |
| **Behaviour logging** | 25 event types go into a timestamped JSONL log, plus a JSON summary per session. | Lets us analyse target choice, hesitation, gaze, listening-before-stealing and hand steadiness. |

### 2.3 The smaller steps (our build phases)

We built the game in six phases. Each one ended with something playable, which we tested before starting the next.

| Phase | Goal | Delivered |
|---|---|---|
| 1. Base game | Walk around a city, pick a pocket, get caught, retry | City generator, NPC spawning on a NavMesh, the six-state pickpocket machine, global detection meter, game over and retry |
| 2. Pseudo-haptics | Make the steal feel physical | C/D ratio, hand scale, detection tremor, weight dip, per-item feel |
| 3. People | Make NPCs individuals who react believably | 12 personas, dialogue bank, eavesdropping, NPC-to-NPC conversations, suspicion model, police AI with memory, steal-and-drift theft reactions |
| 4. Moral layer | Tie the feel of a steal to who you're stealing from | Vulnerability-scaled loot and resistance, mouse pull-back with a speed gauge, reflection screen |
| 5. Research logging | Record everything needed for a study | Event logger, session summary, CSV export tool |
| 6. Polish | Make it presentable and reproducible | Character models, visual effects, standalone build, audit against the design doc, documentation |

---

## 3. What We Did: A Brief Build Diary

1. **Project and city.** We started from Unity's Universal 3D template and wrote an editor script, `StreetBuilder`, that generates the city from asset-pack prefabs. Hand-placing 120 m of street was too slow to iterate on. A generator let us change the layout (four streets, a fountain plaza, alleys, a walled edge with two gates) and rebuild in seconds. The generator also bakes the NavMesh.
2. **Crowd.** `NPCSpawner` places pedestrians on the NavMesh at runtime. `WaypointManager` gives them 41 weighted destinations, so the plaza and shop fronts are busy and the alleys are quiet. We raised the crowd from 50 to 75 because 50 felt empty.
3. **Pickpocketing.** `PickpocketHand` is a state machine: Idle → Prompted → Reaching → InPocket → Withdrawing → Cooldown. We first used a right-click hold, then switched to *G to reach, mouse to pick, G to grab, drag down to pull out*. That made the pull-out a skill rather than a timer.
4. **Pseudo-haptics.** `PseudoHaptics` owns every visual distortion of the hand. We tuned the withdraw speed band by measuring, not guessing: a pull at 15–30 mouse units/s is clean, 45 costs +22 detection, 120 gets you caught.
5. **People and dialogue.** We wrote 12 personas and a 401-line dialogue bank. An early version had NPCs make small talk; we rewrote the solo lines so they create dilemmas, mixing hints about money with hints about hardship. `LootHints` checks every line against what the NPC really carries, so a hint is never a lie.
6. **Perception and police.** Early on, pedestrians grew suspicious of anyone nearby, so simply walking got you caught. We replaced this with a "strangeness" model: just being present is barely noticed, while hovering, staring, lurking behind someone or having your hand in a pocket is. Cops got patrols, memory and a chase.
7. **Moral layer and reflection.** `MoralTracker` records what you heard and who you robbed. `ReflectionUI` shows it when you are caught.
8. **Characters.** Our first character models (Synty humanoids with Mecanim animation) did not suit the art style. We switched to 13 free Quaternius models. Retargeting their Generic rigs to Humanoid broke, so we wrote a procedural walk (`NPCWalkAnimation`) instead.
9. **Logging.** `EventLogger` and `SessionSummary` record every decision, and an editor window exports the logs to CSV.
10. **Testing and documentation.** We play-tested each system with scripted input, checked the results against the logs (§8), and documented the project.

---

## 4. Recreate the Project Step by Step

There are two routes:
- **Route A** opens the finished project. Use it to evaluate the game.
- **Route B** rebuilds it from an empty Unity project. It follows the same order we used, and each step tells you which scripts to attach, where and when.

### Route A — open the finished project (about 10 minutes)

1. Install **Unity Hub** and **Unity 6** (6000.x) with *Windows Build Support*.
2. Clone the repository: `git clone https://github.com/varunventra/PickpoketVR.git`
3. In Unity Hub, click **Add → Add project from disk** and select the `PickpoketVR` folder. Open it. The first import takes several minutes.
4. Open `Assets/Scenes/SampleScene.unity`.
5. Press **Play**, click inside the Game view, and press any key. The controls are in §7.

### Route B — rebuild from scratch

#### Step 1 · Create the project
1. Unity Hub → **New project** → **Universal 3D** template → Unity 6. Name it `PickpoketVR`.
2. Open **Window → Package Manager → Unity Registry** and install the packages from §1.2: AI Navigation, Input System, XR Interaction Toolkit, OpenXR and XR Hands.
3. Open **Edit → Project Settings → Player → Other Settings** and set **Active Input Handling** to **Both**. Unity restarts.
4. Under **Project Settings → XR Plug-in Management**, leave **OpenXR unticked**. Tick it only when testing on a headset.
5. Under **Project Settings → Graphics → Always Included Shaders**, add **Universal Render Pipeline/Particles/Unlit**. The steal particle burst needs it in builds.

*You should see:* an empty URP project with no Console errors.

#### Step 2 · Import the art
1. In **Window → Package Manager → My Assets**, download and import **Low Poly Street Pack**, **POLYGON Starter Pack** and **Simple Town Lite** (links in §1.1).
2. Import **POLYGON Generic** from the Synty Store into `Assets/Synty/PolygonGeneric`.
3. The Synty packs ship with built-in pipeline materials, which render pink in URP. Select their `Materials` folders and run **Edit → Rendering → Materials → Convert Selected Built-in Materials to URP**.
4. Copy the folder `Assets/Models/Quaternius/` from our repository into your project with the same path. These are the 13 CC0 character FBX files. Our code loads them by path, so keep the file names. In the Inspector, set each one's **Rig → Animation Type** to **Generic**.

*You should see:* the packs in the Project window and no pink materials when you drag a Synty prefab into the scene.

#### Step 3 · Add our scripts and data
1. Copy these from our repository into your project at the same paths:
   - `Assets/Scripts/` (all sub-folders)
   - `Assets/Resources/DialogueBank.json` (the 401-line dialogue bank)
   - `Assets/Animations/Quaternius_Controller.controller`
2. Wait for compilation to finish.

*You should see:* a new **PickpoketVR** menu in the menu bar, and no compile errors. A few yellow "obsolete API" warnings are harmless.

#### Step 4 · Build the scene skeleton: **PickpoketVR → Setup Scene**
1. Create a new scene with **File → New Scene → Basic (URP)**. Save it as `Assets/Scenes/SampleScene.unity`.
2. Run **PickpoketVR → Setup Scene**.

This one menu command creates and wires every scene object. It deletes the template's camera and builds this hierarchy, **attaching these scripts now**:

```
XR Origin                    (6, 0, 6), beside the fountain
│   XROrigin, CharacterController (h 1.8, r 0.3), SimpleVRSimulator, PlayerBody
└── Camera Offset
    ├── Main Camera            (0, 1.6, 0)  TrackedPoseDriver (headset)
    ├── Left Hand Controller   PickpocketHand, TrackedPoseDriver (left controller)
    └── Right Hand Controller  PickpocketHand, TrackedPoseDriver (right controller)
                               (each hand also gets a trigger SphereCollider + kinematic Rigidbody)
XR Interaction Manager       XRInteractionManager (VR path)
--- Managers ---
    GameManager        GameManager
    DetectionManager   DetectionManager
    NPCSpawner         NPCSpawner        (75 pedestrians, 3 cops, model registry filled)
    PseudoHaptics      PseudoHaptics
    MoralTracker       MoralTracker
    VisualEffects      VisualEffects
    WorldPocketUI      WorldPocketUI
    EventLogger        EventLogger
    SessionSummary     SessionSummary
StreetBuilder          StreetBuilder
WaypointManager        WaypointManager
--- UI ---             Canvas (Screen Space - Overlay), CanvasScaler, GraphicRaycaster
    DetectionBar       DetectionBarUI
    ScoreText          ScoreUI
    StealNotification  StealNotification
    GameOverUI_Host    GameOverUI
    PocketPeekUI       PocketPeekUI
    PickpocketTimingUI PickpocketTimingUI
```

It also adds the `PocketZone` tag and selects the new `XR Origin`. The TrackedPoseDrivers only do anything when a headset is connected; with keyboard and mouse, `SimpleVRSimulator` moves the camera and hands.

> **Doing it by hand instead?** Create exactly the hierarchy above and attach the listed components. Each UI script builds its own widgets at runtime, so its GameObject only needs a `RectTransform` under the canvas. Keep `GameOverUI` on an object that stays **active**: it hides and shows its own panel. On the `NPCSpawner` component, right-click the header and choose **Refresh Model Registry**.

*You should see:* the hierarchy above, and `[PickpoketVR] Scene setup complete! Next: PickpoketVR > Build Street…` in the Console.

#### Step 5 · Generate the city: **PickpoketVR → Build Street**
1. Run **PickpoketVR → Build Street**. It finishes in a few seconds.
2. Save the scene (**Ctrl+S**).

`StreetBuilder` generates the city as its own children:
- a ground plane and a cross of 10 m roads running from the plaza to the wall at ±60 m, with dashed lines;
- buildings packed edge to edge along every street, with alleys cut between them;
- the fountain plaza, a church façade (north) and a clock tower (east);
- a perimeter wall with gates at (0, −60) and (−60, 0);
- benches, lamps, trees, hydrants and signs.

It then **adds a `NavMeshSurface` to `StreetBuilder` and bakes the NavMesh**, so you don't add one yourself. Building colliders become `NavMeshObstacle`s, so NPCs route around them.

![Top-down view of the generated city](Docs/images/city_topdown.png)

*You should see:* the city above in the Scene view, and a blue NavMesh overlay on the streets when the AI Navigation gizmos are on.

#### Step 6 · Check the NPC setup
1. Select **NPCSpawner**. *Pedestrian Count* should be **75**, *Cop Count* **3**, and the **Model Registry** list should have **13 entries**, each with a model assigned. Builds can only spawn models listed here. If an entry is empty, the Quaternius files from Step 2.4 are missing or renamed.
2. Select **WaypointManager**. Its 41 attraction points (fountain, church, clock tower, shop fronts, bench areas) are built in code; nothing to set.

#### Step 7 · Play
1. Open **File → Build Profiles** and add `SampleScene` to the scene list.
2. Press **Play**. Click into the Game view and press any key.
3. **At runtime the game attaches the rest by itself:**
   - `NPCSpawner` adds `Pedestrian`, `NPCWalkAnimation`, `NPCLod`, a `NavMeshAgent` and a `CapsuleCollider` to every NPC, and `CopAI` to the 3 cops.
   - Each `Pedestrian` adds `NPCDialogue`.
   - `GameManager` creates `ReflectionUI` and `OllamaClient`, plus any manager missing from the scene.

*You should see:* `[NPCSpawner] Spawned 75/75 pedestrians + 3/3 cops` in the Console, and a crowd walking through the plaza. Walk behind someone and their **POCKET CONTENTS** panel opens.

![Behind a mark: the world-space pocket panel](Docs/images/city_pocket_prompt.png)

#### Step 8 · Build the executable
**File → Build Profiles → Windows → Build.** A standalone build runs with the same controls.

#### Step 9 (optional) · Live LLM dialogue
1. Install Ollama, run `ollama pull llama3.1:8b`, and keep it running on `localhost:11434`.
2. `OllamaClient` detects it at start-up. Without it the Console shows `[OllamaClient] Not available — using DialogueBank fallback` and the game uses the bank. Either way, `LootHints.IsConsistent` checks every line against what the NPC really carries.

#### Tuned values (already the defaults in code)

| Component | Field | Value |
|---|---|---|
| PickpocketHand | detectRange / behindAngle | 3 m / 100° (pocket zone = within ±50° of directly behind) |
| PickpocketHand | lingerDetectionRate | 15 per s |
| PseudoHaptics | reach / withdraw C/D | 0.6 / 0.7 |
| PseudoHaptics | vulnerabilityResistance / BaseTremor / ExtraShrink | 0.3 / 0.35 / 0.07 |
| CopAI | viewAngle / viewDistance / memoryDuration | 150° / 8 m / 300 s |
| Pedestrian | viewAngle / viewDistance / presenceAwarenessCap | 120° / 5 m / 30 |
| DetectionManager | decay / yellow / red / game over | 5 per s / 40 / 75 / 100 |

---

## 5. Script → GameObject Reference

Every script, where it goes, and when it gets there.

### 5.1 Attached in the editor (Step 4, by *Setup Scene*)

| Script | GameObject | What it does |
|---|---|---|
| `SimpleVRSimulator` | `XR Origin` | Keyboard/mouse walk, look and sprint; VR locomotion when a headset is active |
| `PlayerBody` | `XR Origin` | Visible hands and torso |
| `PickpocketHand` | `XR Origin/Camera Offset/Left Hand Controller` and `…/Right Hand Controller` | The pickpocket state machine (on desktop the right hand does the stealing) |
| `GameManager` | `--- Managers ---/GameManager` | Game state, score, game over and retry; creates any missing singleton |
| `DetectionManager` | `--- Managers ---/DetectionManager` | The global detection meter (0–100) |
| `NPCSpawner` | `--- Managers ---/NPCSpawner` | Spawns 75 pedestrians and 3 cops; holds the model registry |
| `PseudoHaptics` | `--- Managers ---/PseudoHaptics` | C/D ratio, tremor, hand scale, weight dip, item feel |
| `MoralTracker` | `--- Managers ---/MoralTracker` | Lines the player heard, and every theft |
| `VisualEffects` | `--- Managers ---/VisualEffects` | Detection vignette, steal particles, siren flash |
| `WorldPocketUI` | `--- Managers ---/WorldPocketUI` | The world-space POCKET CONTENTS panel |
| `EventLogger` | `--- Managers ---/EventLogger` | JSONL research log |
| `SessionSummary` | `--- Managers ---/SessionSummary` | Per-session JSON summary |
| `StreetBuilder` | `StreetBuilder` | Editor-time city generator (the city is saved as its children) |
| `WaypointManager` | `WaypointManager` | NPC destinations (attraction points) |
| `DetectionBarUI` | `--- UI ---/DetectionBar` | Detection bar (white / yellow / red) |
| `ScoreUI` | `--- UI ---/ScoreText` | Score counter |
| `StealNotification` | `--- UI ---/StealNotification` | "+$120" pop-up after a steal |
| `GameOverUI` | `--- UI ---/GameOverUI_Host` | "You've been caught" screen and [R] Try Again |
| `PocketPeekUI` | `--- UI ---/PocketPeekUI` | Screen-space pocket panel (fallback) |
| `PickpocketTimingUI` | `--- UI ---/PickpocketTimingUI` | Reach/withdraw progress and the speed gauge |

### 5.2 Added automatically at runtime (Step 7, when you press Play)

| Script | Added by | Added to |
|---|---|---|
| `Pedestrian`, `NPCWalkAnimation`, `NPCLod` | `NPCSpawner` | Every NPC |
| `CopAI` | `NPCSpawner` | The 3 cops |
| `NPCDialogue` | `Pedestrian` | Every NPC |
| `ReflectionUI`, `OllamaClient` | `GameManager` | New root GameObjects |

### 5.3 Not attached to anything (static classes, data and editor tools)

| Script | Role |
|---|---|
| `NPCPersonality` | Persona templates, unique names, model paths |
| `LootItem` | Loot tables, wallet values, item weights |
| `Landmarks` | Turns a position into a place name ("on North Street"); main-road patrol points |
| `DialogueBank` | Loads `Resources/DialogueBank.json` |
| `ConversationBank` | NPC-to-NPC conversation pools and live cop gossip |
| `LootHints` | Keeps dialogue consistent with real pockets; writes indirect hints |
| `ItemIconGenerator`, `UISprites` | Procedural item icons and UI sprites (no texture files needed) |
| `VRMode` | The single "are we on a headset?" switch |
| `TestHooks` | Input overrides for automated play-tests (inactive in normal play) |
| `Editor/SceneSetup` | Menu **PickpoketVR → Setup Scene** (Step 4) |
| `Editor/BuildStreetMenu` | Menu **PickpoketVR → Build Street** (Step 5) |
| `Editor/DataExporter` | Menu **PickpoketVR → Data Export**: browse logs, export CSV |

---

## 6. How the Systems Work

### 6.1 Architecture

```
            ┌───────────────┐  score, game over  ┌───────────────┐
 input ───► │ PickpocketHand │ ──────────────────►│  GameManager  │──► GameOverUI / ReflectionUI
 (KBM/VR)   │ state machine  │◄── C/D, tremor ─── │ (creates the  │
            └──────┬────────┘     PseudoHaptics   │  singletons)  │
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

Every global system is a singleton (`X.Instance`). `GameManager.Awake` creates any that are missing, so even a minimal scene runs.

### 6.2 City (`StreetBuilder`, `WaypointManager`, `Landmarks`)
`StreetBuilder.Build()` (≈1,200 lines) runs only in the editor; its output is saved in the scene. `PackRow` measures each prefab's real bounds and packs buildings edge to edge with a 1.5 m gap.

`WaypointManager` defines 41 attraction points, each with a density weight, a linger time and a radius. An NPC picks its next destination by density × persona affinity × distance. For example, bankers like shop fronts twice as much, and retired people like benches three times as much.

`Landmarks.Describe(position)` turns a position into words ("by the clock tower") for cop announcements and gossip.

### 6.3 NPCs (`NPCSpawner`, `NPCPersonality`, `Pedestrian`, `NPCWalkAnimation`, `NPCLod`)
- **Spawning:** 5 per frame from the serialized model registry (builds cannot use `AssetDatabase`). Each NPC gets an id (`NPC_00…NPC_74`, `COP_0…COP_2`) and a unique first name.
- **Personas:** 12 templates. Banker and Lawyer (v = 0.1); Freelancer, Barista, Foreman, Site Engineer, Street Musician and Travel Blogger in the middle; Unemployed, Single Mother, Retired Veteran and Retired Teacher (v up to 0.9). Each sets temperament, backstory, walk speed and body model.
- **Loot:** 1–4 items per pedestrian. The chance of junk rises from 25% to 60% with vulnerability, and vulnerable people carry essentials (cash, phone) rather than luxuries. A wallet's cash is rolled when you take it (20% empty, up to $200), and its weight scales with the cash.
- **Animation:** procedural. `NPCWalkAnimation` swings legs and arms around the NPC's world-space right axis, scaled by agent speed. This works whatever the bones' local orientation, which is why retargeting failed and this succeeded.
- **Level of detail:** `NPCLod` culls animation beyond 15 m and disables it beyond 30 m.

### 6.4 Perception and police (`Pedestrian`, `CopAI`, `DetectionManager`)
- **Pedestrian awareness (0–100).** Sight is a 120° cone, 5 m deep, with line of sight. The gain is 15 × (1 − d/5) × angle factor × **strangeness**.
- **Strangeness.** Simply being present counts 0.25, and awareness from presence alone is capped at 30. It rises to:
  - 0.6 for hovering close while still;
  - 0.7 for staring for more than 3 s;
  - 1.0 for lurking in someone's pocket zone;
  - 1.5 for having your hand in a pocket in front of them.
- **Modifiers.** Distracted NPCs (on the phone, or in a conversation) gain ×0.4. Standing within 1.4 m for more than 2.5 s adds 10 per second. Sprinting is heard within 8 m.
- **At 100.** The pedestrian warns everyone within 6 m, tips off cops within 10 m and backs away.
- **Theft reactions.** A fumble gets an immediate reaction (+30). Otherwise the victim notices 10–30 s later. If you are still within 8 m and in sight, they point and shout (+20, and a cop is sent). If not, they are only confused (+5).
- **Cops.** Their cone is 150° and 8 m deep, and an innocent player in view never pushes them past 30 suspicion. Suspicion builds from lurking (×2), sprinting (×1.75), theft reports and recognising a face (×4). They become Suspicious at 50 and chase at 90. They remember a lurker or an escaped thief for 5 minutes. They patrol the main roads and say aloud where they are heading next about 40% of the time.
- **Detection meter.** `DetectionManager` decays at 5 per second. It reads Suspicious at 40 and Danger at 75; at 100 the game is over.

### 6.5 Pickpocketing and pseudo-haptics (`PickpocketHand`, `PseudoHaptics`)
**The state machine.**
- **Prompted:** you are within 3 m and within ±50° of directly behind the NPC. The pocket panel opens and time slows to half speed.
- **Reaching:** the hand moves in at the reach C/D.
- **InPocket:** mouse X picks the item. Staying longer than 1.5 s costs awareness.
- **Withdrawing:** you drag the mouse down.

**The withdraw C/D ratio:**

> C/D = (1 − 0.3 · item weight) × (1 − 0.3 · vulnerability)

Reaching uses 0.6 × (1 − 0.3 · vulnerability).

**The safe speed band** is 4–40 mouse units/s, and heavy items lower its upper limit by up to 25%. Stalling for more than 0.6 s builds the victim's awareness. A too-fast pull is charged when it ends: 12 × (peak / limit)^1.5.

**The visible hand** = real hand + C/D lag + tremor + weight dip + item feel:
- **Tremor:** Perlin noise above 30% detection, starting earlier and with a faint baseline for vulnerable victims.
- **Weight dip:** up to 6 cm, fading as the hand comes out.
- **Item feel:** keys stutter.
- **Scale:** 0.85 inside a pocket, and up to 7% smaller for the most vulnerable.

### 6.6 Dialogue (`NPCDialogue`, `DialogueBank`, `ConversationBank`, `LootHints`, `OllamaClient`)
- **Solo lines** appear when you have been within 6 m for 1 s. About 35% are indirect hints about a real item.
- **Conversations** between nearby NPCs come from five pools (wealth, vulnerable, cop intel, generic, distracted). Cop gossip is generated from a real cop's position, so it is true.
- **Hearing** a line needs you within 4.5 m with the bubble on screen. Every heard line goes to `MoralTracker`.

### 6.7 Moral layer (`MoralTracker`, `ReflectionUI`, `GameOverUI`)
`MoralTracker` stores up to 6 heard lines per NPC, every theft, and whether you heard the victim *before* reaching in. `ReflectionUI` lists each victim with their occupation, what you took, everything they carried and what you heard. Session stats show attempts, steals, average vulnerability and the share of victims you listened to first.

![Reflection screen](Docs/images/reflection.png)

### 6.8 Research logging (`EventLogger`, `SessionSummary`, `DataExporter`)
Logs are written to `%USERPROFILE%\AppData\LocalLow\DefaultCompany\PickpoketVR\Logs\`.
- `session_*.jsonl` records 25 event types with millisecond timestamps:
  - position and gaze every 0.5 s, including the body region looked at;
  - every pickpocket state change, skipped targets, decision times;
  - withdraw speed and steadiness;
  - dialogue heard, NPC reactions and the source of every detection increase.
- `summary_*.json` holds:
  - attempts, steals and value;
  - average victim vulnerability and vulnerability-weighted value;
  - the share of victims heard first;
  - eavesdropping versus stealing time.
- **PickpoketVR → Data Export** exports both to CSV.

---

## 7. How to Play

| Input | Action |
|---|---|
| W A S D / Mouse | Walk (3 m/s) / look |
| Shift | Sprint (5.5 m/s). Pedestrians within 8 m and cops within 12 m hear it |
| Walk up behind someone | Within 3 m and behind them, their pocket contents appear and time slows down |
| **G** | Reach in (don't walk while the hand moves) |
| Mouse left / right | Choose an item |
| **G** | Grab it |
| Drag the mouse **down** | Pull out. Keep the gauge on **STEADY**: too slow and they notice, too fast and they feel it |
| Esc | Back out empty-handed |
| R | Try again after being caught |

![Withdraw gauge](Docs/images/withdraw_gauge.png)

**Tips**
- Listen first: what people say hints at what they carry.
- Pull slowly.
- Walk away after a steal, because victims notice 10–30 s later.
- Never stand still behind someone where a cop can see you.

---

## 8. Testing and Verification

We tested in the editor with scripted input (through `TestHooks`, which feeds the same code paths as real input) and checked every result against the session logs. We also smoke-tested a standalone Windows build.

| Test | Result |
|---|---|
| Innocent walk, ~70 s through the plaza and streets | Detection 0; max pedestrian awareness 21; max cop suspicion 2 |
| Cop 6 m away watching the player stand still behind someone | Suspicious after 1.4 s, chasing after 2.8 s. Standing still to listen *in front of* someone: not treated as lurking |
| Witness 3.2 m to the side | Brief prompt → 9; lurking 3 s → 15; hand in pocket → 29 within 1.2 s |
| Full steals (listen → circle → reach → pull out at 14–15 units/s → walk away) | All clean, detection stayed at 0; victims missing a real item did a confused delayed notice |
| Withdraw speed bands | 15/30 clean; 45 → +22; 60 → +37; 120 → caught; stall → victim notices |
| Delayed notice: player 30 m away vs 3 m behind | "Hold on — my wallet is gone…" (+3) vs "Thief! Right there…" (+20, a cop investigates) |
| Distracted NPC, same 1 s in plain view | Awareness 18 (normal) vs 4 (on the phone) |
| Game over → reflection → retry | Reflection lists both victims, items, values and heard lines; R respawns 75 + 3 NPCs with score and detection reset |
| Rebuild from an empty scene (Steps 4–7) | *Setup Scene* + *Build Street* produce a scene that spawns 75 + 3 NPCs and plays a full steal → game over → reflection |
| Standalone build | 0 errors; `Spawned 75/75 pedestrians + 3/3 cops`; no runtime exceptions |

---

## 9. Known Limitations and Deliberate Choices

- **No headset was available.** Keyboard and mouse is the primary platform. The VR path (tracked hands, physical reach and pull-out, grip logging) is implemented but untested on hardware, and OpenXR is off.
- **No user study yet.** The logging is built for one; we report only our own verification tests above.
- **Pocket zone** is stricter than our design doc (within ±50° of directly behind), on purpose: approaching a mark should be a decision.
- **75 pedestrians** instead of the planned 50, because 50 felt empty.
- **A botched pull-out keeps the item:** the item is taken at the grab, and a failed pull-out makes the victim react immediately.
- **Not built:** student and parent-with-child personas; idle breathing animation for standing NPCs.
- **Live LLM dialogue** is optional and non-streaming; the default uses the bank, so the game runs on any machine.

---

## 10. Team Contributions

The full work split, ordered by technical complexity and with a technical deep-dive for each member, is in **`Docs/PickpoketVR_Team_Guide.pdf`**.

| Member | Area | Main scripts |
|---|---|---|
| Member 1 (team lead) | Pickpocket interaction and pseudo-haptics | `PickpocketHand`, `PseudoHaptics`, `SimpleVRSimulator`, `VRMode` |
| Member 2 | NPC perception, suspicion and police AI | `Pedestrian`, `CopAI`, `DetectionManager`, `Landmarks` |
| Member 3 | Dialogue and eavesdropping | `NPCDialogue`, `DialogueBank`, `ConversationBank`, `LootHints`, `OllamaClient` |
| Member 4 | City generation and crowd simulation | `StreetBuilder`, `WaypointManager`, `NPCSpawner`, `NPCPersonality`, `NPCWalkAnimation`, `NPCLod` |
| Member 5 | Research logging and moral record | `EventLogger`, `SessionSummary`, `DataExporter`, `MoralTracker` |
| Member 6 | UI, feedback and reflection screen | `ReflectionUI`, `GameOverUI`, `WorldPocketUI`, `PickpocketTimingUI`, `DetectionBarUI`, `ScoreUI`, `StealNotification`, `VisualEffects`, `ItemIconGenerator` |
