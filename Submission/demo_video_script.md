# PickpoketVR — Explainer Video: Shooting Script

**What the brief asks for:** a video that lets anyone re-create the project by following it step by step, with a demo of the game at the end.

So the video has two halves:
1. **Build it** (about 7 min): a screen recording of the Unity Editor, rebuilding the project from an empty Unity project. It follows the same numbered steps as REPORT.md §4, so the report and the video match.
2. **Play it** (about 4 min): the finished game.

**Target length:** 11–12 minutes. Upload to YouTube (Unlisted is fine) and paste the link into the top of REPORT.md and README.md.

**How to use this script.** Every scene has three parts:
- **SCREEN:** what the viewer sees.
- **DO:** exactly what you click or press while recording.
- **SAY:** the narration, word for word. Change any wording that doesn't sound like you.

Record the screen first (no talking), then record the narration separately while watching the footage, then put them together. This is far easier than talking while you click.

---

## 0. Before you record (one time)

**Software**
- **OBS Studio** (free, obsproject.com). Add a **Display Capture** source, set the output to 1920×1080 at 30 fps, and set the recording format to MP4.
- For editing: **DaVinci Resolve** (free), **CapCut** or **Clipchamp** (built into Windows). Any of them can cut clips, add a voice track and add text titles.
- A headset microphone or phone earbuds for narration. Record in a quiet room; laptop microphones pick up fan noise.

**Prepare the material for half 1 (Build it)**
1. Create a **new, empty folder** for the rebuild, for example `Desktop\PickpoketVR_Rebuild`. You will make a fresh Unity project there on camera.
2. Add the three free packs (Low Poly Street Pack, POLYGON Starter Pack, Simple Town Lite) to your Unity account and download them beforehand (Package Manager → My Assets → Download), so importing on camera is quick.
3. Keep the main `PickpoketVR` project folder open in File Explorer. You'll copy `Assets/Scripts`, `Assets/Resources` and `Assets/Models/Quaternius` from it.
4. In Unity, use a clean layout: **Window → Layouts → Default**. Make the editor full screen.

**Prepare the material for half 2 (Play it)**
1. Open the main `PickpoketVR` project and `SampleScene`.
2. In the Game view's top bar, set **Play Focused** / **Maximize On Play** so the game fills the screen. Turn **Stats** off.
3. Move the mouse **slowly** while recording gameplay, about half your normal speed. Fast flicks look awful on video.
4. Never press Left Alt or Space during the demo (those are debug keys).

**Long waits** (package installs, imports, Build Street, the first compile): keep recording, then cut them in editing or speed them up 8×. Put a small text label on screen, such as "Importing… (sped up)".

---

# HALF 1 — BUILD IT (Unity Editor screen recording)

### Scene 1 · Title and the idea · 0:00–0:45
**SCREEN:** Title card "PickpoketVR", then gameplay footage from half 2 (the plaza crowd), so there's something to look at from the first second.
**DO:** Nothing to record here; this is assembled in editing from your half-2 clips.
**SAY:**
> This is PickpoketVR, a first-person pickpocketing game built in Unity 6 by our team of six.
>
> You walk through a crowded city, listen to strangers, slip behind them and pull things out of their pockets slowly enough that they don't feel it. But the people you rob aren't targets, they're people. Some are bankers. Some are deciding between rent and groceries. And stealing from the vulnerable ones is physically harder. You feel it in the hand, but the game never tells you why.
>
> In this video we'll rebuild the whole project from an empty Unity project, step by step, and then play it. Every step is also written in our project report, with links to all the assets.

### Scene 2 · Create the project · 0:45–1:30
**SCREEN:** Unity Hub.
**DO:**
1. Unity Hub → **New project** → editor version **6000.5.8f1** → pick **Universal 3D** → name it `PickpoketVR` → location: your rebuild folder → **Create project**.
2. Cut the wait. When the editor opens, go to **Window → Package Manager → Unity Registry**.
3. Search for and install **AI Navigation**, **Input System**, **XR Interaction Toolkit**, **OpenXR** and **XR Hands**. Click "Yes" on the Input System restart prompt.

**SAY:**
> Step one. In Unity Hub we create a new project with the Universal 3D template, so we get the Universal Render Pipeline.
>
> From the Package Manager we add AI Navigation, which we use for NPC pathfinding; the Input System; and the XR Interaction Toolkit with OpenXR and XR Hands, for the VR version. We don't have a headset, so we play with keyboard and mouse, but the VR code path is already in the project.

### Scene 3 · Project settings · 1:30–2:10
**SCREEN:** Project Settings window.
**DO:**
1. **Edit → Project Settings → Player → Other Settings → Active Input Handling → Both.** Accept the restart.
2. **XR Plug-in Management**: show that **OpenXR is unticked**.
3. **Graphics → Always Included Shaders**: increase the size by one and pick **Universal Render Pipeline/Particles/Unlit**.

