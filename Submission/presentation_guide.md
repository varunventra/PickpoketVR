# PickpoketVR — Presentation Guide

## What the presentation is (and isn't)

- **You do not present the report.** The report, the video and the GitHub link are submitted *before* the presentation (at least one day before), and the instructor reads them separately.
- **The presentation is a live talk with slides and a live demo.** Each of the six of us presents our own part.
- **It is 40% of the grade, and it is graded per person.** Anyone absent gets zero for this part, so everyone must be there.

**What you need**

| | Where |
|---|---|
| Slide deck (21 slides, speaker notes on every slide) | The PickpoketVR presentation link (Claude artifact). Open it, press **Present**; it can also be exported to PowerPoint or PDF from its Share › Export menu |
| Each person's technical deep-dive and likely questions | `Docs/PickpoketVR_Team_Guide.pdf`, your own section (4–9) |
| The game | Standalone build (`File → Build Profiles → Windows → Build`) on the presenting laptop |
| Backup footage | The clips you recorded for the video (half 2 of `Submission/demo_video_script.md`) |

---

## Timing

We don't know the exact slot length yet. **Ask the instructor**, then use the column that fits.

| Part | Slides | Who | 15-min slot | 20-min slot |
|---|---|---|---|---|
| Opening: the question, the loop, four layers, team | 1–5 | Varun Ventrapragada (Member 1, lead) | 1:30 | 2:00 |
| City and crowd | 6–7 | Gowtham Killi (Member 4) | 2:00 | 2:45 |
| Dialogue and eavesdropping | 8–9 | Parthiv Cheeti (Member 3) | 2:00 | 2:45 |
| Perception, suspicion and police | 10–11 | CJ Pranav (Member 2) | 2:00 | 2:45 |
| Pickpocketing and pseudo-haptics | 12–14 | Varun Ventrapragada (Member 1, lead) | 2:00 | 2:45 |
| Logging and what the data can answer | 15–16 | Vineela (Member 5) | 1:45 | 2:15 |
| UI, reflection, live demo, limits | 17–20 | G Sai Siddharth (Member 6) | 3:00 | 4:00 |
| Questions | 21 | Everyone | rest | rest |

**Varun speaks twice** (the opening and their own part), so their own part must stay within its slot.

---

## How each person prepares

1. **Read Team Guide sections 2 and 3** (the work split and the whole-project overview). You will be asked how your part connects to the others; section 3.4 traces one steal through every system.
2. **Read your own section** (4–9) closely. Open every script it lists in your editor, and find the numbers on your slides in the code.
3. **Read the speaker notes on your slides.** They are written as what to say plus the details to have ready. Don't read them aloud word for word; say it in your own words.
4. **Be able to do these five things without notes:**
   - explain your part in two sentences to someone who hasn't seen the game;
   - name your scripts and the GameObject each one goes on (REPORT.md §5);
   - explain one formula or rule from your part and why it is shaped that way;
   - tell the story of one thing that went wrong and how it was fixed (each speaker note has a "Decision to defend");
   - say where your part fits in a single steal.
5. **Check the names** on slide 1 (cover), slide 5 (team) and each slide footer are right.

**Practise your hand-off line.** Each section ends with a sentence that introduces the next person. That makes the talk feel like one story instead of six.

---

## Rehearsal plan

| When | What |
|---|---|
| 3+ days before | Everyone reads their section. Fill in names. Build the standalone game on the presenting laptop |
| 2 days before | **Full run-through with a timer**, live demo included. Cut anything over time; the speaker notes are more than you need |
| 1 day before | Second full run-through. Practise questions: each person asks another person two questions from their Team Guide section |
| On the day | 30 min early: start the game, do one practice steal, open the deck in Present mode, check the projector resolution and the sound is off |

---

## The live demo (slide 19, about 3 minutes)

**Who:**
- One person plays and Siddharth narrates.
- Decide who plays before the day. It should be whoever is calmest with the controls.

**Setup:**
- Run the **standalone build**, not the editor: no editor windows, fewer surprises.
- Start it before the talk and do one steal to warm up, because the first spawn takes a moment.
- Keep Ollama **off**. Generated lines take seconds and can be unpredictable.
- Have the backup clips open in a video player, one Alt+Tab away.

**Script:** keep it short. Skip any step that takes too long.
1. Stand 2–3 m in front of an older NPC by the benches and wait up to 20 s for a line. Narrate what they reveal.
2. Circle behind someone → **G** → choose an item → **G** → slow drag down on **STEADY** → walk away.
3. Stop about 15 m away, face the victim, and wait for the delayed "my wallet is gone…" (skip if it takes over 30 s).
4. Stand still right behind a pedestrian where a cop can see you → the cop chases → caught.
5. Hold on the reflection screen. Let it sit for a few seconds before speaking.

**If something goes wrong:** say "let me show you the recording", switch to the clip and carry on. Don't debug live, and don't apologise at length.

---

## Questions you are likely to get

| Question | Who answers | Short answer |
|---|---|---|
| Does making it harder actually change behaviour? | Varun / Vineela | We haven't run the study yet. The game is built to test it: the coupled vs uncoupled comparison uses measures already in the logs |
| Why isn't it in VR if it's called PickpoketVR? | Varun | The VR code path exists (tracked hands, physical reach and pull-out), but we had no headset to test on, so the evaluated build uses keyboard and mouse. The pseudo-haptics work on mouse travel the same way |
| How do you stop the LLM saying something wrong? | Parthiv | Every line, generated or from the bank, is checked against the NPC's real items before it is shown; if it fails, the bank is used |
| Why a procedural walk instead of animations? | Gowtham | The free character rigs broke when retargeted to Unity's humanoid animations, so we rotate the limbs in world space instead, which works whatever the bone orientation |
| What stops the player just being noticed for walking near people? | Pranav | The strangeness model: presence alone counts 0.25 and is capped. Only strange behaviour builds suspicion. A 70 s innocent walk ends with detection 0 |
| How do you know "listened first" is accurate? | Vineela | A line counts only if the player was within 4.5 m with the bubble on screen, and only if it was heard before the hand went in. Lines heard during the reach don't count |
| How long did it take / what was hardest? | Anyone | Have one honest sentence ready for your own part |
| Can I run it myself? | Varun | Yes. Clone the GitHub repository and open it in Unity 6000.5.8f1: every asset is already included, so you just open `SampleScene` and press Play (README). The report also rebuilds it from an empty project, step by step |

**Rule for everyone:** never say the game "shows" or "proves" anything about players. Say it is "built to test" it.

---

## Day-of checklist

- [ ] All six present, on time.
- [ ] Laptop charged, charger packed, HDMI/USB-C adapter.
- [ ] Standalone build launched, one practice steal done, sound off.
- [ ] Deck open in Present mode; names filled in.
- [ ] Backup clips ready.
- [ ] Ollama off.
- [ ] Phones on silent.
