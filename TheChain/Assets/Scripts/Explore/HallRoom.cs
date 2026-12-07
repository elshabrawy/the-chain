using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // The Entrance Hall: one big room, several linked puzzles.
    //   1. Floor tiles: walk on the 3x3 tiles to copy the pattern carved on the pillar (corners + centre).
    //      The statue's base opens: the OIL FLASK.
    //   2. Break the cracked urn: FLINT (and a bronze weight).
    //   3. Fill the brazier with oil and light it with the flint: light falls on the sun outline.
    //   4. Collect bronze weights 1, 2, 4, 8 and balance the scale against the crown's pan (XI = 8 + 2 + 1): the CROWN.
    //   5. Place the crown on the pedestal and turn it until its shadow makes the sun's rays.
    //   The wall gives up part 2 of the Chain Stone and the east gate opens.
    public partial class TempleLevel
    {
        Transform pieceHolder, crown; int crownAngle;
        Renderer sunOutline; TextMesh sunLine;
        Interactable pedestal;
        Light shadowLight; GameObject brazierFlame;
        readonly Renderer[] tiles = new Renderer[9];
        readonly bool[] tileLit = new bool[9];
        static readonly bool[] TilePattern = { true, false, true, false, true, false, true, false, true };
        int lastTile = -1;
        Material tileOff, tileOn;
        GameObject nicheDoor, oilFlask, urn, flint, weight4InUrn, gem2;
        Transform beam, leftPan, rightPan, panCrown, clasp;
        readonly List<GameObject> panWeights = new List<GameObject>();
        int urnCracks;
        static readonly int[] WeightValues = { 1, 2, 4, 8 };

        static string WeightItem(int v) => "weight_" + v;

        void BuildHall()
        {
            // Shell: 10 x 14, from the attic corridor (west), to the symbol chamber (east), hidden door north.
            Cube(new Vector3(12, -0.1f, -3), new Vector3(10, 0.2f, 14), floorMat, "Floor");
            WallX(4, 7, 17, H, new Gap(14.5f, 2));
            WallX(-10, 7, 17, H);
            WallZ(17, -10, 4, H, new Gap(0, 2));
            WallZ(7, -10, 4, H, new Gap(0, 2));
            AddArea(Shadow, new Rect(7, -10, 10, 14));
            Look.Torch(transform, new Vector3(12.5f, 2.3f, 3.75f));
            Look.Torch(transform, new Vector3(16.4f, 2.3f, 3.75f));
            Lamp(new Vector3(12, 2.6f, -6.5f));
            foreach (var x in new[] { 8.0f, 16.0f })
                Flat(PrimitiveType.Cylinder, new Vector3(x, 1.5f, -3.2f), new Vector3(0.6f, 1.5f, 0.6f), wallMat);

            tileOff = Look.Stone(new Color(0.5f, 0.47f, 0.42f));
            tileOn = Build.Glow(Build.Gold, 1.3f);

            BuildSunWall();
            BuildTiles();
            BuildStatue();
            BuildUrn();
            BuildScale();

            // A decoy piece
            var hand = new GameObject("Hand");
            hand.transform.SetParent(transform, false);
            hand.transform.position = new Vector3(8.1f, 0.15f, -1.6f);
            var stoneM = Look.Stone(new Color(0.7f, 0.68f, 0.62f));
            NoColliders(Build.Prim(PrimitiveType.Cube, hand.transform, Vector3.zero, new Vector3(0.3f, 0.12f, 0.3f), stoneM));
            for (int i = 0; i < 4; i++) NoColliders(Build.Prim(PrimitiveType.Cube, hand.transform, new Vector3(-0.11f + i * 0.075f, 0, 0.25f), new Vector3(0.05f, 0.06f, 0.22f), stoneM));
            if (!gm.HasItem("hand_piece") && !gm.HasFlag("used_hand")) Pickup(hand, "hand_piece", null); else hand.SetActive(false);

            // Bronze weights lying around (the 4 is inside the urn)
            WeightPickup(1, new Vector3(7.6f, 0.04f, -0.9f));
            WeightPickup(2, new Vector3(16.45f, 0.04f, -3.9f));
            WeightPickup(8, new Vector3(14.6f, 0.04f, -9.55f));

            Shard(Shadow, new Vector3(16.4f, 0.3f, -9.5f));

            g2 = MakeGate(new Vector3(17, 0, 0), 2, false, Look.Stone(new Color(0.35f, 0.33f, 0.32f)), "HallGate");
            Use(g2.gameObject, "Examine the stone gate", () => gm.Toast("A heavy stone gate. It won't move."), 1.4f, 2.9f);

            // Hidden door with a silver keyhole, opened later with the Silver Key.
            g4 = MakeGate(new Vector3(14.5f, 0, 4), 2, true, wallMat, "HiddenDoor");
            Build.Prim(PrimitiveType.Cube, g4.transform, new Vector3(0, 1.1f, -0.2f), new Vector3(0.12f, 0.16f, 0.04f), Build.Glow(new Color(0.8f, 0.85f, 0.9f), 0.5f), name: "SilverKeyhole");
            Use(g4.gameObject, "Examine the wall", () =>
            {
                if (gm.HasItem("silver_key")) { gm.TakeItem("silver_key"); gm.SetFlag("g4"); g4.Open(); gm.Toast("The silver key turns. The wall slides open."); }
                else ShowNote("The Wall", "A tiny silver keyhole is hidden in the stone. Around it, almost worn away:\n\n\"What is remembered is kept behind me.\"");
            }, 1.4f, 2.9f);

            if (Solved(Shadow)) { PlaceCrown(0); SetShadowSolved(true); }
            else if (gm.HasFlag("crown_placed")) PlaceCrown(270);
            if (gm.HasFlag("g4") || Solved(MapId)) g4.Open(true);
        }

        bool BrazierLit => gm.HasFlag("brazier_lit") || Solved(Shadow);

        // ---------------- The sun wall, the brazier, the pedestal, the gem niche ----------------

        void BuildSunWall()
        {
            var sun = Build.Sun(transform, new Vector3(9.5f, 2.0f, 3.82f), 2.4f, Build.Glow(new Color(0.6f, 0.5f, 0.3f), 0.25f), false);
            sunOutline = sun.GetComponentInChildren<Renderer>();
            sunLine = Words("", new Vector3(9.5f, 0.95f, 3.8f), 0.03f, Build.Gold);

            shadowLight = new GameObject("ShadowLight").AddComponent<Light>();
            shadowLight.transform.SetParent(transform, false);
            shadowLight.transform.position = new Vector3(9.5f, 1.45f, 0.4f);
            shadowLight.transform.LookAt(new Vector3(9.5f, 2.0f, 3.8f));
            shadowLight.type = LightType.Spot; shadowLight.spotAngle = 45; shadowLight.range = 8; shadowLight.intensity = 4f;
            shadowLight.color = new Color(1f, 0.8f, 0.55f); shadowLight.shadows = LightShadows.Soft;

            // Brazier: a stand with a bowl. It needs oil, then a spark.
            Flat(PrimitiveType.Cylinder, new Vector3(9.5f, 0.85f, 0.4f), new Vector3(0.12f, 0.85f, 0.12f), Build.Mat(new Color(0.3f, 0.22f, 0.15f), 0.4f));
            var bowl = Flat(PrimitiveType.Cylinder, new Vector3(9.5f, 1.72f, 0.4f), new Vector3(0.45f, 0.07f, 0.45f), Build.Mat(new Color(0.55f, 0.38f, 0.2f), 0.5f));
            bowl.name = "Brazier";
            brazierFlame = Flat(PrimitiveType.Sphere, new Vector3(9.5f, 1.9f, 0.4f), new Vector3(0.25f, 0.32f, 0.25f), Build.Glow(new Color(1f, 0.55f, 0.15f), 3f));
            NoColliders(brazierFlame);
            Use(bowl, "Use the brazier", UseBrazier, 1.5f, 0.6f);
            SetBrazier(BrazierLit);

            // Pedestal for the crown
            var ped = Flat(PrimitiveType.Cylinder, new Vector3(9.5f, 0.5f, 2.3f), new Vector3(0.6f, 0.5f, 0.6f), wallMat);
            pieceHolder = new GameObject("Holder").transform;
            pieceHolder.SetParent(transform, false);
            pieceHolder.position = new Vector3(9.5f, 1.35f, 2.3f);
            pedestal = Use(ped, "Place a piece on the pedestal", UsePedestal, 1.5f, 1.4f);

            // Niche in the wall where the gem part appears
            Cube(new Vector3(11.9f, 1.3f, 3.86f), new Vector3(0.6f, 0.6f, 0.05f), Build.Mat(new Color(0.12f, 0.1f, 0.09f)));
            gem2 = Gems.Make(Gems.Water, transform, new Vector3(11.9f, 1.3f, 3.62f), 0.2f, false);
            foreach (var r in gem2.GetComponentsInChildren<Renderer>()) r.material = Build.Glow(new Color(0.9f, 0.3f, 1f), 1.8f);
            foreach (var l in gem2.GetComponentsInChildren<Light>()) l.color = new Color(0.9f, 0.3f, 1f);
            gem2.AddComponent<Spin>().speed = new Vector3(0, 60, 0);
            Pickup(gem2, "chain_gem_2", "You found PART 2 of the CHAIN STONE!").markerHeight = 0.4f;
            gem2.SetActive(Solved(Shadow) && !gm.HasItem("chain_gem_2") && !gm.HasFlag("gem2_taken"));
        }

        void SetBrazier(bool lit)
        {
            brazierFlame.SetActive(lit);
            shadowLight.enabled = lit;
        }

        void UseBrazier()
        {
            if (BrazierLit) { gm.Toast("The brazier burns brightly."); return; }
            if (!gm.HasFlag("brazier_oil"))
            {
                if (!gm.HasItem("oil_flask")) { gm.Toast("An empty brazier. It needs oil, and a spark."); return; }
                gm.TakeItem("oil_flask"); gm.SetFlag("brazier_oil");
                gm.Toast("You pour the oil into the brazier.");
                return;
            }
            if (!gm.HasItem("flint")) { gm.Toast("The oil is ready. You need something to make a spark."); return; }
            gm.TakeItem("flint"); gm.SetFlag("brazier_lit");
            SetBrazier(true);
            Sfx.Play(Sfx.Solve, 0.7f);
            gm.Toast("Sparks catch the oil! Light floods the north wall.", 4f);
        }

        // A stone crown: a bar with five spikes on one edge. Its shadow makes the sun's rays when the spikes point up.
        Transform MakeCrown(Transform parent)
        {
            var root = new GameObject("Crown").transform;
            root.SetParent(parent, false);
            var m = Look.Stone(new Color(0.75f, 0.72f, 0.65f));
            NoColliders(Build.Prim(PrimitiveType.Cube, root, Vector3.zero, new Vector3(0.6f, 0.1f, 0.1f), m));
            for (int i = 0; i < 5; i++)
            {
                float a = -60 + i * 30;
                var p = Quaternion.Euler(0, 0, -a) * Vector3.up * 0.16f;
                NoColliders(Build.Prim(PrimitiveType.Cube, root, p + new Vector3(0, 0.02f, 0), new Vector3(0.05f, 0.24f, 0.05f), m, new Vector3(0, 0, -a)));
            }
            return root;
        }

        void PlaceCrown(int angle)
        {
            if (crown == null) crown = MakeCrown(pieceHolder);
            crownAngle = angle;
            crown.localEulerAngles = new Vector3(0, 0, crownAngle);
            pedestal.prompt = "Turn the crown";
        }

        void UsePedestal()
        {
            if (Solved(Shadow)) { gm.Toast("The sun on the wall glows."); return; }
            if (crown != null)
            {
                if (!BrazierLit) { gm.Toast("It's too dark to see any shadow. Light the brazier first."); return; }
                crownAngle = (crownAngle + 45) % 360;
                crown.localEulerAngles = new Vector3(0, 0, crownAngle);
                Sfx.Play(Sfx.Turn);
                if (crownAngle == 0) { SetShadowSolved(false); gm.SolvePuzzle(Shadow); }
                return;
            }
            AskItem("Place which piece?", new[] { "crown_piece", "hand_piece", "bowl_piece" }, item =>
            {
                if (item == "crown_piece")
                {
                    gm.TakeItem(item); gm.SetFlag("crown_placed");
                    PlaceCrown(270);
                    gm.Toast(BrazierLit ? "The crown's shadow falls on the wall. Turn it." : "The crown sits on the pedestal. It's too dark to see its shadow.");
                }
                else Wrong(Shadow, "Its shadow is nothing like the sun.");
            });
        }

        void SetShadowSolved(bool instant)
        {
            foreach (var r in sunOutline.transform.parent.GetComponentsInChildren<Renderer>()) Build.SetGlow(r, Build.Gold, 2f);
            sunLine.text = Loc.Shape(Loc.Arabic ? "«" + Loc.T("Seven lights for the first answer") + "»" : "\"Seven lights for the first answer.\"");
            pedestal.prompt = "Look at the sun";
            g2.Open(instant);
            if (!instant)
            {
                gem2.SetActive(true);
                gm.Toast("The sun blazes! A niche opens in the wall, and something glows inside.", 4f);
            }
        }

        // ---------------- Floor tiles and the pillar ----------------

        Vector3 TilePos(int i) => new Vector3(11 + (i % 3), 0.02f, -6 + (i / 3));

        void BuildTiles()
        {
            Cube(new Vector3(12, 0.005f, -5), new Vector3(3.2f, 0.01f, 3.2f), Build.Mat(new Color(0.2f, 0.18f, 0.16f)));
            bool done = gm.HasFlag("tiles_done") || Solved(Shadow);
            for (int i = 0; i < 9; i++)
            {
                var t = Cube(TilePos(i), new Vector3(0.9f, 0.03f, 0.9f), tileOff, "Tile");
                NoColliders(t);
                tiles[i] = t.GetComponent<Renderer>();
                tileLit[i] = done && TilePattern[i];
                tiles[i].sharedMaterial = tileLit[i] ? tileOn : tileOff;
            }

            // The pillar with the pattern (nine marks; five are gold)
            var p = Flat(PrimitiveType.Cube, new Vector3(7.6f, 1.3f, -5.5f), new Vector3(0.6f, 2.6f, 0.6f), wallMat);
            p.name = "PatternPillar";
            var gold = Build.Glow(Build.Gold, 1.2f);
            var dull = Build.Mat(new Color(0.25f, 0.23f, 0.2f));
            for (int i = 0; i < 9; i++)
            {
                int ix = i % 3, iz = i / 3;
                NoColliders(Flat(PrimitiveType.Sphere, new Vector3(7.92f, 1.2f + iz * 0.28f, -5.5f + (ix - 1) * 0.28f), Vector3.one * 0.13f, TilePattern[i] ? gold : dull));
            }
            Words("As above, so below.", new Vector3(7.92f, 2.25f, -5.5f), 0.008f, new Color(0.85f, 0.75f, 0.5f), new Vector3(0, -90, 0));
            Spot(new Vector3(8.5f, 0, -5.5f), "Look closer: Pillar", () => OpenInspect(new Inspect
            {
                title = "Pillar",
                eyes = new[] { new Vector3(9.0f, 1.65f, -5.5f) },
                looks = new[] { new Vector3(7.9f, 1.55f, -5.5f) },
                tap = part => ShowNote("The Pillar", "Nine marks are carved in a square. Five of them are gold: the four corners and the centre.\n\nAbove them: \"As above, so below.\""),
            }), 1.3f, 2.7f);
        }

        // Walking onto a tile lights or darkens it.
        protected override void Tick()
        {
            if (gm.HasFlag("tiles_done") || Solved(Shadow) || inspecting != null) return;
            var pp = player.transform.position;
            int tile = -1;
            for (int i = 0; i < 9; i++)
            {
                var t = TilePos(i);
                if (Mathf.Abs(pp.x - t.x) < 0.45f && Mathf.Abs(pp.z - t.z) < 0.45f) tile = i;
            }
            if (tile == lastTile) return;
            lastTile = tile;
            if (tile < 0) return;
            StepOnTile(tile);
        }

        void StepOnTile(int tile)
        {
            tileLit[tile] = !tileLit[tile];
            tiles[tile].sharedMaterial = tileLit[tile] ? tileOn : tileOff;
            Sfx.Play(Sfx.Click, 0.5f);
            for (int i = 0; i < 9; i++) if (tileLit[i] != TilePattern[i]) return;
            gm.SetFlag("tiles_done");
            nicheDoor.SetActive(false);
            Sfx.Play(Sfx.Solve, 0.7f);
            gm.Toast("The tiles lock in place. Stone grinds open at the statue's base.", 4f);
        }

        // ---------------- The statue of the Sun King ----------------

        void BuildStatue()
        {
            var s = Group("Statue", new Vector3(16.1f, 0, -8.3f));
            var stone = Look.Stone(new Color(0.68f, 0.65f, 0.58f));
            Part(s, PrimitiveType.Cube, new Vector3(0, 0.4f, 0), new Vector3(1.2f, 0.8f, 1.0f), wallMat, "StatueBase");
            Part(s, PrimitiveType.Capsule, new Vector3(0, 1.75f, 0), new Vector3(0.7f, 0.95f, 0.5f), stone, "Statue");
            Part(s, PrimitiveType.Sphere, new Vector3(0, 2.85f, 0), Vector3.one * 0.42f, stone, "Statue");
            NoColliders(Part(s, PrimitiveType.Cylinder, new Vector3(0, 3.1f, 0), new Vector3(0.3f, 0.02f, 0.3f), Build.Mat(new Color(0.2f, 0.18f, 0.16f))));
            Build.Text("THE SUN KING", s, new Vector3(-0.61f, 0.65f, 0), 0.012f, Build.Gold, new Vector3(0, 90, 0));
            // niche in the base, facing the room
            NoColliders(Part(s, PrimitiveType.Cube, new Vector3(-0.58f, 0.35f, 0), new Vector3(0.05f, 0.42f, 0.5f), Build.Mat(new Color(0.08f, 0.06f, 0.05f))));
            oilFlask = Part(s, PrimitiveType.Capsule, new Vector3(-0.66f, 0.3f, 0), new Vector3(0.12f, 0.12f, 0.12f), Build.Glow(new Color(0.55f, 0.4f, 0.1f), 0.5f), "OilFlask");
            nicheDoor = Part(s, PrimitiveType.Cube, new Vector3(-0.62f, 0.35f, 0), new Vector3(0.04f, 0.44f, 0.54f), wallMat, "NicheDoor");
            if (gm.HasFlag("tiles_done") || Solved(Shadow)) nicheDoor.SetActive(false);
            if (gm.HasItem("oil_flask") || gm.HasFlag("brazier_oil") || Solved(Shadow)) oilFlask.SetActive(false);

            Spot(new Vector3(15.0f, 0, -8.3f), "Look closer: Statue", () => OpenInspect(new Inspect
            {
                title = "Statue",
                eyes = new[] { new Vector3(14.6f, 1.0f, -8.3f), new Vector3(13.9f, 2.7f, -8.3f) },
                looks = new[] { new Vector3(15.6f, 0.45f, -8.3f), new Vector3(16.1f, 2.9f, -8.3f) },
                tap = part =>
                {
                    switch (part)
                    {
                        case "NicheDoor": gm.Toast("A stone slab is set in the base. It won't move by hand."); break;
                        case "OilFlask":
                            Take("oil_flask", "You take a small FLASK OF OIL.");
                            oilFlask.SetActive(false);
                            break;
                        case "Statue": ShowNote("The Sun King", "A stone king with an empty crown socket on his head.\n\nCarved on his chest: \"My crown waits on the scales. Pay what it weighs.\""); break;
                        case "StatueBase": gm.Toast("\"THE SUN KING\". The floor tiles in front of him look like they move."); break;
                    }
                }
            }), 1.4f, 3.3f);
        }

        // ---------------- The cracked urn ----------------

        void BuildUrn()
        {
            var u = Group("UrnGroup", new Vector3(8.0f, 0, -9.2f));
            var clay = Build.Mat(new Color(0.6f, 0.35f, 0.2f));
            urn = new GameObject("Urn");
            urn.transform.SetParent(u, false);
            Part(urn.transform, PrimitiveType.Sphere, new Vector3(0, 0.45f, 0), new Vector3(0.7f, 0.8f, 0.7f), clay, "Urn");
            Part(urn.transform, PrimitiveType.Cylinder, new Vector3(0, 0.9f, 0), new Vector3(0.3f, 0.12f, 0.3f), clay, "Urn");
            flint = Part(u, PrimitiveType.Cube, new Vector3(0.15f, 0.06f, 0.1f), new Vector3(0.12f, 0.08f, 0.1f), Build.Mat(new Color(0.25f, 0.25f, 0.28f), 0.7f), "Flint");
            weight4InUrn = WeightModel(4, u, new Vector3(-0.15f, 0.04f, -0.1f), "Weight_4");
            bool broken = gm.HasFlag("urn_broken") || Solved(Shadow);
            urn.SetActive(!broken);
            for (int i = 0; i < 5; i++)
            {
                var shard = Part(u, PrimitiveType.Cube, new Vector3(Mathf.Cos(i * 1.3f) * 0.4f, 0.03f, Mathf.Sin(i * 1.3f) * 0.4f), new Vector3(0.2f, 0.04f, 0.14f), clay, null, new Vector3(0, i * 50, 0));
                NoColliders(shard);
                shard.SetActive(broken);
                if (!broken) urnShards.Add(shard);
            }
            flint.SetActive(broken && !gm.HasItem("flint") && !gm.HasFlag("brazier_lit") && !Solved(Shadow));
            weight4InUrn.SetActive(broken && !gm.HasItem(WeightItem(4)) && !gm.HasFlag("pan_4") && !gm.HasFlag("scale_done") && !Solved(Shadow));

            Spot(new Vector3(8.7f, 0, -8.4f), "Look closer: Urn", () => OpenInspect(new Inspect
            {
                title = "Urn",
                eyes = new[] { new Vector3(9.0f, 1.35f, -8.2f) },
                looks = new[] { new Vector3(8.0f, 0.4f, -9.2f) },
                tap = part =>
                {
                    switch (part)
                    {
                        case "Urn":
                            urnCracks++;
                            Sfx.Play(Sfx.Wrong, 0.4f);
                            if (urnCracks < 3) { gm.Toast(urnCracks == 1 ? "The old clay cracks." : "The crack spreads. Something rattles inside."); break; }
                            gm.SetFlag("urn_broken");
                            urn.SetActive(false);
                            foreach (var sh in urnShards) sh.SetActive(true);
                            flint.SetActive(true); weight4InUrn.SetActive(true);
                            gm.Toast("The urn breaks apart! Inside: a piece of flint and a bronze weight.", 4f);
                            break;
                        case "Flint": Take("flint", "You take the FLINT. Strike it to make a spark."); flint.SetActive(false); break;
                        case "Weight_4": Take(WeightItem(4), null); weight4InUrn.SetActive(false); break;
                    }
                }
            }), 1.3f, 1.2f);
        }

        readonly List<GameObject> urnShards = new List<GameObject>();

        // ---------------- Bronze weights and the scale ----------------

        GameObject WeightModel(int v, Transform parent, Vector3 localPos, string name)
        {
            float r = 0.12f + v * 0.012f;
            var w = Build.Prim(PrimitiveType.Cylinder, parent, localPos, new Vector3(r * 2, 0.04f, r * 2), Build.Mat(new Color(0.6f, 0.4f, 0.2f), 0.6f), name: name);
            Build.Text(v.ToString(), w.transform, new Vector3(0, 1.1f, 0), 0.1f / (r * 2), Build.Gold, new Vector3(90, 180, 0));
            return w;
        }

        void WeightPickup(int v, Vector3 pos)
        {
            var w = WeightModel(v, transform, pos, "Weight_" + v);
            bool used = gm.HasItem(WeightItem(v)) || gm.HasFlag("pan_" + v) || gm.HasFlag("scale_done") || Solved(Shadow);
            if (used) { w.SetActive(false); return; }
            Pickup(w, WeightItem(v), null);
        }

        void BuildScale()
        {
            var s = Group("Scale", new Vector3(12, 0, -9.3f));
            s.localEulerAngles = new Vector3(0, 180, 0);
            var bronze = Build.Mat(new Color(0.55f, 0.38f, 0.2f), 0.5f);
            Part(s, PrimitiveType.Cube, new Vector3(0, 0.05f, 0), new Vector3(0.6f, 0.1f, 0.4f), wallMat);
            Part(s, PrimitiveType.Cylinder, new Vector3(0, 0.95f, 0), new Vector3(0.08f, 0.9f, 0.08f), bronze, "ScalePost");
            beam = Part(s, PrimitiveType.Cube, new Vector3(0, 1.85f, 0), new Vector3(2.2f, 0.06f, 0.08f), bronze, "Beam").transform;
            leftPan = new GameObject("LeftPan").transform; leftPan.SetParent(s, false);
            rightPan = new GameObject("RightPan").transform; rightPan.SetParent(s, false);
            Part(leftPan, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.6f, 0.02f, 0.6f), bronze, "LeftPan");
            Part(rightPan, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.6f, 0.02f, 0.6f), bronze, "RightPan");
            foreach (var pan in new[] { leftPan, rightPan })
                NoColliders(Part(pan, PrimitiveType.Cylinder, new Vector3(0, 0.4f, 0), new Vector3(0.01f, 0.4f, 0.01f), bronze));
            Build.Text("XI", s, new Vector3(-1.1f, 0.55f, -0.32f), 0.03f, Build.Gold);
            NoColliders(Part(s, PrimitiveType.Cube, new Vector3(-1.1f, 0.55f, -0.28f), new Vector3(0.3f, 0.2f, 0.02f), Build.Mat(new Color(0.2f, 0.15f, 0.1f))));

            panCrown = MakeCrown(leftPan);
            panCrown.localPosition = new Vector3(0, 0.08f, 0);
            panCrown.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.6f, 0.4f, 0.15f);
            panCrown.name = "PanCrown";
            clasp = Part(leftPan, PrimitiveType.Cube, new Vector3(0, 0.08f, 0), new Vector3(0.12f, 0.14f, 0.18f), Build.Glow(new Color(0.75f, 0.5f, 0.25f), 0.4f), "Clasp").transform;

            bool crownGone = gm.HasItem("crown_piece") || gm.HasFlag("crown_placed") || Solved(Shadow);
            panCrown.gameObject.SetActive(!crownGone);
            clasp.gameObject.SetActive(!gm.HasFlag("scale_done") && !Solved(Shadow));
            ShowScale();

            Spot(new Vector3(12, 0, -8.2f), "Look closer: Scale", () => OpenInspect(new Inspect
            {
                title = "Scale",
                eyes = new[] { new Vector3(12, 1.75f, -7.5f) },
                looks = new[] { new Vector3(12, 1.15f, -9.3f) },
                tap = TapScale,
            }), 1.4f, 2.3f);
        }

        int PanSum()
        {
            int sum = 0;
            foreach (var v in WeightValues) if (gm.HasFlag("pan_" + v)) sum += v;
            return sum;
        }

        bool ScaleDone => gm.HasFlag("scale_done") || Solved(Shadow);

        // Pans hang lower on the heavier side.
        void ShowScale()
        {
            foreach (var w in panWeights) Destroy(w);
            panWeights.Clear();
            float y = 0.02f;
            foreach (var v in WeightValues)
                if (gm.HasFlag("pan_" + v)) { panWeights.Add(WeightModel(v, rightPan, new Vector3(0, y + 0.02f, 0), "PanWeight_" + v)); y += 0.045f; }
            int sum = PanSum();
            float tilt = ScaleDone ? 0 : sum < 11 ? -12 : sum > 11 ? 12 : 0;
            if (!ScaleDone && !panCrown.gameObject.activeSelf) tilt = sum > 0 ? 12 : 0;
            beam.localEulerAngles = new Vector3(0, 0, tilt);
            float dy = Mathf.Sin(tilt * Mathf.Deg2Rad) * 1.0f;
            leftPan.localPosition = new Vector3(-1.0f, 1.05f + dy, 0);
            rightPan.localPosition = new Vector3(1.0f, 1.05f - dy, 0);
        }

        void TapScale(string part)
        {
            if (part == "PanCrown" || part == "Clasp" || part == "LeftPan")
            {
                if (!ScaleDone) { gm.Toast("A bronze clasp pins the crown to its pan. The scale must balance first."); return; }
                if (!panCrown.gameObject.activeSelf) return;
                panCrown.gameObject.SetActive(false);
                Take("crown_piece", "You lift the STONE CROWN from the scale.");
                return;
            }
            if (part.StartsWith("PanWeight_"))
            {
                if (ScaleDone) { gm.Toast("The scale is balanced. Leave it."); return; }
                int v = int.Parse(part.Substring(10));
                gm.Save.items.Remove("flag:pan_" + v);
                gm.GiveItem(WeightItem(v));
                ShowScale();
                return;
            }
            if (part == "RightPan" || part == "Beam" || part == "ScalePost")
            {
                if (ScaleDone) { gm.Toast("The scale is balanced."); return; }
                var options = new List<string>();
                foreach (var v in WeightValues) options.Add(WeightItem(v));
                AskItem("Put which weight on the pan?", options, item =>
                {
                    int v = int.Parse(item.Substring(7));
                    gm.TakeItem(item); gm.SetFlag("pan_" + v);
                    Sfx.Play(Sfx.Turn, 0.6f);
                    int sum = PanSum();
                    if (sum == 11)
                    {
                        gm.SetFlag("scale_done");
                        clasp.gameObject.SetActive(false);
                        Sfx.Play(Sfx.Solve, 0.7f);
                        gm.Toast("The scale balances. The clasp springs open!");
                    }
                    else gm.Toast(sum < 11 ? "The crown's side is still heavier. Tap a weight on the pan to take it back." : "Too heavy! Tap a weight on the pan to take it back.");
                    ShowScale();
                });
            }
        }

        // ---------------- Hints for the step the player is on ----------------

        PuzzleDef HallHints()
        {
            if (Solved(Shadow)) return SymbolHints();
            string step; string[] h;
            bool haveCrown = gm.HasItem("crown_piece") || gm.HasFlag("crown_placed");
            if (!gm.HasFlag("tiles_done"))
            {
                step = "tiles";
                h = new[] { "The pillar by the west wall shows a pattern of nine marks.",
                            "Walk on the floor tiles in the middle of the hall. Each step lights or darkens a tile. Copy the pillar.",
                            "Light the four corner tiles and the centre tile, and nothing else." };
            }
            else if (!gm.HasItem("oil_flask") && !gm.HasFlag("brazier_oil"))
            {
                step = "oil";
                h = new[] { "Something opened when the tiles locked.", "Look at the base of the Sun King's statue.", "Take the flask of oil from the statue's base." };
            }
            else if (!gm.HasItem("flint") && !BrazierLit)
            {
                step = "flint";
                h = new[] { "The brazier will need a spark. Old clay can hide things.", "The urn in the south-west corner is cracked.", "Look closer at the urn and tap it until it breaks. Take the flint." };
            }
            else if (!BrazierLit)
            {
                step = "light";
                h = new[] { "The brazier stands in front of the sun on the wall.", "Use the brazier once to pour in the oil, and again to strike the flint.", "Oil first, then flint." };
            }
            else if (!ScaleDone)
            {
                step = "scale";
                h = new[] { "The statue says its crown waits on the scales. The crown's pan is marked XI.",
                            "Find the four bronze weights (1, 2, 4 and 8) and put the right ones on the empty pan.",
                            "XI is 11. Put 8, 2 and 1 on the pan." };
            }
            else if (!haveCrown)
            {
                step = "crown";
                h = new[] { "The scale is balanced.", "Take the crown from the scale.", "Tap the crown on the scale's left pan." };
            }
            else
            {
                step = "shadow";
                h = new[] { "Put the crown on the pedestal in the brazier's light.",
                            "Turn the crown until its shadow spreads upward like rays.",
                            "Turn it until the spikes point up (two turns)." };
            }
            for (int i = 0; i < h.Length; i++) h[i] = Loc.T(h[i]);
            return new PuzzleDef { id = Shadow + "." + step, title = gm.Def(Shadow).title, hints = h, hintCosts = new[] { 0, 10, 20 } };
        }
    }
}
