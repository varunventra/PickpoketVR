# PickpoketVR — Project Report

**A pickpocketing game about who you steal from.**
Unity 6000.5.8f1 · Universal Render Pipeline 17.5 · Windows · keyboard + mouse (VR code path included, OpenXR off)

| | |
|---|---|
| GitHub repository | https://github.com/varunventra/PickpoketVR |
| Explainer video | [https://youtu.be/lrvEiKaKjJE](https://youtu.be/lrvEiKaKjJE) |
| Team | Varun Ventrapragada (lead), CJ Pranav, Parthiv Cheeti, Gowtham Killi, Vineela, G Sai Siddharth. The work split is in §10 and in `Docs/PickpoketVR_Team_Guide.pdf` |

![The fountain plaza at street level](Docs/images/plaza_crowd.png)

**How to read this report**
- §1 lists every third-party asset and package, with links. Install these first.
- §2 explains what we set out to achieve and how we broke it into smaller steps.
- §3 is a short account of how we actually built it.
- §4 is the tutorial: it rebuilds the project from an empty Unity project, one numbered step at a time. Each step says which scripts to attach to which GameObjects, and when.
- §5 is the full script → GameObject table.
- §6–§10 cover how the systems work (with key code excerpts), how to play, testing, limitations and the team.
- Appendix A is a session-log excerpt backing one of the §8 test results.

---

## 1. Third-Party Assets and Packages (install these first)

### 1.1 Art assets

| Asset | Publisher / licence | Link | What we use it for |
|---|---|---|---|
| POLYGON – Starter Pack (one pack; it installs `Assets/Synty/PolygonGeneric`, `Assets/Synty/PolygonStarter` and `Assets/Synty/SyntyPackageHelper`) | Synty Studios · free | Unity Asset Store: https://assetstore.unity.com/packages/3d/props/polygon-starter-pack-156819 · Synty Store: https://syntystore.com/products/polygon-starter-pack | Building shells, background buildings, café tables and chairs, shelves, crates, barrels, food, bottles, the statue and plinth, the perimeter wall, the skyline, and one parked car |
| Low Poly Street Pack | Dynamic Art · Unity Asset Store · free | https://assetstore.unity.com/packages/3d/environments/urban/low-poly-street-pack-67475 | Trees, bushes, plant pots, benches, lamps, hydrants, mailboxes, news boards, phone boxes, fuse boxes, street signs, road blocks |
| Simple Town Lite – Cartoon Assets | Synty Studios · Unity Asset Store · free | https://assetstore.unity.com/packages/slug/43480 | Street-facing shops (apartment block, pizza shop, drugstore), bins, the hot-dog truck and the pizza car |
| 13 character models: Suit, Formal, Beach, Smooth_Female_Casual, Farmer, Smooth_Female_Dress, Worker_v2, Worker, Punk, Adventurer, Smooth_Male_LongSleeve, Smooth_Female_Alternative, PoliceOfficer | Quaternius · CC0 (public domain) · downloaded from Poly Pizza | https://poly.pizza/search/low%20poly%20characters (author page: https://quaternius.com) | Every NPC body (`Assets/Models/Quaternius`). The folder holds 19 FBX files; these 13 are the ones the game uses. Because they are CC0, they are included in the repository |

> **Licence note.** The three Synty / Asset Store packs are included in the repository so the project opens directly, without importing anything. They remain under their publishers' licences (Unity Asset Store EULA and Synty's licence): do not redistribute them or reuse them outside this project. To rebuild from scratch (§4, Route B), download them yourself from the links above.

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

1. Install **Unity Hub** and **Unity 6000.5.8f1** with *Windows Build Support*. If Unity Hub doesn't list that version, get it from the Unity download archive (https://unity.com/releases/editor/archive). We built and tested only on this version.
2. Clone the repository: `git clone https://github.com/varunventra/PickpoketVR.git`
3. In Unity Hub, click **Add → Add project from disk** and select the `PickpoketVR` folder. Open it. The first import takes several minutes.
4. Open `Assets/Scenes/SampleScene.unity`.
5. Press **Play**, click inside the Game view, and press any key. The controls are in §7.

