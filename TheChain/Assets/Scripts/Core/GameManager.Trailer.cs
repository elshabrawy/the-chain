using UnityEngine;

namespace TheChain
{
    // Trailer mode (desktop builds): TheChain.exe -trailer <dir>
    // Plays a scripted run through the chapter at a fixed 30 fps, saves every frame,
    // records every sound the game plays and mixes them into soundtrack.wav.
    public partial class GameManager
    {
        bool trailerRec;
        string trailerDir;
        int trailerFrame;

        System.Collections.IEnumerator TrailerRecorder()
        {
            while (true)
            {
                yield return new WaitForEndOfFrame();
                if (trailerRec) ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(trailerDir, "f" + (trailerFrame++).ToString("00000") + ".png"));
            }
        }

        System.Collections.IEnumerator Trailer(string dir)
        {
            trailerDir = System.IO.Path.Combine(dir, "frames");
            System.IO.Directory.CreateDirectory(trailerDir);
            Time.captureFramerate = 30;
            Sfx.MusicOn = true; Sfx.SoundOn = true;
            var cuts = new System.Collections.Generic.List<float>();
            float start = 0;
            System.Collections.IEnumerator Hold(float s) { yield return new WaitForSeconds(s); }
            void Cut() => cuts.Add(Time.time - start);
            void Fresh(string[] solved, string[] items)
            {
                SaveSystem.Reset(); Save = SaveSystem.Load();
                foreach (var id in solved) Save.Stat(id).solved = true;
                foreach (var it in items) GiveItem(it);
                if (solved.Length > 0) { SetFlag("g1"); foreach (var p0 in chapters[0].puzzles) SetFlag("seen_" + p0.id); }
            }
            System.Collections.IEnumerator Walk(Vector2 dirv, float s, float turnPerSec = 0)
            {
                float t = 0;
                level.autoMove = dirv;
                while (t < s) { if (turnPerSec != 0) level.TestTurn(turnPerSec * Time.deltaTime); t += Time.deltaTime; yield return null; }
                level.autoMove = Vector2.zero;
            }
            System.Collections.IEnumerator Taps(float gap, params string[] parts)
            {
                foreach (var p in parts) { level.TestTap(p); level.TestCloseNote(); yield return Hold(gap); }
            }

            yield return new WaitForSeconds(2f);   // past the splash, not recorded
            StartCoroutine(TrailerRecorder());

            // 1. Cold open in the attic
            Fresh(new string[0], new string[0]);
            OpenExplore(0);
            start = Time.time;
            Sfx.StartRecording(20);
            trailerRec = true;
            Cut();
            yield return Hold(7.5f);
            yield return Walk(new Vector2(0, 1), 1.6f, 20);

            // 2. The bookshelf
            Cut();
            level.TestUse("Search the coat"); level.TestUse("Lift the rug corner");
            level.TestUse("Look closer: Bookshelf");
            yield return Hold(0.8f);
            level.TestTap("Vase"); level.TestCloseNote();
            yield return Hold(1.4f);
            yield return Taps(0.45f, "Book_Blue", "Book_Yellow", "Book_Red", "Book_Green");
            yield return Hold(1.2f);
            level.TestTap("Lens"); level.TestCloseNote();
            yield return Hold(1.2f);

            // 3. The hall
            Cut();
            Fresh(new[] { "c1_p0_box" }, new string[0]);
            OpenExplore(0);
            level.TestMoveTo(new Vector3(12, 0.05f, -8.8f));
            yield return Hold(1.2f);
            foreach (var t in new[] { 0, 2, 4, 6, 8 }) { level.TestMoveTo(new Vector3(11 + t % 3, 0.05f, -6 + t / 3)); yield return Hold(0.35f); }
            level.TestMoveTo(new Vector3(12, 0.05f, -2.5f));
            yield return Hold(0.6f);
            level.TestUse("Look closer: Statue");
            yield return Hold(1.0f);
            level.TestTap("OilFlask"); level.TestCloseNote();
            yield return Hold(1.4f);
            level.TestCloseInspect();
            level.TestUse("Use the brazier");
            level.TestUse("Look closer: Urn");
            yield return Hold(0.6f);
            yield return Taps(0.5f, "Urn", "Urn", "Urn");
            yield return Hold(1.0f);

            // 4. The pillar chamber
            Cut();
            Fresh(new[] { "c1_p0_box", "c1_p1_shadow", "c1_p2_door" }, new[] { "clapper", "tablet_13", "tablet_25", "tablet_49" });
            OpenExplore(0);
            level.TestMoveTo(new Vector3(20.6f, 0.05f, 11.6f));
            level.TestUse("Look closer: Bells");
            yield return Hold(0.8f);
            level.TestTap("Bell1");
            yield return Hold(0.6f);
            yield return Taps(0.7f, "Bell1", "Bell2", "Bell0");
            yield return Hold(1.2f);
            level.TestCloseInspect();
            Cut();
            level.TestMoveTo(new Vector3(24, 0.05f, 17.2f));
            level.TestUse("Look closer: Pillars");
            yield return Hold(0.7f);
            level.TestTap("Slot0"); yield return Hold(0.2f); level.TestChoose("tablet_13"); yield return Hold(0.5f);
            level.TestTap("Slot1"); yield return Hold(0.2f); level.TestChoose("tablet_25"); yield return Hold(0.5f);
            level.TestTap("Slot2"); yield return Hold(0.2f); level.TestChoose("tablet_49");
            yield return Hold(2.4f);
            level.TestCloseInspect();

            // 5. The altar finale
            Cut();
            Fresh(new[] { "c1_p0_box", "c1_p1_shadow", "c1_p2_door", "c1_p3_sequence", "c1_p4_map" },
                  new[] { "chain_gem_1", "chain_gem_2", "chain_gem_3", "chain_gem_4", "star_fragment" });
            SetFlag("altar_lock");
            OpenExplore(0);
            level.TestMoveTo(new Vector3(12.9f, 0.05f, 18.4f));
            yield return Hold(0.6f);
            level.TestUse("Use the broken star"); level.TestChoose("star_fragment");
            yield return Hold(1.2f);
            Vector3[] hp = { new Vector3(9.2f, 0.05f, 17.9f), new Vector3(14.8f, 0.05f, 17.9f), new Vector3(9.2f, 0.05f, 22.2f), new Vector3(14.8f, 0.05f, 22.2f) };
            string[] right = { "chain_gem_3", "chain_gem_1", "chain_gem_4", "chain_gem_2" };
            for (int i = 0; i < 4; i++)
            {
                level.TestMoveTo(hp[i]);
                level.TestUse("Set a part of the Chain Stone"); level.TestChoose(right[i]);
                yield return Hold(0.5f);
            }
            level.TestMoveTo(new Vector3(12, 0.05f, 17.6f));
            yield return Hold(7.5f);

            trailerRec = false;
            float dur = Time.time - start + 3.4f;   // + the title card, added by ffmpeg
            Debug.Log("[TRAILER] frames " + trailerFrame + " cuts " + string.Join(",", cuts));
            System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "cuts.txt"), string.Join("\n", cuts.ConvertAll(c => c.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture))));
            cuts.Add(dur - 3.4f);
            try { Sfx.WriteWav(System.IO.Path.Combine(dir, "soundtrack.wav"), Sfx.MixRecording(dur, cuts.ToArray())); }
            catch (System.Exception e) { System.IO.File.WriteAllText(System.IO.Path.Combine(dir, "error.txt"), e.ToString()); }
            Debug.Log("[TRAILER] done");
            Application.Quit();
        }
    }
}
