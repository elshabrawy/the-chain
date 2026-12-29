using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // The Attic: one big room, many linked puzzles. The steps, in the order they unlock each other:
    //   1. Find three brass gears (the vase on the bookshelf, under the rug, in the coat).
    //   2. Pull the coloured books in the stained-glass window's order (blue, yellow, red, green): the LENS.
    //   3. Read the letter through the lens: "The clock stopped at ten past four."
    //   4. Put the gears in the clock and set it to 4:10: the clock case opens, the BRASS KEY.
    //   5. Open the desk drawer with the brass key: the SUN DISC and a diary page.
    //   6. Set the sun disc into the box lid: dots glow on the box's sides. Start where the sun points, go clockwise: 142.
    //   The box holds part 1 of the Chain Stone and the bronze key for the attic door.
    public partial class TempleLevel
    {
        const float AX = -3f, AZ = 0f;                 // attic centre; 16 x 12
        static readonly Vector3 BoxPos = new Vector3(-4.5f, 0, -1.8f);

        Gate g1;
        Transform boxLid, drawer, hourHand, minuteHand, compartment, caseDoor;
        GameObject sunDiscOnLid, lensObj, brassKeyObj, discInDrawer, diaryObj, gemObj, bronzeKeyObj, rugFlap;
        readonly List<GameObject> boxDots = new List<GameObject>();
        readonly List<GameObject> clockGears = new List<GameObject>();
        readonly Dictionary<string, Transform> books = new Dictionary<string, Transform>();
        readonly List<string> pulled = new List<string>();
        static readonly string[] BookOrder = { "Book_Blue", "Book_Yellow", "Book_Red", "Book_Green" };
        int hour = 12, minute = 0;
        Material woodDark, brass;

        void BuildAttic()
        {
            woodDark = Look.Wood(new Color(0.42f, 0.28f, 0.17f));
            brass = Build.Glow(new Color(0.85f, 0.65f, 0.3f), 0.35f);

            // Room shell (16 x 12), door east into the temple corridor
            Cube(new Vector3(AX, -0.1f, AZ), new Vector3(16, 0.2f, 12), woodFloor, "Floor");
            WallX(AZ + 6, AX - 8, AX + 8, H);
            WallX(AZ - 6, AX - 8, AX + 8, H, new Gap(1.5f, 2)); // down to the crypt
            WallZ(AX + 8, AZ - 6, AZ + 6, H, new Gap(0, 2));
            WallZ(AX - 8, AZ - 6, AZ + 6, H);
            // roof beams
            for (int i = 0; i < 4; i++) Cube(new Vector3(AX - 6 + i * 4, H - 0.1f, AZ), new Vector3(0.25f, 0.25f, 12), woodDark);
            AddArea(Box, new Rect(AX - 8, AZ - 6, 16, 12));
            Look.Torch(transform, new Vector3(-7f, 2.2f, 5.75f));
            Look.Torch(transform, new Vector3(0.5f, 2.2f, 5.75f));
            Lamp(new Vector3(-7, 2.6f, -2.5f));
            Lamp(new Vector3(0.5f, 2.6f, -2.5f));

            BuildDesk();
            BuildBookshelf();
            BuildWindow();
            BuildClock();
            BuildRugAndCoat();
            BuildBox();

            // A statue piece for the Hall lies in a corner here.
            var bowl = Flat(PrimitiveType.Cylinder, new Vector3(3.9f, 0.08f, 4.8f), new Vector3(0.5f, 0.08f, 0.5f), Look.Stone(new Color(0.7f, 0.68f, 0.62f)));
            if (!gm.HasItem("bowl_piece") && !gm.HasFlag("used_bowl")) Pickup(bowl, "bowl_piece", null); else bowl.SetActive(false);

            Shard(Box, new Vector3(-10.4f, 0.3f, 5.4f));

            g1 = MakeGate(new Vector3(5, 0, 0), 2, false, Look.Wood(new Color(0.5f, 0.33f, 0.2f)), "AtticDoor");
            g1.Open(true); // every room is open now; the bronze key opens a chest in the crypt
            BladeStand(new Vector3(3.4f, 0, 2.6f));
        }

        void Lamp(Vector3 pos)
        {
            NoColliders(Flat(PrimitiveType.Cylinder, pos + Vector3.up * 0.25f, new Vector3(0.02f, 0.25f, 0.02f), woodDark));
            NoColliders(Flat(PrimitiveType.Sphere, pos, Vector3.one * 0.22f, Build.Glow(new Color(1f, 0.75f, 0.4f), 2f)));
            var l = new GameObject("Lamp").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.position = pos;
            l.type = LightType.Point; l.range = 9; l.intensity = 1.3f; l.color = new Color(1f, 0.78f, 0.5f);
        }

        GameObject Part(Transform parent, PrimitiveType t, Vector3 localPos, Vector3 scale, Material m, string name = null, Vector3 euler = default)
            => Build.Prim(t, parent, localPos, scale, m, euler, name);

        Transform Group(string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(transform, false);
            t.position = pos;
            return t;
        }

        // ---------------- Desk: the letter and the locked drawer ----------------

        void BuildDesk()
        {
            var d = Group("Desk", new Vector3(-8, 0, 5.0f));
            Part(d, PrimitiveType.Cube, new Vector3(0, 0.8f, 0), new Vector3(2.0f, 0.08f, 0.9f), woodMat, "DeskTop");
            foreach (var o in new[] { new Vector2(-0.92f, -0.38f), new Vector2(0.92f, -0.38f), new Vector2(-0.92f, 0.38f), new Vector2(0.92f, 0.38f) })
                Part(d, PrimitiveType.Cube, new Vector3(o.x, 0.4f, o.y), new Vector3(0.08f, 0.8f, 0.08f), woodMat);
            Part(d, PrimitiveType.Cube, new Vector3(0, 0.66f, 0.05f), new Vector3(1.0f, 0.2f, 0.8f), woodDark, "DeskBody");

            // drawer: slides toward the player when opened
            drawer = new GameObject("DrawerGroup").transform;
            drawer.SetParent(d, false);
            drawer.localPosition = new Vector3(0, 0.6f, -0.02f);
            Part(drawer, PrimitiveType.Cube, new Vector3(0, 0.06f, -0.38f), new Vector3(0.9f, 0.17f, 0.04f), woodMat, "Drawer");
            Part(drawer, PrimitiveType.Sphere, new Vector3(0, 0.06f, -0.42f), Vector3.one * 0.05f, brass, "Drawer");
            Part(drawer, PrimitiveType.Cube, new Vector3(0, 0.0f, 0), new Vector3(0.86f, 0.02f, 0.74f), woodDark);
            discInDrawer = SunDiscModel(drawer, new Vector3(-0.18f, 0.03f, -0.12f), "SunDisc");
            diaryObj = Part(drawer, PrimitiveType.Cube, new Vector3(0.2f, 0.03f, -0.1f), new Vector3(0.22f, 0.03f, 0.3f), Look.Wood(new Color(0.55f, 0.2f, 0.15f)), "Diary");
            if (gm.HasItem("sun_disc") || gm.HasFlag("disc_placed") || Solved(Box)) discInDrawer.SetActive(false);
            if (gm.HasFlag("drawer_open")) drawer.localPosition += new Vector3(0, 0, -0.45f);

            // the letter, a candle
            var letter = Part(d, PrimitiveType.Cube, new Vector3(-0.45f, 0.85f, 0.05f), new Vector3(0.42f, 0.02f, 0.3f), Look.Parchment(Color.white), "Letter");
            var hidden = Build.Text("The clock stopped\nat ten past four.", d, new Vector3(-0.45f, 0.865f, 0.05f), 0.006f, new Color(0.2f, 0.6f, 1f), new Vector3(90, 0, 0));
            LensOnly(hidden.gameObject);
            Part(d, PrimitiveType.Cylinder, new Vector3(0.6f, 0.92f, 0.15f), new Vector3(0.07f, 0.1f, 0.07f), Build.Mat(new Color(0.95f, 0.92f, 0.8f)));
            NoColliders(Part(d, PrimitiveType.Sphere, new Vector3(0.6f, 1.05f, 0.15f), new Vector3(0.04f, 0.07f, 0.04f), Build.Glow(new Color(1f, 0.6f, 0.2f), 3f)));
            Use(letter, "Look closer: Desk", OpenDesk, 1.9f, 0.5f);
        }

        void OpenDesk()
        {
            OpenInspect(new Inspect
            {
                title = "Desk",
                eyes = new[] { new Vector3(-8, 1.65f, 3.75f) },
                looks = new[] { new Vector3(-8, 0.72f, 4.85f) },
                tap = part =>
                {
                    switch (part)
                    {
                        case "Letter":
                            if (lensOn) { gm.SetFlag("lens_letter"); ShowNote("The Letter", "Through the lens, a line of hidden ink appears under the words:\n\n\"The clock stopped at ten past four.\""); }
                            else ShowNote("The Letter", "\"Every answer creates another question.\"\n\nBelow the words: a circle drawn from four overlapping shapes. The sign of the Chain.\n\nThe paper looks thicker than it should, as if something is written that you can't see.");
                            break;
                        case "Drawer":
                            if (gm.HasFlag("drawer_open")) break;
                            if (gm.HasItem("brass_key"))
                            {
                                gm.TakeItem("brass_key"); gm.SetFlag("drawer_open");
                                drawer.localPosition += new Vector3(0, 0, -0.45f);
                                Sfx.Play(Sfx.Turn);
                                gm.Toast("The brass key turns. The drawer slides open.");
                            }
                            else gm.Toast("The drawer is locked. It has a small brass keyhole.");
                            break;
                        case "SunDisc":
                            Take("sun_disc", "You take the SUN DISC. One of its rays is longer than the others.");
                            discInDrawer.SetActive(false);
                            break;
                        case "Diary":
                            ShowNote("Diary Page", "\"The box remembers the sun.\n\nStart where the sun points. Go the way a clock's hands go. Count what each side holds, and skip the side that holds nothing.\"");
                            break;
                    }
                }
            });
        }

        // A flat sun disc with one long ray: the ray shows where to start.
        GameObject SunDiscModel(Transform parent, Vector3 localPos, string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;
            var gold = Build.Glow(Build.Gold, 0.8f);
            var disc = Build.Prim(PrimitiveType.Cylinder, root.transform, Vector3.zero, new Vector3(0.2f, 0.01f, 0.2f), gold, name: name);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 45f;
                float len = i == 0 ? 0.16f : 0.07f;
                NoColliders(Build.Prim(PrimitiveType.Cube, root.transform, Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 0.1f + len / 2), new Vector3(0.02f, 0.01f, len), gold, new Vector3(0, a, 0)));
            }
            return root;
        }

        // ---------------- Bookshelf: four coloured books, a vase, a hidden compartment ----------------

        void BuildBookshelf()
        {
            var s = Group("Bookshelf", new Vector3(-3, 0, 5.55f));
            Part(s, PrimitiveType.Cube, new Vector3(0, 1.25f, 0.27f), new Vector3(3.0f, 2.5f, 0.05f), woodDark);
            Part(s, PrimitiveType.Cube, new Vector3(-1.5f, 1.25f, 0), new Vector3(0.06f, 2.5f, 0.55f), woodMat);
            Part(s, PrimitiveType.Cube, new Vector3(1.5f, 1.25f, 0), new Vector3(0.06f, 2.5f, 0.55f), woodMat);
            foreach (var y in new[] { 0.05f, 0.55f, 1.1f, 1.7f, 2.3f })
                Part(s, PrimitiveType.Cube, new Vector3(0, y, 0), new Vector3(3.0f, 0.05f, 0.55f), woodMat);

            // books: a row on the middle shelf; four have coloured spines
            var colours = new Dictionary<int, KeyValuePair<string, Color>>
            {
                { 2, new KeyValuePair<string, Color>("Book_Red", new Color(0.75f, 0.12f, 0.1f)) },
                { 6, new KeyValuePair<string, Color>("Book_Green", new Color(0.1f, 0.55f, 0.2f)) },
                { 10, new KeyValuePair<string, Color>("Book_Blue", new Color(0.12f, 0.25f, 0.75f)) },
                { 15, new KeyValuePair<string, Color>("Book_Yellow", new Color(0.85f, 0.7f, 0.15f)) },
            };
            for (int i = 0; i < 19; i++)
            {
                float x = -1.35f + i * 0.15f;
                float h = 0.3f + (i * 37 % 7) * 0.02f;
                if (colours.TryGetValue(i, out var c))
                {
                    var b = Part(s, PrimitiveType.Cube, new Vector3(x, 1.125f + h / 2, -0.02f), new Vector3(0.12f, h, 0.32f), Build.Glow(c.Value, 0.25f), c.Key);
                    books[c.Key] = b.transform;
                }
                else Part(s, PrimitiveType.Cube, new Vector3(x, 1.125f + h / 2, 0.02f), new Vector3(0.12f, h, 0.3f), Build.Mat(new Color(0.3f + (i % 3) * 0.06f, 0.2f, 0.12f)));
            }
            // a few books on the top shelf, and the vase
            for (int i = 0; i < 6; i++) Part(s, PrimitiveType.Cube, new Vector3(-1.3f + i * 0.15f, 1.72f + 0.16f, 0.02f), new Vector3(0.12f, 0.32f, 0.3f), Build.Mat(new Color(0.28f, 0.18f, 0.12f)));
            Part(s, PrimitiveType.Cylinder, new Vector3(0.9f, 1.72f + 0.2f, 0), new Vector3(0.22f, 0.2f, 0.22f), Build.Mat(new Color(0.3f, 0.45f, 0.55f), 0.6f), "Vase");

            // hidden compartment behind a panel on the bottom shelf
            lensObj = Part(s, PrimitiveType.Cylinder, new Vector3(0, 0.12f, 0), new Vector3(0.18f, 0.02f, 0.18f), Build.Glow(new Color(0.5f, 0.8f, 1f), 0.6f), "Lens");
            compartment = Part(s, PrimitiveType.Cube, new Vector3(0, 0.3f, -0.26f), new Vector3(2.9f, 0.48f, 0.04f), woodMat, "Panel").transform;

            bool booksDone = gm.HasItem("lens") || gm.HasFlag("books");
            if (booksDone) { compartment.gameObject.SetActive(false); foreach (var b in BookOrder) books[b].localPosition += new Vector3(0, 0, -0.12f); }
            if (gm.HasItem("lens")) lensObj.SetActive(false);

            Spot(new Vector3(-3, 0, 4.7f), "Look closer: Bookshelf", OpenShelf, 1.8f, 2.7f);
        }

        void OpenShelf()
        {
            OpenInspect(new Inspect
            {
                title = "Bookshelf",
                eyes = new[] { new Vector3(-3, 1.45f, 3.85f), new Vector3(-3, 0.9f, 4.1f) },
                looks = new[] { new Vector3(-3, 1.45f, 5.5f), new Vector3(-3, 0.25f, 5.5f) },
                tap = part =>
                {
                    if (part.StartsWith("Book_")) { PullBook(part); return; }
                    switch (part)
                    {
                        case "Vase":
                            if (gm.HasFlag("gear_vase")) { gm.Toast("The vase is empty."); break; }
                            gm.SetFlag("gear_vase");
                            Take("gear_1", "You tip the vase. A BRASS GEAR falls out.");
                            break;
                        case "Panel": gm.Toast("A wooden panel. It doesn't open by hand. Something on the shelf must work it."); break;
                        case "Lens":
                            Take("lens", "You take a LENS of blue glass. Try looking at things through it.");
                            lensObj.SetActive(false);
                            break;
                    }
                }
            });
        }

        void PullBook(string name)
        {
            if (gm.HasFlag("books")) { gm.Toast("The books won't move any more."); return; }
            if (pulled.Contains(name)) return;
            pulled.Add(name);
            books[name].localPosition += new Vector3(0, 0, -0.12f);
            Sfx.Play(Sfx.Turn, 0.7f);
            for (int i = 0; i < pulled.Count; i++)
                if (pulled[i] != BookOrder[i])
                {
                    if (pulled.Count < 4) return; // wait until all four are out
                    foreach (var b in pulled) books[b].localPosition += new Vector3(0, 0, 0.12f);
                    pulled.Clear();
                    Wrong(Box, "Click. The books slide back into place.");
                    return;
                }
            if (pulled.Count == 4)
            {
                gm.SetFlag("books");
                compartment.gameObject.SetActive(false);
                Sfx.Play(Sfx.Solve, 0.7f);
                gm.Toast("A panel drops open at the bottom of the shelf!");
                SetView(1);
            }
        }


        // ---------------- Stained-glass window: the order of the colours ----------------

        void BuildWindow()
        {
            var w = Group("Window", new Vector3(2.5f, 0, 5.85f));
            Part(w, PrimitiveType.Cube, new Vector3(0, 2.0f, 0), new Vector3(2.3f, 1.3f, 0.06f), woodDark);
            Color[] panes = { new Color(0.15f, 0.3f, 1f), new Color(1f, 0.8f, 0.2f), new Color(1f, 0.15f, 0.1f), new Color(0.15f, 0.85f, 0.3f) };
            for (int i = 0; i < 4; i++)
                NoColliders(Part(w, PrimitiveType.Cube, new Vector3(-0.78f + i * 0.52f, 2.0f, -0.04f), new Vector3(0.44f, 1.1f, 0.02f), Build.Glow(panes[i], 1.4f)));
            var l = new GameObject("WindowLight").AddComponent<Light>();
            l.transform.SetParent(w, false);
            l.transform.localPosition = new Vector3(0, 2.0f, -0.8f);
            l.type = LightType.Point; l.range = 5; l.intensity = 0.8f; l.color = new Color(0.8f, 0.7f, 1f);
            Spot(new Vector3(2.5f, 0, 4.8f), "Look at the window", () => ShowNote("Stained Glass", "Four panes of coloured glass, from left to right:\n\nblue,  yellow,  red,  green."), 1.6f, 2.8f);
        }

        // ---------------- The clock: three gears, then the time from the letter ----------------

        void BuildClock()
        {
            var c = Group("Clock", new Vector3(-10.55f, 0, -1.5f));
            Part(c, PrimitiveType.Cube, new Vector3(0, 1.1f, 0), new Vector3(0.45f, 2.2f, 0.7f), woodDark, "ClockBody");
            Part(c, PrimitiveType.Cube, new Vector3(0, 2.28f, 0), new Vector3(0.5f, 0.16f, 0.78f), woodMat);
            Part(c, PrimitiveType.Cylinder, new Vector3(0.24f, 1.75f, 0), new Vector3(0.52f, 0.02f, 0.52f), Build.Mat(new Color(0.92f, 0.88f, 0.78f)), "Face", new Vector3(0, 0, 90));
            string[] nums = { "12", "3", "6", "9" };
            for (int i = 0; i < 4; i++)
            {
                var off = Quaternion.Euler(i * 90, 0, 0) * new Vector3(0, 0.19f, 0);
                Build.Text(nums[i], c, new Vector3(0.26f, 1.75f, 0) + off, 0.006f, new Color(0.15f, 0.1f, 0.05f), new Vector3(0, -90, 0));
            }
            hourHand = Hand(c, 0.12f, 0.025f, "HourHand");
            minuteHand = Hand(c, 0.19f, 0.015f, "MinuteHand");
            // two knobs to turn the hands
            Part(c, PrimitiveType.Sphere, new Vector3(0.25f, 1.38f, -0.15f), Vector3.one * 0.09f, brass, "HourKnob");
            Part(c, PrimitiveType.Sphere, new Vector3(0.25f, 1.38f, 0.15f), Vector3.one * 0.09f, brass, "MinuteKnob");
            Build.Text("H", c, new Vector3(0.26f, 1.27f, -0.15f), 0.006f, Build.Gold, new Vector3(0, -90, 0));
            Build.Text("M", c, new Vector3(0.26f, 1.27f, 0.15f), 0.006f, Build.Gold, new Vector3(0, -90, 0));

            // gear plate with three empty sockets
            Part(c, PrimitiveType.Cube, new Vector3(0.235f, 1.1f, 0), new Vector3(0.02f, 0.2f, 0.55f), Build.Mat(new Color(0.3f, 0.25f, 0.2f)), "GearPlate");
            for (int i = 0; i < 3; i++)
            {
                var g = Part(c, PrimitiveType.Cylinder, new Vector3(0.25f, 1.1f, -0.17f + i * 0.17f), new Vector3(0.13f, 0.015f, 0.13f), brass, "GearPlate", new Vector3(0, 0, 90));
                g.SetActive(gm.HasFlag("gears_in"));
                clockGears.Add(g);
            }

            // lower case door and the key behind it
            NoColliders(Part(c, PrimitiveType.Cube, new Vector3(0.226f, 0.55f, 0), new Vector3(0.005f, 0.76f, 0.5f), Build.Mat(new Color(0.08f, 0.06f, 0.05f))));
            brassKeyObj = Part(c, PrimitiveType.Cube, new Vector3(0.235f, 0.5f, 0), new Vector3(0.02f, 0.05f, 0.22f), Build.Glow(Build.Gold, 1.2f), "BrassKey");
            caseDoor = Part(c, PrimitiveType.Cube, new Vector3(0.24f, 0.55f, 0), new Vector3(0.03f, 0.8f, 0.55f), woodMat, "CaseDoor").transform;
            if (gm.HasFlag("clock_open")) { caseDoor.gameObject.SetActive(false); hour = 4; minute = 10; }
            if (gm.HasItem("brass_key") || gm.HasFlag("drawer_open")) brassKeyObj.SetActive(false);
            ShowHands();

            Spot(new Vector3(-9.7f, 0, -1.5f), "Look closer: Clock", OpenClock, 1.7f, 2.6f);
        }

        Transform Hand(Transform clock, float length, float width, string name)
        {
            var pivot = new GameObject(name + "Pivot").transform;
            pivot.SetParent(clock, false);
            pivot.localPosition = new Vector3(0.265f, 1.75f, 0);
            Build.Prim(PrimitiveType.Cube, pivot, new Vector3(0, length / 2, 0), new Vector3(0.01f, length, width), Build.Mat(new Color(0.1f, 0.08f, 0.06f)), name: name);
            return pivot;
        }

        void ShowHands()
        {
            hourHand.localEulerAngles = new Vector3((hour % 12) * 30 + minute * 0.5f, 0, 0);
            minuteHand.localEulerAngles = new Vector3(minute * 6, 0, 0);
        }

        void OpenClock()
        {
            OpenInspect(new Inspect
            {
                title = "Clock",
                eyes = new[] { new Vector3(-9.45f, 1.55f, -1.5f), new Vector3(-9.5f, 0.85f, -1.5f) },
                looks = new[] { new Vector3(-10.35f, 1.5f, -1.5f), new Vector3(-10.4f, 0.6f, -1.5f) },
                tap = part =>
                {
                    switch (part)
                    {
                        case "HourKnob": case "HourHand": TurnClock(1, 0); break;
                        case "MinuteKnob": case "MinuteHand": TurnClock(0, 5); break;
                        case "Face": gm.Toast("The clock has stopped. Two knobs below the face turn the hands."); break;
                        case "GearPlate": FitGears(); break;
                        case "CaseDoor": gm.Toast(gm.HasFlag("gears_in") ? "The case door is locked. The clock must show the right time." : "The case door is locked. The clock isn't working."); break;
                        case "BrassKey":
                            Take("brass_key", "You take a small BRASS KEY.");
                            brassKeyObj.SetActive(false);
                            break;
                    }
                }
            });
        }

        void FitGears()
        {
            if (gm.HasFlag("gears_in")) { gm.Toast("The gears turn smoothly."); return; }
            int have = 0;
            for (int i = 1; i <= 3; i++) if (gm.HasItem("gear_" + i)) have++;
            if (have < 3) { gm.Toast(Loc.T("Three gear sockets are empty. Gears you have:") + " " + have + " / 3"); return; }
            for (int i = 1; i <= 3; i++) gm.TakeItem("gear_" + i);
            gm.SetFlag("gears_in");
            foreach (var g in clockGears) g.SetActive(true);
            Sfx.Play(Sfx.Turn);
            gm.Toast("The gears click into place. The clock ticks again.");
        }

        void TurnClock(int dh, int dm)
        {
            if (gm.HasFlag("clock_open")) { gm.Toast("The clock stays at ten past four."); return; }
            minute += dm;
            if (minute >= 60) minute = 0;
            hour = hour % 12 + dh;
            if (hour == 0) hour = 12;
            ShowHands();
            Sfx.Play(Sfx.Click, 0.5f);
            if (!gm.HasFlag("gears_in")) { gm.Toast("The hands spin loosely. The clock is missing its gears."); return; }
            if (hour == 4 && minute == 10)
            {
                gm.SetFlag("clock_open");
                caseDoor.gameObject.SetActive(false);
                Sfx.Play(Sfx.Solve, 0.7f);
                gm.Toast("The clock chimes. The case door swings open!");
                SetView(1);
            }
        }

        // ---------------- The rug and the coat: two more gears ----------------

        void BuildRugAndCoat()
        {
            Cube(new Vector3(0.8f, 0.01f, -1.8f), new Vector3(3.2f, 0.02f, 2.2f), Build.Mat(new Color(0.45f, 0.1f, 0.1f)), "Rug");
            rugFlap = Cube(new Vector3(2.1f, 0.025f, -2.6f), new Vector3(0.6f, 0.02f, 0.6f), Build.Mat(new Color(0.55f, 0.15f, 0.12f)), "RugCorner");
            if (gm.HasFlag("gear_rug")) rugFlap.transform.position += new Vector3(0, 0.25f, 0);
            Spot(new Vector3(2.1f, 0, -2.6f), "Lift the rug corner", () =>
            {
                if (gm.HasFlag("gear_rug")) { gm.Toast("Only dust under the rug now."); return; }
                gm.SetFlag("gear_rug");
                rugFlap.transform.position += new Vector3(0, 0.25f, 0);
                Take("gear_2", "Under the rug: a BRASS GEAR.");
            }, 1.2f, 0.5f);

            var stand = Group("CoatStand", new Vector3(4.2f, 0, -5.2f));
            Part(stand, PrimitiveType.Cylinder, new Vector3(0, 0.95f, 0), new Vector3(0.06f, 0.95f, 0.06f), woodDark);
            Part(stand, PrimitiveType.Cylinder, new Vector3(0, 0.03f, 0), new Vector3(0.5f, 0.03f, 0.5f), woodDark);
            Part(stand, PrimitiveType.Capsule, new Vector3(0, 1.3f, -0.12f), new Vector3(0.5f, 0.55f, 0.25f), Build.Mat(new Color(0.25f, 0.28f, 0.2f)), "Coat");
            Spot(new Vector3(4.0f, 0, -4.6f), "Search the coat", () =>
            {
                if (gm.HasFlag("gear_coat")) { gm.Toast("Nothing else in the pockets."); return; }
                gm.SetFlag("gear_coat");
                Take("gear_3", "In the coat pocket: a BRASS GEAR.");
            }, 1.2f, 1.8f);
        }

        // ---------------- The old box: the sun disc, the dots, the lock ----------------

        void BuildBox()
        {
            var b = Group("OldBox", BoxPos);
            var dark = Build.Glow(new Color(1f, 0.75f, 0.3f), 1.5f);
            // hollow box: a floor and four walls, so what's inside shows when the lid opens
            Part(b, PrimitiveType.Cube, new Vector3(0, 0.03f, 0), new Vector3(1.1f, 0.06f, 0.8f), woodDark, "Box");
            Part(b, PrimitiveType.Cube, new Vector3(0, 0.35f, 0.38f), new Vector3(1.1f, 0.7f, 0.04f), woodMat, "Box");
            Part(b, PrimitiveType.Cube, new Vector3(0, 0.35f, -0.38f), new Vector3(1.1f, 0.7f, 0.04f), woodMat, "Box");
            Part(b, PrimitiveType.Cube, new Vector3(0.53f, 0.35f, 0), new Vector3(0.04f, 0.7f, 0.8f), woodMat, "Box");
            Part(b, PrimitiveType.Cube, new Vector3(-0.53f, 0.35f, 0), new Vector3(0.04f, 0.7f, 0.8f), woodMat, "Box");
            // dots: north 1, east 4, south 2, west none. They glow only once the sun disc is set.
            AddDots(b, 1, new Vector3(0, 0.4f, 0.41f), Vector3.right, dark);
            AddDots(b, 4, new Vector3(0.56f, 0.4f, 0), Vector3.forward, dark);
            AddDots(b, 2, new Vector3(0, 0.4f, -0.41f), Vector3.right, dark);
            foreach (var d in boxDots) d.SetActive(gm.HasFlag("disc_placed") || Solved(Box));

            boxLid = new GameObject("LidPivot").transform;
            boxLid.SetParent(b, false);
            boxLid.localPosition = new Vector3(0, 0.7f, 0.4f);
            Part(boxLid, PrimitiveType.Cube, new Vector3(0, 0.06f, -0.42f), new Vector3(1.14f, 0.12f, 0.86f), woodMat, "Lid");
            Part(boxLid, PrimitiveType.Cylinder, new Vector3(0, 0.125f, -0.42f), new Vector3(0.24f, 0.005f, 0.24f), Build.Mat(new Color(0.12f, 0.09f, 0.07f)), "DiscSlot");
            sunDiscOnLid = SunDiscModel(boxLid, new Vector3(0, 0.13f, -0.42f), "DiscSlot");
            sunDiscOnLid.SetActive(gm.HasFlag("disc_placed") || Solved(Box));
            Part(b, PrimitiveType.Cube, new Vector3(0, 0.5f, -0.43f), new Vector3(0.22f, 0.16f, 0.05f), Build.Mat(Build.Gold, 0.6f), "Padlock");

            // inside: part of the Chain Stone and the bronze key
            NoColliders(Part(b, PrimitiveType.Cube, new Vector3(0, 0.25f, 0), new Vector3(0.96f, 0.4f, 0.66f), Build.Mat(new Color(0.35f, 0.08f, 0.12f)))); // velvet cushion
            gemObj = Gems.Make(Gems.Water, b, new Vector3(-0.18f, 0.6f, 0), 0.18f, false);
            gemObj.name = "Gem";
            foreach (var r in gemObj.GetComponentsInChildren<Renderer>()) r.material = Build.Glow(new Color(0.9f, 0.3f, 1f), 1.8f);
            foreach (var l in gemObj.GetComponentsInChildren<Light>()) l.color = new Color(0.9f, 0.3f, 1f);
            var gemBody = gemObj.transform.Find("GemBody").gameObject;
            gemBody.AddComponent<BoxCollider>();
            gemBody.name = "Gem";
            bronzeKeyObj = Part(b, PrimitiveType.Cube, new Vector3(0.25f, 0.47f, 0), new Vector3(0.25f, 0.03f, 0.05f), Build.Glow(new Color(0.75f, 0.5f, 0.25f), 0.5f), "BronzeKey");
            gemObj.SetActive(Solved(Box) && !gm.HasItem("chain_gem_1") && !gm.HasFlag("gem1_taken"));
            bronzeKeyObj.SetActive(Solved(Box) && !gm.HasItem("bronze_key") && !gm.HasFlag("g1") && !Solved(Shadow));
            if (Solved(Box)) boxLid.localEulerAngles = new Vector3(-105, 0, 0);

            Spot(BoxPos + new Vector3(0, 0, -0.95f), "Look closer: Old Box", OpenBoxView, 1.5f, 1.2f);
        }

        void AddDots(Transform box, int n, Vector3 center, Vector3 along, Material m)
        {
            for (int i = 0; i < n; i++)
            {
                var p = center + along * ((i - (n - 1) / 2f) * 0.18f);
                var d = Build.Prim(PrimitiveType.Sphere, box, p, Vector3.one * 0.08f, m);
                NoColliders(d);
                boxDots.Add(d);
            }
        }

        void OpenBoxView()
        {
            var c = BoxPos + new Vector3(0, 0.45f, 0);
            OpenInspect(new Inspect
            {
                title = "Old Box",
                eyes = new[] { c + new Vector3(0, 0.85f, -1.5f), c + new Vector3(1.6f, 0.85f, 0), c + new Vector3(0, 0.85f, 1.5f), c + new Vector3(-1.6f, 0.85f, 0) },
                looks = new[] { c, c, c, c },
                tap = part =>
                {
                    switch (part)
                    {
                        case "DiscSlot":
                        case "Lid":
                            if (gm.HasFlag("disc_placed") || Solved(Box)) { gm.Toast("The sun's long ray points to the side under it."); break; }
                            if (!gm.HasItem("sun_disc")) { gm.Toast("A round hollow in the lid. Something round would fit here."); break; }
                            gm.TakeItem("sun_disc"); gm.SetFlag("disc_placed");
                            sunDiscOnLid.SetActive(true);
                            foreach (var d in boxDots) d.SetActive(true);
                            Sfx.Play(Sfx.Solve, 0.7f);
                            gm.Toast("The sun disc clicks into the lid. Dots begin to glow on the sides of the box.", 4f);
                            break;
                        case "Box":
                            gm.Toast(gm.HasFlag("disc_placed") ? "Turn around the box with the arrows to see every side." : "Old wood, worn smooth. There's a round hollow in the lid.");
                            break;
                        case "Padlock":
                            if (Solved(Box)) { gm.Toast("The box is already open."); break; }
                            AskCode("Box Lock", 3, code =>
                            {
                                if (code != "142") { Wrong(Box, "The lock doesn't move."); return false; }
                                boxLid.localEulerAngles = new Vector3(-105, 0, 0);
                                gemObj.SetActive(true);
                                bronzeKeyObj.SetActive(true);
                                gm.SolvePuzzle(Box);
                                gm.Toast("The lid springs open! Something glows inside.", 4f);
                                return true;
                            });
                            break;
                        case "Gem":
                            gm.SetFlag("gem1_taken");
                            Take("chain_gem_1", "You found PART 1 of the CHAIN STONE!");
                            gemObj.SetActive(false);
                            break;
                        case "BronzeKey":
                            Take("bronze_key", "You take the BRONZE KEY. It must open the attic door.");
                            bronzeKeyObj.SetActive(false);
                            break;
                    }
                }
            });
        }

        // ---------------- Hints for the step the player is on ----------------

        protected override PuzzleDef StepHints()
        {
            // The rooms are open in any order: help with the room the player is in.
            switch (AreaStage)
            {
                case Shadow: if (!Solved(Shadow)) return HallHints(); break;
                case Door: if (!Solved(Door)) return SymbolHints(); break;
                case Seq: if (!Solved(Seq)) return PillarHints(); break;
                case MapId: if (!Solved(MapId)) return gm.Def(MapId); break;
                case Master: if (!Solved(Master)) return AltarHints() ?? gm.Def(Master); break;
            }
            if (Solved(Box)) return HallHints();
            string step; string[] h;
            int gears = 0;
            for (int i = 1; i <= 3; i++) if (gm.HasItem("gear_" + i)) gears++;
            if (!gm.HasFlag("gears_in") && gears < 3)
            {
                step = "gears";
                h = new[] { "The old clock has no gears. Three brass gears are hidden around the attic.",
                            "Look on a shelf, under something on the floor, and in something you could wear.",
                            "Tip the vase on the bookshelf, lift the rug corner, and search the coat." };
            }
            else if (!gm.HasItem("lens") && !gm.HasFlag("books"))
            {
                step = "books";
                h = new[] { "Four books on the shelf have coloured spines. Something else in the attic has the same colours.",
                            "The stained-glass window shows the order, from left to right.",
                            "Pull the books in this order: blue, yellow, red, green." };
            }
            else if (!gm.HasItem("lens"))
            {
                step = "lens";
                h = new[] { "The bookshelf opened something.", "Look at the bottom of the bookshelf.", "Take the lens from the open compartment." };
            }
            else if (!gm.HasFlag("lens_letter") && !gm.HasFlag("clock_open"))
            {
                step = "letter";
                h = new[] { "A lens can show ink the eye can't see. Look again at something you've read.",
                            "Zoom in on the letter on the desk and turn the lens on.",
                            "The hidden line says: the clock stopped at ten past four." };
            }
            else if (!gm.HasFlag("clock_open"))
            {
                step = "clock";
                h = new[] { "Put the three gears into the clock, then set the time from the letter.",
                            "Tap the gear plate to fit the gears. The H knob turns the hours, the M knob the minutes.",
                            "Set the clock to 4:10." };
            }
            else if (!gm.HasFlag("drawer_open"))
            {
                step = "drawer";
                h = new[] { "The clock gave you a small key. What in the attic is small and locked?",
                            "Look at the desk.",
                            "Open the desk drawer with the brass key, then take what's inside." };
            }
            else
            {
                step = "box";
                h = new[] { "The sun disc fits something round. Read the diary page in the drawer.",
                            "Set the disc into the box lid. Then walk around the box: start where the long ray points and go clockwise.",
                            "North 1, east 4, south 2, west nothing: the code is 142." };
            }
            for (int i = 0; i < h.Length; i++) h[i] = Loc.T(h[i]);
            var stage = gm.Def(Box);
            return new PuzzleDef { id = Box + "." + step, title = stage.title, hints = h, hintCosts = new[] { 0, 10, 20 } };
        }
    }
}