### Route B — rebuild from scratch

#### Step 1 · Create the project
1. Unity Hub → **New project** → **Universal 3D** template → editor **6000.5.8f1**. Name it `PickpoketVR`.
2. Open **Window → Package Manager → Unity Registry** and install the packages from §1.2: AI Navigation, Input System, XR Interaction Toolkit, OpenXR and XR Hands. If Unity offers to enable the new input backend and restart, either answer is fine: the next step sets it.
3. Open **Edit → Project Settings → Player → Other Settings** and set **Active Input Handling** to **Both**. Unity restarts.
4. Under **Project Settings → XR Plug-in Management**, leave **OpenXR unticked**. Tick it only when testing on a headset.
5. Under **Project Settings → Graphics → Always Included Shaders**, increase the size by one and pick **Universal Render Pipeline/Particles/Unlit**. The steal particle burst needs it in builds.

![Package Manager → Project → All Packages after Step 1 (AI Game Developer — MCP is our development-only tool)](Docs/images/setup_packages.png)

![Active Input Handling set to Both](Docs/images/setup_input_handling.png)

![Always Included Shaders with the URP particle shader added](Docs/images/setup_always_included.png)

*You should see:* an empty URP project with no Console errors, and the packages above under **Package Manager → Project → All Packages**.

#### Step 2 · Import the art
1. Import the three packs from §1.1, either:
   - **from the Unity Asset Store:** add each free pack to your account on its Asset Store page, then in **Window → Package Manager → My Assets** select it, click **Download**, then **Import** and import everything; or
   - **from the Synty Store** (POLYGON Starter Pack only): download the `.unitypackage`, then **Assets → Import Package → Custom Package…** and import everything.
2. You now have `Assets/LowpolyStreetPack`, `Assets/SimpleTownLite` and `Assets/Synty` (with `PolygonGeneric`, `PolygonStarter` and `SyntyPackageHelper` inside it, all from the one POLYGON Starter Pack).
3. **Convert only Simple Town Lite's materials.** It is the only pack that ships built-in-pipeline *Standard* materials (9 of them), which render pink in URP. Select the folder `Assets/SimpleTownLite/Materials`, then run **Edit → Rendering → Materials → Convert Selected Built-In Materials to Current SRP**. (Unity's newer tool, **Window → Rendering → Render Pipeline Converter → Material Upgrade**, does the same.) The POLYGON materials use Synty's own shaders and the Low Poly Street Pack has no material files, so neither needs converting.
4. Copy the folder `Assets/Models/Quaternius/` from our repository into your project at the same path. These are the CC0 character FBX files. Our code loads them by path, so keep the file names. Each one's **Rig → Animation Type** must be **Generic**: the `.meta` files in the folder already say so, so copy them too.

*You should see:* the three packs in the Project window, and no pink materials when you drag a Simple Town Lite prefab (for example `PizzaShop`) into the scene.

#### Step 3 · Add our scripts and data
1. Copy these from our repository into your project at the same paths:
   - `Assets/Scripts/` (all sub-folders)
   - `Assets/Resources/DialogueBank.json` (the 401-line dialogue bank)
2. Wait for compilation to finish.

*You should see:* a new **PickpoketVR** menu in the menu bar, and no compile errors. A few yellow "obsolete API" warnings are harmless.

#### Step 4 · Build the scene skeleton: **PickpoketVR → Setup Scene**
1. Create a new scene with **File → New Scene → Basic (URP)**. Save it as `Assets/Scenes/SampleScene.unity`.
2. Run **PickpoketVR → Setup Scene** (source: `Assets/Scripts/Editor/SceneSetup.cs`).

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

![Hierarchy and Inspector straight after Setup Scene (captured in a test scene called Rebuild; XR Origin selected)](Docs/images/setup_hierarchy.png)

