using UnityEngine;

namespace TheChain
{
    // Helpers to build rooms from primitives (prototype art).
    public static class Build
    {
        static Shader shader;
        static Font font;

        public static readonly Color Gold = new Color(0.85f, 0.68f, 0.3f);
        public static readonly Color Stone = new Color(0.42f, 0.42f, 0.45f);
        public static readonly Color DarkStone = new Color(0.22f, 0.22f, 0.26f);
        public static readonly Color Wood = new Color(0.4f, 0.26f, 0.15f);
        public static readonly Color ShardColor = new Color(0.3f, 0.9f, 1f);

        public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static Material Mat(Color c, float gloss = 0.15f)
        {
            if (shader == null)
                shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Diffuse");
            var m = new Material(shader) { color = c };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", gloss);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", gloss);
            return m;
        }

        public static Material Glow(Color c, float intensity = 1.5f)
        {
            var m = Mat(c);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", c * intensity);
            return m;
        }

        public static void SetGlow(Renderer r, Color c, float intensity)
        {
            r.material.EnableKeyword("_EMISSION");
            r.material.SetColor("_EmissionColor", c * intensity);
        }

        public static GameObject Prim(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3 euler = default, string name = null)
        {
            var g = GameObject.CreatePrimitive(t);
            if (name != null) g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localEulerAngles = euler;
            g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        public static TextMesh Text(string s, Transform parent, Vector3 pos, float size, Color c, Vector3 euler = default)
        {
            var g = new GameObject("Text");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localEulerAngles = euler;
            var tm = g.AddComponent<TextMesh>();
            tm.font = Font;
            g.GetComponent<MeshRenderer>().sharedMaterial = Font.material;
            tm.text = Loc.Shape(Loc.T(s));
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = c;
            return tm;
        }

        public enum Sym { Sun, Eye, Moon, Star }

        // The four temple symbols, built in the local XY plane (facing -Z toward the camera). Size ~0.8 units.
        public static GameObject Symbol(Sym s, Transform parent, Vector3 pos, float scale, Material m)
        {
            switch (s)
            {
                case Sym.Sun:
                    return Sun(parent, pos, scale, m);
                case Sym.Eye:
                {
                    var root = Group("Eye", parent, pos, scale);
                    Prim(PrimitiveType.Sphere, root, Vector3.zero, new Vector3(0.75f, 0.4f, 0.08f), m);
                    Prim(PrimitiveType.Sphere, root, new Vector3(0, 0, -0.05f), new Vector3(0.2f, 0.2f, 0.04f), Mat(Color.black));
                    return root.gameObject;
                }
                case Sym.Moon:
                {
                    var root = Group("Moon", parent, pos, scale);
                    for (int i = 0; i < 9; i++) // crescent from small cubes along an arc
                    {
                        float a = Mathf.Lerp(-150, -30, i / 8f) * Mathf.Deg2Rad;
                        float thick = 0.07f + 0.08f * Mathf.Sin(Mathf.PI * i / 8f);
                        Prim(PrimitiveType.Cube, root, new Vector3(Mathf.Cos(a), -Mathf.Sin(a), 0) * 0.3f,
                            new Vector3(thick, 0.12f, 0.04f), m, new Vector3(0, 0, -a * Mathf.Rad2Deg + 90));
                    }
                    return root.gameObject;
                }
                default:
                {
                    var root = Group("Star", parent, pos, scale);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 72f;
                        Prim(PrimitiveType.Cube, root, Quaternion.Euler(0, 0, -a) * Vector3.up * 0.17f,
                            new Vector3(0.1f, 0.34f, 0.04f), m, new Vector3(0, 0, -a));
                    }
                    return root.gameObject;
                }
            }
        }

        static Transform Group(string n, Transform parent, Vector3 pos, float scale)
        {
            var t = new GameObject(n).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localScale = Vector3.one * scale;
            return t;
        }

        // A sun disc with 7 rays in the local XY plane (faces local Z).
        public static GameObject Sun(Transform parent, Vector3 pos, float scale, Material m, bool colliders = true)
        {
            var root = new GameObject("Sun");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = pos;
            root.transform.localScale = Vector3.one * scale;
            Prim(PrimitiveType.Cylinder, root.transform, Vector3.zero, new Vector3(0.3f, 0.02f, 0.3f), m, new Vector3(90, 0, 0));
            for (int i = 0; i < 7; i++)
            {
                float a = i * 360f / 7f;
                float r = a * Mathf.Deg2Rad;
                Prim(PrimitiveType.Cube, root.transform, new Vector3(Mathf.Sin(r), Mathf.Cos(r), 0) * 0.27f,
                    new Vector3(0.06f, 0.2f, 0.03f), m, new Vector3(0, 0, -a));
            }
            if (!colliders)
                foreach (var c in root.GetComponentsInChildren<Collider>()) Object.Destroy(c);
            return root;
        }
    }
}
