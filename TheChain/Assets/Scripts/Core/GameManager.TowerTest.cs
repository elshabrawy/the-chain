using System.IO;
using UnityEngine;

namespace TheChain
{
    // Test mode (desktop builds): TheChain.exe -tower-test <dir>. Plays Chapter 4 from a save where Chapters 1 to 3 are done.
    public partial class GameManager
    {
        System.Collections.IEnumerator TowerTest(string dir)
        {
            Directory.CreateDirectory(dir);
            bool music0 = Sfx.MusicOn, sound0 = Sfx.SoundOn, arabic0 = Loc.Arabic;
            Sfx.MusicOn = false; Sfx.SoundOn = false;
            SetLanguage("en");
            SaveSystem.UseTestSlot();
            SaveSystem.Reset(); Save = SaveSystem.Load();
            var wait = new WaitForSeconds(1.5f);
            yield return wait;
            Debug.Log("[TEST] chapters loaded: " + chapters.Length);
            bool locked = !ChapterUnlocked(3);
            for (int c = 0; c < 3; c++) foreach (var p0 in chapters[c].puzzles) Save.Stat(p0.id).solved = true;
            foreach (var it in new[] { "first_link", "second_link", "third_link", "chapter4_key", "lib_chart", "lens" }) GiveItem(it);
            int n = 0;
            System.Collections.IEnumerator Shot(string name)
            {
                yield return wait;
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, (n++).ToString("00") + "_" + name + ".png"), ShotScale);
                yield return new WaitForSeconds(0.4f);
            }
            void Check(string what, bool ok) => Debug.Log("[TEST] " + (ok ? "PASS " : "FAIL ") + what);
            bool Done(string id) => Save.Stat(id).solved;
            bool Clear(float x, float z) => !Physics.CheckCapsule(new Vector3(x, 0.5f, z), new Vector3(x, 1.4f, z), 0.3f, ~(1 << 2));
            ExplorePlayer P() => FindAnyObjectByType<ExplorePlayer>();
            void At(float x, float z, float yaw) { level.TestMoveTo(new Vector3(x, 0.05f, z)); P().Turn(yaw - P().Yaw); }
            void Use(string prompt, int times = 1) { for (int i = 0; i < times; i++) level.TestUse(prompt); }

            Check("chapter 4 starts locked", locked);
            Check("chapter 4 unlocks after chapter 3", chapters.Length == 4 && ChapterUnlocked(3));
            SetChapter(3); GoTo(View.Map);
            yield return Shot("map");
            OpenExplore(3);
            Check("tower level", level is TowerLevel);
            yield return Shot("story");
            level.TestCloseNote();
            foreach (var p0 in chapters[3].puzzles) SetFlag("seen_" + p0.id);

            // 1. Gate Hall
            Check("stairs barred", !Clear(0, 4.25f));
            At(0, -2.4f, 0); yield return Shot("gate");
            Use("Read the letters on the table"); level.TestCloseNote();
            At(-1.65f, 1.5f, 0); Use("Turn word wheel", 2);
            At(-0.55f, 1.5f, 0); Use("Turn word wheel", 3);
            At(0.55f, 1.5f, 0); Use("Turn word wheel", 1);
            Check("not solved with three wheels", !Done("c4_p0_gate"));
            At(1.65f, 1.5f, 0); Use("Turn word wheel", 2);
            Check("gate solved", Done("c4_p0_gate"));
            At(0, 0.4f, 0); yield return Shot("gate_solved");
            yield return new WaitForSeconds(3);
            Check("stairs open", Clear(0, 4.25f));
            Use("Climb the stairs");
            yield return null;
            Check("climbed to the gallery", Mathf.Abs(P().transform.position.x - 14) < 1);

            // 2. Gallery
            Check("gallery stairs barred", !Clear(14, 4.25f));
            yield return Shot("gallery");
            Use("Look closer: Portraits"); yield return Shot("portraits");
            level.TestTap("Slot0"); level.TestTap("Slot2");
            Check("not solved after one swap", !Done("c4_p1_gallery"));
            level.TestTap("Slot1"); level.TestTap("Slot3");
            Check("gallery solved", Done("c4_p1_gallery"));
            yield return Shot("portraits_solved");
            level.TestCloseInspect();
            yield return new WaitForSeconds(3);
            At(14, 3, 0); Use("Climb the stairs"); yield return null;
            Check("climbed to the clock", Mathf.Abs(P().transform.position.x - 28) < 1);

            // Down and up again
            At(28, -3, 180); Use("Go down the stairs"); yield return null;
            Check("went down to the gallery", Mathf.Abs(P().transform.position.x - 14) < 1 && P().transform.position.z > 2);
            Use("Climb the stairs"); yield return null;

            // 3. Clock
            yield return Shot("clock_room");
            Use("Read the Keeper's diary"); yield return Shot("diary"); level.TestCloseNote();
            At(25, 0, -90);
            Use("Look closer: Clock");
            level.TestTap("StartLever");
            Check("wrong time refused", !Done("c4_p2_clock") && Save.Stat("c4_p2_clock").wrongAttempts == 1);
            for (int i = 0; i < 3; i++) level.TestTap("HourKnob");
            for (int i = 0; i < 9; i++) level.TestTap("MinuteKnob");
            yield return Shot("clock_set");
            level.TestTap("StartLever");
            Check("clock solved", Done("c4_p2_clock"));
            yield return new WaitForSeconds(3);
            At(28, 3, 0); Use("Climb the stairs"); yield return null;

