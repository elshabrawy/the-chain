using UnityEngine;

namespace TheChain
{
    // The three floors of the Forgotten Temple: the rooms between the puzzle rooms, the stairs and the monsters.
    public partial class TempleLevel
    {
        void BuildFloors()
        {
            floors.Add(new FloorPlan
            {
                area = new[] { Rect.MinMaxRect(-12, -25, 6, 6.5f), Rect.MinMaxRect(6, -25, 30, 5.97f) },
                start = new Vector3(0, 0.05f, 3), startYaw = 90,
                lairs = new[] { new Vector3(26, 0, -21), new Vector3(1, 0, -21), new Vector3(24, 0, -1.5f), new Vector3(-6, 0, 2.5f) },
                kind = MonsterBody.Kind.Guardian, monster = "The Stone Guardian", hp = 3, speed = 2.3f,
                key = "c1_key_2", stone = "c1_stone_1", openFlag = "c1_open_2", bossFlag = "c1_boss_1",
            });
            floors.Add(new FloorPlan
            {
                area = new[] { Rect.MinMaxRect(-10, 6.5f, 6, 16.9f), Rect.MinMaxRect(6, 5.97f, 45, 15.97f), Rect.MinMaxRect(18, 15.97f, 45, 23) },
                start = new Vector3(-5.4f, 0.05f, 11.5f), startYaw = 90,
                lairs = new[] { new Vector3(40, 0, 20), new Vector3(33, 0, 10), new Vector3(22, 0, 8), new Vector3(3, 0, 14.5f) },
                kind = MonsterBody.Kind.Shade, monster = "The Hungry Shade", hp = 8, speed = 2.6f,
                key = "c1_key_3", stone = "c1_stone_2", openFlag = "c1_open_3", bossFlag = "c1_boss_2",
            });
            floors.Add(new FloorPlan
            {
                area = new[] { Rect.MinMaxRect(6, 15.97f, 18, 24.5f), Rect.MinMaxRect(6, 24.5f, 22, 37), Rect.MinMaxRect(-10, 17, 6, 33) },
                start = new Vector3(-5.4f, 0.05f, 25), startYaw = 90,
                lairs = new[] { new Vector3(19, 0, 34), new Vector3(9, 0, 28), new Vector3(3, 0, 30), new Vector3(14.5f, 0, 18) },
                kind = MonsterBody.Kind.HornedKing, monster = "The Horned King", hp = 15, speed = 2.85f, size = 1.12f,
                stone = "c1_stone_3", bossFlag = "c1_boss_3",
            });

            BuildCrypt();
            BuildCloisterAndGallery();
            BuildTopFloor();

            // The alcoves behind the puzzle doors
            CorridorZ(24, 4, 5.8f, 3); WallX(5.8f, 22.2f, 25.8f, H);           // great door: part 3 of the Chain Stone
            CorridorZ(14.5f, 4, 5.8f, 2); WallX(5.8f, 13.2f, 15.8f, H);        // silver door
            Charm("charm_b", new Vector3(14.5f, 1.0f, 5.2f));
            CorridorZ(14.5f, 14, 15.8f, 2); WallX(15.8f, 13.2f, 15.8f, H);     // ring gate
            Charm("charm_c", new Vector3(14.5f, 1.0f, 15.2f));

            Look.Dust(transform, new Vector3(9, 1.5f, -9), new Vector3(38, 3, 28));
            Look.Dust(transform, new Vector3(18, 1.5f, 14), new Vector3(48, 3, 14));
            Look.Dust(transform, new Vector3(6, 1.5f, 27), new Vector3(28, 3, 18));
        }

        // ---------------- Floor 1: the crypt and the ossuary, under all three rooms ----------------

