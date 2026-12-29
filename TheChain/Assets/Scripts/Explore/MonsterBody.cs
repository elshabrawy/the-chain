using System.Collections.Generic;
using UnityEngine;

namespace TheChain
{
    // What a monster looks like and how it moves. ExploreLevel.Monsters decides what it does.
    // The body is one sculpted skin over a skeleton; all movement is worked out from how fast it walks.
    public class MonsterBody : MonoBehaviour
    {
        public enum Kind { Guardian, Shade, HornedKing, Drowned, Eel, TideKing }

        public bool running, stunned, dying, lunging;
        public float speed;          // how fast it is walking now
        public Transform target;     // what its head turns to

        // Skeleton, in the rest pose. All bones rest unrotated, so a pose is just a few angles.
        const int Root = 0, Hips = 1, Spine = 2, Chest = 3, Neck = 4, Head = 5, Jaw = 6,
            ArmL = 7, ElbowL = 8, HandL = 9, ArmR = 10, ElbowR = 11, HandR = 12,
            LegL = 13, KneeL = 14, FootL = 15, LegR = 16, KneeR = 17, FootR = 18, Bones = 19;
        static readonly int[] Parent = { -1, 0, 1, 2, 3, 4, 5, 3, 7, 8, 3, 10, 11, 1, 13, 14, 1, 16, 17 };
        static readonly Vector3[] Rest =
        {
            Vector3.zero, new Vector3(0, 1.05f, -0.05f), new Vector3(0, 1.22f, -0.06f), new Vector3(0, 1.42f, -0.05f),
            new Vector3(0, 1.72f, 0.05f), new Vector3(0, 1.87f, 0.17f), new Vector3(0, 1.88f, 0.21f),
            new Vector3(-0.27f, 1.66f, 0), new Vector3(-0.5f, 1.3f, -0.05f), new Vector3(-0.66f, 0.95f, 0.05f),
            new Vector3(0.27f, 1.66f, 0), new Vector3(0.5f, 1.3f, -0.05f), new Vector3(0.66f, 0.95f, 0.05f),
            new Vector3(-0.14f, 1.0f, -0.03f), new Vector3(-0.19f, 0.58f, 0.13f), new Vector3(-0.2f, 0.17f, -0.1f),
            new Vector3(0.14f, 1.0f, -0.03f), new Vector3(0.19f, 0.58f, 0.13f), new Vector3(0.2f, 0.17f, -0.1f),
        };

        class Look3 { public Mesh mesh; public Material mat; public Color eye; }
        static readonly Dictionary<Kind, Look3> made = new Dictionary<Kind, Look3>();

        readonly Transform[] bone = new Transform[Bones];
        Transform model;
        SkinnedMeshRenderer skin;
        MaterialPropertyBlock block;
        Light eyeLight;
        readonly List<Renderer> eyes = new List<Renderer>();
        float walk, flash, gone, run, dazed, seed, lunge, stride;

        // Sculpting takes a moment: done once per kind, while the screen is dark on the way to its floor.
        public static void Prepare(Kind kind) { if (!made.TryGetValue(kind, out var l) || l.mesh == null) made[kind] = Sculpt(kind); }

        public static MonsterBody Create(Transform parent, Vector3 pos, Kind kind, float size)
        {
            Prepare(kind);
            var go = new GameObject("Monster");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var m = go.AddComponent<MonsterBody>();
            m.Assemble(made[kind]);
            m.model.localScale = Vector3.one * size;
            m.seed = Random.value * 50;
            // Only for taps: a trigger never blocks the explorer.
            var c = go.AddComponent<CapsuleCollider>();
            c.isTrigger = true; c.center = new Vector3(0, 1.1f, 0); c.height = 2.3f; c.radius = 0.6f;
            return m;
        }

