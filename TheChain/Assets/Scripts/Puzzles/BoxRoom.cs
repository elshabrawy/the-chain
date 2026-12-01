using UnityEngine;

namespace TheChain
{
    // P0 — The Box. Rotate/flip the box, count the dots clockwise from the sun side: 1-4-2.
    public class BoxRoom : PuzzleRoom
    {
        Transform box, lid;
        Quaternion target = Quaternion.identity;
        float yaw; bool flipped;
        readonly int[] code = new int[3];

        public override Vector3 CameraPos => new Vector3(0, 2.1f, -3.0f);
        public override Vector3 CameraLookAt => new Vector3(0, 0.55f, 0);

        protected override Vector3[] Torches => new[] { new Vector3(-1.9f, 1.0f, 1.2f) };

        protected override void BuildRoom()
        {
            var l = new GameObject("Lamp").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.type = LightType.Directional; l.intensity = 1.1f; l.color = new Color(1f, 0.9f, 0.75f);
            l.shadows = LightShadows.Soft;
            l.transform.rotation = Quaternion.Euler(50, -30, 0);

            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, -0.05f, 0), new Vector3(5, 0.1f, 4), Look.Wood(new Color(0.45f, 0.3f, 0.18f)), name: "Table");

            box = new GameObject("Box").transform;
            box.SetParent(transform, false);
            box.localPosition = new Vector3(0, 0.55f, 0);
            var wood = Look.Wood(Build.Wood);
            var dot = Build.Mat(Build.Gold, 0.6f);
            Build.Prim(PrimitiveType.Cube, box, new Vector3(0, -0.05f, 0), new Vector3(1, 0.8f, 1), wood, name: "Body");
            lid = Build.Prim(PrimitiveType.Cube, box, new Vector3(0, 0.4f, 0), new Vector3(1.04f, 0.12f, 1.04f), Look.Wood(new Color(0.42f, 0.27f, 0.15f)), name: "Lid").transform;

            // Sun mark on the lid near the -Z (front) edge, with the word CLOCKWISE.
            var sunMark = new GameObject("LidMarks").transform;
            sunMark.SetParent(lid, false);
            sunMark.localScale = new Vector3(1 / 1.04f, 1 / 0.12f, 1 / 1.04f); // undo lid scale
            var sun = Build.Sun(sunMark, new Vector3(0, 0.065f, -0.3f), 0.45f, Build.Glow(Build.Gold, 0.8f), false);
            sun.transform.localEulerAngles = new Vector3(90, 0, 0);
            Build.Text("CLOCKWISE", sunMark, new Vector3(0, 0.07f, 0.12f), 0.014f, Build.Gold, new Vector3(90, 0, 0));

            // Dots. Clockwise seen from above: -Z (sun side) -> -X -> +Z -> +X.
            Dots(dot, new Vector3(0, 0, -0.51f), new Vector3(0, 0, 0), 1);
            Dots(dot, new Vector3(-0.51f, 0, 0), new Vector3(0, 90, 0), 4);
            Dots(dot, new Vector3(0, 0, 0.51f), new Vector3(0, 180, 0), 2);

            // Relic Shard: hidden under the box, visible when flipped.
            MakeShard(box, new Vector3(0, -0.6f, 0));
        }

        void Dots(Material m, Vector3 faceCenter, Vector3 euler, int count)
        {
            var face = new GameObject("Face" + count).transform;
            face.SetParent(box, false);
            face.localPosition = faceCenter + new Vector3(0, -0.05f, 0);
            face.localEulerAngles = euler;
            float spacing = 0.2f;
            for (int i = 0; i < count; i++)
            {
                float x = (i - (count - 1) / 2f) * spacing;
                Build.Prim(PrimitiveType.Sphere, face, new Vector3(x, 0, 0), Vector3.one * 0.1f, m);
            }
        }

        void Update()
        {
            box.localRotation = Quaternion.Slerp(box.localRotation, target, Time.deltaTime * 8f);
            if (solved) lid.localRotation = Quaternion.Slerp(lid.localRotation, Quaternion.Euler(-70, 0, 0), Time.deltaTime * 3f);
        }

        void UpdateTarget() { Sfx.Play(Sfx.Turn); target = Quaternion.Euler(flipped ? 180 : 0, 0, 0) * Quaternion.Euler(0, yaw, 0); }

        public override void DrawControls(Rect p)
        {
            float y = p.y + 25;
            if (gm.Btn(new Rect(p.x + 30, y, 140, 55), "Turn ◄")) { yaw += 90; UpdateTarget(); }
            if (gm.Btn(new Rect(p.x + 180, y, 140, 55), "Turn ►")) { yaw -= 90; UpdateTarget(); }
            if (gm.Btn(new Rect(p.x + 330, y, 140, 55), "Flip")) { flipped = !flipped; UpdateTarget(); }

            float dx = p.xMax - 480;
            gm.Text(new Rect(dx - 20, y - 22, 300, 25), "Lock", gm.GoldStyle);
            for (int i = 0; i < 3; i++)
            {
                float x = dx + i * 90;
                if (gm.Btn(new Rect(x, y - 5, 70, 35), "▲")) code[i] = (code[i] + 1) % 10;
                GUI.Label(new Rect(x, y + 30, 70, 40), code[i].ToString(), new GUIStyle(gm.GoldStyle) { fontSize = 32, alignment = TextAnchor.MiddleCenter });
                if (gm.Btn(new Rect(x, y + 72, 70, 35), "▼")) code[i] = (code[i] + 9) % 10;
            }
            if (gm.Btn(new Rect(dx + 280, y + 15, 150, 60), "Open"))
            {
                string entered = "" + code[0] + code[1] + code[2];
                if (entered == def.solution) { flipped = false; yaw = 0; UpdateTarget(); Solve(); }
                else Wrong("The lock does not move.");
            }
        }
    }
}
