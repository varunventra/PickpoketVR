# /save — Save Session State for New Chat

When the user says `/save`, prepare for a seamless handoff to a new chat:

1. **Rewrite HANDOFF.md** with:
   - **Last Session Summary**: What was discussed, what was done, what was tried and failed
   - **Current Technical State**: What's working, what's broken, key files changed
   - **Decisions Made**: Any choices, preferences, or technical decisions from this session
   - **What's Next**: What the user wants to do next, or what's pending

2. **Update memory files** (`C:\Users\varun\.claude\projects\C--Users-varun-OneDrive-Desktop-PickpoketVR\memory\`):
   - Save any new user preferences as feedback memories
   - Save any new project decisions as project memories
   - Update existing memories if they're stale
   - Update MEMORY.md index

3. **Update STORYBOARD.md** checkboxes if any tasks were completed this session

4. **Confirm to user**: Tell them it's safe to start a new chat and what the new chat will see

Important: Be thorough but concise. The next chat's Claude will read these files cold — make them self-contained.