**SAY:**
> Three settings. Active Input Handling goes to "Both", because our gameplay reads Unity's classic input. OpenXR stays off until you have a headset. And we add the URP particle shader to Always Included Shaders, so the steal effect works in a build.

### Scene 4 · Import the art · 2:10–3:10
**SCREEN:** Package Manager → My Assets, then File Explorer next to Unity.
**DO:**
1. **My Assets** → select **Low Poly Street Pack** → **Import** → import everything. Do the same for **POLYGON Starter Pack** and **Simple Town Lite**. Cut the import waits.
2. In the Project window, open `Assets/Synty` and show the three folders the POLYGON Starter Pack installed: `PolygonGeneric`, `PolygonStarter`, `SyntyPackageHelper`.
3. Drag a Simple Town Lite prefab (for example `PizzaShop`) into the scene: it is pink. Select `Assets/SimpleTownLite/Materials` → **Edit → Rendering → Materials → Convert Selected Built-In Materials to Current SRP**. Show it turning normal, then delete the prefab from the scene.
4. In File Explorer, copy `Assets/Models/Quaternius` from the main project into the new one. Click one FBX (for example `Suit`) and show **Rig → Animation Type: Generic** in the Inspector.

**SAY:**
> Step two is the art. From the Asset Store we import three free packs: the Low Poly Street Pack for trees, benches and lamps; Synty's POLYGON Starter Pack, which gives us the building shells, café props and the city wall; and Simple Town Lite for the shop fronts and the vans. The links are at the start of our report.
>
> Simple Town Lite is the only pack made for Unity's old render pipeline, so its buildings show up pink. Unity's material converter fixes that in one click. The other two packs need nothing.
>
> The characters are thirteen free models by Quaternius, which we downloaded from Poly Pizza. They're public domain, so they're included in our repository. Their rig type is Generic.

### Scene 5 · Add our scripts · 3:10–3:50
**SCREEN:** File Explorer, then Unity's Project window.
**DO:**
1. Copy `Assets/Scripts` and `Assets/Resources` from the main project into the new one.
2. Switch to Unity and let it compile (cut the wait).
3. Point the mouse at the new **PickpoketVR** menu in the menu bar and open it, showing *Setup Scene*, *Build Street* and *Data Export*.
4. Briefly expand the `Scripts` folder to show the sub-folders: GameManagement, LLM, NPC, Player, Research, UI, Editor.

**SAY:**
> Step three. We copy in our forty scripts and the dialogue bank: four hundred lines of NPC speech. The scripts are organised by system: game management, dialogue, NPCs, the player, research logging and UI.
>
> Once they compile, there's a new PickpoketVR menu. We'll use two of its commands to build the whole scene.

### Scene 6 · Setup Scene: attach the scripts · 3:50–5:10
**SCREEN:** Unity Editor, Hierarchy visible.
**DO:**
1. **File → New Scene → Basic (URP)** → **Ctrl+S** → save as `Assets/Scenes/SampleScene.unity`.
2. **PickpoketVR → Setup Scene**.
3. Expand **XR Origin** in the Hierarchy and click it. Show its Inspector components: Character Controller, SimpleVRSimulator, PlayerBody.
4. Click **Right Hand Controller**. Show **PickpocketHand** in the Inspector.
5. Expand **--- Managers ---** and click through GameManager, NPCSpawner (pause on it: show Pedestrian Count 75, Cop Count 3 and the Model Registry with 13 entries), PseudoHaptics and EventLogger.
6. Expand **--- UI ---** and show its children.

**SAY:**
> Step four is where the scripts get attached. We save a new scene, then run PickpoketVR, Setup Scene. It creates every object the game needs and attaches the right script to each one. Here's what went where.
>
> The XR Origin is the player. It gets a Character Controller for collisions, SimpleVRSimulator for keyboard-and-mouse movement, and PlayerBody for the visible hands. Each hand controller gets PickpocketHand, the state machine that does the stealing.
>
> Under Managers: GameManager runs the game and the score. DetectionManager is the "how close am I to getting caught" meter. NPCSpawner will spawn seventy-five pedestrians and three police officers; this list is its model registry, the thirteen character models. PseudoHaptics controls how the hand feels. MoralTracker remembers who you robbed and what you heard them say. EventLogger and SessionSummary write the research data.
>
> Under UI are the detection bar, the score, the steal pop-up, the game-over screen and the pickpocket speed gauge. Every one of these scripts builds its own interface when the game starts.
>
> If you'd rather do it by hand, the report explains each of these parts and how to build it yourself, component by component.

