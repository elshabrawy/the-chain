using UnityEngine;

namespace TheChain
{
    // P2 — The Locked Door. Three wheels; inscriptions give Sun – Eye – Moon.
    // The cracked Star never locks. Frame details seed the code used later (Moon 3, Eye 1, Star 5).
    public class DoorRoom : PuzzleRoom
    {
        static readonly string[] Names = { "SUN", "EYE", "MOON", "STAR" };
        const int Star = 3;

        readonly int[] wheel = { 3, 3, 3 };
        Renderer[] wheelRends;
        TextMesh[] wheelText;
        Transform door;
        GameObject fullMoon;
        bool shardRevealed;

        public override Vector3 CameraPos => new Vector3(0, 2.2f, -5.2f);
        public override Vector3 CameraLookAt => new Vector3(0, 2.0f, 0);

        protected override Vector3[] Torches => new[] { new Vector3(-2.7f, 2.6f, 0.05f), new Vector3(2.7f, 2.6f, 0.05f) };

        protected override void BuildRoom()
        {
            var stone = Look.Stone(Build.Stone, 2f);
            var dark = Look.Stone(Build.DarkStone, 3f);
            var gold = Build.Mat(Build.Gold, 0.5f);
            var faint = new Color(0.85f, 0.75f, 0.55f);

            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.type = LightType.Directional; l.intensity = 0.9f; l.color = new Color(0.8f, 0.8f, 1f);
            l.transform.rotation = Quaternion.Euler(25, 15, 0);
            l.shadows = LightShadows.Soft;

            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, -0.05f, -2), new Vector3(12, 0.1f, 8), dark, name: "Floor");
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 2.5f, 0.4f), new Vector3(12, 5.5f, 0.4f), stone, name: "Wall");
            door = Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 1.6f, 0), new Vector3(2.6f, 3.2f, 0.3f), Build.Mat(new Color(0.3f, 0.28f, 0.27f)), name: "Door").transform;

            // Frame pillars.
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(-1.75f, 1.7f, -0.1f), new Vector3(0.5f, 3.4f, 0.4f), stone, name: "FrameL");
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(1.75f, 1.7f, -0.1f), new Vector3(0.5f, 3.4f, 0.4f), stone, name: "FrameR");

            // Inscriptions.
            Build.Text("\"Only the light you found may begin.\"", transform, new Vector3(0, 4.3f, 0.15f), 0.028f, faint);
            Build.Text("\"The one who sees stands between.\"", transform, new Vector3(0, 3.95f, 0.15f), 0.028f, faint);
            Build.Text("\"The night closes the path.\"", transform, new Vector3(0, 3.6f, 0.15f), 0.028f, faint);

            // Left frame: three moon phases (crescent, half, full).
            for (int i = 0; i < 3; i++)
            {
                float b = 0.25f + i * 0.35f;
                var m = Build.Prim(PrimitiveType.Cylinder, transform, new Vector3(-1.75f, 2.8f - i * 0.55f, -0.32f), new Vector3(0.3f, 0.02f, 0.3f), Build.Glow(new Color(0.75f, 0.8f, 1f), b), new Vector3(90, 0, 0), i == 2 ? "FullMoon" : "Moon");
                if (i == 2) fullMoon = m;
                if (i < 2) // cover part of the disc to suggest the phase
                    Build.Prim(PrimitiveType.Cube, transform, new Vector3(-1.75f + (i == 0 ? 0.05f : 0.08f), 2.8f - i * 0.55f, -0.34f), new Vector3(i == 0 ? 0.24f : 0.16f, 0.32f, 0.01f), stone);
            }
            Build.Text("I  II  III", transform, new Vector3(-1.75f, 1.05f, -0.32f), 0.02f, faint);

            // Right frame: an eye with ONE pupil, and the cracked five-pointed star.
            Build.Prim(PrimitiveType.Sphere, transform, new Vector3(1.75f, 2.7f, -0.3f), new Vector3(0.4f, 0.22f, 0.05f), Build.Mat(new Color(0.9f, 0.9f, 0.85f)), name: "Eye");
            Build.Prim(PrimitiveType.Sphere, transform, new Vector3(1.75f, 2.7f, -0.34f), new Vector3(0.12f, 0.12f, 0.03f), Build.Mat(Color.black), name: "Pupil");
            Build.Text("STAR (5) - cracked", transform, new Vector3(1.75f, 2.0f, -0.32f), 0.02f, faint);
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f;
                var arm = Build.Prim(PrimitiveType.Cube, transform, Vector3.zero, new Vector3(0.06f, 0.2f, 0.02f), i == 4 ? stone : gold, new Vector3(0, 0, -a));
                arm.transform.localPosition = new Vector3(1.75f, 1.6f, -0.32f) + Quaternion.Euler(0, 0, -a) * Vector3.up * 0.12f;
            }

            // Three wheels on the door.
            wheelRends = new Renderer[3];
            wheelText = new TextMesh[3];
            for (int i = 0; i < 3; i++)
            {
                var w = Build.Prim(PrimitiveType.Cylinder, door, Vector3.zero, Vector3.one, Build.Mat(new Color(0.25f, 0.22f, 0.2f)), new Vector3(90, 0, 0), "Wheel" + i);
                w.transform.localPosition = new Vector3((i - 1) * 0.3f, 0.12f, -0.55f);
                w.transform.localScale = new Vector3(0.24f, 0.2f, 0.2f);
                wheelRends[i] = w.GetComponent<Renderer>();
                var holder = new GameObject("Label").transform;
                holder.SetParent(transform, false);
                holder.localPosition = new Vector3((i - 1) * 0.78f, 1.98f, -0.4f);
                wheelText[i] = Build.Text("", holder, Vector3.zero, 0.022f, Build.Gold);
            }
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < 3; i++)
                wheelText[i].text = Loc.Shape(Loc.T(Names[wheel[i]]) + (wheel[i] == Star ? "\n" + Loc.T("(cracked)") : ""));
        }

        void Cycle(int i, int dir)
        {
            wheel[i] = (wheel[i] + dir + 4) % 4;
            Sfx.Play(Sfx.Turn);
            Build.SetGlow(wheelRends[i], Color.black, 0);
            Refresh();
        }

        public override void OnWorldClick(RaycastHit hit)
        {
            base.OnWorldClick(hit);
            if (hit.collider.name == "Eye" || hit.collider.name == "Pupil") gm.Toast("An eye with a single pupil.");
            if (hit.collider.name == "Moon") gm.Toast("The moon, carved in phases: I, II, III.");
            if (hit.collider.gameObject == fullMoon && !shardRevealed)
            {
                shardRevealed = true;
                if (MakeShard(transform, new Vector3(-1.75f, 1.7f, -0.6f)) != null) gm.Toast("The full moon carving slides open...");
            }
        }

        void Unlock()
        {
            bool allRight = true;
            for (int i = 0; i < 3; i++)
            {
                if (wheel[i] == Star)
                {
                    gm.Toast("The cracked Star slips out of place. It will not lock.");
                    wheel[i] = 0; Refresh();
                    gm.RegisterWrong(def.id);
                    return;
                }
                bool right = wheel[i] == i; // solution: 0 Sun, 1 Eye, 2 Moon
                Build.SetGlow(wheelRends[i], right ? new Color(0.4f, 1f, 0.5f) : Color.black, right ? 1.2f : 0);
                allRight &= right;
            }
            if (allRight) { foreach (var t in wheelText) t.gameObject.SetActive(false); Solve(); }
            else Wrong("Some wheels stay dark.");
        }

        void Update()
        {
            if (solved) door.localPosition = Vector3.Lerp(door.localPosition, new Vector3(0, 1.6f, 0.8f), Time.deltaTime * 1.5f);
        }

        public override void DrawControls(Rect p)
        {
            float bx = p.x + p.width / 2 - 330;
            for (int i = 0; i < 3; i++)
            {
                float x = bx + i * 190;
                if (gm.Btn(new Rect(x, p.y + 20, 55, 55), "◄")) Cycle(i, -1);
                gm.Text(new Rect(x + 55, p.y + 20, 70, 55), Names[wheel[i]], new GUIStyle(gm.GoldStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 18 });
                if (gm.Btn(new Rect(x + 125, p.y + 20, 55, 55), "►")) Cycle(i, 1);
            }
            if (gm.Btn(new Rect(bx + 600, p.y + 20, 150, 55), "Unlock")) Unlock();
            gm.Text(new Rect(p.x + 30, p.y + 90, p.width - 60, 40), "Tip: tap the carvings on the door frame to look closer.", new GUIStyle(gm.BodyStyle) { fontSize = 16, alignment = TextAnchor.MiddleCenter });
        }
    }
}

