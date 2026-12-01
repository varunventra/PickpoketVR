# PickpoketVR — Demo Layout Schematic

## Play Area Requirements

```
┌─────────────────────────────────────────────┐
│                 DEMO BOOTH                   │
│               (3m × 3m min)                  │
│                                              │
│    ┌───────────┐                             │
│    │  VR Play  │  ← Player stands here       │
│    │   Area    │    (1.5m × 1.5m)            │
│    │  (seated  │                             │
│    │   OK)     │                             │
│    └───────────┘                             │
│         │                                    │
│    ┌────┴────┐     ┌──────────────┐          │
│    │ PC/     │─────│ External     │          │
│    │ Laptop  │     │ Monitor      │ ← Spectator│
│    └─────────┘     │ (mirrored)   │   view   │
│                    └──────────────┘          │
└─────────────────────────────────────────────┘
```

## Hardware Requirements

| Component | Specification | Notes |
|-----------|--------------|-------|
| VR Headset | Meta Quest 2/3/Pro, Valve Index, or HTC Vive | OpenXR compatible |
| PC | GPU: GTX 1060+ / RTX 2060+ | URP low-poly, not demanding |
| RAM | 8 GB minimum | Unity 6 baseline |
| External Monitor | Any HDMI/DP display | Mirror VR view for spectators |
| Audio | Headset built-in speakers | NPC dialogue is text-only (no TTS) |
| Play Space | 1.5m × 1.5m minimum | Seated play supported |

## Software Requirements

| Software | Version | Purpose |
|----------|---------|---------|
| Unity 6 | 6000.0.x | Runtime (build standalone) |
| OpenXR Runtime | Latest | VR headset driver |
| Ollama (optional) | Latest | Live NPC dialogue via Llama 3.1 8B |

## Demo Flow (5 minutes)

1. **Intro** (30s) — Facilitator explains: "You're a pickpocket. Walk the streets, steal from pedestrians, avoid cops."
2. **Free Play** (3 min) — Player explores, attempts steals, overhears NPC dialogue
3. **Game Over** (30s) — Detection hits 100%, reflection screen shows moral summary
4. **Debrief** (1 min) — Facilitator explains the pseudo-haptic manipulation and moral coupling

## Network Requirements

- **None** for base game (fully offline)
- **Local only** if using Ollama (localhost:11434, no internet needed)

## Backup Plan

- If VR headset fails: desktop simulator mode (WASD + mouse)
- If Ollama not running: pre-generated dialogue bank auto-activates
- Pre-built standalone executable as backup (no Unity Editor needed)