### Scene 7 · Build Street: generate the city · 5:10–6:20
**SCREEN:** Scene view, zoomed out.
**DO:**
1. Click **StreetBuilder** in the Hierarchy.
2. **PickpoketVR → Build Street.** Cut or speed up the wait.
3. Orbit the Scene view slowly: from above, then down to street level at the fountain plaza, along a street, then the church and the clock tower.
4. Click **StreetBuilder** again and show that a **NavMesh Surface** component is now on it. Turn on the AI Navigation gizmo so the blue NavMesh shows on the streets.
5. Click **WaypointManager**.
6. **Ctrl+S.**

**SAY:**
> Step five: the city. We didn't place it by hand. PickpoketVR, Build Street, runs our generator.
>
> It lays four streets out from a fountain plaza and packs buildings edge to edge along every street, measuring each one so there are no gaps or overlaps. It cuts alleys between them, adds the church and the clock tower, walls the block with two gates, and scatters benches, lamps and trees.
>
> Then it adds a NavMesh Surface and bakes the navigation mesh: this blue area is where pedestrians can walk.
>
> The WaypointManager gives the crowd forty-one places to go, like the fountain, the shop fronts and the benches, and each kind of person prefers different ones. That's why the plaza is busy and the alleys are quiet, which matters, because quiet alleys are where you get caught.
>
> Save the scene.

