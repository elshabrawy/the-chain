using UnityEngine;

namespace TheChain
{
    // Chapter 2 as one walkable temple of three floors. The five puzzle screens stand in it as real rooms:
    // walk up to a shrine and look closer to play it.
    //
    //   Floor 1 (z ~ 0)     Shrine of Fire -- Great Hall -- Shrine of Water,  joined in the south by the Flooded Passage
    //   Floor 2 (z ~ 60)    Shrine of Earth -- Hall of Statues -- Shrine of Winds, joined in the north by the Coral Gallery
    //   Floor 3 (z ~ 120)   Tide Throne -- Heart Gate -- Abyss Chapel, joined in the south by the Drowned Hall
    //
    // Each floor is a ring, so there is always a way to run.
    public class SunkenLevel : ExploreLevel
    {
        const string Water = "c2_r1_water", Fire = "c2_r2_fire", Earth = "c2_r3_earth", Wind = "c2_r4_wind", Heart = "c2_final";

        protected override void BuildLevel()
        {
            wallMat = Look.Stone(new Color(0.45f, 0.58f, 0.6f), 2f);
            floorMat = Look.Stone(new Color(0.28f, 0.37f, 0.4f), 3f);
            woodMat = Look.Wood(new Color(0.45f, 0.38f, 0.3f));
            woodFloor = woodMat;
            goldGlow = Build.Glow(new Color(0.4f, 0.9f, 0.85f), 1.0f);

            if (!gm.HasItem("blade")) gm.GiveItem("blade"); // progress from before the blade was in the game

            floors.Add(new FloorPlan
            {
                area = new[] { Rect.MinMaxRect(-24, -19, 24, 9) },
                start = new Vector3(0, 0.05f, -5.5f), startYaw = 0,
                lairs = new[] { new Vector3(-20, 0, -13.5f), new Vector3(20, 0, -13.5f), new Vector3(0, 0, -15) },
                kind = MonsterBody.Kind.Drowned, monster = "The Drowned Guard", hp = 4, speed = 2.4f,
                key = "c2_key_2", stone = "c2_stone_1", openFlag = "c2_open_2", bossFlag = "c2_boss_1",
            });
            floors.Add(new FloorPlan
            {
                area = new[] { Rect.MinMaxRect(-24, 50, 24, 79) },
                start = new Vector3(0, 0.05f, 56), startYaw = 0,
                lairs = new[] { new Vector3(-20, 0, 73.5f), new Vector3(16, 0, 73.5f), new Vector3(0, 0, 75) },
                kind = MonsterBody.Kind.Eel, monster = "The Deep One", hp = 9, speed = 2.7f,
                key = "c2_key_3", stone = "c2_stone_2", openFlag = "c2_open_3", bossFlag = "c2_boss_2",
            });
            floors.Add(new FloorPlan
            {
                area = new[] { Rect.MinMaxRect(-24, 106, 24, 130) },
                start = new Vector3(0, 0.05f, 112), startYaw = 0,
                lairs = new[] { new Vector3(-20, 0, 125), new Vector3(20, 0, 125), new Vector3(20, 0, 115) },
                kind = MonsterBody.Kind.TideKing, monster = "The Tide King", hp = 18, speed = 2.95f, size = 1.15f,
                stone = "c2_stone_3", bossFlag = "c2_boss_3",
            });

            BuildFirst();
            BuildSecond();
            BuildThird();

            foreach (var z in new[] { -5f, 64f, 118f }) Look.Dust(transform, new Vector3(0, 1.5f, z), new Vector3(46, 3, 26));

            // Start on the floor of the next unsolved shrine, if its stairs are open.
            string at = CurrentStage.id;
            int f = at == Heart ? 2 : at == Earth || at == Wind ? 1 : 0;
            while (!FloorOpen(f)) f--;
            Spawn(floors[f].start, floors[f].startYaw);
            Lantern();
        }

        // ---------------- Floor 1 ----------------

