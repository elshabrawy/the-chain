using System.IO;
using UnityEngine;

namespace TheChain
{
    // Test modes (desktop builds):
    //   TheChain.exe -monster-test <dir> [-chapter 2] [-floor 1..3]   the floors, stairs and monsters of a temple, fought by a simple bot
    //   TheChain.exe -sunken-test <dir>                 all the puzzles of the walkable Sunken Temple, without monsters
    public partial class GameManager
    {
        System.Collections.IEnumerator MonsterTest(string dir)
        {
            Directory.CreateDirectory(dir);
            bool music0 = Sfx.MusicOn, sound0 = Sfx.SoundOn, arabic0 = Loc.Arabic;
            Sfx.MusicOn = false; Sfx.SoundOn = false; SetLanguage("en");
            SaveSystem.Reset(); Save = SaveSystem.Load();
            var args = System.Environment.GetCommandLineArgs();
            int ci = System.Array.IndexOf(args, "-chapter");
            int ch = ci >= 0 ? int.Parse(args[ci + 1]) - 1 : 0;
            string pre = "c" + (ch + 1) + "_";
            int fi = System.Array.IndexOf(args, "-floor");
            int only = fi >= 0 ? int.Parse(args[fi + 1]) - 1 : -1; // one floor, from a save where the floors below are beaten
            yield return new WaitForSeconds(1);
            for (int c = 0; c < ch; c++) foreach (var p0 in chapters[c].puzzles) Save.Stat(p0.id).solved = true;
            foreach (var p0 in chapters[ch].puzzles) SetFlag("seen_" + p0.id);
            int n = 0;
            System.Collections.IEnumerator Shot(string name)
            {
                float ts = Time.timeScale; Time.timeScale = 0;
                yield return new WaitForSecondsRealtime(0.15f);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, (n++).ToString("00") + "_" + name + ".png"), ShotScale);
                yield return new WaitForSecondsRealtime(0.15f);
                Time.timeScale = ts;
            }
            void Check(string what, bool ok) => Debug.Log("[TEST] " + (ok ? "PASS " : "FAIL ") + what);
            for (int k = 1; k <= only; k++) { GiveItem("blade"); GiveItem(pre + "stone_" + k); SetFlag(pre + "boss_" + k); SetFlag(pre + "open_" + (k + 1)); }
            OpenExplore(ch);
            yield return null; yield return null;
            var lv = level;
            Time.timeScale = 3;
            for (int k = 0; k < only; k++) { lv.TestUse("Climb the stairs"); yield return null; }

            if (ch == 0 && only <= 0)
            {
                lv.TestSpawnNow(); yield return new WaitForSeconds(1);
                Check("no monster before the blade is taken", !lv.TestHasMonster);
                yield return Shot("attic");
                lv.TestMoveTo(new Vector3(2.4f, 0.05f, 2.6f)); lv.TestFace(new Vector3(3.4f, 0, 2.6f)); lv.TestPitch(20);
                yield return Shot("blade_stand"); lv.TestPitch(14);
                lv.TestUse("Take: Keeper's Blade");
            }
            Check("has the blade", HasItem("blade"));