### Scene 8 · Press Play: it runs · 6:20–7:00
**SCREEN:** Game view + Console.
**DO:**
1. Press **Play**, click into the Game view, and press any key.
2. Show the Console line `[NPCSpawner] Spawned 75/75 pedestrians + 3/3 cops`.
3. Walk forward into the crowd for a few seconds.
4. Stop Play.
5. **File → Build Profiles** → select **Windows** → show `Scenes/SampleScene` ticked in its Scene List (if it isn't: **Scene List** → **Add Open Scenes**). Hover over **Build**, but don't build on camera. Close the window.

**SAY:**
> Press Play.
>
> When the game starts, the spawner adds the rest of the scripts by itself: every pedestrian gets its AI, its walk animation and its dialogue, and the three police officers get the police AI. Seventy-five pedestrians and three cops. That's the whole project rebuilt. To make an executable: File, Build Profiles, check our scene is in the list, and Build.
>
> Now let's play it.

---

# HALF 2 — PLAY IT (gameplay recording in the main project)

Record each scene below as its own take, and retry until you get a good one. Dialogue is random, so a scene may take a few attempts.

### Scene 9 · The crowd · 7:00–7:25
**DO:** Press Play. Walk slowly from the fountain into the plaza and pan across the crowd.
**SAY:**
> You start beside the fountain. Walking through the crowd is safe. People only grow suspicious of things that actually look strange: hovering, staring, standing on top of someone, or loitering behind them.

### Scene 10 · Listening · 7:25–8:15
**DO:**
1. Find an older pedestrian (retired teacher or veteran, usually slow and by the benches). Stand **2–3 m in front of them and slightly to one side**, facing them, and wait for their speech bubble. Retake until you get a line about money *and* hardship, like "Feels weird carrying paper again. Landlord won't take anything else."
2. Then find a suited pedestrian (banker or lawyer) and wait for a hint like "Pocket's thick today."
3. If you can, stand near two NPCs talking and catch one mentioning a police officer.

**SAY:**
> The first skill is listening. This man is a banker: "Pocket's thick today." That's a real hint. Every line is checked against what the person actually carries, so the game never lies to you.
>
> She's carrying cash too. She also says her landlord won't take anything else. The game gives you the same kind of information about both of them. What you do with it is up to you.
>
> People gossip about the police as well. When someone says an officer just went up North Street, it's because one did.

### Scene 11 · A clean steal · 8:15–9:15
**DO:**
1. Circle around behind a pedestrian and walk close behind them until the **POCKET CONTENTS** panel appears.
2. Press **G**. Keep still while the hand reaches in.
3. Move the mouse left/right to the most valuable item. Press **G**.
4. Drag the mouse **down slowly and steadily**; keep the gauge on **STEADY**.
5. When the "+$" pop-up appears, walk away calmly.

**SAY** (in short beats over the action):
> Get behind someone and their pocket opens up. Time slows down so you can read it. You see what things are worth, but a wallet's contents stay hidden until you take it.
>
> G to reach in. Choose the item. G to grab.
>
> Now pull out by dragging the mouse down. This gauge is the whole game. Too slow, and they feel your hand lingering. Too fast, and they feel it move. Keep it on steady.
>
> And walk away.

### Scene 12 · Why it feels different · 9:15–9:45
**DO:** Do a second steal, this time from a **vulnerable** person (an older or tired-looking NPC). Pull at the same speed as before so the hand visibly moves more slowly.
**SAY:**
> Here's the part you don't see. The hand on screen moves slower than your mouse: that's a control-to-display ratio below one. A heavy item lowers it. So does a vulnerable victim, by about thirty percent. Pulling a wallet out of a struggling pensioner's coat takes a longer, steadier pull than lifting a phone from a lawyer, and nothing on screen tells you why. You just feel it.

### Scene 13 · They notice · 9:45–10:10
**DO:** After a steal, stop about **15–20 m away**, turn to face the victim, and wait 10–30 seconds until they react ("Hold on — my wallet is gone…").
**SAY:**
> Victims don't notice straight away. Ten to thirty seconds later, they do. If you're gone, they're just confused. If you're still standing behind them, they point at you, and the police come running.

### Scene 14 · Getting caught · 10:10–10:40
**DO:**
1. Find a cop. Stand **still right behind a pedestrian** where the cop can see you. The cop turns to you and starts chasing.
2. Let them catch you, or yank a pull-out too fast. Either way the detection bar fills.

**SAY:**
> The police see further than pedestrians, and they remember. Stand still behind someone in front of a cop and they'll come for you. Escape, and that officer knows your face for five minutes.

### Scene 15 · The reflection screen · 10:40–11:10
**DO:** Do this take **after two steals: one from a vulnerable person and one from a wealthy person**. Get caught and hold on the reflection screen for 8 seconds without moving.
**SAY** (leave three seconds of silence first):
> When you're caught, the game shows you everyone you robbed: their name, what they did for a living, what they were carrying, and the things you heard them say before you put your hand in their pocket. It doesn't judge you. It just shows you what you did.

### Scene 16 · Data and close · 11:10–11:45
**DO:**
1. Open File Explorer at `%USERPROFILE%\AppData\LocalLow\DefaultCompany\PickpoketVR\Logs`.
2. Open the newest `session_….jsonl` in Notepad and scroll slowly.
3. Open the matching `summary_….json`.
4. End on a slow shot of the plaza.

**SAY:**
> Every session writes a log: where you looked, who you skipped, how long you hesitated, how steady your hand was, and how vulnerable the people you robbed were. That's what turns this game into a study: comparing players who feel the moral cost with players who don't.
>
> PickpoketVR. The full step-by-step build, every asset link and the code are in our report and our GitHub repository. Thanks for watching.

**End card (add in editing):**
- the team members' names;
- the GitHub link;
- "Assets: Quaternius (CC0, via Poly Pizza), Synty Studios, Dynamic Art. Built with Unity 6000.5.8f1."

---

## Editing checklist
1. Put the clips in scene order 1 → 16, with the narration on its own audio track underneath.
2. Cut every wait (imports, compiles, Build Street), or speed it up with an on-screen "sped up" label.
3. Add a small **step label** in a corner during half 1 ("Step 4 · Setup Scene") so it matches REPORT.md §4.
4. Zoom in (crop to about 150%) when you point at a small menu or Inspector field.
5. Keep game sound low or off under the narration.
6. Export at 1080p MP4. Upload to YouTube as Unlisted. Paste the link into REPORT.md and README.md.

## Don'ts
- Don't claim study results. None exist yet: say "built to test", not "shows that".
- Don't show the debug keys (Left Alt / Space), or the AI Game Dev / MCP windows in the editor.
- Don't call it a game you play in a headset. Say "VR-ready, played here with keyboard and mouse" if it comes up.

---

## Optional: 90-second cut for the IEEE VR demo submission
Use half-2 footage only.

| Time | Footage | Say |
|---|---|---|
| 0:00–0:08 | Scene 10, the older woman's line | "She's carrying cash. She also told you her landlord won't take anything else." |
| 0:08–0:18 | Title over the crowd | "PickpoketVR: a pickpocket game where the people you rob are people." |
| 0:18–0:35 | Scene 10, banker, then the woman | "Seventy-five pedestrians, each with a job, a backstory and a vulnerability score. What they say hints at what they carry, and at what losing it would cost them." |
| 0:35–0:58 | Scenes 11–12 | "The hand you see moves slower than your input. Heavy items slow it more. So do vulnerable victims, by about thirty percent. You feel it; you never see it. Pull too fast and they notice. Too slow, and they notice that too." |
| 0:58–1:08 | Scenes 13–14 | "Victims notice later. Pedestrians warn each other. Police remember faces." |
| 1:08–1:22 | Scene 15 | "At the end, you see who you took from, and what you heard them say first." |
| 1:22–1:30 | Scene 16 log, then the end card | "Every decision is logged, to test whether a felt moral cost changes who players choose to rob." |
