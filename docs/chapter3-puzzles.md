# The Chain — Chapter 3: The Silent Library
## Puzzle Design (v1)

**Structure:** walkable, first person. The **Reading Room** is the hub. Rooms open in order, and each solved room opens the next door.

Chapter 3 unlocks when the Heart Gate (`c2_final`) is solved. The same rules apply: no timers, no guessing, every clue in the Journal. Stars are ★ solve · ★ no hints · ★ Relic Shard.

*"The Library remembers what both Temples forgot."* The locks use numbers from both earlier chapters:
- **Chapter 1 symbols:** Sun 7, Eye 1, Moon 3, Star 5.
- **Chapter 2 gems:** Topaz 3, Sapphire 4, Ruby 5, Emerald 9.

```
                  [Vault]
                     │
               [Observatory]
                     │
[Scriptorium]─[Reading Room]─[Stacks]
```

---

## 1 — The Reading Room (`c3_p0_reading`) · Ordering · Easy
- **Setup:** Four coloured books lie around the room (table, lectern, stool, floor). An empty stand has four spaces: *"The Heart remembers. Shelve it from least to greatest."*
- **Solution:** Topaz 3 · Sapphire 4 · Ruby 5 · Emerald 9.
- **Feedback:** A wrong order pushes every book out again. Books stay in the bag, so nothing can be lost.
- **Relic Shard:** South-east corner.

## 2 — The Stacks (`c3_p1_stacks`) · Deduction · Easy–Medium
- **Setup:** Four shelves (Sun, Eye, Moon, Star) with five volumes each. Three papers:
  - Not by daylight, not under a watching eye → Moon or Star.
  - The symbol that counts higher → Star (5) over Moon (3).
  - The symbol's own number, less one → 5 − 1 = IV.
- **Solution:** Shelf of the Star, volume **IV**. Gives the Silent Book.
- **Relic Shard:** North-east corner.

## 3 — The Scriptorium (`c3_p2_scriptorium`) · Light · Medium
- **Setup:** Four gem lamps; Sapphire and Ruby start lit. *"Put out the sea. Put out the fire. Read by what remains."*
- **Steps:** Set the Silent Book on the desk. Put out Sapphire and Ruby, light Emerald and Topaz. The page shows Moon, Sun, Star, Eye.
- **Solution:** the drawer opens with **3751**. Gives the Bronze Moon and the Star Chart.
- **Feedback:** Topaz alone shows the 1st and 3rd symbols, Emerald alone the 2nd and 4th.
- **Also here:** the Quill (needed in the Vault). **Relic Shard:** South-west corner.

## 4 — The Observatory (`c3_p3_observatory`) · Linked rings · Hard
- **Setup:** Three rings with eight places. Set the Bronze Moon, then use three levers. Each moves two rings one place clockwise: I Star + Moon, II Moon + Sun, III Sun + Star.
- **Goal (Star Chart):** Star North, Moon West, Sun East.
- **Solution from the start:** I × 3, II × 2, III × 1, in any order. Turning every lever 4 more times gives the same sky. The rings can be reset at any time.
- **Also here:** the Ink (needed in the Vault). **Relic Shard:** North-east corner.

## FINAL — The Last Page (`c3_final`) · Master
- **Setup:** Four stones, each with a symbol and a gem. *"Take the lesser from the greater. What remains opens the book."*
- **Logic:** Sun 7 − Topaz 3 = 4 · Sapphire 4 − Eye 1 = 3 · Ruby 5 − Moon 3 = 2 · Emerald 9 − Star 5 = 4.
- **Solution:** **4324**, then write on the last page with the Quill and the Ink.
- **Relic Shard:** None. Getting ★3 needs the four room shards.
- **Reward:** 100 coins · Chapter 4 key · Rare Artifact **"The Third Link"**.

## Economy
20 + 20 + 30 + 30 + 100 = 200 coins. Hint costs are 0 / 20 / 40, and 0 / 40 / 80 for the last puzzle.

## Code
- `Assets/Resources/chapter3.json`, `chapter3_ar.json`: content.
- `Assets/Scripts/Explore/LibraryLevel.cs`: the level. `ExploreLevel.Build.cs` holds the walls and doors shared with Chapter 1.
- Test: `TheChain.exe -library-test <dir>` (Windows build) plays the whole chapter, logs PASS / FAIL and saves screenshots. It uses its own save slot.
