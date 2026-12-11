# Chapter 4 — The Keeper's Tower

The last chapter. It unlocks when Chapter 3's Master Puzzle is solved. Code: `Explore/TowerLevel.cs`, content in `Resources/chapter4.json` and `chapter4_ar.json`.

The tower has five floors. Each one is a separate room, laid side by side at x = 0, 14, 28, 42 and 56. **Climb the stairs** takes the player to the next floor, and **Go down the stairs** takes them back to the floor below. A floor's stairs up stay barred by an iron gate until its puzzle is solved.

| # | Room | Difficulty | Solution | Coins |
|---|------|-----------|----------|-------|
| 0 | Gate Hall | Easy | Word wheels: EVERY · ANSWER · CREATES · ANOTHER QUESTION (the first letter's words) | 20 |
| 1 | Gallery of Keepers | Easy-Medium | Swap the portraits into the order Star, Heart, Book, empty frame (the order the chains were made) | 20 |
| 2 | Clock Room | Medium | Set the clock to 3:45 and pull the lever. The hour is the Heart's smallest part (Topaz 3); the minute is the weight that balanced the Earth (IX, so the hand points at 9) | 30 |
| 3 | Lantern Room | Hard | Open the shutters, then set the mirrors A / B / C \ D \ E / so the light reaches the crystal | 30 |
| ★ | The Fourth Link (roof) | Master | Set each link where it was won (first, second, third), open the Keeper's lock with **7943**, then "Hold out your hand" | 100 |

## Details

- **Gate Hall:** the wheels start on ONE / CHAIN / ENDS / NO ANSWER. In Arabic the wheels are mirrored, so they read right to left: كل · إجابة · تصنع · سؤالًا آخر.
- **Gallery:** the portraits start in the order Book, empty, Star, Heart. Tap one frame, then another, to swap them. When they are in order, the sign of the Chain lights up in the empty frame.
- **Clock:** the H knob advances the hour by one and the M knob the minutes by five. The clock starts at 12:00. Pulling the lever at any other time counts as a wrong attempt.
- **Lantern Room:** positions are given relative to the room's centre. Light comes in at (-5, 0) heading east.
  - Mirrors: A (-3, 0), B (-3, 2), C (1, 2), D (1, -2), E (3, -2). The crystal is at (3, 0).
  - The beam's path: A sends it north, B east, C south, D east, and E north into the crystal.
  - The mirrors start the wrong way round: A \ B \ C / D / E \.
- **Roof:** wrong links and wrong codes count as wrong attempts on the Master Puzzle.
  - The lock's four digits: the Sun in the Forgotten Temple (7), the Emerald in the Sunken Temple (9), volume IV in the Silent Library (4), and the tower clock's hour (3).
  - Solving it gives the player `fourth_link`, and the outro ends the game.
- **Safety net:** players who reach the tower are given back the three links once (flag `tower_links_checked`), so an unusual old save can't leave them stuck.

## Test

`TheChain.exe -tower-test <dir>` plays the whole chapter (40 checks), including going back down a floor, wrong answers, all shards, Arabic, and the earlier chapters' bags. It uses the test save slot.
