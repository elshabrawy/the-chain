using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // The guns monsters drop: six old firearms, each with its own feel. They share one supply of bullets.
    // A gun points along z with y up; the origin is just behind the trigger, at the top of the grip.
    public class Gun : MonoBehaviour
    {
        public class Spec
        {
            public string name, about;
            public int cost;             // bullets for one shot
            public float damage, wait;   // wait = seconds between shots
            public float spread;         // how forgiving the aim is, per metre
            public float far;            // full damage up to here, then less and less (0 = any distance)
            public float push, kick;     // on the monster; on the player's arms
            public Vector3 hold = new Vector3(0.18f, -0.165f, 0.42f); // from the eyes
            public Vector3 grip; public float rake;                // the right hand: top of the grip, and how far it slopes back
            public Vector3? fore;                                  // the left hand, for guns that need two
            public Vector3 muzzle;
            internal Action<Smith> make;
            internal List<Piece> pieces;
        }

        public static readonly Spec[] All =
        {
            new Spec { name = "Flintlock Pistol", about = "One careful shot at a time.", cost = 1, damage = 2, wait = 1.3f, spread = 0.05f, push = 3, kick = 1,
                grip = new Vector3(0, 0.002f, -0.03f), rake = 26, muzzle = new Vector3(0, 0.045f, 0.262f), make = Flintlock },
            new Spec { name = "Revolver", about = "Fires quickly.", cost = 1, damage = 1.75f, wait = 0.5f, spread = 0.05f, push = 2, kick = 0.8f,
                grip = new Vector3(0, 0.006f, -0.034f), rake = 20, muzzle = new Vector3(0, 0.05f, 0.235f), make = Revolver },
            new Spec { name = "Blunderbuss", about = "A storm of shot. Best up close. Uses 2 bullets.", cost = 2, damage = 5.5f, wait = 1.6f, spread = 0.13f, far = 3.5f, push = 8, kick = 1.7f,
                hold = new Vector3(0.17f, -0.185f, 0.42f), grip = new Vector3(0, 0.0f, -0.03f), rake = 52, fore = new Vector3(0, 0.026f, 0.25f), muzzle = new Vector3(0, 0.048f, 0.385f), make = Blunderbuss },
            new Spec { name = "Long Rifle", about = "Slow, but every bullet bites deep.", cost = 1, damage = 3.5f, wait = 2.1f, spread = 0.035f, push = 4, kick = 1.4f,
                hold = new Vector3(0.16f, -0.175f, 0.4f), grip = new Vector3(0, 0.0f, -0.03f), rake = 55, fore = new Vector3(0, 0.026f, 0.32f), muzzle = new Vector3(0, 0.046f, 0.76f), make = Rifle },
            new Spec { name = "Repeater", about = "Shot after shot, as long as you have bullets.", cost = 1, damage = 2.25f, wait = 0.42f, spread = 0.045f, push = 2, kick = 0.8f,
                hold = new Vector3(0.165f, -0.175f, 0.4f), grip = new Vector3(0, 0.0f, -0.04f), rake = 52, fore = new Vector3(0, 0.022f, 0.3f), muzzle = new Vector3(0, 0.05f, 0.56f), make = Repeater },
            new Spec { name = "Hand Cannon", about = "One shot shakes the temple. Uses 3 bullets.", cost = 3, damage = 11, wait = 2.4f, spread = 0.09f, push = 11, kick = 2.6f,
                hold = new Vector3(0.18f, -0.205f, 0.44f), grip = new Vector3(0, 0.0f, -0.035f), rake = 40, fore = new Vector3(0, 0.016f, 0.2f), muzzle = new Vector3(0, 0.05f, 0.33f), make = Cannon },
        };

        public static string Item(int i) => "gun_" + i;
        public static bool IsGun(string item, out int i) { i = -1; return item.StartsWith("gun_") && int.TryParse(item.Substring(4), out i) && i >= 0 && i < All.Length; }

        // Shaping a gun takes a moment: done once each, while the screen is dark on the way to a floor.
        public static void Prepare(int i)
        {
            var s = All[i];
            if (s.pieces != null && s.pieces[0].mesh != null) return;
            var smith = new Smith();
            s.make(smith);
            s.pieces = smith.Done();
        }

        Spec spec;
        Transform hammer, cylinder, lever;
        Sword.Glove right, left;
        static readonly Vector3 ElbowR = new Vector3(0.4f, -0.6f, 0.02f), ElbowL = new Vector3(-0.32f, -0.62f, 0.1f); // from the eyes
        int shots;

        public static Gun Create(Transform parent, int i, bool held)
        {
            Prepare(i);
            var g = new GameObject("Gun").AddComponent<Gun>();
            g.transform.SetParent(parent, false);
            g.spec = All[i];
            foreach (var p in g.spec.pieces)
            {
                var o = new GameObject(p.part.ToString());
                o.transform.SetParent(g.transform, false);
                o.transform.localPosition = p.pivot;
                o.AddComponent<MeshFilter>().sharedMesh = p.mesh;
                var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = Smith.Mat(p.metal);
                if (held) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // a moving part can be of two metals
                if (p.part == Part.Hammer) g.hammer = Joined(g.hammer, o.transform);
                if (p.part == Part.Cylinder) g.cylinder = Joined(g.cylinder, o.transform);
                if (p.part == Part.Lever) g.lever = Joined(g.lever, o.transform);
            }
            if (held)
            {
                g.right = Sword.Glove.Create(g.transform, g.spec.grip, Quaternion.Euler(g.spec.rake, 0, 0), false, true);
                if (g.spec.fore != null) g.left = Sword.Glove.Create(g.transform, g.spec.fore.Value, Quaternion.Euler(90, 0, 0), true, false);
            }
            return g;
        }

        static Transform Joined(Transform first, Transform t) { if (first == null) return t; t.SetParent(first, true); return first; }

        public Vector3 Muzzle => transform.TransformPoint(spec.muzzle);
        public void Fired() => shots++;

        // aim = the point to shoot at; since = seconds since the last shot; drawn 0..1 = coming up into view;
        // walk = metres walked; moving 0..1; blocked 0..1 = a wall is right in front, so the barrel goes up.
        public void Hold(Vector3 aim, float since, float drawn, float walk, float moving, float blocked)
        {
            var holder = transform.parent; var eyes = holder.parent;
            float kick = (since < 0.04f ? since / 0.04f : Mathf.Exp((0.04f - since) * 8)) * spec.kick;
            float wait = Mathf.Clamp01(since / spec.wait), load = spec.wait > 1 ? Mathf.Sin(Mathf.Clamp01((wait - 0.25f) / 0.7f) * Mathf.PI) : 0;
            float step = walk * Mathf.PI * 2 / 1.5f, low = 1 - Mathf.SmoothStep(0, 1, drawn);
            var p = spec.hold + new Vector3(Mathf.Sin(step * 0.5f) * 0.01f, -Mathf.Abs(Mathf.Cos(step * 0.5f)) * 0.012f, 0) * moving;
            p += new Vector3(0, Mathf.Sin(Time.time * 1.6f) * 0.0025f - low * 0.32f - load * 0.05f + kick * 0.012f, -kick * 0.05f - blocked * 0.1f);
            var to = eyes.InverseTransformPoint(aim) - spec.hold;
            var q = Quaternion.LookRotation(to.z > 0.5f ? to : Vector3.forward);
            q *= Quaternion.Euler(-kick * 9 - blocked * 58 + low * 35 + load * 14, -load * 10, load * 16 + Mathf.Sin(step * 0.5f) * moving);
            holder.localPosition = p; holder.localRotation = q; holder.localScale = Vector3.one * 0.6f;

            // the parts that move
            if (hammer != null)
            {
                float cocked = since < 0.05f ? 1 - since / 0.05f : Mathf.Clamp01((wait - 0.55f) / 0.35f);
                hammer.localEulerAngles = new Vector3(-42 * cocked, 0, 0);
            }
            if (cylinder != null) cylinder.localEulerAngles = new Vector3(0, 0, 60 * (shots - 1 + Mathf.Clamp01((wait - 0.55f) / 0.35f)));
            if (lever != null) lever.localEulerAngles = new Vector3(-55 * Mathf.Sin(Mathf.Clamp01((wait - 0.15f) / 0.7f) * Mathf.PI), 0, 0);
            right?.Reach(eyes.TransformPoint(ElbowR));
            left?.Reach(eyes.TransformPoint(ElbowL));
        }

        // Fire, sparks and smoke at the end of the barrel.
        public void Flash()
        {
            var f = new GameObject("Muzzle");
            f.transform.SetPositionAndRotation(Muzzle, transform.rotation);
            f.transform.SetParent(transform, true);
            f.AddComponent<MuzzleFlash>().size = 0.12f + 0.07f * spec.kick;
            Juice.Puff(Muzzle, transform.forward, spec.kick);
        }

        // ---------------- A box of bullets ----------------

        static List<Piece> box;
        public static void PrepareBox()
        {
            if (box != null && box[0].mesh != null) return;
            var s = new Smith();
            // an open wooden tray with brass edges, and cartridges standing in it
            s.Use(Metal.Wood2);
            s.Block(new Vector3(0, 0.012f, 0), new Vector3(0.1f, 0.012f, 0.07f), 0.003f);
            foreach (var x in new[] { -1f, 1f }) s.Block(new Vector3(x * 0.094f, 0.045f, 0), new Vector3(0.007f, 0.04f, 0.07f), 0.002f);
            foreach (var z in new[] { -1f, 1f }) s.Block(new Vector3(0, 0.045f, z * 0.064f), new Vector3(0.09f, 0.04f, 0.007f), 0.002f);
            s.Use(Metal.Brass);
            foreach (var x in new[] { -1f, 1f }) foreach (var z in new[] { -1f, 1f }) s.Block(new Vector3(x * 0.095f, 0.047f, z * 0.066f), new Vector3(0.0085f, 0.044f, 0.0085f), 0.002f);
            for (int i = 0; i < 5; i++)
                for (int j = 0; j < 3; j++)
                {
                    float x = (i - 2) * 0.034f, z = (j - 1) * 0.036f, y = 0.024f + ((i * 7 + j * 3) % 4) * 0.003f;
                    s.At(Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(-90, 0, 0), Vector3.one));
                    s.Use(Metal.Brass);
                    s.Turn(0, 0, 1, 0, 0, 0, 0, 0.0115f, 0.056f, 0.0115f, 0.06f, 0.0098f);
                    s.Use(Metal.Copper);
                    s.Turn(0, 0, 1, 0, 0.058f, 0.0098f, 0.068f, 0.0092f, 0.076f, 0.0066f, 0.081f, 0.003f, 0.0825f, 0);
                }
            s.At(Matrix4x4.identity);
            box = s.Done();
        }

        public static GameObject CreateBox(Transform parent, Vector3 pos)
        {
            PrepareBox();
            var g = new GameObject("Bullets");
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            foreach (var p in box)
            {
                var o = new GameObject(p.metal.ToString());
                o.transform.SetParent(g.transform, false);
                o.AddComponent<MeshFilter>().sharedMesh = p.mesh;
                o.AddComponent<MeshRenderer>().sharedMaterial = Smith.Mat(p.metal);
            }
            return g;
        }

        // ---------------- Making them ----------------

        internal enum Part { Body, Hammer, Cylinder, Lever }
        internal enum Metal { Blued, Bright, Brass, Bronze, Copper, Wood, Wood2 }
        internal class Piece { public Part part; public Metal metal; public Vector3 pivot; public Mesh mesh; }

        internal class Smith
        {
            static readonly Dictionary<Metal, Material> mats = new Dictionary<Metal, Material>();
            readonly Dictionary<(Part, Metal), (Sword.Shell shell, Vector3 pivot)> shells = new Dictionary<(Part, Metal), (Sword.Shell, Vector3)>();
            Sword.Shell s; Matrix4x4 m = Matrix4x4.identity; Vector3 pivot;
            CreatureMesh wood;

            public static Material Mat(Metal k)
            {
                if (mats.TryGetValue(k, out var m) && m != null) return m;
                switch (k)
                {
                    case Metal.Blued: m = Sword.Metal(new Color(0.3f, 0.32f, 0.37f), 1, 0.74f, new Vector4(30, 3), 0.16f); break;
                    case Metal.Bright: m = Sword.Metal(new Color(0.64f, 0.65f, 0.67f), 1, 0.72f, new Vector4(24, 24), 0.22f); break;
                    case Metal.Brass: m = Sword.Metal(new Color(0.68f, 0.5f, 0.24f), 1, 0.74f, new Vector4(40, 6), 0.07f); break;
                    case Metal.Bronze: m = Sword.Metal(new Color(0.55f, 0.38f, 0.19f), 1, 0.6f, new Vector4(9, 9), 0.3f); break;
                    case Metal.Copper: m = Sword.Metal(new Color(0.72f, 0.36f, 0.22f), 1, 0.7f, new Vector4(18, 18), 0.12f); break;
                    case Metal.Wood2: m = Sword.Metal(new Color(0.3f, 0.16f, 0.08f), 0, 0.4f, new Vector4(14, 3), 0.7f); break;
                    default: m = Sword.Skin(6, 0.0004f, 0.6f); break;
                }
                return mats[k] = m;
            }

            public void Use(Metal k, Part part = Part.Body, Vector3 at = default)
            {
                if (!shells.TryGetValue((part, k), out var e)) shells[(part, k)] = e = (new Sword.Shell(), at);
                s = e.shell; pivot = e.pivot;
            }
            public void At(Matrix4x4 t) => m = t;
            Vector3 To(Vector3 p) => m.MultiplyPoint3x4(p) - pivot;

            // Something turned on a lathe along z at (x, y): pairs of z and radius, from the back to the front.
            // Going back again makes the inside of a bore. sides = 0 for round, 8 for an octagon.
            public void Turn(float x, float y, float tone, int sides, params float[] zr)
            {
                for (int i = 0; i + 3 < zr.Length; i += 2)
                {
                    float z0 = zr[i], r0 = zr[i + 1], z1 = zr[i + 2], r1 = zr[i + 3];
                    bool bore = z1 < z0;
                    var c = new Color(bore ? 0.12f : tone, 0, 0);
                    Vector3 P(float an, float v) { float r = Mathf.Lerp(r0, r1, v); return new Vector3(x + Mathf.Cos(an) * r, y + Mathf.Sin(an) * r, Mathf.Lerp(z0, z1, v)); }
                    Vector3 Under(float an, float v) => P(an, v) - new Vector3(Mathf.Cos(an) * (z1 - z0), Mathf.Sin(an) * (z1 - z0), r0 - r1) * 0.1f;
                    if (sides == 0)
                        s.Sheet(26, 1, (u, v) => To(P(u * Mathf.PI * 2, v)), (u, v) => To(Under(u * Mathf.PI * 2, v)), (u, v, p) => new Vector2(u * 0.08f, p.z), c);
                    else
                        for (int k = 0; k < sides; k++)
                        {
                            float a0 = (k - 0.5f) * Mathf.PI * 2 / sides, a1 = (k + 0.5f) * Mathf.PI * 2 / sides, grow = 1 / Mathf.Cos(Mathf.PI / sides);
                            Vector3 Q(float u, float v) { var p = Vector3.Lerp(P(a0, v), P(a1, v), u); return new Vector3(x + (p.x - x) * grow, y + (p.y - y) * grow, p.z); }
                            s.Sheet(1, 1, (u, v) => To(Q(u, v)), (u, v) => To(Q(u, v) + Under((a0 + a1) / 2, v) - P((a0 + a1) / 2, v)), (u, v, p) => new Vector2((k + u) * 0.01f, p.z), c);
                        }
                }
            }

            // A revolver's cylinder: grooves run along its front part.
            public void Fluted(float y, float z0, float z1, float r, int n, float deep)
            {
                Vector3 P(float u, float v)
                {
                    float an = u * Mathf.PI * 2, f = Mathf.Clamp01(Mathf.Cos(an * n) * 1.6f - 0.6f), at = Mathf.Clamp01((v - 0.35f) / 0.12f);
                    float q = r - deep * Mathf.Sqrt(f) * at;
                    return new Vector3(Mathf.Cos(an) * q, y + Mathf.Sin(an) * q, Mathf.Lerp(z0, z1, v));
                }
                s.Sheet(120, 24, (u, v) => To(P(u, v)), (u, v) => To(new Vector3(0, y, Mathf.Lerp(z0, z1, v))), (u, v, p) => new Vector2(u * 0.12f, p.z), new Color(0.9f, 0, 0));
                s.Sheet(120, 1, (u, v) => To(Vector3.Lerp(new Vector3(0, y, z1), P(u, 1), v)), (u, v) => To(Vector3.Lerp(new Vector3(0, y, z1), P(u, 1), v) - Vector3.forward * 0.01f), (u, v, p) => new Vector2(p.x, p.y), new Color(0.9f, 0, 0));
                s.Sheet(120, 1, (u, v) => To(Vector3.Lerp(new Vector3(0, y, z0), P(u, 0), v)), (u, v) => To(Vector3.Lerp(new Vector3(0, y, z0), P(u, 0), v) + Vector3.forward * 0.01f), (u, v, p) => new Vector2(p.x, p.y), new Color(0.9f, 0, 0));
            }

            // A flat plate with bevelled edges at x: its outline is a convex shape given as pairs of z and y.
            public void Plate(float x, float half, float bevel, float tone, params float[] zy)
            {
                int n = zy.Length / 2; var o = new Vector3[n]; var c = Vector3.zero;
                for (int i = 0; i < n; i++) { o[i] = new Vector3(0, zy[i * 2 + 1], zy[i * 2]); c += o[i] / n; }
                Vector3 In(int i) { var d = o[i % n] - c; return o[i % n] - d.normalized * Mathf.Min(bevel * 1.3f, d.magnitude * 0.5f); }
                var t = new Color(tone, 0, 0); var hone = new Color(tone * 1.12f, 0.5f, 0);
                for (int i = 0; i < n; i++)
                {
                    int e = i;
                    Vector3 a = o[e], b = o[(e + 1) % n], ia = In(e), ib = In(e + 1);
                    Vector3 X(float d) => new Vector3(x + d, 0, 0);
                    s.Sheet(1, 1, (u, v) => To(Vector3.Lerp(a, b, u) + X(Mathf.Lerp(bevel - half, half - bevel, v))), (u, v) => To(c + X(Mathf.Lerp(bevel - half, half - bevel, v))), (u, v, p) => new Vector2(p.y, p.z), t);
                    foreach (var side in new[] { -1f, 1f })
                    {
                        s.Sheet(1, 1, (u, v) => To(Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(ia, ib, u), v) + X(side * (half - bevel * (1 - v)))), (u, v) => To(c + X(0)), (u, v, p) => new Vector2(p.y, p.z), hone);
                        s.Sheet(1, 1, (u, v) => To(Vector3.Lerp(c, Vector3.Lerp(ia, ib, u), v) + X(side * half)), (u, v) => To(Vector3.Lerp(c, Vector3.Lerp(ia, ib, u), v) + X(side * (half - 0.01f))), (u, v, p) => new Vector2(p.y, p.z), t);
                    }
                }
            }

            // A box: centre and half size.
            public void Block(Vector3 c, Vector3 h, float bevel) { var keep = m; m = keep * Matrix4x4.Translate(c); Plate(0, h.x, bevel, 1, -h.z, -h.y, h.z, -h.y, h.z, h.y, -h.z, h.y); m = keep; }

            // A forged bar bent along a path in the zy plane (pairs of z and y): wide across x, thick in the plane.
            public void Bar(float x, float wide, float thick, float taper, params float[] zy)
            {
                int n = zy.Length / 2;
                Vector3 K(int i) { i = Mathf.Clamp(i, 0, n - 1); return new Vector3(x, zy[i * 2 + 1], zy[i * 2]); }
                Vector3 C(float t)
                {
                    t = Mathf.Clamp01(t) * (n - 1); int i = Mathf.Min((int)t, n - 2); t -= i;
                    Vector3 a = K(i - 1), b = K(i), c = K(i + 1), d = K(i + 2);
                    return 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
                }
                s.Sheet(14, n * 7, (u, v) =>
                {
                    var dir = ((C(v + 0.02f) - C(v - 0.02f)) * 1000).normalized; var up = Vector3.Cross(dir, Vector3.right);
                    float an = u * Mathf.PI * 2, end = Mathf.Sqrt(Mathf.Clamp01(Mathf.Min(v, 1 - v) / 0.04f)), k = Mathf.Lerp(1, taper, v) * end, cs = Mathf.Cos(an), sn = Mathf.Sin(an);
                    return To(C(v) + Vector3.right * Mathf.Sign(cs) * Mathf.Pow(Mathf.Abs(cs), 0.6f) * wide * Mathf.Lerp(1, k, 0.5f) * end + up * Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), 0.6f) * thick * k);
                }, (u, v) => To(C(v)), (u, v, p) => new Vector2(u * 0.03f, v * 0.1f), new Color(1, 0, 0));
            }

            // A screw or pin across the gun (along x), its head on the right.
            public void Pin(float x, float y, float z, float r, float len)
            {
                var keep = m; m = keep * Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(0, 90, 0), Vector3.one);
                Turn(0, 0, 1.1f, 0, -len, 0, -len, r, 0, r, r * 0.35f, r * 0.7f, r * 0.35f, 0);
                m = keep;
            }

            // Carved wood: rounded shapes, melted together. tall = how far it reaches up and down from its middle line.
            public void Carve(Vector3 a, Vector3 b, float ra, float rb, float tall = 0, float k = 0.005f)
            {
                wood ??= new CreatureMesh();
                if (tall <= 0) { wood.Add(0, a, b, ra, rb, k); return; }
                var d = (b - a).normalized; var up = Vector3.Cross(d, Vector3.right) * tall;
                wood.Add(0, a + up, b + up, ra, rb, k); wood.Add(0, a - up, b - up, ra, rb, k); wood.Add(0, a, b, ra, rb, k);
            }

            public List<Piece> Done()
            {
                var l = new List<Piece>();
                foreach (var e in shells) { var mesh = e.Value.shell.Done(e.Key.ToString()); l.Add(new Piece { part = e.Key.Item1, metal = e.Key.Item2, pivot = e.Value.pivot, mesh = mesh }); }
                if (wood != null)
                {
                    Color dark = new Color(0.24f, 0.1f, 0.045f), warm = new Color(0.8f, 0.42f, 0.18f);
                    wood.Skin(0.0034f, (p, n, open) =>
                    {
                        // grain runs along the gun and wanders a little
                        float bend = Mathf.PerlinNoise(p.z * 7 + 3, p.y * 9 + 5) * 0.05f, g = Mathf.PerlinNoise((p.y + bend) * 210 + 40, p.z * 6 + 9), fine = Mathf.PerlinNoise((p.y + p.x + bend) * 420 + 80, p.z * 20 + 9);
                        var c = Color.Lerp(dark, warm, Mathf.Clamp01(g * 0.9f + fine * 0.35f - 0.15f)) * Mathf.Lerp(0.55f, 1.1f, open); c.a = 0; return c;
                    });
                    l.Add(new Piece { part = Part.Body, metal = Metal.Wood, mesh = wood.Finish(new[] { Vector3.zero }) });
                }
                return l;
            }
        }

        // The grip of a pistol or the wrist of a stock, along the slope the hand closes on.
        static Vector3 Along(Vector3 grip, float rake, float s) => grip - Quaternion.Euler(rake, 0, 0) * Vector3.up * s;

        static void Guard(Smith s, Metal metal, float z0, float z1, float deep)
        {
            s.Use(metal);
            s.Bar(0, 0.006f, 0.0017f, 1, z1 + 0.018f, 0.006f, z1, 0.0f, z1 - 0.004f, -deep * 0.7f, (z0 + z1) / 2, -deep, z0 + 0.004f, -deep * 0.75f, z0, -0.004f);
            s.Use(Metal.Bright);
            s.Bar(0, 0.0035f, 0.0022f, 0.5f, (z0 + z1) / 2 + 0.002f, 0.008f, (z0 + z1) / 2 + 0.004f, -deep * 0.35f, (z0 + z1) / 2 + 0.011f, -deep * 0.8f); // trigger
        }

        // A flintlock's lock on the right side: plate, cock with its flint, pan, frizzen and spring.
        static void Lock(Smith s, float x, float y, float z)
        {
            s.Use(Metal.Bright);
            s.Plate(x, 0.0032f, 0.0012f, 0.92f, z - 0.062f, y - 0.002f, z - 0.046f, y - 0.011f, z + 0.035f, y - 0.011f, z + 0.056f, y - 0.004f, z + 0.05f, y + 0.007f, z - 0.044f, y + 0.008f);
            s.Pin(x + 0.004f, y - 0.004f, z + 0.043f, 0.0032f, 0.004f); s.Pin(x + 0.004f, y - 0.003f, z - 0.05f, 0.0032f, 0.004f);
            s.Turn(x + 0.008f, y + 0.012f, 0.9f, 0, z + 0.004f, 0, z + 0.004f, 0.0055f, z + 0.024f, 0.0055f, z + 0.024f, 0);                                          // pan
            s.Bar(x + 0.0075f, 0.0052f, 0.0021f, 0.8f, z + 0.028f, y + 0.012f, z + 0.018f, y + 0.021f, z + 0.018f, y + 0.032f, z + 0.024f, y + 0.045f);             // frizzen
            s.Bar(x + 0.0065f, 0.0028f, 0.0014f, 1, z + 0.029f, y + 0.012f, z + 0.045f, y + 0.007f, z + 0.049f, y + 0.001f, z + 0.03f, y - 0.002f);                  // its spring
            var pivot = new Vector3(x + 0.0075f, y + 0.001f, z - 0.018f);
            s.Use(Metal.Bright, Part.Hammer, pivot);
            s.Pin(pivot.x + 0.004f, pivot.y, pivot.z, 0.0052f, 0.007f);
            s.Bar(pivot.x, 0.0032f, 0.0042f, 0.75f, pivot.z, pivot.y, pivot.z - 0.009f, pivot.y + 0.013f, pivot.z - 0.005f, pivot.y + 0.027f, pivot.z + 0.004f, pivot.y + 0.034f);
            s.Bar(pivot.x, 0.0058f, 0.0021f, 0.9f, pivot.z - 0.002f, pivot.y + 0.031f, pivot.z + 0.018f, pivot.y + 0.029f);
            s.Bar(pivot.x, 0.0058f, 0.0021f, 0.9f, pivot.z - 0.002f, pivot.y + 0.041f, pivot.z + 0.018f, pivot.y + 0.038f);
            s.Bar(pivot.x, 0.0022f, 0.0022f, 1, pivot.z + 0.006f, pivot.y + 0.028f, pivot.z + 0.006f, pivot.y + 0.05f);                                               // jaw screw
            s.Use(Metal.Blued, Part.Hammer, pivot);
            s.Plate(pivot.x, 0.0048f, 0.001f, 0.5f, pivot.z + 0.007f, pivot.y + 0.032f, pivot.z + 0.024f, pivot.y + 0.0335f, pivot.z + 0.007f, pivot.y + 0.037f);     // flint
        }

        static void Sight(Smith s, float z, float y) => s.Plate(0, 0.0013f, 0.0004f, 1, z - 0.006f, y, z + 0.004f, y, z + 0.002f, y + 0.006f, z - 0.001f, y + 0.006f);

        static void Flintlock(Smith s)
        {
            const float Y = 0.045f;
            var G = All[0]; Vector3 A(float d) => Along(G.grip, G.rake, d);
            s.Use(Metal.Blued);
            s.Turn(0, Y, 0.9f, 8, -0.034f, 0, -0.034f, 0.0135f, 0.09f, 0.0122f);
            s.Turn(0, Y, 0.9f, 0, 0.09f, 0.0128f, 0.096f, 0.0142f, 0.102f, 0.0142f, 0.106f, 0.0112f, 0.245f, 0.0098f, 0.249f, 0.0122f, 0.262f, 0.0122f, 0.262f, 0.0072f, 0.2f, 0.0072f);
            s.Carve(new Vector3(0, 0.028f, 0.198f), new Vector3(0, 0.026f, 0.04f), 0.0115f, 0.0155f);
            s.Carve(new Vector3(0, 0.03f, 0.05f), new Vector3(0, 0.024f, -0.03f), 0.0165f, 0.0175f, 0.006f);
            s.Carve(new Vector3(0, 0.026f, -0.03f), A(0.03f), 0.0168f, 0.0158f, 0.004f); s.Carve(A(0.03f), A(0.1f), 0.0155f, 0.0172f, 0.005f); s.Carve(A(0.1f), A(0.128f), 0.0175f, 0.02f, 0.006f);
            s.Use(Metal.Brass);
            var butt = A(0.13f);
            s.At(Matrix4x4.TRS(butt, Quaternion.Euler(G.rake + 90, 0, 0), Vector3.one));
            s.Turn(0, 0, 1, 0, -0.012f, 0.0285f, -0.002f, 0.03f, 0.008f, 0.0285f, 0.016f, 0.02f, 0.02f, 0.008f, 0.0225f, 0.006f, 0.0235f, 0);
            s.At(Matrix4x4.identity);
            s.Turn(0, 0.032f, 1, 0, 0.196f, 0, 0.196f, 0.0158f, 0.212f, 0.0148f, 0.216f, 0.0135f, 0.216f, 0);  // cap at the end of the stock
            s.Turn(0, 0.021f, 0.85f, 0, 0.21f, 0.0042f, 0.24f, 0.0042f, 0.248f, 0.0055f, 0.253f, 0.0055f, 0.253f, 0); // ramrod
            Guard(s, Metal.Brass, -0.004f, 0.052f, 0.026f);
            s.Plate(-0.0172f, 0.0018f, 0.0008f, 1, -0.04f, 0.024f, -0.02f, 0.017f, 0.03f, 0.018f, 0.045f, 0.025f, 0.03f, 0.031f, -0.02f, 0.032f); // side plate
            Lock(s, 0.0185f, 0.028f, 0.012f);
            s.Use(Metal.Brass); Sight(s, 0.236f, Y + 0.009f);
        }

        static void Revolver(Smith s)
        {
            const float Y = 0.05f, Axis = 0.034f;
            var G = All[1]; Vector3 A(float d) => Along(G.grip, G.rake, d);
            s.Use(Metal.Blued);
            // frame: a strap over the cylinder, a plate behind it, a block in front and a floor below
            s.Plate(0, 0.0085f, 0.0015f, 0.9f, -0.03f, 0.058f, 0.058f, 0.058f, 0.058f, 0.064f, -0.02f, 0.0645f, -0.031f, 0.062f);
            s.Plate(0, 0.0125f, 0.003f, 0.9f, -0.042f, 0.016f, -0.0105f, 0.004f, -0.0105f, 0.06f, -0.028f, 0.062f, -0.04f, 0.044f);
            s.Plate(0, 0.0105f, 0.002f, 0.9f, 0.038f, 0.004f, 0.056f, 0.014f, 0.06f, 0.06f, 0.038f, 0.06f);
            s.Plate(0, 0.009f, 0.002f, 0.9f, -0.03f, 0.0f, 0.046f, 0.0f, 0.05f, 0.011f, -0.03f, 0.011f);
            s.Turn(0, Y, 0.9f, 0, 0.056f, 0.0128f, 0.064f, 0.0128f, 0.066f, 0.0112f, 0.232f, 0.0098f, 0.235f, 0.0085f, 0.235f, 0.0056f, 0.17f, 0.0056f);
            s.Turn(0.004f, 0.032f, 0.9f, 0, 0.056f, 0.0058f, 0.15f, 0.0058f, 0.154f, 0.004f, 0.154f, 0);  // ejector rod
            s.Use(Metal.Bright);
            s.Turn(0.004f, 0.032f, 1, 0, 0.154f, 0.0025f, 0.166f, 0.0025f, 0.166f, 0.0048f, 0.171f, 0.0048f, 0.171f, 0);
            Sight(s, 0.226f, Y + 0.009f);
            s.Pin(0.0125f, 0.022f, -0.022f, 0.003f, 0.004f); s.Pin(0.0125f, 0.05f, -0.026f, 0.003f, 0.004f);
            // cylinder with flutes and the chambers' dark mouths
            var c = new Vector3(0, Axis, 0);
            s.Use(Metal.Blued, Part.Cylinder, c);
            s.Fluted(Axis, -0.009f, 0.0365f, 0.0205f, 6, 0.0045f);
            for (int i = 0; i < 6; i++)
            {
                float an = (i * 60 + 90) * Mathf.Deg2Rad, x = Mathf.Cos(an) * 0.0132f, y = Axis + Mathf.Sin(an) * 0.0132f;
                s.Turn(x, y, 0.15f, 0, 0.0366f, 0.0052f, 0.0368f, 0);
            }
            s.Use(Metal.Brass, Part.Cylinder, c);
            for (int i = 0; i < 6; i++) { float an = (i * 60 + 90) * Mathf.Deg2Rad; s.Turn(Mathf.Cos(an) * 0.0132f, Axis + Mathf.Sin(an) * 0.0132f, 1, 0, -0.0102f, 0, -0.0102f, 0.0062f, -0.009f, 0.0062f); }
            var h = new Vector3(0, 0.03f, -0.03f);
            s.Use(Metal.Bright, Part.Hammer, h);
            s.Bar(0, 0.0042f, 0.006f, 0.6f, h.z, h.y, h.z - 0.008f, h.y + 0.018f, h.z + 0.002f, h.y + 0.032f, h.z + 0.013f, h.y + 0.034f);
            s.Bar(0, 0.0045f, 0.0022f, 0.8f, h.z - 0.004f, h.y + 0.028f, h.z - 0.016f, h.y + 0.033f, h.z - 0.026f, h.y + 0.03f);
            Guard(s, Metal.Brass, -0.002f, 0.044f, 0.027f);
            s.Bar(0, 0.0085f, 0.0026f, 1, -0.036f, 0.032f, A(0.02f).z - 0.018f, A(0.02f).y, A(0.09f).z - 0.018f, A(0.09f).y - 0.004f, A(0.112f).z - 0.012f, A(0.112f).y - 0.006f); // backstrap
            s.Carve(A(0.006f), A(0.05f), 0.0135f, 0.0128f, 0.0065f); s.Carve(A(0.05f), A(0.108f), 0.0128f, 0.0165f, 0.009f);
        }

        static void LongStock(Smith s, Spec g, float front, float barrelY)
        {
            Vector3 A(float d) => Along(g.grip, g.rake, d);
            s.Carve(new Vector3(0, barrelY - 0.018f, front - 0.008f), new Vector3(0, barrelY - 0.02f, 0.06f), 0.0135f, 0.0165f);
            s.Carve(new Vector3(0, 0.026f, 0.07f), new Vector3(0, 0.024f, -0.03f), 0.0175f, 0.018f, 0.007f);
            s.Carve(new Vector3(0, 0.024f, -0.03f), A(0.06f), 0.0172f, 0.0155f, 0.004f);
            s.Carve(A(0.05f), A(0.11f), 0.0155f, 0.0185f, 0.006f);
            var butt = A(0.11f);
            s.Carve(butt, new Vector3(0, -0.092f, -0.33f), 0.0185f, 0.021f, 0.012f, 0.007f);
            s.Carve(butt + new Vector3(0, -0.012f, -0.04f), new Vector3(0, -0.128f, -0.335f), 0.018f, 0.02f, 0.012f, 0.007f);
        }

        static void ButtPlate(Smith s, Metal metal)
        {
            s.Use(metal);
            s.Bar(0, 0.021f, 0.0035f, 1, -0.33f, -0.056f, -0.353f, -0.07f, -0.35f, -0.11f, -0.356f, -0.16f);
        }

        static void Blunderbuss(Smith s)
        {
            const float Y = 0.048f;
            LongStock(s, All[2], 0.27f, Y);
            s.Use(Metal.Brass);
            s.Turn(0, Y, 0.95f, 8, -0.034f, 0, -0.034f, 0.0185f, 0.09f, 0.017f);
            s.Turn(0, Y, 0.95f, 0, 0.09f, 0.018f, 0.096f, 0.02f, 0.104f, 0.02f, 0.108f, 0.0162f, 0.24f, 0.0172f, 0.29f, 0.0205f, 0.33f, 0.0272f, 0.36f, 0.036f, 0.376f, 0.0425f, 0.379f, 0.0455f, 0.385f, 0.0455f, 0.387f, 0.043f, 0.387f, 0.0395f, 0.36f, 0.031f, 0.32f, 0.02f, 0.25f, 0.012f);
            s.Turn(0, Y - 0.018f, 1, 0, 0.262f, 0, 0.262f, 0.0172f, 0.278f, 0.0165f, 0.282f, 0.014f, 0.282f, 0);
            Guard(s, Metal.Brass, -0.004f, 0.056f, 0.028f);
            ButtPlate(s, Metal.Brass);
            s.Plate(-0.0182f, 0.0018f, 0.0008f, 1, -0.045f, 0.024f, -0.02f, 0.016f, 0.035f, 0.017f, 0.05f, 0.025f, 0.035f, 0.032f, -0.02f, 0.033f);
            Lock(s, 0.0195f, 0.028f, 0.012f);
        }

        static void Rifle(Smith s)
        {
            const float Y = 0.046f;
            LongStock(s, All[3], 0.66f, Y);
            s.Use(Metal.Blued);
            s.Turn(0, Y, 0.9f, 8, -0.034f, 0, -0.034f, 0.0145f, 0.76f, 0.0118f, 0.76f, 0.0055f, 0.68f, 0.0055f);
            s.Plate(0, 0.006f, 0.001f, 0.9f, 0.14f, Y + 0.012f, 0.16f, Y + 0.012f, 0.157f, Y + 0.02f, 0.153f, Y + 0.02f);
            Guard(s, Metal.Brass, -0.004f, 0.056f, 0.028f);
            s.Bar(0, 0.0055f, 0.002f, 0.6f, -0.004f, -0.012f, -0.03f, -0.036f, -0.062f, -0.047f, -0.09f, -0.056f);         // the guard's tail
            ButtPlate(s, Metal.Brass);
            Sight(s, 0.735f, Y + 0.011f);
            foreach (var z in new[] { 0.24f, 0.4f, 0.56f }) s.Turn(0, Y - 0.01f, 1, 0, z, 0, z, 0.0212f, z + 0.002f, 0.0222f, z + 0.012f, 0.0222f, z + 0.014f, 0.0212f, z + 0.014f, 0); // bands
            s.Turn(0, Y - 0.017f, 1, 0, 0.655f, 0, 0.655f, 0.0165f, 0.668f, 0.016f, 0.674f, 0.0125f, 0.674f, 0);
            s.Plate(0.0205f, 0.0012f, 0.0005f, 1, -0.27f, -0.094f, -0.24f, -0.104f, -0.17f, -0.078f, -0.155f, -0.066f, -0.17f, -0.058f, -0.25f, -0.076f); // patch box
            s.Plate(-0.0182f, 0.0018f, 0.0008f, 1, -0.045f, 0.024f, -0.02f, 0.016f, 0.035f, 0.017f, 0.05f, 0.025f, 0.035f, 0.032f, -0.02f, 0.033f);
            s.Turn(0, Y - 0.03f, 0.8f, 0, 0.66f, 0.0036f, 0.735f, 0.0036f, 0.74f, 0.005f, 0.748f, 0.005f, 0.748f, 0);
            Lock(s, 0.0195f, 0.028f, 0.012f);
        }

        static void Repeater(Smith s)
        {
            const float Y = 0.05f;
            var g = All[4]; Vector3 A(float d) => Along(g.grip, g.rake, d);
            // butt and fore-end; the middle is a brass receiver
            s.Carve(new Vector3(0, 0.022f, -0.05f), A(0.06f), 0.015f, 0.0148f, 0.006f);
            s.Carve(A(0.05f), A(0.11f), 0.0148f, 0.0178f, 0.006f);
            s.Carve(A(0.11f), new Vector3(0, -0.092f, -0.33f), 0.0178f, 0.02f, 0.012f, 0.007f);
            s.Carve(A(0.11f) + new Vector3(0, -0.012f, -0.04f), new Vector3(0, -0.128f, -0.335f), 0.017f, 0.0195f, 0.012f, 0.007f);
            s.Carve(new Vector3(0, 0.036f, 0.134f), new Vector3(0, 0.036f, 0.3f), 0.016f, 0.0155f, 0.006f);
            s.Use(Metal.Brass);
            s.Plate(0, 0.0195f, 0.0035f, 1, -0.065f, 0.012f, -0.045f, 0.002f, 0.112f, 0.002f, 0.118f, 0.008f, 0.118f, 0.064f, -0.012f, 0.064f, -0.06f, 0.042f);
            s.Turn(0, 0.036f, 1, 0, 0.312f, 0, 0.312f, 0.0205f, 0.318f, 0.0215f, 0.326f, 0.0215f, 0.33f, 0.02f, 0.33f, 0);
            ButtPlate(s, Metal.Brass);
            s.Use(Metal.Blued);
            s.Turn(0, Y, 0.9f, 8, 0.116f, 0.0118f, 0.56f, 0.0108f, 0.56f, 0.0055f, 0.5f, 0.0055f);
            s.Turn(0, 0.026f, 0.9f, 0, 0.12f, 0.0092f, 0.535f, 0.0092f, 0.539f, 0.0075f, 0.539f, 0);
            s.Plate(0, 0.0065f, 0.001f, 0.9f, 0.17f, Y + 0.01f, 0.19f, Y + 0.01f, 0.187f, Y + 0.018f, 0.182f, Y + 0.018f);
            s.Plate(0.0196f, 0.0008f, 0.0003f, 0.6f, 0.03f, 0.026f, 0.07f, 0.026f, 0.074f, 0.032f, 0.07f, 0.038f, 0.03f, 0.038f, 0.026f, 0.032f); // loading gate
            foreach (var z in new[] { 0.45f }) { s.Turn(0, 0.037f, 0.9f, 0, z, 0, z, 0.0262f, z + 0.012f, 0.0262f, z + 0.012f, 0); }
            s.Use(Metal.Bright);
            Sight(s, 0.545f, Y + 0.01f);
            s.Turn(0, 0.058f, 1, 0, -0.03f, 0, -0.03f, 0.0065f, 0.03f, 0.0065f); // bolt
            s.Pin(0.0198f, 0.014f, 0.1f, 0.0034f, 0.004f); s.Pin(0.0198f, 0.016f, -0.04f, 0.0034f, 0.004f); s.Pin(0.0198f, 0.05f, 0.02f, 0.003f, 0.004f);
            var h = new Vector3(0, 0.035f, -0.038f);
            s.Use(Metal.Bright, Part.Hammer, h);
            s.Bar(0, 0.0045f, 0.0055f, 0.6f, h.z, h.y, h.z - 0.007f, h.y + 0.015f, h.z, h.y + 0.028f, h.z + 0.01f, h.y + 0.03f);
            s.Bar(0, 0.005f, 0.0022f, 0.8f, h.z - 0.002f, h.y + 0.025f, h.z - 0.013f, h.y + 0.032f, h.z - 0.022f, h.y + 0.03f);
            // the lever: a loop round the trigger and a longer one for the fingers
            var l = new Vector3(0, 0.004f, 0.062f);
            s.Use(Metal.Blued, Part.Lever, l);
            Vector3 e1 = A(0.045f) + new Vector3(0, -0.02f, 0.022f), e2 = A(0.112f) + new Vector3(0, -0.02f, 0.012f), e3 = A(0.122f) + new Vector3(0, -0.008f, -0.004f);
            s.Bar(0, 0.0055f, 0.0022f, 1, l.z, l.y, l.z - 0.004f, -0.018f, 0.032f, -0.028f, 0.004f, -0.026f, e1.z + 0.014f, e1.y - 0.016f, e2.z + 0.012f, e2.y - 0.014f, e2.z - 0.004f, e2.y - 0.014f, e3.z, e3.y);
            s.Use(Metal.Bright);
            s.Bar(0, 0.0035f, 0.0022f, 0.5f, 0.026f, 0.006f, 0.028f, -0.008f, 0.035f, -0.02f);
        }

        static void Cannon(Smith s)
        {
            const float Y = 0.05f;
            var g = All[5]; Vector3 A(float d) => Along(g.grip, g.rake, d);
            s.Use(Metal.Bronze);
            s.Turn(0, Y, 1, 0, -0.082f, 0, -0.08f, 0.007f, -0.074f, 0.0095f, -0.067f, 0.007f, -0.062f, 0.009f, -0.056f, 0.024f, -0.05f, 0.033f, -0.044f, 0.0365f, -0.034f, 0.0365f, -0.03f, 0.0325f, 0.05f, 0.0315f, 0.054f, 0.035f, 0.066f, 0.035f, 0.07f, 0.0295f,
                0.16f, 0.0272f, 0.164f, 0.0305f, 0.172f, 0.0305f, 0.176f, 0.0265f, 0.285f, 0.0252f, 0.292f, 0.0285f, 0.3f, 0.0265f, 0.316f, 0.0345f, 0.322f, 0.037f, 0.33f, 0.037f, 0.333f, 0.0345f, 0.333f, 0.0195f, 0.22f, 0.0195f);
            s.Turn(0, Y + 0.031f, 0.8f, 0, -0.03f, 0, -0.03f, 0.006f, -0.012f, 0.006f, -0.012f, 0);
            for (int i = 0; i < 10; i++) // studs round the breech
            {
                float an = i * 36 * Mathf.Deg2Rad;
                s.At(Matrix4x4.TRS(new Vector3(Mathf.Cos(an) * 0.031f, Y + Mathf.Sin(an) * 0.031f, 0.01f), Quaternion.LookRotation(new Vector3(Mathf.Cos(an), Mathf.Sin(an), 0)), Vector3.one));
                s.Turn(0, 0, 1.1f, 0, -0.001f, 0.0042f, 0.0025f, 0.0032f, 0.0035f, 0);
            }
            s.At(Matrix4x4.identity);
            s.Carve(new Vector3(0, 0.017f, 0.235f), new Vector3(0, 0.014f, 0.03f), 0.0175f, 0.0215f, 0.003f);
            s.Carve(new Vector3(0, 0.014f, 0.04f), new Vector3(0, 0.012f, -0.04f), 0.0215f, 0.0195f, 0.004f);
            s.Carve(new Vector3(0, 0.012f, -0.035f), A(0.05f), 0.0185f, 0.0165f, 0.005f); s.Carve(A(0.05f), A(0.13f), 0.0165f, 0.021f, 0.007f);
            s.Use(Metal.Blued);
            foreach (var z in new[] { 0.09f, 0.2f }) s.Turn(0, 0.036f, 0.8f, 0, z, 0, z, 0.0415f, z + 0.014f, 0.0415f, z + 0.014f, 0); // iron straps
            Guard(s, Metal.Blued, -0.006f, 0.05f, 0.028f);
            s.Use(Metal.Bronze);
            s.At(Matrix4x4.TRS(A(0.13f), Quaternion.Euler(g.rake + 90, 0, 0), Vector3.one));
            s.Turn(0, 0, 1, 0, -0.008f, 0.0285f, 0.004f, 0.031f, 0.014f, 0.0275f, 0.022f, 0.016f, 0.028f, 0.009f, 0.034f, 0.0085f, 0.038f, 0);
            s.At(Matrix4x4.identity);
            var h = new Vector3(0.036f, 0.034f, -0.045f); // a match in a serpent-shaped arm
            s.Use(Metal.Blued, Part.Hammer, h);
            s.Pin(h.x + 0.004f, h.y, h.z, 0.006f, 0.008f);
            s.Bar(h.x, 0.0034f, 0.004f, 0.6f, h.z, h.y, h.z - 0.012f, h.y + 0.022f, h.z + 0.004f, h.y + 0.044f, h.z + 0.024f, h.y + 0.05f, h.z + 0.032f, h.y + 0.043f);
            s.Use(Metal.Copper, Part.Hammer, h);
            s.Bar(h.x, 0.003f, 0.003f, 0.8f, h.z + 0.02f, h.y + 0.06f, h.z + 0.028f, h.y + 0.046f, h.z + 0.034f, h.y + 0.036f);
        }
    }

    // A star of fire that is gone in a blink.
    public class MuzzleFlash : MonoBehaviour
    {
        public float size = 0.2f;
        float t;
        readonly List<Transform> rays = new List<Transform>();
        Light glow;

        void Start()
        {
            for (int i = 0; i < 7; i++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                var c = q.GetComponent<Collider>(); c.enabled = false; Destroy(c);
                q.transform.SetParent(transform, false);
                q.GetComponent<Renderer>().sharedMaterial = Juice.SparkMat();
                var mesh = q.GetComponent<MeshFilter>().mesh;
                var col = i == 0 ? new Color(1, 0.95f, 0.75f) : new Color(1, 0.62f, 0.2f); mesh.colors = new[] { col, col, col, col };
                rays.Add(q.transform);
            }
            glow = gameObject.AddComponent<Light>();
            glow.type = LightType.Point; glow.range = 9; glow.color = new Color(1, 0.72f, 0.38f);
            LateUpdate();
        }

        void LateUpdate()
        {
            float k = 1 - t / 0.09f; t += Mathf.Min(Time.deltaTime, 0.03f); // seen for a few frames even on a slow phone
            if (k <= 0) { Destroy(gameObject); return; }
            glow.intensity = 3.5f * k;
            var cam = Camera.main; var back = cam != null ? cam.transform.rotation : transform.rotation;
            float world = size / Mathf.Max(0.01f, transform.lossyScale.x);
            for (int i = 0; i < rays.Count; i++)
            {
                rays[i].rotation = back * Quaternion.Euler(0, 0, i * 61);
                rays[i].localScale = (i == 0 ? new Vector3(1.5f, 1.5f, 1) : new Vector3(0.3f, 2.3f + (i % 3) * 0.5f, 1)) * world * (0.5f + 0.5f * k);
            }
        }
    }
}