        void BuildFirst()
        {
            Chamber(-7, 7, -8, 8, None, new[] { new Gap(-3, 2) }, new[] { new Gap(0, 2.4f) }, new[] { new Gap(-3, 2) });
            NameArea("The Great Hall", Rect.MinMaxRect(-7, -8, 7, 8));
            Column(-4, -4.5f); Column(4, -4.5f); Column(-4, 2); Column(4, 2);
            Pool(0, -1.2f, 3.4f, 3.4f);
            Look.Torch(transform, new Vector3(-3.6f, 2.3f, 7.75f));
            Look.Torch(transform, new Vector3(3.6f, 2.3f, 7.75f));
            Stairs(new Vector3(0, 0, 6.2f), 0, 0, 1, new Vector3(0, 0.05f, 56), 0);

            Shrine<FireRoom>(Fire, new Vector3(-16, 0, 0), 0, new Gap(-3, 2), "Look closer: Braziers");
            Shrine<WaterRoom>(Water, new Vector3(16, 0, 0), 0, new Gap(-3, 2), "Look closer: Vessels");
            CorridorX(-9, -7, -3, 2);
            CorridorX(7, 9, -3, 2);
            CorridorZ(-16, -11, -6.4f, 2);
            CorridorZ(16, -11, -6.4f, 2);
            CorridorZ(0, -11, -8, 2.4f);

            Chamber(-23, 23, -18, -11, new[] { new Gap(-16, 2), new Gap(0, 2.4f), new Gap(16, 2) }, None, None, None);
            NameArea("The Flooded Passage", Rect.MinMaxRect(-23, -18, 23, -11));
            foreach (var x in new[] { -11f, -5f, 5f, 11f }) Column(x, -14.5f);
            Pool(-8, -14.5f, 4, 4); Pool(8, -14.5f, 4, 4);
            Look.Torch(transform, new Vector3(-8, 2.3f, -11.25f));
            Look.Torch(transform, new Vector3(8, 2.3f, -11.25f));

            // The coral key lies here; its chest is one floor up.
            if (!gm.HasItem("sea_key") && !gm.HasFlag("chest_charm_d"))
            {
                var k = new GameObject("CoralKey");
                k.transform.SetParent(transform, false);
                k.transform.position = new Vector3(21.5f, 0.45f, -16.5f);
                var coral = Build.Glow(new Color(1f, 0.45f, 0.4f), 0.9f);
                NoColliders(Build.Prim(PrimitiveType.Cube, k.transform, Vector3.zero, new Vector3(0.05f, 0.3f, 0.05f), coral));
                NoColliders(Build.Prim(PrimitiveType.Cube, k.transform, new Vector3(0, 0.2f, 0), new Vector3(0.16f, 0.12f, 0.05f), coral));
                NoColliders(Build.Prim(PrimitiveType.Cube, k.transform, new Vector3(0.06f, -0.1f, 0), new Vector3(0.09f, 0.04f, 0.05f), coral));
                k.AddComponent<Spin>();
                var c = k.AddComponent<SphereCollider>(); c.radius = 0.3f; c.isTrigger = true;
                Pickup(k, "sea_key", "You take the CORAL KEY. It must open a chest somewhere.");
            }
        }

        // ---------------- Floor 2: the same shape turned around ----------------

        void BuildSecond()
        {
            Chamber(-7, 7, 52, 68, new[] { new Gap(0, 2.4f) }, new[] { new Gap(63, 2) }, None, new[] { new Gap(63, 2) });
            NameArea("The Hall of Statues", Rect.MinMaxRect(-7, 52, 7, 68));
            Statue(-4, 58, 90); Statue(4, 58, -90); Statue(-4, 65, 90); Statue(4, 65, -90);
            Coffin(0, 61, true);
            Look.Torch(transform, new Vector3(-3.6f, 2.3f, 67.75f));
            Look.Torch(transform, new Vector3(3.6f, 2.3f, 67.75f));
            Stairs(new Vector3(0, 0, 53.8f), 180, 1, 0, new Vector3(0, 0.05f, 4.3f), 180);

            Shrine<EarthRoom>(Earth, new Vector3(-16, 0, 60), 180, new Gap(63, 2), "Look closer: Balance");
            Shrine<WindRoom>(Wind, new Vector3(16, 0, 60), 180, new Gap(63, 2), "Look closer: Chimes");
            CorridorX(-9, -7, 63, 2);
            CorridorX(7, 9, 63, 2);
            CorridorZ(-16, 66.4f, 70, 2);
            CorridorZ(16, 66.4f, 70, 2);
            CorridorZ(0, 68, 70, 2.4f);

            Chamber(-23, 23, 70, 77, None, None, new[] { new Gap(-16, 2), new Gap(0, 2.4f), new Gap(16, 2) }, None);
            NameArea("The Coral Gallery", Rect.MinMaxRect(-23, 70, 23, 77));
            foreach (var x in new[] { -11f, -5f, 5f, 11f }) Column(x, 73.5f);
            var corals = new[] { new Color(0.9f, 0.35f, 0.4f), new Color(0.95f, 0.6f, 0.25f), new Color(0.6f, 0.35f, 0.8f) };
            for (int i = 0; i < 9; i++)
                NoColliders(Flat(PrimitiveType.Capsule, new Vector3(-20 + i * 5, 0.4f, 76.4f), new Vector3(0.18f, 0.35f + (i % 3) * 0.12f, 0.18f), Build.Glow(corals[i % 3], 0.6f), new Vector3(0, 0, (i % 2) * 24 - 12)));
            Look.Torch(transform, new Vector3(-8, 2.3f, 76.75f));
            Look.Torch(transform, new Vector3(8, 2.3f, 76.75f));
            SeaLight(-17, 73.5f); SeaLight(0, 73.5f); SeaLight(17, 73.5f); SeaLight(0, 60);
            KeyChest(new Vector3(-22.2f, 0, 75.5f), -90, "CoralChest", "sea_key", "Open the coral chest", "Locked. The keyhole is ringed with coral.", "charm_d", new Color(0.85f, 0.4f, 0.4f));
            Stairs(new Vector3(21.2f, 0, 73.5f), 90, 1, 2, new Vector3(0, 0.05f, 112), 0);
        }

