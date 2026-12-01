using UnityEngine;
using UnityEngine.Rendering;

namespace TheChain
{
    // P1 — The First Symbol. Place a piece in the torchlight and rotate it until its shadow
    // fills the glowing Sun outline. Only the crown at 90° (or 270°) casts the 7-ray sun.
    public class ShadowRoom : PuzzleRoom
    {
        class Piece { public Transform t; public Vector3 home; public int step; public bool isCrown; public string name; }

        Piece[] pieces;
        Piece staged;
        Renderer[] outline;
        Light torch;
        static readonly Vector3 StagePos = new Vector3(0, 1.25f, 0);

        public override Vector3 CameraPos => new Vector3(2.6f, 2.2f, -4.2f);
        public override Vector3 CameraLookAt => new Vector3(0, 1.2f, 1.2f);

        protected override Vector3[] Torches => new[] { new Vector3(-3.6f, 2.3f, 2.9f), new Vector3(3.6f, 2.3f, 2.9f) };

        protected override void BuildRoom()
        {
            var stone = Look.Stone(Build.Stone, 2f);
            var dark = Look.Stone(Build.DarkStone, 3f);
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, -0.05f, 0), new Vector3(10, 0.1f, 10), dark, name: "Floor");
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 2.5f, 3.1f), new Vector3(10, 5, 0.2f), stone, name: "Wall");
            Build.Prim(PrimitiveType.Cylinder, transform, new Vector3(0, 0.5f, 0), new Vector3(0.6f, 0.5f, 0.6f), stone, name: "Stage");

            torch = new GameObject("Torch").AddComponent<Light>();
            torch.transform.SetParent(transform, false);
            torch.transform.localPosition = new Vector3(0, 1.25f, -3f);
            torch.transform.LookAt(new Vector3(0, 1.25f, 3f));
            torch.type = LightType.Spot; torch.spotAngle = 70; torch.range = 20; torch.intensity = 6;
            torch.color = new Color(1f, 0.78f, 0.5f);
            torch.shadows = LightShadows.Hard; torch.shadowStrength = 1f;
            Build.Prim(PrimitiveType.Sphere, transform, new Vector3(0, 1.25f, -3.05f), Vector3.one * 0.15f, Build.Glow(new Color(1, 0.6f, 0.2f), 3f), name: "Flame");

            // Glowing target outline where the correct shadow lands (magnified x2).
            var target = Build.Sun(transform, new Vector3(0, 1.25f, 2.99f), 2f, Build.Glow(Build.Gold, 0.35f), false);
            outline = target.GetComponentsInChildren<Renderer>();
            foreach (var r in outline) { r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; }
            Build.Text("Seven lights for the first answer", transform, new Vector3(0, 3.6f, 2.98f), 0.03f, new Color(0.7f, 0.6f, 0.4f));

            // Side pedestals with the three pieces.
            pieces = new Piece[3];
            pieces[0] = MakePiece("Broken Block", new Vector3(-2.3f, 0.95f, -0.6f), false, t =>
                Build.Prim(PrimitiveType.Cube, t, Vector3.zero, new Vector3(0.45f, 0.5f, 0.3f), stone, new Vector3(0, 0, 12)));
            pieces[1] = MakePiece("Crown", new Vector3(2.3f, 0.95f, -0.6f), true, t =>
            {
                var s = Build.Sun(t, Vector3.zero, 1f, Build.Mat(Build.Gold, 0.5f));
                s.transform.localEulerAngles = new Vector3(0, 90, 0); // edge-on at 0°, face-on at 90°/270°
            });
            pieces[2] = MakePiece("Urn", new Vector3(-1.2f, 0.95f, -1.8f), false, t =>
            {
                Build.Prim(PrimitiveType.Sphere, t, Vector3.zero, new Vector3(0.45f, 0.5f, 0.45f), stone);
                Build.Prim(PrimitiveType.Cylinder, t, new Vector3(0, 0.3f, 0), new Vector3(0.2f, 0.1f, 0.2f), stone);
            });

            // Relic Shard in the dark corner behind the right pedestal.
            MakeShard(transform, new Vector3(3.4f, 0.15f, 2.6f));
        }

        Piece MakePiece(string n, Vector3 home, bool crown, System.Action<Transform> make)
        {
            Build.Prim(PrimitiveType.Cylinder, transform, new Vector3(home.x, 0.35f, home.z), new Vector3(0.5f, 0.35f, 0.5f), Look.Stone(Build.DarkStone, 3f));
            var t = new GameObject(n).transform;
            t.SetParent(transform, false);
            t.localPosition = home;
            make(t);
            // Generous invisible tap area around the whole piece.
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(1f, 1f, 1f);
            return new Piece { t = t, home = home, isCrown = crown, name = n };
        }

        public override void OnWorldClick(RaycastHit hit)
        {
            base.OnWorldClick(hit);
            if (solved) return;
            foreach (var p in pieces)
                if (hit.transform.IsChildOf(p.t) && p != staged) { Stage(p); return; }
        }

        void Stage(Piece p)
        {
            if (staged != null) { staged.t.localPosition = staged.home; }
            staged = p;
            Sfx.Play(Sfx.Turn);
            p.t.localPosition = StagePos;
            Check();
        }

        void Rotate(int dir)
        {
            if (staged == null) { gm.Toast("Tap a piece to place it in the light."); return; }
            staged.step = (staged.step + dir + 8) % 8;
            Sfx.Play(Sfx.Turn);
            Check();
        }

        void Check()
        {
            if (staged.isCrown && staged.step % 4 == 2) { Solve(); return; }
        }

        void Update()
        {
            foreach (var p in pieces)
                p.t.localRotation = Quaternion.Slerp(p.t.localRotation, Quaternion.Euler(0, p.step * 45f, 0), Time.deltaTime * 10f);

            // Outline feedback: flicker when close, steady bright when solved.
            float glow = 0.35f;
            if (solved) glow = 2.5f;
            else if (staged != null && staged.isCrown && staged.step % 2 == 1) glow = 0.35f + Mathf.Abs(Mathf.Sin(Time.time * 12f)) * 0.9f;
            foreach (var r in outline) Build.SetGlow(r, Build.Gold, glow);
        }

        public override void DrawControls(Rect p)
        {
            float y = p.y + 40;
            string label = staged == null ? "Tap a piece to place it on the stage." : Loc.T(staged.name) + "  —  " + (staged.step * 45) + "°";
            gm.Text(new Rect(p.x + 30, y, 520, 60), label, gm.GoldStyle);
            if (gm.Btn(new Rect(p.xMax - 330, y - 5, 140, 60), "Turn ◄")) Rotate(-1);
            if (gm.Btn(new Rect(p.xMax - 175, y - 5, 140, 60), "Turn ►")) Rotate(1);
        }
    }
}
