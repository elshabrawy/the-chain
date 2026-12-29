using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // A chapter you walk through in first person. A round joystick moves and turns, dragging the screen looks around,
    // tapping a thing uses it. Furniture can be inspected up close ("zoom in"), where taps work on its parts.
    // Each puzzle in the chapter's JSON is one stage; a stage can hold many steps.
    public abstract partial class ExploreLevel : MonoBehaviour
    {
        protected GameManager gm;
        protected ChapterData chapter;
        protected ExplorePlayer player;
        protected Camera cam;
        protected FollowCam follow;

        readonly List<Interactable> interactables = new List<Interactable>();
        Interactable near;
        Transform marker;

        // Areas name the room the player is in and show its story the first time.
        class Area { public string stageId, title; public Rect bounds; }
        readonly List<Area> areas = new List<Area>();
        // 3D text draws on top of walls, so each room's writing is shown only while the player is in that room.
        readonly List<KeyValuePair<Renderer, Area>> roomTexts = new List<KeyValuePair<Renderer, Area>>();
        Area currentArea;

        // Overlays owned by the level
        string noteTitle, noteText;
        string lockTitle; int[] lockDigits; Func<string, bool> lockSubmit;
        string chooseTitle; List<string> chooseItems; Action<string> choosePick;

        const float RefHeight = 720f;
        float vw = 1280, scale = 1;

        public void Init(GameManager g, ChapterData ch, Camera c)
        {
            gm = g; chapter = ch; cam = c;
            BuildLevel();
            follow = cam.gameObject.GetComponent<FollowCam>() ?? cam.gameObject.AddComponent<FollowCam>();
            follow.enabled = true;
            follow.target = player.transform;
            follow.inspecting = false;
            follow.Snap();
            foreach (var tm in GetComponentsInChildren<TextMesh>(true))
            {
                var p = tm.transform.position;
                var a = areas.Find(x => x.bounds.Contains(new Vector2(p.x, p.z)));
                roomTexts.Add(new KeyValuePair<Renderer, Area>(tm.GetComponent<Renderer>(), a));
            }
            SetupFloors();
            marker = Build.Prim(PrimitiveType.Sphere, transform, Vector3.zero, Vector3.one * 0.12f, Build.Glow(Build.Gold, 2.5f), name: "Marker").transform;
            Destroy(marker.GetComponent<Collider>());
        }

        void OnDestroy()
        {
            if (follow != null) { follow.inspecting = false; follow.enabled = false; }
            if (blade != null) Destroy(blade.gameObject);
            if (gunHolder != null) Destroy(gunHolder.gameObject);
        }

        protected abstract void BuildLevel();

        // ---------- Building helpers ----------

        protected void Spawn(Vector3 pos, float yaw) => player = ExplorePlayer.Create(transform, pos, yaw);

        protected Interactable Use(GameObject go, string prompt, Action use, float range = 1.6f, float markerHeight = 1.2f)
        {
            var i = go.AddComponent<Interactable>();
            i.prompt = prompt; i.use = use; i.range = range; i.markerHeight = markerHeight;
            interactables.Add(i);
            return i;
        }

        // An invisible spot to use (e.g. one side of a box).
        protected Interactable Spot(Vector3 pos, string prompt, Action use, float range = 1.2f, float markerHeight = 1.0f)
        {
            var g = new GameObject("Spot");
            g.transform.SetParent(transform, false);
            g.transform.position = pos;
            return Use(g, prompt, use, range, markerHeight);
        }

        protected void AddArea(string stageId, Rect xzBounds) => areas.Add(new Area { stageId = stageId, bounds = xzBounds });
        // A room without a puzzle of its own: it only has a name.
        protected void NameArea(string title, Rect xzBounds) => areas.Add(new Area { title = title, bounds = xzBounds });

        // A pickup: use it to put it in the bag.
        protected Interactable Pickup(GameObject go, string item, string message)
        {
            Interactable it = null;
            Juice.Glint(go, item.StartsWith("chain_gem") ? new Color(0.7f, 0.9f, 1f) : new Color(1f, 0.85f, 0.5f));
            it = Use(go, Loc.T("Take:") + " " + Loc.T(ItemName(item)), () =>
            {
                Juice.Burst(go.transform.position, item.StartsWith("chain_gem") ? new Color(0.6f, 0.85f, 1f) : Build.Gold, item.StartsWith("chain_gem") ? 90 : 35);
                Take(item, message);
                it.on = false;
                go.SetActive(false);
            }, 1.3f, 0.6f);
            return it;
        }

        protected void Take(string item, string message)
        {
            gm.GiveItem(item);
            gm.Toast(message ?? Loc.T("You take the") + " " + Loc.T(ItemName(item)) + ".");
            if (item.StartsWith("chain_gem")) { Sfx.Play(Sfx.Gem); Haptics.Heavy(); gm.GemFound(item); }
            else { Sfx.Play(Sfx.Pickup, 0.8f); Haptics.Light(); }
        }

        protected GameObject Shard(string stageId, Vector3 pos)
        {
            if (gm.Save.Stat(stageId).shard) return null;
            var s = Build.Prim(PrimitiveType.Sphere, transform, pos, Vector3.one * 0.2f, Build.Glow(Build.ShardColor, 2.5f), name: "Shard");
            s.AddComponent<Bob>();
            var l = new GameObject("Glow").AddComponent<Light>();
            l.transform.SetParent(s.transform, false);
            l.type = LightType.Point; l.range = 2.5f; l.intensity = 1.2f; l.color = Build.ShardColor;
            Interactable it = null;
            it = Use(s, Loc.T("Take:") + " " + Loc.T("Relic Shard"), () => { gm.CollectShard(stageId); it.on = false; s.SetActive(false); }, 1.3f, 0.5f);
            return s;
        }

        public static string ItemName(string item)
        {
            if (item.StartsWith("gear_")) return "Brass Gear";
            if (item.StartsWith("weight_")) return Loc.T("Bronze Weight") + " " + item.Substring(7);
            if (item.Contains("_key_")) return Loc.T("Key to floor") + " " + item.Substring(item.Length - 1);
            if (item.Contains("_stone_")) return "Power Stone";
            if (item.StartsWith("charm_")) return "Guardian Charm";
            if (Gun.IsGun(item, out int gun)) return Gun.All[gun].name;
            switch (item)
            {
                case "blade": return "Keeper's Blade";
                case "sea_key": return "Coral Key";
                case "gem_water": return "Sapphire";
                case "gem_fire": return "Ruby";
                case "gem_earth": return "Emerald";
                case "gem_wind": return "Topaz";
                case "chapter3_key": return "Chapter 3 Key";
                case "bronze_key": return "Bronze Key";
                case "silver_key": return "Silver Key";
                case "brass_key": return "Brass Key";
                case "star_fragment": return "Star Fragment";
                case "crown_piece": return "Stone Crown";
                case "hand_piece": return "Stone Hand";
                case "bowl_piece": return "Stone Bowl";
                case "lens": return "Lens";
                case "sun_disc": return "Sun Disc";
                case "chain_gem_1": return "Chain Stone (1/4)";
                case "chain_gem_2": return "Chain Stone (2/4)";
                case "chain_gem_3": return "Chain Stone (3/4)";
                case "chain_gem_4": return "Chain Stone (4/4)";
                case "clapper": return "Bell Clapper";
                case "tablet_13": return Loc.T("Stone Tablet") + " 13";
                case "tablet_25": return Loc.T("Stone Tablet") + " 25";
                case "tablet_49": return Loc.T("Stone Tablet") + " 49";
                case "trowel": return "Trowel";
                case "star_point": return "Star Point";
                case "eye_stone": return "Eye Stone";
                case "oil_flask": return "Flask of Oil";
                case "flint": return "Flint";
                case "chapter2_key": return "Chapter 2 Key";
                case "lib_book_0": return "Sapphire Book";
                case "lib_book_1": return "Ruby Book";
                case "lib_book_2": return "Emerald Book";
                case "lib_book_3": return "Topaz Book";
                case "lib_silent": return "The Silent Book";
                case "lib_moon": return "Bronze Moon";
                case "lib_chart": return "Star Chart";
                case "lib_quill": return "Quill";
                case "lib_ink": return "Ink Bottle";
                case "chapter4_key": return "Chapter 4 Key";
                case "second_link": return "The Second Link";
                case "third_link": return "The Third Link";
                case "fourth_link": return "The Fourth Link";
                case "first_link": return "The First Link";
                default: return item;
            }
        }

        protected void Wrong(string stageId, string message)
        {
            gm.RegisterWrong(stageId);
            gm.Toast(message);
            Haptics.Light();
        }

        protected bool Solved(string stageId) => gm.Save.Stat(stageId).solved;

        // ---------- Overlays ----------

        protected void ShowNote(string title, string text) { noteTitle = title; noteText = text; Sfx.Play(Sfx.Click); }

        // A combination lock: digit wheels the player turns, then "Try". Return true from submit to close it.
        protected void AskCode(string title, int digits, Func<string, bool> submit)
        {
            lockTitle = title; lockDigits = new int[digits]; lockSubmit = submit;
        }

        // Pick one of the items in the bag to use here.
        protected void AskItem(string title, IEnumerable<string> candidates, Action<string> pick)
        {
            chooseItems = new List<string>();
            foreach (var c in candidates) if (gm.HasItem(c)) chooseItems.Add(c);
            if (chooseItems.Count == 0) { gm.Toast("You have nothing that fits here."); return; }
            chooseTitle = title; choosePick = pick;
        }

        // A short scripted moment (the opening, the finale): no controls, just a caption.
        protected bool cinematic;
        protected string caption;
        protected bool canSkip = true;
        public bool InCinematic => cinematic;
        public Vector2 autoMove;  // scripted walking, for the trailer
        public void TestPitch(float p) => follow.pitch = p;
        public void TestTurn(float deg) => player.Turn(deg);

        bool Busy => cinematic || lost || noteText != null || lockDigits != null || chooseItems != null || gm.ModalOpen;

        // ---------- Inspecting (zoomed in on one object) ----------

        protected class Inspect
        {
            public string title;
            public Vector3[] eyes;       // camera positions, one per view
            public Vector3[] looks;      // what each view looks at
            public Action<string> tap;   // name of the tapped part
            public int view;
            public PuzzleRoom room;      // a whole puzzle screen standing in this level: it gets the taps and draws its own controls
        }

        protected Inspect inspecting;
        protected bool lensOn;
        readonly List<Renderer> lensOnly = new List<Renderer>();

        protected void OpenInspect(Inspect i)
        {
            inspecting = i;
            i.view = 0;
            follow.inspecting = true;
            SetView(0);
            Sfx.Play(Sfx.Click, 0.6f);
        }

        protected void CloseInspect()
        {
            inspecting = null;
            lensOn = false;
            follow.inspecting = false;
        }

        protected void SetView(int v)
        {
            var i = inspecting;
            i.view = (v + i.eyes.Length) % i.eyes.Length;
            follow.iPos = i.eyes[i.view];
            follow.iLook = i.looks[i.view];
        }

        // Marks only visible through the lens, while inspecting.
        protected void LensOnly(GameObject g)
        {
            foreach (var r in g.GetComponentsInChildren<Renderer>()) { lensOnly.Add(r); r.enabled = false; }
        }

        // ---------- Stage tracking ----------

        // The first unsolved stage, in chapter order.
        public PuzzleDef CurrentStage
        {
            get
            {
                foreach (var p in chapter.puzzles) if (!Solved(p.id)) return p;
                return chapter.puzzles[chapter.puzzles.Length - 1];
            }
        }

        // Rooms with several steps give hints for the step the player is on.
        protected virtual PuzzleDef StepHints() => null;

        string AreaTitle => inspecting != null ? Loc.T(inspecting.title) : currentArea == null ? chapter.shortTitle : currentArea.title != null ? Loc.T(currentArea.title) : gm.DefTitle(currentArea.stageId);

        // ---------- Input ----------

        enum Role { None, Stick, Look, Ui }
        class Pointer { public Role role; public Vector2 start, last; public float t0; public bool dragged; }
        readonly Dictionary<int, Pointer> pointers = new Dictionary<int, Pointer>();
        Vector2 stick;           // -1..1, from the round joystick

        const float StickR = 85f;
        Vector2 StickCenter => new Vector2(40 + StickR + 25, RefHeight - 40 - StickR - 25);
        Rect UseRect => new Rect(vw - 230, RefHeight - 200, 190, 150);

        Vector2 ToVirtual(Vector2 screen) => new Vector2(screen.x / scale, (Screen.height - screen.y) / scale);

        bool OverUi(Vector2 v)
        {
            if (v.y < 80) return true;                                       // top bar
            if (near != null && inspecting == null && UseRect.Contains(v)) return true;
            if (v.y > RefHeight - 90 && Mathf.Abs(v.x - vw / 2) < BagWidth / 2 + 20) return true; // bag
            if (inspecting?.room != null) return v.y > RefHeight - 152;      // the room's own panel
            if (inspecting != null && v.y > RefHeight - 110) return true;    // inspect controls
            if (inspecting != null && v.y > RefHeight - 200 && Mathf.Abs(v.x - vw / 2) < BagWidth / 2 + 20) return true; // bag while inspecting
            return false;
        }

        void PointerDown(int id, Vector2 screen)
        {
            var v = ToVirtual(screen);
            var p = new Pointer { start = v, last = v, t0 = Time.time };
            // Attacks on the press itself, so it works while the other thumb is on the joystick.
            if (WeaponPress(v)) p.role = Role.Ui;
            else if (Busy || OverUi(v)) p.role = Role.Ui;
            else if (inspecting == null && (v - StickCenter).magnitude < StickR * 1.4f) p.role = Role.Stick;
            else p.role = Role.Look;
            pointers[id] = p;
            if (p.role == Role.Stick) UpdateStick(v);
        }

        void PointerMove(int id, Vector2 screen)
        {
            if (!pointers.TryGetValue(id, out var p)) return;
            var v = ToVirtual(screen);
            if (p.role == Role.Stick) UpdateStick(v);
            else if (p.role == Role.Look && !Busy)
            {
                if ((v - p.start).magnitude > 14) p.dragged = true;
                if (p.dragged && inspecting == null)
                {
                    var d = v - p.last;
                    player.Turn(d.x * 0.3f);
                    follow.pitch = Mathf.Clamp(follow.pitch + d.y * 0.2f, -35f, 65f);
                }
            }
            p.last = v;
        }

        void PointerUp(int id, Vector2 screen)
        {
            if (!pointers.TryGetValue(id, out var p)) return;
            pointers.Remove(id);
            if (p.role == Role.Stick) stick = Vector2.zero;
            else if (p.role == Role.Look && !p.dragged && Time.time - p.t0 < 0.5f && !Busy) Tap(screen);
        }

        void UpdateStick(Vector2 v)
        {
            var d = v - StickCenter;
            d.y = -d.y;
            stick = Vector2.ClampMagnitude(d / StickR, 1f);
        }

        void ReadPointers()
        {
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    if (t.phase == TouchPhase.Began) PointerDown(t.fingerId, t.position);
                    else if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary) PointerMove(t.fingerId, t.position);
                    else PointerUp(t.fingerId, t.position);
                }
                return;
            }
            if (Input.GetMouseButtonDown(0)) PointerDown(-1, Input.mousePosition);
            else if (Input.GetMouseButton(0)) PointerMove(-1, Input.mousePosition);
            else if (Input.GetMouseButtonUp(0)) PointerUp(-1, Input.mousePosition);
        }

        // A quick tap on the world: use what was tapped (walking), or a part of the inspected object.
        void Tap(Vector2 screen)
        {
            var ray = cam.ScreenPointToRay(screen);
            if (!Physics.Raycast(ray, out var hit, 30f)) return;
            if (inspecting?.room != null) { Haptics.Light(); inspecting.room.OnWorldClick(hit); return; }
            if (inspecting != null) { Haptics.Light(); inspecting.tap?.Invoke(hit.collider.name); return; }
            if (hit.collider.GetComponentInParent<MonsterBody>() != null) { Attack(); return; }
            var it = hit.collider.GetComponentInParent<Interactable>();
            // Tapping furniture that has no use of its own: use the thing the player is standing at, if it's that piece.
            if ((it == null || !it.on) && near != null && (hit.point - near.transform.position).magnitude < 2.5f) it = near;
            if (it == null || !it.on) return;
            var d = it.transform.position - player.transform.position; d.y = 0;
            if (d.magnitude > it.range + 1.2f) { gm.Toast("Move closer."); return; }
            Sfx.Play(Sfx.Click, 0.6f);
            it.use();
        }

        // ---------- Update ----------

        void Update()
        {
            scale = Screen.height / RefHeight;
            vw = Screen.width / scale;
            ReadPointers();

            Vector2 move = Vector2.zero;
            if (!Busy && inspecting == null)
            {
                if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) move.x -= 1;
                if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) move.x += 1;
                if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) move.y += 1;
                if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) move.y -= 1;
                move += stick;
            }
            else stick = Vector2.zero;
            if (autoMove != Vector2.zero) move = autoMove;
            player.input = Vector2.ClampMagnitude(move, 1f);

            foreach (var rt in roomTexts) if (rt.Key != null) rt.Key.enabled = rt.Value == null || rt.Value == currentArea;
            foreach (var r in lensOnly) if (r != null) r.enabled = lensOn && inspecting != null;

            // The room we're in: show its story the first time.
            var pp = new Vector2(player.transform.position.x, player.transform.position.z);
            foreach (var a in areas)
                if (a.bounds.Contains(pp) && a != currentArea)
                {
                    currentArea = a;
                    OnEnterArea(a.stageId);
                }

            // Nearest usable thing, favouring what the player faces.
            near = null;
            float best = float.MaxValue;
            if (!Busy && inspecting == null)
                foreach (var i in interactables)
                {
                    if (i == null || !i.on || !i.gameObject.activeInHierarchy) continue;
                    var d = i.transform.position - player.transform.position; d.y = 0;
                    float dist = d.magnitude;
                    if (dist > i.range) continue;
                    float score = dist - 0.8f * Vector3.Dot(player.Forward, d.normalized);
                    if (score < best) { best = score; near = i; }
                }

            marker.gameObject.SetActive(near != null);
            if (near != null)
                marker.position = near.transform.position + Vector3.up * (near.markerHeight + Mathf.Sin(Time.time * 4f) * 0.05f);

            if (near != null && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
                DoUse();
            if (inspecting != null && !Busy && Input.GetKeyDown(KeyCode.Escape)) CloseInspect();
            MonsterTick();
            Tick();
        }

        void DoUse()
        {
            var i = near;
            if (i == null || i.use == null) return;
            Sfx.Play(Sfx.Click, 0.6f);
            i.use();
        }

        // Called every frame, for rooms that react to where the player walks.
        protected virtual void Tick() { }

        protected virtual void OnEnterArea(string stageId)
        {
            var d = gm.Def(stageId);
            if (d == null) return;
            gm.StartStage(stageId);
            Sfx.Music(20 + System.Array.IndexOf(chapter.puzzles, d));
            string flag = "seen_" + stageId;
            if (!gm.HasFlag(flag))
            {
                gm.SetFlag(flag);
                ShowNote(d.title, d.intro);
            }
        }

        // ---------- GUI ----------

        static Texture2D circleTex, knobTex, lensTex;

        public void DrawGUI(float vwidth)
        {
            vw = vwidth;
            float vh = RefHeight;
            if (cinematic)
            {
                if (!string.IsNullOrEmpty(caption))
                    gm.Text(new Rect(60, vh - 190, vw - 120, 120), caption, new GUIStyle(gm.TitleStyle) { fontSize = 30, wordWrap = true }, true);
                if (canSkip) gm.Text(new Rect(vw - 260, vh - 50, 240, 30), "Tap to skip", new GUIStyle(gm.SmallStyle) { alignment = TextAnchor.MiddleRight });
                return;
            }

            if (lost) { DrawLost(); return; }

            if (lensOn && inspecting != null)
            {
                if (lensTex == null) lensTex = MakeLensTexture();
                GUI.DrawTexture(new Rect(0, 0, vw, vh), lensTex, ScaleMode.StretchToFill);
            }

            // Top bar
            gm.DrawHudBar();
            if (inspecting != null) { if (gm.Btn(new Rect(14, 10, 120, 52), "Back")) CloseInspect(); }
            else if (gm.Btn(new Rect(14, 10, 120, 52), "Map")) { gm.LeaveToMap(); return; }
            gm.Text(new Rect(150, 10, vw - 640, 52), AreaTitle, new GUIStyle(gm.HudStyle) { alignment = Loc.Arabic ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft }, false);
            gm.Text(new Rect(vw - 480, 10, 150, 52), "◉ " + gm.Save.coins, new GUIStyle(gm.HudStyle) { alignment = TextAnchor.MiddleCenter }, false);
            if (gm.Btn(new Rect(vw - 320, 10, 145, 52), "Journal")) gm.OpenJournal();
            if (gm.Btn(new Rect(vw - 165, 10, 150, 52), "Hint")) gm.OpenHint(StepHints() ?? CurrentStage);

            DrawMonsterHud();

            if (inspecting?.room != null)
            {
                gm.DrawRoomPanel(inspecting.room);
                return;
            }
            if (inspecting == null)
            {
                // Round joystick: push up to walk, sideways to turn.
                if (circleTex == null) { circleTex = Look.Rounded(new Color(0.06f, 0.09f, 0.17f, 0.55f), Build.Gold, 128, 63, 3); knobTex = Look.Rounded(new Color(0.85f, 0.68f, 0.3f, 0.85f), new Color(1f, 0.9f, 0.6f), 64, 31, 2); }
                var c = StickCenter;
                GUI.DrawTexture(new Rect(c.x - StickR, c.y - StickR, StickR * 2, StickR * 2), circleTex);
                var k = c + new Vector2(stick.x, -stick.y) * StickR * 0.7f;
                GUI.DrawTexture(new Rect(k.x - 34, k.y - 34, 68, 68), knobTex);

                if (near != null && !Busy)
                {
                    gm.Text(new Rect(vw - 560, vh - 250, 520, 40), near.prompt, new GUIStyle(gm.BodyStyle) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold }, true);
                    if (gm.Btn(UseRect, "Use")) DoUse();
                }
                else if (!Busy && !HasBlade)
                    gm.Text(new Rect(vw - 560, vh - 160, 520, 30), "Drag to look around. Tap things to use them.", new GUIStyle(gm.SmallStyle) { alignment = TextAnchor.MiddleRight });
            }
            else
            {
                // Inspect controls
                if (inspecting.eyes.Length > 1)
                {
                    if (gm.Btn(new Rect(30, vh - 96, 90, 70), "◄")) SetView(inspecting.view - 1);
                    if (gm.Btn(new Rect(vw - 120, vh - 96, 90, 70), "►")) SetView(inspecting.view + 1);
                }
                if (gm.HasItem("lens") && InBag("lens") && gm.Btn(new Rect(140, vh - 96, 200, 70), lensOn ? "Lens: on" : "Lens: off")) lensOn = !lensOn;
                gm.Text(new Rect(vw / 2 - 300, vh - 130, 600, 30), "Tap parts to use them.", new GUIStyle(gm.SmallStyle) { alignment = TextAnchor.MiddleCenter });
            }

            DrawBag(vh);

            if (noteText != null) DrawNote();
            else if (lockDigits != null) DrawLock();
            else if (chooseItems != null) DrawChoose();
        }

        // A blue-tinted lens view: clear in the middle, dark at the edges.
        static Texture2D MakeLensTexture()
        {
            const int n = 128;
            var t = new Texture2D(n, n);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x - n / 2f, (y - n / 2f) * 0.6f).magnitude / (n / 2f);
                    float a = Mathf.SmoothStep(0.15f, 0.85f, Mathf.Clamp01((d - 0.55f) / 0.5f));
                    t.SetPixel(x, y, new Color(0.02f, 0.05f, 0.12f, Mathf.Lerp(0.18f, 0.92f, a)));
                }
            t.Apply();
            return t;
        }

        List<string> BagItems()
        {
            var items = new List<string>();
            foreach (var it in gm.Save.items) if (!it.StartsWith("flag:") && !ShownInHud(it) && InBag(it)) items.Add(it);
            return items;
        }

        float BagWidth { get { int n = BagItems().Count; return n == 0 ? 0 : n * 158 - 8; } }

        void DrawBag(float vh)
        {
            var items = BagItems();
            if (items.Count == 0) return;
            float w = 150, h = 50, gap = 8, total = items.Count * (w + gap) - gap;
            float x0 = vw / 2 - total / 2, y = vh - h - 18;
            if (inspecting != null) y = vh - h - 140;
            gm.Text(new Rect(x0, y - 30, 200, 26), "Bag", new GUIStyle(gm.SmallStyle) { alignment = TextAnchor.MiddleLeft });
            for (int i = 0; i < items.Count; i++)
            {
                var r = new Rect(x0 + i * (w + gap), y, w, h);
                if (GUI.Button(r, Loc.Shape(Loc.T(ItemName(items[i]))), new GUIStyle(gm.ButtonStyle) { fontSize = 15 }))
                {
                    Sfx.Play(Sfx.Click);
                    ShowNote(ItemName(items[i]), ItemText(items[i]));
                }
            }
        }

        // Items from other chapters stay out of this chapter's bag.
        protected virtual bool InBag(string item) => true;

        protected virtual string ItemText(string item) => "";

        // ---------- Hooks for the automated playthrough test (desktop test builds only) ----------
        public bool TestUse(string prompt)
        {
            var all = interactables.FindAll(x => x != null && x.on && x.gameObject.activeInHierarchy && x.prompt.StartsWith(prompt));
            all.Sort((a, b) => (a.transform.position - player.transform.position).sqrMagnitude.CompareTo((b.transform.position - player.transform.position).sqrMagnitude));
            var i = all.Count > 0 ? all[0] : null;
            if (i == null) { Debug.Log("[TEST] no usable thing: " + prompt); return false; }
            i.use();
            return true;
        }
        public void TestTap(string part) { if (inspecting == null) Debug.Log("[TEST] tap with nothing open: " + part); else inspecting.tap(part); }
        public void TestCode(string code) { if (lockDigits != null && lockSubmit(code)) lockDigits = null; }
        public bool TestCodeOpen() => lockDigits != null;
        public void TestCloseNote() { noteText = null; }
        public void TestLens(bool on) => lensOn = on;
        public void TestCloseInspect() => CloseInspect();
        public PuzzleRoom TestRoom => inspecting?.room;
        public void TestView(int v) => SetView(v);
        public void TestChoose(string item)
        {
            if (chooseItems != null && chooseItems.Contains(item)) { var p = choosePick; chooseItems = null; p(item); }
            else Debug.Log("[TEST] cannot choose " + item);
        }
        public void TestMoveTo(Vector3 pos)
        {
            var cc = player.GetComponent<CharacterController>();
            cc.enabled = false; player.transform.position = pos; cc.enabled = true;
            UpdateFloor();
        }

        void DrawNote()
        {
            var r = gm.Overlay(740, 460);
            gm.Text(new Rect(r.x, r.y + 16, r.width, 50), noteTitle, gm.TitleStyle);
            gm.Text(new Rect(r.x + 36, r.y + 80, r.width - 72, 280), noteText, gm.BodyStyle);
            if (gm.Btn(new Rect(r.x + r.width / 2 - 100, r.yMax - 78, 200, 56), "Close")) { noteText = null; noteTitle = null; }
        }

        void DrawLock()
        {
            int n = lockDigits.Length;
            var r = gm.Overlay(Mathf.Max(520, n * 110 + 120), 420);
            gm.Text(new Rect(r.x, r.y + 16, r.width, 50), lockTitle, gm.TitleStyle);
            float x0 = r.center.x - n * 55, y = r.y + 90;
            for (int i = 0; i < n; i++)
            {
                float x = x0 + i * 110 + 15;
                if (gm.Btn(new Rect(x, y, 80, 50), "▲")) lockDigits[i] = (lockDigits[i] + 1) % 10;
                GUI.Label(new Rect(x, y + 55, 80, 80), lockDigits[i].ToString(), new GUIStyle(gm.TitleStyle) { fontSize = 56 });
                if (gm.Btn(new Rect(x, y + 140, 80, 50), "▼")) lockDigits[i] = (lockDigits[i] + 9) % 10;
            }
            if (gm.Btn(new Rect(r.x + 40, r.yMax - 78, 200, 56), "Try"))
            {
                string code = "";
                foreach (var d in lockDigits) code += d;
                if (lockSubmit(code)) lockDigits = null;
                return;
            }
            if (gm.Btn(new Rect(r.xMax - 240, r.yMax - 78, 200, 56), "Close")) lockDigits = null;
        }

        void DrawChoose()
        {
            var r = gm.Overlay(620, 200 + chooseItems.Count * 66);
            gm.Text(new Rect(r.x, r.y + 16, r.width, 50), chooseTitle, gm.TitleStyle);
            float y = r.y + 84;
            foreach (var it in chooseItems)
            {
                if (gm.Btn(new Rect(r.x + 110, y, r.width - 220, 56), ItemName(it)))
                {
                    var pick = choosePick;
                    chooseItems = null;
                    pick(it);
                    return;
                }
                y += 66;
            }
            if (gm.Btn(new Rect(r.x + r.width / 2 - 100, r.yMax - 78, 200, 56), "Close")) chooseItems = null;
        }
    }
}
