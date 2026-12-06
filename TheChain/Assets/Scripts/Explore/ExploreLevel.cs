using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // A chapter you walk through: the player moves with arrows, uses things nearby,
    // picks up items, reads notes and enters codes. Each puzzle in the chapter's JSON is one stage.
    public abstract class ExploreLevel : MonoBehaviour
    {
        protected GameManager gm;
        protected ChapterData chapter;
        protected ExplorePlayer player;
        Camera cam;
        FollowCam follow;

        readonly List<Interactable> interactables = new List<Interactable>();
        Interactable near;
        Transform marker;

        // Areas name the room the player is in and show its story the first time.
        class Area { public string stageId; public Rect bounds; }
        readonly List<Area> areas = new List<Area>();
        // 3D text draws on top of walls, so each room's writing is shown only while the player is in that room.
        readonly List<KeyValuePair<Renderer, Area>> roomTexts = new List<KeyValuePair<Renderer, Area>>();
        Area currentArea;

        // Overlays owned by the level
        string noteTitle, noteText;
        string lockTitle; int[] lockDigits; Func<string, bool> lockSubmit;
        string chooseTitle; List<string> chooseItems; Action<string> choosePick;

        const float RefHeight = 720f;
        float vw;

        public void Init(GameManager g, ChapterData ch, Camera c)
        {
            gm = g; chapter = ch; cam = c;
            BuildLevel();
            follow = cam.gameObject.GetComponent<FollowCam>() ?? cam.gameObject.AddComponent<FollowCam>();
            follow.enabled = true;
            follow.target = player.transform;
            follow.Snap();
            foreach (var tm in GetComponentsInChildren<TextMesh>(true))
            {
                var p = tm.transform.position;
                var a = areas.Find(x => x.bounds.Contains(new Vector2(p.x, p.z)));
                roomTexts.Add(new KeyValuePair<Renderer, Area>(tm.GetComponent<Renderer>(), a));
            }
            marker = Build.Prim(PrimitiveType.Sphere, transform, Vector3.zero, Vector3.one * 0.14f, Build.Glow(Build.Gold, 2.5f), name: "Marker").transform;
            Destroy(marker.GetComponent<Collider>());
        }

        void OnDestroy()
        {
            if (follow != null) follow.enabled = false;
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

        // A pickup: tap "Take" to put it in the bag.
        protected Interactable Pickup(GameObject go, string item, string message)
        {
            Interactable it = null;
            it = Use(go, Loc.T("Take:") + " " + Loc.T(ItemName(item)), () =>
            {
                gm.GiveItem(item);
                gm.Toast(message ?? Loc.T("You take the") + " " + Loc.T(ItemName(item)) + ".");
                Sfx.Play(Sfx.Shard, 0.6f);
                it.on = false;
                go.SetActive(false);
            }, 1.3f, 0.6f);
            return it;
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
            switch (item)
            {
                case "bronze_key": return "Bronze Key";
                case "silver_key": return "Silver Key";
                case "star_fragment": return "Star Fragment";
                case "crown_piece": return "Stone Crown";
                case "hand_piece": return "Stone Hand";
                case "bowl_piece": return "Stone Bowl";
                case "chapter2_key": return "Chapter 2 Key";
                case "first_link": return "The First Link";
                default: return item;
            }
        }

        protected void Wrong(string stageId, string message)
        {
            gm.RegisterWrong(stageId);
            gm.Toast(message);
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

        bool Busy => noteText != null || lockDigits != null || chooseItems != null || gm.ModalOpen;

        // ---------- Stage tracking ----------

        // The first unsolved stage, in chapter order. Hints are for this one.
        public PuzzleDef CurrentStage
        {
            get
            {
                foreach (var p in chapter.puzzles) if (!Solved(p.id)) return p;
                return chapter.puzzles[chapter.puzzles.Length - 1];
            }
        }

        string AreaTitle => currentArea == null ? chapter.shortTitle : gm.DefTitle(currentArea.stageId);

        // ---------- Update: movement and the nearest usable thing ----------

        void Update()
        {
            float s = Screen.height / RefHeight;
            vw = Screen.width / s;

            Vector2 move = Vector2.zero;
            if (!Busy)
            {
                if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) move.x -= 1;
                if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) move.x += 1;
                if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) move.y += 1;
                if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) move.y -= 1;
                move += PadInput(s);
            }
            player.input = Vector2.ClampMagnitude(move, 1f);

            foreach (var rt in roomTexts) if (rt.Key != null) rt.Key.enabled = rt.Value == null || rt.Value == currentArea;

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
            if (!Busy)
                foreach (var i in interactables)
                {
                    if (i == null || !i.on || !i.gameObject.activeInHierarchy) continue;
                    var d = i.transform.position - player.transform.position; d.y = 0;
                    float dist = d.magnitude;
                    if (dist > i.range) continue;
                    float score = dist - 0.6f * Vector3.Dot(player.Forward, d.normalized);
                    if (score < best) { best = score; near = i; }
                }

            marker.gameObject.SetActive(near != null);
            if (near != null)
                marker.position = near.transform.position + Vector3.up * (near.markerHeight + Mathf.Sin(Time.time * 4f) * 0.06f);

            if (near != null && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
                DoUse();
        }

        void DoUse()
        {
            var i = near;
            if (i == null || i.use == null) return;
            Sfx.Play(Sfx.Click, 0.6f);
            i.use();
        }

        protected virtual void OnEnterArea(string stageId)
        {
            var d = gm.Def(stageId);
            if (d == null) return;
            gm.StartStage(stageId);
            string flag = "seen_" + stageId;
            if (!gm.HasFlag(flag))
            {
                gm.SetFlag(flag);
                ShowNote(d.title, d.intro);
            }
        }

        // ---------- On-screen arrows (held) ----------

        Rect PadRect(int dir)
        {
            // 0 up, 1 down, 2 left, 3 right, around a centre at bottom-left
            float size = 84, cx = 40 + size * 1.5f, cy = RefHeight - 40 - size * 1.5f;
            switch (dir)
            {
                case 0: return new Rect(cx - size / 2, cy - size * 1.5f, size, size);
                case 1: return new Rect(cx - size / 2, cy + size * 0.5f, size, size);
                case 2: return new Rect(cx - size * 1.5f, cy - size / 2, size, size);
                default: return new Rect(cx + size * 0.5f, cy - size / 2, size, size);
            }
        }

        Rect PadArea => new Rect(PadRect(2).x, PadRect(0).y, PadRect(3).xMax - PadRect(2).x, PadRect(1).yMax - PadRect(0).y);

        // Touches (and a held mouse) on the arrow pad steer like a joystick.
        Vector2 PadInput(float s)
        {
            var area = PadArea;
            Vector2 c = area.center;
            Vector2 result = Vector2.zero;
            void Check(Vector2 screen)
            {
                var v = new Vector2(screen.x / s, (Screen.height - screen.y) / s);
                var grow = new Rect(area.x - 30, area.y - 30, area.width + 60, area.height + 60);
                if (!grow.Contains(v)) return;
                var d = new Vector2(v.x - c.x, c.y - v.y) / (area.width * 0.3f);
                if (d.magnitude < 0.25f) return;
                result += Vector2.ClampMagnitude(d, 1f);
            }
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase != TouchPhase.Ended && t.phase != TouchPhase.Canceled) Check(t.position);
            }
            if (Input.touchCount == 0 && Input.GetMouseButton(0)) Check(Input.mousePosition);
            return result;
        }

        // ---------- GUI ----------

        public void DrawGUI(float vwidth)
        {
            vw = vwidth;
            float vh = RefHeight;

            // Top bar
            gm.DrawHudBar();
            if (gm.Btn(new Rect(14, 10, 120, 52), "Map")) { gm.LeaveToMap(); return; }
            gm.Text(new Rect(150, 10, vw - 640, 52), AreaTitle, new GUIStyle(gm.HudStyle) { alignment = Loc.Arabic ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft }, false);
            gm.Text(new Rect(vw - 480, 10, 150, 52), "◉ " + gm.Save.coins, new GUIStyle(gm.HudStyle) { alignment = TextAnchor.MiddleCenter }, false);
            if (gm.Btn(new Rect(vw - 320, 10, 145, 52), "Journal")) gm.OpenJournal();
            if (gm.Btn(new Rect(vw - 165, 10, 150, 52), "Hint")) gm.OpenHint(CurrentStage);

            // Arrow pad
            string[] arrows = { "▲", "▼", "◄", "►" };
            var c0 = GUI.color;
            GUI.color = new Color(1, 1, 1, 0.75f);
            for (int d = 0; d < 4; d++) GUI.Box(PadRect(d), arrows[d], gm.ButtonStyle);
            GUI.color = c0;

            // Use button
            var useRect = new Rect(vw - 230, vh - 200, 190, 150);
            if (near != null && !Busy)
            {
                gm.Text(new Rect(vw - 520, vh - 250, 480, 40), near.prompt, new GUIStyle(gm.BodyStyle) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold }, true);
                if (gm.Btn(useRect, "Use")) DoUse();
            }

            // Bag
            DrawBag(vh);

            if (noteText != null) DrawNote();
            else if (lockDigits != null) DrawLock();
            else if (chooseItems != null) DrawChoose();
        }

        void DrawBag(float vh)
        {
            var items = new List<string>();
            foreach (var it in gm.Save.items) if (!it.StartsWith("flag:")) items.Add(it);
            if (items.Count == 0) return;
            float w = 150, h = 50, gap = 8, total = items.Count * (w + gap) - gap;
            float x0 = vw / 2 - total / 2, y = vh - h - 18;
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

        protected virtual string ItemText(string item) => "";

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