            for (int f = Mathf.Max(0, only); f < 3; f++)
            {
                string F = "floor " + (f + 1) + ": ";
                lv.TestCloseNote();
                Check(F + "player is on it", lv.TestFloor == f);
                yield return new WaitForFixedUpdate();
                foreach (var b in lv.TestUnreachable())
                {
                    // the charms in the alcoves wait behind their puzzle doors
                    bool sealedAlcove = b.Contains("Guardian Charm") && b.Contains("(14.5");
                    if (!sealedAlcove) Check(F + "can reach " + b, false);
                }
                lv.TestMoveTo(lv.TestFloorStart);
                lv.TestSpawnNow();
                yield return new WaitForSeconds(0.5f);
                Check(F + "monster comes", lv.TestHasMonster);
                if (!lv.TestHasMonster) break;

                // It finds a player who stands still.
                float t0 = Time.time, startDist = (lv.TestMonsterPos - lv.TestPlayerPos).magnitude;
                bool shot = false;
                while (!lv.TestLost && Time.time - t0 < 90)
                {
                    lv.TestFace(lv.TestMonsterPos);
                    if (!shot && lv.TestAlert && (lv.TestMonsterPos - lv.TestPlayerPos).magnitude < 3.6f && Physics.Linecast(lv.TestPlayerPos + Vector3.up, lv.TestMonsterPos + Vector3.up, NavGrid.Mask, QueryTriggerInteraction.Ignore) == false) { shot = true; yield return Shot("monster_f" + (f + 1)); }
                    yield return null;
                }
                Check(F + "monster walks " + startDist.ToString("0") + " m and catches a standing player (" + (Time.time - t0).ToString("0") + " s)", lv.TestLost);
                yield return new WaitForSeconds(0.7f);
                yield return Shot("caught_f" + (f + 1));
                yield return new WaitForSeconds(1.2f);
                if (f == 0) yield return Shot("lost");
                lv.TestRetry();
                Check(F + "try again starts the floor over", !lv.TestLost && !lv.TestHasMonster && lv.TestFloor == f);

                // The stairs stay shut without the key.
                if (f < 2)
                {
                    lv.TestUse("Climb the stairs");
                    Check(F + "stairs barred without the key", lv.TestFloor == f);
                }

                // A charm saves the player once.
                if (f == 0)
                {
                    GiveItem("charm_z");
                    lv.TestSpawnNow();
                    t0 = Time.time;
                    while (HasItem("charm_z") && !lv.TestLost && Time.time - t0 < 90) yield return null;
                    Check(F + "a charm breaks instead", !lv.TestLost && !HasItem("charm_z"));
                    lv.TestRetry();
                }

                // Fight: strike when it is close, back off while the blade recovers, start again when caught.
                int losses = 0, won = 0;
                for (int round = 0; round < 2; round++)
                {
                    lv.TestSpawnNow();
                    yield return new WaitForSeconds(0.3f);
                    float ready = 0; t0 = Time.time;
                    bool fighting = false; int shots = 0;
                    // The first monster is fought with the blade alone, the second with the gun it dropped.
                    lv.TestDraw(round);
                    while (Time.time - t0 < 240)
                    {
                        if (lv.TestLost) { losses++; lv.TestRetry(); lv.TestSpawnNow(); yield return null; yield return null; fighting = false; continue; }
                        if (!lv.TestHasMonster) { if (fighting) { won++; break; } yield return null; continue; }
                        fighting = true;
                        float d = (lv.TestMonsterPos - lv.TestPlayerPos).magnitude;
                        bool can = Time.time > ready, sees = NavGrid.Sees(lv.TestPlayerPos, lv.TestMonsterPos);
                        lv.TestFace(lv.TestMonsterPos);
                        if (lv.TestHeld > 0)
                        {
                            int had = Save.bullets;
                            if (sees && lv.TestOnTarget) lv.TestShoot();
                            if (Save.bullets < had && ++shots == 1) { yield return null; yield return null; yield return Shot("shot_f" + (f + 1)); }
                        }
                        else if (can && sees && d < 2.4f) { lv.TestSwing(); ready = Time.time + 2.05f; }
                        lv.autoMove = Vector2.zero;
                        if (!can && d < 6)
                        {
                            // Turn and run to where there is most room, away from the monster.
                            Vector3 me = lv.TestPlayerPos, best = me; float score = -99;
                            for (int a = 0; a < 16; a++)
                            {
                                var way = Quaternion.Euler(0, a * 22.5f, 0) * Vector3.forward;
                                float room = 0; while (room < 5 && NavGrid.Clear(me, me + way * (room + 1))) room++;
                                float s = room - 4 * Vector3.Dot(way, (lv.TestMonsterPos - me).normalized);
                                if (room > 0 && s > score) { score = s; best = me + way; }
                            }
                            lv.TestFace(best);
                            lv.autoMove = new Vector2(0, 1);
                        }
                        yield return null;
                    }
                    lv.autoMove = Vector2.zero;
                    if (round == 0)
                    {
                        Check(F + "first monster beaten (caught " + losses + " times first)", won == 1);
                        if (f == 0) { lv.TestPitch(30); yield return Shot("drops"); lv.TestPitch(14); }
                        if (f < 2) { lv.TestUse("Take: Key to floor"); Check(F + "key dropped", HasItem(pre + "key_" + (f + 2))); }
                        lv.TestUse("Take: Power Stone");
                        Check(F + "power stone makes the blade stronger", HasItem(pre + "stone_" + (f + 1)) && lv.TestPower == f + 2);
                        Check(F + "a gun dropped", lv.TestUse("Take: " + Gun.All[0].name) && HasItem(Gun.Item(0)) && lv.TestHeld == 1 && Save.bullets == 3);
                        lv.TestBoxNow(); yield return new WaitForSeconds(3);
                        Check(F + "a box of bullets lies within reach", lv.TestBoxes.Count > 0 && lv.TestReach(lv.TestBoxes[0]));
                        if (lv.TestBoxes.Count > 0)
                        {
                            var bx = lv.TestBoxes[0];
                            foreach (var off in new[] { Vector3.back, Vector3.forward, Vector3.left, Vector3.right }) if (NavGrid.Clear(bx, bx + off * 1.4f)) { lv.TestMoveTo(bx + off * 1.4f + Vector3.up * 0.05f); break; }
                            lv.TestFace(bx); lv.TestPitch(40); yield return null; yield return Shot("bullets_f" + (f + 1)); lv.TestPitch(14);
                            lv.TestMoveTo(bx + Vector3.up * 0.05f); yield return null; yield return null;
                            Check(F + "walking over it takes the bullets", Save.bullets == 7);
                        }
                        Check(F + "a quiet time after the fight", !lv.TestHasMonster);
                    }
                    else
                    {
                        Check(F + "the gun fired " + shots + " times", shots >= 3);
                        Check(F + "the next one drops a different gun", lv.TestUse("Take: " + Gun.All[1].name) && lv.TestHeld == 2);
                        lv.TestNextGun(); Check(F + "the button changes guns", lv.TestHeld == 1);
                        Save.bullets = 0; yield return new WaitForSeconds(2); lv.TestShoot(); Check(F + "an empty gun gives way to the blade", lv.TestHeld == 0);
                        yield return Shot("empty_f" + (f + 1));
                    }
                    if (round == 1) Check(F + "a stronger one comes and is beaten too (caught " + losses + " times in all)", won == 2);
                }
                if (f == 2) break;
                if (f == 1) { lv.TestUse("Go down the stairs"); yield return null; Check("back down a floor", lv.TestFloor == 0); lv.TestUse("Climb the stairs"); yield return null; }
                lv.TestUse("Climb the stairs");
                yield return null;
                Check(F + "stairs open with the key", lv.TestFloor == f + 1 && !HasItem(pre + "key_" + (f + 2)));
                if (only >= 0) break;
            }
            if (only < 0 || only == 2) Check("master beaten", HasFlag(pre + "boss_3"));

