using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // Chapter 4, the last: the Keeper's Tower. Five floors, climbed by stairs (each floor is its own room,
    // laid side by side; the stairs carry the explorer from one to the next).
    //
    //   Gate Hall (0,0) → Gallery (14,0) → Clock Room (28,0) → Lantern Room (42,0) → Roof (56,0)
    //
    //   1. Gate Hall: four word wheels. Set the first letter's words: EVERY ANSWER CREATES ANOTHER QUESTION.
    //   2. Gallery: hang the Keepers' portraits in the order the chains were made: Star, Heart, Book, and the empty frame.
    //   3. Clock Room: the Heart's smallest part (Topaz 3) and the weight that balanced the Earth (IX): 3:45.
    //   4. Lantern Room: turn five mirrors so the light from the window reaches the crystal.
    //   5. Roof: set the three links where they were won, open the Keeper's lock (7 9 4 3), and become the fourth link.
    public class TowerLevel : ExploreLevel
    {
        const string GateId = "c4_p0_gate", Gallery = "c4_p1_gallery", ClockId = "c4_p2_clock", LanternId = "c4_p3_lantern", Final = "c4_final";
        static readonly string[] Roman = { "I", "II", "III", "IV", "V" };
        static readonly string[] Floors = { GateId, Gallery, ClockId, LanternId, Final };
        static float FloorX(int f) => f * 14;

        Material iron, plaster;
        readonly Gate[] stairGate = new Gate[4];

        protected override void BuildLevel()
        {
            wallMat = Look.Stone(new Color(0.55f, 0.52f, 0.5f), 2f);
            floorMat = Look.Stone(new Color(0.38f, 0.36f, 0.36f), 3f);
            woodMat = Look.Wood(new Color(0.45f, 0.3f, 0.18f));
            woodFloor = Look.Wood(new Color(0.4f, 0.27f, 0.17f));
            woodFloor.mainTextureScale = new Vector2(6, 2);
            goldGlow = Build.Glow(Build.Gold, 1.2f);
            iron = Build.Mat(new Color(0.16f, 0.16f, 0.18f), 0.5f);
            plaster = Look.Parchment(new Color(0.85f, 0.8f, 0.7f));

            // Someone who reached the tower has all three links. Make sure, so an odd old save can't get stuck.
            if (!Solved(Final) && !gm.HasFlag("tower_links_checked"))
            {
                gm.SetFlag("tower_links_checked");
                foreach (var l in new[] { "first_link", "second_link", "third_link" }) gm.GiveItem(l);
            }

            BuildGate();
            BuildGallery();
            BuildClock();
            BuildLantern();
            BuildRoof();

            int f = System.Array.IndexOf(Floors, CurrentStage.id);
            Spawn(f <= 0 ? new Vector3(0, 0.05f, -2.4f) : Arrival(f), 0);
            Lantern();
        }

        // ================= Floors and stairs =================

        Vector3 Arrival(int floor) => new Vector3(FloorX(floor), 0.05f, -2.7f);

        void Floor(int f, Material floor, bool up, bool down)
        {
            float x = FloorX(f);
            Room(new Vector2(x, 0), floor, up ? new[] { new Gap(x, 2) } : None, None, down ? new[] { new Gap(x, 2) } : None, None);
            AddArea(Floors[f], new Rect(x - 5, -6.5f, 10, 13));
            if (up)
            {
                CorridorZ(x, 4, 6.5f, 2);
                Cube(new Vector3(x, 1.5f, 6.5f), new Vector3(2.6f, 3, 0.3f), wallMat);
                for (int s = 0; s < 6; s++) Cube(new Vector3(x, 0.12f + s * 0.24f, 4.6f + s * 0.34f + 0.17f), new Vector3(2, 0.24f, 0.34f), floorMat, "Step");
                int ff = f;
                stairGate[f] = MakeGate(new Vector3(x, 0, 4), 2, true, iron, "StairGate");
                for (int b = 0; b < 5; b++) // bars
                    NoColliders(Build.Prim(PrimitiveType.Cube, stairGate[f].transform, new Vector3(-0.8f + b * 0.4f, 1.375f, -0.2f), new Vector3(0.06f, 2.75f, 0.06f), Build.Mat(new Color(0.3f, 0.3f, 0.32f), 0.6f)));
                Use(stairGate[f].gameObject, "Examine the iron gate", () => gm.Toast("The stairway up is barred. This floor isn't finished with you."), 1.5f, 2.0f);
                Spot(new Vector3(x, 0, 4.9f), "Climb the stairs", () => MoveTo(Arrival(ff + 1), 0), 1.0f, 1.6f);
                if (Solved(Floors[f])) stairGate[f].Open(true);
            }
            if (down)
            {
                CorridorZ(x, -6.5f, -4, 2);
                Cube(new Vector3(x, 1.5f, -6.5f), new Vector3(2.6f, 3, 0.3f), wallMat);
                Cube(new Vector3(x, -0.05f, -5.4f), new Vector3(2, 0.12f, 1.8f), Build.Mat(new Color(0.02f, 0.02f, 0.03f)), "Stairwell");
                int ff = f;
                Spot(new Vector3(x, 0, -4.3f), "Go down the stairs", () => MoveTo(new Vector3(FloorX(ff - 1), 0.05f, 3.0f), 180), 1.0f, 1.6f);
            }
        }

        void OpenStairs(int f) { if (stairGate[f] != null) stairGate[f].Open(); }

        // ================= 1. Gate Hall =================

        static readonly string[][] WheelWords =
        {
            new[] { "EVERY", "NO", "ONE", "LAST" },
            new[] { "ANSWER", "CHAIN", "DOOR", "KEY" },
            new[] { "CREATES", "OPENS", "HIDES", "ENDS" },
            new[] { "ANOTHER QUESTION", "ANOTHER DOOR", "NO ANSWER", "THE CHAIN" },
        };
        readonly int[] wheel = { 2, 1, 3, 2 };
        readonly TextMesh[] wheelText = new TextMesh[4];

        // Wheel I is on the left, or on the right in Arabic, so the words read in the right direction.
        static float WheelX(int i) => (Loc.Arabic ? -1 : 1) * (-1.65f + i * 1.1f);

        void BuildGate()
        {
            Floor(0, woodFloor, true, false);
            HangingLamp(new Vector2(0, 0), 1.3f);
            Look.Torch(transform, new Vector3(-1.6f, 2.2f, 3.75f));
            Look.Torch(transform, new Vector3(1.6f, 2.2f, 3.75f));
            Plaque("\"Say what every letter said first.\"", new Vector3(0, 2.88f, 3.8f), 0.017f);

            // The entrance from the cliff path, shut
            Cube(new Vector3(0, 1.3f, -3.8f), new Vector3(1.8f, 2.6f, 0.1f), Look.Wood(new Color(0.3f, 0.18f, 0.1f)), "Entrance");

            Cube(new Vector3(0, 0.45f, 2.6f), new Vector3(4.6f, 0.9f, 0.6f), wallMat, "WheelStand");
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                float x = WheelX(i);
                NoColliders(Build.Prim(PrimitiveType.Cylinder, transform, new Vector3(x, 1.25f, 2.6f), new Vector3(0.7f, 0.5f, 0.7f), Look.Stone(new Color(0.6f, 0.56f, 0.5f)), new Vector3(0, 0, 90)));
                wheelText[i] = Words("", new Vector3(x, 1.25f, 2.2f), 0.014f, Build.Gold);
                Plaque(Roman[i], new Vector3(x, 0.6f, 2.28f), 0.022f);
                Spot(new Vector3(x, 0, 2.0f), Loc.T("Turn word wheel") + " " + Roman[i], () => TurnWheel(k), 0.6f, 1.7f);
            }

            Cube(new Vector3(-3.6f, 0.4f, -1.2f), new Vector3(1.2f, 0.8f, 0.8f), woodMat, "LetterTable");
            for (int i = 0; i < 3; i++)
                NoColliders(Cube(new Vector3(-3.9f + i * 0.3f, 0.81f + i * 0.005f, -1.2f + i * 0.06f), new Vector3(0.34f, 0.01f, 0.44f), plaster, "Letter"));
            Spot(new Vector3(-3.6f, 0, -0.4f), "Read the letters on the table", () => ShowNote("The Letters",
                "Copies of every letter you received, in the order they came. The first one is the oldest, its edges soft from handling.\n\nOn top lies a new note:\n\"The tower opens for whoever remembers how it all began.\""), 1.2f, 1.2f);

            if (Solved(GateId)) System.Array.Copy(new[] { 0, 0, 0, 0 }, wheel, 4);
            ShowWheels();
            Shard(GateId, new Vector3(4.4f, 0.3f, -3.4f));
        }

        void ShowWheels()
        {
            for (int i = 0; i < 4; i++) wheelText[i].text = Loc.Shape(Loc.T(WheelWords[i][wheel[i]]));
        }

        void TurnWheel(int i)
        {
            if (Solved(GateId)) { gm.Toast("The words are set."); return; }
            wheel[i] = (wheel[i] + 1) % 4;
            ShowWheels();
            Sfx.Play(Sfx.Turn);
            foreach (var w in wheel) if (w != 0) return;
            Juice.Burst(new Vector3(0, 1.5f, 2.4f), Build.Gold, 60);
            OpenStairs(0);
            gm.SolvePuzzle(GateId);
            gm.Toast("The wheels lock together. The iron gate to the stairs rises.", 4f);
        }

        // ================= 2. Gallery =================

        // Portraits: 0 Keeper of the Star, 1 Keeper of the Heart, 2 Keeper of the Book, 3 the empty frame.
        readonly int[] hung = { 2, 3, 0, 1 };
        readonly Transform[] portrait = new Transform[4];
        readonly Renderer[] slotFrame = new Renderer[4];
        int picked = -1;
        GameObject sigil;
        static readonly float[] SlotZ = { -2.7f, -0.9f, 0.9f, 2.7f };
        static Vector3 SlotPos(int i) => new Vector3(FloorX(1) - 4.72f, 1.7f, SlotZ[i]);

        void BuildGallery()
        {
            float x = FloorX(1);
            Floor(1, woodFloor, true, true);
            HangingLamp(new Vector2(x, 0), 1.3f);
            Plaque("\"Each Keeper closed one chain,\nin the order the chains were made.\nThe last frame waits for the next.\"", new Vector3(x + 4.82f, 2.0f, 0), 0.02f, 90);

            var frameMat = Look.Wood(new Color(0.35f, 0.2f, 0.1f));
            for (int i = 0; i < 4; i++)
            {
                var p = SlotPos(i);
                slotFrame[i] = Cube(p + new Vector3(-0.05f, 0, 0), new Vector3(0.06f, 1.3f, 1.0f), frameMat, "Slot" + i).GetComponent<Renderer>();
                NoColliders(Cube(p, new Vector3(0.02f, 1.1f, 0.8f), plaster, "Canvas"));
                Words(Roman[i], new Vector3(p.x + 0.02f, 0.85f, p.z), 0.022f, Carved, new Vector3(0, -90, 0));
            }

            for (int k = 0; k < 4; k++)
            {
                // Built in local XY, facing local -Z, then turned to face into the room (+X).
                var root = new GameObject("Portrait" + k).transform;
                root.SetParent(transform, false);
                root.localEulerAngles = new Vector3(0, -90, 0);
                portrait[k] = root;
                if (k == 3) continue; // the empty frame
                var shadow = Build.Mat(new Color(0.2f, 0.17f, 0.16f));
                NoColliders(Build.Prim(PrimitiveType.Sphere, root, new Vector3(0, 0.22f, -0.02f), new Vector3(0.26f, 0.3f, 0.02f), shadow));
                NoColliders(Build.Prim(PrimitiveType.Sphere, root, new Vector3(0, -0.28f, -0.02f), new Vector3(0.62f, 0.5f, 0.02f), shadow));
                if (k == 0) SymbolAt(3, root, new Vector3(0, -0.2f, -0.05f), 0.4f, goldGlow);
                else if (k == 1) NoColliders(Gems.Make(Gems.Fire, root, new Vector3(0, -0.2f, -0.08f), 0.18f, false));
                else
                {
                    NoColliders(Build.Prim(PrimitiveType.Cube, root, new Vector3(0, -0.22f, -0.05f), new Vector3(0.28f, 0.2f, 0.04f), Build.Glow(new Color(0.45f, 0.15f, 0.12f), 0.4f)));
                    NoColliders(Build.Prim(PrimitiveType.Cube, root, new Vector3(0, -0.22f, -0.075f), new Vector3(0.02f, 0.2f, 0.01f), goldGlow));
                }
            }
            sigil = new GameObject("Sigil");
            sigil.transform.SetParent(portrait[3], false);
            for (int s = 0; s < 4; s++)
                SymbolAt(s, sigil.transform, new Vector3(s % 2 == 0 ? 0 : (s == 1 ? 0.22f : -0.22f), s == 0 ? 0.22f : s == 2 ? -0.22f : 0, -0.03f), 0.22f, Build.Glow(new Color(0.9f, 0.3f, 1f), 1.6f));

            Spot(new Vector3(x - 3.6f, 0, 0), "Look closer: Portraits", () => OpenInspect(new Inspect
            {
                title = "The Keepers",
                eyes = new[] { new Vector3(x - 1.4f, 1.7f, 0) }, looks = new[] { new Vector3(x - 4.7f, 1.6f, 0) },
                tap = part => { if (part.StartsWith("Slot")) PickSlot(part[4] - '0'); },
            }), 1.6f, 1.2f);

            if (Solved(Gallery)) for (int i = 0; i < 4; i++) hung[i] = i;
            sigil.SetActive(Solved(Gallery));
            PlacePortraits(true);
            Shard(Gallery, new Vector3(x + 4.4f, 0.3f, 3.4f));
        }

        void PlacePortraits(bool instant)
        {
            for (int i = 0; i < 4; i++)
            {
                var t = portrait[hung[i]];
                var target = SlotPos(i) + new Vector3(0.02f, 0, 0);
                t.localPosition = instant ? target : t.localPosition;
                portraitTarget[hung[i]] = target;
            }
        }

        readonly Vector3[] portraitTarget = new Vector3[4];

        void PickSlot(int i)
        {
            if (Solved(Gallery)) { gm.Toast("The Keepers hang in order. The last frame has a face now."); return; }
            if (picked < 0)
            {
                picked = i;
                Build.SetGlow(slotFrame[i], Build.Gold, 0.8f);
                Sfx.Play(Sfx.Click);
                return;
            }
            Build.SetGlow(slotFrame[picked], Color.black, 0);
            if (picked != i) { (hung[picked], hung[i]) = (hung[i], hung[picked]); Sfx.Play(Sfx.Turn); }
            picked = -1;
            PlacePortraits(false);
            for (int k = 0; k < 4; k++) if (hung[k] != k) return;
            sigil.SetActive(true);
            Juice.Burst(SlotPos(3) + new Vector3(0.2f, 0, 0), new Color(0.9f, 0.3f, 1f), 60);
            OpenStairs(1);
            gm.SolvePuzzle(Gallery);
            gm.Toast("In the empty frame, the sign of the Chain begins to glow. Somewhere above, a gate opens.", 4.5f);
        }

        // ================= 3. Clock Room =================

        int hour = 12, minute;
        Transform hourHand, minuteHand, pendulum;
        readonly List<Transform> wallGears = new List<Transform>();
        static Vector3 ClockCenter => new Vector3(FloorX(2) - 4.48f, 1.95f, 0);

        void BuildClock()
        {
            float x = FloorX(2);
            Floor(2, floorMat, true, true);
            HangingLamp(new Vector2(x, 0), 1.2f);
            Look.Torch(transform, new Vector3(x - 4.75f, 2.2f, -2.2f));

            // The clock on the west wall, facing into the room
            var c = ClockCenter;
            Cube(new Vector3(c.x - 0.22f, 1.45f, 0), new Vector3(0.3f, 2.9f, 2.0f), woodMat, "ClockCase");
            NoColliders(Build.Prim(PrimitiveType.Cylinder, transform, c, new Vector3(1.7f, 0.02f, 1.7f), plaster, new Vector3(0, 0, 90)));
            for (int n = 1; n <= 12; n++)
            {
                float a = n * 30 * Mathf.Deg2Rad;
                Words(n.ToString(), c + new Vector3(0.03f, Mathf.Cos(a) * 0.68f, Mathf.Sin(a) * 0.68f), 0.02f, new Color(0.2f, 0.12f, 0.06f), new Vector3(0, -90, 0));
            }
            hourHand = Hand(0.42f, 0.07f, 0.05f);
            minuteHand = Hand(0.66f, 0.045f, 0.07f);
            pendulum = new GameObject("Pendulum").transform;
            pendulum.SetParent(transform, false);
            pendulum.localPosition = c + new Vector3(0.05f, -0.9f, 0);
            NoColliders(Build.Prim(PrimitiveType.Cube, pendulum, new Vector3(0, -0.3f, 0), new Vector3(0.02f, 0.6f, 0.03f), goldGlow));
            NoColliders(Build.Prim(PrimitiveType.Cylinder, pendulum, new Vector3(0, -0.65f, 0), new Vector3(0.22f, 0.02f, 0.22f), goldGlow, new Vector3(0, 0, 90)));

            // The controls under the clock
            Cube(new Vector3(c.x + 0.05f, 0.75f, 0.75f), new Vector3(0.12f, 0.16f, 0.16f), goldGlow, "HourKnob");
            Cube(new Vector3(c.x + 0.05f, 0.75f, -0.75f), new Vector3(0.12f, 0.16f, 0.16f), goldGlow, "MinuteKnob");
            Words("H", new Vector3(c.x + 0.12f, 0.98f, 0.75f), 0.02f, Carved, new Vector3(0, -90, 0));
            Words("M", new Vector3(c.x + 0.12f, 0.98f, -0.75f), 0.02f, Carved, new Vector3(0, -90, 0));
            Cube(new Vector3(c.x + 0.1f, 0.35f, 0), new Vector3(0.1f, 0.45f, 0.1f), iron, "StartLever");

            Spot(new Vector3(x - 3.4f, 0, 0), "Look closer: Clock", () => OpenInspect(new Inspect
            {
                title = "The Tower Clock",
                eyes = new[] { new Vector3(c.x + 2.6f, 1.45f, 0) }, looks = new[] { new Vector3(c.x, 1.3f, 0) },
                tap = TapClock,
            }), 1.5f, 1.4f);

            // The Keeper's diary on a desk
            Cube(new Vector3(x + 3.4f, 0.4f, 2.6f), new Vector3(1.4f, 0.8f, 0.8f), woodMat, "Desk");
            NoColliders(Cube(new Vector3(x + 3.4f, 0.82f, 2.6f), new Vector3(0.5f, 0.04f, 0.36f), Build.Mat(new Color(0.3f, 0.12f, 0.1f)), "Diary"));
            Spot(new Vector3(x + 3.4f, 0, 1.8f), "Read the Keeper's diary", () => ShowNote("The Keeper's Diary",
                "\"I stopped the tower clock on the night the Chain was made, so I would never forget the hour.\n\nThe hour hand on the Heart's smallest part.\nThe minute hand on the weight that balanced the Earth.\n\nWind it again only when you remember.\""), 1.2f, 1.2f);

            // Gears on the east wall, still until the clock runs
            for (int i = 0; i < 3; i++)
            {
                var g = new GameObject("Gear").transform;
                g.SetParent(transform, false);
                g.localPosition = new Vector3(x + 4.8f, 1.2f + i * 0.55f, -1.6f + i * 1.2f);
                float r = 0.5f + 0.25f * (i % 2);
                NoColliders(Build.Prim(PrimitiveType.Cylinder, g, Vector3.zero, new Vector3(r * 2, 0.04f, r * 2), Build.Mat(new Color(0.55f, 0.42f, 0.22f), 0.6f), new Vector3(0, 0, 90)));
                for (int t = 0; t < 10; t++)
                    NoColliders(Build.Prim(PrimitiveType.Cube, g, Quaternion.Euler(t * 36, 0, 0) * new Vector3(0, r, 0), new Vector3(0.04f, 0.14f, 0.1f), Build.Mat(new Color(0.55f, 0.42f, 0.22f), 0.6f), new Vector3(t * 36, 0, 0)));
                wallGears.Add(g);
            }

            if (Solved(ClockId)) { hour = 3; minute = 45; }
            SetHands();
            Shard(ClockId, new Vector3(x + 4.4f, 0.3f, -3.4f));
        }

        Transform Hand(float length, float width, float depth)
        {
            var pivot = new GameObject("Hand").transform;
            pivot.SetParent(transform, false);
            pivot.localPosition = ClockCenter + new Vector3(depth, 0, 0);
            NoColliders(Build.Prim(PrimitiveType.Cube, pivot, new Vector3(0, length / 2 - 0.05f, 0), new Vector3(0.02f, length, width), Build.Mat(new Color(0.1f, 0.08f, 0.07f))));
            return pivot;
        }

        void SetHands()
        {
            hourHand.localRotation = Quaternion.Euler((hour % 12) * 30 + minute * 0.5f, 0, 0);
            minuteHand.localRotation = Quaternion.Euler(minute * 6, 0, 0);
        }

        void TapClock(string part)
        {
            if (Solved(ClockId)) { gm.Toast("The clock runs again."); return; }
            if (part == "HourKnob") { hour = hour % 12 + 1; Sfx.Play(Sfx.Click); SetHands(); }
            else if (part == "MinuteKnob") { minute = (minute + 5) % 60; Sfx.Play(Sfx.Click); SetHands(); }
            else if (part == "StartLever") StartClock();
        }

        void StartClock()
        {
            Sfx.Play(Sfx.Turn);
            if (hour != 3 || minute != 45) { Wrong(ClockId, "The clock ticks once, then stops again."); return; }
            CloseInspect();
            OpenStairs(2);
            gm.SolvePuzzle(ClockId);
            gm.Toast("The pendulum swings. Gears turn in the walls, and the gate to the stairs rises.", 4.5f);
        }

        // ================= 4. Lantern Room =================

        // Cells of a 4 x 3 grid around the room's centre. Light enters from the west along z = 0.
        static readonly Vector2Int[] MirrorCell = { new Vector2Int(-3, 0), new Vector2Int(-3, 2), new Vector2Int(1, 2), new Vector2Int(1, -2), new Vector2Int(3, -2) };
        static readonly bool[] MirrorAnswer = { true, true, false, false, true }; // true = "/", false = "\"
        static readonly Vector2Int Crystal = new Vector2Int(3, 0);
        readonly bool[] slash = { false, false, true, true, false };
        readonly Transform[] mirror = new Transform[5];
        Transform beam, shutter;
        Renderer crystal;
        Light crystalLight, windowLight;
        bool shuttersOpen;
        const float BeamY = 1.25f;

        Vector3 Cell(Vector2Int c) => new Vector3(FloorX(3) + c.x, 0, c.y);

        void BuildLantern()
        {
            float x = FloorX(3);
            Floor(3, floorMat, true, true);
            Look.Torch(transform, new Vector3(x + 4.75f, 2.2f, 2.6f));
            HangingLamp(new Vector2(x, -3), 0.6f);
            Plaque("\"Give the light a path.\"", new Vector3(x - 2.6f, 2.5f, 3.8f), 0.02f);

            // The window in the west wall, behind shutters
            NoColliders(Cube(new Vector3(x - 4.83f, BeamY, 0), new Vector3(0.02f, 0.9f, 0.7f), Build.Glow(new Color(1f, 0.95f, 0.8f), 2.5f), "Window"));
            shutter = Cube(new Vector3(x - 4.78f, BeamY, 0), new Vector3(0.06f, 1.0f, 0.8f), Look.Wood(new Color(0.35f, 0.22f, 0.12f)), "Shutter").transform;
            Spot(new Vector3(x - 4.2f, 0, -0.9f), "Open the shutters", () =>
            {
                if (shuttersOpen) { gm.Toast("Moonlight pours in through the window."); return; }
                shuttersOpen = true;
                Sfx.Play(Sfx.Turn);
                Trace();
            }, 1.0f, 1.8f);

            var pedestal = Look.Stone(new Color(0.5f, 0.48f, 0.45f));
            var glass = Build.Glow(new Color(0.75f, 0.85f, 0.95f), 0.5f);
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                var root = new GameObject("MirrorStand" + i);
                root.transform.SetParent(transform, false);
                root.transform.localPosition = Cell(MirrorCell[i]);
                Build.Prim(PrimitiveType.Cube, root.transform, new Vector3(0, 0.45f, 0), new Vector3(0.3f, 0.9f, 0.3f), pedestal, name: "Pedestal");
                mirror[i] = new GameObject("Mirror").transform;
                mirror[i].SetParent(root.transform, false);
                mirror[i].localPosition = new Vector3(0, BeamY, 0);
                NoColliders(Build.Prim(PrimitiveType.Cube, mirror[i], Vector3.zero, new Vector3(0.8f, 0.6f, 0.05f), glass));
                NoColliders(Build.Prim(PrimitiveType.Cube, mirror[i], new Vector3(0, 0, 0.035f), new Vector3(0.84f, 0.64f, 0.02f), Build.Mat(new Color(0.5f, 0.4f, 0.2f), 0.6f)));
                Use(root, "Turn the mirror", () => TurnMirror(k), 1.0f, 1.8f);
            }
            var cr = new GameObject("CrystalStand");
            cr.transform.SetParent(transform, false);
            cr.transform.localPosition = Cell(Crystal);
            Build.Prim(PrimitiveType.Cube, cr.transform, new Vector3(0, 0.45f, 0), new Vector3(0.3f, 0.9f, 0.3f), pedestal, name: "Pedestal");
            crystal = Build.Prim(PrimitiveType.Cube, cr.transform, new Vector3(0, BeamY, 0), Vector3.one * 0.32f, Build.Mat(new Color(0.55f, 0.35f, 0.6f), 0.8f), new Vector3(45, 0, 45), "Crystal").GetComponent<Renderer>();
            crystalLight = PointLight(Cell(Crystal) + Vector3.up * BeamY, new Color(0.9f, 0.45f, 1f), 4.5f, 3.2f);
            windowLight = PointLight(new Vector3(x - 4.2f, BeamY, 0), new Color(1f, 0.9f, 0.65f), 3.5f, 2.6f);
            Use(cr, "Examine the crystal", () => gm.Toast(Solved(LanternId) ? "The crystal burns with stored light." : "A clear crystal, dark and cold. It wants light."), 1.0f, 1.8f);

            beam = new GameObject("Beam").transform;
            beam.SetParent(transform, false);

            if (Solved(LanternId)) { System.Array.Copy(MirrorAnswer, slash, 5); shuttersOpen = true; }
            for (int i = 0; i < 5; i++) mirror[i].localRotation = MirrorRot(i);
            Trace();
            Shard(LanternId, new Vector3(x - 4.4f, 0.3f, 3.4f));
        }

        Light PointLight(Vector3 pos, Color c, float intensity, float range)
        {
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.localPosition = pos;
            l.type = LightType.Point; l.color = c; l.intensity = intensity; l.range = range;
            l.enabled = false;
            return l;
        }

        Quaternion MirrorRot(int i) => Quaternion.Euler(0, slash[i] ? -45 : 45, 0);

        void TurnMirror(int i)
        {
            if (Solved(LanternId)) { gm.Toast("The light has found its path."); return; }
            slash[i] = !slash[i];
            Sfx.Play(Sfx.Turn);
            Trace();
        }

        // Follows the light from the window, cell by cell, and draws it.
        void Trace()
        {
            foreach (Transform t in beam) Destroy(t.gameObject);
            if (shutter != null) shutter.gameObject.SetActive(!shuttersOpen);
            if (windowLight != null) windowLight.enabled = shuttersOpen;
            if (crystalLight != null) crystalLight.enabled = false;
            if (!shuttersOpen) return;
            var mat = Build.Glow(new Color(1f, 0.96f, 0.75f), 4.5f);
            var at = new Vector2Int(-5, 0);
            var dir = new Vector2Int(1, 0);
            bool hit = false;
            for (int step = 0; step < 20; step++)
            {
                var next = at + dir * 2;
                if (Mathf.Abs(next.x) > 3 || Mathf.Abs(next.y) > 2)
                {
                    // to the wall
                    var end = new Vector2(at.x + dir.x * (4.85f - Mathf.Abs(at.x) * Mathf.Abs(dir.x)), at.y + dir.y * (3.85f - Mathf.Abs(at.y) * Mathf.Abs(dir.y)));
                    Segment(at, end, mat);
                    var spot = Build.Prim(PrimitiveType.Sphere, beam, new Vector3(FloorX(3) + end.x, BeamY, end.y), Vector3.one * 0.12f, mat);
                    NoColliders(spot);
                    break;
                }
                Segment(at, next, mat);
                at = next;
                if (at == Crystal) { hit = true; break; }
                int m = System.Array.IndexOf(MirrorCell, at);
                if (m >= 0) dir = slash[m] ? new Vector2Int(dir.y, dir.x) : new Vector2Int(-dir.y, -dir.x);
            }
            Build.SetGlow(crystal, hit ? new Color(0.9f, 0.4f, 1f) : Color.black, hit ? 3f : 0);
            crystal.material.color = hit ? new Color(0.95f, 0.7f, 1f) : new Color(0.55f, 0.35f, 0.6f);
            if (crystalLight != null) crystalLight.enabled = hit;
            if (hit && !Solved(LanternId))
            {
                Juice.Burst(Cell(Crystal) + Vector3.up * BeamY, new Color(0.9f, 0.4f, 1f), 90);
                OpenStairs(3);
                gm.SolvePuzzle(LanternId);
                gm.Toast("The crystal drinks the light and blazes. The last stairway opens: to the roof.", 4.5f);
            }
        }

        void Segment(Vector2 a, Vector2 b, Material m)
        {
            var d = b - a;
            var mid = (a + b) / 2;
            NoColliders(Build.Prim(PrimitiveType.Cube, beam, new Vector3(FloorX(3) + mid.x, BeamY, mid.y), new Vector3(d.magnitude + 0.04f, 0.035f, 0.035f), m, new Vector3(0, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 0)));
        }

        // ================= 5. Roof =================

        static readonly string[] LinkItems = { "first_link", "second_link", "third_link" };
        static readonly string[] HollowText = { "WHERE A STAR\nWAS MADE WHOLE", "WHERE A HEART\nBURNED WHITE", "WHERE A PAGE\nWAS WRITTEN", "WHERE YOU\nSTAND" };
        readonly GameObject[] linkShown = new GameObject[4];
        GameObject lockStone, skyBeam;
        float HollowX(int i) => FloorX(4) - 1.5f + i * 1.0f;
        Vector3 HollowPos(int i) => new Vector3(HollowX(i), 1.03f, 2.6f);
        bool LinkSet(int i) => gm.HasFlag("tower_link_" + i) || Solved(Final);
        bool LockOpen => gm.HasFlag("tower_lock") || Solved(Final);

        void BuildRoof()
        {
            float x = FloorX(4);
            // An open roof: a low parapet, the sky above
            Cube(new Vector3(x, -0.1f, 0), new Vector3(10, 0.2f, 8), floorMat, "Floor");
            AddArea(Final, new Rect(x - 5, -6.5f, 10, 13));
            Cube(new Vector3(x, 0.55f, 4), new Vector3(10, 1.1f, 0.3f), wallMat);
            Cube(new Vector3(x - 5, 0.55f, 0), new Vector3(0.3f, 1.1f, 8), wallMat);
            Cube(new Vector3(x + 5, 0.55f, 0), new Vector3(0.3f, 1.1f, 8), wallMat);
            Cube(new Vector3(x - 3.25f, 0.55f, -4), new Vector3(3.5f, 1.1f, 0.3f), wallMat);
            Cube(new Vector3(x + 3.25f, 0.55f, -4), new Vector3(3.5f, 1.1f, 0.3f), wallMat);
            // the stair head
            Cube(new Vector3(x, 1.5f, -5.6f), new Vector3(2.6f, 3, 0.3f), wallMat);
            Cube(new Vector3(x - 1.15f, 1.5f, -4.8f), new Vector3(0.3f, 3, 1.6f), wallMat);
            Cube(new Vector3(x + 1.15f, 1.5f, -4.8f), new Vector3(0.3f, 3, 1.6f), wallMat);
            Cube(new Vector3(x, -0.05f, -4.8f), new Vector3(2, 0.12f, 1.6f), Build.Mat(new Color(0.02f, 0.02f, 0.03f)), "Stairwell");
            Spot(new Vector3(x, 0, -4.1f), "Go down the stairs", () => MoveTo(new Vector3(FloorX(3), 0.05f, 3.0f), 180), 1.0f, 1.6f);

            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.transform.SetParent(transform, false);
            moon.transform.position = new Vector3(x, 8, -4);
            moon.transform.LookAt(new Vector3(x, 0, 2));
            moon.type = LightType.Spot; moon.spotAngle = 80; moon.range = 16; moon.intensity = 2.2f;
            moon.color = new Color(0.7f, 0.8f, 1f);
            NoColliders(Build.Prim(PrimitiveType.Sphere, transform, new Vector3(x + 6, 11, 18), Vector3.one * 2.4f, Build.Glow(new Color(0.85f, 0.9f, 1f), 2.5f), name: "Moon"));
            var rnd = new System.Random(9);
            var starMat = Build.Glow(new Color(0.8f, 0.88f, 1f), 3f);
            for (int i = 0; i < 70; i++)
            {
                float a = (float)rnd.NextDouble() * Mathf.PI * 2, up = 0.25f + (float)rnd.NextDouble() * 0.7f;
                var dir = new Vector3(Mathf.Cos(a) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Sin(a) * Mathf.Cos(up));
                NoColliders(Build.Prim(PrimitiveType.Cube, transform, new Vector3(x, 0, 0) + dir * 16, Vector3.one * (0.05f + 0.08f * (float)rnd.NextDouble()), starMat, new Vector3(45, 45, 0)));
            }

            // The table of hollows
            Cube(new Vector3(x, 0.5f, 2.6f), new Vector3(4.4f, 1.0f, 0.9f), Look.Stone(new Color(0.55f, 0.52f, 0.5f)), "HollowTable");
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                NoColliders(Build.Prim(PrimitiveType.Cylinder, transform, HollowPos(i) + new Vector3(0, -0.02f, 0), new Vector3(0.6f, 0.01f, 0.6f), Build.Mat(new Color(0.12f, 0.11f, 0.12f)), name: "Hollow"));
                Words(HollowText[i], new Vector3(HollowX(i), 0.65f, 2.13f), 0.0085f, Carved);
                if (i < 3) Spot(new Vector3(HollowX(i), 0, 1.75f), Loc.T("Set a link in hollow") + " " + Roman[i], () => SetLink(k), 0.55f, 1.6f);
                else Spot(new Vector3(HollowX(i), 0, 1.75f), "Hold out your hand", HoldOutHand, 0.55f, 1.6f);
                if (i < 3 && LinkSet(i)) ShowLink(i);
            }

            // The Keeper's lock on a standing stone
            Cube(new Vector3(x - 3.6f, 1.0f, 2.9f), new Vector3(1.2f, 2.0f, 0.4f), Look.Stone(new Color(0.45f, 0.43f, 0.45f)), "StandingStone");
            Plaque("\"Four chains, four numbers:\nthe Temple's first light,\nthe Heart's greatest part,\nthe Library's volume,\nthe Tower's hour.\"", new Vector3(x - 3.6f, 1.45f, 2.68f), 0.011f);
            lockStone = Cube(new Vector3(x - 3.6f, 0.65f, 2.66f), new Vector3(0.6f, 0.3f, 0.06f), goldGlow, "KeeperLock");
            NoColliders(lockStone);
            Spot(new Vector3(x - 3.6f, 0, 2.0f), "Turn the Keeper's lock", () =>
            {
                if (LockOpen) { gm.Toast("The Keeper's lock is open."); return; }
                AskCode("The Keeper's Lock", 4, code =>
                {
                    if (code != gm.Def(Final).solution) { Wrong(Final, "The lock stays shut."); return false; }
                    gm.SetFlag("tower_lock");
                    lockStone.SetActive(false);
                    Sfx.Play(Sfx.Unlock); Haptics.Heavy();
                    gm.Toast("The lock sinks into the stone. Something in the table wakes.", 4f);
                    return true;
                });
            }, 1.0f, 1.6f);
            if (LockOpen) lockStone.SetActive(false);

            skyBeam = Build.Prim(PrimitiveType.Cylinder, transform, new Vector3(HollowX(3), 15, 2.6f), new Vector3(0.25f, 14, 0.25f), Build.Glow(new Color(0.95f, 0.75f, 1f), 3f), name: "SkyBeam");
            NoColliders(skyBeam);
            skyBeam.SetActive(Solved(Final));
            if (Solved(Final)) ShowLink(3);
        }

        // A chain link: an oval loop of gold lying in its hollow.
        void ShowLink(int i)
        {
            if (linkShown[i] != null) return;
            var root = new GameObject("Link" + i).transform;
            root.SetParent(transform, false);
            root.localPosition = HollowPos(i) + Vector3.up * 0.05f;
            var m = Build.Glow(i == 3 ? new Color(0.95f, 0.6f, 1f) : Build.Gold, 1.6f);
            NoColliders(Build.Prim(PrimitiveType.Cube, root, new Vector3(0, 0, 0.11f), new Vector3(0.36f, 0.06f, 0.06f), m));
            NoColliders(Build.Prim(PrimitiveType.Cube, root, new Vector3(0, 0, -0.11f), new Vector3(0.36f, 0.06f, 0.06f), m));
            NoColliders(Build.Prim(PrimitiveType.Cube, root, new Vector3(0.18f, 0, 0), new Vector3(0.06f, 0.06f, 0.28f), m));
            NoColliders(Build.Prim(PrimitiveType.Cube, root, new Vector3(-0.18f, 0, 0), new Vector3(0.06f, 0.06f, 0.28f), m));
            linkShown[i] = root.gameObject;
        }

        void SetLink(int i)
        {
            if (LinkSet(i)) { gm.Toast("A link already rests in this hollow."); return; }
            AskItem("Set which link?", LinkItems, item =>
            {
                if (item != LinkItems[i]) { Wrong(Final, "The link will not settle there."); return; }
                gm.TakeItem(item);
                gm.SetFlag("tower_link_" + i);
                ShowLink(i);
                Juice.Burst(HollowPos(i), Build.Gold, 40);
                Sfx.Play(Sfx.Unlock);
                gm.Toast("The link settles into the hollow and begins to glow.");
            });
        }

        void HoldOutHand()
        {
            if (Solved(Final)) { gm.Toast("The Chain is whole."); return; }
            if (!LinkSet(0) || !LinkSet(1) || !LinkSet(2)) { gm.Toast("The other hollows are still empty."); return; }
            if (!LockOpen) { gm.Toast("You hold out your hand. Nothing happens. The Keeper's lock is still closed."); return; }
            ShowLink(3);
            skyBeam.SetActive(true);
            Juice.Burst(HollowPos(3) + Vector3.up * 0.3f, new Color(0.95f, 0.6f, 1f), 160, 4f, 0.09f);
            Haptics.Heavy();
            gm.SolvePuzzle(Final);
        }

        // ================= Every frame =================

        protected override void Tick()
        {
            for (int k = 0; k < 4; k++)
                portrait[k].localPosition = Vector3.Lerp(portrait[k].localPosition, portraitTarget[k], Time.deltaTime * 8f);
            bool running = Solved(ClockId);
            if (running)
            {
                pendulum.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 2.6f) * 14f, 0, 0);
                for (int i = 0; i < wallGears.Count; i++) wallGears[i].Rotate((i % 2 == 0 ? 30 : -40) * Time.deltaTime, 0, 0, Space.Self);
            }
            if (skyBeam.activeSelf) skyBeam.transform.localScale = new Vector3(0.25f + Mathf.Sin(Time.time * 3) * 0.04f, 14, 0.25f + Mathf.Sin(Time.time * 3) * 0.04f);
            // The open roof: thinner fog, so the sky shows.
            RenderSettings.fogDensity = player.transform.position.x > FloorX(4) - 6 ? 0.018f : 0.045f;
        }

        void OnDisable() => Look.Atmosphere();

        // ================= Bag =================

        protected override bool InBag(string item) => item.StartsWith("tower_") || item == "first_link" || item == "second_link" || item == "third_link" || item == "fourth_link";

        protected override string ItemText(string item)
        {
            switch (item)
            {
                case "first_link": return "The first link of the Chain, won at the Altar of the Forgotten Temple, where a broken star was made whole.";
                case "second_link": return "The second link of the Chain, won at the Heart Gate of the Sunken Temple, where the Heart burned white.";
                case "third_link": return "The third link of the Chain, won in the Silent Library, where the last page was written.";
                case "fourth_link": return "The fourth link of the Chain. It was never lost. You were holding it all along.";
                default: return "";
            }
        }
    }
}