            // 4. Lantern
            Check("climbed to the lantern room", Mathf.Abs(P().transform.position.x - 42) < 1);
            yield return Shot("lantern");
            At(39.6f, -0.6f, 0); Use("Turn the mirror");
            Check("nothing without light", !Done("c4_p3_lantern"));
            Use("Turn the mirror"); // back
            At(38.2f, -0.9f, 0); Use("Open the shutters");
            At(41, -3, 30); yield return Shot("beam_start");
            float[,] stand = { { 39.6f, -0.6f }, { 39.6f, 1.4f }, { 43.6f, 1.4f }, { 43.6f, -2.6f }, { 45.6f, -2.6f } };
            for (int i = 0; i < 5; i++)
            {
                if (i == 4) Check("not solved before the last mirror", !Done("c4_p3_lantern"));
                At(stand[i, 0], stand[i, 1], 0); Use("Turn the mirror");
            }
            Check("lantern solved", Done("c4_p3_lantern"));
            At(46.3f, -3.4f, -52); level.TestPitch(12); yield return Shot("beam_solved"); level.TestPitch(14);
            Check("walkable between mirrors", Clear(40, 1) && Clear(42, 1) && Clear(44, -1) && Clear(42, -1));
            yield return new WaitForSeconds(3);
            At(42, 3, 0); Use("Climb the stairs"); yield return null;

            // 5. Roof
            Check("climbed to the roof", Mathf.Abs(P().transform.position.x - 56) < 1);
            yield return Shot("roof");
            foreach (var id in new[] { "c4_p0_gate", "c4_p1_gallery", "c4_p2_clock", "c4_p3_lantern" })
            {
                int f = System.Array.IndexOf(new[] { "c4_p0_gate", "c4_p1_gallery", "c4_p2_clock", "c4_p3_lantern" }, id);
                var c = new[] { new Vector2(4, -3), new Vector2(18.2f, 3), new Vector2(32.2f, -3), new Vector2(38, 3) }[f];
                Check("shard reachable: " + id, Clear(c.x, c.y));
                At(c.x, c.y, 0); Use("Take: Relic Shard");
                Check("shard " + id, Save.Stat(id).shard);
            }
            At(56 - 0.5f, 1.4f, 0);
            Use("Hold out your hand");
            Check("hand does nothing yet", !Done("c4_final"));
            At(56 - 1.5f, 1.3f, 0); Use("Set a link in hollow"); level.TestChoose("second_link");
            Check("wrong link refused", !HasFlag("tower_link_0") && HasItem("second_link"));
            Use("Set a link in hollow"); level.TestChoose("first_link");
            At(56 - 0.5f, 1.3f, 0); Use("Set a link in hollow"); level.TestChoose("second_link");
            At(56 + 0.5f, 1.3f, 0); Use("Set a link in hollow"); level.TestChoose("third_link");
            Check("links set", HasFlag("tower_link_0") && HasFlag("tower_link_1") && HasFlag("tower_link_2") && !HasItem("first_link"));
            At(56 + 1.5f, 1.3f, 0); Use("Hold out your hand");
            Check("hand waits for the lock", !Done("c4_final"));
            At(56 - 3.6f, 1.5f, 0); Use("Turn the Keeper's lock"); level.TestCode("7934");
            Check("wrong lock refused", !HasFlag("tower_lock"));
            level.TestCode("7943");
            Check("lock open", HasFlag("tower_lock"));
            At(56 - 2.6f, 0.2f, 20); yield return Shot("roof_table");
            At(56 + 1.5f, 1.3f, 0); Use("Hold out your hand");
            Check("chapter solved", Done("c4_final") && HasItem("fourth_link"));
            Check("all shards count for the last puzzle", Save.Stat("c4_final").shard);
            At(56, -2.5f, 0); level.TestPitch(-10);
            yield return new WaitForSeconds(2); yield return Shot("outro");
            outroSeen = true; yield return Shot("solved");
            level.TestPitch(14);

            LeaveToMap(); yield return wait;
            Continue(); yield return wait;
            Check("continue returns to the tower", level is TowerLevel);

            // Arabic
            SetLanguage("ar");
            GoTo(View.Map); yield return Shot("map_ar");
            OpenExplore(3); At(0, -0.6f, 0); yield return Shot("gate_ar");
            At(56, -2.5f, 0); yield return Shot("roof_ar");
            SetLanguage("en");

            // Earlier chapters still open, each with its own bag
            OpenExplore(2); level.TestCloseNote();
            Check("chapter 3 is still the library", level is LibraryLevel);
            yield return Shot("chapter3");
            OpenExplore(0); level.TestCloseNote();
            Check("chapter 1 is still the temple", level is TempleLevel);

            SaveSystem.Reset();
            Sfx.MusicOn = music0; Sfx.SoundOn = sound0; SetLanguage(arabic0 ? "ar" : "en");
            Debug.Log("[TEST] done");
            Application.Quit();
        }
    }
}