        void Assemble(Look3 look)
        {
            model = new GameObject("Model").transform;
            model.SetParent(transform, false);
            for (int i = 0; i < Bones; i++)
            {
                bone[i] = new GameObject("Bone" + i).transform;
                bone[i].SetParent(i == 0 ? model : bone[Parent[i]], false);
                bone[i].localPosition = i == 0 ? Rest[0] : Rest[i] - Rest[Parent[i]];
            }
            skin = new GameObject("Skin").AddComponent<SkinnedMeshRenderer>();
            skin.transform.SetParent(model, false);
            skin.sharedMesh = look.mesh; skin.sharedMaterial = look.mat;
            skin.bones = bone; skin.rootBone = bone[Root];
            skin.localBounds = new Bounds(new Vector3(0, 1.1f, 0), new Vector3(4, 4, 4));
            block = new MaterialPropertyBlock();

            var glow = Build.Glow(look.eye, 1.7f); var dark = Build.Mat(new Color(0.01f, 0.005f, 0.005f), 0.9f);
            foreach (var s in new[] { -1, 1 })
            {
                var e = Build.Prim(PrimitiveType.Sphere, bone[Head], new Vector3(s * 0.047f, 1.924f, 0.335f) - Rest[Head], Vector3.one * 0.025f, glow, name: "Eye");
                e.GetComponent<Collider>().enabled = false; Destroy(e.GetComponent<Collider>());
                eyes.Add(e.GetComponent<Renderer>());
                var pupil = Build.Prim(PrimitiveType.Sphere, e.transform, new Vector3(-s * 0.05f, -0.02f, 0.36f), new Vector3(0.22f, 0.62f, 0.34f), dark, name: "Pupil");
                pupil.GetComponent<Collider>().enabled = false; Destroy(pupil.GetComponent<Collider>());
                eyes.Add(pupil.GetComponent<Renderer>());
            }
            eyeLight = new GameObject("EyeLight").AddComponent<Light>();
            eyeLight.transform.SetParent(bone[Head], false);
            eyeLight.transform.localPosition = new Vector3(0, 0.1f, 0.75f);
            eyeLight.type = LightType.Point; eyeLight.range = 3.2f; eyeLight.intensity = 0.7f; eyeLight.color = Color.Lerp(look.eye, Color.white, 0.35f);
        }

        // ---------------- Sculpting ----------------

        static float Noise3(Vector3 p) => (Mathf.PerlinNoise(p.x + 31.7f, p.y + 11.3f) + Mathf.PerlinNoise(p.y + 7.1f, p.z + 43.9f) + Mathf.PerlinNoise(p.z + 23.3f, p.x + 3.7f)) / 3f;

