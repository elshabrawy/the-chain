using UnityEngine;

namespace TheChain
{
    // The Heart Gate (Chapter 2 finale). Four sockets around the Heart: North, East, South, West.
    // "Where the sun is born, the smallest begins. Follow the sun's path, each greater than the last."
    // The sun rises in the East (carved on the right) and travels E → S → W → N (clockwise on the gate).
    // Gem numbers: Topaz 3, Sapphire 4, Ruby 5, Emerald 9  →  E Topaz, S Sapphire, W Ruby, N Emerald.
    public class HeartRoom : ShrineRoom
    {
        static readonly string[] Dir = { "North", "East", "South", "West" };
        static readonly Vector3[] Offset = { new Vector3(0, 1.25f, 0), new Vector3(1.25f, 0, 0), new Vector3(0, -1.25f, 0), new Vector3(-1.25f, 0, 0) };
        static readonly int[] Answer = { Gems.Earth, Gems.Wind, Gems.Water, Gems.Fire };
        static readonly Vector3 Heart = new Vector3(0, 2.5f, 0.6f);

        readonly int[] slot = { -1, -1, -1, -1 };
        Renderer[] rings;
        GameObject[] placed;
        Transform gate;
        Renderer heartCore;

        public override Vector3 CameraPos => new Vector3(0, 2.5f, -5.2f);
        public override Vector3 CameraLookAt => new Vector3(0, 2.4f, 0.6f);
        protected override Vector3[] Torches => new[] { new Vector3(-3.6f, 2.8f, 0.7f), new Vector3(3.6f, 2.8f, 0.7f) };

        protected override void BuildRoom()
        {
            Shell(new Color(0.75f, 0.75f, 0.9f), 0.7f, 1.2f);
            Inscription("\"Where the sun is born, the smallest begins.\"", new Vector3(0, 4.7f, 0.95f), 0.03f);
            Inscription("\"Follow the sun's path, each greater than the last.\"", new Vector3(0, 4.35f, 0.95f), 0.03f);

            // Daylight behind the gate, hidden until it rises.
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 2.1f, 1.04f), new Vector3(3.3f, 4.0f, 0.01f), Build.Glow(new Color(1f, 0.9f, 0.7f), 2.5f), name: "Daylight");
            gate = Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 2.1f, 0.95f), new Vector3(3.6f, 4.2f, 0.2f), Build.Mat(new Color(0.3f, 0.28f, 0.27f)), name: "Gate").transform;

            // Sunrise carving on the East (right), moonset on the West (left).
            Build.Sun(transform, new Vector3(2.9f, 2.5f, 0.7f), 1.1f, Build.Glow(Build.Gold, 0.8f), false);
            Build.Symbol(Build.Sym.Moon, transform, new Vector3(-2.9f, 2.5f, 0.7f), 1.1f, Build.Glow(new Color(0.75f, 0.8f, 1f), 0.6f));

            heartCore = Build.Prim(PrimitiveType.Cylinder, transform, Heart, new Vector3(0.9f, 0.05f, 0.9f), Build.Mat(new Color(0.25f, 0.22f, 0.22f)), new Vector3(90, 0, 0), "HeartCore").GetComponent<Renderer>();

            rings = new Renderer[4];
            placed = new GameObject[4];
            for (int i = 0; i < 4; i++)
                rings[i] = Build.Prim(PrimitiveType.Cylinder, transform, Heart + Offset[i], new Vector3(0.6f, 0.04f, 0.6f), Build.Mat(new Color(0.2f, 0.2f, 0.22f)), new Vector3(90, 0, 0), "Socket" + i).GetComponent<Renderer>();
        }

        void Cycle(int i, int dir)
        {
            slot[i] = ((slot[i] + 1 + dir + 5) % 5) - 1; // -1 (empty), 0..3
            Sfx.Play(Sfx.Turn);
            Build.SetGlow(rings[i], Color.black, 0);
            if (placed[i] != null) Destroy(placed[i]);
            if (slot[i] >= 0) placed[i] = Gems.Make(slot[i], transform, Heart + Offset[i] + new Vector3(0, 0, -0.15f), 0.3f);
        }

        void SetHeart()
        {
            for (int i = 0; i < 4; i++) if (slot[i] < 0) { gm.Toast("Every socket needs a gem part."); return; }
            for (int i = 0; i < 4; i++) for (int j = i + 1; j < 4; j++)
                if (slot[i] == slot[j]) { gm.Toast("Each part can only be used once."); return; }

            bool all = true;
            for (int i = 0; i < 4; i++)
            {
                bool right = slot[i] == Answer[i];
                Build.SetGlow(rings[i], right ? new Color(0.4f, 1f, 0.5f) : Color.black, right ? 1.2f : 0);
                all &= right;
            }
            if (all)
            {
                Build.SetGlow(heartCore, Color.white, 2.5f);
                Solve();
            }
            else Wrong("Some sockets stay dark.");
        }

        void Update()
        {
            if (!solved) return;
            gate.localPosition = Vector3.Lerp(gate.localPosition, new Vector3(0, 6.5f, 0.95f), Time.deltaTime * 0.8f);
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, new Color(0.5f, 0.45f, 0.35f), Time.deltaTime * 0.5f);
        }

        void OnDestroy() => Look.Atmosphere(); // undo the daylight when leaving

        public override void OnWorldClick(RaycastHit hit)
        {
            base.OnWorldClick(hit);
            int i = Index(hit, "Socket");
            if (i >= 0 && !solved) Cycle(i, 1);
            if (hit.collider.name == "HeartCore") gm.Toast("The Heart is cold. Four sockets wait around it.");
        }

        public override void DrawControls(Rect p)
        {
            float cw = 210, gap = 10, total = 4 * cw + 3 * gap + 20 + 190, x = p.x + p.width / 2 - total / 2;
            var label = new GUIStyle(gm.GoldStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 15 };
            for (int i = 0; i < 4; i++)
            {
                float cx = x + i * (cw + gap);
                gm.Text(new Rect(cx, p.y + 6, cw, 24), Dir[i], label);
                GUI.enabled = !solved;
                if (gm.Btn(new Rect(cx, p.y + 32, 46, 50), "◄")) Cycle(i, -1);
                string name = slot[i] < 0 ? Loc.T("empty") : Loc.T(Gems.Names[slot[i]]) + " " + Gems.Numbers[slot[i]];
                gm.Text(new Rect(cx + 46, p.y + 32, cw - 92, 50), name, new GUIStyle(label) { fontSize = 14 }, false);
                if (gm.Btn(new Rect(cx + cw - 46, p.y + 32, 46, 50), "►")) Cycle(i, 1);
                GUI.enabled = true;
            }
            GUI.enabled = !solved;
            if (gm.Btn(new Rect(x + 4 * (cw + gap) + 20, p.y + 30, 190, 55), "Set the Heart")) SetHeart();
            GUI.enabled = true;
            gm.Text(new Rect(p.x + 30, p.y + 95, p.width - 60, 40), "Tip: each gem part shows the number its shrine gave.",
                new GUIStyle(gm.BodyStyle) { fontSize = 15, alignment = TextAnchor.MiddleCenter });
        }
    }
}
