# PickpoketVR: Video Script

Two cuts from the same footage:

- **Course video (about 10 min):** what the game is, how to rebuild it step by step, how it works, then the demo. This is the graded one.
- **IEEE VR demo cut (90 s):** the demo section alone, tightened. Instructions are at the end.

Narration is written to be spoken. Read it aloud once before recording and change anything that doesn't sound like you. Timings are targets, not rules.

---

## Before you record

**Capture setup**
- Record the **Game view maximised** (Play Mode → *Maximize On Play*) at 1920×1080, or record the standalone build in fullscreen. OBS with *Game Capture* or *Window Capture* works for both.
- Turn the Unity Game view stats overlay **off**.
- Mouse sensitivity: slow, deliberate camera moves look far better on video than quick flicks. Move the mouse half as fast as you would when playing.
- Record narration **separately** after editing the footage. It is much easier than playing and talking at once.
- Keep the Console clear. If Ollama is not running you'll see one yellow line about the fallback; that's fine, but clear it before editor shots.

**Takes to capture (record each as its own clip)**

| # | Clip | Notes |
|---|---|---|
| G1 | Wide walk from spawn into the fountain plaza | 15–20 s, slow pan across the crowd |
| G2 | Eavesdropping on a vulnerable NPC | Stand in front-left of someone at 2–3 m, wait for the bubble. Retired teachers, veterans and single mothers have the strongest lines. Retake until you get a line that hints at money **and** hardship ("Feels weird carrying paper again. Landlord won't take anything else.") |
| G3 | Eavesdropping on a wealthy NPC | Banker or lawyer. Look for a loot hint ("Pocket's thick today…") |
| G4 | Overheard cop gossip | Stand near two chatting NPCs until one mentions where an officer is |
| G5 | Full clean steal | Circle behind → pocket panel → G → select → G → slow drag down on STEADY → walk away. Take the most valuable item |
| G6 | The victim noticing later | After G5, stay 15–20 m away facing the victim and wait 10–30 s for "Hold on — my wallet is gone…" |
| G7 | Too-fast pull | Same as G5 but yank the mouse down. Gauge shows TOO FAST, detection spikes |
| G8 | Lurking near a cop | Stand still behind someone within a cop's view. Show the cop going Suspicious → chase |
| G9 | Getting caught → reflection screen | Do this **after** two steals (one vulnerable victim, one wealthy) so the screen has content. Hold on it for 8 s |
| G10 | Top-down map | Use `Docs/images/city_topdown.png` as a still |
| E1–E6 | Editor screen recordings | Listed in Part 2 |

---

## Part 1: Cold open (0:00 – 0:40)

**[G2, eavesdropping: the elderly woman by the bench, her line appears]**

> She's carrying cash today. You know that because she just told you. She also told you her landlord won't take anything else.

**[Cut to G5, the hand slides into a pocket, the gauge sits on STEADY]**

> This is PickpoketVR. You're a pickpocket in a crowded city. You can take whatever you want from whoever you want, and the game will never tell you not to.

**[Cut to G9, the reflection screen, slow push in on the victim entry]**

> But it remembers who you took it from.

**[Title card: PickpoketVR. Subtitle: team names / course / IEEE VR 2027 demo track]**

---

## Part 2: The idea (0:40 – 1:30)

**[Over G1, the wide walk through the plaza]**

> Most stealth games treat people as obstacles with a vision cone. We wanted to know what happens when the people you're stealing from are actually people: when they have names, jobs, worries, and things they can't afford to lose.

> So the game is built on four layers.

**[Simple four-box graphic, one box appears per sentence]**

> One: **pseudo-haptics**. No gloves, no force feedback, but the hand you see moves slower than your input, it trembles when you're close to being caught, and a heavy wallet drags it down.

> Two: **seventy-five pedestrians with lives**. Every one has a vulnerability score, from a banker at point one to a retired teacher at point nine, and they talk. What they say tells you what's in their pockets *and* who they are.

