# The Chain — Chapter 1: The Forgotten Temple
## Detailed Puzzle Design (v1)

Design rules applied from the review:
- **The links are information, not items.** Each puzzle teaches a fact that a later puzzle needs. No puzzle is just "use item on slot".
- **Journal.** Every clue is recorded automatically. The challenge is connecting clues, not remembering them.
- **No timers.** The stars are: ★1 solve · ★2 no hints · ★3 find the room's hidden **Relic Shard**.
- **No guessing.** Every answer can be deduced, and wrong inputs give feedback.
- **2.5D.** Fixed camera angles per room, tap to inspect, drag to rotate.
- **Teach by doing.** Each new mechanic first appears in its simplest form.

> Since the monsters update the temple has three floors and every room is open. The puzzles below are unchanged; the Silver Key now opens an alcove instead of the map chamber. See `monsters.md`.

---

## The Core Code (the chapter's hidden logic)

Four temple symbols. Each one carries a number that is hidden in its shape:

| Symbol | Number | Where the player learns it |
|---|---|---|
| ☉ Sun | **7** (rays) | P1 shadow, confirmed in P3 |
| ◉ Eye | **1** (pupil) | P2 door carving |
| ☾ Moon | **3** (phases) | P2 door frame |
| ✶ Star | **5** (points) | P2 cracked wheel face |

The Master Puzzle combines this code, the Star Fragment artifact, and the **Chain Sigil** from the opening letter.

---

## P0 — The Box (Prologue / Tutorial)
- **ID:** `c1_p0_box` · **Type:** Inspect / Combination · **Difficulty:** Tutorial
- **Story:** In an attic the player finds an old wooden box. Under the lid is a letter: *"Every answer creates another question."* Below the text is a strange symbol: the **Chain Sigil**, a circle whose outline is made of overlapping shapes.
- **Setup:** The box has a 3-digit lock. Three of its sides each have a small group of carved dots (1, 4, 2). The lid shows a tiny sun and an arrow curving clockwise.
- **Solution:** Rotate the box. Start at the side under the sun and read clockwise: **1 → 4 → 2**. Code: `142`.
- **Teaches:** Rotating and inspecting objects, entering a code, the Journal opening automatically.
- **Journal:** "The letter" (with the Sigil image), "The box code: 142".
- **Relic Shard:** Under the box (it can only be seen when the box is flipped over).
- **Hints:**
  1. "The lid seems to tell you where to begin."
  2. "Each side of the box holds a number. Count the dots."
  3. "Start at the side under the sun and go clockwise: 1, 4, 2."
- **Reward:** 10 coins · the letter (story item) · **Next:** `c1_p1_shadow`

---

## P1 — The First Symbol (Shadow Matching)
- **ID:** `c1_p1_shadow` · **Type:** Shadow Matching · **Difficulty:** Easy
- **Story:** The Sigil leads to the Forgotten Temple. In the entrance hall, a stone plate shows three carved outlines (Sun, Moon, Eye), but only the Sun outline glows faintly. A torch lights three broken statue pieces on pedestals.
- **Setup:** Each piece can be rotated in 45° steps. Their shadows fall on the wall next to the plate.
- **Solution:** Rotate the **broken crown** to 90°. Its spikes cast a sun shadow with **7 rays** that fits the glowing outline. The other two pieces can never match: this is clear because their silhouettes have no points.
- **Feedback:** When a shadow gets close to the outline, the outline flickers.
- **On solve:** The Sun outline sinks in, a passage opens, and a carving appears: *"Seven lights for the first answer."*
- **Teaches:** Shadow matching, and the idea that **symbols hide numbers**.
- **Journal:** Sun symbol sketch, "The Sun has seven rays."
- **Relic Shard:** Behind the third pedestal. It's only visible while the torch shadow is moved away.
- **Hints:**
  1. "Only one of the pieces has points. The Sun needs rays."
  2. "The crown is the piece. Turn it until its spikes spread outward."
  3. "Rotate the crown to 90° (two steps)."
- **Reward:** 20 coins · **Next:** `c1_p2_door`

---

