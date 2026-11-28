# PickpoketVR

A VR pickpocket stealth game built in Unity 6 that combines pseudo-haptic feedback, AI-driven NPCs, moral gameplay mechanics, and behavioral research logging.

## Quick Start

### Prerequisites

- **Unity 6** (6000.0.x) with Universal Render Pipeline
- **VR Headset** (Meta Quest, Valve Index, HTC Vive) OR keyboard+mouse (desktop simulator included)
- **Ollama** (optional, for live NPC dialogue) — [https://ollama.com](https://ollama.com)

### Setup

1. Clone this repo:
   ```bash
   git clone https://github.com/varunventra/PickpoketVR.git
   ```
2. Open the project in Unity 6 (Hub > Open > select folder)
3. Open the scene: `Assets/Scenes/SampleScene.unity`
4. Press Play — the game starts on first keypress (WASD to move, mouse to look)

### Optional: Live NPC Dialogue

```bash
# Install Ollama, then pull a small model:
ollama pull llama3.1:8b
# Start the server (runs on localhost:11434):
ollama serve
```
The game auto-detects Ollama. If not running, it falls back to the pre-generated dialogue bank.

## Controls

| Input | Action |
|-------|--------|
| WASD | Move |
| Mouse | Look around |
| G | Attempt pickpocket / Grab item |
| Shift | Sprint (risky during withdrawal!) |
| Escape | Abort pickpocket attempt |
| R | Retry (after game over) |

In VR: use controller movement + hand tracking for natural pickpocket gestures.

## How It Works

### The Game
Walk through a procedurally generated city block. Approach pedestrians from behind, peek into their pockets, and steal items — but watch out for cops. Each NPC has unique personality, dialogue, and carried items.

### Four Research Layers

1. **Pseudo-Haptic Feedback** — Your virtual hand moves slower than your real hand during theft (C/D ratio < 1), creating the illusion of physical resistance. Anxiety tremor scales with detection risk. Item weight affects withdrawal feel.

2. **AI-Driven NPCs** — 25 pedestrians with unique personalities powered by local LLM (Ollama) or pre-generated dialogue bank. NPCs talk, react to theft, and alert nearby cops.

3. **Moral Dimension** — NPCs have vulnerability profiles. Stealing from vulnerable targets increases haptic resistance. End-of-session reflection shows who you stole from and what you overheard about their lives.

4. **Behavioral Logging** — Position, gaze, timing, target selection, and physiological proxies logged as timestamped JSON for research analysis.

## Project Structure

```
Assets/
  Scripts/
    GameManagement/   GameManager, StreetBuilder
    NPC/              Pedestrian, CopAI, NPCSpawner, LootItem, NPCAnimator
    Player/           PickpocketHand, DetectionManager, PlayerBody, SimpleVRSimulator
    UI/               ScoreUI, GameOverUI, PocketPeekUI, DetectionBarUI, + more
    Editor/           BuildStreetMenu, SceneSetup, NPCPrefabBuilder
  Prefabs/            Pedestrian_0-7, Cop
  LowpolyStreetPack/  Street props and buildings
  Scenes/             SampleScene
```

## Third-Party Assets

| Asset | Source |
|-------|--------|
| LowPolyStreetPack | Unity Asset Store |
| Synty SimplePeople | Unity Asset Store (Synty Studios) |
| Ollama | [ollama.com](https://ollama.com) (optional, free) |

## Unity Packages

| Package | Version |
|---------|---------|
| Universal Render Pipeline | 17.5.0 |
| XR Interaction Toolkit | 3.5.1 |
| OpenXR | 1.17.1 |
| XR Hands | 1.8.1 |
| AI Navigation | 2.0.14 |
| Input System | 1.20.0 |

## Team

Built for IEEE VR 2027 Demo Track submission.

## License

Academic project — not for commercial use.