**What each part of Setup Scene does, and how to do the same by hand.** Every object below is a plain **GameObject → Create Empty**, renamed, with components added through **Add Component**. Field values not listed keep their defaults.

*a. The player (`XR Origin`).*
1. Delete the template's `Main Camera`.
2. Create `XR Origin` at position (6, 0, 6). Add **XR Origin** (from XR Core Utils), **Character Controller** (Height 1.8, Radius 0.3, Center (0, 0.9, 0)), **SimpleVRSimulator** and **PlayerBody**.
3. Under it, create `Camera Offset` at (0, 0, 0).
4. Under `Camera Offset`, create `Main Camera` at (0, 1.6, 0): tag **MainCamera**, add **Camera** (Near clip 0.1), **Audio Listener** and **Tracked Pose Driver (Input System)** with Position `<XRHMD>/centerEyePosition` and Rotation `<XRHMD>/centerEyeRotation`.
5. On the **XR Origin** component, set *Camera Floor Offset Object* = `Camera Offset` and *Camera* = `Main Camera`.
6. Under `Camera Offset`, create `Left Hand Controller` at (−0.2, 1.3, 0.3): add **Sphere Collider** (Is Trigger, Radius 0.15), **Rigidbody** (Is Kinematic), **PickpocketHand**, and a **Tracked Pose Driver (Input System)** bound to `<XRController>{LeftHand}/devicePosition` and `…/deviceRotation`.
7. Create `Right Hand Controller` at (0.2, 1.3, 0.3) the same way, with `{RightHand}` bindings.

On keyboard and mouse the Tracked Pose Drivers do nothing; `SimpleVRSimulator` moves the body, camera and hands, and `PlayerBody` draws the visible hands and torso.

*b. `XR Interaction Manager`.* One empty object with **XR Interaction Manager**. The XR Interaction Toolkit expects one in the scene; only the VR path uses it.

*c. The managers.* Create an empty `--- Managers ---`. Under it, create one child per manager, named after its script, and add that script: `GameManager`, `DetectionManager`, `NPCSpawner`, `PseudoHaptics`, `MoralTracker`, `VisualEffects`, `WorldPocketUI`, `EventLogger`, `SessionSummary`. On `NPCSpawner`, right-click the component header and choose **Refresh Model Registry**: this fills its list with the 13 character models so that builds can spawn them.

*d. The city and destinations.* Create `StreetBuilder` (add **StreetBuilder**) and `WaypointManager` (add **WaypointManager**). Both stay empty until Step 5.

*e. The UI host.* Create an empty `--- UI ---` and add **Canvas** (Render Mode *Screen Space – Overlay*), **Canvas Scaler** and **Graphic Raycaster**. Under it, create one child per UI script (right-click `--- UI ---` → **Create Empty**, which gives it a `RectTransform`): `DetectionBar` + **DetectionBarUI**, `ScoreText` + **ScoreUI**, `StealNotification` + **StealNotification**, `GameOverUI_Host` + **GameOverUI**, `PocketPeekUI` + **PocketPeekUI**, `PickpocketTimingUI` + **PickpocketTimingUI**. Each script builds its own widgets at runtime, so nothing else is needed. Keep `GameOverUI_Host` **active**: it hides and shows its own panel.

*f. A tag.* Setup Scene also adds the tag `PocketZone` (Project Settings → Tags and Layers). The current gameplay code doesn't use it, so it is optional.

*You should see:* the hierarchy above, and `[PickpoketVR] Scene setup complete! Next: PickpoketVR > Build Street…` in the Console.

#### Step 5 · Generate the city: **PickpoketVR → Build Street**
1. Run **PickpoketVR → Build Street** (it calls `StreetBuilder.Build()`). It finishes in a few seconds.
2. Save the scene (**Ctrl+S**).

`StreetBuilder` deletes its old children and builds the city as new children, in this order: ground, road surfaces, building blocks, street decoration, fountain, church, clock tower, parked vehicles, wall with gates, skyline, NavMesh. The layout (constants at the top of `StreetBuilder.cs`):