        static Look3 Sculpt(Kind kind)
        {
            bool king = kind == Kind.HornedKing || kind == Kind.TideKing, sea = kind >= Kind.Drowned;
            // how heavy it is, skin colours (main, blotches), glow in the skin, eyes
            float bulk; Color a, b, glow = Color.black, eye; var relief = CreatureMesh.Relief.Skin; float gloss = 0.5f, tiling = 3, depth = 0.006f;
            switch (kind)
            {
                case Kind.Guardian: bulk = 1.22f; a = new Color(0.4f, 0.36f, 0.31f); b = new Color(0.22f, 0.2f, 0.19f); glow = new Color(2.2f, 0.7f, 0.12f); eye = new Color(1f, 0.5f, 0.1f); relief = CreatureMesh.Relief.Rock; gloss = 0.2f; tiling = 2.2f; depth = 0.022f; break;
                case Kind.Shade: bulk = 0.84f; a = new Color(0.36f, 0.32f, 0.36f); b = new Color(0.15f, 0.1f, 0.19f); eye = new Color(0.8f, 0.4f, 1f); gloss = 0.46f; break;
                case Kind.HornedKing: bulk = 1.2f; a = new Color(0.34f, 0.12f, 0.09f); b = new Color(0.1f, 0.04f, 0.04f); glow = new Color(1.4f, 0.16f, 0.04f); eye = new Color(1f, 0.25f, 0.05f); gloss = 0.45f; break;
                case Kind.Drowned: bulk = 1.05f; a = new Color(0.42f, 0.5f, 0.43f); b = new Color(0.16f, 0.24f, 0.2f); eye = new Color(0.7f, 1f, 0.85f); gloss = 0.6f; break;
                case Kind.Eel: bulk = 0.92f; a = new Color(0.14f, 0.22f, 0.3f); b = new Color(0.05f, 0.08f, 0.13f); glow = new Color(0.1f, 0.8f, 1.4f); eye = new Color(0.4f, 0.85f, 1f); relief = CreatureMesh.Relief.Scales; gloss = 0.62f; tiling = 3.4f; break;
                default: bulk = 1.25f; a = new Color(0.16f, 0.3f, 0.27f); b = new Color(0.05f, 0.11f, 0.12f); glow = new Color(0.9f, 0.7f, 0.1f); eye = new Color(1f, 0.85f, 0.3f); relief = CreatureMesh.Relief.Scales; gloss = 0.6f; tiling = 2.8f; break;
            }
            var flesh = new Color(0.3f, 0.05f, 0.04f);
            Color Paint(Vector3 p, Vector3 n, float open)
            {
                var c = Color.Lerp(a, b, Mathf.SmoothStep(0, 1, Noise3(p * 6) * 2.4f - 0.7f));
                c = Color.Lerp(c, a * 1.35f, 0.35f * Mathf.Clamp01(n.z) * Mathf.Clamp01(1 - Mathf.Abs(p.x) * 5) * (p.y > 1 && p.y < 1.6f ? 1 : 0)); // paler belly
                float mouth = Mathf.Clamp01(1.3f - (p - new Vector3(0, 1.83f, 0.36f)).magnitude / 0.065f);
                float hands = Mathf.Abs(p.x) > 0.62f ? Mathf.Clamp01((0.86f - p.y) * 5) : 0;
                c = Color.Lerp(c, flesh, Mathf.Max(mouth, kind == Kind.Guardian ? 0 : hands * 0.7f));
                float sockets = Mathf.Min((p - new Vector3(0.047f, 1.924f, 0.35f)).magnitude, (p - new Vector3(-0.047f, 1.924f, 0.35f)).magnitude);
                c *= Mathf.Lerp(0.25f, 1, Mathf.Clamp01((sockets - 0.02f) / 0.035f));
                c *= Mathf.Lerp(0.28f, 1.1f, open);
                // glowing cracks and veins
                float vein = 1 - Mathf.Abs(Noise3(p * 7.5f + Vector3.one * 5) * 2 - 1) * 15;
                c.a = glow == Color.black ? 0 : Mathf.Clamp01(vein) * Mathf.Clamp01(Noise3(p * 2.5f) * 3 - 1.1f);
                return c;
            }

            var m = new CreatureMesh();
            float B = bulk;
            Vector3 V(float s, float x, float y, float z) => new Vector3(s * x, y, z);

            // --- torso: gaunt waist, great ribcage, hunched back
            m.Add(Hips, V(1, -0.09f, 1.0f, -0.05f), V(1, 0.09f, 1.0f, -0.05f), 0.115f * B, 0.115f * B);
            m.Add(Spine, V(1, 0, 1.08f, -0.05f), V(1, 0, 1.28f, -0.06f), 0.105f * B, 0.12f * B, 0.08f);
            m.Add(Chest, V(1, 0, 1.36f, -0.05f), V(1, 0, 1.56f, -0.05f), 0.175f * B, 0.195f * B, 0.09f);
            m.Add(Chest, V(1, 0, 1.55f, -0.15f), V(1, 0, 1.7f, -0.06f), 0.16f * B, 0.11f * B, 0.08f);
            m.Add(Neck, V(1, 0, 1.66f, 0), V(1, 0, 1.86f, 0.15f), 0.085f * Mathf.Sqrt(B), 0.07f * Mathf.Sqrt(B), 0.07f);
            for (int i = 0; i < 9; i++) // knobs of the backbone
            {
                float t = i / 8f; int bo = t < 0.6f ? Chest : t < 0.85f ? Spine : Hips;
                var p = new Vector3(0, Mathf.Lerp(1.74f, 1.04f, t), -0.07f - Mathf.Sin(Mathf.Clamp01(t * 1.5f + 0.12f) * Mathf.PI) * 0.21f * B - 0.05f * t);
                if (t > 0.55f) p.z = Mathf.Lerp(-0.2f, -0.16f, t) * B;
                m.Add(bo, p, p + new Vector3(0, -0.02f, -0.015f), 0.027f, 0.02f, 0.03f);
            }
            foreach (float s in new[] { -1f, 1f })
            {
                int arm = s < 0 ? ArmL : ArmR, el = arm + 1, leg = s < 0 ? LegL : LegR, kn = leg + 1, ft = leg + 2;
                // shoulders, chest muscle, ribs, belly muscle
                m.Add(Chest, V(s, 0.05f, 1.74f, 0.02f), V(s, 0.24f, 1.69f, -0.01f), 0.055f * B, 0.075f * B, 0.06f);
                m.Add(Chest, V(s, 0.03f, 1.655f, 0.12f), V(s, 0.22f, 1.7f, 0.05f), 0.018f, 0.02f, 0.03f);            // collar bone
                m.Add(Chest, V(s, 0.07f * B, 1.53f, 0.1f * B), V(s, 0.19f * B, 1.6f, 0.06f), 0.07f * B, 0.05f * B, 0.04f);
                for (int i = 0; i < 6; i++)
                {
                    float y = 1.49f - i * 0.052f, w = (0.185f - i * 0.009f) * B;
                    Vector3 r0 = V(s, 0.03f + i * 0.008f, y - 0.02f - i * 0.006f, w - 0.045f), r1 = V(s, w * 0.72f, y - 0.012f, w * 0.72f - 0.05f), r2 = V(s, w, y + 0.03f, -0.07f);
                    m.Add(Chest, r0, r1, 0.013f, 0.015f, 0.018f); m.Add(Chest, r1, r2, 0.015f, 0.013f, 0.018f);
                }
                for (int i = 0; i < 3; i++) m.Add(Spine, V(s, 0.035f, 1.25f - i * 0.075f, 0.055f * B), V(s, 0.045f, 1.22f - i * 0.075f, 0.052f * B), 0.03f * B, 0.03f * B, 0.02f);
                m.Add(Hips, V(s, 0.12f, 1.09f, 0.02f), V(s, 0.09f, 1.0f, 0.05f), 0.03f, 0.025f, 0.04f);                  // hip bone
                // arm: shoulder, biceps and triceps, elbow, forearm with a tendon
                Vector3 sh = V(s, 0.27f, 1.66f, 0), e = V(s, 0.5f, 1.3f, -0.05f), wr = V(s, 0.66f, 0.95f, 0.05f);
                m.Add(arm, sh, Vector3.Lerp(sh, e, 0.22f), 0.092f * B, 0.075f * B, 0.05f);
                m.Add(arm, sh, e, 0.06f * B, 0.042f * B, 0.05f);
                m.Add(arm, Vector3.Lerp(sh, e, 0.35f) + V(s, 0, 0, 0.025f), Vector3.Lerp(sh, e, 0.7f) + V(s, 0, 0, 0.02f), 0.05f * B, 0.036f * B, 0.03f);
                m.Add(arm, Vector3.Lerp(sh, e, 0.35f) + V(s, 0, 0, -0.035f), Vector3.Lerp(sh, e, 0.75f) + V(s, 0, 0, -0.03f), 0.045f * B, 0.03f * B, 0.03f);
                m.Add(el, e + V(s, 0, 0, -0.02f), e + V(s, 0.005f, -0.03f, -0.02f), 0.044f * B, 0.036f * B, 0.03f);
                m.Add(el, e, wr, 0.048f * B, 0.03f * Mathf.Sqrt(B), 0.04f);
                m.Add(el, Vector3.Lerp(e, wr, 0.12f) + V(s, 0.02f, 0, 0.01f), Vector3.Lerp(e, wr, 0.5f) + V(s, 0.012f, 0, 0.01f), 0.046f * B, 0.028f * B, 0.03f);
                // leg: buttock, thigh, kneecap, calf, long heel like a beast's
                Vector3 hp = V(s, 0.14f, 1.0f, -0.03f), k = V(s, 0.19f, 0.58f, 0.13f), an = V(s, 0.2f, 0.17f, -0.1f), toe = V(s, 0.21f, 0.045f, 0.06f);
                m.Add(leg, hp + V(s, 0, -0.02f, -0.05f), Vector3.Lerp(hp, k, 0.3f), 0.1f * B, 0.09f * B, 0.05f);
                m.Add(leg, hp, k, 0.095f * B, 0.055f * B, 0.05f);
                m.Add(leg, Vector3.Lerp(hp, k, 0.3f) + V(s, 0.02f, 0, 0.03f), Vector3.Lerp(hp, k, 0.8f) + V(s, 0.01f, 0, 0.02f), 0.06f * B, 0.04f * B, 0.03f);
                m.Add(kn, k + V(s, 0, 0.01f, 0.02f), k + V(s, 0, -0.03f, 0.015f), 0.05f * B, 0.042f * B, 0.025f);
                m.Add(kn, k, an, 0.052f * B, 0.03f * B, 0.04f);
                m.Add(kn, Vector3.Lerp(k, an, 0.15f) + V(s, 0, 0, -0.035f), Vector3.Lerp(k, an, 0.55f) + V(s, 0, 0, -0.02f), 0.052f * B, 0.03f * B, 0.04f);
                m.Add(ft, an, toe, 0.036f * B, 0.04f * B, 0.03f);
                for (int i = -1; i <= 1; i++) m.Add(ft, toe, V(s, 0.21f + i * 0.055f, 0.028f, 0.17f - Mathf.Abs(i) * 0.02f), 0.034f, 0.021f, 0.025f);
            }
            if (kind == Kind.Drowned) // swollen, with growths
            {
                m.Add(Spine, V(1, 0.02f, 1.12f, 0.03f), V(1, 0, 1.2f, 0.04f), 0.13f, 0.12f, 0.06f);
                var rnd = new System.Random(4);
                for (int i = 0; i < 16; i++) { float an = (float)rnd.NextDouble() * 6.28f, y = 1.2f + (float)rnd.NextDouble() * 0.5f; var p = new Vector3(Mathf.Sin(an) * 0.21f, y, Mathf.Cos(an) * 0.19f - 0.05f); m.Add(y > 1.33f ? Chest : Spine, p, p, 0.018f + (float)rnd.NextDouble() * 0.025f, 0.02f, 0.015f); }
            }
            if (kind == Kind.Eel || kind == Kind.TideKing) // a tail
                m.Add(Hips, V(1, 0, 1.0f, -0.12f), V(1, 0, 0.72f, -0.42f), 0.085f * B, 0.05f * B, 0.06f);
            if (kind == Kind.Eel || kind == Kind.TideKing)
                m.Add(Hips, V(1, 0, 0.72f, -0.42f), V(1, 0, 0.5f, -0.85f), 0.05f * B, 0.012f, 0.05f);
            m.Skin(0.021f, Paint);

            // --- head: a starved skull with an open mouth, sculpted finer
            float H = king ? 1.08f : 1;
            m.Add(Head, V(1, 0, 1.965f, 0.15f), V(1, 0, 1.955f, 0.245f), 0.112f * H, 0.1f * H, 0.03f);
            m.Add(Head, V(1, 0, 1.85f, 0.15f), V(1, 0, 1.89f, 0.2f), 0.066f, 0.07f, 0.05f);
            m.Add(Head, V(1, 0, 1.895f, 0.27f), V(1, 0, 1.873f, 0.352f), 0.066f, 0.04f, 0.035f);            // upper jaw
            m.Add(Head, V(1, 0, 1.945f, 0.33f), V(1, 0, 1.905f, 0.375f), 0.018f, 0.02f, 0.02f);              // bridge of the nose
            foreach (float s in new[] { -1f, 1f })
            {
                m.Add(Head, V(s, 0.018f, 1.953f, 0.348f), V(s, 0.088f, 1.972f, 0.305f), 0.022f * H, 0.025f * H, 0.02f);   // angry brow
                m.Add(Head, V(s, 0.095f, 1.905f, 0.27f), V(s, 0.045f, 1.88f, 0.348f), 0.024f, 0.022f, 0.02f);              // cheekbone
                m.Add(Head, V(s, 0.105f, 1.93f, 0.18f), V(s, 0.125f, 1.975f, 0.12f), 0.018f, 0.006f, 0.015f);              // torn ear
                m.Add(Jaw, V(s, 0.078f, 1.87f, 0.215f), V(s, 0.066f, 1.795f, 0.25f), 0.024f, 0.024f, 0.02f);
                m.Add(Jaw, V(s, 0.066f, 1.795f, 0.25f), V(s, 0.022f, 1.765f, 0.35f), 0.024f, 0.022f, 0.02f);
                m.Cut(V(s, 0.047f, 1.924f, 0.35f), V(s, 0.05f, 1.924f, 0.38f), 0.027f, 0.03f);
                m.Cut(V(s, 0.011f, 1.893f, 0.4f), V(s, 0.013f, 1.905f, 0.385f), 0.009f, 0.009f, 0.006f);
                m.Cut(V(s, 0.1f, 1.875f, 0.3f), V(s, 0.085f, 1.84f, 0.34f), 0.016f, 0.02f, 0.02f);                         // hollow cheek
            }
            m.Skin(0.0095f, Paint);

            // --- hands: long bony fingers, half closed
            var tips = new List<(int bone, Vector3 at, Vector3 dir)>();
            foreach (float s in new[] { -1f, 1f })
            {
                int hand = s < 0 ? HandL : HandR;
                Vector3 wr = V(s, 0.66f, 0.95f, 0.05f), palm = V(s, 0.7f, 0.85f, 0.08f);
                m.Add(hand, wr + V(s, -0.012f, 0.03f, 0), wr, 0.03f * Mathf.Sqrt(B), 0.03f, 0.02f);
                for (int i = 0; i < 4; i++)
                {
                    float z = 0.02f + i * 0.038f, len = i == 0 || i == 3 ? 0.88f : 1.05f;
                    Vector3 p0 = V(s, 0.7f, 0.855f, z), p1 = p0 + V(s, 0.045f, -0.085f, (i - 1.2f) * 0.014f) * len, p2 = p1 + V(s, 0.0f, -0.075f, 0.012f) * len, p3 = p2 + V(s, -0.035f, -0.05f, 0.014f) * len;
                    m.Add(hand, wr, p0, 0.024f, 0.021f, 0.022f);
                    m.Add(hand, p0, p1, 0.02f, 0.014f, 0.012f); m.Add(hand, p1, p2, 0.0165f, 0.012f, 0.008f); m.Add(hand, p2, p3, 0.014f, 0.01f, 0.008f);
                    tips.Add((hand, p3, (p3 - p2).normalized));
                }
                Vector3 t0 = V(s, 0.67f, 0.89f, 0.1f), t1 = t0 + V(s, -0.01f, -0.055f, 0.055f), t2 = t1 + V(s, -0.02f, -0.055f, 0.02f);
                m.Add(hand, wr, t0, 0.024f, 0.021f, 0.02f); m.Add(hand, t0, t1, 0.019f, 0.014f, 0.01f); m.Add(hand, t1, t2, 0.015f, 0.01f, 0.008f);
                tips.Add((hand, t2, (t2 - t1).normalized));
            }
            m.Skin(0.0095f, Paint);

            // --- claws, teeth, horns and what hangs from it
            Color bone0 = new Color(0.2f, 0.16f, 0.12f, 0), bone1 = new Color(0.62f, 0.55f, 0.42f, 0), tooth0 = new Color(0.4f, 0.28f, 0.16f, 0), tooth1 = new Color(0.8f, 0.74f, 0.58f, 0);
            foreach (var t in tips) m.Sweep(t.bone, new[] { t.at - t.dir * 0.01f, t.at + t.dir * 0.045f, t.at + t.dir * 0.08f + new Vector3(0, -0.012f, -0.01f) }, 0.0115f, 0.001f, bone1 * 0.8f, bone0, steps: 5);
            foreach (float s in new[] { -1f, 1f })
                for (int i = -1; i <= 1; i++) { var p = V(s, 0.21f + i * 0.055f, 0.03f, 0.18f - Mathf.Abs(i) * 0.02f); m.Sweep(s < 0 ? FootL : FootR, new[] { p, p + new Vector3(0, 0.008f, 0.04f), p + new Vector3(0, -0.024f, 0.08f) }, 0.016f, 0.001f, bone1 * 0.8f, bone0, steps: 5); }
            var trnd = new System.Random(8);
            for (int i = 0; i < 11; i++)
            {
                float t = i / 10f * 2 - 1, x = t * 0.05f, z = 0.384f - t * t * 0.065f, l = (Mathf.Abs(Mathf.Abs(t) - 0.4f) < 0.11f ? 0.05f : 0.026f) * (0.8f + 0.4f * (float)trnd.NextDouble());
                m.Sweep(Head, new[] { new Vector3(x, 1.852f, z), new Vector3(x * 1.02f, 1.852f - l * 0.6f, z + 0.004f), new Vector3(x, 1.852f - l, z - 0.004f) }, 0.0072f, 0.0008f, tooth0, tooth1, steps: 4);
                x = t * 0.043f; z = 0.368f - t * t * 0.07f; l = (Mathf.Abs(Mathf.Abs(t) - 0.6f) < 0.11f ? 0.042f : 0.022f) * (0.8f + 0.4f * (float)trnd.NextDouble());
                m.Sweep(Jaw, new[] { new Vector3(x, 1.777f, z), new Vector3(x, 1.777f + l * 0.6f, z + 0.004f), new Vector3(x, 1.777f + l, z - 0.002f) }, 0.0068f, 0.0008f, tooth0, tooth1, steps: 4);
            }
            Color hc0 = new Color(0.1f, 0.08f, 0.07f, 0), hc1 = new Color(0.5f, 0.42f, 0.3f, 0);
            foreach (float s in new[] { -1f, 1f })
            {
                if (kind == Kind.HornedKing)
                    m.Sweep(Head, new[] { V(s, 0.06f, 2.03f, 0.2f), V(s, 0.19f, 2.11f, 0.13f), V(s, 0.3f, 2.08f, 0.02f), V(s, 0.35f, 2.16f, -0.02f), V(s, 0.33f, 2.3f, 0.06f) }, 0.044f, 0.003f, hc0, hc1, 1, 9, 36);
                if (kind == Kind.HornedKing || kind == Kind.Guardian)
                    for (int i = 0; i < 3; i++) m.Sweep(Chest, new[] { V(s, 0.12f + i * 0.075f, 1.76f - i * 0.02f, -0.06f), V(s, 0.14f + i * 0.09f, 1.86f - i * 0.02f, -0.1f), V(s, 0.15f + i * 0.1f, 1.92f - i * 0.03f, -0.17f) }, 0.026f, 0.002f, hc0, hc1, 1, 0, 7);
                if (kind == Kind.TideKing)
                    for (int i = 0; i < 4; i++) // a crown of coral
                        m.Sweep(Head, new[] { V(s, 0.02f + i * 0.03f, 2.05f - i * 0.012f, 0.25f - i * 0.05f), V(s, 0.03f + i * 0.045f, 2.15f - i * 0.01f, 0.25f - i * 0.06f), V(s, 0.02f + i * 0.07f, 2.27f - i * 0.03f, 0.23f - i * 0.07f) }, 0.019f, 0.004f, new Color(0.45f, 0.13f, 0.1f, 0), new Color(0.9f, 0.5f, 0.35f, 0), 1, 5, 14);
            }
            if (kind == Kind.Eel || kind == Kind.TideKing) // spines and webbed fin along the back
                for (int i = 0; i < 9; i++)
                {
                    float t = i / 8f; int bo = t < 0.55f ? Chest : t < 0.8f ? Spine : Hips; float y = Mathf.Lerp(1.76f, 1.04f, t), z = -0.13f * B - Mathf.Sin(Mathf.Clamp01(1.25f - t) * 2.6f) * 0.09f, l = 0.1f + 0.14f * Mathf.Sin((t * 0.8f + 0.15f) * Mathf.PI);
                    m.Sweep(bo, new[] { new Vector3(0, y, z), new Vector3(0, y + l * 0.35f, z - l * 0.7f), new Vector3(0, y + l * 0.4f, z - l * 1.3f) }, 0.05f, 0.004f, b, new Color(glow.r * 0.35f, glow.g * 0.35f, glow.b * 0.35f, 0.5f), 0.14f, 0, 7);
                }
            // weed on the drowned, rags on the shade and the kings
            if (kind != Kind.Guardian && kind != Kind.Eel)
            {
                var rnd = new System.Random(21);
                Color c0 = sea ? new Color(0.07f, 0.13f, 0.05f, 0) : new Color(0.1f, 0.085f, 0.09f, 0), c1 = c0 * 0.55f;
                int n = kind == Kind.Shade ? 24 : 16;
                for (int i = 0; i < n; i++) // around the hips
                {
                    float an = i * 6.283f / n, l = 0.3f + 0.3f * (float)rnd.NextDouble(), x = Mathf.Sin(an), z = Mathf.Cos(an);
                    m.Sweep(Hips, new[] { new Vector3(x * 0.17f * B, 1.08f, z * 0.15f * B - 0.04f), new Vector3(x * 0.23f * B, 1.08f - l * 0.45f, z * 0.21f * B - 0.04f), new Vector3(x * 0.24f * B + 0.03f * (float)rnd.NextDouble(), 1.08f - l, z * 0.22f * B - 0.05f) }, sea ? 0.022f : 0.04f, 0.008f, c0, c1, 0.12f, 0, 7);
                }
                for (int i = 0; i < 12; i++) // from the shoulders
                {
                    float s = i % 2 == 0 ? -1 : 1, t = i / 11f, l = 0.2f + 0.3f * (float)rnd.NextDouble();
                    var p = V(s, 0.06f + t * 0.2f, 1.77f - t * 0.05f, -0.08f * B);
                    m.Sweep(Chest, new[] { p + new Vector3(0, -0.01f, 0.1f), p + new Vector3(0, 0, 0.02f), p + new Vector3(0, -0.11f, -0.05f), p + new Vector3(0.02f, -l, -0.06f) }, sea ? 0.02f : 0.036f, 0.006f, c0, c1, 0.14f, 0, 9);
                }
            }

            var shader = Resources.Load<Shader>("Creature");
            Material mat;
            if (shader != null && shader.isSupported)
            {
                mat = new Material(shader);
                mat.SetTexture("_Detail", CreatureMesh.MakeRelief(relief));
                mat.SetFloat("_Tiling", tiling); mat.SetFloat("_Bump", depth); mat.SetFloat("_Gloss", gloss);
                mat.SetColor("_GlowColor", glow);
            }
            else mat = Build.Mat(a, gloss);
            return new Look3 { mesh = m.Finish(Rest), mat = mat, eye = eye };
        }

