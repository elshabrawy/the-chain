using UnityEngine;

namespace TheChain
{
    // P4 — The Secret Chamber. Map rooms are marked 7 → 1 → 3 → 5.
    // Decode with the symbol counts (Sun 7 rays, Eye 1 pupil, Moon 3 phases, Star 5 points): Sun, Eye, Moon, Star.
    public class MapRoom : PuzzleRoom
    {
        static readonly string[] Names = { "SUN", "EYE", "MOON", "STAR" };
        static readonly int[] Numbers = { 7, 1, 3, 5 };
        static readonly Vector3[] RoomPos =
        {
            new Vector3(-2.1f, 3.3f, 1.85f), new Vector3(-0.7f, 2.5f, 1.85f),
            new Vector3(0.7f, 3.3f, 1.85f), new Vector3(2.1f, 2.5f, 1.85f)
        };

        readonly int[] ring = { 3, 2, 0, 1 }; // start scrambled
        readonly Transform[] ringSymbol = new Transform[4];
        readonly Renderer[] roomRends = new Renderer[4];
        TextMesh altarLabel;
        Transform fragment;

        public override Vector3 CameraPos => new Vector3(0, 2.3f, -4.6f);
        public override Vector3 CameraLookAt => new Vector3(0, 2.0f, 1.5f);

        protected override Vector3[] Torches => new[] { new Vector3(-3.4f, 2.6f, 1.85f), new Vector3(3.4f, 2.6f, 1.85f) };

        protected override void BuildRoom()
        {
            var stone = Look.Stone(Build.Stone, 2f);
            var dark = Look.Stone(Build.DarkStone, 3f);
            var ink = Build.Mat(new Color(0.55f, 0.4f, 0.22f));

            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.type = LightType.Directional; l.intensity = 0.85f; l.color = new Color(1f, 0.85f, 0.7f);
            l.transform.rotation = Quaternion.Euler(30, -10, 0);
            l.shadows = LightShadows.Soft;

            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, -0.05f, 0), new Vector3(12, 0.1f, 8), dark, name: "Floor");
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 2.8f, 2.1f), new Vector3(12, 5.6f, 0.3f), stone, name: "Wall");
            // Parchment map
            Build.Prim(PrimitiveType.Cube, transform, new Vector3(0, 2.9f, 1.93f), new Vector3(5.6f, 1.9f, 0.02f), Look.Parchment(new Color(0.85f, 0.75f, 0.55f)), name: "Map");
            Build.Text("THE TEMPLE", transform, new Vector3(0, 3.7f, 1.88f), 0.03f, new Color(0.35f, 0.22f, 0.1f));

            for (int i = 0; i < 4; i++)
            {
                if (i < 3) // path line to the next room
                {
                    var a = RoomPos[i]; var b = RoomPos[i + 1];
                    var mid = (a + b) / 2 + new Vector3(0, 0, 0.01f);
                    float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
                    Build.Prim(PrimitiveType.Cube, transform, mid, new Vector3(Vector3.Distance(a, b), 0.04f, 0.01f), ink, new Vector3(0, 0, ang));
                }
                roomRends[i] = Build.Prim(PrimitiveType.Cube, transform, RoomPos[i] + new Vector3(0, 0, -0.01f), new Vector3(0.6f, 0.45f, 0.02f), Build.Mat(new Color(0.6f, 0.5f, 0.33f)), name: "MapRoom" + i).GetComponent<Renderer>();
                Build.Text(Numbers[i].ToString(), transform, RoomPos[i] + new Vector3(0, 0, -0.04f), 0.05f, new Color(0.3f, 0.18f, 0.08f));
            }
            altarLabel = Build.Text("", transform, RoomPos[3] + new Vector3(0, -0.42f, -0.04f), 0.02f, new Color(0.45f, 0.1f, 0.05f));

            // Four stone rings, each showing its current symbol.
            for (int i = 0; i < 4; i++)
            {
                var x = (i - 1.5f) * 1.25f;
                Build.Prim(PrimitiveType.Cylinder, transform, new Vector3(x, 0.9f, 1.2f), new Vector3(0.95f, 0.08f, 0.95f), Build.Mat(new Color(0.3f, 0.28f, 0.27f)), new Vector3(90, 0, 0), "Ring" + i);
                var holder = new GameObject("RingSym" + i).transform;
                holder.SetParent(transform, false);
                holder.localPosition = new Vector3(x, 0.9f, 1.05f);
                ringSymbol[i] = holder;
                RebuildSymbol(i);
            }

            // Niche with the Star Fragment (rises on solve).
            fragment = new GameObject("StarFragment").transform;
            fragment.SetParent(transform, false);
            fragment.localPosition = new Vector3(0, -0.6f, 0.2f);
            Build.Symbol(Build.Sym.Star, fragment, Vector3.zero, 0.5f, Build.Glow(Build.Gold, 1.2f));

            // Relic Shard: a tiny fifth mark drawn on the map.
            var shard = MakeShard(transform, new Vector3(2.55f, 3.6f, 1.82f));
            if (shard != null) { shard.transform.localScale = Vector3.one * 0.08f; Destroy(shard.GetComponent<Bob>()); }
        }

        void RebuildSymbol(int i)
        {
            foreach (Transform c in ringSymbol[i]) Destroy(c.gameObject);
            Build.Symbol((Build.Sym)ring[i], ringSymbol[i], Vector3.zero, 0.75f, Build.Mat(Build.Gold, 0.5f));
        }

        void Cycle(int i, int dir)
        {
            ring[i] = (ring[i] + dir + 4) % 4;
            Sfx.Play(Sfx.Turn);
            Build.SetGlow(roomRends[i], Color.black, 0);
            RebuildSymbol(i);
        }

        void Align()
        {
            bool all = true;
            for (int i = 0; i < 4; i++)
            {
                bool ok = ring[i] == i; // solution 0,1,2,3
                Build.SetGlow(roomRends[i], ok ? Build.Gold : Color.black, ok ? 1.2f : 0f);
                all &= ok;
            }
            if (all)
            {
                altarLabel.text = Loc.Shape(Loc.T("ALTAR OF THE CHAIN"));
                Solve();
            }
            else Wrong("Some rooms on the map stay dark.");
        }

        void Update()
        {
            if (solved)
            {
                fragment.localPosition = Vector3.Lerp(fragment.localPosition, new Vector3(0, 1.9f, 0.6f), Time.deltaTime * 1.5f);
                fragment.Rotate(0, 0, 50 * Time.deltaTime);
            }
        }

        public override void DrawControls(Rect p)
        {
            float bx = p.x + p.width / 2 - 470;
            for (int i = 0; i < 4; i++)
            {
                float x = bx + i * 200;
                gm.Text(new Rect(x, p.y + 8, 180, 25), Loc.T("Ring") + " " + (i + 1), new GUIStyle(gm.BodyStyle) { fontSize = 16, alignment = TextAnchor.MiddleCenter }, false);
                if (gm.Btn(new Rect(x, p.y + 35, 50, 55), "◄")) Cycle(i, -1);
                gm.Text(new Rect(x + 50, p.y + 35, 80, 55), Names[ring[i]], new GUIStyle(gm.GoldStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 18 });
                if (gm.Btn(new Rect(x + 130, p.y + 35, 50, 55), "►")) Cycle(i, 1);
            }
            if (gm.Btn(new Rect(bx + 810, p.y + 35, 140, 55), "Align")) Align();
        }
    }
}