| Element | Size and position | Made from |
|---|---|---|
| Ground | 130 m × 130 m plane | Generated (warm stone material) |
| City | 120 m × 120 m, inside a perimeter wall at ±60 m | — |
| Fountain plaza | 20 m × 20 m at the centre, with the fountain in the middle | Fountain built from cubes, topped by a POLYGON Starter plinth and statue |
| Four streets | 16 m wide (two 2.5 m lanes at ±3.5 m from the centre line, plus pavement), running from the plaza to the wall, with dashed centre lines | Generated road surfaces |
| Alleys | 7 m wide, at ±34 m from the centre, cut between the buildings | Gaps left in the blocks |
| Street-facing shops | On a 20 m grid, packed edge to edge with a 1.5 m gap | Simple Town Lite (apartment block, pizza shop, drugstore) and POLYGON Starter building shells |
| Background buildings | On a 15 m grid behind the shops | POLYGON Starter |
| Street furniture | Along every street | Low Poly Street Pack (trees, benches, lamps, hydrants, signs, mailboxes…); POLYGON Starter (café tables, crates, barrels, shelves) |
| Church façade | North, at (0, 0, 56) | Built from cubes |
| Clock tower | East, at (56, 0, 0) | Built from cubes |
| Parked vehicles | On the streets | Simple Town Lite (hot-dog truck, pizza car); one POLYGON Starter car |
| Wall and gates | Wall at ±60 m; gates in the south (0, −60) and west (−60, 0) walls; north and east walls are solid | POLYGON Starter wall pieces |
| Skyline | Outside the wall | POLYGON Starter buildings |

Buildings, the fountain basin, the church, the clock tower and vehicles get a carving box **NavMeshObstacle**, so NPCs route around them.

Finally, Build Street **adds a `NavMeshSurface` to `StreetBuilder` and bakes it**, so you don't add one yourself. The settings are *Collect Objects = All* and *Use Geometry = Physics Colliders*, with the default Humanoid agent (radius 0.5 m, height 2 m, max slope 45°, step height 0.75 m). **To bake by hand** (for example after moving something): select `StreetBuilder`, find **NavMeshSurface** in the Inspector, check those two fields, and click **Bake**.

![Top-down view of the generated city](Docs/images/city_topdown.png)

![The baked street-level NavMesh (blue, triangle edges in light blue) drawn over a top-down render. Buildings, the fountain and vehicles are carved out](Docs/images/setup_navmesh.png)

*You should see:* the city above in the Scene view, and a blue NavMesh overlay on the streets when the AI Navigation gizmos are on.

#### Step 6 · Check the NPC setup
1. Select **NPCSpawner**. *Pedestrian Count* should be **75**, *Cop Count* **3**, and the **Model Registry** list (*Models*) should have **13 entries**, each with a model assigned. Builds can only spawn models listed here. If an entry is empty, the Quaternius files from Step 2.4 are missing or renamed.
2. Select **WaypointManager**. Its 41 attraction points (fountain, church, clock tower, shop fronts, bench areas) are built in code; nothing to set.

![NPCSpawner with its 13-entry model registry](Docs/images/setup_npcspawner.png)

#### Step 7 · Play
1. Press **Play**. Click into the Game view and press any key.
2. **At runtime the game attaches the rest by itself:**
   - `NPCSpawner` adds `Pedestrian`, `NPCWalkAnimation`, `NPCLod`, a `NavMeshAgent` and a `CapsuleCollider` to every NPC, and `CopAI` to the 3 cops.
   - Each `Pedestrian` adds `NPCDialogue`.
   - `GameManager.Start` creates `ReflectionUI` and `OllamaClient` as new root objects. It also re-creates `PseudoHaptics`, `MoralTracker`, `VisualEffects`, `EventLogger` or `SessionSummary` if one of those is missing from the scene. It does **not** create `DetectionManager`, `NPCSpawner`, `WorldPocketUI` or the UI objects, so those must exist (Step 4).

