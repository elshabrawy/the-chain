using UnityEngine;

namespace TheChain
{
    // Shrine of Fire. Five braziers in a ring; touching one flips it and its two neighbours.
    // Start: I, II, III lit. Goal: all five lit. Unique answer: touch every brazier except II (any order).
    // Shard: appears in the centre when every brazier is dark (touch II from the start).
    public class FireRoom : ShrineRoom
    {
        const int N = 5;
        static readonly string[] Roman = { "I", "II", "III", "IV", "V" };
        static readonly bool[] Start = { true, true, true, false, false };

        readonly bool[] lit = (bool[])Start.Clone();
        GameObject[] flames;
        Light[] lights;
        bool shardShown;

        public override Vector3 CameraPos => new Vector3(0, 3.6f, -5.2f);
        public override Vector3 CameraLookAt => new Vector3(0, 0.8f, 0.8f);

        Vector3 Pos(int i)
        {
            float a = (i * 72f - 90f) * Mathf.Deg2Rad; // I at the front, then II on the right, and around
            return new Vector3(Mathf.Cos(a) * 2.3f, 0, Mathf.Sin(a) * 1.6f + 0.9f);
        }

        protected override void BuildRoom()
        {
            Shell(new Color(1f, 0.6f, 0.45f), 0.3f);
            Inscription("\"Five fires, one heart. Each flame wakes its neighbours.\"", new Vector3(0, 4.4f, 2.8f));

            // Ring drawn on the floor, linking neighbours.
            Build.Prim(PrimitiveType.Cylinder, transform, new Vector3(0, 0.01f, 0.9f), new Vector3(4.8f, 0.01f, 3.4f), Build.Mat(new Color(0.3f, 0.2f, 0.15f)), name: "Ring");

            flames = new GameObject[N];
            lights = new Light[N];
            var bronze = Build.Mat(new Color(0.55f, 0.38f, 0.2f), 0.5f);
            for (int i = 0; i < N; i++)
            {
                var root = new GameObject("Brazier" + i).transform;
                root.SetParent(transform, false);
                root.localPosition = Pos(i);
                Build.Prim(PrimitiveType.Cylinder, root, new Vector3(0, 0.45f, 0), new Vector3(0.25f, 0.45f, 0.25f), stone, name: "Leg");
                Build.Prim(PrimitiveType.Cylinder, root, new Vector3(0, 0.95f, 0), new Vector3(0.7f, 0.08f, 0.7f), bronze, name: "Bowl");
                flames[i] = Build.Prim(PrimitiveType.Sphere, root, new Vector3(0, 1.2f, 0), new Vector3(0.4f, 0.55f, 0.4f), Build.Glow(new Color(1f, 0.5f, 0.12f), 3f), name: "Flame");
                var l = new GameObject("Light").AddComponent<Light>();
                l.transform.SetParent(root, false);
                l.transform.localPosition = new Vector3(0, 1.4f, 0);
                l.type = LightType.Point; l.range = 3.5f; l.intensity = 1.4f; l.color = new Color(1f, 0.6f, 0.3f);
                lights[i] = l;
                Build.Text(Roman[i], root, new Vector3(0, 0.55f, -0.27f), 0.04f, Build.Gold);
            }
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < N; i++) { flames[i].SetActive(lit[i]); lights[i].enabled = lit[i]; }
        }

        void Touch(int i)
        {
            for (int d = -1; d <= 1; d++) lit[(i + d + N) % N] ^= true;
            Sfx.Play(Sfx.Turn);
            Refresh();

            bool all = true, none = true;
            foreach (var b in lit) { all &= b; none &= !b; }
            if (none && !shardShown)
            {
                shardShown = true;
                if (MakeShard(transform, new Vector3(0, 0.3f, 0.9f)) != null) gm.Toast("In the darkness, something glows between the braziers.");
            }
            if (all && !solved)
            {
                RevealGem(Gems.Fire, new Vector3(0, 0.1f, 0.9f), new Vector3(0, 2.4f, 0.9f));
                Solve();
            }
        }

        void ResetFires()
        {
            for (int i = 0; i < N; i++) lit[i] = Start[i];
            Sfx.Play(Sfx.Turn);
            Refresh();
        }

        public override void OnWorldClick(RaycastHit hit)
        {
            base.OnWorldClick(hit);
            int i = Index(hit, "Brazier");
            if (i >= 0) Touch(i);
        }

        public override void DrawControls(Rect p)
        {
            float bw = 90, gap = 12, total = N * bw + (N - 1) * gap + 20 + 150, x = p.x + p.width / 2 - total / 2;
            for (int i = 0; i < N; i++)
                if (gm.Btn(new Rect(x + i * (bw + gap), p.y + 18, bw, 55), Roman[i])) Touch(i);
            if (gm.Btn(new Rect(x + N * (bw + gap) + 20, p.y + 18, 150, 55), "Reset")) ResetFires();
            gm.Text(new Rect(p.x + 30, p.y + 88, p.width - 60, 40), "Touch a brazier (or its button). Light all five.",
                new GUIStyle(gm.BodyStyle) { fontSize = 16, alignment = TextAnchor.MiddleCenter });
        }
    }
}