            OpenExplore(ch); yield return null; yield return null;
            level.TestUse("Climb the stairs"); yield return null;
            Check("stairs stay open after coming back", level.TestFloor == 1);

            // Arabic
            SetLanguage("ar"); OpenExplore(ch); yield return null; yield return null;
            level.TestSpawnNow(); yield return new WaitForSeconds(1);
            yield return Shot("arabic");

            Time.timeScale = 1;
            SaveSystem.Reset();
            Sfx.MusicOn = music0; Sfx.SoundOn = sound0; SetLanguage(arabic0 ? "ar" : "en");
            Debug.Log("[TEST] done");
            Application.Quit();
        }

        // Portraits of all six monsters in a lit room (desktop builds): TheChain.exe -portrait-test <dir>
        System.Collections.IEnumerator PortraitTest(string dir)
        {
            Directory.CreateDirectory(dir);
            yield return new WaitForSeconds(0.5f);
            view = View.Explore; fade = 0; sway.enabled = false;
            backdrop.gameObject.SetActive(false);
            var stage = new GameObject("Stage").transform;
            Build.Prim(PrimitiveType.Cube, stage, new Vector3(0, -0.1f, 0), new Vector3(12, 0.2f, 12), Look.Stone(new Color(0.45f, 0.42f, 0.4f), 3));
            Build.Prim(PrimitiveType.Cube, stage, new Vector3(0, 2, 3), new Vector3(12, 4, 0.3f), Look.Stone(new Color(0.62f, 0.58f, 0.52f), 2));
            Look.Torch(stage, new Vector3(-2, 2.3f, 2.7f)); Look.Torch(stage, new Vector3(2, 2.3f, 2.7f));
            var lamp = new GameObject("Lamp").AddComponent<Light>(); // the explorer's lantern
            lamp.transform.position = new Vector3(0.6f, 2.3f, -2.6f); lamp.range = 7; lamp.intensity = 1.3f; lamp.color = new Color(1f, 0.82f, 0.6f);
            cam.fieldOfView = 50; cam.nearClipPlane = 0.05f;
            {
                // the sword: whole, close up, and in the hand
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var show = new GameObject("Show").transform; show.position = new Vector3(0, 1.3f, 0);
                var sword = Sword.Create(show, false); sword.SetPower(2);
                var hold = new GameObject("Hold").transform; hold.SetParent(cam.transform, false);
                var held = Sword.Create(hold, true); held.SetPower(2);
                Debug.Log("[TEST] " + (sw.ElapsedMilliseconds < 4000 ? "PASS " : "FAIL ") + "sword forged in " + sw.ElapsedMilliseconds + " ms");
                System.Collections.IEnumerator Snap(string name)
                {
                    yield return null;
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir, "Sword_" + name + ".png"), ShotScale);
                    yield return null; yield return null;
                }
                hold.gameObject.SetActive(false);
                show.eulerAngles = new Vector3(0, 25, -60);
                cam.transform.position = new Vector3(0.25f, 1.45f, -0.95f); cam.transform.eulerAngles = new Vector3(0, 0, 0);
                yield return Snap("1_whole");
                show.eulerAngles = new Vector3(0, 30, -70);
                cam.transform.position = new Vector3(0.0f, 1.32f, -0.36f);
                yield return Snap("2_hilt");
                show.gameObject.SetActive(false); hold.gameObject.SetActive(true);
                cam.fieldOfView = 65; cam.transform.position = new Vector3(0, 1.6f, -2.5f);
                held.Hold(-1, 0, 0, 0); yield return Snap("3_held");
                held.Hold(0.16f, 0, 0, 0); yield return Snap("4_raised");
                held.Hold(0.42f, 0, 0, 0); yield return Snap("5_cut");
                held.Hold(0.6f, 0, 0, 0); yield return Snap("6_through");
                Destroy(show.gameObject); Destroy(hold.gameObject); cam.fieldOfView = 50;
            }
            foreach (MonsterBody.Kind k in System.Enum.GetValues(typeof(MonsterBody.Kind)))
            {
                var sw = System.Diagnostics.Stopwatch.StartNew();
                MonsterBody.Prepare(k);
                Debug.Log("[TEST] " + (sw.ElapsedMilliseconds < 4000 ? "PASS " : "FAIL ") + k + " sculpted in " + sw.ElapsedMilliseconds + " ms");
                var m = MonsterBody.Create(stage, Vector3.zero, k, 1);
                Debug.Log("[TEST] " + k + ": " + m.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh.vertexCount + " points");
                m.transform.eulerAngles = new Vector3(0, 180, 0);
                m.target = cam.transform;
                System.Collections.IEnumerator Shot(string name, Vector3 eye, Vector3 look)
                {
                    cam.transform.position = eye; cam.transform.LookAt(look);
                    yield return null;
                    ScreenCapture.CaptureScreenshot(Path.Combine(dir, k + "_" + name + ".png"), ShotScale);
                    yield return null; yield return null;
                }
                m.speed = 1.3f; yield return new WaitForSeconds(0.8f);
                yield return Shot("1_stalk", new Vector3(1.5f, 1.6f, -2.5f), new Vector3(0, 1.1f, 0));
                m.speed = 2.6f; m.running = true; yield return new WaitForSeconds(0.9f);
                yield return Shot("2_run", new Vector3(0, 1.6f, -2.7f), new Vector3(0, 1.2f, 0));
                yield return Shot("3_side", new Vector3(-2.8f, 1.4f, -0.6f), new Vector3(0, 1.1f, 0));
                m.lunging = true; m.speed = 0; yield return new WaitForSeconds(0.4f);
                yield return Shot("4_face", new Vector3(0.15f, 1.65f, -1.25f), new Vector3(0, 1.65f, 0));
                m.lunging = false; m.dying = true; yield return new WaitForSeconds(1.6f);
                yield return Shot("5_death", new Vector3(1.2f, 1.6f, -2.4f), new Vector3(0, 0.7f, 0));
                yield return new WaitForSeconds(1.2f);
                Debug.Log("[TEST] " + (m == null ? "PASS " : "FAIL ") + k + " is gone after dying");
            }
            Debug.Log("[TEST] done");
            Application.Quit();
        }

        System.Collections.IEnumerator SunkenTest(string dir)
        {
            Directory.CreateDirectory(dir);
            bool music0 = Sfx.MusicOn, sound0 = Sfx.SoundOn, arabic0 = Loc.Arabic;
            Sfx.MusicOn = false; Sfx.SoundOn = false; SetLanguage("en");
            SaveSystem.Reset(); Save = SaveSystem.Load();
            yield return new WaitForSeconds(1);
            foreach (var p0 in chapters[0].puzzles) Save.Stat(p0.id).solved = true;
            foreach (var p0 in chapters[1].puzzles) SetFlag("seen_" + p0.id);
            AddJournal("intro|1");
            int n = 0;
            System.Collections.IEnumerator Shot(string name)
            {
                yield return new WaitForSeconds(0.9f);
                ScreenCapture.CaptureScreenshot(Path.Combine(dir, (n++).ToString("00") + "_" + name + ".png"), ShotScale);
                yield return new WaitForSeconds(0.2f);
            }
            void Check(string what, bool ok) => Debug.Log("[TEST] " + (ok ? "PASS " : "FAIL ") + what);
            bool Done(string id) => Save.Stat(id).solved;
            // A tap on a part of the open shrine, the way a finger does it: a ray from the camera must hit it.
            void Tap(string part)
            {
                foreach (var t in level.GetComponentsInChildren<Transform>())
                {
                    if (t.name != part || t.GetComponentInParent<PuzzleRoom>() != level.TestRoom) continue;
                    var col = t.GetComponentInChildren<Collider>();
                    var ray = new Ray(cam.transform.position, col.bounds.center - cam.transform.position);
                    if (Physics.Raycast(ray, out var hit, 100)) level.TestRoom.OnWorldClick(hit);
                    return;
                }
                Debug.Log("[TEST] FAIL no part to tap: " + part);
            }
            System.Collections.IEnumerator Open(string prompt) { level.TestUse(prompt); yield return new WaitForSeconds(1); }
            void Call(string method, params object[] a)
            {
                var m = level.TestRoom.GetType().GetMethod(method, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                m.Invoke(level.TestRoom, a);
            }

            SetChapter(1); GoTo(View.Map); yield return Shot("map");
            OpenExplore(1);
            yield return null; yield return null;
            Check("chapter 2 is walkable", level is SunkenLevel);
            yield return Shot("great_hall");

            level.TestMoveTo(new Vector3(16, 0.05f, -4.5f)); yield return Shot("water_room");
            yield return Open("Look closer: Vessels");
            foreach (var m in new[] { (0, 1), (1, 2), (2, 0), (1, 2), (0, 1) }) Call("Pour", m.Item1, m.Item2);
            Check("water not solved early", !Done("c2_r1_water"));
            Call("Pour", 1, 2);
            Check("water solved", Done("c2_r1_water") && HasItem("gem_water"));
            yield return Shot("water");
            level.TestCloseInspect();

            level.TestMoveTo(new Vector3(-16, 0.05f, -4.5f));
            yield return Open("Look closer: Braziers");
            yield return Shot("fire");
            foreach (var i in new[] { 0, 2, 3, 4 }) Tap("Brazier" + i);
            Check("fire solved by tapping", Done("c2_r2_fire"));
            level.TestCloseInspect();
            level.TestMoveTo(new Vector3(-14, 0.05f, -14.5f)); level.TestFace(new Vector3(20, 0, -14.5f)); yield return Shot("passage");
            level.TestMoveTo(new Vector3(21, 0.05f, -15.5f)); level.TestUse("Take: Coral Key");
            Check("coral key", HasItem("sea_key"));

            level.TestMoveTo(new Vector3(0, 0.05f, 4.3f)); level.TestFace(new Vector3(0, 0, 8)); yield return Shot("stairs");
            level.TestUse("Climb the stairs"); yield return null;
            Check("second floor", level.TestFloor == 1);
            yield return Shot("statues");
            level.TestMoveTo(new Vector3(-16, 0.05f, 64.5f));
            yield return Open("Look closer: Balance");
            yield return Shot("earth");
            foreach (var i in new[] { 1, 2, 3 }) Tap("Stone" + i);
            Call("Release");
            Check("earth solved", Done("c2_r3_earth"));
            level.TestCloseInspect();
            level.TestMoveTo(new Vector3(16, 0.05f, 64.5f));
            yield return Open("Look closer: Chimes");
            yield return Shot("wind");
            Call("Listen");
            foreach (var song in new[] { new[] { 0, 2, 1 }, new[] { 3, 1, 0, 2 }, new[] { 2, 0, 3, 1, 2 } })
            {
                yield return new WaitForSeconds(0.8f + song.Length * 0.75f);
                foreach (var i in song) Tap("Chime" + i);
            }
            Check("wind solved", Done("c2_r4_wind"));
            level.TestCloseInspect();
            level.TestMoveTo(new Vector3(-20.5f, 0.05f, 75.5f)); level.TestUse("Open the coral chest");
            Check("coral chest", HasItem("charm_d") && !HasItem("sea_key"));
            level.TestMoveTo(new Vector3(19, 0.05f, 73.5f)); level.TestFace(new Vector3(-20, 0, 73.5f)); yield return Shot("gallery");
            level.TestUse("Climb the stairs"); yield return null;
            Check("third floor", level.TestFloor == 2);
            yield return Shot("drowned_hall");

            level.TestMoveTo(new Vector3(0, 0.05f, 121)); level.TestFace(new Vector3(0, 0, 127));
            yield return Open("Look closer: The Heart Gate");
            Check("heart gate opens for four gems", level.TestRoom != null);
            int[] turns = { 3, 4, 1, 2 }; // N earth, E wind, S water, W fire, counting up from empty
            for (int i = 0; i < 4; i++) for (int k = 0; k < turns[i]; k++) Tap("Socket" + i);
            yield return Shot("heart");
            Call("SetHeart");
            Check("chapter 2 solved", Done("c2_final") && HasItem("second_link") && HasItem("chapter3_key"));
            yield return new WaitForSeconds(2);
            yield return Shot("outro");
            outroSeen = true; showSolved = false; level.TestCloseInspect();
            yield return Shot("gate_open");
            LeaveToMap(); yield return new WaitForSeconds(0.5f);
            Check("chapter 3 unlocked", ChapterUnlocked(2));
            Continue(); yield return null; yield return null;
            Check("continue returns to the temple", level is SunkenLevel);

            SaveSystem.Reset();
            Sfx.MusicOn = music0; Sfx.SoundOn = sound0; SetLanguage(arabic0 ? "ar" : "en");
            Debug.Log("[TEST] done");
            Application.Quit();
        }
    }
}
