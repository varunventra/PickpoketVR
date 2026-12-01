# PickpoketVR - Claude Code Instructions

## Project
- Unity 6 (URP 17.5) VR pickpocket stealth game
- Project doc (source of truth): https://claude.ai/artifact/DtsJ9vqWteEWnAJ6NyAZTM
- Use Unity MCP tools (rql-query, rql-mutate, csharp-exec, screenshot-isolated) to inspect and modify the scene

## Workflow (ALWAYS follow this)

1. **Read HANDOFF.md first** — it has the current state from the last session
2. **Ask before doing** — For every task Varun gives you:
   - Ask clarifying questions to understand exactly what he wants and how
   - Get 100% alignment before writing any code
   - If it's trivial and obvious, just confirm quickly and do it
3. **Do the work** — One task at a time. Cross-check against requirements as you go.
4. **Show and verify** — Screenshot/demonstrate the result. Get Varun's approval before moving on.
5. **Never auto-continue** — Don't silently move to the next task. Wait for Varun's direction.

## /save Command

When Varun says `/save` or when context is running low, use the `save` skill to:
- Write HANDOFF.md with: last session summary, current technical state, decisions made, what's next
- Update memory files with any new lasting preferences or decisions
- This enables seamless continuation in a new chat

## Deliverables (update alongside code as features complete)
- **REPORT.md** — Project report (20% grade). Must include: goal, step-by-step build process, third-party asset links, script-to-GameObject mapping. Must be reproducible.
- **README.md** — GitHub README (20% grade). Setup/run instructions, platform requirements, clear enough for instructor to execute.
- **STORYBOARD.md** — Big picture tracker. Broad checkboxes only.
- **Video** — Explainer YouTube video (20% grade). Step-by-step recreation + demo at end.
- **Presentation** — Each of 6 members presents their contribution (40% grade). Absent = zero.

### Deliverable Tracking Rules
- When a feature is completed, update REPORT.md with: what was added, which scripts attach to which GameObjects, any third-party assets used
- When project structure changes, update README.md with new setup steps
- Log third-party assets at first use (Synty PolygonGeneric, Ollama, etc.)
- Due at least 1 day before presentation

### Submission Info
- **Team size:** 6 members (including Varun)
- **Grading:** Report 20%, Video 20%, GitHub+README 20%, Presentation 40%
- **IEEE VR 2027 demo deadline:** December 7, 2026

## Key Technical Notes
- NPC bodies are 13 Quaternius models (Generic rig) spawned at runtime by NPCSpawner from its serialized model registry; walking is procedural (NPCWalkAnimation, world-space bone rotation). NPCIdlePose / NPCVisualSetup / NPCAnimatorDriver were removed (backup: ../PickpoketVR_cleanup_backup)
- StreetBuilder.Build() is editor-only — scene is pre-built and saved
- XR Origin spawn: (6, 0, 6) — beside fountain
- Deliverables: REPORT.md, README.md, Docs/PickpoketVR_Team_Guide.pdf (source Docs/src/team_guide.html, render with headless Edge --print-to-pdf), Submission/demo_video_script.md, Submission/pickpoketvr_abstract.tex
- Don't claim user-study results anywhere: none have been run
