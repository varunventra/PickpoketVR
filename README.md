# PickpoketVR

A first-person pickpocketing game about who you steal from. You work a crowded city block: listen to strangers, slip behind them, reach into their pockets and ease out a wallet slowly enough that they don't feel it. The 75 pedestrians are people, not targets. Some are bankers, some are choosing between rent and groceries, and what they say tells you both what's in their pockets and what it would cost them to lose it.

Built in Unity 6000.5.8f1 (URP 17.5) as a research prototype for the IEEE VR 2027 demo track. It combines **pseudo-haptic feedback**, **NPCs with personalities**, a **moral layer** and **research-grade behaviour logging**.

**Explainer video:** [https://youtu.be/lrvEiKaKjJE](https://youtu.be/lrvEiKaKjJE) · **Project report:** [REPORT.md](REPORT.md) (PDF: [Submission/PickpoketVR_Project_Report.pdf](Submission/PickpoketVR_Project_Report.pdf)), which also rebuilds the project from an empty Unity scene, step by step.

![The fountain plaza at street level](Docs/images/plaza_crowd.png)

| Overhearing a mark | Reading their pocket |
|---|---|
| ![An elderly NPC's speech bubble hints she carries cash she can't afford to lose](Docs/images/eavesdrop.png) | ![The world-space POCKET CONTENTS panel behind a construction worker](Docs/images/city_pocket_prompt.png) |
| **Pulling it out** | **What it cost them** |
| ![Withdraw speed gauge showing STEADY](Docs/images/withdraw_gauge.png) | ![Reflection screen listing each person robbed and what you heard them say](Docs/images/reflection.png) |

---

## Requirements

| | |
|---|---|
| OS | Windows 10/11 (64-bit) |
| Engine | **Unity 6000.5.8f1** with *Windows Build Support* (the version we built and tested on; older versions are in the [Unity download archive](https://unity.com/releases/editor/archive)). The project uses URP 17.5 |
| Input | **Keyboard + mouse**. A VR code path exists, but OpenXR is switched off because the team has no headset to test on |
| Hardware | Tested on an RTX 3060 Laptop (6 GB), i7-11800H, 16 GB RAM: steady frame rate with 78 NPCs |
| Optional | [Ollama](https://ollama.com) for live LLM dialogue. Without it the game uses its built-in dialogue bank |

## Run it

1. Clone the repository:
   ```bash
   git clone https://github.com/varunventra/PickpoketVR.git
   ```
2. In **Unity Hub → Add**, select the cloned `PickpoketVR` folder and open it with Unity 6000.5.8f1. The first import takes a few minutes. Every asset the game needs is already in the repository, so nothing else has to be imported.
3. Open `Assets/Scenes/SampleScene.unity`.
4. Press **Play**, click inside the Game view, and press any key to start.

**To make a standalone build:** File → Build Profiles → select **Windows** → check that `Scenes/SampleScene` is ticked in its Scene List → **Build**, and pick an empty folder. `SampleScene` is the only scene.

**Optional live dialogue:** install Ollama, run `ollama pull llama3.1:8b`, and keep `ollama serve` running before you press Play. The game detects it automatically. If Ollama isn't found, the Console shows `[OllamaClient] Not available — using DialogueBank fallback` and everything still works.

## Controls

| Input | Action |
|---|---|
| **W A S D** | Walk (3 m/s) |
| **Mouse** | Look |
| **Shift** (hold while moving) | Sprint at 5.5 m/s (cops run at 4 m/s). Running is *heard*: pedestrians within 8 m get uneasy, cops within 12 m come to look |
| *walk up behind someone* | Within 3 m and roughly behind them, their **pocket contents** appear and time slows down |
| **G** | Reach into the pocket (the hand moves in by itself; don't walk while it does) |
| **Mouse left/right** | Move your hand over the item you want |
| **G** | Grab it |
| **Drag the mouse DOWN** | Pull your hand out. Keep the gauge on **STEADY**: too slow and they notice, too fast and they feel it (a yank gets you caught). Heavy items need a longer pull |
| **Esc** | Back out of a pocket empty-handed (otherwise releases the cursor) |
| **R** | Try again after being caught |
| Left Alt / Space + mouse | Debug: move the left / right hand by hand |

VR (when OpenXR is enabled): left stick to move, left-stick click to sprint, right stick to snap-turn. You reach and pull back physically with the controller.

## How to play well

- **Listen first.** Lines hint at what people carry ("Pocket's thick today…") and who they are. Overheard cop talk is true: it describes where an officer really is or is going.
- **Don't look strange.** Walking through the crowd is safe. Hovering, staring, standing on top of someone, or loitering behind them builds suspicion. A suspicious pedestrian warns the people around them and tips off the police.
- **Steal and drift.** Victims notice 10–30 s later. If you're gone, they're just confused. If you're standing right there, they point you out.
- **Cops remember.** Escape a chase and that officer knows your face for five minutes.

## What's inside

```
Assets/
  Scripts/
    Player/          PickpocketHand (6-state pickpocket machine), PseudoHaptics, SimpleVRSimulator,
                     PlayerBody, DetectionManager, VRMode, TestHooks
    NPC/             Pedestrian (perception, suspicion, reactions), CopAI, NPCSpawner, NPCPersonality,
                     LootItem, WaypointManager, Landmarks, NPCWalkAnimation, NPCLod
    LLM/             NPCDialogue, DialogueBank, ConversationBank, LootHints, OllamaClient
    GameManagement/  GameManager, MoralTracker, StreetBuilder (editor-time city generator)
    Research/        EventLogger (JSONL), SessionSummary (JSON)
    UI/              ReflectionUI, GameOverUI, WorldPocketUI, PocketPeekUI, PickpocketTimingUI,
                     DetectionBarUI, ScoreUI, StealNotification, VisualEffects, ItemIconGenerator, UISprites
    Editor/          SceneSetup, BuildStreetMenu, DataExporter (menu: PickpoketVR → …)
  Resources/         DialogueBank.json (401 lines: 25 temperaments + vulnerability cues)
  Models/Quaternius/ NPC character models (CC0)
  Synty/, LowpolyStreetPack/, SimpleTownLite/   third-party art (see below)
  Scenes/SampleScene.unity
Docs/
  PickpoketVR_Team_Guide.pdf   work split by role + full technical explanation
  images/                      screenshots used in this README and the report
  src/                         HTML sources of the PDFs (team_guide.html, report.html)
Submission/
  PickpoketVR_Project_Report.pdf  REPORT.md as a PDF
  demo_video_script.md         shot-by-shot script for the demo video (what to record, what to say)
  presentation_guide.md        how the final presentation runs: order, timing, demo, Q&A
  pickpoketvr_abstract.tex     IEEE VR extended abstract (draft)
REPORT.md                      project report: goal, build steps, assets, script-to-GameObject map, tests
```

## Research data

Each session writes two files to `%USERPROFILE%\AppData\LocalLow\DefaultCompany\PickpoketVR\Logs\`:

- `session_<timestamp>.jsonl` holds one event per line, with millisecond timestamps. It covers position and gaze (including whether you looked at a face, torso or pocket), every pickpocket state change, skipped targets, decision times, withdraw speed and steadiness, the lines you actually overheard, NPC and cop reactions, and where each detection point came from.
- `summary_<timestamp>.json` holds attempts, steals, failures, value stolen, average victim vulnerability, value × vulnerability, how often you listened before stealing, seconds spent eavesdropping and stealing, and whether you were caught.

In the editor, **PickpoketVR → Data Export** browses sessions and exports CSV.

## Third-party assets

| Asset | Source | Licence |
|---|---|---|
| Low Poly Street Pack (Dynamic Art) | [Unity Asset Store #67475](https://assetstore.unity.com/packages/3d/environments/urban/low-poly-street-pack-67475) | Asset Store EULA |
| POLYGON – Starter Pack (Synty), one pack that installs `Assets/Synty/PolygonGeneric`, `PolygonStarter` and `SyntyPackageHelper` | [Unity Asset Store #156819](https://assetstore.unity.com/packages/3d/props/polygon-starter-pack-156819) or [Synty Store](https://syntystore.com/products/polygon-starter-pack) | Asset Store EULA / Synty licence |
| Simple Town Lite – Cartoon Assets (Synty) | [Unity Asset Store #43480](https://assetstore.unity.com/packages/slug/43480) | Asset Store EULA |
| 13 character models by Quaternius (downloaded from Poly Pizza) | [Poly Pizza](https://poly.pizza/search/low%20poly%20characters) · [quaternius.com](https://quaternius.com) | CC0 |
| Ollama (optional) | [ollama.com](https://ollama.com) | MIT |

The three Synty / Asset Store packs are included so the project opens directly. They stay under their publishers' licences: don't redistribute them or reuse them outside this project. To rebuild the project from scratch, download them from the links above (REPORT.md §4, Route B). Only Simple Town Lite needs its materials converted to URP.

## Unity packages

URP 17.5.0 · AI Navigation 2.0.14 · Input System 1.20.0 · XR Interaction Toolkit 3.5.1 · OpenXR 1.17.1 · XR Hands 1.8.1. The Unity MCP package (`com.ivanmurzak.unity.mcp`) is a development tool for AI-assisted testing and is not needed to play.

## Team

Varun Ventrapragada (lead: pickpocketing and pseudo-haptics), CJ Pranav (perception, suspicion and police), Parthiv Cheeti (dialogue and eavesdropping), Gowtham Killi (city and crowd), Vineela (research logging and the moral record) and G Sai Siddharth (game flow, UI and the reflection screen). `Docs/PickpoketVR_Team_Guide.pdf` has the full work split. Academic project, not for commercial use.
