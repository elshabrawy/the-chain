using System.IO;
using UnityEngine;

namespace TheChain
{
    // Test mode (desktop builds): TheChain.exe -library-test <dir>. Plays Chapter 3 from a save where Chapters 1 and 2 are done.
    public partial class GameManager
    {
        System.Collections.IEnumerator LibraryTest(string dir)
        {
            Directory.CreateDirectory(dir);
            bool music0 = Sfx.MusicOn, sound0 = Sfx.SoundOn, arabic0 = Loc.Arabic;
            Sfx.MusicOn = false; Sfx.SoundOn = false;
            SetLanguage("en");
            SaveSystem.UseTestSlot();
            SaveSystem.Reset(); Save = SaveSystem.Load();
            var wait = new WaitForSeconds(1.5f);
            yield return wait;
            bool locked = !ChapterUnlocked(2);
            foreach (var p0 in chapters[0].puzzles) Save.Stat(p0.id).solved = true;
            foreach (var p0 in chapters[1].puzzles) Save.Stat(p0.id).solved = true;
            GiveItem("chapter2_key"); GiveItem("gem_water"); GiveItem("lens");
            int n = 0;
            System.Collections.IEnumerator Shot(string name)
            {
                yield return wait;
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, (n++).ToString("00") + "_" + name + ".png"), ShotScale);
                yield return new WaitForSeconds(0.4f);
            }
            void Check(string what, bool ok) => Debug.Log("[TEST] " + (ok ? "PASS " : "FAIL ") + what);
            bool Done(string id) => Save.Stat(id).solved;
            // Is there room for the player to stand here?
            bool Clear(float x, float z) => !Physics.CheckCapsule(new Vector3(x, 0.5f, z), new Vector3(x, 1.4f, z), 0.3f, ~(1 << 2));
            void At(float x, float z, float yaw)
            {
                level.TestMoveTo(new Vector3(x, 0.05f, z));
                var p = FindAnyObjectByType<ExplorePlayer>();
                p.Turn(yaw - p.Yaw);
            }

            Check("chapter 3 starts locked", locked);
            Check("chapter 3 unlocks after chapter 2", chapters.Length >= 3 && ChapterUnlocked(2));
            SetChapter(2); GoTo(View.Map);
            yield return Shot("map");
            OpenExplore(2);
            Check("library level", level is LibraryLevel);
            yield return Shot("story");
            level.TestCloseNote();
            foreach (var p0 in chapters[2].puzzles) SetFlag("seen_" + p0.id);

            // 1. Reading Room
            Check("doors shut at the start", !Clear(5, 0) && !Clear(-5, 0) && !Clear(0, 4) && !Clear(0, 14));
            At(0, -2.6f, 0); yield return Shot("reading_north");
            At(0, -3, 45); yield return Shot("reading_east");
            At(0, 2, 200); yield return Shot("reading_south");
            for (int i = 0; i < 4; i++) level.TestUse("Take: ");
            for (int i = 0; i < 4; i++) Check("has book " + i, HasItem("lib_book_" + i));
            At(-2.9f, 1.6f, 0);
            void Shelve(params int[] order)
            {
                for (int i = 0; i < 4; i++)
                {
                    level.TestUse("Shelf space " + new[] { "I", "II", "III", "IV" }[i]);
                    level.TestChoose("lib_book_" + order[i]);
                }
            }
            // "Shelf space I" is a prefix of the others, so stand at each end to pick the nearest.
            level.TestMoveTo(new Vector3(-4.4f, 0.05f, 2.2f));
            Shelve(0, 1, 2, 3);
            yield return null;
            Check("wrong order refused, books kept", !Done("c3_p0_reading") && HasItem("lib_book_0") && Save.Stat("c3_p0_reading").wrongAttempts == 1);
            Shelve(3, 0, 1, 2);
            Check("reading room solved", Done("c3_p0_reading") && !HasItem("lib_book_0"));
            At(-2.9f, 0.8f, 0); yield return Shot("reading_solved");
            At(-1, 0, 90);
            Check("stacks door open", Clear(5, 0)); Check("scriptorium still shut", !Clear(-5, 0));
            yield return new WaitForSeconds(3);

            // 2. Stacks
            At(8, 0, 90); yield return Shot("stacks");
            level.TestUse("Read the catalogue card"); yield return Shot("card"); level.TestCloseNote();
            level.TestUse("Read the borrowing slip"); level.TestCloseNote();
            level.TestUse("Read the torn page"); level.TestCloseNote();
            At(14.7f, -2, 180); yield return Shot("star_shelf_far");
            level.TestUse("Look closer: Shelf of the Star"); yield return Shot("star_shelf");
            level.TestTap("ShelfBody"); level.TestTap("Vol1");
            Check("wrong volume refused", !Done("c3_p1_stacks"));
            level.TestCloseInspect();
            level.TestUse("Look closer: Shelf of the Sun"); level.TestTap("Vol3");
            Check("wrong shelf refused", !Done("c3_p1_stacks"));
            level.TestCloseInspect();
            level.TestUse("Look closer: Shelf of the Star"); level.TestTap("Vol3");
            Check("stacks solved", Done("c3_p1_stacks") && HasItem("lib_silent"));
            Check("scriptorium door open", Clear(-5, 0));

