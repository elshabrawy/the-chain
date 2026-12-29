# The Chain — Connected Minds

A mobile puzzle / mystery game (Unity 6000.6.5f1, C#). Every puzzle reveals a clue that the next one needs, and each chapter ends in a Master Puzzle.

## Status
Chapter 1 — The Forgotten Temple is fully playable: one walkable temple of three floors with 5 linked puzzles plus the Master Puzzle, monsters, hints, coins, stars, Journal, auto-save, synthesized music and sound, and English and Arabic (with right-to-left support).

Chapter 2 — The Sunken Temple (unlocks after Chapter 1): a second walkable temple of three floors. Four shrines (Water, Fire, Earth, Wind) each give a part of the Heart gem, and the Heart Gate on the top floor uses all four to escape.

In both temples every room on a floor is open, and a monster hunts the player. See `docs/monsters.md`.

Chapter 3 — The Silent Library (unlocks after Chapter 2): a walkable library in first person, with 4 linked rooms plus the Master Puzzle. Its locks use numbers learned in both Temples.
Chapter 4 — The Keeper's Tower (unlocks after Chapter 3): the last chapter. Climb a five-floor tower by its stairs; every floor draws on the earlier chapters, and the roof brings the three links together for the ending.

## Run
1. Open `TheChain/` in Unity Hub (6000.6.5f1).
2. Open `Assets/Scenes/Main.unity` and press Play. The game builds its scenes at runtime.

## Build for Android
Unity menu: **The Chain → Build Android APK** (output: `Builds/TheChain.apk`) or **Build & Run on Phone (USB)**.

## Layout
- `docs/chapter1-puzzles.md`, `docs/chapter2-puzzles.md`, `docs/chapter3-puzzles.md`, `docs/chapter4-puzzles.md` — puzzle design, solutions, hints, economy
- `TheChain/Assets/Resources/chapterN.json`, `chapterN_ar.json` — puzzle content per chapter (EN / AR)
- `TheChain/Assets/Scripts/Core` — game manager, save, UI, localization, audio, visuals
- `TheChain/Assets/Scripts/Puzzles` — one script per puzzle room
- `tools/check.ps1` — compile check without opening Unity
- `tools/playtest.ps1` — automated playthroughs on the Windows build, with screenshots