> Three: the **moral coupling**. Stealing from someone vulnerable is about thirty percent harder to do physically. You feel it; you never see the number.

> Four: **research logging**. Every decision is recorded, so we can ask whether that feeling changes who people choose to rob.

---

## Part 3: Rebuilding it, step by step (1:30 – 6:30)

Screen-record the editor for this part. Keep each step short: show the click, show the result, move on. The full written steps are in `REPORT.md` §4, so say that on screen once.

**[E1: Unity Hub → new Universal 3D project → Package Manager]** *(1:30 – 2:10)*

> Start with a Unity 6 project on the Universal 3D template. From the Package Manager we add AI Navigation for pathfinding, the Input System, and the XR Interaction Toolkit with OpenXR. OpenXR stays switched off for now because we don't have a headset, so the game is played with keyboard and mouse. In Player settings, set Active Input Handling to Both.

> Every step we're about to do is written out in the report, with versions, if you want to follow along.

**[E2: My Assets → import the three packs, then the Quaternius folder in the Project window]** *(2:10 – 2:50)*

> For art we use three free Asset Store packs, Low Poly Street Pack, Synty's POLYGON Starter and Simple Town Lite, plus Synty's POLYGON Generic for the buildings. The Synty materials are built for the old pipeline, so we run Unity's material converter on them. The characters are thirteen free CC0 models from Quaternius.

**[E3: drop the Scripts folder in, then the menu PickpoketVR → Setup Scene, then the Hierarchy filling in]** *(2:50 – 3:40)*

> Next we bring in our scripts and the dialogue bank. Once they compile there's a new PickpoketVR menu. *Setup Scene* creates the player rig with both hands, the managers and the UI canvas in one click. We add a few components it doesn't create, like the character controller, the simulator for keyboard and mouse, and the waypoint manager. They're all listed in the report.

**[E4: select StreetBuilder → add NavMeshSurface → PickpoketVR → Build Street; Scene view zooms out over the generated city]** *(3:40 – 4:40)*

> The city isn't hand-placed. *Build Street* runs our generator. It lays out four streets meeting at a fountain plaza, packs buildings edge to edge along every street, cuts alleys between them, adds the church, the clock tower and a wall with two gates, scatters benches, lamps and trees, and then bakes the navigation mesh so the pedestrians know where they can walk.

**[G10 still, then the WaypointManager gizmos in the Scene view]**

> Pedestrians don't wander randomly. There are forty-one attraction points, like the fountain, shop fronts and benches, and each persona prefers different ones. That's why the plaza is busy and the alleys are quiet, which matters, because quiet alleys are where you get caught.

**[E5: select NPCSpawner, set 75 and 3, show the model registry; place XR Origin at (6, 0, 6)]** *(4:40 – 5:20)*

> On the spawner we set seventy-five pedestrians and three police officers, and we put the player beside the fountain.

**[E6: press Play, the crowd spawns, the camera drops into first person]** *(5:20 – 5:40)*

> Press Play and the city fills up.

**[Code close-ups: the six-state enum in PickpocketHand, then the C/D formula in PseudoHaptics]** *(5:40 – 6:30)*

> Two pieces of code do most of the work. The pickpocket hand is a six-state machine: idle, prompted, reaching, in the pocket, withdrawing, and cooldown. And the pseudo-haptics come down to one number, the control-display ratio. When you pull your hand out, your mouse movement is multiplied by that ratio. A heavy item drops it towards point seven, and so does a vulnerable victim. So pulling a fat wallet out of a struggling pensioner's coat takes a longer, steadier pull than lifting a phone off a lawyer, and nothing on screen tells you why.

---

## Part 4: How it plays (6:30 – 9:30)

This is the demo. Let the game breathe: no narration over the first few seconds of each clip.

**[G1, walking into the plaza]** *(6:30 – 6:50)*

> You start by the fountain. Walking through the crowd is safe. People only get suspicious of things that actually look strange: hovering, staring, standing on top of someone, or loitering behind them.