![Console after pressing Play](Docs/images/setup_console.png)

*You should see:* `[NPCSpawner] Spawned 75/75 pedestrians + 3/3 cops` in the Console, and a crowd walking through the plaza. Walk behind someone and their **POCKET CONTENTS** panel opens.

![Behind a mark: the world-space pocket panel](Docs/images/city_pocket_prompt.png)

#### Step 8 · Build the executable
1. Open **File → Build Profiles**. Under **Platforms**, select **Windows**. Its **Scene List** must show `Scenes/SampleScene` ticked. If it doesn't, click **Scene List** in the left column (or **Open Scene List**), then **Add Open Scenes**.
2. Click **Build** (bottom right) and choose an empty output folder.
3. Run `PickpoketVR.exe` from that folder. It uses the same controls as the editor.

![Build Profiles with SampleScene in the scene list](Docs/images/setup_build_profiles.png)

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
| `GameManager` | `--- Managers ---/GameManager` | Game state, score, game over and retry. In `Start` it creates `ReflectionUI` and `OllamaClient`, and re-creates five other managers if they are missing (§6.1) |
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
 (KBM/VR)   │ state machine  │◄── C/D, tremor ─── │ (Start: makes │
            └──────┬────────┘     PseudoHaptics   │ Reflection/LLM│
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

Every global system is a singleton (`X.Instance`). `GameManager.Start` always creates `ReflectionUI` and `OllamaClient` (they are not in the scene), and re-creates `PseudoHaptics`, `MoralTracker`, `VisualEffects`, `EventLogger` and `SessionSummary` if one is missing. `DetectionManager`, `NPCSpawner`, `WorldPocketUI` and the UI scripts are **not** created at runtime: they must be in the scene (Step 4).

### 6.2 City (`StreetBuilder`, `WaypointManager`, `Landmarks`)
`StreetBuilder.Build()` (≈1,200 lines) runs only in the editor; its output is saved in the scene. `PackRow` measures each prefab's real bounds and packs buildings edge to edge with a 1.5 m gap.

`WaypointManager` defines 41 attraction points, each with a density weight, a linger time and a radius. An NPC picks its next destination by density × persona affinity × distance. For example, bankers like shop fronts twice as much, and retired people like benches three times as much.

`Landmarks.Describe(position)` turns a position into words ("by the clock tower") for cop announcements and gossip.

### 6.3 NPCs (`NPCSpawner`, `NPCPersonality`, `Pedestrian`, `NPCWalkAnimation`, `NPCLod`)
- **Spawning:** 5 per frame from the serialized model registry (builds cannot use `AssetDatabase`). Each NPC gets an id (`NPC_00…NPC_74`, `COP_0…COP_2`) and a unique first name.
- **Personas:** 12 templates. Banker and Lawyer (v = 0.1); Freelancer, Barista, Foreman, Site Engineer, Street Musician and Travel Blogger in the middle; Unemployed, Single Mother, Retired Veteran and Retired Teacher (v up to 0.9). Each sets temperament, backstory, walk speed and body model.
- **Loot:** 1–4 items per pedestrian. The chance of junk rises from 25% to 60% with vulnerability, and vulnerable people carry essentials (cash, phone) rather than luxuries. A wallet's cash is rolled when you take it (20% empty, up to $200), and its weight scales with the cash.
- **Animation:** procedural. `NPCWalkAnimation` swings legs and arms around the NPC's world-space right axis, scaled by agent speed. This works whatever the bones' local orientation, which is why retargeting failed and this succeeded.
- **Always walking:** the procedural walk runs on every NPC at every distance, so the crowd never freezes in the background. `NPCLod` is left over from the earlier Mecanim setup: it only switches the model's Animator by distance (on within 30 m, off beyond), and the game doesn't use that Animator, so it has no effect on the walk.

### 6.4 Perception and police (`Pedestrian`, `CopAI`, `DetectionManager`)
- **Pedestrian awareness (0–100).** Sight is a 120° cone, 5 m deep, with line of sight. Each second the player is seen, awareness rises by 3 × 15 × (1 − d/5) × angle factor × **strangeness**, where d is the distance and the angle factor is 1 in the central 60° of the cone and 0.5 at its edges.
- **Strangeness.** Simply being present counts 0.25, and awareness from presence alone is capped at 30. It rises to:
  - 0.6 for hovering close while still;
  - 0.7 for staring for more than 3 s;
  - 1.0 for lurking in someone's pocket zone;
  - 1.5 for having your hand in a pocket in front of them.
  - It is also at least 0.6 once the pedestrian has been warned about you, or has seen you lurking.
- **Modifiers.** Distracted NPCs (on the phone, or in a conversation) gain ×0.4. Standing within 1.4 m for more than 2.5 s adds 10 per second. Sprinting is heard within 8 m.
- **At 100.** The pedestrian warns everyone within 6 m, tips off cops within 10 m and backs away.
- **Theft reactions.** A fumble gets an immediate reaction (+30). Otherwise the victim notices 10–30 s later. If you are still within 8 m and in sight, they point and shout (+20, and a cop is sent). If not, they are only confused (+5).
- **Cops.** Their cone is 150° and 8 m deep, and an innocent player in view never pushes them past 30 suspicion. Suspicion builds from lurking (×2), sprinting (×1.75), theft reports and recognising a face (×4). They become Suspicious at 50 and chase at 90. They remember a lurker or an escaped thief for 5 minutes. They patrol the main roads and say aloud where they are heading next about 40% of the time.
- **Detection meter.** `DetectionManager` decays at 5 per second. It reads Suspicious at 40 and Danger at 75; at 100 the game is over.

![A pedestrian who has seen too much warns the people around them](Docs/images/suspicion_warning.png)

**Key code: how strange the player looks** (`Pedestrian.cs`)

```csharp
float Strangeness(float distance)
{
    var pcc = playerTransform.GetComponent<CharacterController>();
    float pSpeed = pcc != null ? new Vector3(pcc.velocity.x, 0f, pcc.velocity.z).magnitude : 0f;
    if (pSpeed < 0.5f && distance < 4f) watchTimer += Time.deltaTime; else watchTimer = 0f;

    float s = presenceFactor;                                            // 0.25: just there
    if (distance < 2.5f && pSpeed < 1f) s = Mathf.Max(s, closeFactor);   // 0.6: hovering close
    if (watchTimer > 3f) s = Mathf.Max(s, watchingFactor);              // 0.7: watching me
    if (warnedAboutPlayer || sawPlayerLurking) s = Mathf.Max(s, 0.6f);  // someone warned me
    var engaged = PickpocketHand.EngagedTarget;
    if (engaged != null && engaged != this)                              // lurking 1.0 / hand in pocket 1.5
        s = Mathf.Max(s, PickpocketHand.HandInPocket ? witnessFactor : lurkingFactor);
    return s;
}
```

Each pedestrian calls this every frame the player is inside its sight cone. The result multiplies the awareness gain, so the same pedestrian reacts very differently to *what* the player is doing: walking past costs almost nothing, while reaching into someone else's pocket in front of them costs six times as much. A second rule caps awareness at 30 while the strangeness is only the presence value (and the player isn't standing too close), so an innocent player can never be caught just for being in the crowd. This is the fix for our early bug where simply walking around got you arrested (§3, item 6).

