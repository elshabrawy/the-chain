using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // Chapter 1 as one walkable temple of three floors. Every room on a floor is open; a monster guards the stairs up.
    //
    //   Floor 3    Horned King's Hall == Altar + Star Chapel     (a ring)
    //   Floor 2    Shadow Cloister -- Map chamber -- Pillar chamber == Bone Gallery
    //   Floor 1    Attic -- Hall -- Symbol chamber, all joined from below by the Crypt and the Ossuary
    //
    // Floors lie side by side in the xz plane (no two overlap); stairs move the player between them.
    // Puzzle doors no longer block the way: the great door, the silver door and the ring gate each close an alcove.
    //
    // Stage ids match chapter1.json so hints, journal, coins and stars keep working.
    public partial class TempleLevel : ExploreLevel
    {
        const string Box = "c1_p0_box", Shadow = "c1_p1_shadow", Door = "c1_p2_door", Seq = "c1_p3_sequence", Master = "c1_master";
        const string MapId = "c1_p4_map";


        // --- state objects
        Transform chestLid;

        Gate g2, g3, g4, g5;
        readonly int[] wheel = { 2, 3, 0 };
        readonly Transform[] wheelSym = new Transform[3];
        readonly TextMesh[] wheelLabel = new TextMesh[3];
        readonly int[] ring = { 3, 2, 1, 0 };
        readonly Transform[] ringSym = new Transform[4];
        TextMesh altarNode;
        Renderer starGap;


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
            BuildFloors();

            Vector3 spawn;
            switch (CurrentStage.id)
            {
                case Box: spawn = new Vector3(-3, 0.05f, -4.6f); break;
                case Shadow: spawn = new Vector3(11, 0.05f, -2); break;
                case Door: spawn = new Vector3(21, 0.05f, -1); break;
                case Seq: spawn = FloorOpen(1) ? new Vector3(24, 0.05f, 8) : new Vector3(21, 0.05f, -1); break;
                case MapId: spawn = FloorOpen(1) ? new Vector3(13, 0.05f, 8) : new Vector3(21, 0.05f, -1); break;
                default: spawn = FloorOpen(2) ? new Vector3(14.5f, 0.05f, 18) : FloorOpen(1) ? new Vector3(13, 0.05f, 8) : new Vector3(11, 0.05f, -2); break;
            }
            Spawn(spawn, 0);

            Lantern();

            MaybeColdOpen();
        }

        // ================= Map chamber: the rings =================

        void BuildMapChamber()
        {
            Room(new Vector2(12, 10), floorMat, new[] { new Gap(14.5f, 2) }, new[] { new Gap(7.6f, 1.8f) }, None, new[] { new Gap(9, 2) });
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
            Room(new Vector2(12, 20), floorMat, new[] { new Gap(16.05f, 1.5f) }, None, None, new[] { new Gap(20.5f, 2) });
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
                if (!BossBeaten(2)) { gm.Toast("A shadow lies over the altar. Its master still walks this floor. Beat it first.", 3.5f); return; }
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
                if (gm.HasFlag("star_whole")) { gm.Toast("The star is whole. Now the four hollows wait for the parts of the Chain Stone."); return; }
                if (!gm.HasFlag("altar_lock")) { gm.Toast("A stone lock still covers the star."); return; }
                if (!gm.HasItem("star_fragment")) { gm.Toast("One point of the star is missing."); return; }
                AskItem("Use which item?", new[] { "star_fragment", "bronze_key", "silver_key", "crown_piece", "hand_piece", "bowl_piece" }, item =>
                {
                    if (item != "star_fragment") { Wrong(Master, "It doesn't fit."); return; }
                    gm.TakeItem("star_fragment");
                    StarWhole();
                    gm.SetFlag("star_whole");
                    Juice.Burst(new Vector3(12.8f, 1.2f, 21), new Color(1f, 0.6f, 0.2f), 60);
                    Sfx.Play(Sfx.Unlock); Haptics.Heavy();
                    gm.Toast("The star blazes. Around the altar, four hollows begin to glow. Each is marked with an answer...", 5f);
                });
            }, 0.9f, 1.6f);

            if (Solved(Master) || gm.HasFlag("star_whole")) { lockStone.SetActive(false); StarWhole(); }
            else if (gm.HasFlag("altar_lock")) lockStone.SetActive(false);
            BuildHollows();
        }

        void StarWhole()
        {
            starGap.enabled = true;
            foreach (var r in starGap.transform.parent.GetComponentsInChildren<Renderer>()) Build.SetGlow(r, new Color(1f, 0.6f, 0.2f), 2.5f);
        }

        protected override bool InBag(string item) => !item.StartsWith("gem_") && !item.StartsWith("lib_")
            && !item.StartsWith("tower_") && !item.StartsWith("c2_") && item != "sea_key"
            && item != "second_link" && item != "third_link" && item != "fourth_link" && item != "chapter3_key" && item != "chapter4_key";

        protected override string ItemText(string item)
        {
            switch (item)
            {
                case "bronze_key": return "A heavy bronze key, found in the box.";
                case "brass_key": return "A small brass key, from inside the clock.";
                case "lens": return "A lens of blue glass. Turn it on while looking closely at something to see hidden marks.";
                case "sun_disc": return "A flat golden sun. One ray is longer than the others, like a pointer.";
                case "gear_1": case "gear_2": case "gear_3": return "A small brass gear from a clock.";
                case "chain_gem_1": return "Part 1 of the Chain Stone. It glows faintly. Three more parts must be somewhere.";
                case "chain_gem_2": return "Part 2 of the Chain Stone. It fits against part 1 like a puzzle piece.";
                case "chain_gem_3": return "Part 3 of the Chain Stone. Only one part is still missing.";
                case "chain_gem_4": return "The last part of the Chain Stone. All four parts fit together.";
                case "clapper": return "A small bronze ball on a hook. It belongs inside a bell.";
                case "tablet_13": case "tablet_25": case "tablet_49": return "A stone tablet with a number carved on it. It fits a slot in a pillar.";
                case "trowel": return "A small digging trowel.";
                case "star_point": return "A broken point of a stone star.";
                case "eye_stone": return "A round blue stone. Light moves inside it.";
                case "oil_flask": return "A small clay flask of lamp oil.";
                case "flint": return "A piece of flint. Struck against metal, it makes sparks.";
                case "weight_1": case "weight_2": case "weight_4": case "weight_8": return "A bronze weight. Its number is stamped on top.";
                case "silver_key": return "Engraved on it: \"Open what remembers.\"";
                case "star_fragment": return "A small stone point. It looks broken off something bigger.";
                case "crown_piece": return "A stone crown with five spikes along one edge.";
                case "hand_piece": return "A stone hand with spread fingers.";
                case "bowl_piece": return "A shallow stone bowl.";
                case "chapter2_key": return "It opens the way to the Sunken Temple.";
                case "first_link": return "Rare artifact: the first link of the Chain.";
                default: return MonsterItemText(item);
            }
        }
    }
}