        void BuildCrypt()
        {
            Chamber(-1, 29, -24, -12, new[] { new Gap(1.5f, 2), new Gap(14.2f, 1.8f), new Gap(23, 1.8f) }, None, None, None);
            WallZ(10, -24, -12, H, new Gap(-15, 2.2f), new Gap(-21, 2.2f));
            CorridorZ(1.5f, -12, -6, 2);
            CorridorZ(14.2f, -12, -10, 1.8f);
            CorridorZ(23, -12, -10, 1.8f);
            NameArea("The Crypt", Rect.MinMaxRect(-1, -24, 10, -12));
            NameArea("The Ossuary", Rect.MinMaxRect(10, -24, 29, -12));

            Coffin(4, -15.5f, false); Coffin(7, -15.5f, false);
            Coffin(4, -21, false); Coffin(7, -21, false);
            Column(14, -18); Column(18.5f, -15.2f); Column(18.5f, -20.8f); Column(23, -18); Column(26.5f, -15.2f);
            Look.Torch(transform, new Vector3(5.5f, 2.3f, -12.25f));
            Look.Torch(transform, new Vector3(18.5f, 2.3f, -12.25f));
            Lamp(new Vector3(23, 2.6f, -21));

            KeyChest(new Vector3(28.2f, 0, -22.5f), 90, "BronzeChest", "bronze_key", "Open the bronze chest", "Locked. There is a bronze keyhole.", "charm_a", new Color(0.7f, 0.45f, 0.2f));
            Stairs(new Vector3(0.9f, 0, -18), -90, 0, 1, new Vector3(-5.4f, 0.05f, 11.5f), 90);
        }

        // ---------------- Floor 2 ----------------

        void BuildCloisterAndGallery()
        {
            CorridorX(5, 7, 9, 2);
            CorridorX(17, 19, 7.6f, 1.8f);
            CorridorX(29, 31, 12.8f, 2);
            CorridorX(29, 31, 18, 1.8f);

            Chamber(-9, 5, 7, 16, None, new[] { new Gap(9, 2) }, None, None);
            NameArea("The Shadow Cloister", Rect.MinMaxRect(-9, 7, 5, 16));
            Column(-3, 9.6f); Column(-3, 13.4f); Column(1.2f, 9.6f); Column(1.2f, 13.4f);
            Look.Torch(transform, new Vector3(-1, 2.3f, 15.75f));

            Chamber(31, 43, 8, 22, None, None, None, new[] { new Gap(12.8f, 2), new Gap(18, 1.8f) });
            NameArea("The Bone Gallery", Rect.MinMaxRect(31, 8, 43, 22));
            Column(34.5f, 15.4f); Column(38, 11.5f); Column(38, 18.8f);
            Coffin(35, 10, true); Coffin(35, 20.4f, true);
            Look.Torch(transform, new Vector3(37, 2.3f, 21.75f));
            Lamp(new Vector3(37, 2.6f, 13));

            Stairs(new Vector3(-7.2f, 0, 11.5f), -90, 1, 0, new Vector3(2.6f, 0.05f, -18), 90);
            Stairs(new Vector3(41.2f, 0, 15), 90, 1, 2, new Vector3(-5.4f, 0.05f, 25), 90);
        }

        // ---------------- Floor 3: a ring around the altar ----------------

        void BuildTopFloor()
        {
            CorridorX(5, 7, 20.5f, 2);
            CorridorX(5, 7, 30, 2);
            CorridorZ(16.05f, 24, 26, 1.5f);

            Chamber(-9, 5, 18, 32, None, new[] { new Gap(20.5f, 2), new Gap(30, 2) }, None, None);
            NameArea("The Horned King's Hall", Rect.MinMaxRect(-9, 18, 5, 32));
            Column(-3, 21.5f); Column(-3, 28.5f); Column(1, 25);
            var red = Build.Mat(new Color(0.35f, 0.06f, 0.06f));
            Cube(new Vector3(-2, 0.3f, 31), new Vector3(3, 0.6f, 1.6f), wallMat, "Dais");
            Cube(new Vector3(-2, 1.5f, 31.5f), new Vector3(1.5f, 2.2f, 0.3f), red, "Throne");
            Cube(new Vector3(-2, 0.9f, 31.1f), new Vector3(1.3f, 0.5f, 0.8f), red, "Throne");
            Look.Torch(transform, new Vector3(-4.6f, 2.3f, 31.75f));
            Look.Torch(transform, new Vector3(0.8f, 2.3f, 31.75f));

            Chamber(7, 21, 26, 36, None, None, new[] { new Gap(16.05f, 1.5f) }, new[] { new Gap(30, 2) });
            NameArea("The Star Chapel", Rect.MinMaxRect(7, 26, 21, 36));
            Column(11, 29); Column(11, 33); Column(16.5f, 31.5f);
            SymbolAt(3, transform, new Vector3(14, 2.0f, 35.8f), 1.6f, goldGlow);
            Look.Torch(transform, new Vector3(9.5f, 2.3f, 35.75f));
            Look.Torch(transform, new Vector3(18.5f, 2.3f, 35.75f));

            Stairs(new Vector3(-7.2f, 0, 25), -90, 2, 1, new Vector3(39.4f, 0.05f, 15), -90);
        }
    }
}
