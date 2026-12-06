using UnityEngine;

namespace TheChain
{
    // Shrine of Earth. A balance holds a block marked IX. Four stones carry the Chapter 1 symbols, and
    // each weighs its hidden number: Sun 7, Eye 1, Moon 3, Star 5. Only Eye + Moon + Star = 9 balances it.
    // Shard: hidden under the Sun stone; it shows when the Sun stone is lifted onto the pan.
    public class EarthRoom : ShrineRoom
    {
        static readonly Build.Sym[] Syms = { Build.Sym.Sun, Build.Sym.Eye, Build.Sym.Moon, Build.Sym.Star };
        static readonly string[] Names = { "SUN", "EYE", "MOON", "STAR" };
        static readonly int[] Weight = { 7, 1, 3, 5 };
        const int Target = 9;

        static readonly Vector3 Pivot = new Vector3(0, 2.6f, 1.2f);
        const float Arm = 1.7f;

        readonly bool[] onPan = new bool[4];
        Transform beam, leftPan, rightPan;
        Transform[] stones;
        Vector3[] pedestalTop;
        float tilt = -14f, tiltTarget = -14f;
        bool shardShown;

        public override Vector3 CameraPos => new Vector3(0, 2.6f, -5.2f);
        public override Vector3 CameraLookAt => new Vector3(0, 1.6f, 0.8f);
        protected override Vector3[] Torches => new[] { new Vector3(-4f, 2.8f, 2.8f), new Vector3(4f, 2.8f, 2.8f) };

        protected override void BuildRoom()
        {
            Shell(new Color(0.85f, 0.8f, 0.65f));
            Inscription("\"The symbols remember their weight. Balance the nine.\"", new Vector3(0, 4.7f, 2.8f));

            var bronze = Build.Mat(new Color(0.55f, 0.42f, 0.22f), 0.6f);
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 1.3f, 1.2f), new Vector3(0.25f, 2.6f, 0.25f), stone, name: "Post");
            beam = new GameObject("Beam").transform;
            beam.SetParent(transform, false);
            beam.localPosition = Pivot;
            Build.Prim(PrimitiveType.Cube, beam, Vector3.zero, new Vector3(Arm * 2 + 0.2f, 0.12f, 0.15f), bronze);

            leftPan = MakePan("LeftPan", bronze);
            rightPan = MakePan("RightPan", bronze);
            Build.Prim(PrimitiveType.Cube, rightPan, new Vector3(0, 0.3f, 0), new Vector3(0.6f, 0.5f, 0.5f), dark, name: "Block");
            Build.Text("IX", rightPan, new Vector3(0, 0.3f, -0.27f), 0.05f, Build.Gold);

            // Four pedestals in front, each holding a symbol stone.
            stones = new Transform[4];
            pedestalTop = new Vector3[4];
            var face = Build.Glow(Build.Gold, 0.5f);
            for (int i = 0; i < 4; i++)
            {
                float x = -2.7f + i * 1.8f;
                if (Mathf.Abs(x) < 1f) x += Mathf.Sign(x) * 0.6f; // keep the middle clear for the post
                Build.Prim(PrimitiveType.Cube, transform, new Vector3(x, 0.4f, -0.6f), new Vector3(0.8f, 0.8f, 0.8f), stone, name: "Pedestal" + i);
                pedestalTop[i] = new Vector3(x, 1.05f, -0.6f);
                var s = new GameObject("Stone" + i).transform;
                s.SetParent(transform, false);
                s.localPosition = pedestalTop[i];
                Build.Prim(PrimitiveType.Cube, s, Vector3.zero, new Vector3(0.5f, 0.5f, 0.5f), Look.Stone(new Color(0.5f, 0.47f, 0.42f), 1f), name: "Body");
                Build.Symbol(Syms[i], s, new Vector3(0, 0, -0.27f), 0.5f, face);
                stones[i] = s;
            }
        }

        Transform MakePan(string n, Material m)
        {
            var pan = new GameObject(n).transform;
            pan.SetParent(transform, false);
            Build.Prim(PrimitiveType.Cylinder, pan, Vector3.zero, new Vector3(1.2f, 0.04f, 0.9f), m);
            return pan;
        }

        void Update()
        {
            tilt = Mathf.Lerp(tilt, tiltTarget, Time.deltaTime * 3f);
            beam.localRotation = Quaternion.Euler(0, 0, tilt);
            var rot = Quaternion.Euler(0, 0, tilt);
            leftPan.localPosition = Pivot + rot * new Vector3(-Arm, 0, 0) + Vector3.down * 1.0f;
            rightPan.localPosition = Pivot + rot * new Vector3(Arm, 0, 0) + Vector3.down * 1.0f;

            int slot = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector3 target = onPan[i]
                    ? leftPan.localPosition + new Vector3(-0.55f + (slot++) * 0.36f, 0.28f, 0) // side by side on the pan
                    : pedestalTop[i];
                stones[i].localPosition = Vector3.Lerp(stones[i].localPosition, target, Time.deltaTime * 6f);
                stones[i].localScale = Vector3.Lerp(stones[i].localScale, Vector3.one * (onPan[i] ? 0.7f : 1f), Time.deltaTime * 6f);
            }
        }

        void Toggle(int i)
        {
            onPan[i] = !onPan[i];
            Sfx.Play(Sfx.Turn);
            if (i == 0 && onPan[i] && !shardShown)
            {
                shardShown = true;
                if (MakeShard(transform, pedestalTop[0] + new Vector3(0, -0.1f, 0)) != null) gm.Toast("Under the Sun stone, something glints.");
            }
        }

        void Release()
        {
            int sum = 0, count = 0;
            for (int i = 0; i < 4; i++) if (onPan[i]) { sum += Weight[i]; count++; }
            if (count == 0) { gm.Toast("The left pan is empty."); return; }
            tiltTarget = Mathf.Clamp((sum - Target) * 3f, -14f, 14f);
            Sfx.Play(Sfx.Turn);
            if (sum == Target)
            {
                if (!solved) RevealGem(Gems.Earth, new Vector3(0, 0.1f, 2.2f), new Vector3(0, 3.6f, 1.2f));
                Solve();
            }
            else Wrong(sum < Target ? "The left pan rises. Too light." : "The left pan sinks. Too heavy.");
        }

        public override void OnWorldClick(RaycastHit hit)
        {
            base.OnWorldClick(hit);
            int i = Index(hit, "Stone");
            if (i < 0) i = Index(hit, "Pedestal");
            if (i >= 0) Toggle(i);
        }

        public override void DrawControls(Rect p)
        {
            float bw = 135, gap = 12, total = 4 * bw + 3 * gap + 20 + 200, x = p.x + p.width / 2 - total / 2;
            for (int i = 0; i < 4; i++)
                if (gm.Btn(new Rect(x + i * (bw + gap), p.y + 18, bw, 55), (onPan[i] ? "▼ " : "▲ ") + Loc.T(Names[i]))) Toggle(i);
            if (gm.Btn(new Rect(x + 4 * (bw + gap) + 20, p.y + 18, 200, 55), "Release the scale")) Release();
            gm.Text(new Rect(p.x + 30, p.y + 88, p.width - 60, 40), "Put stones on the left pan, then release the scale.",
                new GUIStyle(gm.BodyStyle) { fontSize = 16, alignment = TextAnchor.MiddleCenter });
        }
    }
}