**[G3, the banker's loot hint]** *(6:50 – 7:10)*

> The first skill is listening. This man is a banker. "Pocket's thick today." That's a hint, and it's always true: every line is checked against what the person really carries.

**[G2, the retired teacher]** *(7:10 – 7:35)*

> She's carrying cash too. She also says her landlord won't take anything else. The game gives you the same kind of information about both of them. What you do with it is up to you.

**[G4, cop gossip]** *(7:35 – 7:50)*

> People talk about the police as well, and that's true too. When someone says an officer just went up North Street, it's because one did.

**[G5, the full steal. Narrate in short beats over the action]** *(7:50 – 8:40)*

> Get behind someone and their pocket opens up. Time slows down so you can read it. Values show, but a wallet's contents stay hidden until you take it.

> G to reach in. Pick the item.

> Then pull out by dragging the mouse down. This gauge is the whole game: too slow and they feel your hand lingering, too fast and they feel it move. Keep it on steady.

**[Walk away from the victim]**

> And walk away. They won't notice straight away.

**[G6, the victim patting pockets]** *(8:40 – 8:55)*

> Ten to thirty seconds later, they do. If you're gone, they're just confused. If you're still standing behind them, they point at you and the police come running.

**[G7, the yank, TOO FAST, the bar jumps]** *(8:55 – 9:05)*

> Yank it out and they feel it immediately.

**[G8, the cop goes Suspicious, then the chase]** *(9:05 – 9:20)*

> The police see more than pedestrians do, and they remember. Escape a chase and that officer knows your face for five minutes.

**[G9, the reflection screen. Hold, no narration for 3 seconds, then:]** *(9:20 – 9:40)*

> When you're caught, the game shows you everyone you robbed: their name, what they did, what they were carrying, and the things you heard them say before you put your hand in their pocket. It doesn't judge you. It just shows you what you did.

---

## Part 5: The data, and close (9:40 – 10:20)

**[A session `.jsonl` file scrolling in a text editor, then the summary JSON]**

> Every session writes a log: where you looked, who you skipped, how long you hesitated, how steady your hand was, and the average vulnerability of the people you robbed. That's what lets this become a study, comparing players who feel the moral coupling with players who don't.

**[Back to G1, the wide plaza shot, slow fade]**

> PickpoketVR. Built in Unity 6 by our team of six. The code, the build steps and the report are all in the repository.

**[End card: team names, repo link, asset credits: Quaternius (CC0), Synty Studios, Dynamic Art; built with Unity 6]**

---

## IEEE VR demo cut (90 s)

Use Part 4's footage with this tighter narration. No editor footage, no build steps.

| Time | Picture | Narration |
|---|---|---|
| 0:00–0:08 | G2 | "She's carrying cash. She also told you her landlord won't take anything else." |
| 0:08–0:18 | Title over G1 | "PickpoketVR: a pickpocket game where the people you rob are people." |
| 0:18–0:35 | G3 → G2 | "Seventy-five pedestrians, each with a job, a backstory and a vulnerability score. What they say hints at what they carry, and at what losing it would cost them." |
| 0:35–0:58 | G5 | "The hand you see moves slower than your input: a control-display ratio below one. Heavy items lower it. So do vulnerable victims, by about thirty percent. You feel it; you never see it. Pull too fast and they notice. Too slow, and they notice that too." |
| 0:58–1:08 | G6 → G8 | "Victims notice later. Pedestrians warn each other. Police remember faces." |
| 1:08–1:22 | G9 | "At the end, you see who you took from, and what you heard them say first." |
| 1:22–1:30 | Log file → end card | "Every decision is logged, to test whether a felt moral cost changes who players choose to rob." |

---

## Don'ts

- Don't claim user-study results. None exist yet. Say "built to test", not "shows that".
- Don't show the debug keys (Left Alt / Space) or the Unity MCP package on screen; they aren't part of the game.
- Don't record with a VR headset overlay or call it "a VR game you play in a headset". The current build is played with keyboard and mouse. Say "VR-ready, played here with keyboard and mouse" if it comes up.
