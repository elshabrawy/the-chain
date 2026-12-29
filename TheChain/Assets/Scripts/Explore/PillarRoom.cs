using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // The Pillar Chamber: one big room, several linked puzzles.
    //   1. A chalk-marked loose brick in the east wall: the tablet "13" and a bell CLAPPER.
    //   2. Fit the clapper into the silent bell, then ring the bells as the painted scroll shows
    //      (big, small, middle). The stone keeper opens his hand: the tablet "25".
    //   3. Turn the four mosaic tiles until the sun on the floor is whole. The centre sinks: the tablet "49".
    //   4. Set the three tablets into the pillars in order (Sun, 13, 25, 49, ?). The last pillar lights.
    //   5. The floor dial wakes: 97 (double it and take one). The chest opens: the silver key and part 4 of the Chain Stone.
    public partial class TempleLevel
    {
        static readonly int[] TabletNums = { 13, 25, 49 };
        readonly string[] pillarSlot = new string[3];
        readonly GameObject[] slotTablet = new GameObject[3];
        GameObject brick, brickTablet, brickClapper, bigClapper, keeperFist, keeperTablet, mosaicCentre, mosaicTablet, gem4, lastPillarGlow;
        readonly Transform[] bells = new Transform[3];
        readonly Transform[] mosaic = new Transform[4];
        readonly int[] mosaicRot = { 1, 2, 3, 1 };
        readonly List<int> bellSeq = new List<int>();
        static readonly int[] BellOrder = { 1, 2, 0 }; // bells hang middle, big, small: ring big, small, middle
        static readonly float[] BellSize = { 0.38f, 0.52f, 0.28f };

        bool PFlag(string f) => gm.HasFlag(f) || Solved(Seq);
        static string Tablet(int n) => "tablet_" + n;

        void BuildPillarChamber()
        {
            // Shell: 10 x 14. West to the map chamber, two doors east to the bone gallery.
            Cube(new Vector3(24, -0.1f, 13), new Vector3(10, 0.2f, 14), floorMat, "Floor");
            WallX(6, 19, 29, H);
            WallX(20, 19, 29, H);
            WallZ(19, 6, 20, H, new Gap(7.6f, 1.8f));
            WallZ(29, 6, 20, H, new Gap(12.8f, 2), new Gap(18, 1.8f));
            AddArea(Seq, new Rect(19, 6, 10, 14));
            Look.Torch(transform, new Vector3(19.6f, 2.3f, 19.75f));
            Look.Torch(transform, new Vector3(28.4f, 2.3f, 19.75f));
            Lamp(new Vector3(24, 2.6f, 12));

            BuildPillars();
            BuildLooseBrick();
            BuildBells();
            BuildMosaic();
            BuildDialAndChest();

            Shard(Seq, new Vector3(28.4f, 0.3f, 6.6f));
        }

        // ---------------- The five pillars ----------------

        void BuildPillars()
        {
            Words("\"Every answer creates another question.\"", new Vector3(24, 2.75f, 19.8f), 0.022f, new Color(0.85f, 0.72f, 0.5f));
            var slotMat = Build.Mat(new Color(0.15f, 0.13f, 0.12f));
            for (int i = 0; i < 5; i++)
            {
                float x = 20.5f + i * 1.75f;
                Flat(PrimitiveType.Cylinder, new Vector3(x, 1.2f, 19.0f), new Vector3(0.7f, 1.2f, 0.7f), wallMat);
                if (i == 0) Build.Sun(transform, new Vector3(x, 1.9f, 18.6f), 0.55f, goldGlow, false);
                else if (i == 4)
                {
                    Words("?", new Vector3(x, 1.9f, 18.62f), 0.05f, Build.Gold);
                    lastPillarGlow = Flat(PrimitiveType.Sphere, new Vector3(x, 2.55f, 18.9f), Vector3.one * 0.3f, Build.Glow(Build.Gold, 3f));
                    NoColliders(lastPillarGlow);
                    lastPillarGlow.SetActive(PFlag("pillars_lit"));
                }
                else
                {
                    int k = i - 1;
                    Cube(new Vector3(x, 1.9f, 18.64f), new Vector3(0.42f, 0.3f, 0.04f), slotMat, "Slot" + k);
                    if (Solved(Seq)) pillarSlot[k] = Tablet(TabletNums[k]);
                    else foreach (var n in TabletNums) if (gm.HasFlag("slot" + k + "_" + n)) pillarSlot[k] = Tablet(n);
                    ShowSlot(k);
                }
            }
            Spot(new Vector3(24, 0, 17.6f), "Look closer: Pillars", () => OpenInspect(new Inspect
            {
                title = "Pillars",
                eyes = new[] { new Vector3(24, 1.8f, 16.6f) },
                looks = new[] { new Vector3(24, 1.8f, 18.6f) },
                tap = TapPillar,
            }), 1.4f, 2.6f);
        }

        void ShowSlot(int k)
        {
            if (slotTablet[k] != null) Destroy(slotTablet[k]);
            slotTablet[k] = null;
            if (pillarSlot[k] == null) return;
            float x = 20.5f + (k + 1) * 1.75f;
            slotTablet[k] = TabletModel(int.Parse(pillarSlot[k].Substring(7)), new Vector3(x, 1.9f, 18.6f), "Slot" + k);
        }

        GameObject TabletModel(int n, Vector3 pos, string name, Transform parent = null)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent ?? transform, false);
            if (parent != null) root.transform.localPosition = pos; else root.transform.position = pos;
            Build.Prim(PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(0.38f, 0.26f, 0.05f), Look.Stone(new Color(0.75f, 0.7f, 0.6f)), name: name);
            Build.Text(n.ToString(), root.transform, new Vector3(0, 0, -0.03f), 0.02f, Build.Gold);
            return root;
        }

        void TapPillar(string part)
        {
            if (!part.StartsWith("Slot")) return;
            int k = part[4] - '0';
            if (PFlag("pillars_lit")) { gm.Toast("The numbers are set in stone now."); return; }
            if (pillarSlot[k] != null)
            {
                gm.Save.items.Remove("flag:slot" + k + "_" + pillarSlot[k].Substring(7));
                gm.GiveItem(pillarSlot[k]);
                pillarSlot[k] = null;
                ShowSlot(k);
                return;
            }
            var options = new List<string>();
            foreach (var n in TabletNums) options.Add(Tablet(n));
            AskItem("Set which tablet?", options, item =>
            {
                gm.TakeItem(item);
                pillarSlot[k] = item;
                gm.SetFlag("slot" + k + "_" + item.Substring(7));
                ShowSlot(k);
                Sfx.Play(Sfx.Click, 0.6f);
                for (int i = 0; i < 3; i++) if (pillarSlot[i] == null) return;
                for (int i = 0; i < 3; i++)
                    if (pillarSlot[i] != Tablet(TabletNums[i])) { gm.Toast("The pillars stay dark. The numbers don't follow each other. Tap a tablet to take it back."); return; }
                gm.SetFlag("pillars_lit");
                lastPillarGlow.SetActive(true);
                Sfx.Play(Sfx.Solve, 0.7f);
                gm.Toast("The pillars glow one after another. The last one, the \"?\", blazes. The floor dial wakes!", 4f);
            });
        }

        // ---------------- The loose brick ----------------

        void BuildLooseBrick()
        {
            var brickMat = Look.Stone(new Color(0.58f, 0.54f, 0.48f));
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 4; c++)
                {
                    bool loose = r == 1 && c == 2;
                    var b = Cube(new Vector3(28.82f, 0.9f + r * 0.3f, 8.6f + c * 0.5f), new Vector3(0.06f, 0.26f, 0.46f), brickMat, loose ? "LooseBrick" : "Brick");
                    if (loose) brick = b;
                }
            // chalk X on the loose brick
            foreach (var a in new[] { 35f, -35f })
                NoColliders(Flat(PrimitiveType.Cube, new Vector3(28.78f, 1.2f, 9.6f), new Vector3(0.01f, 0.2f, 0.03f), Build.Glow(new Color(0.95f, 0.95f, 0.9f), 0.6f), new Vector3(a, 0, 0)));
            Cube(new Vector3(28.88f, 1.2f, 9.6f), new Vector3(0.04f, 0.24f, 0.44f), Build.Mat(new Color(0.06f, 0.05f, 0.04f)));
            brickTablet = TabletModel(13, new Vector3(28.84f, 1.2f, 9.5f), "Tablet13");
            brickTablet.transform.localEulerAngles = new Vector3(0, 90, 0);
            brickClapper = Flat(PrimitiveType.Sphere, new Vector3(28.84f, 1.15f, 9.78f), Vector3.one * 0.12f, Build.Mat(new Color(0.4f, 0.3f, 0.2f), 0.6f));
            brickClapper.name = "Clapper";
            bool open = PFlag("brick_out");
            brick.SetActive(!open);
            brickTablet.SetActive(open && !gm.HasItem(Tablet(13)) && pillarSlot[0] != Tablet(13) && !HasTabletPlaced(13));
            brickClapper.SetActive(open && !gm.HasItem("clapper") && !PFlag("clapper_fitted"));

            Spot(new Vector3(27.8f, 0, 9.4f), "Look closer: East Wall", () => OpenInspect(new Inspect
            {
                title = "East Wall",
                eyes = new[] { new Vector3(27.4f, 1.3f, 9.35f) },
                looks = new[] { new Vector3(28.8f, 1.2f, 9.35f) },
                tap = part =>
                {
                    switch (part)
                    {
                        case "Brick": gm.Toast("Solid stone."); break;
                        case "LooseBrick":
                            gm.SetFlag("brick_out");
                            brick.SetActive(false); brickTablet.SetActive(true); brickClapper.SetActive(true);
                            Sfx.Play(Sfx.Turn, 0.6f);
                            gm.Toast("The marked brick slides out. Behind it: a stone tablet and a small bronze ball.");
                            break;
                        case "Tablet13": brickTablet.SetActive(false); Take(Tablet(13), "You take a stone tablet carved with 13."); break;
                        case "Clapper": brickClapper.SetActive(false); Take("clapper", "You take a bronze CLAPPER. It looks like it belongs inside a bell."); break;
                    }
                }
            }), 1.3f, 2.0f);
        }

        bool HasTabletPlaced(int n) { for (int i = 0; i < 3; i++) if (pillarSlot[i] == Tablet(n)) return true; return false; }

        // ---------------- The bells, the scroll and the keeper ----------------

        void BuildBells()
        {
            var bronze = Build.Mat(new Color(0.65f, 0.45f, 0.2f), 0.7f);
            Cube(new Vector3(19.5f, 2.3f, 11), new Vector3(0.12f, 0.12f, 2.6f), woodMat);
            for (int i = 0; i < 3; i++)
            {
                float s = BellSize[i];
                var root = new GameObject("BellRoot" + i).transform;
                root.SetParent(transform, false);
                root.position = new Vector3(19.65f, 2.25f, 10.1f + i * 0.9f);
                bells[i] = root;
                NoColliders(Build.Prim(PrimitiveType.Cylinder, root, new Vector3(0, -0.12f, 0), new Vector3(0.02f, 0.12f, 0.02f), bronze));
                Build.Prim(PrimitiveType.Sphere, root, new Vector3(0, -0.3f - s * 0.3f, 0), new Vector3(s, s * 1.1f, s), bronze, name: "Bell" + i);
                if (i != 1) NoColliders(Build.Prim(PrimitiveType.Sphere, root, new Vector3(0, -0.35f - s * 0.85f, 0), Vector3.one * 0.08f, bronze));
            }
            bigClapper = Build.Prim(PrimitiveType.Sphere, bells[1], new Vector3(0, -0.35f - BellSize[1] * 0.85f, 0), Vector3.one * 0.1f, bronze);
            NoColliders(bigClapper);
            bigClapper.SetActive(PFlag("clapper_fitted"));

            // The painted scroll: three bells, big, small, middle, with dots counting the order
            Cube(new Vector3(19.18f, 1.5f, 13.6f), new Vector3(0.03f, 0.9f, 0.8f), Build.Mat(new Color(0.82f, 0.74f, 0.55f)), "Scroll");
            var ink = Build.Mat(new Color(0.25f, 0.15f, 0.1f));
            float[] order = { 0.52f, 0.28f, 0.38f };
            for (int i = 0; i < 3; i++)
            {
                NoColliders(Flat(PrimitiveType.Sphere, new Vector3(19.16f, 1.75f - i * 0.27f, 13.6f), new Vector3(0.02f, order[i] * 0.35f, order[i] * 0.35f), ink));
                for (int d = 0; d <= i; d++)
                    NoColliders(Flat(PrimitiveType.Sphere, new Vector3(19.16f, 1.75f - i * 0.27f, 13.85f + d * 0.05f), Vector3.one * 0.03f, ink));
            }
            Spot(new Vector3(20.6f, 0, 11.6f), "Look closer: Bells", () => OpenInspect(new Inspect
            {
                title = "Bells",
                eyes = new[] { new Vector3(21.3f, 1.8f, 11.6f), new Vector3(20.6f, 1.5f, 13.6f) },
                looks = new[] { new Vector3(19.6f, 1.75f, 11.0f), new Vector3(19.2f, 1.5f, 13.6f) },
                tap = TapBells,
            }), 1.4f, 2.4f);

            // The stone keeper with a closed fist
            var k = Group("Keeper", new Vector3(27.6f, 0, 16.4f));
            var stone = Look.Stone(new Color(0.68f, 0.65f, 0.58f));
            Part(k, PrimitiveType.Cube, new Vector3(0, 0.3f, 0), new Vector3(0.9f, 0.6f, 0.9f), wallMat);
            Part(k, PrimitiveType.Capsule, new Vector3(0, 1.45f, 0), new Vector3(0.6f, 0.85f, 0.45f), stone, "Keeper");
            Part(k, PrimitiveType.Sphere, new Vector3(0, 2.45f, 0), Vector3.one * 0.38f, stone, "Keeper");
            Part(k, PrimitiveType.Cube, new Vector3(-0.35f, 1.35f, -0.25f), new Vector3(0.15f, 0.15f, 0.45f), stone);
            keeperTablet = TabletModel(25, new Vector3(-0.35f, 1.5f, -0.45f), "Tablet25", k);
            keeperTablet.transform.localEulerAngles = new Vector3(-60, 0, 0);
            keeperFist = Part(k, PrimitiveType.Sphere, new Vector3(-0.35f, 1.48f, -0.45f), Vector3.one * 0.24f, stone, "Fist");
            keeperFist.SetActive(!PFlag("bells_done"));
            keeperTablet.SetActive(PFlag("bells_done") && !gm.HasItem(Tablet(25)) && !HasTabletPlaced(25) && !Solved(Seq));
            Spot(new Vector3(26.6f, 0, 15.4f), "Look closer: Keeper", () => OpenInspect(new Inspect
            {
                title = "Keeper",
                eyes = new[] { new Vector3(26.4f, 1.7f, 15.0f) },
                looks = new[] { new Vector3(27.3f, 1.5f, 16.1f) },
                tap = part =>
                {
                    if (part == "Fist") gm.Toast("His stone fist is clenched tight around something. Below him: \"I open when the bells sing.\"");
                    else if (part == "Tablet25") { keeperTablet.SetActive(false); Take(Tablet(25), "You take a stone tablet carved with 25."); }
                    else if (part == "Keeper") ShowNote("The Keeper", "A stone keeper, one fist held out and clenched.\n\nCarved on the base: \"I open when the bells sing.\"");
                }
            }), 1.3f, 2.7f);
        }

        void TapBells(string part)
        {
            if (part == "Scroll") { ShowNote("The Scroll", "Three bells are painted on the scroll, one under the other: a big one with one dot, a small one with two dots, a middle-sized one with three dots."); return; }
            if (!part.StartsWith("Bell")) return;
            int i = part[4] - '0';
            if (PFlag("bells_done")) { Sfx.Play(Sfx.Click, 0.5f); gm.Toast("The bell rings softly."); return; }
            if (i == 1 && !PFlag("clapper_fitted"))
            {
                if (gm.HasItem("clapper"))
                {
                    gm.TakeItem("clapper"); gm.SetFlag("clapper_fitted"); bigClapper.SetActive(true);
                    gm.Toast("You hang the clapper inside the big bell.");
                }
                else gm.Toast("The big bell makes only a dull thunk. It has no clapper.");
                bellSeq.Clear();
                return;
            }
            Sfx.Play(Sfx.Click, 0.8f);
            StartCoroutine(Swing(bells[i]));
            bellSeq.Add(i);
            if (bellSeq.Count < 3) { gm.Toast(i == 1 ? "BONG." : i == 0 ? "Dong." : "Ding."); return; }
            bool ok = bellSeq[0] == BellOrder[0] && bellSeq[1] == BellOrder[1] && bellSeq[2] == BellOrder[2];
            bellSeq.Clear();
            if (!ok) { Wrong(Seq, "The bells clash. The keeper doesn't move."); return; }
            gm.SetFlag("bells_done");
            keeperFist.SetActive(false); keeperTablet.SetActive(true);
            Sfx.Play(Sfx.Solve, 0.7f);
            gm.Toast("The bells sing together. Across the room, stone grinds: the keeper opens his hand!", 4f);
        }

        System.Collections.IEnumerator Swing(Transform t)
        {
            for (float a = 0; a < 1; a += Time.deltaTime * 2)
            {
                t.localEulerAngles = new Vector3(Mathf.Sin(a * Mathf.PI * 4) * 20 * (1 - a), 0, 0);
                yield return null;
            }
            t.localEulerAngles = Vector3.zero;
        }

        // ---------------- The mosaic ----------------

        static readonly Vector3[] MosaicOffset = { new Vector3(-0.42f, 0, -0.42f), new Vector3(0.42f, 0, -0.42f), new Vector3(-0.42f, 0, 0.42f), new Vector3(0.42f, 0, 0.42f) };
        static readonly Vector3 MosaicPos = new Vector3(24, 0, 11);

        void BuildMosaic()
        {
            Cube(MosaicPos + new Vector3(0, 0.005f, 0), new Vector3(1.9f, 0.01f, 1.9f), Build.Mat(new Color(0.15f, 0.13f, 0.12f)));
            var tileM = Look.Stone(new Color(0.35f, 0.4f, 0.55f));
            var gold = Build.Glow(Build.Gold, 0.8f);
            bool done = PFlag("mosaic_done");
            for (int i = 0; i < 4; i++)
            {
                var root = new GameObject("Mosaic" + i).transform;
                root.SetParent(transform, false);
                root.position = MosaicPos + MosaicOffset[i] + new Vector3(0, 0.03f, 0);
                mosaic[i] = root;
                Build.Prim(PrimitiveType.Cube, root, Vector3.zero, new Vector3(0.8f, 0.04f, 0.8f), tileM, name: "Mosaic" + i);
                // a quarter of the sun: a gold disc in the corner that faces the centre, and a ray
                var toCentre = -MosaicOffset[i].normalized;
                NoColliders(Build.Prim(PrimitiveType.Cylinder, root, toCentre * 0.36f + new Vector3(0, 0.025f, 0), new Vector3(0.36f, 0.005f, 0.36f), gold));
                NoColliders(Build.Prim(PrimitiveType.Cube, root, -toCentre * 0.08f + new Vector3(0, 0.025f, 0), new Vector3(0.05f, 0.005f, 0.35f), gold, Quaternion.LookRotation(toCentre).eulerAngles));
                if (done) mosaicRot[i] = 0;
                root.localEulerAngles = new Vector3(0, mosaicRot[i] * 90, 0);
            }
            mosaicCentre = Cube(MosaicPos + new Vector3(0, 0.06f, 0), new Vector3(0.22f, 0.04f, 0.22f), Look.Stone(new Color(0.35f, 0.4f, 0.55f)), "MosaicCentre");
            mosaicCentre.SetActive(!done);
            mosaicTablet = TabletModel(49, MosaicPos + new Vector3(0, 0.1f, 0), "Tablet49");
            mosaicTablet.transform.localEulerAngles = new Vector3(90, 0, 0);
            mosaicTablet.SetActive(done && !gm.HasItem(Tablet(49)) && !HasTabletPlaced(49) && !Solved(Seq));

            Spot(MosaicPos + new Vector3(0, 0, -1.3f), "Look closer: Mosaic", () => OpenInspect(new Inspect
            {
                title = "Mosaic",
                eyes = new[] { MosaicPos + new Vector3(0, 1.9f, -0.9f) },
                looks = new[] { MosaicPos },
                tap = part =>
                {
                    if (part == "Tablet49") { mosaicTablet.SetActive(false); Take(Tablet(49), "You take a stone tablet carved with 49."); return; }
                    if (part == "MosaicCentre") { gm.Toast("A small square stone sits in the middle, fitted tight."); return; }
                    if (!part.StartsWith("Mosaic") || PFlag("mosaic_done")) return;
                    int i = part[6] - '0';
                    mosaicRot[i] = (mosaicRot[i] + 1) % 4;
                    mosaic[i].localEulerAngles = new Vector3(0, mosaicRot[i] * 90, 0);
                    Sfx.Play(Sfx.Turn, 0.5f);
                    foreach (var r in mosaicRot) if (r != 0) return;
                    gm.SetFlag("mosaic_done");
                    mosaicCentre.SetActive(false); mosaicTablet.SetActive(true);
                    Sfx.Play(Sfx.Solve, 0.7f);
                    gm.Toast("The sun on the floor is whole! Its centre sinks, and a tablet rises.", 4f);
                }
            }), 1.3f, 0.6f);
        }

        // ---------------- The floor dial, the chest and part 4 ----------------

        void BuildDialAndChest()
        {
            var dial = Flat(PrimitiveType.Cylinder, new Vector3(24, 0.03f, 15.6f), new Vector3(1.4f, 0.03f, 1.4f), Look.Stone(new Color(0.55f, 0.5f, 0.42f)));
            Words("? ?", new Vector3(24, 0.07f, 15.6f), 0.03f, Build.Gold, new Vector3(90, 0, 0));
            Use(dial, "Turn the floor dial", () =>
            {
                if (Solved(Seq)) { gm.Toast("The dial is locked at 97."); return; }
                if (!gm.HasFlag("pillars_lit")) { gm.Toast("The dial won't move. The pillars above are still dark."); return; }
                AskCode("Floor Dial", 2, code =>
                {
                    if (code != "97") { Wrong(Seq, code == "00" ? "The dial will not turn to zero." : "The chain breaks after 49."); return false; }
                    OpenChest(false);
                    gem4.SetActive(true);
                    gm.SolvePuzzle(Seq);
                    gm.Toast("The chest opens. Inside: the SILVER KEY, and something glowing.", 4f);
                    return true;
                });
            }, 1.3f, 0.6f);

            Cube(new Vector3(21, 0.3f, 15.5f), new Vector3(0.9f, 0.6f, 0.6f), woodMat);
            chestLid = new GameObject("ChestLid").transform;
            chestLid.SetParent(transform, false);
            chestLid.localPosition = new Vector3(21, 0.6f, 15.8f);
            NoColliders(Build.Prim(PrimitiveType.Cube, chestLid, new Vector3(0, 0.05f, -0.3f), new Vector3(0.94f, 0.1f, 0.64f), woodMat));
            Spot(new Vector3(21, 0, 14.6f), "Open the chest", () => gm.Toast(Solved(Seq) ? "The chest is empty now." : "The chest is locked tight. Something else must open it."), 0.9f, 1.0f);

            gem4 = Gems.Make(Gems.Water, transform, new Vector3(21, 0.85f, 15.5f), 0.2f, false);
            foreach (var r in gem4.GetComponentsInChildren<Renderer>()) r.material = Build.Glow(new Color(0.9f, 0.3f, 1f), 1.8f);
            foreach (var l in gem4.GetComponentsInChildren<Light>()) l.color = new Color(0.9f, 0.3f, 1f);
            gem4.AddComponent<Spin>().speed = new Vector3(0, 60, 0);
            Pickup(gem4, "chain_gem_4", "You found PART 4 of the CHAIN STONE! All four parts are yours.").markerHeight = 0.4f;
            gem4.SetActive(Solved(Seq) && !gm.HasItem("chain_gem_4") && !gm.HasFlag("gem4_taken"));

            if (Solved(Seq)) OpenChest(true);
        }

        void OpenChest(bool instant)
        {
            chestLid.localEulerAngles = new Vector3(-100, 0, 0);
            if (!instant) Sfx.Play(Sfx.Turn);
        }

        // ---------------- Hints for the step the player is on ----------------

        PuzzleDef PillarHints()
        {
            if (Solved(Seq)) return AltarHints();
            bool have(int n) => gm.HasItem(Tablet(n)) || HasTabletPlaced(n);
            string step; string[] h;
            if (!gm.HasFlag("brick_out"))
            { step = "brick"; h = new[] { "Three pillars have empty slots. The missing tablets are hidden around the room.", "One brick in the east wall is marked with chalk.", "Look closer at the east wall and tap the brick with the white X." }; }
            else if (!have(13) || (!gm.HasItem("clapper") && !gm.HasFlag("clapper_fitted")))
            { step = "brick_take"; h = new[] { "The brick is out.", "Take what was hidden behind it.", "Take the tablet and the bronze clapper." }; }
            else if (!gm.HasFlag("bells_done"))
            { step = "bells"; h = new[] { "The keeper opens when the bells sing. The big bell can't ring yet.", "Put the clapper in the big bell, then follow the scroll next to the bells.", "Ring the big bell, then the small one, then the middle one." }; }
            else if (!have(25))
            { step = "keeper"; h = new[] { "The keeper opened his hand.", "Look at the stone keeper in the north-east corner.", "Take the tablet from the keeper's hand." }; }
            else if (!gm.HasFlag("mosaic_done"))
            { step = "mosaic"; h = new[] { "The floor in the middle of the room is a broken picture.", "Turn the four mosaic tiles until the sun is whole.", "Every gold quarter-circle must touch the centre." }; }
            else if (!have(49))
            { step = "mosaic_take"; h = new[] { "The mosaic opened.", "Look at the centre of the mosaic.", "Take the tablet from the centre of the mosaic." }; }
            else if (!gm.HasFlag("pillars_lit"))
            { step = "pillars"; h = new[] { "The tablets belong in the pillars. The numbers must follow each other.", "Put them in order from left to right.", "13, then 25, then 49." }; }
            else
            { step = "dial"; h = new[] { "The first pillar isn't a number - or is it? What do you know about the Sun?",
                                         "The Sun has 7 rays. Compare 7 with 13, and 13 with 25.",
                                         "Double it and subtract 1: 49 x 2 - 1 = 97." }; }
            for (int i = 0; i < h.Length; i++) h[i] = Loc.T(h[i]);
            return new PuzzleDef { id = Seq + "." + step, title = gm.Def(Seq).title, hints = h, hintCosts = new[] { 0, 10, 20 } };
        }
    }
}