        // ---------------- Floor 3 ----------------

        void BuildThird()
        {
            Shrine<HeartRoom>(Heart, new Vector3(0, 0, 125.5f), 0, new Gap(121.5f, 2), "Look closer: The Heart Gate");
            CorridorX(-9, -7, 121.5f, 2);
            CorridorX(7, 9, 121.5f, 2);
            CorridorZ(0, 117.5f, 119.1f, 2);

            Chamber(-7, 7, 107.5f, 117.5f, new[] { new Gap(0, 2) }, new[] { new Gap(114, 2) }, None, new[] { new Gap(114, 2) });
            NameArea("The Drowned Hall", Rect.MinMaxRect(-7, 107.5f, 7, 117.5f));
            SeaLight(0, 112.5f); SeaLight(16, 117);
            Column(-3.6f, 113.5f); Column(3.6f, 113.5f);
            Look.Torch(transform, new Vector3(-3.6f, 2.3f, 117.25f));
            Stairs(new Vector3(0, 0, 109.3f), 180, 2, 1, new Vector3(19.4f, 0.05f, 73.5f), -90);
            CorridorX(-9, -7, 114, 2);
            CorridorX(7, 9, 114, 2);

            Chamber(-23, -9, 111, 129, None, new[] { new Gap(114, 2), new Gap(121.5f, 2) }, None, None);
            NameArea("The Tide Throne", Rect.MinMaxRect(-23, 111, -9, 129));
            Column(-13, 118); Column(-18.5f, 115.5f); Column(-18.5f, 122); Pool(-15, 125, 5, 4);
            var shell = Build.Glow(new Color(0.2f, 0.6f, 0.6f), 0.4f);
            Cube(new Vector3(-22, 0.5f, 119), new Vector3(1.4f, 1.0f, 1.8f), wallMat, "Throne");
            Cube(new Vector3(-22.5f, 1.6f, 119), new Vector3(0.3f, 2.4f, 1.8f), shell, "Throne");
            Look.Torch(transform, new Vector3(-16, 2.3f, 128.75f));

            Chamber(9, 23, 111, 129, None, None, None, new[] { new Gap(114, 2), new Gap(121.5f, 2) });
            NameArea("The Abyss Chapel", Rect.MinMaxRect(9, 111, 23, 129));
            Coffin(14, 118, true); Coffin(19, 118, true); Column(14, 124.5f); Column(19, 124.5f); Column(18, 113.6f);
            Look.Torch(transform, new Vector3(16, 2.3f, 128.75f));
            Charm("charm_e", new Vector3(21.5f, 0.9f, 127.5f));
        }

        // ---------------- Pieces ----------------

        void Pool(float x, float z, float w, float d)
        {
            NoColliders(Cube(new Vector3(x, 0.01f, z), new Vector3(w, 0.02f, d), Build.Glow(new Color(0.08f, 0.35f, 0.5f), 0.7f), "Pool"));
            SeaLight(x, z);
        }

        // A soft blue-green glow, as if light fell through water.
        void SeaLight(float x, float z)
        {
            var l = new GameObject("SeaLight").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.position = new Vector3(x, 2.2f, z);
            l.type = LightType.Point; l.range = 10; l.intensity = 1.5f; l.color = new Color(0.35f, 0.85f, 0.9f);
        }

