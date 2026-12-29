using UnityEngine;

namespace TheChain
{
    // Boots the game in any scene, owns progress, and draws all menus/HUD.
    public partial class GameManager : MonoBehaviour
    {
        enum View { Menu, Map, Puzzle, Settings, Explore, Daily }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<GameManager>() != null) return;
            foreach (var c in FindObjectsByType<Camera>()) Destroy(c.gameObject);
            foreach (var l in FindObjectsByType<Light>()) Destroy(l.gameObject);
            new GameObject("TheChain").AddComponent<GameManager>();
        }

        public SaveData Save { get; private set; }
        ChapterData[] chapters;
        int chapterIdx;
        ChapterData data => chapters[chapterIdx];
        Camera cam;
        CameraSway sway;
        View view = View.Menu;
        PuzzleRoom room;
        ExploreLevel level;
        PuzzleDef current;
        Backdrop backdrop;

        bool showIntro, showJournal, showHint, showSolved, outroSeen;
        string toast; float toastUntil;
        Vector2 journalScroll;
        float fade = 1f;

        // GUI
        const float RefHeight = 720f;
        float scale, vw, vh;
        GUIStyle title, body, button, small, panelStyle, gold, hudStyle;
        Texture2D dimTex, hudTex, vignette, cardLockedTex;

        void Awake()
        {
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Application.targetFrameRate = 60;
            // Automated tests never touch the player's own progress, and tests running side by side don't touch each other's.
            var targs = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < targs.Length; i++) if (targs[i].StartsWith("-") && targs[i].EndsWith("-test")) { SaveSystem.UseTestSlot(targs[i] + "_" + System.IO.Path.GetFileName(targs[i + 1])); Application.runInBackground = true; }
            Save = SaveSystem.Load();
            LoadContent();

            cam = new GameObject("Camera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.06f, 0.12f);
            cam.fieldOfView = 50;
            cam.gameObject.AddComponent<AudioListener>();
            sway = cam.gameObject.AddComponent<CameraSway>();
            cam.gameObject.AddComponent<PostFx>();

            Look.Atmosphere();
            QualitySettings.shadowDistance = 30;
            Sfx.Init(this);
            ShowBackdrop();

            // Shebo Tech intro, skipped by the test and capture modes
            var a0 = System.Environment.GetCommandLineArgs();
            bool tool = false;
            foreach (var x in a0) if (x.StartsWith("-") && (x.EndsWith("-test") || x == "-trailer" || x == "-capture" || x == "-explore-shots")) tool = true;
            if (!tool) SheboTechSplash.Show("The Chain", null);

            // Store-art capture mode (desktop builds): TheChain.exe -capture <dir> [-feature]
            var args = System.Environment.GetCommandLineArgs();
            int ci = System.Array.IndexOf(args, "-capture");
            if (ci >= 0 && ci + 1 < args.Length)
            {
                featureMode = System.Array.IndexOf(args, "-feature") >= 0;
                StartCoroutine(CaptureStoreArt(args[ci + 1]));
            }
            int ei = System.Array.IndexOf(args, "-explore-shots");
            if (ei >= 0 && ei + 1 < args.Length) StartCoroutine(CaptureExplore(args[ei + 1]));
            int ai = System.Array.IndexOf(args, "-attic-test");
            if (ai >= 0 && ai + 1 < args.Length) StartCoroutine(AtticTest(args[ai + 1]));
            int hi = System.Array.IndexOf(args, "-hall-test");
            if (hi >= 0 && hi + 1 < args.Length) StartCoroutine(HallTest(args[hi + 1]));
            int si = System.Array.IndexOf(args, "-symbol-test");
            if (si >= 0 && si + 1 < args.Length) StartCoroutine(SymbolTest(args[si + 1]));
            int pi = System.Array.IndexOf(args, "-pillar-test");
            if (pi >= 0 && pi + 1 < args.Length) StartCoroutine(PillarTest(args[pi + 1]));
            int li = System.Array.IndexOf(args, "-altar-test");
            if (li >= 0 && li + 1 < args.Length) StartCoroutine(AltarTest(args[li + 1]));
            int lb = System.Array.IndexOf(args, "-library-test");
            if (lb >= 0 && lb + 1 < args.Length) StartCoroutine(LibraryTest(args[lb + 1]));
            int tw = System.Array.IndexOf(args, "-tower-test");
            if (tw >= 0 && tw + 1 < args.Length) StartCoroutine(TowerTest(args[tw + 1]));
            int mt = System.Array.IndexOf(args, "-monster-test");
            if (mt >= 0 && mt + 1 < args.Length) StartCoroutine(MonsterTest(args[mt + 1]));
            int po = System.Array.IndexOf(args, "-portrait-test");
            if (po >= 0 && po + 1 < args.Length) StartCoroutine(PortraitTest(args[po + 1]));
            int gu = System.Array.IndexOf(args, "-gun-test");
            if (gu >= 0 && gu + 1 < args.Length) StartCoroutine(GunTest(args[gu + 1]));
            int st = System.Array.IndexOf(args, "-sunken-test");
            if (st >= 0 && st + 1 < args.Length) StartCoroutine(SunkenTest(args[st + 1]));
            int dt = System.Array.IndexOf(args, "-daily-test");
            if (dt >= 0 && dt + 1 < args.Length) StartCoroutine(DailyTest(args[dt + 1]));
            int tr = System.Array.IndexOf(args, "-trailer");
            if (tr >= 0 && tr + 1 < args.Length) StartCoroutine(Trailer(args[tr + 1]));
            int co = System.Array.IndexOf(args, "-cold-shots");
            if (co >= 0 && co + 1 < args.Length) StartCoroutine(ColdShots(args[co + 1]));
        }

        bool featureMode;

        // Test mode (desktop builds): TheChain.exe -symbol-test <dir>. Plays the symbol chamber from a save where the hall is done.
        // -shot-scale N renders test screenshots N times bigger than the window (for store screenshots).
        static int ShotScale { get { var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-shot-scale"); return i >= 0 && i + 1 < a.Length ? int.Parse(a[i + 1]) : 1; } }

        System.Collections.IEnumerator SymbolTest(string dir)
        {
            System.IO.Directory.CreateDirectory(dir);
            Sfx.MusicOn = false; Sfx.SoundOn = false;
            SaveSystem.Reset(); Save = SaveSystem.Load();
            Save.Stat("c1_p0_box").solved = true; Save.Stat("c1_p1_shadow").solved = true; SetFlag("g1");
            var wait = new WaitForSeconds(1.5f);
            yield return wait;
            foreach (var p0 in chapters[0].puzzles) SetFlag("seen_" + p0.id);
            OpenExplore(0);
            int n = 0;
            System.Collections.IEnumerator Shot(string name)
            {
                yield return wait;
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, (n++).ToString("00") + "_" + name + ".png"), ShotScale);
                yield return new WaitForSeconds(0.4f);
            }
            void Check(string what, bool ok) => Debug.Log("[TEST] " + (ok ? "PASS " : "FAIL ") + what);
            var lv = level;

            lv.TestMoveTo(new Vector3(24, 0.05f, -1));
            yield return Shot("room");
            lv.TestUse("Turn the left wheel");
            Check("wheels locked before light", !Save.Stat("c1_p2_door").solved && level != null);

            lv.TestMoveTo(new Vector3(21, 0.05f, -7.2f));
            lv.TestUse("Look closer: Levers");
            lv.TestTap("Lever0"); lv.TestTap("Lever1");
            Check("wrong levers keep the cage shut", !HasFlag("levers_done"));
            lv.TestTap("Lever1"); lv.TestTap("Lever2");
            Check("levers up-down-up open the cage", HasFlag("levers_done"));
            yield return Shot("cage_open");
            lv.TestTap("Trowel");
            Check("trowel", HasItem("trowel"));
            lv.TestCloseInspect();

            lv.TestMoveTo(new Vector3(26.5f, 0.05f, -5.0f));
            lv.TestUse("Look closer: Sand Pit");
            lv.TestTap("Sand"); lv.TestTap("Sand");
            Check("not dug after 2", !HasFlag("dug"));
            lv.TestTap("Sand");
            lv.TestTap("StarPoint");
            Check("star point", HasItem("star_point"));
            yield return Shot("sand");
            lv.TestCloseInspect();

            lv.TestMoveTo(new Vector3(27.6f, 0.05f, 0));
            lv.TestUse("Look closer: Cracked Star");
            lv.TestTap("Star");
            Check("star fixed", HasFlag("star_fixed"));
            lv.TestTap("EyeStone");
            Check("eye stone", HasItem("eye_stone"));
            yield return Shot("star");
            lv.TestCloseInspect();

            lv.TestMoveTo(new Vector3(21, 0.05f, -8.6f));
            lv.TestUse("Look closer: Eye");
            lv.TestTap("EyeSocket");
            Check("eye set", HasFlag("eye_set"));
            lv.TestCloseInspect();

            lv.TestMoveTo(new Vector3(21.3f, 0.05f, -4.2f));
            for (int i = 0; i < 2; i++) lv.TestUse("Turn the mirror");
            Check("wrong mirror angle keeps moons dark", !HasFlag("moons_lit"));
            lv.TestUse("Turn the mirror");
            Check("mirror lights the moons", HasFlag("moons_lit"));
            lv.TestMoveTo(new Vector3(20.5f, 0.05f, -5.5f));
            yield return Shot("beam");

            lv.TestMoveTo(new Vector3(24, 0.05f, 2.4f));
            lv.TestUse("Turn the left wheel"); lv.TestUse("Turn the left wheel");
            lv.TestUse("Turn the middle wheel"); lv.TestUse("Turn the middle wheel");
            lv.TestUse("Turn the right wheel");
            Check("not yet", !Save.Stat("c1_p2_door").solved);
            lv.TestUse("Turn the right wheel");
            Check("door solved", Save.Stat("c1_p2_door").solved);
            yield return Shot("door_open");
            lv.TestMoveTo(new Vector3(24, 0.05f, 3.6f));
            lv.TestUse("Take: Chain Stone (3/4)");
            Check("gem part 3", HasItem("chain_gem_3"));
            Application.Quit();
        }

        // Test mode (desktop builds): TheChain.exe -daily-test <dir>. Plays today's Daily Chain and shares the result.
        System.Collections.IEnumerator DailyTest(string dir)
        {
            System.IO.Directory.CreateDirectory(dir);
            Sfx.MusicOn = false; Sfx.SoundOn = false;
            DailySave.Reset();
            void Check(string what, bool ok) => Debug.Log("[TEST] " + (ok ? "PASS " : "FAIL ") + what);
            void Shot(string name) => ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, name + ".png"), ShotScale);
            // the generator: every day a valid, rising chain with an answer under 10000
            bool allOk = true;
            for (int d = 1; d <= 400; d++) { var pz = DailyChain.Make(d); for (int i = 0; i < 5; i++) if (pz.terms[i] <= 0 || pz.terms[i] >= pz.terms[i + 1]) allOk = false; if (pz.Answer > 9999) allOk = false; }
            Check("400 days of valid chains", allOk);
            Check("same chain for the same day", DailyChain.Make(9).Answer == DailyChain.Make(9).Answer);
            yield return new WaitForSeconds(1f);
            OpenDaily();
            yield return new WaitForSeconds(1.2f);
            int coins0 = Save.coins;
            long ans = dailyPuzzle.Answer;
            DailyGuess((int)ans + 1);
            Check("wrong guess: too high", dailyFeedback.Contains(Loc.T("too high")) && !daily.done);
            dailyShowHint = true;
            yield return new WaitForSeconds(0.8f); Shot("1_playing");
            DailyGuess((int)ans);
            Check("solved, streak 1", daily.won && daily.streak == 1 && daily.played == 1);
            Check("coins rewarded", Save.coins == coins0 + 25);
            Check("stays solved today", DailySave.Load().done);
            yield return new WaitForSeconds(0.8f); Shot("2_done");
            ShareCard("daily");
            yield return new WaitForSeconds(1.5f);
            Check("daily picture saved", System.IO.Directory.GetFiles(Application.persistentDataPath, "share_*.png").Length > 0);
            foreach (var f in System.IO.Directory.GetFiles(Application.persistentDataPath, "share_*.png")) System.IO.File.Copy(f, System.IO.Path.Combine(dir, "3_" + System.IO.Path.GetFileName(f)), true);
            foreach (var f in System.IO.Directory.GetFiles(Application.persistentDataPath, "share_*.png")) System.IO.File.Delete(f);
            // chapter card from a save part-way through
            SaveSystem.Reset(); Save = SaveSystem.Load();
            Save.Stat("c1_p0_box").solved = true; Save.Stat("c1_p0_box").solvedWithoutHints = true; Save.Stat("c1_p1_shadow").solved = true;
            GiveItem("chain_gem_1"); GiveItem("chain_gem_2");
            ShareCard("chapter");
            yield return new WaitForSeconds(1.5f);
            var cards = System.IO.Directory.GetFiles(Application.persistentDataPath, "share_*.png");
            Check("chapter picture saved", cards.Length > 0);
            foreach (var f in cards) { System.IO.File.Copy(f, System.IO.Path.Combine(dir, "4_" + System.IO.Path.GetFileName(f)), true); System.IO.File.Delete(f); }
            DailySave.Reset();
            Application.Quit();
        }

        // Shots of the intro (desktop builds): TheChain.exe -cold-shots <dir>. Splash, menu, then the opening scene.
        System.Collections.IEnumerator ColdShots(string dir)
        {
            System.IO.Directory.CreateDirectory(dir);
            SaveSystem.Reset(); Save = SaveSystem.Load();
            void Shot(string name) => ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, name + ".png"), ShotScale);
            yield return new WaitForSeconds(1.6f); Shot("1_splash");
            yield return new WaitForSeconds(2.4f); Shot("2_menu");
            yield return new WaitForSeconds(0.5f);
            OpenExplore(0);
            yield return new WaitForSeconds(1.2f); Shot("3_stone");
            yield return new WaitForSeconds(1.6f); Shot("4_shatter");
            yield return new WaitForSeconds(1.6f); Shot("5_sealed");
            yield return new WaitForSeconds(3.5f); Shot("6_after");
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        // Test mode (desktop builds): TheChain.exe -altar-test <dir>. The altar from a save where the map room is done.
        System.Collections.IEnumerator AltarTest(string dir)
        {
            System.IO.Directory.CreateDirectory(dir);
            Sfx.MusicOn = false; Sfx.SoundOn = false;
            SaveSystem.Reset(); Save = SaveSystem.Load();
            foreach (var id in new[] { "c1_p0_box", "c1_p1_shadow", "c1_p2_door", "c1_p3_sequence", "c1_p4_map" }) Save.Stat(id).solved = true;
            foreach (var it in new[] { "chain_gem_1", "chain_gem_2", "chain_gem_3", "chain_gem_4", "star_fragment" }) GiveItem(it);
            SetFlag("g1");
            var wait = new WaitForSeconds(1.5f);
            yield return wait;
            foreach (var p0 in chapters[0].puzzles) SetFlag("seen_" + p0.id);
            OpenExplore(0);
            int n = 0;
            System.Collections.IEnumerator Shot(string name)
            {
                yield return wait;
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, (n++).ToString("00") + "_" + name + ".png"), ShotScale);
                yield return new WaitForSeconds(0.4f);
            }
            void Check(string what, bool ok) => Debug.Log("[TEST] " + (ok ? "PASS " : "FAIL ") + what);
            var lv = level;
            const string master = "c1_master";

            lv.TestMoveTo(new Vector3(11, 0.05f, 18.4f));
            lv.TestUse("Turn the altar lock"); lv.TestCode("5317");
            Check("lock opens", HasFlag("altar_lock"));
            lv.TestMoveTo(new Vector3(12.9f, 0.05f, 18.4f));
            lv.TestUse("Use the broken star"); lv.TestChoose("star_fragment");
            Check("star whole, not solved yet", HasFlag("star_whole") && !Save.Stat(master).solved);
            yield return Shot("star");

            Vector3[] hp = { new Vector3(9.2f, 0.05f, 17.9f), new Vector3(14.8f, 0.05f, 17.9f), new Vector3(9.2f, 0.05f, 22.2f), new Vector3(14.8f, 0.05f, 22.2f) };
            string[] right = { "chain_gem_3", "chain_gem_1", "chain_gem_4", "chain_gem_2" };
            lv.TestMoveTo(hp[0]);
            lv.TestUse("Set a part of the Chain Stone"); lv.TestChoose("chain_gem_1");
            Check("wrong part refused", !HasFlag("hollow0") && HasItem("chain_gem_1"));
            yield return Shot("hollow");
            for (int i = 0; i < 4; i++)
            {
                lv.TestMoveTo(hp[i]);
                lv.TestUse("Set a part of the Chain Stone"); lv.TestChoose(right[i]);
                Check("hollow " + i, HasFlag("hollow" + i));
            }
            Check("finale playing", lv.InCinematic);
            lv.TestMoveTo(new Vector3(12, 0.05f, 17.6f));
            yield return new WaitForSeconds(2.6f);
            yield return Shot("finale");
            yield return new WaitForSeconds(3.5f);
            Check("chapter solved", Save.Stat(master).solved);
            Check("chain link in journal", Save.journal.Contains("link|" + master));
            yield return Shot("outro");
            Application.Quit();
        }

        // Test mode (desktop builds): TheChain.exe -pillar-test <dir>. Plays the pillar chamber from a save where the door is open.
        System.Collections.IEnumerator PillarTest(string dir)
        {
            System.IO.Directory.CreateDirectory(dir);
            Sfx.MusicOn = false; Sfx.SoundOn = false;
            SaveSystem.Reset(); Save = SaveSystem.Load();
            foreach (var id in new[] { "c1_p0_box", "c1_p1_shadow", "c1_p2_door" }) Save.Stat(id).solved = true;
            SetFlag("g1");
            var wait = new WaitForSeconds(1.5f);
            yield return wait;
            foreach (var p0 in chapters[0].puzzles) SetFlag("seen_" + p0.id);
            OpenExplore(0);
            int n = 0;
            System.Collections.IEnumerator Shot(string name)
            {
                yield return wait;
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, (n++).ToString("00") + "_" + name + ".png"), ShotScale);
                yield return new WaitForSeconds(0.4f);
            }
            void Check(string what, bool ok) => Debug.Log("[TEST] " + (ok ? "PASS " : "FAIL ") + what);
            var lv = level;
            const string seq = "c1_p3_sequence";

            lv.TestMoveTo(new Vector3(24, 0.05f, 8));
            yield return Shot("room");
            lv.TestMoveTo(new Vector3(24, 0.05f, 14.6f));
            lv.TestUse("Turn the floor dial");
            Check("dial dead before the pillars", !lv.TestCodeOpen());

            lv.TestMoveTo(new Vector3(27.8f, 0.05f, 9.4f));
            lv.TestUse("Look closer: East Wall");
            lv.TestTap("Brick");
            Check("plain brick does nothing", !HasFlag("brick_out"));
            lv.TestTap("LooseBrick");
            lv.TestTap("Tablet13"); lv.TestTap("Clapper");
            Check("tablet 13 and clapper", HasItem("tablet_13") && HasItem("clapper"));
            yield return Shot("brick");
            lv.TestCloseInspect();

            lv.TestMoveTo(new Vector3(20.6f, 0.05f, 11.6f));
            lv.TestUse("Look closer: Bells");
            lv.TestTap("Bell1");
            Check("clapper fitted", HasFlag("clapper_fitted"));
            lv.TestTap("Bell0"); lv.TestTap("Bell1"); lv.TestTap("Bell2");
            Check("wrong bell order", !HasFlag("bells_done"));
            lv.TestTap("Bell1"); lv.TestTap("Bell2"); lv.TestTap("Bell0");
            Check("big, small, middle", HasFlag("bells_done"));
            yield return Shot("bells");
            lv.TestCloseInspect();

            lv.TestMoveTo(new Vector3(26.6f, 0.05f, 15.4f));
            lv.TestUse("Look closer: Keeper");
            lv.TestTap("Tablet25");
            Check("tablet 25", HasItem("tablet_25"));
            yield return Shot("keeper");
            lv.TestCloseInspect();

            lv.TestMoveTo(new Vector3(24, 0.05f, 9.7f));
            lv.TestUse("Look closer: Mosaic");
            // starting turns {1,2,3,1}: tile 0 needs 3, tile 1 needs 2, tile 2 needs 1, tile 3 needs 3
            int[] need = { 3, 2, 1, 3 };
            for (int t = 0; t < 4; t++) for (int k = 0; k < need[t]; k++) { if (t == 3 && k == 2) Check("mosaic not done early", !HasFlag("mosaic_done")); lv.TestTap("Mosaic" + t); }
            Check("mosaic done", HasFlag("mosaic_done"));
            lv.TestTap("Tablet49");
            Check("tablet 49", HasItem("tablet_49"));
            yield return Shot("mosaic");
            lv.TestCloseInspect();

            lv.TestMoveTo(new Vector3(24, 0.05f, 17.2f));
            lv.TestUse("Look closer: Pillars");
            lv.TestTap("Slot0"); lv.TestChoose("tablet_25");
            lv.TestTap("Slot1"); lv.TestChoose("tablet_13");
            lv.TestTap("Slot2"); lv.TestChoose("tablet_49");
            Check("wrong order stays dark", !HasFlag("pillars_lit"));
            lv.TestTap("Slot0"); lv.TestTap("Slot1");
            lv.TestTap("Slot0"); lv.TestChoose("tablet_13");
            lv.TestTap("Slot1"); lv.TestChoose("tablet_25");
            Check("pillars lit", HasFlag("pillars_lit"));
            yield return Shot("pillars");
            lv.TestCloseInspect();

            lv.TestMoveTo(new Vector3(24, 0.05f, 14.6f));
            lv.TestUse("Turn the floor dial"); lv.TestCode("98");
            Check("98 rejected", !Save.Stat(seq).solved);
            lv.TestUse("Turn the floor dial"); lv.TestCode("97");
            Check("97 solves it", Save.Stat(seq).solved && HasItem("silver_key"));
            lv.TestMoveTo(new Vector3(21, 0.05f, 14.4f));
            yield return Shot("chest");
            lv.TestUse("Take: Chain Stone (4/4)");
            Check("gem part 4", HasItem("chain_gem_4"));
            Application.Quit();
        }

        // Test mode (desktop builds): TheChain.exe -hall-test <dir>. Plays the whole hall from a save where the attic is done.
        System.Collections.IEnumerator HallTest(string dir)
        {
            System.IO.Directory.CreateDirectory(dir);
            Sfx.MusicOn = false; Sfx.SoundOn = false;
            SaveSystem.Reset(); Save = SaveSystem.Load();
            Save.Stat("c1_p0_box").solved = true; SetFlag("g1");
            var wait = new WaitForSeconds(1.5f);
            yield return wait;
            foreach (var p0 in chapters[0].puzzles) SetFlag("seen_" + p0.id);
            OpenExplore(0);
            int n = 0;
            System.Collections.IEnumerator Shot(string name)
            {
                yield return wait;
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, (n++).ToString("00") + "_" + name + ".png"), ShotScale);
                yield return new WaitForSeconds(0.4f);
            }
            void Check(string what, bool ok) => Debug.Log("[TEST] " + (ok ? "PASS " : "FAIL ") + what);
            var lv = level;

            lv.TestMoveTo(new Vector3(12, 0.05f, -8.8f));
            yield return Shot("hall_from_south");
            // floor tiles: a wrong step (tile 1), then the pattern, undoing tile 1 on the way
            foreach (var t in new[] { 1, 0, 2, 4, 6, 1, 8 })
            {
                lv.TestMoveTo(new Vector3(11 + t % 3, 0.05f, -6 + t / 3));
                yield return null; yield return null;
            }
            Check("tile pattern opens the statue", HasFlag("tiles_done"));
            lv.TestMoveTo(new Vector3(12, 0.05f, -2.5f));
            yield return Shot("tiles");

            lv.TestUse("Look closer: Statue"); lv.TestTap("OilFlask");
            Check("oil flask", HasItem("oil_flask"));
            yield return Shot("statue");
            lv.TestCloseInspect();
            lv.TestUse("Use the brazier");
            Check("oil poured", HasFlag("brazier_oil"));

            lv.TestUse("Look closer: Urn");
            lv.TestTap("Urn"); lv.TestTap("Urn");
            Check("urn not broken after 2 taps", !HasFlag("urn_broken"));
            lv.TestTap("Urn");
            Check("urn broken", HasFlag("urn_broken"));
            yield return Shot("urn");
            lv.TestTap("Flint"); lv.TestTap("Weight_4");
            Check("flint and weight 4", HasItem("flint") && HasItem("weight_4"));
            lv.TestCloseInspect();
            lv.TestUse("Use the brazier");
            Check("brazier lit", HasFlag("brazier_lit"));

            foreach (var v in new[] { 1, 2, 8 }) lv.TestUse("Take: Bronze Weight " + v);
            Check("all four weights", HasItem("weight_1") && HasItem("weight_2") && HasItem("weight_8"));

            lv.TestUse("Look closer: Scale");
            lv.TestTap("PanCrown");
            Check("crown pinned before balance", !HasItem("crown_piece"));
            lv.TestTap("RightPan"); lv.TestChoose("weight_4");
            lv.TestTap("RightPan"); lv.TestChoose("weight_8");
            Check("12 is not balanced", !HasFlag("scale_done"));
            yield return Shot("scale_heavy");
            lv.TestTap("PanWeight_4");
            Check("weight taken back", HasItem("weight_4"));
            lv.TestTap("RightPan"); lv.TestChoose("weight_2");
            lv.TestTap("RightPan"); lv.TestChoose("weight_1");
            Check("8+2+1 balances", HasFlag("scale_done"));
            lv.TestTap("PanCrown");
            Check("crown taken", HasItem("crown_piece"));
            yield return Shot("scale_balanced");
            lv.TestCloseInspect();

            lv.TestUse("Place a piece"); lv.TestChoose("crown_piece");
            lv.TestUse("Turn the crown"); lv.TestUse("Turn the crown");
            Check("hall solved", Save.Stat("c1_p1_shadow").solved);
            lv.TestMoveTo(new Vector3(10.5f, 0.05f, -1.2f));
            yield return Shot("sun_wall");
            lv.TestUse("Take: Chain Stone (2/4)");
            Check("gem part 2", HasItem("chain_gem_2"));
            yield return Shot("done");
            Application.Quit();
        }

        // Test mode (desktop builds): TheChain.exe -attic-test <dir>. Plays the whole attic from a fresh save.
        System.Collections.IEnumerator AtticTest(string dir)
        {
            System.IO.Directory.CreateDirectory(dir);
            Sfx.MusicOn = false; Sfx.SoundOn = false;
            SaveSystem.Reset(); Save = SaveSystem.Load();
            var wait = new WaitForSeconds(1.5f);
            yield return wait;
            foreach (var p0 in chapters[0].puzzles) SetFlag("seen_" + p0.id);
            OpenExplore(0);
            int n = 0;
            System.Collections.IEnumerator Shot(string name)
            {
                yield return wait;
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, (n++).ToString("00") + "_" + name + ".png"), ShotScale);
                yield return new WaitForSeconds(0.4f);
            }
            void Check(string what, bool ok) => Debug.Log("[TEST] " + (ok ? "PASS " : "FAIL ") + what);
            var lv = level;

            yield return Shot("attic");
            lv.TestUse("Search the coat"); lv.TestUse("Lift the rug corner");
            lv.TestUse("Look closer: Bookshelf"); lv.TestTap("Vase");
            Check("three gears", HasItem("gear_1") && HasItem("gear_2") && HasItem("gear_3"));
            yield return Shot("shelf");
            lv.TestTap("Book_Red"); lv.TestTap("Book_Blue"); lv.TestTap("Book_Green"); lv.TestTap("Book_Yellow");
            Check("wrong book order rejected", !HasFlag("books"));
            foreach (var b in new[] { "Book_Blue", "Book_Yellow", "Book_Red", "Book_Green" }) lv.TestTap(b);
            Check("books open the compartment", HasFlag("books"));
            yield return Shot("compartment");
            lv.TestTap("Lens");
            Check("lens taken", HasItem("lens"));
            lv.TestCloseInspect();

            lv.TestUse("Look closer: Desk");
            lv.TestTap("Drawer");
            Check("drawer locked without key", !HasFlag("drawer_open"));
            lv.TestCloseNote();
            lv.TestLens(true); lv.TestTap("Letter");
            Check("lens reveals the letter", HasFlag("lens_letter"));
            yield return Shot("letter_lens");
            lv.TestCloseNote(); lv.TestLens(false); lv.TestCloseInspect();

            lv.TestUse("Look closer: Clock");
            lv.TestTap("GearPlate");
            Check("gears fitted", HasFlag("gears_in"));
            for (int i = 0; i < 4; i++) lv.TestTap("HourKnob");
            lv.TestTap("MinuteKnob"); lv.TestTap("MinuteKnob");
            Check("clock opens at 4:10", HasFlag("clock_open"));
            yield return Shot("clock");
            lv.TestTap("BrassKey");
            Check("brass key", HasItem("brass_key"));
            lv.TestCloseInspect();

            lv.TestUse("Look closer: Desk");
            lv.TestTap("Drawer"); lv.TestTap("SunDisc");
            Check("drawer opened, sun disc taken", HasFlag("drawer_open") && HasItem("sun_disc"));
            yield return Shot("drawer");
            lv.TestCloseInspect();

            lv.TestUse("Look closer: Old Box");
            lv.TestTap("DiscSlot");
            Check("disc placed", HasFlag("disc_placed"));
            yield return Shot("box_south");
            lv.TestView(1);
            yield return Shot("box_east");
            lv.TestTap("Padlock"); lv.TestCode("999");
            Check("wrong code rejected", !Save.Stat("c1_p0_box").solved);
            lv.TestCode("142");
            Check("box solved", Save.Stat("c1_p0_box").solved);
            lv.TestView(0);
            yield return Shot("box_open");
            lv.TestTap("Gem"); lv.TestTap("BronzeKey");
            Check("gem part and bronze key", HasItem("chain_gem_1") && HasItem("bronze_key"));
            lv.TestCloseInspect();
            lv.TestUse("Open the bronze chest");
            Check("bronze key opens the chest", HasItem("charm_a") && !HasItem("bronze_key"));
            yield return Shot("done");
            Application.Quit();
        }

        // Test mode (desktop builds): TheChain.exe -explore-shots <dir>. Walks the camera through Chapter 1's rooms.
        System.Collections.IEnumerator CaptureExplore(string dir)
        {
            System.IO.Directory.CreateDirectory(dir);
            Sfx.MusicOn = false; Sfx.SoundOn = false;
            var wait = new WaitForSeconds(2f);
            yield return wait;
            foreach (var p0 in chapters[0].puzzles) SetFlag("seen_" + p0.id);
            OpenExplore(0);
            Vector3[] spots = { new Vector3(-1, 0.05f, -1.5f), new Vector3(11, 0.05f, -1.5f), new Vector3(23, 0.05f, 1.5f), new Vector3(24, 0.05f, 9), new Vector3(11, 0.05f, 10), new Vector3(13, 0.05f, 19) };
            for (int i = 0; i < spots.Length; i++)
            {
                var p = FindAnyObjectByType<ExplorePlayer>();
                var cc = p.GetComponent<CharacterController>();
                cc.enabled = false; p.transform.position = spots[i]; cc.enabled = true;
                cam.GetComponent<FollowCam>().Snap();
                yield return wait;
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "room" + i + ".png"));
                yield return wait;
            }
            Application.Quit();
        }

        System.Collections.IEnumerator CaptureStoreArt(string dir)
        {
            System.IO.Directory.CreateDirectory(dir);
            Sfx.MusicOn = false; Sfx.SoundOn = false;
            var wait = new WaitForSeconds(2.5f);
            yield return wait;
            if (featureMode)
            {
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "feature.png"));
                yield return wait;
                Application.Quit();
                yield break;
            }
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "01_menu.png"));
            yield return wait;
            for (int i = 0; i < data.puzzles.Length; i++)
            {
                OpenPuzzle(data.puzzles[i]);
                showIntro = false;
                yield return wait;
                ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, (i + 2).ToString("00") + "_" + data.puzzles[i].id + ".png"));
                yield return wait;
            }
            SetLanguage("ar");
            GoTo(View.Map);
            yield return wait;
            ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(dir, "09_map_arabic.png"));
            yield return wait;
            SetLanguage("en");
            Sfx.MusicOn = true; Sfx.SoundOn = true;
            Application.Quit();
        }

        void LoadContent()
        {
            var list = new System.Collections.Generic.List<ChapterData>();
            for (int n = 1; ; n++)
            {
                var c = ChapterData.Load(Loc.Arabic ? "chapter" + n + "_ar" : "chapter" + n);
                if (c == null || c.puzzles == null) c = ChapterData.Load("chapter" + n);
                if (c == null || c.puzzles == null) break;
                list.Add(c);
            }
            chapters = list.ToArray();
            chapterIdx = Mathf.Clamp(Save.chapter - 1, 0, chapters.Length - 1);
        }

        int ChapterOf(string id)
        {
            for (int c = 0; c < chapters.Length; c++)
                if (System.Array.Exists(chapters[c].puzzles, p => p.id == id)) return c;
            return -1;
        }

        void SetChapter(int c)
        {
            chapterIdx = Mathf.Clamp(c, 0, chapters.Length - 1);
            Save.chapter = chapterIdx + 1;
        }

        // A chapter opens when the last puzzle of the chapter before it is solved.
        bool ChapterUnlocked(int c)
        {
            if (c <= 0) return true;
            var prev = chapters[c - 1].puzzles;
            return Save.Stat(prev[prev.Length - 1].id).solved;
        }

        // ---------- Progress API (used by rooms) ----------

        public void FadeIn() => fade = 1f;

        public void Toast(string msg, float seconds = 2.5f) { toast = Loc.T(msg); toastUntil = Time.time + seconds; }

        public void RegisterWrong(string id)
        {
            Save.Stat(id).wrongAttempts++;
            SaveSystem.Save(Save);
            Sfx.Play(Sfx.Wrong);
        }

        public void CollectShard(string id)
        {
            Save.Stat(id).shard = true;
            AddJournal("shard|" + id);
            UpdateMasterShard();
            SaveSystem.Save(Save);
            Toast("Relic Shard found!");
            Sfx.Play(Sfx.Shard);
        }

        public void SolvePuzzle(string id)
        {
            var s = Save.Stat(id);
            var d = Def(id);
            if (!s.solved)
            {
                s.solved = true;
                s.solvedWithoutHints = s.hintLevel == 0;
                Save.coins += d.rewardCoins;
                for (int i = 0; i < d.journalOnSolve.Length; i++) AddJournal(id + "|solve|" + i);
                if (d.rewardItems != null)
                    foreach (var it in d.rewardItems) if (!Save.items.Contains(it)) Save.items.Add(it);
                if (!string.IsNullOrEmpty(d.next)) Save.currentPuzzle = d.next;
            }
            UpdateMasterShard();
            SaveSystem.Save(Save);
            Sfx.Play(string.IsNullOrEmpty(d.outro) ? Sfx.Solve : Sfx.Chapter);
            if (view == View.Explore)
            {
                // While exploring, a solved stage is a short message; only the chapter's end stops the game.
                AddJournal("link|" + id);
                SaveSystem.Save(Save);
                Haptics.Heavy();
                if (string.IsNullOrEmpty(d.outro)) { banner = id; bannerGem = null; bannerStart = Time.time; bannerUntil = Time.time + 4.5f; return; }
                current = d; outroSeen = false;
            }
            Invoke(nameof(ShowSolved), 1.4f);
        }

        void ShowSolved() => showSolved = true;

        // A banner over the explore view: a finished room (with its stars), or a part of the Chain Stone.
        string banner, bannerGem; float bannerUntil, bannerStart;
        public void GemFound(string item) { bannerGem = item; banner = null; bannerStart = Time.time; bannerUntil = Time.time + 3.5f; }

        void DrawBanner()
        {
            if (Time.time > bannerUntil || (banner == null && bannerGem == null)) return;
            float t = Time.time - bannerStart, k = Mathf.Clamp01(t * 3f), pop = 1 + 0.15f * Mathf.Sin(Mathf.Clamp01(t * 2.5f) * Mathf.PI);
            float a = Mathf.Clamp01((bannerUntil - Time.time) * 2f);
            var c0 = GUI.color; GUI.color = new Color(1, 1, 1, a * k);
            float w = 560 * pop, h = 170 * pop;
            var r = new Rect(vw / 2 - w / 2, 150, w, h);
            GUI.Box(r, GUIContent.none, panelStyle);
            if (banner != null)
            {
                var s = Save.Stat(banner);
                Text(new Rect(r.x, r.y + 10, r.width, 40), "Room complete!", new GUIStyle(title) { fontSize = 30 });
                Text(new Rect(r.x, r.y + 48, r.width, 30), DefTitle(banner), new GUIStyle(body) { alignment = TextAnchor.MiddleCenter }, false);
                int shown = Mathf.Clamp((int)(t * 4f), 0, s.Stars);
                GUI.Label(new Rect(r.x, r.y + 78, r.width, 50), Stars(shown), new GUIStyle(title) { fontSize = 44, font = null });
                Text(new Rect(r.x, r.y + 128, r.width, 30), "+" + Def(banner).rewardCoins + " " + Loc.T("coins") + "   " + (s.solvedWithoutHints ? "" : Loc.T("Tip: solve without hints for another star.")), new GUIStyle(small) { alignment = TextAnchor.MiddleCenter }, false);
            }
            else
            {
                int have = 0; for (int i = 1; i <= 4; i++) if (HasItem("chain_gem_" + i)) have++;
                Text(new Rect(r.x, r.y + 14, r.width, 40), "The Chain Stone", new GUIStyle(title) { fontSize = 30 });
                string row = ""; for (int i = 1; i <= 4; i++) row += HasItem("chain_gem_" + i) ? "● " : "○ ";
                GUI.Label(new Rect(r.x, r.y + 56, r.width, 56), row.Trim(), new GUIStyle(title) { fontSize = 48, font = null, normal = { textColor = new Color(0.6f, 0.85f, 1f) } });
                Text(new Rect(r.x, r.y + 116, r.width, 34), have == 4 ? Loc.T("All four parts! Bring them to the altar.") : Loc.T("Part") + " " + have + " / 4", new GUIStyle(body) { alignment = TextAnchor.MiddleCenter }, false);
            }
            GUI.color = c0;
        }

        // ---------- Explore API (used by walkable chapters) ----------

        public void GiveItem(string id) { if (!Save.items.Contains(id)) Save.items.Add(id); SaveSystem.Save(Save); }
        public void TakeItem(string id) { Save.items.Remove(id); SaveSystem.Save(Save); }
        public bool HasFlag(string f) => Save.items.Contains("flag:" + f);
        public void SetFlag(string f) => GiveItem("flag:" + f);
        public string DefTitle(string id) => Def(id)?.title ?? "";
        public bool ModalOpen => showHint || showJournal || showSolved || overlayImage != null;
        public void OpenJournal() => showJournal = true;
        public void OpenHint(PuzzleDef stage) { current = stage; showHint = true; }
        public void LeaveToMap() => GoTo(View.Map);
        public GUIStyle HudStyle => hudStyle;
        public GUIStyle SmallStyle => small;
        public GUIStyle TitleStyle => title;
        public GUIStyle ButtonStyle => button;

        public void DrawHudBar()
        {
            GUI.DrawTexture(new Rect(0, 0, vw, 72), hudTex);
            GUI.DrawTexture(new Rect(0, 72, vw, 2), Look.Rounded(Build.Gold, Build.Gold, 4, 1, 1));
        }

        public void StartStage(string id)
        {
            var d = Def(id);
            if (d == null) return;
            Save.currentPuzzle = id;
            if (d.journalOnStart != null) for (int i = 0; i < d.journalOnStart.Length; i++) AddJournal(id + "|start|" + i);
            SaveSystem.Save(Save);
        }

        void OpenExplore(int chapter)
        {
            CloseRoom();
            if (backdrop != null) backdrop.gameObject.SetActive(false);
            SetChapter(chapter);
            SaveSystem.Save(Save);
            sway.enabled = false;
            var lv = new GameObject("Level");
            string first = data.puzzles[0].id;
            level = first.StartsWith("c4_") ? lv.AddComponent<TowerLevel>() : first.StartsWith("c3_") ? (ExploreLevel)lv.AddComponent<LibraryLevel>() : first.StartsWith("c2_") ? lv.AddComponent<SunkenLevel>() : lv.AddComponent<TempleLevel>();
            level.Init(this, data, cam);
            current = level.CurrentStage;
            view = View.Explore;
            fade = 1f;
            overlayImage = null; outroSeen = false;
            showIntro = false; showSolved = false; showHint = false; showJournal = false;
            Sfx.Music(1 + chapterIdx * 6);
        }

        void DrawExplore()
        {
            if (level == null) return;
            if (!showHint) current = level.CurrentStage;
            level.DrawGUI(vw);
            if (!level.InCinematic) DrawBanner();
            if (showSolved) DrawSolved();
            if (showHint) DrawHint();
            if (showJournal) DrawJournal();
        }

        // The last puzzle of each chapter has no shard of its own: its third star needs every other shard.
        void UpdateMasterShard()
        {
            foreach (var ch in chapters)
            {
                var master = ch.puzzles[ch.puzzles.Length - 1];
                bool all = true;
                foreach (var p in ch.puzzles) if (p != master && !Save.Stat(p.id).shard) all = false;
                Save.Stat(master.id).shard = all;
            }
        }

        public bool HasItem(string id) => Save.items.Contains(id);

        // Journal entries are stored as references so they follow the current language.
        void AddJournal(string entryRef) { if (!Save.journal.Contains(entryRef)) Save.journal.Add(entryRef); }

        string JournalText(string entryRef)
        {
            var parts = entryRef.Split('|');
            if (parts.Length == 2 && parts[0] == "intro" && int.TryParse(parts[1], out int ci) && ci < chapters.Length) return chapters[ci].intro;
            if (parts.Length == 2 && parts[0] == "link") return ChainLink(parts[1]);
            if (parts.Length == 2 && parts[0] == "shard") return Loc.T("Relic Shard found in") + " \"" + (Def(parts[1])?.title ?? parts[1]) + "\".";
            if (parts.Length == 3)
            {
                var d = Def(parts[0]);
                var arr = d == null ? null : parts[1] == "start" ? d.journalOnStart : d.journalOnSolve;
                int i = int.Parse(parts[2]);
                if (arr != null && i < arr.Length) return arr[i];
            }
            return entryRef; // legacy plain-text entry
        }

        // "Every answer creates another question": each solved room's answer is kept as a link of the chain.
        public static string LinkAnswer(string id)
        {
            switch (id)
            {
                case "c1_p0_box": return "142";
                case "c1_p1_shadow": return "XI";
                case "c1_p2_door": return "SUN · EYE · MOON";
                case "c1_p3_sequence": return "97";
                case "c1_p4_map": return "7 · 1 · 3 · 5";
                case "c1_master": return "5317";
                case "c3_p0_reading": return "3 · 4 · 5 · 9";
                case "c3_p1_stacks": return "STAR IV";
                case "c3_p2_scriptorium": return "3751";
                case "c3_p3_observatory": return "N · W · E";
                case "c3_final": return "4324";
                case "c4_p0_gate": return "EVERY ANSWER CREATES ANOTHER QUESTION";
                case "c4_p1_gallery": return "STAR · HEART · BOOK · ?";
                case "c4_p2_clock": return "3:45";
                case "c4_final": return "7943";
                default: return null;
            }
        }

        string ChainLink(string id)
        {
            var ans = LinkAnswer(id);
            string t = Loc.T("Link of the chain") + ": " + (Def(id)?.title ?? id);
            return ans == null ? t : t + "  —  " + Loc.T("answer") + ": " + ans;
        }

        public PuzzleDef Def(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var ch in chapters)
            {
                var d = System.Array.Find(ch.puzzles, p => p.id == id);
                if (d != null) return d;
            }
            return null;
        }

        bool Unlocked(int i)
        {
            if (!ChapterUnlocked(chapterIdx)) return false;
            var ps = data.puzzles;
            if (!data.freeOrder) return i == 0 || Save.Stat(ps[i - 1].id).solved;
            if (i < ps.Length - 1) return true; // every shrine is open from the hall
            for (int k = 0; k < ps.Length - 1; k++) if (!Save.Stat(ps[k].id).solved) return false;
            return true;
        }

        void ShowBackdrop()
        {
            if (backdrop == null)
            {
                backdrop = new GameObject("Backdrop").AddComponent<Backdrop>();
                backdrop.Build();
            }
            backdrop.gameObject.SetActive(true);
            sway.Set(backdrop.CameraPos, backdrop.LookAt);
            Sfx.Music(0);
        }

        void GoTo(View v)
        {
            if (v != View.Puzzle) { CloseRoom(); ShowBackdrop(); }
            view = v;
            fade = Mathf.Max(fade, 0.6f);
        }

        void OpenPuzzle(PuzzleDef d)
        {
            CloseRoom();
            if (backdrop != null) backdrop.gameObject.SetActive(false);
            current = d;
            SetChapter(ChapterOf(d.id));
            Save.currentPuzzle = d.id;
            if (d.journalOnStart != null) for (int i = 0; i < d.journalOnStart.Length; i++) AddJournal(d.id + "|start|" + i);
            SaveSystem.Save(Save);

            var go = new GameObject("Room_" + d.id);
            switch (d.id)
            {
                case "c1_p0_box": room = go.AddComponent<BoxRoom>(); break;
                case "c1_p1_shadow": room = go.AddComponent<ShadowRoom>(); break;
                case "c1_p2_door": room = go.AddComponent<DoorRoom>(); break;
                case "c1_p3_sequence": room = go.AddComponent<SequenceRoom>(); break;
                case "c1_p4_map": room = go.AddComponent<MapRoom>(); break;
                case "c1_master": room = go.AddComponent<MasterRoom>(); break;
                case "c2_r1_water": room = go.AddComponent<WaterRoom>(); break;
                case "c2_r2_fire": room = go.AddComponent<FireRoom>(); break;
                case "c2_r3_earth": room = go.AddComponent<EarthRoom>(); break;
                case "c2_r4_wind": room = go.AddComponent<WindRoom>(); break;
                case "c2_final": room = go.AddComponent<HeartRoom>(); break;
            }
            room.Init(this, d);
            sway.Set(room.CameraPos, room.CameraLookAt);
            view = View.Puzzle;
            fade = 1f;
            overlayImage = null; outroSeen = false;
            showIntro = true; showSolved = false; showHint = false; showJournal = false;
            Sfx.Music(System.Array.IndexOf(data.puzzles, d) + 1 + chapterIdx * 6);
        }

        void CloseRoom()
        {
            CancelInvoke();
            if (room != null) Destroy(room.gameObject);
            room = null;
            if (level != null) Destroy(level.gameObject);
            level = null;
            var fc = cam.GetComponent<FollowCam>();
            if (fc != null) fc.enabled = false;
            sway.enabled = true;
        }

        void BuyHint()
        {
            var s = Save.Stat(current.id);
            if (s.hintLevel >= 3) return;
            int cost = current.hintCosts[s.hintLevel];
            if (Save.coins < cost) { Toast("Not enough coins."); return; }
            Save.coins -= cost;
            s.hintLevel++;
            // A hint for one step of a room counts against the whole room's "no hints" star.
            int dot = current.id.IndexOf('.');
            if (dot > 0) { var parent = Save.Stat(current.id.Substring(0, dot)); parent.hintLevel = Mathf.Max(parent.hintLevel, 1); }
            SaveSystem.Save(Save);
            Sfx.Play(Sfx.Hint);
        }

        // ---------- GUI helpers ----------

        void InitStyles()
        {
            if (title != null) return;
            var serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Palatino Linotype", "Noto Serif", "serif" }, 32);
            var fill = new Color(0.06f, 0.09f, 0.17f, 0.95f);
            var edge = new Color(0.72f, 0.56f, 0.25f, 1f);

            dimTex = Solid(new Color(0, 0, 0, 0.65f));
            hudTex = Solid(new Color(0.03f, 0.05f, 0.1f, 0.82f));
            vignette = Look.Vignette();
            cardLockedTex = Look.Rounded(new Color(0.05f, 0.06f, 0.1f, 0.9f), new Color(0.3f, 0.3f, 0.35f));

            panelStyle = new GUIStyle { normal = { background = Look.Rounded(fill, edge) }, border = new RectOffset(16, 16, 16, 16) };
            title = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Build.Gold } };
            if (!Loc.Arabic) title.font = serif;
            gold = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = Build.Gold } };
            body = new GUIStyle(GUI.skin.label) { fontSize = 20, wordWrap = true, normal = { textColor = new Color(0.92f, 0.9f, 0.84f) } };
            small = new GUIStyle(body) { fontSize = 16, normal = { textColor = new Color(0.75f, 0.73f, 0.68f) } };
            hudStyle = new GUIStyle(gold) { fontSize = 24, alignment = TextAnchor.MiddleLeft };

            button = new GUIStyle
            {
                fontSize = 21, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter,
                border = new RectOffset(16, 16, 16, 16), padding = new RectOffset(10, 10, 6, 6),
            };
            button.normal.background = Look.Rounded(new Color(0.1f, 0.13f, 0.22f, 0.97f), edge);
            button.hover.background = Look.Rounded(new Color(0.16f, 0.19f, 0.3f, 0.97f), new Color(0.95f, 0.78f, 0.4f));
            button.active.background = Look.Rounded(new Color(0.3f, 0.23f, 0.1f, 0.97f), new Color(1f, 0.85f, 0.5f));
            button.normal.textColor = Build.Gold;
            button.hover.textColor = new Color(1f, 0.88f, 0.55f);
            button.active.textColor = Color.white;
        }

        static Texture2D Solid(Color c) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t; }

        public bool Btn(Rect r, string label)
        {
            bool enabled = GUI.enabled;
            var c = GUI.color;
            if (!enabled) GUI.color = new Color(1, 1, 1, 0.4f);
            bool clicked = GUI.Button(r, Loc.Shape(Loc.T(label)), button);
            GUI.color = c;
            if (clicked) Sfx.Play(Sfx.Click);
            return clicked;
        }

        // Label that handles translation, Arabic shaping and right-to-left wrapping.
        public void Text(Rect r, string s, GUIStyle style, bool translate = true) => Loc.Label(r, translate ? Loc.T(s) : s, style);

        public GUIStyle BodyStyle => body;
        public GUIStyle GoldStyle => gold;

        void Update()
        {
            if (fade > 0) fade = Mathf.Max(0, fade - Time.deltaTime * 1.6f);
            HandleWorldTap();
        }

        // Taps on 3D objects. Reads touches directly (IMGUI does not reliably report touches on Android).
        void HandleWorldTap()
        {
            if (view != View.Puzzle || room == null || showIntro || showJournal || showHint || showSolved || overlayImage != null) return;

            Vector2? tap = null;
            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Began) tap = t.position;
            }
            else if (Input.GetMouseButtonDown(0)) tap = Input.mousePosition;
            if (tap == null) return;

            // Ignore taps on the top HUD and the bottom control panel.
            float s = Screen.height / RefHeight;
            float vy = (Screen.height - tap.Value.y) / s;
            if (vy < 76 || vy > RefHeight - 152) return;

            var ray = cam.ScreenPointToRay(tap.Value);
            if (Physics.Raycast(ray, out var hit, 100f)) room.OnWorldClick(hit);
        }

        void OnGUI()
        {
            InitStyles();
            Vector2 rawMouse = Event.current.mousePosition; // screen pixels, y down (identity matrix)
            scale = Screen.height / RefHeight;
            vw = Screen.width / scale; vh = RefHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));

            if (shareMode != null) { DrawShareCard(); return; }
            GUI.DrawTexture(new Rect(0, 0, vw, vh), vignette);

            switch (view)
            {
                case View.Menu: DrawMenu(); break;
                case View.Map: DrawMap(); break;
                case View.Puzzle: DrawPuzzle(); break;
                case View.Settings: DrawSettings(); break;
                case View.Explore: DrawExplore(); break;
                case View.Daily: DrawDaily(); break;
            }

            if (Time.time < toastUntil)
            {
                var r = new Rect(vw / 2 - 300, 88, 600, 54);
                GUI.Box(r, GUIContent.none, panelStyle);
                Loc.Label(r, toast, new GUIStyle(body) { alignment = TextAnchor.MiddleCenter });
            }

            if (fade > 0)
            {
                var c = GUI.color; GUI.color = new Color(0, 0, 0, fade);
                GUI.DrawTexture(new Rect(0, 0, vw, vh), Texture2D.whiteTexture);
                GUI.color = c;
            }

        }

        void DrawMenu()
        {
            if (featureMode)
            {
                Text(new Rect(0, vh * 0.30f, vw, 120), "THE CHAIN", new GUIStyle(title) { fontSize = 110 });
                Text(new Rect(0, vh * 0.30f + 120, vw, 60), "Connected Minds", new GUIStyle(body) { fontSize = 38, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Italic, normal = { textColor = new Color(0.9f, 0.82f, 0.62f) } });
                return;
            }
            Text(new Rect(0, 80, vw, 80), "THE CHAIN", new GUIStyle(title) { fontSize = 72 });
            Text(new Rect(0, 158, vw, 40), "Connected Minds", new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Italic, normal = { textColor = new Color(0.8f, 0.75f, 0.6f) } });

            float x = vw / 2 - 160, y = 226, h = 58, step = 68;
            if (Btn(new Rect(x, y, 320, h), "Continue")) Continue();
            var dl = DailySave.Load();
            if (Btn(new Rect(x, y + step, 320, h), dl.done ? "Daily Chain: solved" : "Daily Chain")) OpenDaily();
            if (!dl.done) { var c1 = GUI.color; GUI.color = new Color(1, 1, 1, 0.6f + 0.4f * Mathf.Sin(Time.time * 4)); GUI.Label(new Rect(x + 290, y + step - 6, 40, 30), "●", new GUIStyle(gold) { font = null, normal = { textColor = new Color(1f, 0.45f, 0.35f) } }); GUI.color = c1; }
            if (Btn(new Rect(x, y + step * 2, 320, h), "Chapters")) GoTo(View.Map);
            if (Btn(new Rect(x, y + step * 3, 320, h), "Journal")) { GoTo(View.Map); showJournal = true; }
            if (Btn(new Rect(x, y + step * 4, 320, h), "Settings")) GoTo(View.Settings);
            Text(new Rect(24, vh - 50, 400, 36), Loc.T("Coins") + ": " + Save.coins, gold, false);
            var hp = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
            hp.normal.textColor = new Color(0.8f, 0.75f, 0.6f, 0.55f + 0.25f * Mathf.Sin(Time.time * 2f));
            Text(new Rect(0, vh - 50, vw, 36), "Best played with headphones", hp);
        }

        // In a free-order chapter a solved room leads back to the hall instead of a fixed next room.
        void Continue()
        {
            var d = Def(Save.currentPuzzle) ?? chapters[0].puzzles[0];
            int c = ChapterOf(d.id);
            if (chapters[c].explore) { OpenExplore(c); return; }
            if (chapters[c].freeOrder && Save.Stat(d.id).solved && string.IsNullOrEmpty(d.next)) { SetChapter(c); GoTo(View.Map); return; }
            OpenPuzzle(d);
        }

        void DrawSettings()
        {
            var r = new Rect(vw / 2 - 300, 40, 600, 640);
            GUI.Box(r, GUIContent.none, panelStyle);
            Text(new Rect(r.x, r.y + 14, r.width, 50), "Settings", title);

            float y = r.y + 84, lx = r.x + 40, bx = r.x + 300;
            Text(new Rect(lx, y, 240, 55), "Language", new GUIStyle(gold) { alignment = TextAnchor.MiddleLeft });
            if (Btn(new Rect(bx, y, 120, 55), "English") && Loc.Arabic) SetLanguage("en");
            if (GUI.Button(new Rect(bx + 135, y, 120, 55), Loc.Shape("العربية"), button) && !Loc.Arabic) { Sfx.Play(Sfx.Click); SetLanguage("ar"); }

            y += 80;
            Text(new Rect(lx, y, 240, 55), "Music", new GUIStyle(gold) { alignment = TextAnchor.MiddleLeft });
            if (Btn(new Rect(bx, y, 255, 55), Sfx.MusicOn ? "On" : "Off")) Sfx.MusicOn = !Sfx.MusicOn;

            y += 80;
            Text(new Rect(lx, y, 240, 55), "Sound effects", new GUIStyle(gold) { alignment = TextAnchor.MiddleLeft });
            if (Btn(new Rect(bx, y, 255, 55), Sfx.SoundOn ? "On" : "Off")) Sfx.SoundOn = !Sfx.SoundOn;

            y += 80;
            Text(new Rect(lx, y, 240, 55), "Vibration", new GUIStyle(gold) { alignment = TextAnchor.MiddleLeft });
            if (Btn(new Rect(bx, y, 255, 55), Haptics.On ? "On" : "Off")) { Haptics.On = !Haptics.On; Haptics.Light(); }

            y += 80;
            Text(new Rect(lx, y, 240, 55), "Visual effects", new GUIStyle(gold) { alignment = TextAnchor.MiddleLeft });
            if (Btn(new Rect(bx, y, 255, 55), PostFx.On ? "On" : "Off")) PostFx.On = !PostFx.On;

            y += 80;
            if (Btn(new Rect(lx, y, 255, 55), "Reset Progress")) { SaveSystem.Reset(); Save = SaveSystem.Load(); SetChapter(0); Toast("Progress reset."); }
            if (Btn(new Rect(bx, y, 255, 55), "Back")) GoTo(View.Menu);
        }

        void SetLanguage(string lang)
        {
            Loc.SetLanguage(lang);
            LoadContent();
            title = null; // rebuild styles (fonts differ per language)
        }

        void DrawMap()
        {
            Text(new Rect(0, 26, vw, 56), data.chapterTitle, title, false);
            if (Btn(new Rect(20, 20, 130, 52), "Back")) { GoTo(View.Menu); showJournal = false; }
            if (Btn(new Rect(vw - 170, 20, 150, 52), "Journal")) showJournal = true;
            DrawChapterTabs();

            if (!ChapterUnlocked(chapterIdx))
            {
                Text(new Rect(0, 300, vw, 60), "Finish the previous chapter to open this one.", new GUIStyle(body) { alignment = TextAnchor.MiddleCenter });
                if (showJournal) DrawJournal();
                return;
            }
            if (data.freeOrder) { DrawHall(); if (showJournal) DrawJournal(); return; }

            int n = data.puzzles.Length;
            float gap = 18, w = Mathf.Min(220, (vw - 40 - gap * (n - 1)) / n), total = n * w + (n - 1) * gap, x0 = vw / 2 - total / 2;
            int totalStars = 0;

            // the chain linking the cards
            var c0 = GUI.color; GUI.color = new Color(0.72f, 0.56f, 0.25f, 0.8f);
            GUI.DrawTexture(new Rect(x0 + w / 2, 318, total - w, 4), Texture2D.whiteTexture);
            GUI.color = c0;

            for (int k = 0; k < n; k++)
            {
                int i = Loc.Arabic ? n - 1 - k : k; // right-to-left order in Arabic
                var p = data.puzzles[i];
                var s = Save.Stat(p.id);
                totalStars += s.Stars;
                bool open = Unlocked(i);
                var r = new Rect(x0 + k * (w + gap), 190 + (k % 2) * 20, w, 250);
                GUI.Box(r, GUIContent.none, open ? panelStyle : new GUIStyle(panelStyle) { normal = { background = cardLockedTex } });
                Text(new Rect(r.x + 8, r.y + 12, w - 16, 26), (i == n - 1 ? "★" : (i).ToString()), new GUIStyle(small) { alignment = TextAnchor.MiddleCenter }, false);
                Text(new Rect(r.x + 10, r.y + 38, w - 20, 62), open ? p.title : "? ? ?", new GUIStyle(gold) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontSize = 20 }, false);
                Text(new Rect(r.x + 10, r.y + 100, w - 20, 26), open ? p.difficulty : Loc.T("Locked"), new GUIStyle(small) { alignment = TextAnchor.MiddleCenter }, false);
                GUI.Label(new Rect(r.x + 10, r.y + 128, w - 20, 40), Stars(s.Stars), new GUIStyle(title) { fontSize = 30, font = null });
                if (s.solved) Text(new Rect(r.x + 10, r.y + 166, w - 20, 24), "SOLVED", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(0.5f, 0.9f, 0.5f) } });
                GUI.enabled = open;
                if (Btn(new Rect(r.x + 24, r.y + 192, w - 48, 46), data.explore ? "Explore" : s.solved ? "Replay" : "Play")) { if (data.explore) OpenExplore(chapterIdx); else OpenPuzzle(p); }
                GUI.enabled = true;
            }
            DrawMapFooter(totalStars, 540);

            if (showJournal) DrawJournal();
        }

        void DrawMapFooter(int totalStars, float y)
        {
            int n = data.puzzles.Length;
            Text(new Rect(0, y - 50, vw, 40), Loc.T("Stars") + ": " + totalStars + " / " + (n * 3) + "      " + Loc.T("Coins") + ": " + Save.coins, new GUIStyle(gold) { alignment = TextAnchor.MiddleCenter }, false);
            string msg = Save.Stat(data.puzzles[n - 1].id).solved ? data.completeText : data.goalText;
            Text(new Rect(0, y, vw, 60), msg ?? "", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter }, false);
            if (chapterIdx == 0 && totalStars > 0 && !showJournal && Btn(new Rect(vw - 230, vh - 76, 210, 56), "Share")) ShareCard("chapter");
        }

        void DrawChapterTabs()
        {
            if (chapters.Length < 2) return;
            float gap = 14, w = Mathf.Min(230, (vw - 40 - gap * (chapters.Length - 1)) / chapters.Length), total = chapters.Length * w + (chapters.Length - 1) * gap, x0 = vw / 2 - total / 2;
            for (int k = 0; k < chapters.Length; k++)
            {
                int c = Loc.Arabic ? chapters.Length - 1 - k : k;
                var r = new Rect(x0 + k * (w + gap), 92, w, 46);
                string label = (string.IsNullOrEmpty(chapters[c].shortTitle) ? chapters[c].chapterTitle : chapters[c].shortTitle) + (ChapterUnlocked(c) ? "" : " (" + Loc.T("Locked") + ")");
                var c0 = GUI.color;
                if (c != chapterIdx) GUI.color = new Color(1, 1, 1, 0.55f);
                if (GUI.Button(r, Loc.Shape(label), new GUIStyle(button) { fontSize = 17 })) { Sfx.Play(Sfx.Click); SetChapter(c); SaveSystem.Save(Save); }
                GUI.color = c0;
            }
        }

        // Free-order chapter: a plan of the temple. The shrines sit around the central gate.
        bool hallBlocked;

        void DrawHall()
        {
            var ps = data.puzzles;
            string introRef = "intro|" + chapterIdx;
            hallBlocked = !string.IsNullOrEmpty(data.intro) && !Save.journal.Contains(introRef);
            int last = ps.Length - 1;
            float w = 230, h = 122, cx = vw / 2, rowGap = 14;
            float yTop = 152, yMid = yTop + h + rowGap, yBot = yMid + h + rowGap;
            float side = 290;
            // N, E, S, W around the centre; extra rooms (if any) are ignored by this layout.
            var pos = new[] { new Vector2(cx, yTop), new Vector2(cx + side, yMid), new Vector2(cx, yBot), new Vector2(cx - side, yMid) };

            // corridors
            var c0 = GUI.color; GUI.color = new Color(0.72f, 0.56f, 0.25f, 0.8f);
            GUI.DrawTexture(new Rect(cx - side, yMid + h / 2 - 2, side * 2, 4), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 2, yTop + h / 2, 4, yBot - yTop), Texture2D.whiteTexture);
            GUI.color = c0;

            int totalStars = 0;
            for (int i = 0; i <= last; i++)
            {
                var p = i == last ? new Vector2(cx, yMid) : (i < pos.Length ? pos[i] : new Vector2(-9999, 0));
                totalStars += Save.Stat(ps[i].id).Stars;
                if (p.x < 0) continue;
                HallCard(new Rect(p.x - w / 2, p.y, w, h), ps[i], Unlocked(i), i == last);
            }

            float fy = yBot + h + 70;
            DrawMapFooter(totalStars, fy);

            // The chapter's opening story, shown once and kept in the Journal.
            if (hallBlocked && !showJournal)
            {
                var r = Overlay(760, 500);
                Text(new Rect(r.x, r.y + 18, r.width, 50), data.chapterTitle, title, false);
                Text(new Rect(r.x + 36, r.y + 84, r.width - 72, 320), data.intro, body, false);
                if (Btn(new Rect(r.x + r.width / 2 - 100, r.yMax - 78, 200, 56), "Begin")) { AddJournal(introRef); SaveSystem.Save(Save); }
            }
        }

        void HallCard(Rect r, PuzzleDef p, bool open, bool gate)
        {
            var s = Save.Stat(p.id);
            GUI.Box(r, GUIContent.none, open ? panelStyle : new GUIStyle(panelStyle) { normal = { background = cardLockedTex } });
            Text(new Rect(r.x + 8, r.y + 6, r.width - 16, 30), open || gate ? p.title : "? ? ?", new GUIStyle(gold) { alignment = TextAnchor.MiddleCenter, fontSize = 18 }, false);
            GUI.Label(new Rect(r.x + 8, r.y + 34, r.width / 2 - 8, 34), Stars(s.Stars), new GUIStyle(title) { fontSize = 22, font = null });
            if (s.solved) Text(new Rect(r.x + r.width / 2, r.y + 34, r.width / 2 - 8, 34), "SOLVED", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 14, normal = { textColor = new Color(0.5f, 0.9f, 0.5f) } });
            else if (!open) Text(new Rect(r.x + r.width / 2, r.y + 34, r.width / 2 - 8, 34), "Sealed", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter, fontSize = 14 });
            GUI.enabled = open && !hallBlocked && !showJournal;
            if (Btn(new Rect(r.x + 30, r.y + 72, r.width - 60, 40), data.explore ? "Explore" : s.solved ? "Replay" : (gate ? "Open" : "Enter"))) { if (data.explore) OpenExplore(chapterIdx); else OpenPuzzle(p); }
            GUI.enabled = true;
        }

        static string Stars(int n) => new string('★', n) + new string('☆', 3 - n);

        void DrawPuzzle()
        {
            var s = Save.Stat(current.id);
            // Top HUD
            GUI.DrawTexture(new Rect(0, 0, vw, 72), hudTex);
            GUI.DrawTexture(new Rect(0, 72, vw, 2), Look.Rounded(Build.Gold, Build.Gold, 4, 1, 1));
            if (Btn(new Rect(14, 10, 120, 52), data.freeOrder ? "Hall" : "Map")) { GoTo(View.Map); return; }
            Text(new Rect(150, 10, vw - 640, 52), current.title, new GUIStyle(hudStyle) { alignment = Loc.Arabic ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft }, false);
            GUI.Label(new Rect(vw - 610, 10, 120, 52), Stars(s.Stars), new GUIStyle(hudStyle) { fontSize = 26, alignment = TextAnchor.MiddleCenter });
            Text(new Rect(vw - 480, 10, 150, 52), "◉ " + Save.coins, new GUIStyle(hudStyle) { alignment = TextAnchor.MiddleCenter }, false);
            if (Btn(new Rect(vw - 320, 10, 145, 52), "Journal")) showJournal = true;
            if (Btn(new Rect(vw - 165, 10, 150, 52), "Hint")) showHint = true;

            // Room controls
            var panel = new Rect(0, vh - 150, vw, 150);
            GUI.DrawTexture(panel, hudTex);
            GUI.DrawTexture(new Rect(0, vh - 152, vw, 2), Look.Rounded(Build.Gold, Build.Gold, 4, 1, 1));
            if (!showIntro && !showSolved) room.DrawControls(panel);

            if (showIntro) DrawIntro();
            else if (showSolved) DrawSolved();
            if (showHint) DrawHint();
            if (showJournal) DrawJournal();
            if (overlayImage != null) DrawImage();
        }

        // The control panel of a puzzle room that stands inside a walkable chapter.
        public void DrawRoomPanel(PuzzleRoom r)
        {
            var panel = new Rect(0, vh - 150, vw, 150);
            GUI.DrawTexture(panel, hudTex);
            GUI.DrawTexture(new Rect(0, vh - 152, vw, 2), Look.Rounded(Build.Gold, Build.Gold, 4, 1, 1));
            if (!ModalOpen) r.DrawControls(panel);
        }

        public Rect Overlay(float w, float h)
        {
            GUI.DrawTexture(new Rect(0, 0, vw, vh), dimTex);
            var r = new Rect(vw / 2 - w / 2, vh / 2 - h / 2, w, h);
            GUI.Box(r, GUIContent.none, panelStyle);
            return r;
        }

        void DrawIntro()
        {
            var r = Overlay(720, 440);
            Text(new Rect(r.x, r.y + 18, r.width, 50), current.title, title, false);
            Text(new Rect(r.x + 36, r.y + 84, r.width - 72, 260), current.intro, body, false);
            if (Btn(new Rect(r.x + r.width / 2 - 100, r.yMax - 78, 200, 56), "Begin")) showIntro = false;
        }

        void DrawSolved()
        {
            var s = Save.Stat(current.id);
            if (!string.IsNullOrEmpty(current.outro) && !outroSeen) { DrawOutro(); return; }
            var r = Overlay(660, 410);
            Text(new Rect(r.x, r.y + 18, r.width, 50), "Solved!", title);
            GUI.Label(new Rect(r.x, r.y + 72, r.width, 54), Stars(s.Stars), new GUIStyle(title) { fontSize = 48, font = null });
            string why = "★ " + Loc.T("Solved") + "   " + (s.solvedWithoutHints ? "★ " + Loc.T("No hints") : "☆ " + Loc.T("Used hints")) + "   " + (s.shard ? "★ " + Loc.T("Relic Shard") : "☆ " + Loc.T("Shard still hidden"));
            Text(new Rect(r.x + 20, r.y + 134, r.width - 40, 30), why, new GUIStyle(small) { alignment = TextAnchor.MiddleCenter }, false);
            Text(new Rect(r.x + 30, r.y + 175, r.width - 60, 100), "+" + current.rewardCoins + " " + Loc.T("coins") + "\n" + Loc.T("New Journal entries recorded."), new GUIStyle(body) { alignment = TextAnchor.MiddleCenter }, false);

            if (Btn(new Rect(r.x + 30, r.yMax - 78, 190, 56), "Stay")) showSolved = false;
            if (Btn(new Rect(r.x + 235, r.yMax - 78, 190, 56), "Map")) GoTo(View.Map);
            var next = Def(current.next);
            int nextChapter = ChapterOf(current.id) + 1;
            if (next == null && string.IsNullOrEmpty(current.next) && nextChapter < chapters.Length && ChapterUnlocked(nextChapter)
                && current.id == chapters[nextChapter - 1].puzzles[chapters[nextChapter - 1].puzzles.Length - 1].id)
            {
                // Last puzzle of a chapter: carry on into the next chapter.
                if (Btn(new Rect(r.x + 440, r.yMax - 78, 190, 56), "Next Chapter")) { SetChapter(nextChapter); SaveSystem.Save(Save); GoTo(View.Map); }
            }
            else if (next == null && data.freeOrder && string.IsNullOrEmpty(current.outro))
            {
                if (Btn(new Rect(r.x + 440, r.yMax - 78, 190, 56), "To the Hall")) GoTo(View.Map);
            }
            else
            {
                GUI.enabled = next != null;
                if (Btn(new Rect(r.x + 440, r.yMax - 78, 190, 56), "Next")) OpenPuzzle(next);
                GUI.enabled = true;
            }
        }

        void DrawOutro()
        {
            var r = Overlay(780, 540);
            Text(new Rect(r.x, r.y + 18, r.width, 50), "Chapter Complete", title);
            Text(new Rect(r.x + 40, r.y + 84, r.width - 80, 340), current.outro, new GUIStyle(body) { alignment = TextAnchor.UpperCenter }, false);
            if (Btn(new Rect(r.x + r.width / 2 - 210, r.yMax - 78, 200, 56), "Share")) ShareCard("chapter");
            if (Btn(new Rect(r.x + r.width / 2 + 10, r.yMax - 78, 200, 56), "Continue")) outroSeen = true;
        }

        // Rooms can show an image overlay (e.g. the letter's sigil).
        Texture overlayImage; string overlayCaption;
        public void ShowImage(Texture tex, string caption) { overlayImage = tex; overlayCaption = caption; }

        void DrawImage()
        {
            var r = Overlay(560, 610);
            Text(new Rect(r.x, r.y + 12, r.width, 50), overlayCaption, title);
            GUI.DrawTexture(new Rect(r.x + 55, r.y + 72, 450, 450), overlayImage, ScaleMode.ScaleToFit);
            if (Btn(new Rect(r.x + r.width / 2 - 90, r.yMax - 74, 180, 56), "Close")) overlayImage = null;
        }

        void DrawHint()
        {
            var s = Save.Stat(current.id);
            var r = Overlay(740, 460);
            Text(new Rect(r.x, r.y + 16, r.width, 50), "Hints", title);
            if (!s.solved) Text(new Rect(r.x + 30, r.y + 62, r.width - 60, 26), "Using any hint costs the ★ for 'no hints'.", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });
            float y = r.y + 98;
            for (int i = 0; i < 3; i++)
            {
                string text = i < s.hintLevel ? (i + 1) + ".  " + current.hints[i] : (i + 1) + ".  " + Loc.T("(locked)");
                Text(new Rect(r.x + 34, y, r.width - 68, 72), text, i < s.hintLevel ? body : small, false);
                y += 76;
            }
            if (s.hintLevel < 3)
            {
                int cost = current.hintCosts[s.hintLevel];
                string label = Loc.T("Reveal hint") + " " + (s.hintLevel + 1) + (cost == 0 ? " (" + Loc.T("free") + ")" : " (" + cost + " " + Loc.T("coins") + ")");
                if (Btn(new Rect(r.x + 30, r.yMax - 78, 380, 56), label)) BuyHint();
            }
            if (Btn(new Rect(r.xMax - 210, r.yMax - 78, 180, 56), "Close")) showHint = false;
        }

        void DrawJournal()
        {
            var r = Overlay(820, 580);
            Text(new Rect(r.x, r.y + 12, r.width, 50), "Journal", title);
            var area = new Rect(r.x + 28, r.y + 72, r.width - 56, r.height - 165);
            float lineH = 74;
            var content = new Rect(0, 0, area.width - 25, Mathf.Max(area.height, Save.journal.Count * lineH));
            journalScroll = GUI.BeginScrollView(area, journalScroll, content);
            if (Save.journal.Count == 0) Text(new Rect(0, 0, content.width, 40), "Nothing recorded yet.", small);
            for (int i = 0; i < Save.journal.Count; i++)
                Text(new Rect(0, i * lineH, content.width, lineH), "• " + JournalText(Save.journal[i]), body, false);
            GUI.EndScrollView();
            if (Btn(new Rect(r.x + r.width / 2 - 90, r.yMax - 78, 180, 56), "Close")) showJournal = false;
        }
    }
}
