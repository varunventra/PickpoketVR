# PickpoketVR — Storyboard

> **Project Doc (source of truth):** https://claude.ai/artifact/DtsJ9vqWteEWnAJ6NyAZTM
> **GitHub:** https://github.com/varunventra/PickpoketVR
> **IEEE VR 2027 Demo Deadline:** December 7, 2026

---

## Phase 1: Base Game
> Playable end-to-end: spawn NPCs, walk around, pickpocket, get caught, retry.

- [x] NPC spawning on NavMesh (75 pedestrians + 3 cops)
- [x] Pickpocket state machine (Idle > Prompted > Reaching > InPocket > Withdrawing > Cooldown)
- [x] Detection system + game over + retry
- [x] Player body visible in VR
- [x] Score UI, detection bar, pocket peek, steal notifications

## Phase 2: Pseudo-Haptic Feedback
> Visual tricks that simulate touch/weight/resistance without special hardware.

- [x] C/D ratio controller (virtual hand moves slower than real hand)
- [x] Hand scale distortion during pocket states
- [x] Anxiety tremor based on detection level
- [x] Weight illusion per loot item
- [x] Integration with pickpocket state machine

## Phase 3: NPC Personalities & Dialogue
> NPCs feel like distinct people with backstories, not generic targets.

- [x] Personality system (12 persona types with dedicated models)
- [x] Dialogue bank with moral weight (solo thoughts that create dilemmas)
- [x] Ollama local LLM integration (optional, with fallback)
- [x] Dialogue triggers + world-space UI
- [x] Eavesdrop mechanic (hear nearby NPC dialogue)
- [x] NPC-to-NPC conversations (alternating speech bubbles with intel)
- [x] Theft reaction + social spreading (victim warns nearby, cops alerted)
- [x] NPC memory (remembers seeing player lurking)
- [x] Cop LOS escape + lurker memory + reasoning
- [x] Unique NPC names + IDs, indirect loot hints consistent with what NPCs carry
- [x] Sprint (heard by pedestrians/cops), 5-minute cop memory, suspicious pedestrians warn others + back away
- [x] Suspicion only from strange behaviour (strangeness model, personal space, distracted NPCs, innocent cap for cops)
- [x] Steal and drift: victims notice 10–30 s later; point at you only if you're still close
- [x] Cops patrol main roads and announce real destinations; overheard cop gossip is true
- [ ] NPC idle animation (breathing/sway when standing still)

## Phase 4: Moral Dimension
> Make the player feel the weight of their choices.

- [x] Vulnerability profiles affecting loot and visual cues
- [x] Haptic-moral coupling (harder to steal from vulnerable people — ~30% resistance, baseline tremor)
- [x] Desktop mouse pull-back withdraw with speed gauge
- [x] End-of-session reflection UI (heard lines, full pockets, honest listened-first)
- [x] Internal moral scoring (research data)

## Phase 5: Behavioral Data Logging
> Capture player behavior for research analysis.

- [x] Event logger (timestamped JSON lines)
- [x] Session summary (aggregated stats)
- [x] Data export (editor tool)
- [x] Multi-layer logging: haptic, timing, dialogue metadata, NPC reactions, alert propagation, detection source attribution
- [x] NPC ids, roster, real gaze target, skipped targets, withdraw speed, cop states

## Phase 6: Polish & Submission

- [x] Visual effects (particles, vignette, cop siren)
- [ ] VR hardware testing *(BLOCKED — needs physical headset; KBM is primary for now)*
- [x] Doc-conformance pass (all doc mismatches fixed + play-tested)
- [x] 13 Quaternius NPC models (12 personas + cop) with procedural walk
- [x] Project folder cleanup (dead code, old screenshots, unused assets → backup folder outside the repo)
- [x] IEEE VR extended abstract (false playtest claims removed; numbers corrected)
- [x] REPORT.md, README.md, Team Guide PDF (work split + technical deep dive), video script
- [ ] Demo video recording (script ready: Submission/demo_video_script.md)
- [x] Presentation slides (deck artifact + Submission/presentation_guide.md)
- [x] Report PDF with cover/contents (Docs/src/build_report_pdf.py); Setup Scene rebuild verified
- [x] Report fixes from independent review (15/20): assets, manual Setup Scene steps, city layout, code excerpts, 8 editor screenshots, log appendix; propagated to README, Team Guide, deck, video script, presentation guide, abstract
- [ ] Final commit & push

---

## Decisions Log

| Date | Decision | Why |
|------|----------|-----|
| 2026-11-28 | Blend all 4 layers (LLM + haptics + moral + logging) | IEEE VR quality requirement |
| 2026-11-28 | Use Ollama local + pre-generated dialogue bank | No paid API credits constraint |
| 2026-11-28 | Pseudo-haptics via visual tricks only | No special hardware needed |
| 2026-11-30 | Quaternius models + procedural walk (world-space bone rotation) | Humanoid retargeting broke on these rigs |
| 2026-12-01 | Keyboard + mouse primary, OpenXR off | No headset available |
| 2026-12-01 | Mouse pull-back withdraw, sprint, cop memory (now 5 min per doc), indirect loot hints | Varun's choices for doc mismatches |
| 2026-12-01 | Keep stricter pocket zone (±50° of behind) | Varun: deliberate deviation, documented |
| 2026-12-01 | Team Guide uses role placeholders (Member 1 = Varun, lead) | Names filled in later |
| 2026-12-01 | Skip student + parent-with-child personas | Varun: ignore |
| 2026-12-01 | Repo public until after the presentation, art packs left in | Varun, aware of the licence issue |
| 2026-12-01 | Every fix must be reflected in all deliverable documents | Varun |
