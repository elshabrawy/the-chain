using UnityEngine;

namespace TheChain
{
    // Boots the game in any scene, owns progress, and draws all menus/HUD.
    public class GameManager : MonoBehaviour
    {
        enum View { Menu, Map, Puzzle, Settings }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (FindAnyObjectByType<GameManager>() != null) return;
            foreach (var c in FindObjectsByType<Camera>()) Destroy(c.gameObject);
            foreach (var l in FindObjectsByType<Light>()) Destroy(l.gameObject);
            new GameObject("TheChain").AddComponent<GameManager>();
        }

        public SaveData Save { get; private set; }
        ChapterData data;
        Camera cam;
        CameraSway sway;
        View view = View.Menu;
        PuzzleRoom room;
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
            Save = SaveSystem.Load();
            LoadContent();

            cam = new GameObject("Camera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.06f, 0.12f);
            cam.fieldOfView = 50;
            cam.gameObject.AddComponent<AudioListener>();
            sway = cam.gameObject.AddComponent<CameraSway>();

            Look.Atmosphere();
            QualitySettings.shadowDistance = 30;
            Sfx.Init(this);
            ShowBackdrop();
        }

        void LoadContent()
        {
            data = ChapterData.Load(Loc.Arabic ? "chapter1_ar" : "chapter1");
            if (data == null || data.puzzles == null) data = ChapterData.Load("chapter1");
        }

        // ---------- Progress API (used by rooms) ----------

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
            Invoke(nameof(ShowSolved), 1.4f);
        }

        void ShowSolved() => showSolved = true;

        // The Master Puzzle has no shard of its own: its third star needs every other shard.
        void UpdateMasterShard()
        {
            var master = data.puzzles[data.puzzles.Length - 1];
            bool all = true;
            foreach (var p in data.puzzles) if (p != master && !Save.Stat(p.id).shard) all = false;
            Save.Stat(master.id).shard = all;
        }

        public bool HasItem(string id) => Save.items.Contains(id);

        // Journal entries are stored as references so they follow the current language.
        void AddJournal(string entryRef) { if (!Save.journal.Contains(entryRef)) Save.journal.Add(entryRef); }

        string JournalText(string entryRef)
        {
            var parts = entryRef.Split('|');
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

        PuzzleDef Def(string id) => System.Array.Find(data.puzzles, p => p.id == id);

        bool Unlocked(int i) => i == 0 || Save.Stat(data.puzzles[i - 1].id).solved;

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
            }
            room.Init(this, d);
            sway.Set(room.CameraPos, room.CameraLookAt);
            view = View.Puzzle;
            fade = 1f;
            overlayImage = null; outroSeen = false;
            showIntro = true; showSolved = false; showHint = false; showJournal = false;
            Sfx.Music(System.Array.IndexOf(data.puzzles, d) + 1);
        }

        void CloseRoom()
        {
            CancelInvoke();
            if (room != null) Destroy(room.gameObject);
            room = null;
        }

        void BuyHint()
        {
            var s = Save.Stat(current.id);
            if (s.hintLevel >= 3) return;
            int cost = current.hintCosts[s.hintLevel];
            if (Save.coins < cost) { Toast("Not enough coins."); return; }
            Save.coins -= cost;
            s.hintLevel++;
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

            GUI.DrawTexture(new Rect(0, 0, vw, vh), vignette);

            switch (view)
            {
                case View.Menu: DrawMenu(); break;
                case View.Map: DrawMap(); break;
                case View.Puzzle: DrawPuzzle(); break;
                case View.Settings: DrawSettings(); break;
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
            Text(new Rect(0, 80, vw, 80), "THE CHAIN", new GUIStyle(title) { fontSize = 72 });
            Text(new Rect(0, 158, vw, 40), "Connected Minds", new GUIStyle(body) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Italic, normal = { textColor = new Color(0.8f, 0.75f, 0.6f) } });

            float x = vw / 2 - 160, y = 250, h = 62, step = 74;
            if (Btn(new Rect(x, y, 320, h), "Continue")) OpenPuzzle(Def(Save.currentPuzzle) ?? data.puzzles[0]);
            if (Btn(new Rect(x, y + step, 320, h), "Chapters")) GoTo(View.Map);
            if (Btn(new Rect(x, y + step * 2, 320, h), "Journal")) { GoTo(View.Map); showJournal = true; }
            if (Btn(new Rect(x, y + step * 3, 320, h), "Settings")) GoTo(View.Settings);
            Text(new Rect(24, vh - 50, 400, 36), Loc.T("Coins") + ": " + Save.coins, gold, false);
        }

        void DrawSettings()
        {
            var r = new Rect(vw / 2 - 300, 110, 600, 480);
            GUI.Box(r, GUIContent.none, panelStyle);
            Text(new Rect(r.x, r.y + 20, r.width, 50), "Settings", title);

            float y = r.y + 100, lx = r.x + 40, bx = r.x + 300;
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
            if (Btn(new Rect(lx, y, 255, 55), "Reset Progress")) { SaveSystem.Reset(); Save = SaveSystem.Load(); Toast("Progress reset."); }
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
                if (Btn(new Rect(r.x + 24, r.y + 192, w - 48, 46), s.solved ? "Replay" : "Play")) OpenPuzzle(p);
                GUI.enabled = true;
            }
            Text(new Rect(0, 490, vw, 40), Loc.T("Stars") + ": " + totalStars + " / " + (n * 3) + "      " + Loc.T("Coins") + ": " + Save.coins, new GUIStyle(gold) { alignment = TextAnchor.MiddleCenter }, false);
            Text(new Rect(0, 540, vw, 60), Save.Stat(data.puzzles[n - 1].id).solved ? "Chapter complete! The Lost Library awaits..." : "Solve every puzzle and find every Relic Shard for 3 stars on the Master Puzzle.", new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });

            if (showJournal) DrawJournal();
        }

        static string Stars(int n) => new string('★', n) + new string('☆', 3 - n);

        void DrawPuzzle()
        {
            var s = Save.Stat(current.id);
            // Top HUD
            GUI.DrawTexture(new Rect(0, 0, vw, 72), hudTex);
            GUI.DrawTexture(new Rect(0, 72, vw, 2), Look.Rounded(Build.Gold, Build.Gold, 4, 1, 1));
            if (Btn(new Rect(14, 10, 120, 52), "Map")) { GoTo(View.Map); return; }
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

        Rect Overlay(float w, float h)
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
            GUI.enabled = next != null;
            if (Btn(new Rect(r.x + 440, r.yMax - 78, 190, 56), "Next")) OpenPuzzle(next);
            GUI.enabled = true;
        }

        void DrawOutro()
        {
            var r = Overlay(780, 540);
            Text(new Rect(r.x, r.y + 18, r.width, 50), "Chapter Complete", title);
            Text(new Rect(r.x + 40, r.y + 84, r.width - 80, 340), current.outro, new GUIStyle(body) { alignment = TextAnchor.UpperCenter }, false);
            if (Btn(new Rect(r.x + r.width / 2 - 100, r.yMax - 78, 200, 56), "Continue")) outroSeen = true;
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