### 6.5 Pickpocketing and pseudo-haptics (`PickpocketHand`, `PseudoHaptics`)
**The state machine.**
- **Prompted:** you are within 3 m and within ±50° of directly behind the NPC. The pocket panel opens and time slows to half speed.
- **Reaching:** the hand moves in at the reach C/D.
- **InPocket:** mouse X picks the item. Staying longer than 1.5 s costs awareness.
- **Withdrawing:** you drag the mouse down.

**Key code: the pocket zone** (`PickpocketHand.cs`)

```csharp
bool IsBehindNPC(Pedestrian ped)
{
    Vector3 npcForward = ped.transform.forward;
    Vector3 toPlayer = (playerTransform.position - ped.transform.position).normalized;
    float angle = Vector3.Angle(npcForward, toPlayer);
    return angle > (180f - behindAngle * 0.5f);
}
```

`angle` is 0° when the player stands right in front of the NPC and 180° directly behind. With `behindAngle` = 100°, the test passes above 130°, which is a 100° wedge behind the NPC (±50° either side of directly behind). Together with the 3 m `detectRange`, this decides when the pocket panel opens.

**The withdraw C/D ratio:**

> C/D = (1 − 0.3 · item weight) × (1 − 0.3 · vulnerability)

Reaching uses 0.6 × (1 − 0.3 · vulnerability).

