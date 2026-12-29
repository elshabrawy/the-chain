# The Chain — Floors and Monsters (Chapters 1 and 2)

Both temples are one walkable level of three floors. Every room on a floor is open from the start. The stairs up are barred, and the floor's monster carries the key.

## The loop
1. The player takes the **Keeper's Blade** (Chapter 1: driven into a stone block by the attic's east door; Chapter 2: already carried). That wakes the first monster.
2. The monster stalks the player, and runs once it sees them. It is always a little slower than the player, who walks backwards at 60 % speed.
3. The blade knocks it back and stuns it for a moment, then needs 2 s to recover: strike, back off, strike. The higher the floor, the less time there is.
4. The **first** monster on a floor drops the **key** to the next floor and a **power stone** (+1 blade damage). The top floor's master drops a stone and frees the last puzzle.
5. About 75 s later a stronger one takes its place. These drop 15 coins.
6. Being caught starts the floor again. Everything found and solved is kept, and so are the wounds the monster already has. A **Guardian Charm** breaks instead, once.

## Guns and bullets
Every monster killed, first or later, drops a gun the player does not have yet, from weak to strong. Once all six are found, a big box of 9 bullets falls instead. Guns and bullets are kept between floors and chapters.

| Gun | Damage | Bullets a shot | Seconds between shots |
|---|---|---|---|
| Flintlock Pistol | 2 | 1 | 1.3 |
| Revolver | 1.75 | 1 | 0.5 |
| Blunderbuss | 5.5 up close, less from 3.5 m | 2 | 1.6 |
| Long Rifle | 3.5 | 1 | 2.1 |
| Repeater | 2.25 | 1 | 0.42 |
| Hand Cannon | 11 | 3 | 2.4 |

A gun comes with 3 bullets. Up to two boxes of 4 lie on the floor, in corners away from the player; walking over one takes it, and about 30 s later another turns up elsewhere. An empty gun gives way to the blade. Keys on a computer: F attack, Q next gun, R blade.

The monster holds still while the player looks closely at something, reads, or has a menu open, so puzzles stay fair.

| | Floor 1 | Floor 2 | Floor 3 |
|---|---|---|---|
| Chapter 1 | Stone Guardian, 3 HP: Attic, Hall, Symbol chamber, Crypt, Ossuary | Hungry Shade, 8 HP: Cloister, Map chamber, Pillar chamber, Bone Gallery | Horned King, 15 HP: his Hall, Altar, Star Chapel |
| Chapter 2 | Drowned Guard, 4 HP: Great Hall, Fire, Water, Flooded Passage | Deep One, 9 HP: Hall of Statues, Earth, Wind, Coral Gallery | Tide King, 18 HP: Drowned Hall, Tide Throne, Heart Gate, Abyss Chapel |

## What the old keys and doors do now
- Bronze Key: the bronze chest in the Ossuary (40 coins and a charm).
- Silver Key: the hidden door in the Hall, now an alcove with a charm.
- Great door: its alcove holds part 3 of the Chain Stone. Ring gate: a charm.
- Coral Key (Flooded Passage): the coral chest in the Coral Gallery. A last charm lies in the Abyss Chapel.

## Code
- `Explore/ExploreLevel.Monsters.cs`: floors, stairs, chase, combat, drops, HUD. A level opts in by adding to `floors`.
- `Explore/ExploreLevel.Guns.cs`: dropping, finding, aiming and shooting. `Explore/Gun.cs`: the six guns, how they are made and move. `tools/playtest.ps1 gun-test`: their pictures.
- `Explore/NavGrid.cs`: finding the way. `Explore/MonsterBody.cs`: each monster's body and movement.
- `Explore/CreatureMesh.cs`: sculpts a body as one skin over a skeleton (about 0.4 s per monster on a PC, once, while the screen is dark). `Resources/Creature.shader`: the skin.
- `Explore/Sword.cs` and `Resources/Steel.shader`: the blade, the gloved hand and the swing. The runes burn brighter with every power stone.
- `tools/playtest.ps1 portrait-test`: pictures of the sword and all six monsters.
- `Explore/TempleFloors.cs` and `Explore/SunkenLevel.cs`: the layouts, and each monster's health and speed.
