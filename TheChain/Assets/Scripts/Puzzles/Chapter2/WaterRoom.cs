using UnityEngine;

namespace TheChain
{
    // Shrine of Water. Vessels of 8, 5 and 3; the 8 starts full. Measure exactly 4 ("half of the sea").
    // Shortest solution: 8→5, 5→3, 3→8, 5→3, 8→5, 5→3  →  (1, 4, 3). Any vessel holding 4 solves it.
    // Shard: appears at the bottom of the big vessel when it is completely empty (e.g. 8→5, 8→3).
    public class WaterRoom : ShrineRoom
    {
        static readonly int[] Cap = { 8, 5, 3 };
        const float Unit = 0.28f;
        static readonly float[] X = { -2f, 0f, 2f };

        readonly int[] vol = { 8, 0, 0 };
        Transform[] water;
        bool shardShown;

        public override Vector3 CameraPos => new Vector3(0, 2.4f, -5.4f);
        public override Vector3 CameraLookAt => new Vector3(0, 1.4f, 0.5f);
        protected override Vector3[] Torches => new[] { new Vector3(-4f, 2.8f, 2.8f), new Vector3(4f, 2.8f, 2.8f) };

        protected override void BuildRoom()
        {
            Shell(new Color(0.6f, 0.75f, 1f));
            Inscription("\"Give the scale half of the sea.\"", new Vector3(0, 4.6f, 2.8f));

            // A shallow pool across the floor.
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 0.01f, 1.8f), new Vector3(9, 0.02f, 1.6f), Build.Glow(new Color(0.1f, 0.3f, 0.6f), 0.5f), name: "Pool");

            water = new Transform[3];
            var tick = Build.Mat(Build.Gold, 0.5f);
            for (int i = 0; i < 3; i++)
            {
                float h = Cap[i] * Unit;
                Build.Prim(PrimitiveType.Cube, transform, new Vector3(X[i], 0.15f, 0.6f), new Vector3(1.2f, 0.3f, 0.9f), stone, name: "Base" + i);
                Build.Prim(PrimitiveType.Cube, transform, new Vector3(X[i], 0.3f + h / 2, 0.75f), new Vector3(1.0f, h, 0.1f), dark, name: "Vessel" + i);
                // side walls of the vessel
                Build.Prim(PrimitiveType.Cube, transform, new Vector3(X[i] - 0.52f, 0.3f + h / 2, 0.5f), new Vector3(0.06f, h, 0.5f), stone);
                Build.Prim(PrimitiveType.Cube, transform, new Vector3(X[i] + 0.52f, 0.3f + h / 2, 0.5f), new Vector3(0.06f, h, 0.5f), stone);
                for (int u = 1; u < Cap[i]; u++)
                    Build.Prim(PrimitiveType.Cube, transform, new Vector3(X[i] + 0.44f, 0.3f + u * Unit, 0.68f), new Vector3(0.1f, 0.015f, 0.02f), tick);
                water[i] = Build.Prim(PrimitiveType.Cube, transform, new Vector3(X[i], 0.3f, 0.55f), new Vector3(0.96f, 0.01f, 0.4f),
                    Build.Glow(new Color(0.2f, 0.55f, 1f), 1.1f), name: "Water" + i).transform;
                Build.Text(Cap[i].ToString(), transform, new Vector3(X[i], 0.15f, 0.12f), 0.05f, Build.Gold);
            }
        }

        void Update()
        {
            for (int i = 0; i < 3; i++)
            {
                float h = Mathf.Max(0.01f, vol[i] * Unit);
                var s = water[i].localScale;
                s.y = Mathf.Lerp(s.y, h, Time.deltaTime * 4f);
                water[i].localScale = s;
                water[i].localPosition = new Vector3(X[i], 0.3f + s.y / 2, 0.55f);
            }
        }

        void Pour(int a, int b)
        {
            int amount = Mathf.Min(vol[a], Cap[b] - vol[b]);
            if (amount == 0) { gm.Toast(vol[a] == 0 ? "That vessel is empty." : "That vessel is already full."); return; }
            vol[a] -= amount; vol[b] += amount;
            Sfx.Play(Sfx.Turn);

            if (vol[0] == 0 && !shardShown)
            {
                shardShown = true;
                if (MakeShard(transform, new Vector3(X[0], 0.45f, 0.35f)) != null) gm.Toast("Something glints at the bottom of the empty vessel.");
            }
            if (!solved)
                for (int i = 0; i < 3; i++)
                    if (vol[i] == 4)
                    {
                        RevealGem(Gems.Water, new Vector3(0, 0.2f, 1.8f), new Vector3(0, 2.9f, 1.4f));
                        Solve();
                        break;
                    }
        }

        void Refill()
        {
            vol[0] = 8; vol[1] = 0; vol[2] = 0;
            Sfx.Play(Sfx.Turn);
        }

        static readonly int[,] Moves = { { 0, 1 }, { 0, 2 }, { 1, 0 }, { 1, 2 }, { 2, 0 }, { 2, 1 } };

        public override void DrawControls(Rect p)
        {
            float bw = 118, gap = 10, total = 6 * bw + 5 * gap + 20 + 150, x = p.x + p.width / 2 - total / 2;
            for (int m = 0; m < 6; m++)
            {
                int a = Moves[m, 0], b = Moves[m, 1];
                if (gm.Btn(new Rect(x + m * (bw + gap), p.y + 18, bw, 55), Cap[a] + " → " + Cap[b])) Pour(a, b);
            }
            if (gm.Btn(new Rect(x + 6 * (bw + gap) + 20, p.y + 18, 150, 55), "Refill")) Refill();
            gm.Text(new Rect(p.x + 30, p.y + 88, p.width - 60, 40),
                Loc.T("Pour from one vessel into another.") + "   " + vol[0] + " · " + vol[1] + " · " + vol[2],
                new GUIStyle(gm.BodyStyle) { fontSize = 16, alignment = TextAnchor.MiddleCenter }, false);
        }
    }
}