**Key code: the control/display ratio** (`PickpocketHand.cs` and `PseudoHaptics.cs`)

```csharp
// PickpocketHand: the ratio for the current state
float vuln = ph.GetVulnerabilityModifier(GetTargetVulnerability());
switch (state)
{
    case PickpocketState.Reaching:    return (!isVR || vrInResistanceZone) ? ph.reachCDRatio * vuln : 1f;
    case PickpocketState.InPocket:    return inPocketCDRatio * vuln;
    case PickpocketState.Withdrawing: return ph.ApplyWithdrawResistance(1f, lastStolenItemWeight) * vuln;
    default:                          return 1f;
}

// PseudoHaptics
public float ApplyWithdrawResistance(float rawProgress, float itemWeight)
{
    float weightedRatio = Mathf.Lerp(1f, withdrawBaseCDRatio, itemWeight);   // 1 → 0.7 as weight goes 0 → 1
    return rawProgress * weightedRatio;
}
public float GetVulnerabilityModifier(float vulnerability)
{
    return Mathf.Lerp(1f, 1f - vulnerabilityResistance, Mathf.Clamp01(vulnerability));  // 1 → 0.7
}
```

The C/D ratio is how far the hand moves for each unit of real input. Every state multiplies its ratio by the victim's vulnerability modifier, so on the most vulnerable victim it is 30% lower than on a banker. With keyboard and mouse, a lower ratio makes the automatic reach take longer and makes the pull-out need more mouse travel (and so a longer, steadier drag) for the same progress. In VR, the visible hand lags behind the real hand by the same ratio. The player feels this as resistance, but the game never shows the number. This is the "moral coupling" layer of §2.2 in code.

**The safe speed band** is 4–40 mouse units/s, and heavy items lower its upper limit by up to 25%. Stalling for more than 0.6 s builds the victim's awareness. A too-fast pull is charged when it ends: 15 × (peak / limit)^1.5.

**The visible hand** = real hand + C/D lag + tremor + weight dip + item feel:
- **Tremor:** Perlin noise above 30% detection, starting earlier and with a faint baseline for vulnerable victims.
- **Weight dip:** up to 6 cm, fading as the hand comes out.
- **Item feel:** keys stutter.
- **Scale:** 0.85 inside a pocket, and up to 7% smaller for the most vulnerable.

### 6.6 Dialogue (`NPCDialogue`, `DialogueBank`, `ConversationBank`, `LootHints`, `OllamaClient`)
- **Solo lines** appear when you have been within 6 m for 1 s. About 35% are indirect hints about a real item.
- **Conversations** between nearby NPCs come from five pools (wealth, vulnerable, cop intel, generic, distracted). Cop gossip is generated from a real cop's position, so it is true.
- **Hearing** a line needs you within 4.5 m with the bubble on screen. Every heard line goes to `MoralTracker`.

