using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // Chapter 1 as one walkable temple. Rooms link together: what you find in one room opens another.
    //
    //   Altar (12,20)
    //        |
    //   Map chamber (12,10)      Pillar chamber (24,10)
    //        | silver key              |
    //   Attic (0,0) -- Hall (12,0) -- Symbol chamber (24,0)
    //      bronze key   crown/shadow     symbol door
    //
    // Stage ids match chapter1.json so hints, journal, coins and stars keep working.
    public class TempleLevel : ExploreLevel
    {
        const string Box = "c1_p0_box", Shadow = "c1_p1_shadow", Door = "c1_p2_door", Seq = "c1_p3_sequence", Master = "c1_master";
        const string MapId = "c1_p4_map";
        const float H = 3.0f, Low = H, T = 0.3f;

        Material wallMat, floorMat, woodMat, woodFloor, goldGlow;

        // --- state objects
        Transform boxLid, chestLid;
        GameObject bronzeKey;
        Gate g1, g2, g3, g4, g5;
        Transform pieceHolder; Transform crown; int crownAngle;
        Renderer sunOutline; TextMesh sunLine;
        readonly int[] wheel = { 2, 3, 0 };
        readonly Transform[] wheelSym = new Transform[3];
        readonly TextMesh[] wheelLabel = new TextMesh[3];
        readonly int[] ring = { 3, 2, 1, 0 };
        readonly Transform[] ringSym = new Transform[4];
        TextMesh altarNode;
        Renderer starGap;
        Interactable pedestal;

        static readonly Build.Sym[] Syms = { Build.Sym.Sun, Build.Sym.Eye, Build.Sym.Moon, Build.Sym.Star };
        static readonly string[] SymNames = { "SUN", "EYE", "MOON", "STAR" };

        protected override void BuildLevel()
        {
            wallMat = Look.Stone(new Color(0.62f, 0.58f, 0.52f), 2f);
            floorMat = Look.Stone(new Color(0.45f, 0.42f, 0.4f), 3f);
            woodMat = Look.Wood(new Color(0.65f, 0.45f, 0.28f));
            woodFloor = Look.Wood(new Color(0.45f, 0.32f, 0.22f));
            goldGlow = Build.Glow(Build.Gold, 1.2f);

            BuildAttic();
            BuildHall();
            BuildSymbolChamber();
            BuildPillarChamber();
            BuildMapChamber();
            BuildAltar();

            // corridors
            CorridorX(5, 7, 0, 2);
            CorridorX(17, 19, 0, 2);
            CorridorZ(24, 4, 6, 3);
            CorridorZ(14.5f, 4, 6, 2);
            CorridorZ(14.5f, 14, 16, 2);

            Look.Dust(transform, new Vector3(12, 1.5f, 8), new Vector3(36, 3, 28));

            Vector3 spawn;
            switch (CurrentStage.id)
            {
                case Box: spawn = new Vector3(-2, 0.05f, -1.5f); break;
                case Shadow: spawn = new Vector3(11, 0.05f, -2); break;
                case Door: spawn = new Vector3(21, 0.05f, -1); break;
                case Seq: spawn = new Vector3(24, 0.05f, 8); break;
                case MapId: spawn = new Vector3(13, 0.05f, 8); break;
                default: spawn = new Vector3(14.5f, 0.05f, 18); break;
            }
            Spawn(spawn, 0);

            // A lantern the explorer carries, so rooms are never pitch dark.
            var lantern = new GameObject("Lantern").AddComponent<Light>();
            lantern.transform.SetParent(player.transform, false);
            lantern.transform.localPosition = new Vector3(0, 2.2f, -0.4f);
            lantern.type = LightType.Point; lantern.range = 7f; lantern.intensity = 1.1f;
            lantern.color = new Color(1f, 0.82f, 0.6f);
        }

        // ================= Geometry helpers =================

        struct Gap { public float c, w; public Gap(float c, float w) { this.c = c; this.w = w; } }

        GameObject Cube(Vector3 pos, Vector3 size, Material m, string name = null) => Build.Prim(PrimitiveType.Cube, transform, pos, size, m, name: name);

        // Wall running along X at depth z, with gaps.
        void WallX(float z, float x0, float x1, float h, params Gap[] gaps)
        {
            float cur = x0;
            var list = new List<Gap>(gaps); list.Sort((a, b) => a.c.CompareTo(b.c));
            foreach (var g in list)
            {
                float end = g.c - g.w / 2;
                if (end > cur + 0.01f) Cube(new Vector3((cur + end) / 2, h / 2, z), new Vector3(end - cur, h, T), wallMat);
                if (h > 2.8f) Cube(new Vector3(g.c, (2.75f + h) / 2, z), new Vector3(g.w, h - 2.75f, T), wallMat);
                cur = g.c + g.w / 2;
            }
            if (x1 > cur + 0.01f) Cube(new Vector3((cur + x1) / 2, h / 2, z), new Vector3(x1 - cur, h, T), wallMat);
        }

        void WallZ(float x, float z0, float z1, float h, params Gap[] gaps)
        {
            float cur = z0;
            var list = new List<Gap>(gaps); list.Sort((a, b) => a.c.CompareTo(b.c));
            foreach (var g in list)
            {
                float end = g.c - g.w / 2;
                if (end > cur + 0.01f) Cube(new Vector3(x, h / 2, (cur + end) / 2), new Vector3(T, h, end - cur), wallMat);
                if (h > 2.8f) Cube(new Vector3(x, (2.75f + h) / 2, g.c), new Vector3(T, h - 2.75f, g.w), wallMat);
                cur = g.c + g.w / 2;
            }
            if (z1 > cur + 0.01f) Cube(new Vector3(x, h / 2, (cur + z1) / 2), new Vector3(T, h, z1 - cur), wallMat);
        }

        // A 10 x 8 room. The south wall stays low so the camera can see in.
        void Room(Vector2 c, Material floor, Gap[] n, Gap[] e, Gap[] s, Gap[] w)
        {
            Cube(new Vector3(c.x, -0.1f, c.y), new Vector3(10, 0.2f, 8), floor, "Floor");
            WallX(c.y + 4, c.x - 5, c.x + 5, H, n);
            WallX(c.y - 4, c.x - 5, c.x + 5, Low, s);
            WallZ(c.x + 5, c.y - 4, c.y + 4, H, e);
            WallZ(c.x - 5, c.y - 4, c.y + 4, H, w);
        }

        static Gap[] None => new Gap[0];

        void CorridorX(float x0, float x1, float z, float w)
        {
            Cube(new Vector3((x0 + x1) / 2, -0.1f, z), new Vector3(x1 - x0, 0.2f, w + 0.6f), floorMat);
            Cube(new Vector3((x0 + x1) / 2, H / 2, z + w / 2 + T / 2), new Vector3(x1 - x0, H, T), wallMat);
            Cube(new Vector3((x0 + x1) / 2, Low / 2, z - w / 2 - T / 2), new Vector3(x1 - x0, Low, T), wallMat);
        }

        void CorridorZ(float x, float z0, float z1, float w)
        {
            Cube(new Vector3(x, -0.1f, (z0 + z1) / 2), new Vector3(w + 0.6f, 0.2f, z1 - z0), floorMat);
            Cube(new Vector3(x - w / 2 - T / 2, H / 2, (z0 + z1) / 2), new Vector3(T, H, z1 - z0), wallMat);
            Cube(new Vector3(x + w / 2 + T / 2, H / 2, (z0 + z1) / 2), new Vector3(T, H, z1 - z0), wallMat);
        }

        // A gate filling a doorway. alongX = the doorway is in a wall running along X.
        Gate MakeGate(Vector3 pos, float width, bool alongX, Material m, string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(pos.x, 0, pos.z);
            var size = alongX ? new Vector3(width, 2.75f, 0.36f) : new Vector3(0.36f, 2.75f, width);
            Build.Prim(PrimitiveType.Cube, root, new Vector3(0, 1.375f, 0), size, m, name: "Slab");
            return root.gameObject.AddComponent<Gate>();
        }

        GameObject Flat(PrimitiveType t, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default)
        {
            var g = Build.Prim(t, transform, pos, scale, m, euler);
            return g;
        }

        TextMesh Words(string s, Vector3 pos, float size, Color c, Vector3 euler = default) => Build.Text(s, transform, pos, size, c, euler);

        GameObject SymbolAt(int sym, Transform parent, Vector3 localPos, float scale, Material m)
        {
            var g = Build.Symbol(Syms[sym], parent, localPos, scale, m);
            foreach (var col in g.GetComponentsInChildren<Collider>()) Destroy(col);
            return g;
        }

        void NoColliders(GameObject g) { foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c); }

        // ================= Attic: the box =================

        void BuildAttic()
        {
            Room(new Vector2(0, 0), woodFloor, None, new[] { new Gap(0, 2) }, None, None);
            AddArea(Box, new Rect(-5, -4, 10, 8));
            Look.Torch(transform, new Vector3(-2.5f, 2.2f, 3.75f));
            Look.Torch(transform, new Vector3(2.5f, 2.2f, 3.75f));

            // crates and clutter
            Cube(new Vector3(-4.1f, 0.4f, -3.0f), new Vector3(0.8f, 0.8f, 0.8f), woodMat);
            Cube(new Vector3(-3.3f, 0.3f, -3.2f), new Vector3(0.6f, 0.6f, 0.6f), woodMat);
            Cube(new Vector3(4.1f, 0.5f, 3.1f), new Vector3(1.0f, 1.0f, 1.0f), woodMat);

            // Table with the letter
            Cube(new Vector3(-3, 0.8f, 2.6f), new Vector3(1.6f, 0.1f, 0.9f), woodMat);
            foreach (var o in new[] { new Vector2(-0.7f, -0.35f), new Vector2(0.7f, -0.35f), new Vector2(-0.7f, 0.35f), new Vector2(0.7f, 0.35f) })
                Cube(new Vector3(-3 + o.x, 0.4f, 2.6f + o.y), new Vector3(0.08f, 0.8f, 0.08f), woodMat);
            var letter = Cube(new Vector3(-3, 0.86f, 2.5f), new Vector3(0.42f, 0.02f, 0.3f), Look.Parchment(Color.white), "Letter");
            Use(letter, "Read: The Letter", () => ShowNote("The Letter",
                "\"Every answer creates another question.\"\n\nBelow the words: a circle drawn from four overlapping shapes. The sign of the Chain."), 1.5f, 0.5f);

            // The box. Dots on its sides: north (under the sun) 1, east 4, south 2, west blank.
            var dark = Build.Mat(new Color(0.1f, 0.08f, 0.06f));
            Cube(new Vector3(1, 0.35f, 0.5f), new Vector3(1.1f, 0.7f, 0.8f), woodMat, "Box");
            Dots(1, new Vector3(1, 0.4f, 0.91f), Vector3.right, dark);
            Dots(4, new Vector3(1.56f, 0.4f, 0.5f), Vector3.forward, dark);
            Dots(2, new Vector3(1, 0.4f, 0.09f), Vector3.right, dark);
            boxLid = new GameObject("LidPivot").transform;
            boxLid.SetParent(transform, false);
            boxLid.localPosition = new Vector3(1, 0.7f, 0.9f);
            var lid = Build.Prim(PrimitiveType.Cube, boxLid, new Vector3(0, 0.06f, -0.42f), new Vector3(1.14f, 0.12f, 0.86f), woodMat, name: "Lid");
            NoColliders(lid);
            var sun = Build.Sun(boxLid, new Vector3(0, 0.125f, -0.12f), 0.3f, goldGlow, false);
            sun.transform.localEulerAngles = new Vector3(90, 0, 0);
            Build.Text("CLOCKWISE", boxLid, new Vector3(0, 0.125f, -0.5f), 0.012f, Build.Gold, new Vector3(90, 0, 0));
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(1, 0.5f, 0.07f), new Vector3(0.22f, 0.16f, 0.05f), Build.Mat(Build.Gold, 0.6f), name: "Padlock");

            Spot(new Vector3(1, 0, 1.55f), "Examine this side", () => ShowNote("The Box", "The side under the sun.\nOne dot is carved here."), 0.9f, 1.0f);
            Spot(new Vector3(2.2f, 0, 0.5f), "Examine this side", () => ShowNote("The Box", "Four dots are carved on this side."), 0.9f, 1.0f);
            Spot(new Vector3(-0.2f, 0, 0.5f), "Examine this side", () => ShowNote("The Box", "This side is smooth. Nothing is carved here."), 0.9f, 1.0f);
            Spot(new Vector3(1, 0, -0.45f), "Try the lock", () =>
            {
                if (Solved(Box)) { gm.Toast("The box is already open."); return; }
                AskCode("Box Lock", 3, code =>
                {
                    if (code != "142") { Wrong(Box, "The lock doesn't move."); return false; }
                    OpenBox(false);
                    gm.SolvePuzzle(Box);
                    return true;
                });
            }, 0.9f, 1.0f);

            // A statue piece lies in the attic too.
            var bowl = Flat(PrimitiveType.Cylinder, new Vector3(3.6f, 0.08f, -2.7f), new Vector3(0.5f, 0.08f, 0.5f), Look.Stone(new Color(0.7f, 0.68f, 0.62f)));
            if (!gm.HasItem("bowl_piece") && !gm.HasFlag("used_bowl")) Pickup(bowl, "bowl_piece", null); else bowl.SetActive(false);

            Shard(Box, new Vector3(-4.3f, 0.3f, 3.4f));

            g1 = MakeGate(new Vector3(5, 0, 0), 2, false, Look.Wood(new Color(0.5f, 0.33f, 0.2f)), "AtticDoor");
            Build.Prim(PrimitiveType.Cube, g1.transform, new Vector3(-0.2f, 1.1f, -0.6f), new Vector3(0.05f, 0.18f, 0.12f), Build.Mat(new Color(0.7f, 0.45f, 0.2f), 0.6f), name: "Keyhole");
            Use(g1.gameObject, "Open the door", () =>
            {
                if (gm.HasItem("bronze_key")) { gm.TakeItem("bronze_key"); gm.SetFlag("g1"); g1.Open(); gm.Toast("The bronze key turns. The door opens."); }
                else gm.Toast("Locked. There is a bronze keyhole.");
            }, 1.5f, 2.9f);

            if (Solved(Box)) OpenBox(true);
            if (gm.HasFlag("g1") || Solved(Shadow)) g1.Open(true);
        }

        void Dots(int n, Vector3 center, Vector3 along, Material m)
        {
            for (int i = 0; i < n; i++)
            {
                var p = center + along * ((i - (n - 1) / 2f) * 0.18f);
                NoColliders(Flat(PrimitiveType.Sphere, p, Vector3.one * 0.08f, m));
            }
        }

        void OpenBox(bool instant)
        {
            boxLid.localEulerAngles = new Vector3(-105, 0, 0);
            if (!instant) Sfx.Play(Sfx.Turn);
            bool doorOpen = gm.HasFlag("g1") || Solved(Shadow);
            if (bronzeKey == null && !gm.HasItem("bronze_key") && !doorOpen)
            {
                bronzeKey = Key(new Vector3(1, 0.6f, 0.5f), new Color(0.75f, 0.5f, 0.25f));
                Pickup(bronzeKey, "bronze_key", "Inside the box: a heavy BRONZE KEY.");
            }
        }

        GameObject Key(Vector3 pos, Color c)
        {
            var root = new GameObject("Key");
            root.transform.SetParent(transform, false);
            root.transform.position = pos;
            var m = Build.Glow(c, 0.6f);
            NoColliders(Build.Prim(PrimitiveType.Cylinder, root.transform, new Vector3(-0.12f, 0, 0), new Vector3(0.12f, 0.02f, 0.12f), m));
            NoColliders(Build.Prim(PrimitiveType.Cube, root.transform, new Vector3(0.05f, 0, 0), new Vector3(0.25f, 0.03f, 0.04f), m));
            NoColliders(Build.Prim(PrimitiveType.Cube, root.transform, new Vector3(0.15f, 0, -0.04f), new Vector3(0.03f, 0.03f, 0.07f), m));
            root.AddComponent<Spin>();
            return root;
        }

        // ================= Hall: the shadow =================

        void BuildHall()
        {
            Room(new Vector2(12, 0), floorMat, new[] { new Gap(14.5f, 2) }, new[] { new Gap(0, 2) }, None, new[] { new Gap(0, 2) });
            AddArea(Shadow, new Rect(7, -4, 10, 8));
            Look.Torch(transform, new Vector3(12.5f, 2.3f, 3.75f));
            Look.Torch(transform, new Vector3(16.4f, 2.3f, 3.75f));
            foreach (var x in new[] { 8.0f, 16.0f })
                Flat(PrimitiveType.Cylinder, new Vector3(x, 1.5f, -3.2f), new Vector3(0.6f, 1.5f, 0.6f), wallMat);

            // The faint sun outline on the north wall, and the light that throws shadows onto it.
            var sun = Build.Sun(transform, new Vector3(9.5f, 2.0f, 3.82f), 2.4f, Build.Glow(new Color(0.6f, 0.5f, 0.3f), 0.25f), false);
            sunOutline = sun.GetComponentInChildren<Renderer>();
            sunLine = Words("", new Vector3(9.5f, 0.95f, 3.8f), 0.03f, Build.Gold);
            var spot = new GameObject("ShadowLight").AddComponent<Light>();
            spot.transform.SetParent(transform, false);
            spot.transform.position = new Vector3(9.5f, 1.45f, 0.4f);
            spot.transform.LookAt(new Vector3(9.5f, 2.0f, 3.8f));
            spot.type = LightType.Spot; spot.spotAngle = 45; spot.range = 8; spot.intensity = 4f;
            spot.color = new Color(1f, 0.8f, 0.55f); spot.shadows = LightShadows.Soft;
            Flat(PrimitiveType.Cylinder, new Vector3(9.5f, 0.9f, 0.4f), new Vector3(0.15f, 0.9f, 0.15f), woodMat);
            NoColliders(Flat(PrimitiveType.Sphere, new Vector3(9.5f, 1.85f, 0.4f), new Vector3(0.2f, 0.28f, 0.2f), Build.Glow(new Color(1f, 0.55f, 0.15f), 3f)));

            // Pedestal
            var ped = Flat(PrimitiveType.Cylinder, new Vector3(9.5f, 0.5f, 2.3f), new Vector3(0.6f, 0.5f, 0.6f), wallMat);
            pieceHolder = new GameObject("Holder").transform;
            pieceHolder.SetParent(transform, false);
            pieceHolder.position = new Vector3(9.5f, 1.35f, 2.3f);
            pedestal = Use(ped, "Place a piece on the pedestal", UsePedestal, 1.5f, 1.4f);

            // Statue pieces
            var crownPick = MakeCrown(transform);
            crownPick.position = new Vector3(16.2f, 0.25f, 3.2f);
            crownPick.localEulerAngles = new Vector3(0, 0, 0);
            if (!gm.HasItem("crown_piece") && !gm.HasFlag("crown_placed") && !Solved(Shadow)) Pickup(crownPick.gameObject, "crown_piece", null);
            else crownPick.gameObject.SetActive(false);

            var hand = new GameObject("Hand");
            hand.transform.SetParent(transform, false);
            hand.transform.position = new Vector3(8.1f, 0.15f, -1.6f);
            var stoneM = Look.Stone(new Color(0.7f, 0.68f, 0.62f));
            NoColliders(Build.Prim(PrimitiveType.Cube, hand.transform, Vector3.zero, new Vector3(0.3f, 0.12f, 0.3f), stoneM));
            for (int i = 0; i < 4; i++) NoColliders(Build.Prim(PrimitiveType.Cube, hand.transform, new Vector3(-0.11f + i * 0.075f, 0, 0.25f), new Vector3(0.05f, 0.06f, 0.22f), stoneM));
            if (!gm.HasItem("hand_piece") && !gm.HasFlag("used_hand")) Pickup(hand, "hand_piece", null); else hand.SetActive(false);

            Shard(Shadow, new Vector3(16.3f, 0.3f, -3.4f));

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
                    gm.Toast("The crown's shadow falls on the wall. Turn it.");
                }
                else Wrong(Shadow, "Its shadow is nothing like the sun.");
            });
        }

        void SetShadowSolved(bool instant)
        {
            Build.SetGlow(sunOutline, Build.Gold, 2f);
            foreach (var r in sunOutline.transform.parent.GetComponentsInChildren<Renderer>()) Build.SetGlow(r, Build.Gold, 2f);
            sunLine.text = Loc.Shape(Loc.Arabic ? "«" + Loc.T("Seven lights for the first answer") + "»" : "\"Seven lights for the first answer.\"");
            pedestal.prompt = "Look at the sun";
            g2.Open(instant);
        }

        // ================= Symbol chamber: the great door =================

        void BuildSymbolChamber()
        {
            Room(new Vector2(24, 0), floorMat, new[] { new Gap(24, 3) }, None, None, new[] { new Gap(0, 2) });
            AddArea(Door, new Rect(19, -4, 10, 8));
            Look.Torch(transform, new Vector3(22.0f, 2.4f, 3.75f));
            Look.Torch(transform, new Vector3(26.0f, 2.4f, 3.75f));

            g3 = MakeGate(new Vector3(24, 0, 4), 3, true, Look.Stone(new Color(0.4f, 0.37f, 0.35f)), "GreatDoor");
            var wheelMat = Build.Mat(new Color(0.25f, 0.22f, 0.2f));
            string[] which = { "Turn the left wheel", "Turn the middle wheel", "Turn the right wheel" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                float x = 23f + i;
                Build.Prim(PrimitiveType.Cylinder, g3.transform, new Vector3(x - 24, 1.6f, -0.2f), new Vector3(0.8f, 0.04f, 0.8f), wheelMat, new Vector3(90, 0, 0), "Wheel" + i);
                wheelSym[i] = new GameObject("Sym").transform;
                wheelSym[i].SetParent(g3.transform, false);
                wheelSym[i].localPosition = new Vector3(x - 24, 1.6f, -0.26f);
                wheelLabel[i] = Build.Text("", g3.transform, new Vector3(x - 24, 1.05f, -0.2f), 0.014f, Build.Gold);
                Spot(new Vector3(x, 0, 3.15f), which[i], () => TurnWheel(k), 0.75f, 2.4f);
            }
            ShowWheels();

            // The three lines carved beside the door
            var faint = new Color(0.85f, 0.75f, 0.5f);
            Cube(new Vector3(20.8f, 1.6f, 3.82f), new Vector3(1.9f, 1.2f, 0.05f), Look.Stone(new Color(0.5f, 0.46f, 0.4f)));
            Words("Only the light you found may begin.\nThe one who sees stands between.\nThe night closes the path.", new Vector3(20.8f, 1.6f, 3.78f), 0.011f, faint);
            Spot(new Vector3(20.8f, 0, 3.1f), "Read the inscription", () => ShowNote("The Inscription",
                "\"Only the light you found may begin.\"\n\"The one who sees stands between.\"\n\"The night closes the path.\""), 0.9f, 2.4f);

            // Carvings: moon phases and the eye (right of the door), the cracked star (east wall)
            for (int i = 0; i < 3; i++)
                NoColliders(Flat(PrimitiveType.Cylinder, new Vector3(27.0f, 2.4f - i * 0.5f, 3.83f), new Vector3(0.3f, 0.02f, 0.3f), Build.Glow(new Color(0.75f, 0.8f, 1f), 0.2f + i * 0.5f), new Vector3(90, 0, 0)));
            Words("I  II  III", new Vector3(27.0f, 1.0f, 3.8f), 0.012f, faint);
            SymbolAt(1, transform, new Vector3(28.2f, 2.0f, 3.8f), 0.6f, Build.Mat(new Color(0.8f, 0.75f, 0.6f)));
            Spot(new Vector3(27.6f, 0, 3.1f), "Examine the carvings", () => ShowNote("Carvings",
                "A moon carved in three phases: I, II, III.\n\nNext to it, an eye with a single pupil."), 1.0f, 2.4f);

            var starRoot = new GameObject("CrackedStar").transform;
            starRoot.SetParent(transform, false);
            starRoot.position = new Vector3(28.8f, 1.8f, 0);
            starRoot.localEulerAngles = new Vector3(0, 90, 0);
            var star = SymbolAt(3, starRoot, Vector3.zero, 1.0f, Build.Mat(new Color(0.8f, 0.75f, 0.6f)));
            Destroy(star.transform.GetChild(0).gameObject); // the broken point
            Spot(new Vector3(28.0f, 0, 0), "Examine the cracked star", () => ShowNote("The Cracked Star",
                "A star with five points. One point has broken off, and it is nowhere to be seen."), 1.0f, 2.2f);

            Shard(Door, new Vector3(28.3f, 0.3f, -3.3f));

            if (Solved(Door)) { wheel[0] = 0; wheel[1] = 1; wheel[2] = 2; ShowWheels(); g3.Open(true); }
        }

        void ShowWheels()
        {
            for (int i = 0; i < 3; i++)
            {
                foreach (Transform c in wheelSym[i]) Destroy(c.gameObject);
                SymbolAt(wheel[i], wheelSym[i], Vector3.zero, 0.55f, goldGlow);
                wheelLabel[i].text = Loc.Shape(Loc.T(SymNames[wheel[i]]));
            }
        }

        void TurnWheel(int i)
        {
            if (Solved(Door)) return;
            wheel[i] = (wheel[i] + 1) % 4;
            ShowWheels();
            Sfx.Play(Sfx.Turn);
            if (wheel[i] == 3) gm.Toast("The cracked Star slips out of place. It will not lock.");
            if (wheel[0] == 0 && wheel[1] == 1 && wheel[2] == 2)
            {
                g3.Open();
                gm.SolvePuzzle(Door);
            }
        }

        // ================= Pillar chamber: the sequence =================

        void BuildPillarChamber()
        {
            Room(new Vector2(24, 10), floorMat, None, None, new[] { new Gap(24, 3) }, None);
            AddArea(Seq, new Rect(19, 6, 10, 8));
            Look.Torch(transform, new Vector3(19.6f, 2.3f, 13.75f));
            Look.Torch(transform, new Vector3(28.4f, 2.3f, 13.75f));

            Words("\"Every answer creates another question.\"", new Vector3(24, 2.75f, 13.8f), 0.022f, new Color(0.85f, 0.72f, 0.5f));
            string[] labels = { "", "13", "25", "49", "?" };
            for (int i = 0; i < 5; i++)
            {
                float x = 20.5f + i * 1.75f;
                Flat(PrimitiveType.Cylinder, new Vector3(x, 1.2f, 13.0f), new Vector3(0.7f, 1.2f, 0.7f), wallMat);
                if (i == 0) Build.Sun(transform, new Vector3(x, 1.9f, 12.6f), 0.55f, goldGlow, false);
                else Words(labels[i], new Vector3(x, 1.9f, 12.62f), 0.05f, Build.Gold);
            }
            Spot(new Vector3(24, 0, 12.0f), "Examine the pillars", () => ShowNote("Five Pillars",
                "Five pillars, carved in order:\n\nthe Sun   ·   13   ·   25   ·   49   ·   ?"), 1.2f, 2.6f);

            // Floor dial
            var dial = Flat(PrimitiveType.Cylinder, new Vector3(24, 0.03f, 9.6f), new Vector3(1.4f, 0.03f, 1.4f), Look.Stone(new Color(0.55f, 0.5f, 0.42f)));
            Words("? ?", new Vector3(24, 0.07f, 9.6f), 0.03f, Build.Gold, new Vector3(90, 0, 0));
            Use(dial, "Turn the floor dial", () =>
            {
                if (Solved(Seq)) { gm.Toast("The dial is locked at 97."); return; }
                AskCode("Floor Dial", 2, code =>
                {
                    if (code != "97") { Wrong(Seq, code == "00" ? "The dial will not turn to zero." : "The chain breaks after 49."); return false; }
                    OpenChest(false);
                    gm.SolvePuzzle(Seq);
                    gm.Toast("The chest opens. Inside: the SILVER KEY. \"Open what remembers.\"", 4f);
                    return true;
                });
            }, 1.3f, 0.6f);

            // Chest
            Cube(new Vector3(21, 0.3f, 9), new Vector3(0.9f, 0.6f, 0.6f), woodMat);
            chestLid = new GameObject("ChestLid").transform;
            chestLid.SetParent(transform, false);
            chestLid.localPosition = new Vector3(21, 0.6f, 9.3f);
            NoColliders(Build.Prim(PrimitiveType.Cube, chestLid, new Vector3(0, 0.05f, -0.3f), new Vector3(0.94f, 0.1f, 0.64f), woodMat));
            Spot(new Vector3(21, 0, 8.2f), "Open the chest", () => gm.Toast(Solved(Seq) ? "The chest is empty now." : "The chest is locked tight. Something else must open it."), 0.9f, 1.0f);

            Shard(Seq, new Vector3(28.5f, 0.3f, 13.4f));
            if (Solved(Seq)) OpenChest(true);
        }

        void OpenChest(bool instant)
        {
            chestLid.localEulerAngles = new Vector3(-100, 0, 0);
            if (!instant) Sfx.Play(Sfx.Turn);
        }

        // ================= Map chamber: the rings =================

        void BuildMapChamber()
        {
            Room(new Vector2(12, 10), floorMat, new[] { new Gap(14.5f, 2) }, None, new[] { new Gap(14.5f, 2) }, None);
            AddArea(MapId, new Rect(7, 6, 10, 8));
            Look.Torch(transform, new Vector3(16.4f, 2.3f, 13.75f));

            // The map on the north wall
            Cube(new Vector3(10, 1.9f, 13.82f), new Vector3(4.6f, 2.2f, 0.05f), Look.Parchment(new Color(0.95f, 0.9f, 0.78f)));
            Words("THE TEMPLE", new Vector3(10, 2.8f, 13.78f), 0.022f, new Color(0.35f, 0.22f, 0.1f));
            var ink = Build.Mat(new Color(0.35f, 0.22f, 0.1f));
            Vector3[] node = { new Vector3(8.4f, 2.3f, 13.78f), new Vector3(9.5f, 1.4f, 13.78f), new Vector3(10.6f, 2.2f, 13.78f), new Vector3(11.6f, 1.3f, 13.78f) };
            string[] nums = { "7", "1", "3", "5" };
            for (int i = 0; i < 4; i++)
            {
                if (i < 3)
                {
                    var a = node[i]; var b = node[i + 1];
                    var d = b - a;
                    NoColliders(Flat(PrimitiveType.Cube, (a + b) / 2 + new Vector3(0, 0, 0.01f), new Vector3(d.magnitude, 0.03f, 0.01f), ink, new Vector3(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg)));
                }
                NoColliders(Flat(PrimitiveType.Cylinder, node[i] + new Vector3(0, 0, -0.005f), new Vector3(0.36f, 0.01f, 0.36f), Build.Mat(new Color(0.85f, 0.78f, 0.6f)), new Vector3(90, 0, 0)));
                Words(nums[i], node[i] + new Vector3(0, 0, -0.03f), 0.03f, new Color(0.35f, 0.22f, 0.1f));
            }
            altarNode = Words("", node[3] + new Vector3(0, -0.32f, -0.03f), 0.011f, new Color(0.5f, 0.1f, 0.05f));
            Spot(new Vector3(12.6f, 0, 12.6f), "Study the map", () => ShowNote("The Map",
                "A map of the temple. A path runs through four rooms, each marked only with a number:\n\n7  →  1  →  3  →  5\n\nThe last room is not drawn. Four stone rings wait below the map."), 1.0f, 2.6f);

            // Four rings on short pillars
            var ringMat = Build.Mat(new Color(0.3f, 0.28f, 0.27f));
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                float x = 7.9f + i * 1.1f;
                Flat(PrimitiveType.Cylinder, new Vector3(x, 0.45f, 12.7f), new Vector3(0.35f, 0.45f, 0.35f), wallMat);
                NoColliders(Flat(PrimitiveType.Cylinder, new Vector3(x, 1.25f, 12.7f), new Vector3(0.7f, 0.04f, 0.7f), ringMat, new Vector3(90, 0, 0)));
                ringSym[i] = new GameObject("RingSym").transform;
                ringSym[i].SetParent(transform, false);
                ringSym[i].position = new Vector3(x, 1.25f, 12.64f);
                Words((i + 1).ToString(), new Vector3(x, 0.6f, 12.52f), 0.02f, Build.Gold);
                Spot(new Vector3(x, 0, 12.0f), Loc.T("Turn ring") + " " + (i + 1), () => TurnRing(k), 0.6f, 1.9f);
            }
            ShowRings();

            g5 = MakeGate(new Vector3(14.5f, 0, 14), 2, true, Look.Stone(new Color(0.35f, 0.33f, 0.32f)), "AltarGate");
            Use(g5.gameObject, "Examine the stone gate", () => gm.Toast("A sealed gate. The rings below the map must hold the key."), 1.4f, 2.9f);

            Shard(MapId, new Vector3(16.3f, 0.3f, 6.6f));

            if (Solved(MapId)) { for (int i = 0; i < 4; i++) ring[i] = i; ShowRings(); MapSolvedLook(); g5.Open(true); }
        }

        void ShowRings()
        {
            for (int i = 0; i < 4; i++)
            {
                foreach (Transform c in ringSym[i]) Destroy(c.gameObject);
                SymbolAt(ring[i], ringSym[i], Vector3.zero, 0.5f, goldGlow);
            }
        }

        void TurnRing(int i)
        {
            if (Solved(MapId)) return;
            ring[i] = (ring[i] + 1) % 4;
            ShowRings();
            Sfx.Play(Sfx.Turn);
            if (ring[0] == 0 && ring[1] == 1 && ring[2] == 2 && ring[3] == 3)
            {
                MapSolvedLook();
                g5.Open();
                gm.SolvePuzzle(MapId);
                gm.Toast("A gate grinds open. In the last ring you find the STAR FRAGMENT.", 4f);
            }
        }

        void MapSolvedLook() => altarNode.text = Loc.Shape(Loc.T("ALTAR OF THE CHAIN"));

        // ================= Altar: closing the chain =================

        void BuildAltar()
        {
            Room(new Vector2(12, 20), floorMat, None, None, new[] { new Gap(14.5f, 2) }, None);
            AddArea(Master, new Rect(7, 16, 10, 8));
            var moon = new GameObject("Moonlight").AddComponent<Light>();
            moon.transform.SetParent(transform, false);
            moon.transform.position = new Vector3(12, 7, 20);
            moon.transform.LookAt(new Vector3(12, 0, 21));
            moon.type = LightType.Spot; moon.spotAngle = 60; moon.range = 12; moon.intensity = 3f;
            moon.color = new Color(0.7f, 0.8f, 1f);

            Words("\"To close the chain, walk it backward.\"", new Vector3(12, 2.7f, 23.8f), 0.022f, new Color(0.85f, 0.75f, 0.5f));
            Flat(PrimitiveType.Cylinder, new Vector3(12, 0.5f, 21), new Vector3(2.4f, 0.5f, 2.4f), Look.Stone(new Color(0.55f, 0.5f, 0.45f)));

            // The lock: four symbols, read right to left
            var lockStone = Cube(new Vector3(11.0f, 1.15f, 20.3f), new Vector3(0.9f, 0.3f, 0.4f), Look.Stone(new Color(0.4f, 0.37f, 0.35f)));
            NoColliders(lockStone);
            int[] order = { 3, 2, 1, 0 }; // STAR MOON EYE SUN
            for (int i = 0; i < 4; i++)
                SymbolAt(order[i], transform, new Vector3(10.7f + i * 0.2f, 1.15f, 20.08f), 0.18f, goldGlow);
            Spot(new Vector3(11.0f, 0, 19.2f), "Turn the altar lock", () =>
            {
                if (gm.HasFlag("altar_lock") || Solved(Master)) { gm.Toast("The lock has already sunk into the altar."); return; }
                AskCode("Altar Lock", 4, code =>
                {
                    if (code != "5317") { Wrong(Master, "The altar does not answer."); return false; }
                    gm.SetFlag("altar_lock");
                    lockStone.SetActive(false);
                    Sfx.Play(Sfx.Turn);
                    gm.Toast("The lock sinks into the altar. The broken star waits.");
                    return true;
                });
            }, 0.9f, 1.6f);

            // The broken star on the altar top
            var starRoot = new GameObject("AltarStar").transform;
            starRoot.SetParent(transform, false);
            starRoot.position = new Vector3(12.8f, 1.03f, 21);
            starRoot.localEulerAngles = new Vector3(90, 0, 0);
            var star = SymbolAt(3, starRoot, Vector3.zero, 1.1f, Build.Mat(new Color(0.75f, 0.7f, 0.6f)));
            starGap = star.transform.GetChild(0).GetComponent<Renderer>();
            starGap.enabled = false;
            Spot(new Vector3(12.9f, 0, 19.2f), "Use the broken star", () =>
            {
                if (Solved(Master)) { gm.Toast("The chain is closed."); return; }
                if (!gm.HasFlag("altar_lock")) { gm.Toast("A stone lock still covers the star."); return; }
                if (!gm.HasItem("star_fragment")) { gm.Toast("One point of the star is missing."); return; }
                AskItem("Use which item?", new[] { "star_fragment", "bronze_key", "silver_key", "crown_piece", "hand_piece", "bowl_piece" }, item =>
                {
                    if (item != "star_fragment") { Wrong(Master, "It doesn't fit."); return; }
                    gm.TakeItem("star_fragment");
                    StarWhole();
                    gm.SolvePuzzle(Master);
                });
            }, 0.9f, 1.6f);

            if (Solved(Master)) { lockStone.SetActive(false); StarWhole(); }
            else if (gm.HasFlag("altar_lock")) lockStone.SetActive(false);
        }

        void StarWhole()
        {
            starGap.enabled = true;
            foreach (var r in starGap.transform.parent.GetComponentsInChildren<Renderer>()) Build.SetGlow(r, new Color(1f, 0.6f, 0.2f), 2.5f);
        }

        protected override string ItemText(string item)
        {
            switch (item)
            {
                case "bronze_key": return "A heavy bronze key, found in the box.";
                case "silver_key": return "Engraved on it: \"Open what remembers.\"";
                case "star_fragment": return "A small stone point. It looks broken off something bigger.";
                case "crown_piece": return "A stone crown with five spikes along one edge.";
                case "hand_piece": return "A stone hand with spread fingers.";
                case "bowl_piece": return "A shallow stone bowl.";
                case "chapter2_key": return "It opens the way to the Sunken Temple.";
                case "first_link": return "Rare artifact: the first link of the Chain.";
                default: return "";
            }
        }
    }
}