            // 3. Scriptorium
            At(-8, 0, -90); yield return Shot("scriptorium");
            At(-12.7f, 1.5f, 0);
            level.TestUse("Use the book rest");
            Check("book on the rest", HasFlag("lib_desk") && !HasItem("lib_silent"));
            At(-12, 0.6f, 0); yield return Shot("page_hidden");
            void Lamp(float x, float z) { At(x, z, 0); level.TestUse("Touch the lamp"); }
            Lamp(-15, -2); Lamp(-8.7f, -2);
            At(-12, 0.6f, 0); yield return Shot("page_dark");
            Lamp(-14.6f, 2.1f);
            At(-12, 0.6f, 0); yield return Shot("page_half");
            Lamp(-9.4f, 2.1f);
            At(-12, 0.6f, 0); yield return Shot("page_read");
            level.TestUse("Open the desk drawer"); level.TestCode("1234");
            Check("wrong drawer code refused", !Done("c3_p2_scriptorium") && level.TestCodeOpen());
            level.TestCode("3751");
            Check("scriptorium solved", Done("c3_p2_scriptorium") && HasItem("lib_moon") && HasItem("lib_chart"));
            level.TestUse("Take: Quill");
            Check("has quill", HasItem("lib_quill"));
            Check("observatory door open", Clear(0, 4));

            // 4. Observatory
            At(0, 6.4f, 0); yield return Shot("observatory");
            level.TestUse("Turn lever I");
            Check("levers stuck without the moon", !HasFlag("lib_moon_set"));
            level.TestUse("Examine the orrery");
            Check("moon set", HasFlag("lib_moon_set"));
            yield return new WaitForSeconds(4); yield return Shot("orrery_close");
            level.TestTap("Lever0"); yield return Shot("orrery_turned");
            level.TestTap("ResetPost"); level.TestCloseInspect();
            level.TestUse("Take: Ink Bottle");
            Check("has ink", HasItem("lib_ink"));
            void Lever(int i, int times) { At((i - 1) * 1.4f, 7.5f, 0); for (int k = 0; k < times; k++) level.TestUse("Turn lever"); }
            Lever(0, 1);
            level.TestUse("Return the rings to the start");
            yield return Shot("orrery_start");
            Lever(0, 3); Lever(1, 2);
            Check("not solved early", !Done("c3_p3_observatory"));
            Lever(2, 1);
            Check("observatory solved", Done("c3_p3_observatory"));
            yield return new WaitForSeconds(4); level.TestUse("Examine the orrery"); yield return Shot("orrery_solved"); level.TestCloseInspect();
            Check("vault door open", Clear(0, 14));
            Check("way around the orrery", Clear(-2.4f, 10.4f) && Clear(2.4f, 10.4f) && Clear(-0.7f, 8.1f) && Clear(0.7f, 8.1f));

            // Leave and come back: progress must hold
            LeaveToMap(); yield return wait;
            Continue();
            yield return wait;
            Check("continue returns to the library", level is LibraryLevel && view == View.Explore);
            Check("doors stay open after coming back", Clear(5, 0) && Clear(-5, 0) && Clear(0, 4) && Clear(0, 14));

            // 5. Vault
            At(0, 17, 0); yield return Shot("vault");
            At(-2.2f, 20, -90); yield return Shot("stelae_west");
            At(0, 20.2f, 0);
            level.TestUse("Turn the book's lock"); level.TestCode("4234");
            Check("wrong book code refused", !HasFlag("lib_open"));
            level.TestCode("4324");
            Check("book opened", HasFlag("lib_open"));
            foreach (var id in new[] { "c3_p0_reading", "c3_p1_stacks", "c3_p2_scriptorium", "c3_p3_observatory" })
            {
                // The nearest shard each time, from inside its room.
                var c = id.EndsWith("reading") ? new Vector2(4, -2.6f) : id.EndsWith("stacks") ? new Vector2(16, 3) : id.EndsWith("scriptorium") ? new Vector2(-16.1f, -2.6f) : new Vector2(4, 13);
                Check("shard reachable: " + id, Clear(c.x, c.y));
                At(c.x, c.y, 0); level.TestUse("Take: Relic Shard");
                Check("shard " + id, Save.Stat(id).shard);
            }
            At(0, 20.2f, 0);
            level.TestUse("Write on the last page");
            Check("chapter solved", Done("c3_final") && HasItem("third_link") && HasItem("chapter4_key"));
            Check("all shards count for the last puzzle", Save.Stat("c3_final").shard);
            yield return new WaitForSeconds(2); yield return Shot("outro");
            outroSeen = true; yield return Shot("solved");

            // Arabic
            SetLanguage("ar");
            GoTo(View.Map); yield return Shot("map_ar");
            SetFlag("seen_x");
            OpenExplore(2); At(0, -1.5f, 0); yield return Shot("reading_ar");
            At(-12, 0.6f, 0); yield return Shot("page_ar");
            At(0, 18.5f, 0); yield return Shot("vault_ar");
            SetLanguage("en");

            // Chapter 1 still opens, with only its own things in the bag
            OpenExplore(0); level.TestCloseNote();
            Check("chapter 1 is still the temple", level is TempleLevel);
            yield return Shot("chapter1");
            SaveSystem.Reset();
            Sfx.MusicOn = music0; Sfx.SoundOn = sound0; SetLanguage(arabic0 ? "ar" : "en");
            Debug.Log("[TEST] done");
            Application.Quit();
        }
    }
}
