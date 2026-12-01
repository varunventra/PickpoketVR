# PickpoketVR — Demo Layout Schematic

> **Built for VR, run on keyboard + mouse for now.** PickpoketVR is designed as a VR experience, and the VR code path (tracked hands, physical reach and pull-out) is in the project. We don't have a headset to test on, so OpenXR is switched off and every demo for now runs with **keyboard and mouse**. The VR booth below is the target layout for when a headset is available.

## Current demo setup (keyboard + mouse)

```
┌─────────────────────────────────────────────┐
│                 DEMO TABLE                   │
│                                              │
│    ┌─────────────┐      ┌──────────────┐     │
│    │   Laptop    │──────│  External    │     │
│    │  keyboard + │ HDMI │  monitor     │ ← Spectator
│    │  mouse      │      │  (mirrored)  │   view
│    └─────────────┘      └──────────────┘     │
│          ↑                                   │
│     Player sits here                         │
└─────────────────────────────────────────────┘
```

| Component | Specification | Notes |
|-----------|--------------|-------|
| PC / laptop | GPU: GTX 1060+ / RTX 2060+ (tested on an RTX 3060 laptop, 6 GB) | URP low-poly, not demanding |
| RAM | 8 GB minimum (tested with 16 GB) | |
| Input | Keyboard + a wired mouse | The pull-out is a mouse drag, so a mouse is needed (not a touchpad) |
| External monitor | Any HDMI/DP display | Mirror the screen for spectators |
| Audio | Not needed | NPC dialogue is text-only (no TTS) |

## Target VR booth (when a headset is available)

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

| Component | Specification | Notes |
|-----------|--------------|-------|
| VR headset | Meta Quest 2/3/Pro, Valve Index, or HTC Vive | OpenXR compatible; enable OpenXR in XR Plug-in Management first. The VR path is untested on hardware |
| Play space | 1.5m × 1.5m minimum | Seated play supported |

## Software Requirements

| Software | Version | Purpose |
|----------|---------|---------|
| Unity 6 | 6000.5.8f1 | Editor, to open or rebuild the project (the standalone build needs no Unity install) |
| OpenXR runtime | Latest | Only for the future VR booth |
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

- If Ollama isn't running: the built-in dialogue bank takes over automatically
- Pre-built standalone executable as backup (no Unity Editor needed)
- A recorded demo video in case the laptop or display fails