## P2 — The Locked Door (Symbol Logic)
- **ID:** `c1_p2_door` · **Type:** Symbol Puzzle · **Difficulty:** Easy–Medium
- **Setup:** A great door with **3 stone wheels**. Each wheel can show Sun, Eye, Moon or Star. Three inscriptions are carved above the door:
  - *"Only the light you found may begin."*
  - *"The one who sees stands between."*
  - *"The night closes the path."*
- **Details for later puzzles:**
  - The door frame shows the Moon drawn in **3 phases** (crescent, half, full).
  - The Eye carving has **one** pupil, deliberately emphasized.
  - On every wheel the Star face is **cracked**: it won't lock into place and slides off if selected. The cracked star has **5 points**.
- **Solution:** **Sun – Eye – Moon**.
  - The "light you found" is the Sun from P1, so the Sun goes first.
  - "The one who sees" is the Eye, in the middle.
  - "The night" is the Moon, last.
- **Feedback:** A wheel that's correctly placed clicks and stays lit. A wrong one stays dark. The player always knows which wheel is wrong, so there's no brute force.
- **Teaches:** Reading inscriptions as logic. A clue from an earlier puzzle matters ("the light you found").
- **Journal:** Door order "☉ ◉ ☾", "The Moon has three faces", "The Eye has one pupil", "The Star is broken and has five points. Where is the rest?"
- **Relic Shard:** Inside the Moon's full-phase carving. Tap it to open it.
- **Hints:**
  1. "Each inscription describes one symbol. Which light did you already find?"
  2. "The Sun begins. 'The one who sees' must be the Eye."
  3. "Sun, Eye, Moon."
- **Reward:** 20 coins · **Next:** `c1_p3_sequence`
- **Two Minds version (Phase 3):** Player A sees the wheels. Player B sees the inscriptions and the frame carvings.

---

## P3 — The Hidden Sequence (Number Sequence)
- **ID:** `c1_p3_sequence` · **Type:** Number Sequence · **Difficulty:** Medium
- **Setup:** A round chamber with five pillars, each topped with a carving:
  **☉ · 13 · 25 · 49 · ?**
  A 2-digit stone dial sits on the floor. Above it is the inscription: *"Every answer creates another question."*
- **Logic:** Each value is the previous one doubled minus 1. The first pillar is the **Sun = 7** (P1): 7 → 13 → 25 → 49 → **97**.
- **Solution:** `97`.
- **Why it's not a guess:** The rule can be checked on three known values. The Sun = 7 link confirms the pattern from both sides: the player can also work backward, since (13+1)/2 = 7.
- **Feedback:** A wrong number makes the pillars glow up to the last value that is still consistent.
- **On solve:** The dial opens and the **Silver Key** rises. It is engraved: *"Open what remembers."*
- **Teaches:** Numbers and symbols are the same language.
- **Journal:** "☉ = 7 confirmed", "The chain ends at 97".
- **Relic Shard:** On the 5th pillar's top. It appears after solving, when the camera pans up.
- **Hints:**
  1. "The first pillar isn't a number, or is it? What do you know about the Sun?"
  2. "The Sun is 7. Compare 7 with 13, and 13 with 25."
  3. "Double it and subtract 1: 49 × 2 − 1 = 97."
- **Reward:** 20 coins · Silver Key · **Next:** `c1_p4_map`

---

## P4 — The Secret Chamber (Code Breaking / Rings)
- **ID:** `c1_p4_map` · **Type:** Symbol Code · **Difficulty:** Hard
- **Story:** The Silver Key opens a sealed chamber. Using the key is automatic: it's a transition, not a puzzle. Inside is a wall map of the temple, with a path that runs through **four rooms**.
- **Setup:** Each room on the map is marked only with a **number**: **7 → 1 → 3 → 5**. Below the map are **4 stone rings**, each showing the four symbols.
- **Logic:** Turn the numbers into symbols using the code from the Journal:
  7 = Sun (rays), 1 = Eye (pupil), 3 = Moon (phases), 5 = Star (points).
- **Solution:** Rings set to **Sun – Eye – Moon – Star**.
- **Feedback:** A ring that's set correctly lights the matching room on the map.
- **On solve:** The 4th room, a hidden one, is revealed as the **Altar of the Chain**. A niche opens with the **Star Fragment**, the missing piece of the cracked star.
- **Teaches:** Combining clues from several puzzles. This is preparation for the Master Puzzle.
- **Journal:** The map (with the path), "7-1-3-5 = ☉ ◉ ☾ ✶", "Artifact: Star Fragment".
- **Relic Shard:** It's drawn on the map itself as a tiny 5th mark. Tap it.
- **Hints:**
  1. "You've seen these numbers before, but not as numbers. Check your Journal."
  2. "Each symbol hides a count: rays, pupils, phases, points."
  3. "7 = Sun, 1 = Eye, 3 = Moon, 5 = Star."