        // ---------------- Movement ----------------

        public void Hurt() { flash = 1; dazed = 1; }

        void Pose(int b, float x, float y = 0, float z = 0) => bone[b].localRotation = Quaternion.Euler(x, y, z);

        // Runs after the level has moved the monster, so head and feet match where it is now.
        void LateUpdate()
        {
            float dt = Time.deltaTime, now = Time.time + seed;
            flash = Mathf.MoveTowards(flash, 0, dt * 5);
            run = Mathf.MoveTowards(run, running && speed > 0.01f || lunging ? 1 : 0, dt * 3.5f);
            dazed = Mathf.MoveTowards(dazed, stunned ? 1 : 0, dt * 4);
            stride = Mathf.MoveTowards(stride, speed > 0.05f ? 1 : 0, dt * 5);
            lunge = Mathf.MoveTowards(lunge, lunging ? 1 : 0, dt * 5);
            // Two steps cover about 1.7 m, so the feet do not slide.
            walk += dt * speed / (1.7f * model.localScale.x) * Mathf.PI * 2;

            float s = Mathf.Sin(walk), c = Mathf.Cos(walk), breath = Mathf.Sin(now * (1.7f + run * 3));
            float twitch = Mathf.Pow(Mathf.PerlinNoise(now * 2.1f, seed), 6) * 60 * (1 - run); // a sudden jerk of the head now and then
            float fall = dying ? Mathf.Clamp01(gone / 0.9f) : 0, fallS = fall * fall;

            // Hips: sink into the stride, sway over the standing leg
            float crouch = Mathf.Lerp(0.05f, 0.11f, run) + Mathf.Abs(c) * 0.035f * stride + dazed * 0.05f;
            bone[Hips].localPosition = Rest[Hips] + new Vector3(s * 0.025f * stride, -crouch - fallS * 0.72f, fallS * 0.1f);
            Pose(Hips, 6 + run * 10 - dazed * 14 + fallS * 38, -s * 9 * stride, c * 3 * stride);
            Pose(Spine, 8 + run * 6 + breath * 1.2f - dazed * 12 + fallS * 22, s * 7 * stride, -c * 2 * stride);
            Pose(Chest, 9 + run * 5 + breath * 1.8f - dazed * 8 - lunge * 10 + fallS * 18, s * 9 * stride, Mathf.Sin(now * 0.9f) * 2);

            // Head: held level and turned to the player
            float yaw = 0, pitch = 0;
            if (target != null && !dying)
            {
                var to = transform.InverseTransformPoint(target.position);
                yaw = Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -65, 65);
                pitch = Mathf.Clamp(-Mathf.Atan2(to.y - 1.75f * model.localScale.x, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -30, 30) * 0.6f;
            }
            float tilt = Mathf.Sin(now * 0.7f) * 7 + twitch;
            Pose(Neck, -12 - run * 9 + dazed * 22 + pitch * 0.4f + fallS * 25, yaw * 0.45f, tilt * 0.4f);
            Pose(Head, -11 - run * 9 + dazed * 16 + pitch * 0.6f + fallS * 25, yaw * 0.5f + dazed * Mathf.Sin(now * 14) * 8, tilt * 0.6f);
            Pose(Jaw, 5 + breath * 2.5f + run * (15 + Mathf.Sin(now * 9) * 4) + dazed * 20 + lunge * 16 + (dying ? 25 : 0));

            // Arms: hang and swing when it stalks, reach with claws when it runs
            Arm(ArmL, 1, s, breath); Arm(ArmR, -1, -s, breath);
            void Arm(int a, float side, float sw, float br)
            {
                float reach = Mathf.Max(run, lunge);
                float up = Mathf.Lerp(-14 + sw * 20 * stride, -66 + sw * 12 * stride - lunge * 14, reach) + dazed * 42 + fallS * 20;
                Pose(a, up, side * reach * -8, side * (Mathf.Lerp(20, 13, reach) - dazed * 32 + br));
                Pose(a + 1, Mathf.Lerp(-34 - Mathf.Max(0, -sw) * 16, -32 - sw * 12, reach) + lunge * 14 - fallS * 20, 0, side * Mathf.Lerp(4, 22, reach));
                Pose(a + 2, Mathf.Lerp(8, -34, reach) + Mathf.Sin(now * 6 + side) * 7 * reach, 0, side * 8);
            }

            // Legs: the thigh swings, the knee folds while the leg comes forward, the foot stays level
            Leg(LegL, s, c); Leg(LegR, -s, -c);
            void Leg(int l, float sw, float cs)
            {
                float swing = Mathf.Lerp(26, 38, run) * stride, lift = Mathf.Max(0, cs) * Mathf.Lerp(34, 60, run) * stride, bend = crouch * 170;
                float th = -sw * swing - lift * 0.25f - bend * 0.55f - fallS * 48, kn = lift + bend + fallS * 105;
                Pose(l, th - bone[Hips].localEulerAngles.x.Signed() * 0.8f, 0, l == LegL ? -2 : 2);
                Pose(l + 1, kn);
                Pose(l + 2, -(th + kn) * 0.85f + lift * 0.45f + fallS * 40);
            }

            if (dying)
            {
                gone += dt;
                foreach (var e in eyes) e.enabled = gone < 0.7f;
                eyeLight.intensity = Mathf.MoveTowards(eyeLight.intensity, 0, dt);
                if (gone > 2.6f) { Destroy(gameObject); return; }
            }
            block.SetFloat("_Flash", flash * 0.5f);
            block.SetFloat("_Dissolve", dying ? Mathf.Clamp01((gone - 0.9f) / 1.6f) : 0);
            skin.SetPropertyBlock(block);
        }
    }

    static class AngleExt { public static float Signed(this float a) => Mathf.DeltaAngle(0, a); }
}
