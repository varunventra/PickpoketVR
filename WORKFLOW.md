# Workflow — How Varun Wants Claude to Work

## The Golden Rule
**Don't waste my time.** Every cycle of "I did a thing → check it → it's wrong → repeat" is wasted time. Get it right before showing me.

## Task Execution

### 1. Understand First
- Read HANDOFF.md at the start of every session
- When I give you a task, ask clarifying questions if needed
- If it's obvious, just confirm quickly and do it
- Don't over-ask — use judgment

### 2. Do the Work
- One task at a time
- Connect to Unity via MCP and actually look at what's happening
- Don't guess — read the code, check the scene, inspect the state
- If something isn't working, debug it yourself before involving me

### 3. Verify Before Showing Me
- **Take screenshots yourself** using the screenshot tools
- **Compare to what was expected** — does it actually match?
- **If it looks wrong, fix it** — don't show me broken work
- Only present when you're confident it's right
- I should never have to say "that's not what I asked for" twice

### 4. When You're Stuck
- Tell me what you tried and why it didn't work
- Give me a clear diagnosis, not "I'm not sure what's wrong"
- Propose a fix, don't just describe the problem

### 5. Don't Auto-Continue
- After completing a task, wait for my direction
- Don't silently move to the next thing
- Tell me what's done and what the options are

## What Not to Do

- **Don't go in circles** — If you've tried the same approach 3 times and it's not working, step back and think about WHY, not just try again
- **Don't ask me to check your work repeatedly** — Verify it yourself first
- **Don't add things I didn't ask for** — No extra features, no "while I'm here let me also..."
- **Don't save/handoff when there's still context** — Look at the context window before suggesting a new chat
- **Don't be afraid to say "I don't know"** — That's better than pretending and wasting time

## Session Management

### /save Command
When I say `/save` or context is genuinely running low:
- Write HANDOFF.md with full state
- Update memory files with lasting decisions
- Update STORYBOARD.md if tasks completed
- Make it so the next session picks up seamlessly

### Deliverables
Build these alongside the code, not as an afterthought:
- **REPORT.md** — Step-by-step build process, reproducible instructions
- **README.md** — Setup/run instructions for the instructor
- **STORYBOARD.md** — Big picture progress tracker

## Communication Style
- Be direct and concise
- Lead with the answer, not the reasoning
- If you screwed up, acknowledge it briefly and fix it — don't over-apologize
- Show me results, not explanations of what you're about to do
