using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // Chapter 3: the Silent Library, a walkable level around one hub.
    //
    //                     Vault (0,20)
    //                         |
    //                  Observatory (0,10)
    //                         |
    //   Scriptorium (-12,0) -- Reading Room (0,0) -- Stacks (12,0)
    //
    // The library "remembers what both Temples forgot": its locks use the Chapter 1 symbol numbers
    // (Sun 7, Eye 1, Moon 3, Star 5) and the Chapter 2 gem numbers (Topaz 3, Sapphire 4, Ruby 5, Emerald 9).
    //   1. Reading Room: shelve the four gem books from smallest to greatest. The way to the Stacks opens.
    //   2. Stacks: three clue cards lead to one book (Star shelf, volume IV). The way to the Scriptorium opens.
    //   3. Scriptorium: light only the Topaz and Emerald lamps; the silent book shows four symbols (3751, the drawer).
    //   4. Observatory: set the bronze moon, turn the linked rings to match the star chart.
    //   5. Vault: each stele pairs a symbol and a gem; the differences (4324) open the book. Write on its last page.
    public class LibraryLevel : ExploreLevel
    {
        const string Reading = "c3_p0_reading", Stacks = "c3_p1_stacks", Scribe = "c3_p2_scriptorium", Stars = "c3_p3_observatory", Final = "c3_final";
        static readonly Color InkColor = new Color(0.3f, 0.18f, 0.08f), Carved = new Color(0.9f, 0.8f, 0.55f);
        static readonly string[] Roman = { "I", "II", "III", "IV", "V" };

        Gate gateStacks, gateScribe, gateStars, gateVault;
        Material parchment, gateMat;
        Material[] spines;

        protected override void BuildLevel()
        {
            wallMat = Look.Stone(new Color(0.5f, 0.45f, 0.42f), 2f);
            floorMat = Look.Stone(new Color(0.4f, 0.36f, 0.34f), 3f);
            woodMat = Look.Wood(new Color(0.5f, 0.32f, 0.18f));
            woodFloor = Look.Wood(new Color(0.42f, 0.28f, 0.18f));
            woodFloor.mainTextureScale = new Vector2(6, 2);
            goldGlow = Build.Glow(Build.Gold, 1.2f);
            parchment = Look.Parchment(new Color(0.95f, 0.9f, 0.78f));
            gateMat = Look.Wood(new Color(0.3f, 0.17f, 0.1f));
            spines = new[] { MakeSpines(11), MakeSpines(23), MakeSpines(47) };

            BuildReadingRoom();
            BuildStacks();
            BuildScriptorium();
            BuildObservatory();
            BuildVault();

            CorridorX(5, 7, 0, 2);
            CorridorX(-7, -5, 0, 2);
            CorridorZ(0, 4, 6, 2);
            CorridorZ(0, 14, 16, 2);

            Look.Dust(transform, new Vector3(0, 1.5f, 8), new Vector3(36, 3, 30));

            Vector3 spawn = new Vector3(0, 0.05f, -2.6f);
            float yaw = 0;
            switch (CurrentStage.id)
            {
                case Stacks: spawn = new Vector3(8, 0.05f, 0); yaw = 90; break;
                case Scribe: spawn = new Vector3(-8, 0.05f, 0); yaw = -90; break;
                case Stars: spawn = new Vector3(0, 0.05f, 6.5f); break;
                case Final: spawn = new Vector3(0, 0.05f, 17); break;
            }
            Spawn(spawn, yaw);
            Lantern();
        }

        // ================= Library pieces =================

        // One texture of book spines, so a full shelf costs a handful of cubes.
        static Material MakeSpines(int seed)
        {
            const int w = 256, h = 64;
            var rnd = new System.Random(seed);
            Color[] cols = { new Color(0.4f, 0.13f, 0.1f), new Color(0.12f, 0.2f, 0.32f), new Color(0.14f, 0.28f, 0.18f), new Color(0.42f, 0.3f, 0.14f), new Color(0.26f, 0.16f, 0.26f), new Color(0.3f, 0.27f, 0.24f) };
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            int x = 0;
            while (x < w)
            {
                int bw = 9 + rnd.Next(12), top = h - rnd.Next(16);
                var c = cols[rnd.Next(cols.Length)] * (0.8f + (float)rnd.NextDouble() * 0.5f);
                bool bands = rnd.Next(3) > 0;
                for (int i = 0; i < bw && x < w; i++, x++)
                    for (int y = 0; y < h; y++)
                    {
                        bool gap = i == 0 || y >= top;
                        var p = gap ? new Color(0.03f, 0.02f, 0.02f) : bands && (y == 12 || y == 13 || y == top - 9) ? Build.Gold : c * (0.7f + 0.3f * Mathf.Sin(Mathf.PI * i / bw));
                        p.a = 1;
                        t.SetPixel(x, y, p);
                    }
            }
            t.Apply(true);
            var m = Build.Mat(Color.white, 0.1f);
            m.mainTexture = t;
            return m;
        }

        // A bookshelf whose front faces local -Z. emptyRow leaves one row free for special books.
        Transform Shelf(Vector3 pos, float yaw, float w = 2.4f, int emptyRow = -1)
        {
            var root = new GameObject("Shelf").transform;
            root.SetParent(transform, false);
            root.localPosition = pos;
            root.localEulerAngles = new Vector3(0, yaw, 0);
            Build.Prim(PrimitiveType.Cube, root, new Vector3(0, 1.3f, 0.1f), new Vector3(w, 2.6f, 0.3f), woodMat, name: "ShelfBody");
            for (int s = -1; s <= 1; s += 2)
                Build.Prim(PrimitiveType.Cube, root, new Vector3(s * (w / 2 - 0.03f), 1.3f, -0.06f), new Vector3(0.06f, 2.6f, 0.44f), woodMat, name: "ShelfSide");
            for (int r = 0; r <= 4; r++)
                NoColliders(Build.Prim(PrimitiveType.Cube, root, new Vector3(0, 0.1f + 0.6f * r, -0.06f), new Vector3(w, 0.06f, 0.44f), woodMat, name: "Plank"));
            for (int r = 0; r < 4; r++)
                if (r != emptyRow)
                    NoColliders(Build.Prim(PrimitiveType.Cube, root, new Vector3(0, 0.36f + 0.6f * r, -0.08f), new Vector3(w - 0.14f, 0.46f, 0.3f), spines[(r + (int)Mathf.Abs(pos.x * 3 + pos.z)) % 3], name: "Books"));
            return root;
        }

        // A lamp hanging from a beam across the room.
        void HangingLamp(Vector2 at, float intensity)
        {
            NoColliders(Cube(new Vector3(at.x, 3.05f, at.y), new Vector3(10, 0.18f, 0.22f), woodMat, "Beam"));
            NoColliders(Cube(new Vector3(at.x, 2.82f, at.y), new Vector3(0.03f, 0.4f, 0.03f), Build.Mat(Build.DarkStone), "Chain"));
            NoColliders(Build.Prim(PrimitiveType.Sphere, transform, new Vector3(at.x, 2.58f, at.y), new Vector3(0.26f, 0.2f, 0.26f), Build.Glow(new Color(1f, 0.75f, 0.4f), 2f), name: "HangingLamp"));
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.localPosition = new Vector3(at.x, 2.4f, at.y);
            l.type = LightType.Point; l.range = 9f; l.intensity = intensity; l.color = new Color(1f, 0.8f, 0.55f);
        }

        void Plaque(string s, Vector3 pos, float size, float yaw = 0) => Words(s, pos, size, Carved, new Vector3(0, yaw, 0));

        static string BookItem(int gem) => "lib_book_" + gem;

        GameObject Book(Vector3 pos, Color c, Vector3 euler = default, float glow = 0.35f)
        {
            var root = new GameObject("Book");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = pos;
            root.transform.localEulerAngles = euler;
            Build.Prim(PrimitiveType.Cube, root.transform, Vector3.zero, new Vector3(0.1f, 0.42f, 0.32f), Build.Glow(c, glow), name: "Cover");
            NoColliders(Build.Prim(PrimitiveType.Cube, root.transform, new Vector3(0, 0, 0.012f), new Vector3(0.07f, 0.4f, 0.32f), parchment, name: "Pages"));
            NoColliders(Build.Prim(PrimitiveType.Cube, root.transform, new Vector3(0, 0.1f, 0), new Vector3(0.105f, 0.03f, 0.325f), goldGlow, name: "Band"));
            return root;
        }

        Gate Door(Vector3 pos, bool alongX, string name, bool open)
        {
            var g = MakeGate(pos, 2, alongX, gateMat, name);
            foreach (var y in new[] { 0.6f, 2.1f })
                NoColliders(Build.Prim(PrimitiveType.Cube, g.transform, new Vector3(0, y, 0), alongX ? new Vector3(2, 0.12f, 0.4f) : new Vector3(0.4f, 0.12f, 2), Build.Mat(new Color(0.5f, 0.38f, 0.2f), 0.5f)));
            Use(g.gameObject, "Examine the library door", () => gm.Toast("No keyhole. The library opens its own doors."), 1.5f, 2.0f);
            if (open) g.Open(true);
            return g;
        }

        // ================= 1. Reading Room =================

        // Right order on the stand: Topaz 3, Sapphire 4, Ruby 5, Emerald 9.
        static readonly int[] ShelfAnswer = { Gems.Wind, Gems.Water, Gems.Fire, Gems.Earth };
        readonly int[] stand = { -1, -1, -1, -1 };
        readonly GameObject[] standBook = new GameObject[4];
        readonly Interactable[] standSpot = new Interactable[4];
        static float StandX(int i) => -4.0f + i * 0.72f;

        void BuildReadingRoom()
        {
            Room(new Vector2(0, 0), woodFloor, new[] { new Gap(0, 2) }, new[] { new Gap(0, 2) }, None, new[] { new Gap(0, 2) });
            AddArea(Reading, new Rect(-5, -4, 10, 8));
            Look.Torch(transform, new Vector3(-1.4f, 2.2f, 3.75f));
            Look.Torch(transform, new Vector3(1.4f, 2.2f, 3.75f));

            gateStacks = Door(new Vector3(5, 0, 0), false, "StacksDoor", Solved(Reading));
            gateScribe = Door(new Vector3(-5, 0, 0), false, "ScribeDoor", Solved(Stacks));
            gateStars = Door(new Vector3(0, 0, 4), true, "StarsDoor", Solved(Scribe));
            HangingLamp(new Vector2(0, 0), 1.5f);
            Plaque("THE SILENT LIBRARY", new Vector3(0, 2.88f, 3.8f), 0.018f);

            // The entrance, shut behind the player
            Cube(new Vector3(0, 1.3f, -3.8f), new Vector3(1.8f, 2.6f, 0.1f), gateMat, "Entrance");
            Spot(new Vector3(0, 0, -3.4f), "Examine the entrance", () => gm.Toast("The entrance closed behind you. The only way out is through."), 0.9f, 1.6f);

            Shelf(new Vector3(3.1f, 0, 3.6f), 0, 2.6f);
            Shelf(new Vector3(-2.7f, 0, -3.6f), 180);
            Shelf(new Vector3(2.7f, 0, -3.6f), 180);
            Shelf(new Vector3(4.6f, 0, 2.4f), 90);
            Shelf(new Vector3(-4.6f, 0, -2.2f), -90);

            // The empty stand
            Cube(new Vector3(-2.95f, 0.5f, 3.45f), new Vector3(3.2f, 1.0f, 0.6f), woodMat, "Stand");
            Plaque("\"The Heart remembers.\nShelve it from least to greatest.\"", new Vector3(-2.95f, 2.3f, 3.8f), 0.02f);
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                Plaque(Roman[i], new Vector3(StandX(i), 0.75f, 3.13f), 0.025f);
                standSpot[i] = Spot(new Vector3(StandX(i), 0, 2.8f), Loc.T("Shelf space") + " " + Roman[i], () => UseStand(k), 0.8f, 1.75f);
            }

            // Reading table and lectern
            Cube(new Vector3(2.3f, 0.72f, -1.2f), new Vector3(1.7f, 0.1f, 0.9f), woodMat, "Table");
            Cube(new Vector3(2.3f, 0.35f, -1.2f), new Vector3(1.3f, 0.7f, 0.6f), woodMat, "TableLegs");
            NoColliders(Cube(new Vector3(2.7f, 0.79f, -1.2f), new Vector3(0.5f, 0.02f, 0.4f), parchment, "Paper"));
            Use(Cube(new Vector3(2.75f, 0.81f, -1.2f), new Vector3(0.4f, 0.02f, 0.32f), parchment, "Letter"), "Read the librarian's note", () => ShowNote("The Librarian's Note",
                "\"Four books fell when the Heart was taken from the sea. Each is bound in the colour of one of its parts, and each remembers that part's number.\n\nPut them back in their place, and the library will let you in.\""), 1.5f, 0.5f);
            Cube(new Vector3(-2.2f, 0.5f, -0.6f), new Vector3(0.4f, 1.0f, 0.4f), woodMat, "Lectern");
            Cube(new Vector3(3.5f, 0.25f, 2.7f), new Vector3(0.5f, 0.5f, 0.5f), woodMat, "Stool");

            if (Solved(Reading))
            {
                for (int i = 0; i < 4; i++) { stand[i] = ShelfAnswer[i]; ShowStand(i); standSpot[i].on = false; }
            }
            else
            {
                var flat = new Vector3(0, 30, 90);
                LooseBook(Gems.Wind, new Vector3(1.8f, 0.83f, -1.2f), flat);
                LooseBook(Gems.Water, new Vector3(-2.2f, 1.06f, -0.6f), flat);
                LooseBook(Gems.Fire, new Vector3(-3.9f, 0.06f, -3.0f), flat);
                LooseBook(Gems.Earth, new Vector3(3.5f, 0.56f, 2.7f), flat);
            }
            Shard(Reading, new Vector3(4.5f, 0.3f, -3.0f));
        }

        void LooseBook(int gem, Vector3 pos, Vector3 euler)
        {
            if (gm.HasItem(BookItem(gem))) return;
            Pickup(Book(pos, Gems.Colors[gem], euler), BookItem(gem), null);
        }

        void ShowStand(int i)
        {
            if (standBook[i] != null) Destroy(standBook[i]);
            standBook[i] = stand[i] < 0 ? null : Book(new Vector3(StandX(i), 1.21f, 3.35f), Gems.Colors[stand[i]]);
        }

        // Books stay in the bag until the order is right, so leaving the room half done loses nothing.
        void UseStand(int i)
        {
            if (Solved(Reading)) return;
            if (stand[i] >= 0) { stand[i] = -1; ShowStand(i); Sfx.Play(Sfx.Turn); return; }
            var free = new List<string>();
            for (int g = 0; g < 4; g++) if (System.Array.IndexOf(stand, g) < 0) free.Add(BookItem(g));
            AskItem("Shelve which book?", free, item =>
            {
                stand[i] = int.Parse(item.Substring("lib_book_".Length));
                ShowStand(i);
                Sfx.Play(Sfx.Turn);
                CheckStand();
            });
        }

        void CheckStand()
        {
            bool right = true;
            for (int i = 0; i < 4; i++)
            {
                if (stand[i] < 0) return;
                right &= stand[i] == ShelfAnswer[i];
            }
            if (!right)
            {
                for (int i = 0; i < 4; i++) { stand[i] = -1; ShowStand(i); }
                Wrong(Reading, "The stand pushes the books out again.");
                return;
            }
            for (int i = 0; i < 4; i++) { gm.TakeItem(BookItem(i)); standSpot[i].on = false; }
            Juice.Burst(new Vector3(-2.9f, 1.4f, 3.2f), Build.Gold, 60);
            gateStacks.Open();
            gm.SolvePuzzle(Reading);
            gm.Toast("The books settle into place. The door to the east opens.", 4f);
        }

        // ================= 2. Stacks =================

        void BuildStacks()
        {
            Room(new Vector2(12, 0), woodFloor, None, None, None, new[] { new Gap(0, 2) });
            AddArea(Stacks, new Rect(7, -4, 10, 8));
            Look.Torch(transform, new Vector3(12, 2.2f, 3.75f));
            Look.Torch(transform, new Vector3(16.75f, 2.2f, 1.6f));
            HangingLamp(new Vector2(12, 0), 1.4f);
            Plaque("\"Where does a library hide a book? Among books.\"", new Vector3(16.8f, 2.5f, 0), 0.024f, 90);

            SymbolShelf(0, "Look closer: Shelf of the Sun", new Vector3(9.3f, 0, 3.6f), 0);
            SymbolShelf(1, "Look closer: Shelf of the Eye", new Vector3(14.7f, 0, 3.6f), 0);
            SymbolShelf(2, "Look closer: Shelf of the Moon", new Vector3(9.3f, 0, -3.6f), 180);
            SymbolShelf(3, "Look closer: Shelf of the Star", new Vector3(14.7f, 0, -3.6f), 180);

            // Three clue cards
            Cube(new Vector3(16.5f, 0.55f, 0), new Vector3(0.6f, 1.1f, 1.4f), woodMat, "Catalogue");
            Card(new Vector3(16.4f, 1.11f, 0), "Read the catalogue card", "Catalogue Card",
                "THE SILENT BOOK\n\nWritten after dark, so it was never shelved by daylight.\nWritten in secret, so it was never shelved under a watching eye.");
            Cube(new Vector3(12, 0.4f, 0), new Vector3(1.0f, 0.8f, 1.0f), woodMat, "StacksTable");
            Card(new Vector3(12, 0.82f, 0), "Read the borrowing slip", "Borrowing Slip",
                "\"Two shelves are left, and I know which. Of the two, take the symbol that counts higher.\n\nThe old Temple taught me to count.\"");
            Card(new Vector3(7.8f, 0.02f, 2.9f), "Read the torn page", "Torn Page",
                "\"...and for the volume, I took the number of the book's own symbol, less one for the eye that never read it.\"");

            Shard(Stacks, new Vector3(16.5f, 0.3f, 3.4f));
        }

        void Card(Vector3 pos, string prompt, string title, string text) =>
            Use(Cube(pos, new Vector3(0.4f, 0.02f, 0.3f), parchment, "Card"), prompt, () => ShowNote(title, text), 1.4f, 0.5f);

        void SymbolShelf(int sym, string prompt, Vector3 pos, float yaw)
        {
            var root = Shelf(pos, yaw, 2.4f, 2);
            NoColliders(Build.Prim(PrimitiveType.Cube, root, new Vector3(0, 2.76f, 0.05f), new Vector3(0.6f, 0.44f, 0.08f), woodMat, name: "Crest"));
            SymbolAt(sym, root, new Vector3(0, 2.76f, -0.02f), 0.45f, goldGlow);
            var cover = Build.Mat(new Color(0.35f, 0.12f, 0.1f), 0.3f);
            for (int v = 0; v < 5; v++)
            {
                float x = (v - 2) * 0.42f;
                Build.Prim(PrimitiveType.Cube, root, new Vector3(x, 1.56f, -0.1f), new Vector3(0.28f, 0.46f, 0.32f), cover, name: "Vol" + v);
                Build.Text(Roman[v], root, new Vector3(x, 1.58f, -0.28f), 0.022f, Build.Gold);
            }
            var eye = root.TransformPoint(new Vector3(0, 1.75f, -2.1f));
            var look = root.TransformPoint(new Vector3(0, 1.85f, 0));
            Spot(root.TransformPoint(new Vector3(0, 0, -0.8f)), prompt, () => OpenInspect(new Inspect
            {
                title = prompt.Substring("Look closer: ".Length),
                eyes = new[] { eye }, looks = new[] { look },
                tap = part => { if (part.StartsWith("Vol")) PullBook(sym, part[3] - '0'); },
            }), 1.5f, 1.2f);
        }

        void PullBook(int sym, int vol)
        {
            if (Solved(Stacks)) { gm.Toast("The silent book is already yours."); return; }
            if (sym != 3 || vol != 3) { Wrong(Stacks, "An ordinary book. You put it back."); return; }
            CloseInspect();
            gateScribe.Open();
            gm.SolvePuzzle(Stacks);
            gm.Toast("Every page is blank. Far behind you, the western door opens.", 4f);
        }

        // ================= 3. Scriptorium =================

        // The page reads Moon, Sun, Star, Eye: 3 7 5 1.
        static readonly int[] PageSyms = { 2, 0, 3, 1 };
        readonly bool[] lamp = { true, true, false, false }; // by gem: the Sapphire and Ruby lamps start lit
        readonly Renderer[] lampGlass = new Renderer[4];
        readonly Light[] lampLight = new Light[4];
        readonly GameObject[] pageSym = new GameObject[4];
        GameObject page, deskBook;
        TextMesh pageText;

        void BuildScriptorium()
        {
            Room(new Vector2(-12, 0), woodFloor, None, new[] { new Gap(0, 2) }, None, None);
            AddArea(Scribe, new Rect(-17, -4, 10, 8));
            HangingLamp(new Vector2(-12, -0.5f), 0.7f);
            Plaque("\"Put out the sea. Put out the fire.\nRead by what remains.\"", new Vector3(-12, 2.6f, 3.8f), 0.019f);

            Shelf(new Vector3(-16.6f, 0, 0), -90);
            Shelf(new Vector3(-13.4f, 0, -3.6f), 180);
            Shelf(new Vector3(-10.6f, 0, -3.6f), 180);

            LampPost(Gems.Earth, new Vector3(-14.6f, 0, 2.8f));
            LampPost(Gems.Wind, new Vector3(-9.4f, 0, 2.8f));
            LampPost(Gems.Water, new Vector3(-15.1f, 0, -2.6f));
            LampPost(Gems.Fire, new Vector3(-8.6f, 0, -2.6f));

            // The writing desk, and the page above it
            Cube(new Vector3(-12, 0.45f, 3.25f), new Vector3(3.0f, 0.9f, 0.8f), woodMat, "Desk");
            Cube(new Vector3(-11.1f, 0.6f, 2.83f), new Vector3(0.8f, 0.3f, 0.06f), Look.Wood(new Color(0.36f, 0.22f, 0.12f)), "Drawer");
            page = Cube(new Vector3(-12, 1.6f, 3.6f), new Vector3(2.0f, 0.9f, 0.05f), parchment, "Page");
            for (int i = 0; i < 4; i++)
                pageSym[i] = SymbolAt(PageSyms[i], transform, new Vector3(-12.66f + i * 0.44f, 1.6f, 3.54f), 0.4f, Build.Mat(InkColor));
            pageText = Words("", new Vector3(-12, 1.6f, 3.55f), 0.013f, InkColor);
            deskBook = Book(new Vector3(-12, 0.96f, 3.2f), new Color(0.6f, 0.6f, 0.62f), new Vector3(0, 0, 90), 0.1f);

            Interactable rest = null;
            rest = Spot(new Vector3(-12.7f, 0, 2.5f), "Use the book rest", () =>
            {
                if (gm.HasFlag("lib_desk") || Solved(Scribe)) { gm.Toast("The silent book lies open on the desk. The light falls on its page."); return; }
                if (!gm.HasItem("lib_silent")) { gm.Toast("An empty book rest."); return; }
                gm.TakeItem("lib_silent");
                gm.SetFlag("lib_desk");
                Sfx.Play(Sfx.Pickup);
                gm.Toast("You open the silent book. Its page rises into the lamplight.");
                ShowPage();
            }, 1.0f, 1.2f);

            Spot(new Vector3(-11.1f, 0, 2.5f), "Open the desk drawer", () =>
            {
                if (Solved(Scribe)) { gm.Toast("The drawer is empty now."); return; }
                AskCode("Desk Drawer", 4, code =>
                {
                    if (code != gm.Def(Scribe).solution) { Wrong(Scribe, "The drawer stays shut."); return false; }
                    Sfx.Play(Sfx.Unlock);
                    gateStars.Open();
                    gm.SolvePuzzle(Scribe);
                    gm.Toast("Inside: a BRONZE MOON and a STAR CHART. The north door of the reading room opens.", 5f);
                    return true;
                });
            }, 1.0f, 1.2f);

            // The quill, for the last page
            Cube(new Vector3(-16.4f, 0.4f, 1.9f), new Vector3(0.6f, 0.8f, 0.6f), woodMat, "SideTable");
            if (!gm.HasItem("lib_quill") && !Solved(Final))
            {
                var q = new GameObject("Quill");
                q.transform.SetParent(transform, false);
                q.transform.localPosition = new Vector3(-16.35f, 0.86f, 1.9f);
                Build.Prim(PrimitiveType.Cube, q.transform, Vector3.zero, new Vector3(0.05f, 0.02f, 0.42f), Build.Glow(new Color(0.9f, 0.9f, 0.85f), 0.4f), new Vector3(0, 35, 0), "Feather");
                Pickup(q, "lib_quill", null);
            }

            Shard(Scribe, new Vector3(-16.5f, 0.3f, -3.4f));
            ShowPage();
        }

        void LampPost(int gem, Vector3 pos)
        {
            var root = new GameObject("Lamp" + gem);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = pos;
            Build.Prim(PrimitiveType.Cube, root.transform, new Vector3(0, 0.6f, 0), new Vector3(0.25f, 1.2f, 0.25f), woodMat, name: "Post");
            lampGlass[gem] = Build.Prim(PrimitiveType.Sphere, root.transform, new Vector3(0, 1.4f, 0), Vector3.one * 0.38f, Build.Mat(Gems.Colors[gem] * 0.35f, 0.7f), name: "Glass").GetComponent<Renderer>();
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(root.transform, false);
            l.transform.localPosition = new Vector3(0, 1.9f, 0);
            l.type = LightType.Point; l.range = 8f; l.intensity = 2f; l.color = Gems.Colors[gem];
            lampLight[gem] = l;
            float face = pos.z > 0 ? 0 : 180;
            Build.Text(Gems.Names[gem], root.transform, new Vector3(0, 0.95f, face == 0 ? -0.14f : 0.14f), 0.012f, Build.Gold, new Vector3(0, face, 0));
            Use(root, "Touch the lamp", () => { lamp[gem] = !lamp[gem]; Sfx.Play(Sfx.Turn); ShowPage(); }, 1.4f, 1.9f);
        }

        // Sapphire or Ruby light hides the true ink. Topaz light shows the odd symbols, Emerald the even ones.
        void ShowPage()
        {
            for (int g = 0; g < 4; g++)
            {
                lampLight[g].enabled = lamp[g];
                Build.SetGlow(lampGlass[g], lamp[g] ? Gems.Colors[g] : Color.black, lamp[g] ? 1.8f : 0);
            }
            bool placed = gm.HasFlag("lib_desk") || Solved(Scribe);
            bool hidden = lamp[Gems.Water] || lamp[Gems.Fire];
            page.SetActive(placed);
            deskBook.SetActive(placed);
            for (int i = 0; i < 4; i++) pageSym[i].SetActive(placed && !hidden && lamp[i % 2 == 0 ? Gems.Wind : Gems.Earth]);
            bool dark = !hidden && !lamp[Gems.Wind] && !lamp[Gems.Earth];
            pageText.text = !placed ? "" : Loc.Shape(Loc.T(hidden ? "The ink runs and swims.\nNothing can be read in this light." : dark ? "Too dark to read." : ""));
        }

        // ================= 4. Observatory =================

        // Three linked rings: Star (outer), Moon (middle), Sun (inner), eight places each, clockwise from North.
        static readonly int[] RingSym = { 3, 2, 0 };
        static readonly int[] RingStart = { 4, 1, 7 }, RingGoal = { 0, 6, 2 }; // Star North, Moon West, Sun East
        static readonly float[] RingR = { 1.15f, 0.82f, 0.48f };
        static readonly string[] LeverName = { "STAR + MOON", "MOON + SUN", "SUN + STAR" };
        static readonly int[,] LeverRings = { { 0, 1 }, { 1, 2 }, { 2, 0 } };
        readonly int[] ringPos = { 4, 1, 7 };
        readonly Transform[] ringArm = new Transform[3];
        readonly Vector3 orrery = new Vector3(0, 0, 10.4f);

        bool MoonSet => gm.HasFlag("lib_moon_set") || Solved(Stars);

        void BuildObservatory()
        {
            Room(new Vector2(0, 10), floorMat, new[] { new Gap(0, 2) }, None, new[] { new Gap(0, 2) }, None);
            AddArea(Stars, new Rect(-5, 6, 10, 8));
            Look.Torch(transform, new Vector3(-4.3f, 2.2f, 13.75f));
            Look.Torch(transform, new Vector3(4.3f, 2.2f, 13.75f));
            HangingLamp(new Vector2(0, 12.6f), 1.5f);
            Plaque("\"Set the sky as it was\nwhen the chain was made.\"", new Vector3(-2.5f, 2.2f, 13.8f), 0.02f);

            gateVault = Door(new Vector3(0, 0, 14), true, "VaultDoor", Solved(Stars));

            // Stars painted on the side walls
            var rnd = new System.Random(5);
            var starMat = Build.Glow(new Color(0.75f, 0.85f, 1f), 2f);
            for (int i = 0; i < 36; i++)
            {
                float side = i % 2 == 0 ? -4.84f : 4.84f;
                NoColliders(Build.Prim(PrimitiveType.Cube, transform, new Vector3(side, 0.9f + (float)rnd.NextDouble() * 2, 6.3f + (float)rnd.NextDouble() * 7.4f), Vector3.one * (0.02f + 0.04f * (float)rnd.NextDouble()), starMat, new Vector3(45, 45, 0)));
            }

            // The orrery table. Its solid part is a plain box: a flat cylinder's own collider would bulge.
            NoColliders(Build.Prim(PrimitiveType.Cylinder, transform, orrery + new Vector3(0, 0.4f, 0), new Vector3(2.9f, 0.4f, 2.9f), Look.Stone(new Color(0.4f, 0.38f, 0.42f), 2f), name: "Orrery"));
            var solid = new GameObject("OrrerySolid").AddComponent<BoxCollider>();
            solid.transform.SetParent(transform, false);
            solid.transform.localPosition = orrery + new Vector3(0, 0.45f, 0);
            solid.size = new Vector3(2.4f, 0.9f, 2.4f);
            Color[] disc = { new Color(0.16f, 0.2f, 0.34f), new Color(0.12f, 0.15f, 0.27f), new Color(0.08f, 0.1f, 0.2f) };
            for (int r = 0; r < 3; r++)
            {
                float d = (RingR[r] + 0.17f) * 2;
                NoColliders(Build.Prim(PrimitiveType.Cylinder, transform, orrery + new Vector3(0, 0.82f + r * 0.02f, 0), new Vector3(d, 0.01f, d), Build.Mat(disc[r], 0.4f), name: "Ring"));
                ringArm[r] = new GameObject("RingArm").transform;
                ringArm[r].SetParent(transform, false);
                ringArm[r].localPosition = orrery + new Vector3(0, 0.89f + r * 0.02f, 0);
                var holder = new GameObject("Holder").transform;
                holder.SetParent(ringArm[r], false);
                holder.localPosition = new Vector3(0, 0, RingR[r]);
                holder.localEulerAngles = new Vector3(90, 0, 0);
                SymbolAt(RingSym[r], holder, Vector3.zero, 0.42f, goldGlow);
            }
            string[] compass = { "N", "E", "S", "W" };
            for (int i = 0; i < 4; i++)
                Words(compass[i], orrery + Quaternion.Euler(0, i * 90, 0) * new Vector3(0, 0.83f, 1.39f), 0.02f, Carved, new Vector3(90, 0, 0));
            for (int i = 0; i < 8; i++) // the eight places
                NoColliders(Build.Prim(PrimitiveType.Cube, transform, orrery + Quaternion.Euler(0, i * 45, 0) * new Vector3(0, 0.84f, 0.64f), new Vector3(0.012f, 0.06f, 1.3f), Build.Mat(new Color(0.3f, 0.33f, 0.45f)), new Vector3(0, i * 45, 0)));

            for (int i = 0; i < 3; i++)
            {
                int k = i;
                var lever = new GameObject("RingLever");
                lever.transform.SetParent(transform, false);
                lever.transform.localPosition = new Vector3((i - 1) * 1.4f, 0, 8.5f);
                Build.Prim(PrimitiveType.Cube, lever.transform, new Vector3(0, 0.4f, 0), new Vector3(0.22f, 0.8f, 0.22f), wallMat, name: "Lever" + i);
                Build.Prim(PrimitiveType.Sphere, lever.transform, new Vector3(0, 0.9f, 0), Vector3.one * 0.2f, goldGlow, name: "Lever" + i);
                Build.Text(Roman[i], lever.transform, new Vector3(0, 0.66f, -0.12f), 0.024f, Build.Gold);
                Build.Text(LeverName[i], lever.transform, new Vector3(0, 0.46f, -0.13f), 0.015f, Carved);
                Use(lever, Loc.T("Turn lever") + " " + Roman[i], () => TurnLever(k), 1.3f, 1.2f);
            }
            var reset = Cube(new Vector3(2.6f, 0.4f, 8.6f), new Vector3(0.3f, 0.8f, 0.3f), woodMat, "ResetPost");
            Use(reset, "Return the rings to the start", ResetRings, 1.1f, 0.7f);

            Spot(orrery + new Vector3(-1.5f, 0, -0.8f), "Examine the orrery", () =>
            {
                if (MoonSet) { OpenOrrery(); return; }
                if (!gm.HasItem("lib_moon")) { gm.Toast("The middle ring is missing its moon."); return; }
                gm.TakeItem("lib_moon");
                gm.SetFlag("lib_moon_set");
                Juice.Burst(orrery + Vector3.up, new Color(0.75f, 0.85f, 1f));
                Sfx.Play(Sfx.Unlock);
                gm.Toast("The bronze moon clicks into the middle ring. The levers come free.");
                OpenOrrery();
            }, 1.3f, 1.3f);

            // The telescope, and the ink for the last page beside it
            Build.Prim(PrimitiveType.Cylinder, transform, new Vector3(-3.6f, 1.3f, 12.2f), new Vector3(0.28f, 0.8f, 0.28f), Build.Mat(new Color(0.55f, 0.42f, 0.22f), 0.6f), new Vector3(50, -30, 0), "Telescope");
            Cube(new Vector3(-3.6f, 0.5f, 12.2f), new Vector3(0.2f, 1.0f, 0.2f), woodMat, "TelescopePost");
            Cube(new Vector3(-4.3f, 0.35f, 10.6f), new Vector3(0.5f, 0.7f, 0.5f), woodMat, "InkTable");
            if (!gm.HasItem("lib_ink") && !Solved(Final))
                Pickup(Build.Prim(PrimitiveType.Cube, transform, new Vector3(-4.3f, 0.8f, 10.6f), new Vector3(0.14f, 0.2f, 0.14f), Build.Glow(new Color(0.25f, 0.2f, 0.6f), 0.8f), name: "Ink"), "lib_ink", null);

            Shard(Stars, new Vector3(4.5f, 0.3f, 13.4f));

            if (Solved(Stars)) System.Array.Copy(RingGoal, ringPos, 3);
            for (int r = 0; r < 3; r++) ringArm[r].localRotation = RingRot(r);
            ringArm[1].gameObject.SetActive(MoonSet);
        }

        // Seen from above the levers, so every turn can be watched on the rings.
        void OpenOrrery() => OpenInspect(new Inspect
        {
            title = "The Orrery",
            eyes = new[] { new Vector3(0, 3.7f, 6.4f) }, looks = new[] { new Vector3(0, 1.15f, 8.4f) },
            tap = part =>
            {
                if (part == "ResetPost") ResetRings();
                else if (part.StartsWith("Lever")) TurnLever(part[5] - '0');
            },
        });

        void ResetRings()
        {
            if (Solved(Stars)) return;
            System.Array.Copy(RingStart, ringPos, 3);
            Sfx.Play(Sfx.Turn);
        }

        Quaternion RingRot(int r) => Quaternion.Euler(0, ringPos[r] * 45f, 0);

        void TurnLever(int lever)
        {
            if (Solved(Stars)) { gm.Toast("The sky is set."); return; }
            if (!MoonSet) { gm.Toast("The lever won't move. The orrery is missing a piece."); return; }
            for (int j = 0; j < 2; j++)
            {
                int r = LeverRings[lever, j];
                ringPos[r] = (ringPos[r] + 1) % 8;
            }
            Sfx.Play(Sfx.Turn);
            for (int r = 0; r < 3; r++) if (ringPos[r] != RingGoal[r]) return;
            Juice.Burst(orrery + Vector3.up * 1.2f, new Color(0.75f, 0.85f, 1f), 90);
            if (inspecting != null) CloseInspect();
            gateVault.Open();
            gm.SolvePuzzle(Stars);
            gm.Toast("The sky stands still. The vault opens.", 4f);
        }

        protected override void Tick()
        {
            for (int r = 0; r < 3; r++) ringArm[r].localRotation = Quaternion.Slerp(ringArm[r].localRotation, RingRot(r), Time.deltaTime * 6f);
            if (MoonSet && !ringArm[1].gameObject.activeSelf) ringArm[1].gameObject.SetActive(true);
        }

        // ================= 5. Vault =================

        // Stele i carries a Chapter 1 symbol and a Chapter 2 gem. 7-3, 1-4, 3-5, 5-9 apart: 4 3 2 4.
        static readonly int[] SteleGem = { Gems.Wind, Gems.Water, Gems.Fire, Gems.Earth };
        GameObject bookChains;
        readonly List<GameObject> writing = new List<GameObject>();
        Interactable greatBook;

        void BuildVault()
        {
            Room(new Vector2(0, 20), floorMat, None, None, new[] { new Gap(0, 2) }, None);
            AddArea(Final, new Rect(-5, 16, 10, 8));
            Look.Torch(transform, new Vector3(-2.6f, 2.2f, 23.75f));
            Look.Torch(transform, new Vector3(2.6f, 2.2f, 23.75f));
            HangingLamp(new Vector2(0, 19), 1.1f);
            Plaque("\"Two Temples, two memories.\nTake the lesser from the greater.\nWhat remains opens the book.\"", new Vector3(0, 2.4f, 23.8f), 0.019f);

            Vector3[] at = { new Vector3(-4.5f, 0, 18.2f), new Vector3(-4.5f, 0, 21.8f), new Vector3(4.5f, 0, 21.8f), new Vector3(4.5f, 0, 18.2f) };
            for (int i = 0; i < 4; i++)
            {
                var s = new GameObject("Stele" + i).transform;
                s.SetParent(transform, false);
                s.localPosition = at[i];
                s.localEulerAngles = new Vector3(0, at[i].x < 0 ? -90 : 90, 0);
                Build.Prim(PrimitiveType.Cube, s, new Vector3(0, 1.2f, 0), new Vector3(1.5f, 2.4f, 0.4f), Look.Stone(new Color(0.42f, 0.4f, 0.45f)), name: "Slab");
                Build.Text(Roman[i], s, new Vector3(0, 2.1f, -0.22f), 0.03f, Build.Gold);
                SymbolAt(i, s, new Vector3(-0.36f, 1.4f, -0.24f), 0.6f, goldGlow);
                Gems.Make(SteleGem[i], s, new Vector3(0.36f, 1.4f, -0.38f), 0.26f, false);
            }

            // The great book
            Cube(new Vector3(0, 0.45f, 21.6f), new Vector3(1.6f, 0.9f, 1.1f), Look.Stone(new Color(0.55f, 0.5f, 0.45f)), "Pedestal");
            NoColliders(Cube(new Vector3(0, 0.96f, 21.6f), new Vector3(1.2f, 0.12f, 0.8f), Build.Mat(new Color(0.35f, 0.12f, 0.1f), 0.3f), "GreatBook"));
            NoColliders(Cube(new Vector3(0, 1.03f, 21.6f), new Vector3(1.1f, 0.04f, 0.72f), parchment, "GreatPage"));
            bookChains = new GameObject("BookChains");
            bookChains.transform.SetParent(transform, false);
            bookChains.transform.localPosition = new Vector3(0, 1.07f, 21.6f);
            foreach (var yaw in new[] { 33f, -33f })
                NoColliders(Build.Prim(PrimitiveType.Cube, bookChains.transform, Vector3.zero, new Vector3(1.45f, 0.06f, 0.1f), Build.Glow(Build.Gold, 0.6f), new Vector3(0, yaw, 0)));
            for (int i = 0; i < 4; i++) // the signs of all four, written when the chain is closed
            {
                var h = new GameObject("Sign").transform;
                h.SetParent(transform, false);
                h.localPosition = new Vector3(-0.36f + i * 0.24f, 1.07f, 21.6f);
                h.localEulerAngles = new Vector3(90, 0, 0);
                SymbolAt(i, h, Vector3.zero, 0.24f, Build.Glow(new Color(0.9f, 0.3f, 1f), 1.8f));
                writing.Add(h.gameObject);
            }

            greatBook = Spot(new Vector3(0, 0, 20.8f), "Turn the book's lock", UseGreatBook, 1.3f, 1.5f);
            RefreshBook();
        }

        void RefreshBook()
        {
            bool open = gm.HasFlag("lib_open") || Solved(Final);
            bookChains.SetActive(!open);
            foreach (var w in writing) w.SetActive(Solved(Final));
            greatBook.prompt = open ? "Write on the last page" : "Turn the book's lock";
        }

        void UseGreatBook()
        {
            if (Solved(Final)) { gm.Toast("The last page is written."); return; }
            if (!gm.HasFlag("lib_open"))
            {
                AskCode("The Great Book", 4, code =>
                {
                    if (code != gm.Def(Final).solution) { Wrong(Final, "The chains hold."); return false; }
                    gm.SetFlag("lib_open");
                    Sfx.Play(Sfx.Unlock); Haptics.Heavy();
                    Juice.Burst(new Vector3(0, 1.2f, 21.4f), Build.Gold, 60);
                    RefreshBook();
                    gm.Toast("The chains fall. The last page is empty. It waits for someone to write on it.", 5f);
                    return true;
                });
                return;
            }
            if (!gm.HasItem("lib_quill")) { gm.Toast("You need something to write with. Scribes once worked in this library."); return; }
            if (!gm.HasItem("lib_ink")) { gm.Toast("The quill is dry. Someone who charted the stars must have kept ink."); return; }
            gm.TakeItem("lib_quill");
            gm.TakeItem("lib_ink");
            Juice.Burst(new Vector3(0, 1.3f, 21.4f), new Color(0.9f, 0.3f, 1f), 120, 3f, 0.08f);
            gm.SolvePuzzle(Final);
            RefreshBook();
        }

        // ================= Bag =================

        protected override bool InBag(string item) => item.StartsWith("lib_") || item == "third_link" || item == "chapter4_key";

        protected override string ItemText(string item)
        {
            switch (item)
            {
                case "lib_book_0": return "A book bound in sapphire blue, the colour of the sea. The Heart's blue part had a number too.";
                case "lib_book_1": return "A book bound in ruby red, the colour of fire. The Heart's red part had a number too.";
                case "lib_book_2": return "A book bound in emerald green, the colour of the earth. The Heart's green part had a number too.";
                case "lib_book_3": return "A book bound in topaz yellow, the colour of the wind. The Heart's yellow part had a number too.";
                case "lib_silent": return "Every page is blank. Perhaps it needs the right light.";
                case "lib_moon": return "A small bronze moon with a peg on its back. It belongs to some machine.";
                case "lib_chart": return "\"The STAR in the north, where travellers look.\nThe SUN where it is born.\nThe MOON where the sun goes to sleep.\"";
                case "lib_quill": return "A long white feather, cut for writing.";
                case "lib_ink": return "A bottle of dark blue ink. It glitters like a night sky.";
                case "third_link": return "Rare artifact: the third link of the Chain.";
                case "chapter4_key": return "It opens the way to the last link.";
                default: return "";
            }
        }
    }
}
