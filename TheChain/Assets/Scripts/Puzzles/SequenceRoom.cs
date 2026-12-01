using UnityEngine;

namespace TheChain
{
    // P3 — The Hidden Sequence. Pillars: SUN · 13 · 25 · 49 · ?  (x2 - 1, Sun = 7)  → 97.
    public class SequenceRoom : PuzzleRoom
    {
        readonly int[] dial = new int[2];
        Renderer[] pillarTops;
        Transform key;
        float flashUntil;

        public override Vector3 CameraPos => new Vector3(0, 2.6f, -5.5f);
        public override Vector3 CameraLookAt => new Vector3(0, 1.6f, 1f);

        protected override Vector3[] Torches => new[] { new Vector3(-4.2f, 2.9f, 4.25f), new Vector3(4.2f, 2.9f, 4.25f) };

        protected override void BuildRoom()
        {
            var stone = Look.Stone(Build.Stone, 2f);
            var dark = Look.Stone(Build.DarkStone, 3f);

            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.type = LightType.Directional; l.intensity = 0.8f; l.color = new Color(0.75f, 0.8f, 1f);
            l.transform.rotation = Quaternion.Euler(40, 10, 0);
            l.shadows = LightShadows.Soft;

            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, -0.05f, 0), new Vector3(14, 0.1f, 10), dark, name: "Floor");
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 3f, 4.5f), new Vector3(14, 6f, 0.3f), stone, name: "Wall");
            Build.Text("\"Every answer creates another question.\"", transform, new Vector3(0, 4.6f, 4.3f), 0.04f, new Color(0.8f, 0.7f, 0.5f));

            string[] labels = { "", "13", "25", "49", "?" };
            pillarTops = new Renderer[5];
            for (int i = 0; i < 5; i++)
            {
                float a = Mathf.Lerp(-55, 55, i / 4f) * Mathf.Deg2Rad;
                var pos = new Vector3(Mathf.Sin(a) * 4.2f, 0, Mathf.Cos(a) * 3.2f - 0.6f);
                Build.Prim(PrimitiveType.Cylinder, transform, pos + new Vector3(0, 1.1f, 0), new Vector3(0.6f, 1.1f, 0.6f), stone, name: "Pillar" + i);
                pillarTops[i] = Build.Prim(PrimitiveType.Cube, transform, pos + new Vector3(0, 2.3f, 0), new Vector3(0.8f, 0.2f, 0.8f), Look.Stone(Build.DarkStone, 3f)).GetComponent<Renderer>();
                if (i == 0)
                    Build.Sun(transform, pos + new Vector3(0, 1.6f, -0.35f), 0.9f, Build.Glow(Build.Gold, 0.6f), false);
                else
                    Build.Text(labels[i], transform, pos + new Vector3(0, 1.6f, -0.33f), 0.06f, Build.Gold);
            }

            // Floor dial plate and the hidden key.
            Build.Prim(PrimitiveType.Cylinder, transform, new Vector3(0, 0.03f, 0.2f), new Vector3(1.4f, 0.03f, 1.4f), Build.Mat(new Color(0.32f, 0.3f, 0.3f)), name: "DialPlate");
            key = new GameObject("SilverKey").transform;
            key.SetParent(transform, false);
            key.localPosition = new Vector3(0, -0.5f, 0.2f);
            var silver = Build.Glow(new Color(0.8f, 0.82f, 0.88f), 0.4f);
            Build.Prim(PrimitiveType.Cylinder, key, new Vector3(0, 0.25f, 0), new Vector3(0.05f, 0.25f, 0.05f), silver);
            Build.Prim(PrimitiveType.Sphere, key, new Vector3(0, 0.55f, 0), new Vector3(0.2f, 0.2f, 0.05f), silver);
            Build.Prim(PrimitiveType.Cube, key, new Vector3(0.06f, 0.05f, 0), new Vector3(0.1f, 0.05f, 0.03f), silver);
        }

        void Submit()
        {
            int v = dial[0] * 10 + dial[1];
            if (v.ToString() == def.solution)
            {
                for (int i = 0; i < 5; i++) Build.SetGlow(pillarTops[i], Build.Gold, 1.5f);
                var p5 = pillarTops[4].transform.localPosition;
                MakeShard(transform, p5 + new Vector3(0, 0.35f, 0));
                Solve();
            }
            else
            {
                flashUntil = Time.time + 1.2f;
                Wrong(v == 0 ? "The dial will not turn to zero." : "The chain breaks after 49.");
            }
        }

        void Update()
        {
            if (solved)
            {
                key.localPosition = Vector3.Lerp(key.localPosition, new Vector3(0, 0.9f, 0.2f), Time.deltaTime * 1.5f);
                key.Rotate(0, 60 * Time.deltaTime, 0);
            }
            else
            {
                bool flash = Time.time < flashUntil && Mathf.Sin(Time.time * 20f) > 0;
                Build.SetGlow(pillarTops[4], new Color(1f, 0.2f, 0.15f), flash ? 1.5f : 0f);
            }
        }

        public override void DrawControls(Rect p)
        {
            float x0 = p.x + p.width / 2 - 200, y = p.y + 15;
            gm.Text(new Rect(x0 - 160, y + 35, 150, 40), "Floor dial", gm.GoldStyle);
            for (int i = 0; i < 2; i++)
            {
                float x = x0 + i * 90;
                if (gm.Btn(new Rect(x, y, 70, 35), "▲")) dial[i] = (dial[i] + 1) % 10;
                GUI.Label(new Rect(x, y + 35, 70, 45), dial[i].ToString(), new GUIStyle(gm.GoldStyle) { fontSize = 34, alignment = TextAnchor.MiddleCenter });
                if (gm.Btn(new Rect(x, y + 80, 70, 35), "▼")) dial[i] = (dial[i] + 9) % 10;
            }
            if (gm.Btn(new Rect(x0 + 200, y + 30, 160, 60), "Turn dial")) Submit();
        }
    }
}
