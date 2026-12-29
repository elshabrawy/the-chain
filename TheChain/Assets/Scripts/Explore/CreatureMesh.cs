using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // Sculpts a creature: soft rounded shapes that melt into each other (muscles, ribs, a skull) become one skin,
    // tied to the bones it was shaped around. Horns, claws, teeth and rags are swept tubes in the same style.
    public class CreatureMesh
    {
        struct Shape { public int bone; public Vector3 a, b; public float ra, rb, k; public bool cut; }
        readonly List<Shape> shapes = new List<Shape>();

        readonly List<Vector3> verts = new List<Vector3>(), norms = new List<Vector3>();
        readonly List<Color> cols = new List<Color>();
        readonly List<BoneWeight> weights = new List<BoneWeight>();
        readonly List<int> tris = new List<int>();

        // A rounded limb from a to b. k = how softly it melts into what is there already.
        public void Add(int bone, Vector3 a, Vector3 b, float ra, float rb, float k = 0.05f) => shapes.Add(new Shape { bone = bone, a = a, b = b, ra = ra, rb = rb, k = k });
        public void Cut(Vector3 a, Vector3 b, float ra, float rb, float k = 0.012f) => shapes.Add(new Shape { bone = -1, a = a, b = b, ra = ra, rb = rb, k = k, cut = true });

        static float Dist(in Shape s, Vector3 p)
        {
            var ab = s.b - s.a; var ap = p - s.a;
            float l = ab.sqrMagnitude, t = l < 1e-8f ? 0 : Mathf.Clamp01(Vector3.Dot(ap, ab) / l);
            return (ap - ab * t).magnitude - Mathf.Lerp(s.ra, s.rb, t);
        }

        // Colour of the skin at a point: position, normal, how open it is (0 = deep fold, 1 = free).
        public delegate Color Paint(Vector3 p, Vector3 n, float open);

        // Turns the shapes so far into skin (surface nets over a grid of this cell size) and starts afresh.
        public void Skin(float cell, Paint paint)
        {
            const float Far = 0.2f;
            Vector3 lo = Vector3.one * 99, hi = -lo;
            foreach (var s in shapes) if (!s.cut) { float r = Mathf.Max(s.ra, s.rb); lo = Vector3.Min(lo, Vector3.Min(s.a, s.b) - Vector3.one * r); hi = Vector3.Max(hi, Vector3.Max(s.a, s.b) + Vector3.one * r); }
            lo -= Vector3.one * cell * 3; hi += Vector3.one * cell * 3;
            int nx = Mathf.CeilToInt((hi.x - lo.x) / cell) + 1, ny = Mathf.CeilToInt((hi.y - lo.y) / cell) + 1, nz = Mathf.CeilToInt((hi.z - lo.z) / cell) + 1;
            var f = new float[nx * ny * nz];
            for (int i = 0; i < f.Length; i++) f[i] = Far;
            // every slice on its own, so all processor cores can help
            System.Threading.Tasks.Parallel.For(0, nz, z => { foreach (var s in shapes)
            {
                // only the cells near this shape can change
                float m = Mathf.Max(s.ra, s.rb) + s.k + cell * 3;
                Vector3 l = Vector3.Min(s.a, s.b) - Vector3.one * m - lo, u = Vector3.Max(s.a, s.b) + Vector3.one * m - lo;
                int x1 = Mathf.Min(nx - 1, (int)(u.x / cell)), y1 = Mathf.Min(ny - 1, (int)(u.y / cell)), z1 = Mathf.Min(nz - 1, (int)(u.z / cell));
                if (z >= Mathf.Max(0, (int)(l.z / cell)) && z <= z1)
                    for (int y = Mathf.Max(0, (int)(l.y / cell)); y <= y1; y++)
                        for (int x = Mathf.Max(0, (int)(l.x / cell)); x <= x1; x++)
                        {
                            int i = (z * ny + y) * nx + x;
                            float d = Dist(s, new Vector3(lo.x + x * cell, lo.y + y * cell, lo.z + z * cell)), o = f[i];
                            if (s.cut) { float h = Mathf.Max(s.k - Mathf.Abs(o + d), 0) / s.k; f[i] = Mathf.Max(o, -d) + h * h * s.k * 0.25f; }
                            else { float h = Mathf.Max(s.k - Mathf.Abs(o - d), 0) / s.k; f[i] = Mathf.Min(o, d) - h * h * s.k * 0.25f; }
                        }
            } });

            float At(Vector3 p)
            {
                p = (p - lo) / cell;
                int x = Mathf.Clamp((int)p.x, 0, nx - 2), y = Mathf.Clamp((int)p.y, 0, ny - 2), z = Mathf.Clamp((int)p.z, 0, nz - 2);
                float tx = Mathf.Clamp01(p.x - x), ty = Mathf.Clamp01(p.y - y), tz = Mathf.Clamp01(p.z - z);
                int i = (z * ny + y) * nx + x, j = i + nx * ny;
                return Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(f[i], f[i + 1], tx), Mathf.Lerp(f[i + nx], f[i + nx + 1], tx), ty),
                                  Mathf.Lerp(Mathf.Lerp(f[j], f[j + 1], tx), Mathf.Lerp(f[j + nx], f[j + nx + 1], tx), ty), tz);
            }

            var cellVert = new int[f.Length];
            var corner = new float[8];
            for (int z = 0; z < nz - 1; z++)
                for (int y = 0; y < ny - 1; y++)
                    for (int x = 0; x < nx - 1; x++)
                    {
                        int i = (z * ny + y) * nx + x, inside = 0;
                        for (int c = 0; c < 8; c++) { corner[c] = f[i + (c & 1) + ((c >> 1) & 1) * nx + (c >> 2) * nx * ny]; if (corner[c] < 0) inside++; }
                        cellVert[i] = -1;
                        if (inside == 0 || inside == 8) continue;
                        // the middle of where the surface crosses the edges of this cell
                        Vector3 sum = Vector3.zero; int n = 0;
                        for (int c = 0; c < 8; c++)
                            for (int ax = 0; ax < 3; ax++)
                            {
                                int e = c | (1 << ax);
                                if (e == c || (corner[c] < 0) == (corner[e] < 0)) continue;
                                var p = new Vector3(c & 1, (c >> 1) & 1, c >> 2);
                                p[ax] += corner[c] / (corner[c] - corner[e]);
                                sum += p; n++;
                            }
                        var v = lo + (new Vector3(x, y, z) + sum / n) * cell;
                        float q = cell * 0.8f;
                        var g = new Vector3(At(v + Vector3.right * q) - At(v - Vector3.right * q), At(v + Vector3.up * q) - At(v - Vector3.up * q), At(v + Vector3.forward * q) - At(v - Vector3.forward * q)).normalized;
                        cellVert[i] = verts.Count;
                        verts.Add(v); norms.Add(g);
                        float open = Mathf.Clamp01(0.6f * At(v + g * 0.035f) / 0.035f + 0.4f * At(v + g * 0.09f) / 0.09f);
                        cols.Add(paint(v, g, open));
                        weights.Add(Weigh(v));
                    }

            for (int z = 1; z < nz - 1; z++)
                for (int y = 1; y < ny - 1; y++)
                    for (int x = 1; x < nx - 1; x++)
                    {
                        int i = (z * ny + y) * nx + x;
                        bool a = f[i] < 0;
                        if (a != f[i + 1] < 0) Quad(cellVert[i], cellVert[i - nx], cellVert[i - nx - nx * ny], cellVert[i - nx * ny], a);
                        if (a != f[i + nx] < 0) Quad(cellVert[i], cellVert[i - nx * ny], cellVert[i - nx * ny - 1], cellVert[i - 1], a);
                        if (a != f[i + nx * ny] < 0) Quad(cellVert[i], cellVert[i - 1], cellVert[i - 1 - nx], cellVert[i - nx], a);
                    }
            shapes.Clear();
        }

        void Quad(int a, int b, int c, int d, bool flip)
        {
            if (a < 0 || b < 0 || c < 0 || d < 0) return;
            // wind it so the front is on the side the normals point to
            var n = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
            if (Vector3.Dot(n, norms[a] + norms[b] + norms[c] + norms[d]) < 0) { tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(a); tris.Add(d); tris.Add(c); }
            else { tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(a); tris.Add(c); tris.Add(d); }
        }

        // Skin follows the bones whose shapes are nearest, shared softly at the joints.
        BoneWeight Weigh(Vector3 p)
        {
            var best = new int[] { 0, 0, 0 }; var bd = new float[] { 9, 9, 9 };
            foreach (var s in shapes)
            {
                if (s.cut) continue;
                float d = Dist(s, p); int at = -1;
                for (int i = 0; i < 3; i++) if (bd[i] < 9 && best[i] == s.bone) at = i;
                if (at >= 0) { if (d >= bd[at]) continue; }
                else { at = 2; if (d >= bd[2]) continue; }
                best[at] = s.bone; bd[at] = d;
                for (int i = at; i > 0 && bd[i] < bd[i - 1]; i--) { (bd[i], bd[i - 1]) = (bd[i - 1], bd[i]); (best[i], best[i - 1]) = (best[i - 1], best[i]); }
            }
            float w1 = bd[1] < 9 ? Mathf.Exp((bd[0] - bd[1]) / 0.03f) : 0, w2 = bd[2] < 9 ? Mathf.Exp((bd[0] - bd[2]) / 0.03f) : 0, sum = 1 + w1 + w2;
            return new BoneWeight { boneIndex0 = best[0], boneIndex1 = best[1], boneIndex2 = best[2], weight0 = 1 / sum, weight1 = w1 / sum, weight2 = w2 / sum };
        }

        // A tapering tube through these points, fixed to one bone. flat < 1 makes a ribbon; rings adds ridges (horns).
        public void Sweep(int bone, Vector3[] path, float r0, float r1, Color c0, Color c1, float flat = 1, float rings = 0, int steps = 10)
        {
            const int Sides = 7;
            int first = verts.Count;
            Vector3 P(float t)
            {
                t *= path.Length - 1; int i = Mathf.Min((int)t, path.Length - 2); t -= i;
                Vector3 a = path[Mathf.Max(0, i - 1)], b = path[i], c = path[i + 1], d = path[Mathf.Min(path.Length - 1, i + 2)];
                return 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
            }
            var side = Vector3.zero;
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                var c = P(t); var dir = (P(Mathf.Min(1, t + 0.02f)) - P(Mathf.Max(0, t - 0.02f))).normalized;
                if (s == 0) side = Vector3.Cross(dir, Mathf.Abs(dir.x) > 0.7f ? Vector3.forward : Vector3.right).normalized;
                side = (side - dir * Vector3.Dot(side, dir)).normalized;
                var up = Vector3.Cross(dir, side);
                float r = Mathf.Lerp(r0, r1, t) * (1 + (rings > 0 ? 0.13f * Mathf.Sin(t * rings * 6.283f) : 0));
                for (int k = 0; k < Sides; k++)
                {
                    float a = k * 6.283f / Sides;
                    var o = side * Mathf.Cos(a) + up * Mathf.Sin(a) * flat;
                    verts.Add(c + o * r);
                    norms.Add((side * Mathf.Cos(a) * flat + up * Mathf.Sin(a)).normalized);
                    cols.Add(Color.Lerp(c0, c1, t));
                    weights.Add(new BoneWeight { boneIndex0 = bone, weight0 = 1 });
                }
            }
            for (int s = 0; s < steps; s++)
                for (int k = 0; k < Sides; k++)
                {
                    int a = first + s * Sides + k, b = first + s * Sides + (k + 1) % Sides;
                    Quad(a, b, b + Sides, a + Sides, false);
                }
        }

        public Mesh Finish(Vector3[] bones)
        {
            var m = new Mesh { name = "Creature", indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            m.SetVertices(verts); m.SetNormals(norms); m.SetColors(cols);
            m.SetUVs(0, verts); m.SetUVs(1, norms); // the rest pose, for the skin relief
            var tan = new Vector4[verts.Count];
            for (int i = 0; i < tan.Length; i++) { var t = Vector3.Cross(norms[i], Mathf.Abs(norms[i].y) > 0.8f ? Vector3.right : Vector3.up).normalized; tan[i] = new Vector4(t.x, t.y, t.z, 1); }
            m.tangents = tan;
            m.SetTriangles(tris, 0);
            m.boneWeights = weights.ToArray();
            var bind = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++) bind[i] = Matrix4x4.Translate(-bones[i]);
            m.bindposes = bind;
            m.RecalculateBounds();
            return m;
        }

        // ---------- Relief textures (tileable height) ----------

        public enum Relief { Skin, Rock, Scales }

        public static Texture2D MakeRelief(Relief kind)
        {
            const int N = 256;
            int cells = kind == Relief.Scales ? 15 : kind == Relief.Rock ? 6 : 20;
            var rnd = new System.Random(11);
            var pts = new Vector2[cells * cells];
            for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2((float)rnd.NextDouble(), (float)rnd.NextDouble());
            // periodic value noise
            const int G = 64;
            var g = new float[G * G];
            for (int i = 0; i < g.Length; i++) g[i] = (float)rnd.NextDouble();
            float Noise(float u, float v, int per)
            {
                u *= per; v *= per; int x = (int)u, y = (int)v; float a = u - x, b = v - y; a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b);
                float V(int i, int j) => g[(j % per) * G + i % per];
                return Mathf.Lerp(Mathf.Lerp(V(x, y), V(x + 1, y), a), Mathf.Lerp(V(x, y + 1), V(x + 1, y + 1), a), b);
            }
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = x / (float)N, v = y / (float)N;
                    float fbm = Noise(u, v, 8) * 0.5f + Noise(u, v, 16) * 0.3f + Noise(u, v, 32) * 0.2f;
                    float wu = u + (fbm - 0.5f) * 0.05f, wv = v + (Noise(v, u, 8) - 0.5f) * 0.05f;
                    // distance to the nearest and second nearest point
                    float cx = wu * cells, cy = wv * cells, d1 = 9, d2 = 9; int ix = Mathf.FloorToInt(cx), iy = Mathf.FloorToInt(cy);
                    for (int j = -1; j <= 1; j++)
                        for (int i = -1; i <= 1; i++)
                        {
                            var q = pts[((iy + j + cells) % cells) * cells + (ix + i + cells) % cells];
                            float ex = ix + i + q.x - cx, ey = iy + j + q.y - cy, d = Mathf.Sqrt(ex * ex + ey * ey);
                            if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
                        }
                    float line = Mathf.Clamp01((d2 - d1) * (kind == Relief.Rock ? 7 : 3.5f)), h;
                    if (kind == Relief.Rock) h = line * (0.45f + 0.55f * fbm);
                    else if (kind == Relief.Scales) h = line * (1 - d1 * 0.55f) * (0.8f + 0.3f * fbm);
                    else { float ridge = 1 - Mathf.Abs(Noise(u, v, 12) * 2 - 1); h = 0.5f * fbm + 0.14f * line + 0.36f * (1 - ridge * ridge); } // leathery creases and pores
                    byte b8 = (byte)(Mathf.Clamp01(h) * 255);
                    px[y * N + x] = new Color32(b8, b8, b8, 255);
                }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            t.SetPixels32(px); t.Apply(true, true);
            return t;
        }
    }
}