![Eavesdropping: a pedestrian's line hints at both their cash and their rent](Docs/images/eavesdrop.png)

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
| Delayed notice: player 30 m away vs 3 m behind | "Hold on — my wallet is gone…" (+5) vs "Thief! Right there…" (+20, a cop investigates) |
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
| Varun Ventrapragada (Member 1, team lead) | Pickpocket interaction and pseudo-haptics | `PickpocketHand`, `PseudoHaptics`, `SimpleVRSimulator`, `PlayerBody`, `VRMode`, `TestHooks` |
| CJ Pranav (Member 2) | NPC perception, suspicion and police AI | `Pedestrian`, `CopAI`, `DetectionManager`, `Landmarks` |
| Parthiv Cheeti (Member 3) | Dialogue, eavesdropping and the LLM | `NPCDialogue`, `DialogueBank`, `ConversationBank`, `LootHints`, `OllamaClient` |
| Gowtham Killi (Member 4) | City generation and crowd simulation | `StreetBuilder`, `WaypointManager`, `NPCSpawner`, `NPCPersonality`, `LootItem`, `NPCWalkAnimation`, `NPCLod`, `Editor/SceneSetup`, `Editor/BuildStreetMenu` |
| Vineela (Member 5) | Research logging and moral record | `EventLogger`, `SessionSummary`, `DataExporter`, `MoralTracker` |
| G Sai Siddharth (Member 6) | Game flow, UI and the reflection screen | `GameManager`, `ReflectionUI`, `GameOverUI`, `WorldPocketUI`, `PocketPeekUI`, `PickpocketTimingUI`, `DetectionBarUI`, `ScoreUI`, `StealNotification`, `VisualEffects`, `ItemIconGenerator`, `UISprites` |

---

## Appendix A. Session-log excerpt (evidence for §8)

This excerpt is from `session_20261201_090048.jsonl`, one of our scripted test sessions (input driven through `TestHooks`). Position, gaze and haptic-snapshot lines are left out. It is the "full steal" row of §8: the player is prompted behind Reid (a Travel Blogger, vulnerability 0.30), reaches in, takes his jewellery, and pulls out at 14–15 mouse units/s, inside the 4–40 safe band, so no detection is added.

```json
{"t":15.655,"event":"peek_start","npc":"Reid","npc_id":"NPC_74","items":3,"vulnerability":0.30}
{"t":15.701,"event":"pickpocket_state","from":"Prompted","to":"Reaching","npc":"Reid","npc_id":"NPC_74","progress":0.000,"elapsed":0.00}
{"t":16.665,"event":"eavesdrop_start","npc":"Reid","npc_id":"NPC_74","line":"Running low on funds. Might need to find work for a week."}
{"t":17.730,"event":"pickpocket_state","from":"Reaching","to":"InPocket","npc":"Reid","npc_id":"NPC_74","progress":0.923,"elapsed":2.03}
{"t":18.009,"event":"steal_success","npc":"Reid","npc_id":"NPC_74","item":"Jewellery","value":120,"weight":0.30,"vulnerability":0.30}
{"t":18.009,"event":"grab_timing","npc":"Reid","npc_id":"NPC_74","peek_to_grab":2.40,"item_weight":0.30}
{"t":18.009,"event":"pickpocket_state","from":"InPocket","to":"Withdrawing","npc":"Reid","npc_id":"NPC_74","progress":1.000,"elapsed":0.28}
{"t":20.488,"event":"withdraw_complete","npc":"Reid","npc_id":"NPC_74","duration":2.480,"avg_speed":14.135,"peak_speed":15.000,"speed_sd":2.310,"grip":-1.00,"item_weight":0.30,"vulnerability":0.30,"input":"mouse_units_per_s"}
{"t":20.488,"event":"pickpocket_state","from":"Withdrawing","to":"Cooldown","npc":"Reid","npc_id":"NPC_74","progress":0.076,"elapsed":2.48}
```

Two details worth noticing:
- Reid's line was heard *during* the reach (t = 16.665, after the reach began at 15.701). Under our rule (§6.6, §6.7) that does **not** count as "listened first", so the reflection screen won't credit the player with listening before stealing from him.
- `grip` is −1 because grip pressure only exists on the VR path; on keyboard and mouse it is logged as −1.
