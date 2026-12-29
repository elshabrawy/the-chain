using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // Walls, doors and other building blocks shared by the walkable chapters.
    public abstract partial class ExploreLevel
    {
        protected const float H = 3.0f, Low = H, T = 0.3f;
        protected Material wallMat, floorMat, woodMat, woodFloor, goldGlow;
        protected static readonly Build.Sym[] Syms = { Build.Sym.Sun, Build.Sym.Eye, Build.Sym.Moon, Build.Sym.Star };
        protected static readonly string[] SymNames = { "SUN", "EYE", "MOON", "STAR" };

        // ================= Geometry helpers =================

        protected struct Gap { public float c, w; public Gap(float c, float w) { this.c = c; this.w = w; } }

        protected GameObject Cube(Vector3 pos, Vector3 size, Material m, string name = null) => Build.Prim(PrimitiveType.Cube, transform, pos, size, m, name: name);

        // Wall running along X at depth z, with gaps.
        protected void WallX(float z, float x0, float x1, float h, params Gap[] gaps)
        {
            float cur = x0;
            var list = new List<Gap>(gaps); list.Sort((a, b) => a.c.CompareTo(b.c));
            foreach (var g in list)
            {
                float end = g.c - g.w / 2;
                if (end > cur + 0.01f) Cube(new Vector3((cur + end) / 2, h / 2, z), new Vector3(end - cur, h, T), wallMat);
                if (h > 2.8f) Cube(new Vector3(g.c, (2.75f + h) / 2, z), new Vector3(g.w, h - 2.75f, T), wallMat);
                cur = g.c + g.w / 2;
            }
            if (x1 > cur + 0.01f) Cube(new Vector3((cur + x1) / 2, h / 2, z), new Vector3(x1 - cur, h, T), wallMat);
        }

        protected void WallZ(float x, float z0, float z1, float h, params Gap[] gaps)
        {
            float cur = z0;
            var list = new List<Gap>(gaps); list.Sort((a, b) => a.c.CompareTo(b.c));
            foreach (var g in list)
            {
                float end = g.c - g.w / 2;
                if (end > cur + 0.01f) Cube(new Vector3(x, h / 2, (cur + end) / 2), new Vector3(T, h, end - cur), wallMat);
                if (h > 2.8f) Cube(new Vector3(x, (2.75f + h) / 2, g.c), new Vector3(T, h - 2.75f, g.w), wallMat);
                cur = g.c + g.w / 2;
            }
            if (z1 > cur + 0.01f) Cube(new Vector3(x, h / 2, (cur + z1) / 2), new Vector3(T, h, z1 - cur), wallMat);
        }

        // A 10 x 8 room. The south wall stays low so the camera can see in.
        protected void Room(Vector2 c, Material floor, Gap[] n, Gap[] e, Gap[] s, Gap[] w)
        {
            Cube(new Vector3(c.x, -0.1f, c.y), new Vector3(10, 0.2f, 8), floor, "Floor");
            WallX(c.y + 4, c.x - 5, c.x + 5, H, n);
            WallX(c.y - 4, c.x - 5, c.x + 5, Low, s);
            WallZ(c.x + 5, c.y - 4, c.y + 4, H, e);
            WallZ(c.x - 5, c.y - 4, c.y + 4, H, w);
        }

        // A room of any size, x0..x1 by z0..z1.
        protected void Chamber(float x0, float x1, float z0, float z1, Gap[] n, Gap[] e, Gap[] s, Gap[] w)
        {
            Cube(new Vector3((x0 + x1) / 2, -0.1f, (z0 + z1) / 2), new Vector3(x1 - x0, 0.2f, z1 - z0), floorMat, "Floor");
            WallX(z1, x0, x1, H, n);
            WallX(z0, x0, x1, H, s);
            WallZ(x1, z0, z1, H, e);
            WallZ(x0, z0, z1, H, w);
        }

        // Things to run around.
        protected void Column(float x, float z)
        {
            Flat(PrimitiveType.Cylinder, new Vector3(x, 1.5f, z), new Vector3(0.75f, 1.5f, 0.75f), wallMat);
            Cube(new Vector3(x, 0.12f, z), new Vector3(1.0f, 0.24f, 1.0f), wallMat);
            NoColliders(Cube(new Vector3(x, 2.9f, z), new Vector3(1.0f, 0.2f, 1.0f), wallMat));
        }

        protected void Coffin(float x, float z, bool alongX)
        {
            var s = alongX ? new Vector3(2.2f, 0.7f, 1.0f) : new Vector3(1.0f, 0.7f, 2.2f);
            Cube(new Vector3(x, 0.35f, z), s, wallMat, "Coffin");
            Cube(new Vector3(x, 0.78f, z), new Vector3(s.x + 0.15f, 0.16f, s.z + 0.15f), floorMat, "Coffin");
            SymbolAt(2, transform, new Vector3(x, 0.88f, z), 0.7f, goldGlow).transform.localEulerAngles = new Vector3(90, 0, 0);
        }

        protected static Gap[] None => new Gap[0];

        protected void CorridorX(float x0, float x1, float z, float w)
        {
            Cube(new Vector3((x0 + x1) / 2, -0.1f, z), new Vector3(x1 - x0, 0.2f, w + 0.6f), floorMat);
            Cube(new Vector3((x0 + x1) / 2, H / 2, z + w / 2 + T / 2), new Vector3(x1 - x0, H, T), wallMat);
            Cube(new Vector3((x0 + x1) / 2, Low / 2, z - w / 2 - T / 2), new Vector3(x1 - x0, Low, T), wallMat);
        }

        protected void CorridorZ(float x, float z0, float z1, float w)
        {
            Cube(new Vector3(x, -0.1f, (z0 + z1) / 2), new Vector3(w + 0.6f, 0.2f, z1 - z0), floorMat);
            Cube(new Vector3(x - w / 2 - T / 2, H / 2, (z0 + z1) / 2), new Vector3(T, H, z1 - z0), wallMat);
            Cube(new Vector3(x + w / 2 + T / 2, H / 2, (z0 + z1) / 2), new Vector3(T, H, z1 - z0), wallMat);
        }

        // A gate filling a doorway. alongX = the doorway is in a wall running along X.
        protected Gate MakeGate(Vector3 pos, float width, bool alongX, Material m, string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(pos.x, 0, pos.z);
            var size = alongX ? new Vector3(width, 2.75f, 0.36f) : new Vector3(0.36f, 2.75f, width);
            Build.Prim(PrimitiveType.Cube, root, new Vector3(0, 1.375f, 0), size, m, name: "Slab");
            return root.gameObject.AddComponent<Gate>();
        }

        protected GameObject Flat(PrimitiveType t, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default)
        {
            var g = Build.Prim(t, transform, pos, scale, m, euler);
            return g;
        }

        protected TextMesh Words(string s, Vector3 pos, float size, Color c, Vector3 euler = default) => Build.Text(s, transform, pos, size, c, euler);

        protected GameObject SymbolAt(int sym, Transform parent, Vector3 localPos, float scale, Material m)
        {
            var g = Build.Symbol(Syms[sym], parent, localPos, scale, m);
            foreach (var col in g.GetComponentsInChildren<Collider>()) Destroy(col);
            return g;
        }

        protected void NoColliders(GameObject g) { foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c); }

        // A lamp hanging from a beam across the room.
        protected void HangingLamp(Vector2 at, float intensity)
        {
            NoColliders(Cube(new Vector3(at.x, 3.05f, at.y), new Vector3(10, 0.18f, 0.22f), woodMat, "Beam"));
            NoColliders(Cube(new Vector3(at.x, 2.82f, at.y), new Vector3(0.03f, 0.4f, 0.03f), Build.Mat(Build.DarkStone), "Chain"));
            NoColliders(Build.Prim(PrimitiveType.Sphere, transform, new Vector3(at.x, 2.58f, at.y), new Vector3(0.26f, 0.2f, 0.26f), Build.Glow(new Color(1f, 0.75f, 0.4f), 2f), name: "HangingLamp"));
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(transform, false);
            l.transform.localPosition = new Vector3(at.x, 2.4f, at.y);
            l.type = LightType.Point; l.range = 9f; l.intensity = intensity; l.color = new Color(1f, 0.8f, 0.55f);
        }

        protected static readonly Color Carved = new Color(0.9f, 0.8f, 0.55f);

        // Words carved into a wall, in the warm colour all the chapters use.
        protected void Plaque(string s, Vector3 pos, float size, float yaw = 0) => Words(s, pos, size, Carved, new Vector3(0, yaw, 0));

        // Takes the explorer somewhere else at once (stairs between floors), behind a quick fade.
        protected void MoveTo(Vector3 pos, float yaw)
        {
            TestMoveTo(pos);
            player.Turn(yaw - player.Yaw);
            follow.Snap();
            gm.FadeIn();
            Sfx.Play(Sfx.Turn);
        }

        protected void Lantern()
        {
            // A lantern the explorer carries, so rooms are never pitch dark.
            var lantern = new GameObject("Lantern").AddComponent<Light>();
            lantern.transform.SetParent(player.transform, false);
            lantern.transform.localPosition = new Vector3(0, 2.2f, -0.4f);
            lantern.type = LightType.Point; lantern.range = 7f; lantern.intensity = 1.1f;
            lantern.color = new Color(1f, 0.82f, 0.6f);
        }
    }
}