        void Statue(float x, float z, float yaw)
        {
            var s = new GameObject("Statue").transform;
            s.SetParent(transform, false);
            s.position = new Vector3(x, 0, z); s.eulerAngles = new Vector3(0, yaw, 0);
            var pale = Look.Stone(new Color(0.6f, 0.68f, 0.66f));
            Build.Prim(PrimitiveType.Cube, s, new Vector3(0, 0.3f, 0), new Vector3(1.0f, 0.6f, 1.0f), wallMat);
            Build.Prim(PrimitiveType.Capsule, s, new Vector3(0, 1.45f, 0), new Vector3(0.62f, 0.85f, 0.45f), pale);
            Build.Prim(PrimitiveType.Sphere, s, new Vector3(0, 2.45f, 0), Vector3.one * 0.38f, pale);
            Build.Prim(PrimitiveType.Capsule, s, new Vector3(0, 1.7f, 0.35f), new Vector3(0.5f, 0.2f, 0.2f), pale, new Vector3(0, 0, 90)); // hands held out
        }

        // A puzzle screen as a room: 14 wide, its great wall 3 (Heart: 1.2) behind the centre, room for the camera in front.
        // A shrine turned by 180 degrees has its wall in the south and its doors in the north.
        void Shrine<TRoom>(string id, Vector3 c, float yaw, Gap side, string prompt) where TRoom : ShrineRoom
        {
            float dir = yaw == 0 ? 1 : -1, back = id == Heart ? 1.2f : 3f, front = -6.4f;
            float z0 = Mathf.Min(c.z + dir * back, c.z + dir * front), z1 = Mathf.Max(c.z + dir * back, c.z + dir * front);
            Cube(new Vector3(c.x, -0.11f, (z0 + z1) / 2), new Vector3(14, 0.2f, z1 - z0), floorMat, "Floor");
            var none = new Gap[0];
            // the Heart Gate has a door on both sides, the other shrines on the side of the hall
            WallZ(c.x - 7, z0, z1, H, id == Heart || c.x > 0 ? new[] { side } : none);
            WallZ(c.x + 7, z0, z1, H, id == Heart || c.x < 0 ? new[] { side } : none);
            WallX(c.z + dir * front, c.x - 7, c.x + 7, H, new Gap(c.x, 2));
            AddArea(id, Rect.MinMaxRect(c.x - 7, z0, c.x + 7, z1));

            var host = new GameObject("Shrine_" + id);
            host.transform.SetParent(transform, false);
            host.transform.position = c; host.transform.eulerAngles = new Vector3(0, yaw, 0);
            var room = host.AddComponent<TRoom>();
            room.embedded = true;
            room.Init(gm, gm.Def(id));
            foreach (var col in host.GetComponentsInChildren<Collider>())
                if (col.name == "Ring" || col.name == "Pool") Destroy(col);

            Spot(host.transform.TransformPoint(new Vector3(0, 0, id == Heart ? -1.2f : -2.0f)), prompt, () =>
            {
                if (id == Heart && !Solved(Heart))
                {
                    int have = 0;
                    foreach (var g in Gems.Items) if (gm.HasItem(g)) have++;
                    if (have < 4) { gm.Toast(Loc.T("Four empty sockets. Parts of the Heart found:") + " " + have + " / 4", 3.5f); return; }
                    if (!BossBeaten(2)) { gm.Toast("The Heart is dark. The Tide King still rules this floor. Beat him first.", 3.5f); return; }
                }
                OpenInspect(new Inspect
                {
                    title = gm.DefTitle(id), room = room,
                    eyes = new[] { host.transform.TransformPoint(room.CameraPos) },
                    looks = new[] { host.transform.TransformPoint(room.CameraLookAt) },
                });
            }, 2.6f, 1.6f);
        }

        // Help with the shrine the player is in, else with the next unsolved one.
        protected override PuzzleDef StepHints()
        {
            var a = AreaStage;
            return a != null && !Solved(a) ? gm.Def(a) : null;
        }

        protected override bool InBag(string item) => item.StartsWith("gem_") || item.StartsWith("c2_") || item == "sea_key" || item == "second_link" || item == "chapter3_key";

        protected override string ItemText(string item)
        {
            switch (item)
            {
                case "gem_water": return "A part of the Heart, from the Shrine of Water. It is engraved with a 4.";
                case "gem_fire": return "A part of the Heart, from the Shrine of Fire. It is engraved with a 5.";
                case "gem_earth": return "A part of the Heart, from the Shrine of Earth. It is engraved with a 9.";
                case "gem_wind": return "A part of the Heart, from the Shrine of Winds. It is engraved with a 3.";
                case "sea_key": return "A key grown over with coral. It opens a chest somewhere in this temple.";
                case "second_link": return "Rare artifact: the second link of the Chain.";
                case "chapter3_key": return "It opens the way to the Silent Library.";
                default: return MonsterItemText(item);
            }
        }
    }
}
