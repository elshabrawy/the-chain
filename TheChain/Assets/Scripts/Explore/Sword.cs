using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // The Keeper's Blade: a forged longsword with a fuller, runes, a flared guard, a wrapped grip and a wheel pommel.
    // Held, a gloved hand grips it. The origin is just under the guard and the point is up (y).
    public class Sword : MonoBehaviour
    {
        const float Point = 0.8f, HalfWidth = 0.027f, HalfThick = 0.0058f;

        static Mesh bladeMesh, guardMesh, gripMesh, wireMesh, pommelMesh, handMesh, triggerMesh, armMesh;
        static Texture2D wear, runes, leather;
        Material steel;
        Glove glove;

        public static Sword Create(Transform parent, bool held)
        {
            if (bladeMesh == null) Forge();
            var s = new GameObject("Sword").AddComponent<Sword>();
            s.transform.SetParent(parent, false);
            var bronze = Metal(new Color(0.62f, 0.45f, 0.2f), 1, 0.7f, new Vector4(8, 8), 0.12f);
            s.steel = Metal(new Color(0.72f, 0.75f, 0.8f), 1, 0.82f, new Vector4(45, 1.5f), 0.22f);
            s.steel.SetTexture("_Rune", runes);
            s.Part(bladeMesh, s.steel, held); s.Part(guardMesh, bronze, held); s.Part(pommelMesh, bronze, held);
            s.Part(gripMesh, Metal(new Color(0.17f, 0.085f, 0.045f), 0, 0.42f, new Vector4(22, 22), 0.9f), held);
            s.Part(wireMesh, Metal(new Color(0.7f, 0.58f, 0.36f), 1, 0.7f, new Vector4(30, 30), 0.2f), held);
            s.SetPower(1);
            if (held) s.glove = Glove.Create(s.transform, Vector3.zero, Quaternion.identity, false, false);
            return s;
        }

        // Leather, cloth or oiled wood: the colours come from the mesh.
        internal static Material Skin(float tiling, float bump, float gloss)
        {
            if (wear == null) wear = leather = CreatureMesh.MakeRelief(CreatureMesh.Relief.Skin);
            var sh = Resources.Load<Shader>("Creature");
            if (sh == null || !sh.isSupported) return Build.Mat(new Color(0.25f, 0.15f, 0.09f), 0.3f);
            var m = new Material(sh);
            m.SetTexture("_Detail", leather); m.SetFloat("_Tiling", tiling); m.SetFloat("_Bump", bump); m.SetFloat("_Gloss", gloss);
            return m;
        }

        // A gloved hand closed round something along its y axis, and the forearm behind it. Guns use it too.
        public class Glove
        {
            static Material leatherMat;
            Transform root, hand, arm; bool firm;

            // left = mirrored; trigger = the first finger reaches for a trigger, and the hand does not turn about the grip
            public static Glove Create(Transform parent, Vector3 pos, Quaternion rot, bool left, bool trigger)
            {
                if (leatherMat == null) leatherMat = Skin(9, 0.0012f, 0.38f);
                if (handMesh == null) Hand();
                var g = new Glove { firm = trigger, root = new GameObject("Glove").transform };
                g.root.SetParent(parent, false);
                g.root.localPosition = pos; g.root.localRotation = rot; g.root.localScale = new Vector3(left ? -1 : 1, 1, 1);
                g.hand = Part(g.root, trigger ? triggerMesh : handMesh, leatherMat, true); g.arm = Part(g.root, armMesh, leatherMat, true);
                return g;
            }

            // The grip is round: the hand turns about it so that the wrist is on the elbow's side, and the arm follows.
            public void Reach(Vector3 elbow)
            {
                var e = root.InverseTransformPoint(elbow);
                hand.localEulerAngles = new Vector3(0, firm ? 0 : (Mathf.Atan2(e.x, e.z) - Mathf.Atan2(Wrist.x, Wrist.z)) * Mathf.Rad2Deg, 0);
                arm.localPosition = hand.localRotation * Wrist;
                arm.localRotation = Quaternion.LookRotation(e - arm.localPosition);
            }
        }

        // The runes burn brighter with every power stone.
        public void SetPower(int power)
        {
            float k = 0.8f + 0.55f * (power - 1);
            steel.SetColor("_RuneGlow", new Color(0.3f * k, 0.75f * k, 1.15f * k, 1));
        }

        internal static Material Metal(Color c, float metal, float gloss, Vector4 grain, float bump)
        {
            if (wear == null) wear = leather = CreatureMesh.MakeRelief(CreatureMesh.Relief.Skin);
            var sh = Resources.Load<Shader>("Steel");
            if (sh == null || !sh.isSupported) return Build.Mat(c, gloss);
            var m = new Material(sh);
            m.SetColor("_Color", c); m.SetFloat("_Metal", metal); m.SetFloat("_Gloss", gloss);
            m.SetTexture("_Detail", wear); m.SetVector("_Grain", grain); m.SetFloat("_Bump", bump);
            return m;
        }

        void Part(Mesh mesh, Material m, bool held) => Part(transform, mesh, m, held);

        static Transform Part(Transform parent, Mesh mesh, Material m, bool held)
        {
            var g = new GameObject(mesh.name);
            g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m;
            if (held) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // right by the lantern: its shadow would fill the room
            return g.transform;
        }

        // ---------------- In the hand ----------------

        const float HeldYaw = -8;
        static readonly Vector3 Wrist = new Vector3(0.034f, -0.118f, -0.062f); // from the grip
        static readonly Vector3 Elbow = new Vector3(0.42f, -0.62f, 0.12f);     // from the eyes
        static readonly Vector3 RestPos = new Vector3(0.3f, -0.235f, 0.6f);
        static readonly Quaternion RestRot = Quaternion.Euler(24, 0, 9);

        // t = how far into a swing (0..1; outside = at rest), walk = metres walked, moving 0..1, low = still recovering 0..1
        public void Hold(float t, float walk, float moving, float low)
        {
            // lift to the shoulder, cut down across the view, carry through, come back
            var keys = new[] { 0f, 0.16f, 0.42f, 0.6f, 1f };
            var pos = new[] { RestPos, new Vector3(0.33f, -0.1f, 0.52f), new Vector3(0.0f, -0.17f, 0.68f), new Vector3(-0.22f, -0.32f, 0.6f), RestPos };
            var rot = new[] { RestRot, Quaternion.Euler(-12, 10, -32), Quaternion.Euler(62, -12, 38), Quaternion.Euler(74, -30, 82), RestRot };
            Vector3 p = RestPos; var q = RestRot;
            if (t > 0 && t < 1)
            {
                int i = 0; while (t > keys[i + 1]) i++;
                float k = (t - keys[i]) / (keys[i + 1] - keys[i]);
                if (i == 0 || i == 3) k = Mathf.SmoothStep(0, 1, k);
                p = Vector3.Lerp(pos[i], pos[i + 1], k); q = Quaternion.Slerp(rot[i], rot[i + 1], k);
            }
            float step = walk * Mathf.PI * 2 / 1.5f, time = Time.time;
            p += new Vector3(Mathf.Sin(step * 0.5f) * 0.012f, -Mathf.Abs(Mathf.Cos(step * 0.5f)) * 0.014f, 0) * moving;
            p.y += Mathf.Sin(time * 1.6f) * 0.003f - low * 0.05f; // breathing
            q *= Quaternion.Euler(low * 9 + Mathf.Sin(time * 1.6f) * 0.5f, 0, Mathf.Sin(step * 0.5f) * 1.5f * moving);
            var holder = transform.parent;
            holder.localPosition = p;
            holder.localRotation = q * Quaternion.Euler(0, HeldYaw, 0);
            holder.localScale = Vector3.one * 0.6f;
            glove?.Reach(holder.parent.TransformPoint(Elbow));
        }

        // ---------------- Making it ----------------

        internal class Shell
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            readonly List<Vector4> t = new List<Vector4>(); readonly List<Vector2> uv = new List<Vector2>();
            readonly List<Color> c = new List<Color>(); readonly List<int> tri = new List<int>();

            // Vector3.normalized gives zero for very short vectors, and the slopes near a point are short.
            static Vector3 Unit(Vector3 a) => (a * 10000).normalized;

            // A sheet p(u, v), u and v in 0..1. It faces away from "inside".
            public void Sheet(int nu, int nv, Func<float, float, Vector3> p, Func<float, float, Vector3> inside, Func<float, float, Vector3, Vector2> map, Color tone)
            {
                int first = v.Count; const float E = 0.002f;
                for (int j = 0; j <= nv; j++)
                    for (int i = 0; i <= nu; i++)
                    {
                        float a = i / (float)nu, b = j / (float)nv;
                        // slopes are taken a little inside the ends, where a sheet may shrink to a point
                        float b2 = Mathf.Clamp(b, 0.003f, 0.997f), a2 = Mathf.Clamp(a, E, 1 - E);
                        var at = p(a, b);
                        Vector3 du = p(a2 + E, b2) - p(a2 - E, b2), dv = p(a2, b2 + E) - p(a2, b2 - E);
                        var nn = Unit(Vector3.Cross(Unit(du), Unit(dv)));
                        if (nn == Vector3.zero) nn = Unit(p(a2, b2) - inside(a2, b2));
                        if (Vector3.Dot(nn, p(a2, b2) - inside(a2, b2)) < 0) nn = -nn;
                        v.Add(at); n.Add(nn); uv.Add(map(a, b, at)); c.Add(tone);
                        var tg = Unit(du); if (tg == Vector3.zero) tg = Unit(Vector3.Cross(nn, Mathf.Abs(nn.y) < 0.9f ? Vector3.up : Vector3.right)); t.Add(new Vector4(tg.x, tg.y, tg.z, Vector3.Dot(Vector3.Cross(nn, tg), dv) < 0 ? -1 : 1));
                    }
                for (int j = 0; j < nv; j++)
                    for (int i = 0; i < nu; i++)
                    {
                        int a = first + j * (nu + 1) + i, b = a + 1, d = a + nu + 1, e = d + 1;
                        var face = Vector3.Cross(v[e] - v[a], v[d] - v[b]);
                        if (Vector3.Dot(face, n[a] + n[b] + n[d] + n[e]) > 0) tri.AddRange(new[] { a, e, d, a, b, e });
                        else tri.AddRange(new[] { a, d, e, a, e, b });
                    }
            }

            public Mesh Done(string name)
            {
                // face = diagonal x diagonal, so check the winding against the normals once more, triangle by triangle
                for (int i = 0; i < tri.Count; i += 3)
                    if (Vector3.Dot(Vector3.Cross(v[tri[i + 1]] - v[tri[i]], v[tri[i + 2]] - v[tri[i]]), n[tri[i]] + n[tri[i + 1]] + n[tri[i + 2]]) < 0) (tri[i + 1], tri[i + 2]) = (tri[i + 2], tri[i + 1]);
                var m = new Mesh { name = name };
                m.SetVertices(v); m.SetNormals(n); m.SetTangents(t); m.SetUVs(0, uv); m.SetColors(c); m.SetTriangles(tri, 0);
                m.RecalculateBounds();
                return m;
            }
        }

        static float Pow(float x, float e) => Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), e);

        static void Forge()
        {
            if (wear == null) wear = leather = CreatureMesh.MakeRelief(CreatureMesh.Relief.Skin);
            runes = Runes();
            Color plain = new Color(0.92f, 0, 0), honed = new Color(1.15f, 1, 0), dark = new Color(0.62f, 0, 0);

            // --- blade
            float Width(float y)
            {
                float w = Mathf.Lerp(HalfWidth, 0.018f, Mathf.Clamp01(y / 0.68f));
                if (y > 0.66f) w *= Mathf.Pow(Mathf.Clamp01(1 - Mathf.Pow((y - 0.66f) / (Point - 0.66f), 1.7f)), 0.75f);
                return w;
            }
            // half thickness at x (0 = middle, 1 = edge)
            float Thick(float x, float y)
            {
                float T = HalfThick * Mathf.Lerp(1, 0.6f, y / Point) * Mathf.Clamp01(Width(y) / 0.014f), k;
                if (x > 0.8f) k = Mathf.Lerp(0.42f, 0.02f, (x - 0.8f) / 0.2f);
                else if (x > 0.3f) k = Mathf.Lerp(1, 0.42f, (x - 0.3f) / 0.5f);
                else k = 1;
                float groove = Mathf.Clamp01((0.54f - y) / 0.06f);
                if (x < 0.3f) k -= 0.62f * groove * Mathf.Sqrt(Mathf.Max(0, 1 - x * x / 0.09f));
                return T * k;
            }
            // small nicks from old fights
            float Nick(float y)
            {
                float d = 0;
                foreach (var (at, deep, wide) in new[] { (0.31f, 0.0016f, 0.004f), (0.44f, 0.001f, 0.003f), (0.57f, 0.0019f, 0.005f), (0.21f, 0.0008f, 0.003f) }) d = Mathf.Max(d, deep * Mathf.Clamp01(1 - Mathf.Abs(y - at) / wide));
                return d;
            }
            var bl = new Shell();
            foreach (float z in new[] { -1f, 1f })
                foreach (var (x0, x1, n, tone) in new[] { (-1f, -0.8f, 1, honed), (-0.8f, -0.3f, 1, plain), (-0.3f, 0.3f, 10, dark), (0.3f, 0.8f, 1, plain), (0.8f, 1f, 1, honed) })
                {
                    float a = x0, b = x1;
                    Vector3 P(float u, float v)
                    {
                        float x = Mathf.Lerp(a, b, u), y = v * Point, w = Width(y);
                        float nick = Mathf.Abs(x) > 0.99f ? Nick(x > 0 ? y : y + 0.07f) : 0;
                        return new Vector3(x * w - Mathf.Sign(x) * nick, y, z * Thick(Mathf.Abs(x), y));
                    }
                    bl.Sheet(n, 160, P, (u, v) => { var q = P(u, v); return new Vector3(q.x * 0.9f, q.y, -z * 0.02f); }, (u, v, p) => new Vector2(p.x, p.y), tone);
                }
            bladeMesh = bl.Done("Blade");

            // --- guard: a bar that flares and dips towards the point, thicker in the middle
            var gu = new Shell();
            const float G = 0.115f;
            Vector3 Mid(float v) { float x = Mathf.Lerp(-G, G, v); return new Vector3(x, 0.002f + 0.022f * Mathf.Pow(Mathf.Abs(x) / G, 2.2f), 0); }
            gu.Sheet(28, 64, (u, v) =>
            {
                float k = Mathf.Abs(v * 2 - 1), end = Mathf.Sqrt(Mathf.Clamp01((1 - k) / 0.05f)), an = u * Mathf.PI * 2;
                float core = Mathf.Exp(-k * k * 40);
                float h = (0.0068f + 0.0055f * Mathf.Pow(k, 4) + 0.006f * core) * end, d = (0.0085f - 0.002f * k + 0.0075f * core) * end;
                return Mid(v) + new Vector3(0, Pow(Mathf.Sin(an), 0.65f) * h, Pow(Mathf.Cos(an), 0.65f) * d);
            }, (u, v) => Mid(v), (u, v, p) => new Vector2(u * 0.05f, p.x), new Color(1, 0, 0));
            guardMesh = gu.Done("Guard");

            // --- grip: leather wound over a wooden core, swelling in the middle, with twisted wire in the turns
            const float Top = -0.008f, End = -0.232f, Turns = 13;
            float Girth(float v) => 0.0135f + 0.0032f * Mathf.Sin(v * Mathf.PI) - 0.0015f * v;
            Vector3 Around(float an, float v, float r) => new Vector3(Mathf.Cos(an) * r * 1.18f, Mathf.Lerp(Top, End, v), Mathf.Sin(an) * r * 0.95f);
            var gr = new Shell();
            gr.Sheet(28, 220, (u, v) =>
            {
                float an = u * Mathf.PI * 2, f = Mathf.Repeat(v * Turns - u, 1);
                return Around(an, v, Girth(v) + 0.0013f * Mathf.Sqrt(Mathf.Max(0, Mathf.Sin(f * Mathf.PI))));
            }, (u, v) => new Vector3(0, Mathf.Lerp(Top, End, v), 0), (u, v, p) => new Vector2(u * 0.09f, p.y), new Color(1, 0, 0));
            gripMesh = gr.Done("Grip");
            var wi = new Shell();
            Vector3 Wire(float v) => Around(v * Turns * Mathf.PI * 2, Mathf.Lerp(0.01f, 0.99f, v), Girth(v) + 0.0007f);
            wi.Sheet(5, 420, (u, v) =>
            {
                var c = Wire(v); var o = new Vector3(c.x, 0, c.z).normalized; float an = u * Mathf.PI * 2;
                return c + (o * Mathf.Cos(an) + Vector3.up * Mathf.Sin(an)) * 0.0009f;
            }, (u, v) => Wire(v), (u, v, p) => new Vector2(u * 0.006f, v), new Color(1, 0, 0));
            // metal collars at both ends of the grip
            foreach (float y in new[] { -0.013f, -0.229f })
            {
                float cy = y;
                wi.Sheet(24, 8, (u, v) => { float an = u * Mathf.PI * 2, r = 0.0142f + 0.0028f * Mathf.Sqrt(Mathf.Max(0, Mathf.Sin(Mathf.Clamp01(v) * Mathf.PI))); return new Vector3(Mathf.Cos(an) * r * 1.18f, cy + (v - 0.5f) * 0.009f, Mathf.Sin(an) * r * 0.98f); },
                    (u, v) => new Vector3(0, cy, 0), (u, v, p) => new Vector2(u * 0.09f, p.y), new Color(0.9f, 0, 0));
            }
            wireMesh = wi.Done("Wire");

            // --- pommel: a wheel with a raised hub on both faces
            var po = new Shell();
            var hub = new Vector3(0, -0.258f, 0);
            var rim = new[] { (0f, 0.0165f), (0.009f, 0.016f), (0.0115f, 0.0118f), (0.0185f, 0.0112f), (0.0262f, 0.0068f), (0.0275f, 0f) };
            po.Sheet(40, 48, (u, v) =>
            {
                float an = u * Mathf.PI * 2, s = 1 - Mathf.Abs(v * 2 - 1); s *= rim.Length - 1; int i = Mathf.Min((int)s, rim.Length - 2); s = Mathf.SmoothStep(0, 1, s - i) * 0.4f + (s - i) * 0.6f;
                float r = Mathf.Lerp(rim[i].Item1, rim[i + 1].Item1, s), z = Mathf.Lerp(rim[i].Item2, rim[i + 1].Item2, s);
                return hub + new Vector3(Mathf.Cos(an) * r, Mathf.Sin(an) * r, v < 0.5f ? z : -z);
            }, (u, v) => hub, (u, v, p) => new Vector2(p.x, p.y), new Color(1, 0, 0));
            pommelMesh = po.Done("Pommel");
        }

        // A right hand in a leather glove closed round the grip, and the forearm (along z, from the wrist).
        // Here x is right, z away from the player.
        static void Hand()
        {
            Color glove = new Color(0.27f, 0.155f, 0.085f, 0), cloth = new Color(0.12f, 0.13f, 0.17f, 0);
            Color Leather(Vector3 p, Vector3 n, float open) { var c = glove * Mathf.Lerp(0.3f, 1.15f, open); c.a = 0; return c; }
            Color Cloth(Vector3 p, Vector3 n, float open) { var c = cloth * Mathf.Lerp(0.4f, 1.1f, open); c.a = 0; return c; }
            handMesh = Fist(false, Leather); handMesh.name = "Hand";
            triggerMesh = Fist(true, Leather); triggerMesh.name = "TriggerHand";

            var m = new CreatureMesh();
            Vector3 Z(float z, float x = 0, float y = 0) => new Vector3(x, y, z);
            m.Add(0, Z(-0.004f), Z(0.06f), 0.0235f, 0.027f, 0.015f);
            for (int i = 0; i < 3; i++) m.Add(0, Z(0.012f + i * 0.013f, 0, 0.002f), Z(0.013f + i * 0.013f), 0.0255f, 0.0255f, 0.004f); // creases at the wrist
            m.Skin(0.0032f, Leather);
            m.Add(0, Z(0.05f), Z(0.17f), 0.034f, 0.045f, 0.01f);                                                             // cuff
            m.Add(0, Z(0.052f), Z(0.054f), 0.0375f, 0.0375f, 0.004f);
            m.Skin(0.0055f, Leather);
            m.Add(0, Z(0.16f), Z(1.5f), 0.04f, 0.075f, 0.01f);
            for (int i = 0; i < 12; i++) { float r = 0.045f + i * 0.0018f; m.Add(0, Z(0.21f + i * 0.06f, 0.006f, 0.006f), Z(0.222f + i * 0.06f, -0.004f, 0.002f), r, r - 0.001f, 0.02f); } // folds of the sleeve
            m.Skin(0.0095f, Cloth);
            armMesh = m.Finish(new[] { Vector3.zero }); armMesh.name = "Arm";
        }

        static Mesh Fist(bool trigger, CreatureMesh.Paint leather)
        {
            var m = new CreatureMesh();
            var wrist = Wrist;
            float[] ys = { -0.036f, -0.058f, -0.080f, -0.101f }, rs = { 0.0112f, 0.0116f, 0.0112f, 0.0098f };
            for (int i = 0; i < 4; i++)
            {
                float y = ys[i], r = rs[i];
                Vector3 k = new Vector3(0.035f, y + 0.004f, 0.018f), a = new Vector3(0.014f, y, 0.0365f), b = new Vector3(-0.0215f, y - 0.002f, 0.024f), c = new Vector3(-0.0265f, y - 0.004f, 0.001f), d = new Vector3(-0.013f, y - 0.005f, -0.0205f);
                if (trigger && i == 0) { k = new Vector3(0.034f, -0.031f, 0.018f); a = new Vector3(0.026f, -0.019f, 0.046f); b = new Vector3(0.012f, -0.013f, 0.061f); c = new Vector3(0.001f, -0.012f, 0.06f); d = c; }
                m.Add(0, wrist, k, 0.017f, r + 0.0015f, 0.012f);
                m.Add(0, k, k, r + 0.003f, r + 0.003f, 0.006f);           // knuckle
                m.Add(0, k, a, r + 0.0012f, r, 0.004f); m.Add(0, a, b, r + 0.0005f, r, 0.003f); m.Add(0, b, c, r, r - 0.0008f, 0.003f); m.Add(0, c, d, r - 0.0008f, r - 0.0018f, 0.003f);
            }
            m.Add(0, wrist, new Vector3(0.024f, -0.07f, -0.03f), 0.022f, 0.02f, 0.015f);                                    // ball of the thumb
            m.Add(0, new Vector3(0.022f, -0.066f, -0.034f), new Vector3(-0.006f, -0.042f, -0.0325f), 0.0165f, 0.0122f, 0.01f);
            m.Add(0, new Vector3(-0.006f, -0.042f, -0.0325f), new Vector3(-0.03f, -0.03f, -0.012f), 0.0122f, 0.0098f, 0.004f);
            m.Skin(0.0032f, leather);
            return m.Finish(new[] { Vector3.zero });
        }

        // A line of angular runes, cut into the fuller.
        static Texture2D Runes()
        {
            const int W = 64, H = 1024, N = 10;
            // strokes on a 2 x 4 grid: x0 y0 x1 y1
            string[] glyphs = { "0004 0422 2200", "1014 1322 1202", "0004 2024 0321", "1014 0312 1223", "0004 0423 2302 0220", "1014 0112 1221 0314 1423", "0024 2004", "0004 0413 1322 0211", "1014 0220", "0003 0314 1423 2320" };
            var a = new float[W * H];
            for (int g = 0; g < N; g++)
                foreach (var s in glyphs[g].Split(' '))
                {
                    float y0 = (g + 0.16f) * H / N, step = 0.17f * H / N;
                    Vector2 P(int i) => new Vector2(W * (0.26f + 0.24f * (s[i] - '0')), y0 + (s[i + 1] - '0') * step);
                    Vector2 p = P(0), q = P(2), d = q - p;
                    for (int y = Mathf.Max(0, (int)Mathf.Min(p.y, q.y) - 6); y < Mathf.Min(H, Mathf.Max(p.y, q.y) + 6); y++)
                        for (int x = 0; x < W; x++)
                        {
                            var o = new Vector2(x, y) - p; float t = Mathf.Clamp01(Vector2.Dot(o, d) / d.sqrMagnitude);
                            // a pixel is about 0.25 mm across and 0.35 mm along
                            a[y * W + x] = Mathf.Max(a[y * W + x], Mathf.Clamp01(3.6f - (o - d * t).magnitude));
                        }
                }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 8 };
            var px = new Color32[W * H];
            for (int i = 0; i < px.Length; i++) { byte b = (byte)(a[i] * 255); px[i] = new Color32(b, b, b, 255); }
            tex.SetPixels32(px); tex.Apply(true, true);
            return tex;
        }
    }
}