- **Reward:** 30 coins · Star Fragment (**Artifact**) · **Next:** `c1_master`

---

## MASTER — The Altar of the Chain
- **ID:** `c1_master` · **Type:** Multi-step (Code + Artifact + Shadow) · **Difficulty:** Master
- **Setup:** A round altar under an open roof. It has three parts and a single inscription:
  *"To close the chain, walk it backward."*
  - A 4-digit stone lock. Above it are the four symbols carved in a **new order: ✶ ☾ ◉ ☉**.
  - An empty socket shaped like a broken star.
  - A rotating altar top with a moonlit opening that casts a shadow on the floor.
- **No direct clues.** The player has to bring together everything in the Journal.

### Stage A — The Reversed Code
Convert the symbols with the code: ✶ ☾ ◉ ☉ → **5 3 1 7** → `5317`.
It's the P4 path backward, as the inscription says.

### Stage B — Restore the Star
Place the **Star Fragment** in the socket. The star is complete, so the altar's Star now has a place, unlike the P2 door. This pays off a question the player has had since P2.

### Stage C — The Sigil
Four symbol plates rise on the altar. Rotate the altar top until their **combined shadow** forms the **Chain Sigil** from the opening letter (P0). Each plate turns independently in 90° steps, and each has one correct angle.
The outline on the floor shows nothing. The target exists only in the Journal.

- **Feedback:** Each stage locks in with sound and light when it's done. In Stage C, each plate that is correctly aligned makes the shadow sharper.
- **On solve (cutscene):** The Sigil burns into the floor. The temple shakes. A new letter appears:
  *"You closed one chain. Three more are waiting. The Library remembers what the Temple forgot."*
  → Chapter 2 is unlocked.
- **Hints (Master hints cost more):**
  1. "Everything you need is in your Journal. Start with the oldest page."
  2. "Stage A: convert the symbols with the numbers. Stage C: the shape is on the letter from the box."
  3. "A = 5317. B = use the Star Fragment. C: match the letter's Sigil, Sun plate first."
- **Relic Shard:** None. Getting ★3 needs all 5 Shards from P0–P4.
- **Reward:** 100 coins · 1 Key (for Chapter 2) · Mystery Box · Rare Artifact: **"The First Link"**

---

## Economy (Chapter 1)

| Item | Value |
|---|---|
| Starting coins | 100 |
| Hint L1 / L2 / L3 | 10 / 20 / 40 coins (Master: 20 / 40 / 80) |
| First L1 hint per puzzle | Free |
| Rewarded ad | +30 coins (max 5 per day) |
| Coins from the full chapter | 200 (+50 bonus for every ★3) |
| All 15 stars bonus | Mystery Box + cosmetic: "Temple Explorer" journal cover |

Balance check: using every hint level on every puzzle costs about 470 coins, but a player has only about 300 (100 at the start + 200 earned). So they need ads or the free L1 hints. This is deliberate: full solutions are possible but not free. **The story never needs payment**, because every puzzle can be solved without hints.

---

## Data Template (one per puzzle, as a ScriptableObject)

```
PuzzleId:         c1_p3_sequence
Type:             NumberSequence
Difficulty:       Medium
RequiredEvidence: [journal_sun_rays]
Solution:         "97"
Hints:            [h1, h2, h3]
Reward:           { coins: 20, items: [silver_key] }
JournalOnSolve:   [sun_equals_7, chain_ends_97]
RelicShardId:     shard_c1_3
NextPuzzleId:     c1_p4_map
```

## Dependency Chain

```
P0 Sigil ─────────────────────────────────────────┐
P1 Sun=7 ──► P2 door order ──► P3 97 ──► P4 code ──► MASTER
             (Eye=1, Moon=3,                │        (A: code reversed,
              cracked Star=5) ──────────────┘         B: Star Fragment,
                                                      C: Sigil shadow)
```
