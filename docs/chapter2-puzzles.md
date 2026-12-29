# The Chain — Chapter 2: The Sunken Temple
## Puzzle Design (v1)

> Since the monsters update this chapter is one walkable temple of three floors, with the Heart Gate at the top. The puzzles below are unchanged. See `monsters.md`.

**Structure:** free order. The player arrives in the **Great Hall**, and the entrance seals behind them. Four shrines open off the hall: Water, Fire, Earth and Wind. Each shrine gives one part of the temple's **Heart** gem. The **Heart Gate** in the centre of the hall is the exit. It opens only when all four shrines are solved and the parts are placed correctly.

Chapter 2 unlocks when the Chapter 1 Master Puzzle (`c1_master`) is solved. The same rules apply as in Chapter 1: no timers, no guessing, and every clue goes into the Journal. Stars are ★ solve · ★ no hints · ★ Relic Shard.

The chain links in this chapter:
- **Inside the chapter:** each gem part is engraved with a number (Sapphire 4, Ruby 5, Emerald 9, Topaz 3). The Heart Gate uses those numbers.
- **Back to Chapter 1:** the Earth shrine needs the symbol code from the Forgotten Temple (Sun 7, Eye 1, Moon 3, Star 5).

```
        [Water 4]
           │
[Wind 3]─[HEART GATE]─[Fire 5]        (hall layout, as on the map screen)
           │
        [Earth 9]
```

---

## R1 — Shrine of Water (`c2_r1_water`) · Measuring · Easy–Medium
- **Setup:** Three vessels, marked 8, 5 and 3. The 8 starts full. Inscription: *"Give the scale half of the sea."*
- **Goal:** Get exactly **4** into any vessel. Half of the sea (8) is 4.
- **Solution (shortest):** 8→5, 5→3, 3→8, 5→3, 8→5, 5→3 → (1, 4, 3).
- **Relic Shard:** It appears at the bottom of the 8 vessel when that vessel is completely empty (8→5, 8→3).
- **Gem:** Sapphire, **4**.

## R2 — Shrine of Fire (`c2_r2_fire`) · Lights · Medium
- **Setup:** Five braziers in a ring (I–V). I, II and III are lit. Touching a brazier flips it and its two neighbours. Inscription: *"Five fires, one heart. Each flame wakes its neighbours."*
- **Goal:** Light all five.
- **Solution:** Touch I, III, IV and V, in any order. This is the only solution: a 5-ring with neighbour toggles is always solvable, and the answer is unique.
- **Relic Shard:** It appears in the centre when every brazier is dark. From the start, touch II.
- **Gem:** Ruby, **5**.

## R3 — Shrine of Earth (`c2_r3_earth`) · Balance · Medium
- **Setup:** A balance scale. The right pan holds a block marked IX. Four stones carry the Chapter 1 symbols. Inscription: *"The symbols remember their weight. Balance the nine."*
- **Goal:** Put stones on the left pan whose weights add up to 9. The weights are Sun 7, Eye 1, Moon 3, Star 5 (from Chapter 1).
- **Solution:** **Eye + Moon + Star** (1 + 3 + 5). This is the only combination that adds to 9.
- **Feedback:** "Too light" or "Too heavy", and the beam tilts.
- **Relic Shard:** It's under the Sun stone and shows when that stone is lifted onto the pan.
- **Gem:** Emerald, **9**.

## R4 — Shrine of Winds (`c2_r4_wind`) · Melody · Medium
- **Setup:** Four chimes (I–IV, from low to high). Inscription: *"The wind sings three times. Answer it, and it will give."*
- **Goal:** Repeat three songs that get longer each time. Each chime also lights up as it plays, so the puzzle works with the sound off.
  - Song 1: I III II · Song 2: IV II I III · Song 3: III I IV II III
- **Relic Shard:** It appears on the frame after song 1.
- **Gem:** Topaz, **3**.

## FINAL — The Heart Gate (`c2_final`) · Master
- **Setup:** Four sockets around the Heart: North, East, South, West. A **Sun** is carved on the right (East) and a Moon on the left (West).
  *"Where the sun is born, the smallest begins. Follow the sun's path, each greater than the last."*
- **Logic:** The sun is born in the East and travels East → South → West → North. Place the gems in ascending order: 3, 4, 5, 9.
- **Solution:** E Topaz (3) · S Sapphire (4) · W Ruby (5) · N Emerald (9).
- **Feedback:** A correct socket glows green.
- **On solve:** The Heart burns white, the gate rises, daylight floods in, and the player escapes. A new letter points to Chapter 3 (The Library).
- **Relic Shard:** None. Getting ★3 needs all four shrine shards.
- **Reward:** 100 coins · Chapter 3 key · Rare Artifact **"The Second Link"**.

## Economy
Each shrine gives 25 coins and the gate gives 100, so the chapter gives 200 in total. Hint costs are 0 / 20 / 40, and 0 / 40 / 80 for the gate.

## Code
- `Assets/Resources/chapter2.json`, `chapter2_ar.json`: content. `freeOrder: true` turns on the hall layout. `intro` is shown once in the hall.
- `Assets/Scripts/Puzzles/Chapter2/`: `ShrineRoom` (shared base), `WaterRoom`, `FireRoom`, `EarthRoom`, `WindRoom`, `HeartRoom`.
- `Assets/Scripts/Core/Gems.cs`: gem names, colours and numbers.
- `GameManager`: loads `chapter1..N.json` automatically, draws chapter tabs, and draws the hall map for free-order chapters.
